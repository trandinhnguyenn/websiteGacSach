using System.Xml.Linq;
using System.Xml.XPath;
using BanSach.DTO;

namespace BanSach.DAL
{
    // Đọc / ghi PhieuNhap.xml. Chi tiết lồng trong <PhieuNhap> nên đọc / ghi cùng lúc.
    public class PhieuNhapDAL
    {
        private const string TenFile = "PhieuNhap.xml";
        private readonly XmlStore _store;

        public PhieuNhapDAL(XmlStore store)
        {
            _store = store;
        }

        public List<PhieuNhap> LayTatCa()
        {
            return _store.Doc(TenFile).Root!.Elements("PhieuNhap")
                .Select(ChuyenSangDTO)
                .ToList();
        }

        public PhieuNhap? LayTheoMa(string ma)
        {
            var phanTu = TimPhanTu(_store.Doc(TenFile), ma);
            return phanTu == null ? null : ChuyenSangDTO(phanTu);
        }

        // XPath: số phiếu có chứa một cuốn sách (chặn xóa sách đã từng nhập)
        public int DemPhieuChuaSach(string maSach)
        {
            var bieuThuc = $"count(/DanhSachPhieuNhap/PhieuNhap[ChiTiet/@MaSach={XPathHelper.Literal(maSach)}])";
            return Convert.ToInt32(_store.Doc(TenFile).XPathEvaluate(bieuThuc));
        }

        // XPath: các nhà cung cấp đã từng nhập, không trùng. Lấy NhaCungCap của phiếu mà không có phiếu nào
        // ĐỨNG TRƯỚC cùng tên (preceding-sibling) = lần xuất hiện đầu tiên của mỗi tên.
        public List<string> LayNhaCungCap()
        {
            var bieuThuc = "/DanhSachPhieuNhap/PhieuNhap[not(NhaCungCap = preceding-sibling::PhieuNhap/NhaCungCap)]/NhaCungCap";
            return _store.Doc(TenFile).XPathSelectElements(bieuThuc).Select(e => e.Value).OrderBy(t => t).ToList();
        }

        public string TaoMaMoi()
        {
            return XmlStore.TaoMaMoi(_store.Doc(TenFile), "PhieuNhap", "MaPhieuNhap", "PN");
        }

        public void Them(PhieuNhap phieu)
        {
            lock (XmlStore.Khoa)
            {
                var doc = _store.Doc(TenFile);
                doc.Root!.Add(ChuyenSangXml(phieu));
                _store.Luu(doc, TenFile);
            }
        }

        public bool CapNhat(PhieuNhap phieu)
        {
            lock (XmlStore.Khoa)
            {
                var doc = _store.Doc(TenFile);
                var phanTu = TimPhanTu(doc, phieu.MaPhieuNhap);
                if (phanTu == null)
                {
                    return false;
                }

                phanTu.ReplaceWith(ChuyenSangXml(phieu));
                _store.Luu(doc, TenFile);
                return true;
            }
        }

        private static XElement? TimPhanTu(XDocument doc, string ma)
        {
            return doc.Root!.Elements("PhieuNhap")
                .FirstOrDefault(e => (string?)e.Attribute("MaPhieuNhap") == ma);
        }

        private static PhieuNhap ChuyenSangDTO(XElement e)
        {
            var huy = e.Element("Huy");
            return new PhieuNhap
            {
                MaPhieuNhap = (string)e.Attribute("MaPhieuNhap")!,
                NgayNhap = (DateTime)e.Element("NgayNhap")!,
                NhaCungCap = (string)e.Element("NhaCungCap")!,
                NguoiLap = (string)e.Element("NguoiLap")!,
                GhiChu = (string?)e.Element("GhiChu"),
                TrangThai = (string)e.Element("TrangThai")!,
                NgayHuy = (DateTime?)huy?.Element("NgayHuy"),
                NguoiHuy = (string?)huy?.Element("NguoiHuy"),
                LyDoHuy = (string?)huy?.Element("LyDo"),
                ChiTiet = e.Elements("ChiTiet")
                    .Select(ct => new ChiTietPhieuNhap
                    {
                        MaSach = (string)ct.Attribute("MaSach")!,
                        SoLuong = (int)ct.Element("SoLuong")!,
                        GiaNhap = (decimal)ct.Element("GiaNhap")!
                    })
                    .ToList()
            };
        }

        // Thứ tự element phải đúng xs:sequence trong PhieuNhap.xsd
        private static XElement ChuyenSangXml(PhieuNhap p)
        {
            const string DinhDang = "yyyy-MM-dd'T'HH:mm:ss";
            return new XElement("PhieuNhap",
                new XAttribute("MaPhieuNhap", p.MaPhieuNhap),
                new XElement("NgayNhap", p.NgayNhap.ToString(DinhDang)),
                new XElement("NhaCungCap", p.NhaCungCap),
                new XElement("NguoiLap", p.NguoiLap),
                string.IsNullOrEmpty(p.GhiChu) ? null : new XElement("GhiChu", p.GhiChu),
                new XElement("TrangThai", p.TrangThai),
                p.NgayHuy.HasValue
                    ? new XElement("Huy",
                        new XElement("NgayHuy", p.NgayHuy.Value.ToString(DinhDang)),
                        new XElement("NguoiHuy", p.NguoiHuy),
                        new XElement("LyDo", p.LyDoHuy))
                    : null,
                p.ChiTiet.Select(ct => new XElement("ChiTiet",
                    new XAttribute("MaSach", ct.MaSach),
                    new XElement("SoLuong", ct.SoLuong),
                    new XElement("GiaNhap", ct.GiaNhap))));
        }
    }
}
