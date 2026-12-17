using System.Xml.Linq;
using System.Xml.XPath;
using BanSach.DTO;

namespace BanSach.DAL
{
    // Đọc / ghi DonHang.xml. Chi tiết đơn lồng bên trong <DonHang> nên đọc / ghi cùng lúc.
    public class DonHangDAL
    {
        private const string TenFile = "DonHang.xml";
        private readonly XmlStore _store;

        public DonHangDAL(XmlStore store)
        {
            _store = store;
        }

        public List<DonHang> LayTatCa()
        {
            var doc = _store.Doc(TenFile);
            return doc.Root!.Elements("DonHang")
                .Select(ChuyenSangDTO)
                .ToList();
        }

        public DonHang? LayTheoMa(string ma)
        {
            var phanTu = TimPhanTu(_store.Doc(TenFile), ma);
            return phanTu == null ? null : ChuyenSangDTO(phanTu);
        }

        public List<DonHang> LayTheoKhachHang(string maKhachHang)
        {
            var doc = _store.Doc(TenFile);
            return doc.Root!.Elements("DonHang")
                .Where(e => (string?)e.Attribute("MaKhachHang") == maKhachHang)
                .Select(ChuyenSangDTO)
                .ToList();
        }

        // XPath: đếm số đơn có chứa một cuốn sách (dùng để chặn xóa sách đã bán)
        public int DemDonChuaSach(string maSach)
        {
            var doc = _store.Doc(TenFile);
            var bieuThuc = $"count(/DanhSachDonHang/DonHang[ChiTiet/@MaSach={XPathHelper.Literal(maSach)}])";
            return Convert.ToInt32(doc.XPathEvaluate(bieuThuc));
        }

        // XPath: đếm số đơn của một khách có chứa một cuốn sách, lọc thêm theo trạng thái nếu truyền vào
        // (dùng để chỉ cho khách đã nhận sách viết đánh giá)
        public int DemDonCuaKhachCoSach(string maKhachHang, string maSach, string? trangThai = null)
        {
            var doc = _store.Doc(TenFile);
            var dieuKien = $"@MaKhachHang={XPathHelper.Literal(maKhachHang)} and ChiTiet/@MaSach={XPathHelper.Literal(maSach)}";
            if (trangThai != null)
            {
                dieuKien += $" and TrangThai={XPathHelper.Literal(trangThai)}";
            }
            return Convert.ToInt32(doc.XPathEvaluate($"count(/DanhSachDonHang/DonHang[{dieuKien}])"));
        }

        // XPath: số lượt đã dùng một mã khuyến mãi = số đơn CHƯA HỦY có <GiamGia MaKhuyenMai="...">.
        // Truyền maKhachHang để đếm riêng một khách (mã "mỗi khách một lần"); tinhCaDonHuy để chặn xóa mã đã có trong đơn.
        public int DemLuotDungMa(string maKhuyenMai, string? maKhachHang = null, bool tinhCaDonHuy = false)
        {
            var doc = _store.Doc(TenFile);
            var dieuKien = $"GiamGia/@MaKhuyenMai={XPathHelper.Literal(maKhuyenMai)}";
            if (!tinhCaDonHuy)
            {
                dieuKien += $" and TrangThai!={XPathHelper.Literal(TrangThaiDonHang.DaHuy)}";
            }
            if (maKhachHang != null)
            {
                dieuKien += $" and @MaKhachHang={XPathHelper.Literal(maKhachHang)}";
            }
            return Convert.ToInt32(doc.XPathEvaluate($"count(/DanhSachDonHang/DonHang[{dieuKien}])"));
        }

        // LINQ GroupBy: lượt dùng + tổng tiền giảm của từng mã (đơn chưa hủy) và số đơn kể cả đơn hủy, đọc file một lần
        public Dictionary<string, (int LuotDung, int SoDon, decimal TienGiam)> ThongKeTungMa()
        {
            var doc = _store.Doc(TenFile);
            return doc.Root!.Elements("DonHang")
                .Where(e => e.Element("GiamGia") != null)
                .GroupBy(e => (string)e.Element("GiamGia")!.Attribute("MaKhuyenMai")!)
                .ToDictionary(
                    nhom => nhom.Key,
                    nhom =>
                    {
                        var conHieuLuc = nhom.Where(e => (string?)e.Element("TrangThai") != TrangThaiDonHang.DaHuy).ToList();
                        return (conHieuLuc.Count, nhom.Count(), conHieuLuc.Sum(e => (decimal)e.Element("GiamGia")!));
                    });
        }

        // LINQ GroupBy: số đơn (kể cả đơn hủy) giao tới từng khu vực, để chặn xóa khu vực đã có đơn
        public Dictionary<string, int> DemTheoTungKhuVuc()
        {
            var doc = _store.Doc(TenFile);
            return doc.Root!.Elements("DonHang")
                .Select(e => (string?)e.Element("PhiGiao")?.Attribute("MaKhuVuc"))
                .Where(ma => ma != null)
                .GroupBy(ma => ma!)
                .ToDictionary(nhom => nhom.Key, nhom => nhom.Count());
        }

        // XPath: đếm số đơn của một khách hàng (dùng để chặn xóa khách đã mua)
        public int DemTheoKhachHang(string maKhachHang)
        {
            var doc = _store.Doc(TenFile);
            var bieuThuc = $"count(/DanhSachDonHang/DonHang[@MaKhachHang={XPathHelper.Literal(maKhachHang)}])";
            return Convert.ToInt32(doc.XPathEvaluate(bieuThuc));
        }

