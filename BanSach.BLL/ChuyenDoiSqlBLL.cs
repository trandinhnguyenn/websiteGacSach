using System.Diagnostics;
using System.Globalization;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using System.Xml.XPath;
using BanSach.DAL;
using BanSach.DTO;

namespace BanSach.BLL
{
    // Chuyển dữ liệu giữa các file XML (nơi web đang chạy) và SQL Server:
    //  - XML -> SQL: xóa 16 bảng, tạo lại rồi nạp từ XML (nodes() / value())
    //  - SQL -> XML kiểm tra: xuất bằng FOR XML PATH ra App_Data/KiemTra/<thời điểm>, đối chiếu với XML đang chạy
    //  - SQL -> XML ghi đè: thay XML đang chạy bằng dữ liệu SQL (sao lưu trước, kiểm tra XSD + quy tắc nghiệp vụ)
    //  - So doanh thu: tính từ DonHang.xml (cùng công thức BaoCaoDoanhThu.xslt) và đọc view vw_DoanhThuHoanThanh
    public class ChuyenDoiSqlBLL
    {
        public const string ThuMucKiemTra = "KiemTra";
        public const string ThuMucSaoLuu = "SaoLuu";
        private const string DinhDangThoiDiem = "yyyyMMdd_HHmmss";
        private static readonly Regex MauTenThuMuc = new Regex("^[0-9]{8}_[0-9]{6}$");
        private static readonly XNamespace Xsi = "http://www.w3.org/2001/XMLSchema-instance";

        // Thuộc tính có default trong XSD: file XML không ghi khi mang giá trị mặc định nên khi so coi như vắng mặt
        private static readonly HashSet<(string PhanTu, string ThuocTinh, string GiaTri)> MacDinh = new()
        {
            ("Sach", "TrangThai", "DangBan"),
            ("TaiKhoan", "TrangThai", "HoatDong"),
            ("TaiKhoan", "PhaiDoiMatKhau", "false"),
        };
        private static readonly HashSet<string> TruongBoolean = new() { "HoatDong", "MoiKhachMotLan", "PhaiDoiMatKhau" };

        // Không cho 2 lần chuyển đổi chạy chồng nhau (2 tab cùng bấm)
        private static readonly object KhoaChuyen = new object();

        private readonly XmlStore _store;
        private readonly SqlServerDAL _sql;
        private readonly NhatKyBLL _nhatKy;

        public ChuyenDoiSqlBLL(XmlStore store, SqlServerDAL sql, NhatKyBLL nhatKy)
        {
            _store = store;
            _sql = sql;
            _nhatKy = nhatKy;
        }

        // ===== Tình trạng =====

        public TrangThaiSql LayTrangThai()
        {
            var tt = new TrangThaiSql
            {
                MayChu = _sql.MayChu,
                CoSoDuLieu = _sql.TenCoSoDuLieu,
                Bang = DemBangXml()
            };

            tt.LoiKetNoi = _sql.ThuKetNoi();
            tt.KetNoiDuoc = tt.LoiKetNoi == null;
            if (!tt.KetNoiDuoc)
            {
                return tt;
            }

            GoiSql(() =>
            {
                tt.DaCoCoSoDuLieu = _sql.CoSoDuLieuTonTai();
                if (tt.DaCoCoSoDuLieu)
                {
                    var dem = _sql.DemDong();
                    foreach (var b in tt.Bang)
                    {
                        b.SoDongSql = dem.TryGetValue(b.TenBang, out var so) ? so : null;
                    }
                    tt.DaCoBang = tt.Bang.All(b => b.SoDongSql.HasValue);
                }
            });
            return tt;
        }

        // Số dòng từng bảng tính từ XML bằng XPath count()
        private List<BangSqlXem> DemBangXml()
        {
            var cacFile = DocTatCaXml();
            return LuocDoSql.DanhSachBang.Select(b => new BangSqlXem
            {
                TenBang = b.TenBang,
                TenFile = b.TenFile,
                NguonXml = b.NguonXml,
                SoDongXml = Convert.ToInt32((double)cacFile[b.TenFile].XPathEvaluate($"count({b.NguonXml})"))
            }).ToList();
        }

