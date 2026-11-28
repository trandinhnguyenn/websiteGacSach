using System.Xml.Linq;
using System.Xml.XPath;
using BanSach.DTO;

namespace BanSach.DAL
{
    // Đọc / ghi DanhGia.xml. Điểm trung bình tính thẳng bằng XPath count() / sum() trên file.
    public class DanhGiaDAL
    {
        private const string TenFile = "DanhGia.xml";
        private readonly XmlStore _store;

        public DanhGiaDAL(XmlStore store)
        {
            _store = store;
        }

        public List<DanhGia> LayTatCa()
        {
            var doc = _store.Doc(TenFile);
            return doc.Root!.Elements("DanhGia")
                .Select(ChuyenSangDTO)
                .ToList();
        }

        public DanhGia? LayTheoMa(string ma)
        {
            var phanTu = TimPhanTu(_store.Doc(TenFile), ma);
            return phanTu == null ? null : ChuyenSangDTO(phanTu);
        }

        // XPath: các đánh giá của một cuốn sách
        public List<DanhGia> LayTheoSach(string maSach)
        {
            var doc = _store.Doc(TenFile);
            var bieuThuc = $"/DanhSachDanhGia/DanhGia[@MaSach={XPathHelper.Literal(maSach)}]";
            return doc.XPathSelectElements(bieuThuc).Select(ChuyenSangDTO).ToList();
        }

        // XPath với 2 điều kiện: đánh giá của một khách cho một cuốn sách (tối đa 1, XSD đã ràng buộc unique)
        public DanhGia? LayCuaKhach(string maSach, string maKhachHang)
        {
            var doc = _store.Doc(TenFile);
            var bieuThuc = $"/DanhSachDanhGia/DanhGia[@MaSach={XPathHelper.Literal(maSach)} and @MaKhachHang={XPathHelper.Literal(maKhachHang)}]";
            var phanTu = doc.XPathSelectElement(bieuThuc);
            return phanTu == null ? null : ChuyenSangDTO(phanTu);
        }

        // Tóm tắt bằng XPath: count() từng mức sao, sum(SoSao) / count() ra điểm trung bình.
        // Chỉ tính đánh giá đang hiện (TrangThai = 'Hien').
        public TomTatDanhGia TomTatTheoSach(string maSach)
        {
            var doc = _store.Doc(TenFile);
            var loc = $"/DanhSachDanhGia/DanhGia[@MaSach={XPathHelper.Literal(maSach)} and TrangThai='Hien']";

            var tomTat = new TomTatDanhGia
            {
                SoDanhGia = Convert.ToInt32(doc.XPathEvaluate($"count({loc})"))
            };
            for (var sao = 1; sao <= 5; sao++)
            {
                tomTat.PhanBo[sao - 1] = Convert.ToInt32(doc.XPathEvaluate($"count({loc}[SoSao={sao}])"));
            }
            if (tomTat.SoDanhGia > 0)
            {
                var tong = Convert.ToDouble(doc.XPathEvaluate($"sum({loc}/SoSao)"));
                tomTat.DiemTrungBinh = Math.Round(tong / tomTat.SoDanhGia, 1);
            }
            return tomTat;
        }

        // LINQ GroupBy: điểm trung bình + số đánh giá của mọi sách trong một lần đọc file (dùng cho thẻ sách)
        public Dictionary<string, (double Diem, int So)> TomTatTungSach()
        {
            var doc = _store.Doc(TenFile);
            return doc.Root!.Elements("DanhGia")
                .Where(e => (string?)e.Element("TrangThai") == TrangThaiDanhGia.Hien)
                .GroupBy(e => (string)e.Attribute("MaSach")!)
                .ToDictionary(
                    nhom => nhom.Key,
                    nhom => (Math.Round(nhom.Average(e => (int)e.Element("SoSao")!), 1), nhom.Count()));
        }

        public string TaoMaMoi()
        {
            return XmlStore.TaoMaMoi(_store.Doc(TenFile), "DanhGia", "MaDanhGia", "DG");
        }

        public void Them(DanhGia danhGia)
        {
            lock (XmlStore.Khoa)
            {
                var doc = _store.Doc(TenFile);
                doc.Root!.Add(ChuyenSangXml(danhGia));
                _store.Luu(doc, TenFile);
            }
        }

        public bool CapNhat(DanhGia danhGia)
        {
            lock (XmlStore.Khoa)
            {
                var doc = _store.Doc(TenFile);
                var phanTu = TimPhanTu(doc, danhGia.MaDanhGia);
                if (phanTu == null)
                {
                    return false;
                }

                phanTu.ReplaceWith(ChuyenSangXml(danhGia));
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
            return doc.Root!.Elements("DanhGia")
                .FirstOrDefault(e => (string?)e.Attribute("MaDanhGia") == ma);
        }

        private static DanhGia ChuyenSangDTO(XElement e)
        {
            return new DanhGia
            {
                MaDanhGia = (string)e.Attribute("MaDanhGia")!,
                MaSach = (string)e.Attribute("MaSach")!,
                MaKhachHang = (string)e.Attribute("MaKhachHang")!,
                SoSao = (int)e.Element("SoSao")!,
                NoiDung = (string?)e.Element("NoiDung"),
                NgayViet = (DateTime)e.Element("NgayViet")!,
                NgaySua = (DateTime?)e.Element("NgaySua"),
                TrangThai = (string)e.Element("TrangThai")!
            };
        }

        // Thứ tự element phải đúng xs:sequence trong DanhGia.xsd
        private static XElement ChuyenSangXml(DanhGia dg)
        {
            return new XElement("DanhGia",
                new XAttribute("MaDanhGia", dg.MaDanhGia),
                new XAttribute("MaSach", dg.MaSach),
                new XAttribute("MaKhachHang", dg.MaKhachHang),
                new XElement("SoSao", dg.SoSao),
                string.IsNullOrEmpty(dg.NoiDung) ? null : new XElement("NoiDung", dg.NoiDung),
                new XElement("NgayViet", dg.NgayViet.ToString("yyyy-MM-dd'T'HH:mm:ss")),
                dg.NgaySua.HasValue ? new XElement("NgaySua", dg.NgaySua.Value.ToString("yyyy-MM-dd'T'HH:mm:ss")) : null,
                new XElement("TrangThai", dg.TrangThai));
        }
    }
}