        // LINQ GroupBy: số đơn của từng khách trong một lần đọc file
        public Dictionary<string, int> DemTheoTungKhachHang()
        {
            var doc = _store.Doc(TenFile);
            return doc.Root!.Elements("DonHang")
                .GroupBy(e => (string)e.Attribute("MaKhachHang")!)
                .ToDictionary(nhom => nhom.Key, nhom => nhom.Count());
        }

        public string TaoMaMoi()
        {
            return XmlStore.TaoMaMoi(_store.Doc(TenFile), "DonHang", "MaDonHang", "DH");
        }

        public void Them(DonHang donHang)
        {
            lock (XmlStore.Khoa)
            {
                var doc = _store.Doc(TenFile);
                doc.Root!.Add(ChuyenSangXml(donHang));
                _store.Luu(doc, TenFile);
            }
        }

        public bool CapNhat(DonHang donHang)
        {
            lock (XmlStore.Khoa)
            {
                var doc = _store.Doc(TenFile);
                var phanTu = TimPhanTu(doc, donHang.MaDonHang);
                if (phanTu == null)
                {
                    return false;
                }

                phanTu.ReplaceWith(ChuyenSangXml(donHang));
                _store.Luu(doc, TenFile);
                return true;
            }
        }

        private static XElement? TimPhanTu(XDocument doc, string ma)
        {
            return doc.Root!.Elements("DonHang")
                .FirstOrDefault(e => (string?)e.Attribute("MaDonHang") == ma);
        }

        private static DonHang ChuyenSangDTO(XElement e)
        {
            return new DonHang
            {
                MaDonHang = (string)e.Attribute("MaDonHang")!,
                MaKhachHang = (string)e.Attribute("MaKhachHang")!,
                NgayDat = (DateTime)e.Element("NgayDat")!,
                TrangThai = (string)e.Element("TrangThai")!,
                NguoiNhan = (string)e.Element("NguoiNhan")!,
                SoDienThoai = (string)e.Element("SoDienThoai")!,
                DiaChiGiao = (string)e.Element("DiaChiGiao")!,
                GhiChu = (string?)e.Element("GhiChu"),
                MaKhuyenMai = (string?)e.Element("GiamGia")?.Attribute("MaKhuyenMai"),
                GiamGia = (decimal?)e.Element("GiamGia") ?? 0,
                MaKhuVuc = (string?)e.Element("PhiGiao")?.Attribute("MaKhuVuc"),
                PhiGiao = (decimal?)e.Element("PhiGiao") ?? 0,
                ChiTiet = e.Elements("ChiTiet")
                    .Select(ct => new ChiTietDonHang
                    {
                        MaSach = (string)ct.Attribute("MaSach")!,
                        SoLuong = (int)ct.Element("SoLuong")!,
                        DonGia = (decimal)ct.Element("DonGia")!
                    })
                    .ToList(),
                // Đơn cũ không có <LichSu>: Elements() trên null-conditional trả rỗng
                LichSu = (e.Element("LichSu")?.Elements("Buoc") ?? Enumerable.Empty<XElement>())
                    .Select(b => new BuocDonHang
                    {
                        TrangThai = (string)b.Attribute("TrangThai")!,
                        ThoiGian = (DateTime)b.Attribute("ThoiGian")!,
                        MaTaiKhoan = (string)b.Attribute("MaTaiKhoan")!,
                        GhiChu = string.IsNullOrEmpty(b.Value) ? null : b.Value
                    })
                    .ToList()
            };
        }

        // NgayDat ghi dạng yyyy-MM-ddTHH:mm:ss (giờ địa phương, không kèm múi giờ) cho dễ đọc và khớp xs:dateTime
        private static XElement ChuyenSangXml(DonHang dh)
        {
            return new XElement("DonHang",
                new XAttribute("MaDonHang", dh.MaDonHang),
                new XAttribute("MaKhachHang", dh.MaKhachHang),
                new XElement("NgayDat", dh.NgayDat.ToString("yyyy-MM-dd'T'HH:mm:ss")),
                new XElement("TrangThai", dh.TrangThai),
                new XElement("NguoiNhan", dh.NguoiNhan),
                new XElement("SoDienThoai", dh.SoDienThoai),
                new XElement("DiaChiGiao", dh.DiaChiGiao),
                string.IsNullOrEmpty(dh.GhiChu) ? null : new XElement("GhiChu", dh.GhiChu),
                string.IsNullOrEmpty(dh.MaKhuyenMai) || dh.GiamGia <= 0
                    ? null
                    : new XElement("GiamGia", new XAttribute("MaKhuyenMai", dh.MaKhuyenMai), dh.GiamGia),
                string.IsNullOrEmpty(dh.MaKhuVuc)
                    ? null
                    : new XElement("PhiGiao", new XAttribute("MaKhuVuc", dh.MaKhuVuc), dh.PhiGiao),
                dh.ChiTiet.Select(ct => new XElement("ChiTiet",
                    new XAttribute("MaSach", ct.MaSach),
                    new XElement("SoLuong", ct.SoLuong),
                    new XElement("DonGia", ct.DonGia))),
                dh.LichSu.Count == 0
                    ? null
                    : new XElement("LichSu", dh.LichSu.Select(b => new XElement("Buoc",
                        new XAttribute("TrangThai", b.TrangThai),
                        new XAttribute("ThoiGian", b.ThoiGian.ToString("yyyy-MM-dd'T'HH:mm:ss")),
                        new XAttribute("MaTaiKhoan", b.MaTaiKhoan),
                        b.GhiChu ?? string.Empty))));
        }
    }
}