        private Dictionary<string, XDocument> DocTatCaXml()
        {
            lock (XmlStore.Khoa)
            {
                return LuocDoSql.DanhSachFile.ToDictionary(f => f, f => _store.Doc(f));
            }
        }

        // Các nút đọc dữ liệu SQL chỉ chạy được sau khi đã "Ghi XML vào SQL" ít nhất một lần
        private void DamBaoDaCoBang()
        {
            GoiSql(() =>
            {
                if (!_sql.CoSoDuLieuTonTai() || _sql.DemDong().Values.Any(v => !v.HasValue))
                {
                    throw new LoiSqlException($"SQL Server chưa có CSDL {_sql.TenCoSoDuLieu} hoặc chưa đủ bảng. Bấm \"Ghi XML vào SQL\" trước để tạo bảng và nạp dữ liệu.");
                }
            });
        }

        // ===== XML -> SQL (ghi đè SQL) =====

        public KetQuaChuyenSql XmlSangSql(NguoiThucHien nguoi)
        {
            lock (KhoaChuyen)
            {
                var dongHo = Stopwatch.StartNew();
                var cacFile = DocTatCaXml();
                var soDong = GoiSql(() => _sql.GhiDeTuXml(cacFile));
                dongHo.Stop();

                var tong = soDong.Values.Sum();
                _nhatKy.Ghi(nguoi, HanhDongNhatKy.DongBoSql, DoiTuongNhatKy.DuLieu, null,
                    $"Ghi XML vào SQL Server ({_sql.MayChu}/{_sql.TenCoSoDuLieu}): xóa và nạp lại {soDong.Count} bảng, {tong} dòng");
                DayNhatKySangSql();

                return new KetQuaChuyenSql
                {
                    Huong = "XmlSangSql",
                    ThoiDiem = DateTime.Now,
                    ThoiGianMs = dongHo.ElapsedMilliseconds,
                    TongSoDong = tong,
                    Bang = LayTrangThai().Bang,
                    FileDaGhi = LuocDoSql.DanhSachFile.ToList()
                };
            }
        }

        // ===== SQL -> XML =====

        // Xuất toàn bộ bằng FOR XML PATH, gắn lại xsi:noNamespaceSchemaLocation như file gốc
        private Dictionary<string, XDocument> XuatTuSql()
        {
            var cacFile = GoiSql(() => _sql.XuatXml());
            foreach (var (tenFile, doc) in cacFile)
            {
                var goc = doc.Root!;
                var thuocTinhCu = goc.Attributes().ToList();
                goc.RemoveAttributes();
                goc.Add(new XAttribute(XNamespace.Xmlns + "xsi", Xsi.NamespaceName),
                        new XAttribute(Xsi + "noNamespaceSchemaLocation", Path.ChangeExtension(tenFile, ".xsd")),
                        thuocTinhCu);
                doc.Declaration = new XDeclaration("1.0", "utf-8", null);
            }
            return cacFile;
        }

        // Nút "SQL -> XML (kiểm tra)": xuất ra thư mục KiemTra/<thời điểm> rồi đối chiếu ngay, không đụng XML đang chạy
        public KetQuaDoiChieu SqlSangXmlKiemTra()
        {
            DamBaoDaCoBang();
            lock (KhoaChuyen)
            {
                var cacFile = XuatTuSql();
                var ten = DateTime.Now.ToString(DinhDangThoiDiem, CultureInfo.InvariantCulture);
                var thuMuc = Path.Combine(ThuMucKiemTra, ten);
                foreach (var (tenFile, doc) in cacFile)
                {
                    _store.GhiBanSao(doc, thuMuc, tenFile);
                }
                return DoiChieu(ten);
            }
        }

