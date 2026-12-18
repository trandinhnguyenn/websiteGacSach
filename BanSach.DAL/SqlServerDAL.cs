using System.Data;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using BanSach.DTO;
using Microsoft.Data.SqlClient;

namespace BanSach.DAL
{
    // Lỗi phía SQL Server (không kết nối được, vi phạm ràng buộc...), BLL đổi sang thông báo cho người dùng
    public class LoiSqlException : Exception
    {
        public LoiSqlException(string thongBao, Exception? goc = null) : base(thongBao, goc) { }
    }

    // Truy cập SQL Server cho phần chuyển đổi XML <-> SQL. Câu lệnh SQL nằm ở LuocDoSql.
    // Web vẫn chạy trên XML; SQL Server chỉ là nơi nhận / cung cấp bản sao dữ liệu.
    public class SqlServerDAL
    {
        private readonly string _chuoiKetNoi;
        private readonly string _tenCoSoDuLieu;
        private readonly string _mayChu;

        public SqlServerDAL(string chuoiKetNoi)
        {
            var b = new SqlConnectionStringBuilder(chuoiKetNoi);
            if (string.IsNullOrWhiteSpace(b.InitialCatalog))
            {
                b.InitialCatalog = "GacSach";
            }
            if (!Regex.IsMatch(b.InitialCatalog, "^[A-Za-z0-9_]+$"))
            {
                throw new ArgumentException("Tên cơ sở dữ liệu trong chuỗi kết nối chỉ được gồm chữ không dấu, số và dấu _");
            }
            if (b.ConnectTimeout > 5)
            {
                b.ConnectTimeout = 5;   // máy chưa bật SQL Server thì báo lỗi sau 5 giây, không treo trang
            }
            _chuoiKetNoi = b.ConnectionString;
            _tenCoSoDuLieu = b.InitialCatalog;
            _mayChu = b.DataSource;
        }

        public string TenCoSoDuLieu => _tenCoSoDuLieu;
        public string MayChu => _mayChu;

        // ===== Kết nối =====

        private SqlConnection MoKetNoi()
        {
            var ketNoi = new SqlConnection(_chuoiKetNoi);
            try
            {
                ketNoi.Open();
                return ketNoi;
            }
            catch (SqlException ex)
            {
                ketNoi.Dispose();
                throw new LoiSqlException(DichLoi(ex), ex);
            }
        }

        // CSDL chưa có thì tạo (kết nối vào master). Tên CSDL đã kiểm tra ở constructor nên ghép chuỗi an toàn.
        public void TaoCoSoDuLieuNeuChuaCo()
        {
            var b = new SqlConnectionStringBuilder(_chuoiKetNoi) { InitialCatalog = "master" };
            try
            {
                using (var ketNoi = new SqlConnection(b.ConnectionString))
                {
                    ketNoi.Open();
                    using (var lenh = new SqlCommand($"IF DB_ID(N'{_tenCoSoDuLieu}') IS NULL CREATE DATABASE [{_tenCoSoDuLieu}];", ketNoi))
                    {
                        lenh.ExecuteNonQuery();
                    }
                }
            }
            catch (SqlException ex)
            {
                throw new LoiSqlException(DichLoi(ex), ex);
            }
        }

        // Thử kết nối: null = được, ngược lại là câu báo lỗi
        public string? ThuKetNoi()
        {
            var b = new SqlConnectionStringBuilder(_chuoiKetNoi) { InitialCatalog = "master" };
            try
            {
                using (var ketNoi = new SqlConnection(b.ConnectionString))
                {
                    ketNoi.Open();
                }
                return null;
            }
            catch (SqlException ex)
            {
                return DichLoi(ex);
            }
        }

        public bool CoSoDuLieuTonTai()
        {
            var b = new SqlConnectionStringBuilder(_chuoiKetNoi) { InitialCatalog = "master" };
            try
            {
                using (var ketNoi = new SqlConnection(b.ConnectionString))
                using (var lenh = new SqlCommand("SELECT DB_ID(@ten);", ketNoi))
                {
                    lenh.Parameters.Add("@ten", SqlDbType.NVarChar, 128).Value = _tenCoSoDuLieu;
                    ketNoi.Open();
                    return lenh.ExecuteScalar() is not DBNull and not null;
                }
            }
            catch (SqlException ex)
            {
                throw new LoiSqlException(DichLoi(ex), ex);
            }
        }

