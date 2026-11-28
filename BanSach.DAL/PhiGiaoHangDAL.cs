using System.Xml.Linq;
using System.Xml.XPath;
using BanSach.DTO;

namespace BanSach.DAL
{
    // Đọc / ghi PhiGiaoHang.xml: các khu vực giao + attribute MienPhiTu trên phần tử gốc
    public class PhiGiaoHangDAL
    {
        private const string TenFile = "PhiGiaoHang.xml";
        private readonly XmlStore _store;

        public PhiGiaoHangDAL(XmlStore store)
        {
            _store = store;
        }

        public BangPhiGiao LayBang()
        {
            var doc = _store.Doc(TenFile);
            return new BangPhiGiao
            {
                MienPhiTu = (decimal?)doc.Root!.Attribute("MienPhiTu"),
                TinhThanh = doc.Root.Elements("TinhThanh")
                    .Select(e => new TinhThanh { MaTinh = (string)e.Attribute("MaTinh")!, TenTinh = e.Value })
                    .ToList(),
                KhuVuc = doc.Root.Elements("KhuVuc").Select(ChuyenSangDTO).ToList()
            };
        }

        // XPath tìm theo khóa
        public KhuVucGiao? LayKhuVuc(string ma)
        {
            var phanTu = _store.Doc(TenFile)
                .XPathSelectElement($"/BangPhiGiaoHang/KhuVuc[@MaKhuVuc={XPathHelper.Literal(ma)}]");
            return phanTu == null ? null : ChuyenSangDTO(phanTu);
        }

        // XPath: có khu vực khác (khác maBoQua) trùng tên không. XSD cũng chặn (xs:unique), ở đây để báo lỗi dễ hiểu hơn.
        public bool TrungTen(string ten, string? maBoQua)
        {
            var dieuKien = $"TenKhuVuc={XPathHelper.Literal(ten)}";
            if (maBoQua != null)
            {
                dieuKien += $" and @MaKhuVuc!={XPathHelper.Literal(maBoQua)}";
            }
            return Convert.ToBoolean(_store.Doc(TenFile).XPathEvaluate($"count(/BangPhiGiaoHang/KhuVuc[{dieuKien}]) > 0"));
        }

        public string TaoMaMoi()
        {
            return XmlStore.TaoMaMoi(_store.Doc(TenFile), "KhuVuc", "MaKhuVuc", "KV");
        }

        public void Them(KhuVucGiao kv)
        {
            lock (XmlStore.Khoa)
            {
                var doc = _store.Doc(TenFile);
                doc.Root!.Add(ChuyenSangXml(kv));
                _store.Luu(doc, TenFile);
            }
        }

        public bool CapNhat(KhuVucGiao kv)
        {
            lock (XmlStore.Khoa)
            {
                var doc = _store.Doc(TenFile);
                var phanTu = TimPhanTu(doc, kv.MaKhuVuc);
                if (phanTu == null)
                {
                    return false;
                }

                phanTu.ReplaceWith(ChuyenSangXml(kv));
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

        // null thì bỏ attribute (SetAttributeValue với null = xóa attribute)
        public void DatMienPhiTu(decimal? mienPhiTu)
        {
            lock (XmlStore.Khoa)
            {
                var doc = _store.Doc(TenFile);
                doc.Root!.SetAttributeValue("MienPhiTu", mienPhiTu);
                _store.Luu(doc, TenFile);
            }
        }

        private static XElement? TimPhanTu(XDocument doc, string ma)
        {
            return doc.Root!.Elements("KhuVuc")
                .FirstOrDefault(e => (string?)e.Attribute("MaKhuVuc") == ma);
        }

        private static KhuVucGiao ChuyenSangDTO(XElement e)
        {
            return new KhuVucGiao
            {
                MaKhuVuc = (string)e.Attribute("MaKhuVuc")!,
                TenKhuVuc = (string)e.Element("TenKhuVuc")!,
                MoTa = (string?)e.Element("MoTa"),
                PhiGiao = (decimal)e.Element("PhiGiao")!,
                SoNgayToiThieu = (int)e.Element("SoNgayToiThieu")!,
                SoNgayToiDa = (int)e.Element("SoNgayToiDa")!,
                HoatDong = (bool)e.Element("HoatDong")!,
                PhamVi = e.Elements("PhamVi").Select(pv => (string)pv.Attribute("MaTinh")!).ToList()
            };
        }

        // Thứ tự element phải đúng xs:sequence trong PhiGiaoHang.xsd
        private static XElement ChuyenSangXml(KhuVucGiao kv)
        {
            return new XElement("KhuVuc",
                new XAttribute("MaKhuVuc", kv.MaKhuVuc),
                new XElement("TenKhuVuc", kv.TenKhuVuc),
                string.IsNullOrEmpty(kv.MoTa) ? null : new XElement("MoTa", kv.MoTa),
                new XElement("PhiGiao", kv.PhiGiao),
                new XElement("SoNgayToiThieu", kv.SoNgayToiThieu),
                new XElement("SoNgayToiDa", kv.SoNgayToiDa),
                new XElement("HoatDong", kv.HoatDong ? "true" : "false"),
                kv.PhamVi.Select(ma => new XElement("PhamVi", new XAttribute("MaTinh", ma))));
        }
    }
}