        public List<BanXuatSql> LayDanhSachBanXuat()
        {
            return _store.LietKeThuMucCon(ThuMucKiemTra)
                .Where(t => MauTenThuMuc.IsMatch(t.Ten))
                .Select(t => new BanXuatSql
                {
                    Ten = t.Ten,
                    ThoiDiem = DateTime.ParseExact(t.Ten, DinhDangThoiDiem, CultureInfo.InvariantCulture),
                    SoFile = t.SoFile
                })
                .OrderByDescending(b => b.ThoiDiem)
                .ToList();
        }

        // So từng file trong bản xuất với file XML đang chạy, bản ghi ghép theo khóa chính (thuộc tính Ma... đầu tiên)
        public KetQuaDoiChieu DoiChieu(string ten)
        {
            if (string.IsNullOrWhiteSpace(ten) || !MauTenThuMuc.IsMatch(ten))
            {
                throw new LoiNghiepVuException(LoaiLoi.KhongHopLe, "Tên bản xuất không hợp lệ");
            }
            var thuMuc = Path.Combine(ThuMucKiemTra, ten);
            if (!LuocDoSql.DanhSachFile.Any(f => _store.CoBanSao(thuMuc, f)))
            {
                throw LoiNghiepVuException.KhongTimThay($"Không có bản xuất {ten}");
            }

            var hienTai = DocTatCaXml();
            var ketQua = new KetQuaDoiChieu
            {
                ThuMuc = $"{ThuMucKiemTra}/{ten}",
                ThoiDiem = DateTime.ParseExact(ten, DinhDangThoiDiem, CultureInfo.InvariantCulture)
            };

            foreach (var tenFile in LuocDoSql.DanhSachFile)
            {
                var xml = TachBanGhi(hienTai[tenFile]);
                var dong = new DoiChieuFile { TenFile = tenFile, SoBanGhiXml = xml.Count };
                if (!_store.CoBanSao(thuMuc, tenFile))
                {
                    dong.ChiCoTrongXml = xml.Count;
                    dong.ViDu.Add("Bản xuất không có file này");
                    ketQua.File.Add(dong);
                    continue;
                }

                var docSql = _store.DocBanSao(thuMuc, tenFile);
                dong.LoiXsd = _store.LayLoiXsd(docSql, tenFile).Take(10).ToList();
                var sql = TachBanGhi(docSql);
                dong.SoBanGhiSql = sql.Count;

                foreach (var (khoa, truongXml) in xml)
                {
                    if (!sql.TryGetValue(khoa, out var truongSql))
                    {
                        dong.ChiCoTrongXml++;
                        ThemViDu(dong, $"{khoa}: chỉ có trong XML");
                        continue;
                    }
                    var lech = SoTruong(truongXml, truongSql);
                    if (lech.Count > 0)
                    {
                        dong.KhacNhau++;
                        ThemViDu(dong, $"{khoa}: {string.Join("; ", lech.Take(3))}{(lech.Count > 3 ? $" (+{lech.Count - 3} chỗ khác)" : "")}");
                    }
                }
                foreach (var khoa in sql.Keys.Where(k => !xml.ContainsKey(k)))
                {
                    dong.ChiCoTrongSql++;
                    ThemViDu(dong, $"{khoa}: chỉ có trong SQL");
                }
                ketQua.File.Add(dong);
            }
            return ketQua;
        }

        private static void ThemViDu(DoiChieuFile dong, string moTa)
        {
            if (dong.ViDu.Count < 8)
            {
                dong.ViDu.Add(moTa);
            }
        }