        // Số dòng từng bảng; bảng chưa có trả null
        public Dictionary<string, int?> DemDong()
        {
            var ketQua = new Dictionary<string, int?>();
            using (var ketNoi = MoKetNoi())
            {
                try
                {
                    var bangDaCo = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                    using (var lenh = new SqlCommand("SELECT name FROM sys.tables WHERE schema_id = SCHEMA_ID(N'dbo');", ketNoi))
                    using (var docDong = lenh.ExecuteReader())
                    {
                        while (docDong.Read())
                        {
                            bangDaCo.Add(docDong.GetString(0));
                        }
                    }
                    foreach (var bang in LuocDoSql.DanhSachBang)
                    {
                        if (!bangDaCo.Contains(bang.TenBang))
                        {
                            ketQua[bang.TenBang] = null;
                            continue;
                        }
                        // Tên bảng lấy từ danh sách cố định trong code, không phải từ người dùng
                        using (var lenh = new SqlCommand($"SELECT COUNT(*) FROM dbo.{bang.TenBang};", ketNoi))
                        {
                            ketQua[bang.TenBang] = Convert.ToInt32(lenh.ExecuteScalar());
                        }
                    }
                }
                catch (SqlException ex)
                {
                    throw new LoiSqlException(DichLoi(ex), ex);
                }
            }
            return ketQua;
        }

        // ===== XML -> SQL =====

        // Xóa toàn bộ bảng, tạo lại và nạp từ các file XML trong một transaction:
        // lỗi ở bất kỳ bảng nào thì SQL Server quay lui, dữ liệu cũ trong CSDL giữ nguyên
        public Dictionary<string, int> GhiDeTuXml(IReadOnlyDictionary<string, XDocument> cacFile)
        {
            TaoCoSoDuLieuNeuChuaCo();
            var soDong = new Dictionary<string, int>();
            using (var ketNoi = MoKetNoi())
            using (var giaoDich = ketNoi.BeginTransaction())
            {
                var bangDangNap = "(tạo bảng)";
                try
                {
                    ChayLenh(ketNoi, giaoDich, LuocDoSql.XoaBang);
                    ChayLenh(ketNoi, giaoDich, LuocDoSql.TaoBang);
                    ChayLenh(ketNoi, giaoDich, LuocDoSql.TaoView);

                    foreach (var nap in LuocDoSql.NapDuLieu)
                    {
                        bangDangNap = nap.TenBang;
                        using (var lenh = new SqlCommand(nap.Sql, ketNoi, giaoDich))
                        {
                            lenh.CommandTimeout = 120;
                            lenh.Parameters.Add("@x", SqlDbType.Xml).Value = cacFile[nap.TenFile].ToString(SaveOptions.DisableFormatting);
                            soDong[nap.TenBang] = lenh.ExecuteNonQuery();
                        }
                    }
                    giaoDich.Commit();
                }
                catch (SqlException ex)
                {
                    try
                    {
                        giaoDich.Rollback();
                    }
                    catch (InvalidOperationException)
                    {
                        // Lỗi nặng thì SQL Server đã tự quay lui transaction, không còn gì để Rollback
                    }
                    throw new LoiSqlException($"Lỗi khi nạp bảng {bangDangNap}: {DichLoi(ex)}", ex);
                }
            }
            return soDong;
        }

        // Đẩy thêm các dòng nhật ký chưa có sang bảng NhatKy (sau khi vừa ghi nhật ký cho chính thao tác đồng bộ)
        public int ThemNhatKyMoi(XDocument nhatKy)
        {
            using (var ketNoi = MoKetNoi())
            using (var lenh = new SqlCommand(LuocDoSql.NapNhatKy, ketNoi))
            {
                lenh.Parameters.Add("@x", SqlDbType.Xml).Value = nhatKy.ToString(SaveOptions.DisableFormatting);
                try
                {
                    return lenh.ExecuteNonQuery();
                }
                catch (SqlException ex)
                {
                    throw new LoiSqlException(DichLoi(ex), ex);
                }
            }
        }

        // ===== SQL -> XML =====

