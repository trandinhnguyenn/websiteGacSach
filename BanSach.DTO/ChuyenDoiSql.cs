namespace BanSach.DTO
{
    // Các lớp dưới đây chỉ để hiển thị ở trang Quản trị > XML ↔ SQL, không lưu trong XML.

    // Một bảng trong SQL Server và số dòng tương ứng bên XML (đếm bằng XPath count())
    public class BangSqlXem
    {
        public string TenBang { get; set; } = string.Empty;     // vd ChiTietDonHang
        public string TenFile { get; set; } = string.Empty;     // vd DonHang.xml
        public string NguonXml { get; set; } = string.Empty;    // biểu thức XPath lấy ra các dòng, vd /DanhSachDonHang/DonHang/ChiTiet
        public int SoDongXml { get; set; }
        public int? SoDongSql { get; set; }                     // null = chưa có bảng / chưa kết nối được
    }

    // Tình trạng kết nối SQL Server và số dòng từng bảng
    public class TrangThaiSql
    {
        public string MayChu { get; set; } = string.Empty;      // vd .\DNGUYEN
        public string CoSoDuLieu { get; set; } = string.Empty;  // vd GacSach
        public bool KetNoiDuoc { get; set; }
        public string? LoiKetNoi { get; set; }
        public bool DaCoCoSoDuLieu { get; set; }
        public bool DaCoBang { get; set; }                      // CSDL đã có đủ bảng (đã chạy XML -> SQL ít nhất 1 lần)
        public List<BangSqlXem> Bang { get; set; } = new List<BangSqlXem>();
    }

    // Kết quả một lần chuyển dữ liệu (XML -> SQL hoặc SQL -> XML ghi đè)
    public class KetQuaChuyenSql
    {
        public string Huong { get; set; } = string.Empty;       // XmlSangSql | SqlSangXml
        public DateTime ThoiDiem { get; set; }
        public long ThoiGianMs { get; set; }
        public int TongSoDong { get; set; }
        public List<BangSqlXem> Bang { get; set; } = new List<BangSqlXem>();
        public List<string> FileDaGhi { get; set; } = new List<string>();
        public string? ThuMucSaoLuu { get; set; }               // SQL -> XML: nơi giữ bản XML cũ, vd SaoLuu/20261218_103724
    }

    // Một lần xuất dữ liệu SQL ra thư mục App_Data/KiemTra/<thời điểm> để đối chiếu (không ghi đè XML đang chạy)
    public class BanXuatSql
    {
        public string Ten { get; set; } = string.Empty;         // vd 20261218_103724
        public DateTime ThoiDiem { get; set; }
        public int SoFile { get; set; }
    }

    // Đối chiếu một file: bản ghi so theo khóa chính
    public class DoiChieuFile
    {
        public string TenFile { get; set; } = string.Empty;
        public int SoBanGhiXml { get; set; }                    // trong XML đang chạy
        public int SoBanGhiSql { get; set; }                    // trong file xuất từ SQL
        public int ChiCoTrongXml { get; set; }
        public int ChiCoTrongSql { get; set; }
        public int KhacNhau { get; set; }
        public bool Khop => ChiCoTrongXml == 0 && ChiCoTrongSql == 0 && KhacNhau == 0;
        public List<string> ViDu { get; set; } = new List<string>();    // vài dòng mô tả chỗ lệch
        public List<string> LoiXsd { get; set; } = new List<string>();  // file xuất từ SQL kiểm theo .xsd
        public bool HopLeXsd => LoiXsd.Count == 0;
    }

    public class KetQuaDoiChieu
    {
        public string ThuMuc { get; set; } = string.Empty;      // vd KiemTra/20261218_103724
        public DateTime ThoiDiem { get; set; }
        public bool Khop => File.All(f => f.Khop);
        public List<DoiChieuFile> File { get; set; } = new List<DoiChieuFile>();
    }

    // So doanh thu từng tháng: tính từ DonHang.xml (cùng công thức với BaoCaoDoanhThu.xslt) và từ view SQL
    public class DongDoanhThu
    {
        public string Thang { get; set; } = string.Empty;       // yyyy-MM
        public int SoDon { get; set; }
        public int SoCuon { get; set; }
        public decimal TienHang { get; set; }
        public decimal GiamGia { get; set; }
        public decimal PhiGiao { get; set; }
        public decimal DoanhThu { get; set; }
    }

    public class DongSoDoanhThu
    {
        public string Thang { get; set; } = string.Empty;
        public DongDoanhThu? Xml { get; set; }
        public DongDoanhThu? Sql { get; set; }
        public bool Khop => Xml != null && Sql != null
            && Xml.SoDon == Sql.SoDon && Xml.SoCuon == Sql.SoCuon && Xml.TienHang == Sql.TienHang
            && Xml.GiamGia == Sql.GiamGia && Xml.PhiGiao == Sql.PhiGiao && Xml.DoanhThu == Sql.DoanhThu;
    }

    public class KetQuaSoDoanhThu
    {
        public string TenView { get; set; } = string.Empty;
        public List<DongSoDoanhThu> Thang { get; set; } = new List<DongSoDoanhThu>();
        public decimal TongXml { get; set; }
        public decimal TongSql { get; set; }
        public bool Khop => Thang.All(t => t.Khop) && TongXml == TongSql;
    }
}