        // Mỗi phần tử con của gốc là một bản ghi, khóa = "TênPhầnTử Mã" (vd "DonHang DH016").
        // Thuộc tính của chính phần tử gốc (MienPhiTu của BangPhiGiaoHang) gom thành bản ghi "(gốc)".
        private static Dictionary<string, Dictionary<string, string>> TachBanGhi(XDocument doc)
        {
            var ketQua = new Dictionary<string, Dictionary<string, string>>();
            var goc = doc.Root!;

            var thuocTinhGoc = new Dictionary<string, string>();
            foreach (var a in LocThuocTinh(goc))
            {
                thuocTinhGoc["@" + a.Name.LocalName] = a.Value;
            }
            if (thuocTinhGoc.Count > 0)
            {
                ketQua[$"{goc.Name.LocalName} (gốc)"] = thuocTinhGoc;
            }

            foreach (var e in goc.Elements())
            {
                // Khóa chính: Ma + tên phần tử (MaSach, MaDonHang...), riêng TinhThanh là MaTinh
                var tenKhoa = e.Name.LocalName == "TinhThanh" ? "MaTinh" : "Ma" + e.Name.LocalName;
                var ma = (string?)e.Attribute(tenKhoa)
                    ?? e.Attributes().FirstOrDefault(a => a.Name.LocalName.StartsWith("Ma"))?.Value ?? "?";
                var khoa = $"{e.Name.LocalName} {ma}";
                var lan = 2;
                while (ketQua.ContainsKey(khoa))
                {
                    khoa = $"{e.Name.LocalName} {ma} (lần {lan++})";
                }
                var truong = new Dictionary<string, string>();
                LamPhang(e, "", truong);
                ketQua[khoa] = truong;
            }
            return ketQua;
        }

        // Trải phẳng một bản ghi thành cặp (đường dẫn, giá trị): "@MaSach", "ChiTiet[2]/SoLuong", "LichSu[1]/Buoc[1]/@ThoiGian"...
        // Phần tử rỗng coi như không có (minOccurs="0").
        private static void LamPhang(XElement e, string duongDan, Dictionary<string, string> ketQua)
        {
            string Noi(string ten) => duongDan.Length == 0 ? ten : $"{duongDan}/{ten}";

            foreach (var a in LocThuocTinh(e))
            {
                ketQua[Noi("@" + a.Name.LocalName)] = a.Value;
            }
            if (!e.HasElements)
            {
                var giaTri = ChuanHoaGiaTri(e.Name.LocalName, e.Value);
                if (giaTri.Length > 0)
                {
                    ketQua[duongDan.Length == 0 ? "text()" : duongDan] = giaTri;
                }
                return;
            }
            var dem = new Dictionary<string, int>();
            foreach (var con in e.Elements())
            {
                var ten = con.Name.LocalName;
                dem[ten] = dem.TryGetValue(ten, out var n) ? n + 1 : 1;
                LamPhang(con, Noi($"{ten}[{dem[ten]}]"), ketQua);
            }
        }

        // Bỏ khai báo namespace, xsi:..., và thuộc tính đang mang giá trị mặc định của XSD
        private static IEnumerable<XAttribute> LocThuocTinh(XElement e)
        {
            return e.Attributes()
                .Where(a => !a.IsNamespaceDeclaration && a.Name.Namespace != Xsi)
                .Select(a => new XAttribute(a.Name, ChuanHoaGiaTri(a.Name.LocalName, a.Value)))
                .Where(a => !MacDinh.Contains((e.Name.LocalName, a.Name.LocalName, a.Value)));
        }

        // xs:boolean nhận cả 1/0: đưa về true/false trước khi so
        private static string ChuanHoaGiaTri(string ten, string giaTri)
        {
            if (TruongBoolean.Contains(ten))
            {
                return giaTri.Trim() switch { "1" => "true", "0" => "false", var g => g };
            }
            return giaTri;
        }

        private static List<string> SoTruong(Dictionary<string, string> xml, Dictionary<string, string> sql)
        {
            var lech = new List<string>();
            foreach (var duongDan in xml.Keys.Union(sql.Keys))
            {
                xml.TryGetValue(duongDan, out var a);
                sql.TryGetValue(duongDan, out var b);
                if (a != b)
                {
                    lech.Add($"{duongDan} XML=\"{CatNgan(a)}\", SQL=\"{CatNgan(b)}\"");
                }
            }
            return lech;
        }