        // Mỗi file XML là kết quả của một câu SELECT ... FOR XML PATH (chưa gắn xsi:noNamespaceSchemaLocation)
        public Dictionary<string, XDocument> XuatXml()
        {
            var ketQua = new Dictionary<string, XDocument>();
            using (var ketNoi = MoKetNoi())
            {
                foreach (var tenFile in LuocDoSql.DanhSachFile)
                {
                    try
                    {
                        using (var lenh = new SqlCommand(LuocDoSql.XuatXml[tenFile], ketNoi))
                        {
                            lenh.CommandTimeout = 120;
                            using (var docDong = lenh.ExecuteReader())
                            {
                                if (!docDong.Read() || docDong.IsDBNull(0))
                                {
                                    throw new LoiSqlException($"SQL Server không trả về dữ liệu cho {tenFile}");
                                }
                                using (var xr = docDong.GetSqlXml(0).CreateReader())
                                {
                                    ketQua[tenFile] = XDocument.Load(xr);
                                }
                            }
                        }
                    }
                    catch (SqlException ex)
                    {
                        throw new LoiSqlException($"Lỗi khi xuất {tenFile}: {DichLoi(ex)}", ex);
                    }
                }
            }
            return ketQua;
        }

        // Doanh thu theo tháng đọc từ view vw_DoanhThuHoanThanh
        public List<DongDoanhThu> DocViewDoanhThu()
        {
            var ketQua = new List<DongDoanhThu>();
            using (var ketNoi = MoKetNoi())
            using (var lenh = new SqlCommand($"SELECT Thang, SoDon, SoCuon, TienHang, GiamGia, PhiGiao, DoanhThu FROM dbo.{LuocDoSql.TenView} ORDER BY Thang;", ketNoi))
            {
                try
                {
                    using (var docDong = lenh.ExecuteReader())
                    {
                        while (docDong.Read())
                        {
                            ketQua.Add(new DongDoanhThu
                            {
                                Thang = docDong.GetString(0).Trim(),
                                SoDon = Convert.ToInt32(docDong.GetValue(1)),
                                SoCuon = docDong.IsDBNull(2) ? 0 : Convert.ToInt32(docDong.GetValue(2)),
                                TienHang = docDong.IsDBNull(3) ? 0 : Convert.ToDecimal(docDong.GetValue(3)),
                                GiamGia = Convert.ToDecimal(docDong.GetValue(4)),
                                PhiGiao = Convert.ToDecimal(docDong.GetValue(5)),
                                DoanhThu = docDong.IsDBNull(6) ? 0 : Convert.ToDecimal(docDong.GetValue(6))
                            });
                        }
                    }
                }
                catch (SqlException ex)
                {
                    throw new LoiSqlException(ex.Number == 208
                        ? $"Chưa có view {LuocDoSql.TenView}. Bấm \"Ghi XML vào SQL\" trước để tạo bảng và view."
                        : DichLoi(ex), ex);
                }
            }
            return ketQua;
        }

        private static void ChayLenh(SqlConnection ketNoi, SqlTransaction giaoDich, string sql)
        {
            using (var lenh = new SqlCommand(sql, ketNoi, giaoDich))
            {
                lenh.CommandTimeout = 120;
                lenh.ExecuteNonQuery();
            }
        }

        // Đổi lỗi SQL Server hay gặp sang câu dễ hiểu
        private string DichLoi(SqlException ex)
        {
            switch (ex.Number)
            {
                case -1:
                case -2:
                case 2:
                case 26:
                case 40:
                case 53:
                case 258:
                case 10060:
                case 10061:
                case 11001:
                    return $"Không kết nối được SQL Server \"{_mayChu}\". Kiểm tra dịch vụ SQL Server ({_mayChu}) đã chạy và tên máy chủ trong appsettings.json (ConnectionStrings:SqlServer).";
                case 18456:
                    return $"SQL Server từ chối đăng nhập ({ex.Message})";
                case 4060:
                    return $"Chưa có cơ sở dữ liệu {_tenCoSoDuLieu} trong SQL Server. Bấm \"Ghi XML vào SQL\" trước để tạo.";
                case 262:
                case 1031:
                    return $"Tài khoản Windows đang chạy web không có quyền tạo cơ sở dữ liệu {_tenCoSoDuLieu} ({ex.Message})";
                case 208:
                    return $"Chưa có bảng trong {_tenCoSoDuLieu}. Bấm \"Ghi XML vào SQL\" trước. ({ex.Message})";
                case 547:
                    return $"Vi phạm khóa ngoại / ràng buộc CHECK: {ex.Message}";
                case 2627:
                case 2601:
                    return $"Trùng khóa chính / giá trị duy nhất: {ex.Message}";
                case 8152:
                case 2628:
                    return $"Dữ liệu dài hơn độ dài cột: {ex.Message}";
                case 515:
                    return $"Thiếu giá trị cho cột bắt buộc: {ex.Message}";
                default:
                    return ex.Message;
            }
        }
    }
}
