using System.Xml.Linq;
using System.Xml.XPath;
using BanSach.DTO;

namespace BanSach.DAL
{
    // Đọc / ghi TaiKhoan.xml
    public class TaiKhoanDAL
    {
        private const string TenFile = "TaiKhoan.xml";
        private readonly XmlStore _store;

        public TaiKhoanDAL(XmlStore store)
        {
            _store = store;
        }

        public List<TaiKhoan> LayTatCa()
        {
            var doc = _store.Doc(TenFile);
            return doc.Root!.Elements("TaiKhoan")
                .Select(ChuyenSangDTO)
                .ToList();
        }

        public TaiKhoan? LayTheoMa(string ma)
        {
            var phanTu = _store.Doc(TenFile).Root!.Elements("TaiKhoan")
                .FirstOrDefault(e => (string?)e.Attribute("MaTaiKhoan") == ma);
            return phanTu == null ? null : ChuyenSangDTO(phanTu);
        }

        // XPath tìm theo tên đăng nhập. Tên đăng nhập do người dùng gõ nên bắt buộc đi qua XPathHelper.Literal,
        // nếu ghép chuỗi trực tiếp sẽ bị XPath injection (nhập  x' or '1'='1  là lấy được tài khoản đầu tiên).
        public TaiKhoan? LayTheoTenDangNhap(string tenDangNhap)
        {
            var doc = _store.Doc(TenFile);
            var bieuThuc = $"/DanhSachTaiKhoan/TaiKhoan[TenDangNhap={XPathHelper.Literal(tenDangNhap)}]";
            var phanTu = doc.XPathSelectElement(bieuThuc);
            return phanTu == null ? null : ChuyenSangDTO(phanTu);
        }

        public TaiKhoan? LayTheoMaKhachHang(string maKhachHang)
        {
            var phanTu = _store.Doc(TenFile).Root!.Elements("TaiKhoan")
                .FirstOrDefault(e => (string?)e.Attribute("MaKhachHang") == maKhachHang);
            return phanTu == null ? null : ChuyenSangDTO(phanTu);
        }

        public string TaoMaMoi()
        {
            return XmlStore.TaoMaMoi(_store.Doc(TenFile), "TaiKhoan", "MaTaiKhoan", "TK");
        }

        public void Them(TaiKhoan taiKhoan)
        {
            lock (XmlStore.Khoa)
            {
                var doc = _store.Doc(TenFile);
                doc.Root!.Add(ChuyenSangXml(taiKhoan));
                _store.Luu(doc, TenFile);
            }
        }

        public bool CapNhat(TaiKhoan taiKhoan)
        {
            lock (XmlStore.Khoa)
            {
                var doc = _store.Doc(TenFile);
                var phanTu = doc.Root!.Elements("TaiKhoan")
                    .FirstOrDefault(e => (string?)e.Attribute("MaTaiKhoan") == taiKhoan.MaTaiKhoan);
                if (phanTu == null)
                {
                    return false;
                }

                phanTu.ReplaceWith(ChuyenSangXml(taiKhoan));
                _store.Luu(doc, TenFile);
                return true;
            }
        }

        // TrangThai, PhaiDoiMatKhau không có trong XML thì lấy giá trị default khai báo trong TaiKhoan.xsd.
        // (bool?) trên XAttribute dùng XmlConvert nên đọc được cả "true" lẫn "1" như xs:boolean
        private static TaiKhoan ChuyenSangDTO(XElement e)
        {
            return new TaiKhoan
            {
                MaTaiKhoan = (string)e.Attribute("MaTaiKhoan")!,
                VaiTro = (string)e.Attribute("VaiTro")!,
                MaKhachHang = (string?)e.Attribute("MaKhachHang"),
                TrangThai = (string?)e.Attribute("TrangThai") ?? TrangThaiTaiKhoan.HoatDong,
                PhaiDoiMatKhau = (bool?)e.Attribute("PhaiDoiMatKhau") ?? false,
                TenDangNhap = (string)e.Element("TenDangNhap")!,
                MatKhauHash = (string)e.Element("MatKhauHash")!,
                Salt = (string)e.Element("Salt")!,
                LyDoKhoa = (string?)e.Element("LyDoKhoa")
            };
        }

        // Chỉ ghi TrangThai / PhaiDoiMatKhau khi khác giá trị default, tài khoản bình thường giữ nguyên dạng cũ
        private static XElement ChuyenSangXml(TaiKhoan tk)
        {
            var biKhoa = tk.TrangThai == TrangThaiTaiKhoan.BiKhoa;
            return new XElement("TaiKhoan",
                new XAttribute("MaTaiKhoan", tk.MaTaiKhoan),
                new XAttribute("VaiTro", tk.VaiTro),
                string.IsNullOrEmpty(tk.MaKhachHang) ? null : new XAttribute("MaKhachHang", tk.MaKhachHang),
                biKhoa ? new XAttribute("TrangThai", TrangThaiTaiKhoan.BiKhoa) : null,
                tk.PhaiDoiMatKhau ? new XAttribute("PhaiDoiMatKhau", true) : null,
                new XElement("TenDangNhap", tk.TenDangNhap),
                new XElement("MatKhauHash", tk.MatKhauHash),
                new XElement("Salt", tk.Salt),
                biKhoa && !string.IsNullOrEmpty(tk.LyDoKhoa) ? new XElement("LyDoKhoa", tk.LyDoKhoa) : null);
        }
    }
}