        private static string CatNgan(string? s)
        {
            if (s == null)
            {
                return "(không có)";
            }
            return s.Length <= 40 ? s : s.Substring(0, 40) + "…";
        }

        // Nút "Khởi tạo XML từ SQL": thay toàn bộ XML đang chạy bằng dữ liệu SQL.
        // Trình tự: xuất -> kiểm XSD + quy tắc nghiệp vụ cho cả 10 file -> sao lưu XML cũ -> ghi từng file (XmlStore.Luu).
        // Ghi hỏng giữa chừng thì chép bản sao lưu về lại.
        public KetQuaChuyenSql SqlSangXmlGhiDe(NguoiThucHien nguoi, bool xacNhan)
        {
            if (!xacNhan)
            {
                throw new LoiNghiepVuException(LoaiLoi.KhongHopLe, "Hãy đánh dấu ô xác nhận trước khi ghi đè XML bằng dữ liệu SQL");
            }

            DamBaoDaCoBang();
            lock (KhoaChuyen)
            {
                var dongHo = Stopwatch.StartNew();
                var cacFile = XuatTuSql();

                var loi = new List<string>();
                foreach (var (tenFile, doc) in cacFile)
                {
                    loi.AddRange(_store.LayLoiXsd(doc, tenFile).Select(l => $"{tenFile}: {l}"));
                    loi.AddRange(DuLieuBLL.KiemTraQuyTac(tenFile, doc).Select(l => $"{tenFile}: {l}"));
                }
                // Sau khi ghi đè vẫn phải còn tài khoản admin đăng nhập được, nếu không sẽ tự khóa mình ngoài trang quản trị
                var conAdmin = cacFile["TaiKhoan.xml"].Root!.Elements("TaiKhoan").Any(t =>
                    (string?)t.Attribute("VaiTro") == VaiTro.Admin
                    && ((string?)t.Attribute("TrangThai") ?? TrangThaiTaiKhoan.HoatDong) == TrangThaiTaiKhoan.HoatDong);
                if (!conAdmin)
                {
                    loi.Add("TaiKhoan.xml: dữ liệu SQL không còn tài khoản Admin đang hoạt động");
                }
                if (loi.Count > 0)
                {
                    throw new LoiNghiepVuException(LoaiLoi.KhongHopLe,
                        "Dữ liệu trong SQL Server không hợp lệ, chưa ghi đè XML", loi.Take(30).ToList());
                }

                var ten = DateTime.Now.ToString(DinhDangThoiDiem, CultureInfo.InvariantCulture);
                var thuMucSaoLuu = Path.Combine(ThuMucSaoLuu, ten);
                lock (XmlStore.Khoa)
                {
                    _store.SaoLuu(LuocDoSql.DanhSachFile, thuMucSaoLuu);
                    try
                    {
                        foreach (var tenFile in LuocDoSql.DanhSachFile)
                        {
                            _store.Luu(cacFile[tenFile], tenFile);
                        }
                    }
                    catch
                    {
                        _store.KhoiPhuc(LuocDoSql.DanhSachFile, thuMucSaoLuu);
                        throw;
                    }
                }
                dongHo.Stop();

                var tong = cacFile.Values.Sum(d => d.Root!.Elements().Count());
                _nhatKy.Ghi(nguoi, HanhDongNhatKy.DongBoSql, DoiTuongNhatKy.DuLieu, null,
                    $"Khởi tạo XML từ SQL Server ({_sql.MayChu}/{_sql.TenCoSoDuLieu}): ghi đè {cacFile.Count} file, XML cũ sao lưu tại App_Data/{ThuMucSaoLuu}/{ten}");
                DayNhatKySangSql();

                return new KetQuaChuyenSql
                {
                    Huong = "SqlSangXml",
                    ThoiDiem = DateTime.Now,
                    ThoiGianMs = dongHo.ElapsedMilliseconds,
                    TongSoDong = tong,
                    Bang = LayTrangThai().Bang,
                    FileDaGhi = LuocDoSql.DanhSachFile.ToList(),
                    ThuMucSaoLuu = $"{ThuMucSaoLuu}/{ten}"
                };
            }
        }

