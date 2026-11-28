using System.Xml.Linq;
using System.Xml.XPath;
using BanSach.DTO;

namespace BanSach.DAL
{
    // Đọc / ghi KhuyenMai.xml. Số lượt đã dùng không lưu ở đây mà đếm trong DonHang.xml (DonHangDAL.DemLuotDungMa).
    public class KhuyenMaiDAL
    {
        private const string TenFile = "KhuyenMai.xml";
        private readonly XmlStore _store;

        public KhuyenMaiDAL(XmlStore store)
        {
            _store = store;
        }

        public List<KhuyenMai> LayTatCa()
        {
            var doc = _store.Doc(TenFile);
            return doc.Root!.Elements("KhuyenMai")
                .Select(ChuyenSangDTO)
                .ToList();
        }

        // XPath tìm theo khóa
        public KhuyenMai? LayTheoMa(string ma)
        {
            var phanTu = _store.Doc(TenFile)
                .XPathSelectElement($"/DanhSachKhuyenMai/KhuyenMai[@MaKhuyenMai={XPathHelper.Literal(ma)}]");
            return phanTu == null ? null : ChuyenSangDTO(phanTu);
        }

        // XPath: mã đang bật và ngày hôm nay nằm trong [NgayBatDau, NgayKetThuc].
        // XPath 1.0 không so sánh ngày được, nên đổi "2026-11-28" thành số 20261128 bằng translate() rồi so số.
        public List<KhuyenMai> LayDangTrongHan(DateTime ngay)
        {
            var homNay = ngay.ToString("yyyyMMdd");
            var bieuThuc = "/DanhSachKhuyenMai/KhuyenMai[(HoatDong='true' or HoatDong='1')"
                + $" and translate(NgayBatDau, '-', '') <= {homNay}"
                + $" and translate(NgayKetThuc, '-', '') >= {homNay}]";
            return _store.Doc(TenFile).XPathSelectElements(bieuThuc).Select(ChuyenSangDTO).ToList();
        }

        public void Them(KhuyenMai km)
        {
            lock (XmlStore.Khoa)
            {
                var doc = _store.Doc(TenFile);
                doc.Root!.Add(ChuyenSangXml(km));
                _store.Luu(doc, TenFile);
            }
        }

        public bool CapNhat(KhuyenMai km)
        {
            lock (XmlStore.Khoa)
            {
                var doc = _store.Doc(TenFile);
                var phanTu = TimPhanTu(doc, km.MaKhuyenMai);
                if (phanTu == null)
                {
                    return false;
                }

                phanTu.ReplaceWith(ChuyenSangXml(km));
                _store.Luu(doc, TenFile);
                return true;
            }
        }

        public bool Xoa(string ma)
        {
            lock (XmlStore.Khoa)
            {
                var doc = _store.Doc(TenFile);
                var phanTu = TimPhanTu(doc, ma);
                if (phanTu == null)
                {
                    return false;
                }

                phanTu.Remove();
                _store.Luu(doc, TenFile);
                return true;
            }
        }

        private static XElement? TimPhanTu(XDocument doc, string ma)
        {
            return doc.Root!.Elements("KhuyenMai")
                .FirstOrDefault(e => (string?)e.Attribute("MaKhuyenMai") == ma);
        }

        private static KhuyenMai ChuyenSangDTO(XElement e)
        {
            return new KhuyenMai
            {
                MaKhuyenMai = (string)e.Attribute("MaKhuyenMai")!,
                MoTa = (string)e.Element("MoTa")!,
                GiamPhanTram = (int?)e.Element("GiamPhanTram"),
                GiamToiDa = (decimal?)e.Element("GiamToiDa"),
                GiamSoTien = (decimal?)e.Element("GiamSoTien"),
                DonToiThieu = (decimal?)e.Element("DonToiThieu"),
                NgayBatDau = (DateTime)e.Element("NgayBatDau")!,
                NgayKetThuc = (DateTime)e.Element("NgayKetThuc")!,
                SoLuotToiDa = (int?)e.Element("SoLuotToiDa"),
                MoiKhachMotLan = (bool)e.Element("MoiKhachMotLan")!,
                HoatDong = (bool)e.Element("HoatDong")!
            };
        }

        // Thứ tự element phải đúng xs:sequence / xs:choice trong KhuyenMai.xsd
        private static XElement ChuyenSangXml(KhuyenMai km)
        {
            return new XElement("KhuyenMai",
                new XAttribute("MaKhuyenMai", km.MaKhuyenMai),
                new XElement("MoTa", km.MoTa),
                km.GiamPhanTram.HasValue ? new XElement("GiamPhanTram", km.GiamPhanTram.Value) : null,
                km.GiamPhanTram.HasValue && km.GiamToiDa.HasValue ? new XElement("GiamToiDa", km.GiamToiDa.Value) : null,
                km.GiamPhanTram.HasValue ? null : new XElement("GiamSoTien", km.GiamSoTien ?? 0),
                km.DonToiThieu.HasValue ? new XElement("DonToiThieu", km.DonToiThieu.Value) : null,
                new XElement("NgayBatDau", km.NgayBatDau.ToString("yyyy-MM-dd")),
                new XElement("NgayKetThuc", km.NgayKetThuc.ToString("yyyy-MM-dd")),
                km.SoLuotToiDa.HasValue ? new XElement("SoLuotToiDa", km.SoLuotToiDa.Value) : null,
                new XElement("MoiKhachMotLan", km.MoiKhachMotLan ? "true" : "false"),
                new XElement("HoatDong", km.HoatDong ? "true" : "false"));
        }
    }
}