        // Dòng nhật ký vừa ghi cho thao tác đồng bộ cũng đẩy sang SQL, để hai bên vẫn khớp nhau.
        // Lỗi ở bước này không ảnh hưởng kết quả chính nên bỏ qua.
        private void DayNhatKySangSql()
        {
            try
            {
                _sql.ThemNhatKyMoi(_store.Doc("NhatKy.xml"));
            }
            catch (LoiSqlException)
            {
            }
        }

        // ===== So doanh thu =====

        public KetQuaSoDoanhThu SoDoanhThu()
        {
            DamBaoDaCoBang();
            var tuXml = DoanhThuTuXml();
            var tuSql = GoiSql(() => _sql.DocViewDoanhThu());

            var ketQua = new KetQuaSoDoanhThu
            {
                TenView = LuocDoSql.TenView,
                TongXml = tuXml.Sum(d => d.DoanhThu),
                TongSql = tuSql.Sum(d => d.DoanhThu)
            };
            foreach (var thang in tuXml.Select(d => d.Thang).Union(tuSql.Select(d => d.Thang)).OrderBy(t => t, StringComparer.Ordinal))
            {
                ketQua.Thang.Add(new DongSoDoanhThu
                {
                    Thang = thang,
                    Xml = tuXml.FirstOrDefault(d => d.Thang == thang),
                    Sql = tuSql.FirstOrDefault(d => d.Thang == thang)
                });
            }
            return ketQua;
        }

        // Cùng quy tắc với BaoCaoDoanhThu.xslt: chỉ đơn HoanThanh, nhóm theo substring(NgayDat, 1, 7),
        // doanh thu = Σ(SoLuong × DonGia) - Σ GiamGia + Σ PhiGiao
        private List<DongDoanhThu> DoanhThuTuXml()
        {
            var donXong = _store.Doc("DonHang.xml").Root!.Elements("DonHang")
                .Where(d => (string?)d.Element("TrangThai") == TrangThaiDonHang.HoanThanh);

            return donXong
                .GroupBy(d => ((string)d.Element("NgayDat")!).Substring(0, 7))
                .Select(g =>
                {
                    var tienHang = g.SelectMany(d => d.Elements("ChiTiet")).Sum(ct => (int)ct.Element("SoLuong")! * (decimal)ct.Element("DonGia")!);
                    var giam = g.Sum(d => (decimal?)d.Element("GiamGia") ?? 0);
                    var phi = g.Sum(d => (decimal?)d.Element("PhiGiao") ?? 0);
                    return new DongDoanhThu
                    {
                        Thang = g.Key,
                        SoDon = g.Count(),
                        SoCuon = g.SelectMany(d => d.Elements("ChiTiet")).Sum(ct => (int)ct.Element("SoLuong")!),
                        TienHang = tienHang,
                        GiamGia = giam,
                        PhiGiao = phi,
                        DoanhThu = tienHang - giam + phi
                    };
                })
                .OrderBy(d => d.Thang, StringComparer.Ordinal)
                .ToList();
        }

        // ===== Script tạo bảng =====

        public string LayScript() => LuocDoSql.TaoScript(_sql.TenCoSoDuLieu, _sql.MayChu);

        // Lỗi phía SQL Server đổi sang lỗi nghiệp vụ để API trả thông báo tiếng Việt thay vì lỗi 500
        private static T GoiSql<T>(Func<T> viec)
        {
            try
            {
                return viec();
            }
            catch (LoiSqlException ex)
            {
                throw new LoiNghiepVuException(LoaiLoi.XungDot, ex.Message);
            }
        }

        private static void GoiSql(Action viec)
        {
            GoiSql(() => { viec(); return true; });
        }
    }
}
