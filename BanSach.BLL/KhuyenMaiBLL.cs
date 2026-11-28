using System.Globalization;
using System.Text.RegularExpressions;
using BanSach.DAL;
using BanSach.DTO;

namespace BanSach.BLL
{
    // Mã khuyến mãi: admin tạo / sửa / tắt; khách nhập lúc đặt hàng.
    // Lượt dùng đếm thẳng trong DonHang.xml nên đơn bị hủy tự trả lại lượt, không có bộ đếm nào bị lệch.
    public class KhuyenMaiBLL
    {
        // Cùng mẫu với MaKhuyenMaiType trong KhuyenMai.xsd
        private static readonly Regex MauMa = new Regex("^[A-Z0-9]{4,20}$", RegexOptions.CultureInvariant);
        private static readonly CultureInfo TiengViet = CultureInfo.GetCultureInfo("vi-VN");

        private readonly KhuyenMaiDAL _khuyenMaiDal;
        private readonly DonHangDAL _donHangDal;
        private readonly NhatKyBLL _nhatKy;

        public KhuyenMaiBLL(KhuyenMaiDAL khuyenMaiDal, DonHangDAL donHangDal, NhatKyBLL nhatKy)
        {
            _khuyenMaiDal = khuyenMaiDal;
            _donHangDal = donHangDal;
            _nhatKy = nhatKy;
        }

        // "chaobanmoi " -> "CHAOBANMOI"
        public static string ChuanHoaMa(string? ma)
        {
            return (ma ?? string.Empty).Trim().ToUpperInvariant();
        }

        // =====================================================================
        // Phía khách hàng
        // =====================================================================

        // Áp một mã vào số tiền hàng của khách. Sai điều kiện nào thì báo đúng điều kiện đó.
        // DonHangBLL gọi lại hàm này trong khóa ghi lúc đặt hàng để lượt dùng không bị vượt khi 2 khách đặt cùng lúc.
        public (KhuyenMai KhuyenMai, decimal GiamGia) ApDung(string? maNhap, decimal tamTinh, string maKhachHang, DateTime ngay)
        {
            var ma = ChuanHoaMa(maNhap);
            if (!MauMa.IsMatch(ma))
            {
                throw new LoiNghiepVuException(LoaiLoi.KhongHopLe, "Mã khuyến mãi gồm 4–20 chữ cái không dấu hoặc chữ số");
            }

            var km = _khuyenMaiDal.LayTheoMa(ma)
                ?? throw new LoiNghiepVuException(LoaiLoi.KhongHopLe, $"Mã {ma} không tồn tại");

            var lyDo = LyDoKhongDungDuoc(km, tamTinh, maKhachHang, ngay.Date);
            if (lyDo != null)
            {
                throw new LoiNghiepVuException(LoaiLoi.KhongHopLe, lyDo);
            }
            return (km, TinhTienGiam(km, tamTinh));
        }

        public KetQuaApDungMa XemTruoc(string? ma, decimal tamTinh, NguoiThucHien nguoi)
        {
            var maKhach = LayMaKhach(nguoi);
            if (tamTinh <= 0)
            {
                throw new LoiNghiepVuException(LoaiLoi.KhongHopLe, "Giỏ hàng đang trống");
            }

            var (km, giam) = ApDung(ma, tamTinh, maKhach, DateTime.Now);
            return new KetQuaApDungMa
            {
                MaKhuyenMai = km.MaKhuyenMai,
                MoTa = km.MoTa,
                TamTinh = tamTinh,
                GiamGia = giam,
                TongTien = tamTinh - giam
            };
        }

        // Các mã đang trong hạn, kèm cho biết giỏ hiện tại dùng được mã nào và giảm bao nhiêu.
        // Mã dùng được đứng trước, giảm nhiều đứng trước.
        public List<KhuyenMaiChoGio> LayChoGio(decimal tamTinh, NguoiThucHien nguoi)
        {
            var maKhach = LayMaKhach(nguoi);
            var homNay = DateTime.Today;
            return _khuyenMaiDal.LayDangTrongHan(homNay)
                .Select(km =>
                {
                    var lyDo = tamTinh <= 0 ? "Giỏ hàng đang trống" : LyDoKhongDungDuoc(km, tamTinh, maKhach, homNay);
                    return new KhuyenMaiChoGio
                    {
                        MaKhuyenMai = km.MaKhuyenMai,
                        MoTa = km.MoTa,
                        NgayKetThuc = km.NgayKetThuc,
                        ApDungDuoc = lyDo == null,
                        LyDo = lyDo,
                        GiamGia = lyDo == null ? TinhTienGiam(km, tamTinh) : 0
                    };
                })
                // Mã "mỗi khách một lần" khách đã dùng rồi thì thôi không hiện nữa
                .Where(x => !(x.LyDo?.StartsWith("Bạn đã dùng") ?? false))
                .OrderByDescending(x => x.ApDungDuoc)
                .ThenByDescending(x => x.GiamGia)
                .ThenBy(x => x.NgayKetThuc)
                .ToList();
        }

        private static string LayMaKhach(NguoiThucHien nguoi)
        {
            if (nguoi.VaiTro != VaiTro.KhachHang || string.IsNullOrEmpty(nguoi.MaKhachHang))
            {
                throw new LoiNghiepVuException(LoaiLoi.KhongCoQuyen, "Chỉ tài khoản khách hàng mới dùng mã khuyến mãi");
            }
            return nguoi.MaKhachHang;
        }

        // null = dùng được
        private string? LyDoKhongDungDuoc(KhuyenMai km, decimal tamTinh, string maKhachHang, DateTime homNay)
        {
            var ma = km.MaKhuyenMai;
            if (!km.HoatDong)
            {
                return $"Mã {ma} đang tạm ngưng";
            }
            if (homNay < km.NgayBatDau.Date)
            {
                return $"Mã {ma} áp dụng từ ngày {Ngay(km.NgayBatDau)}";
            }
            if (homNay > km.NgayKetThuc.Date)
            {
                return $"Mã {ma} đã hết hạn ngày {Ngay(km.NgayKetThuc)}";
            }
            if (km.SoLuotToiDa.HasValue && _donHangDal.DemLuotDungMa(ma) >= km.SoLuotToiDa.Value)
            {
                return $"Mã {ma} đã hết lượt dùng";
            }
            if (km.MoiKhachMotLan && _donHangDal.DemLuotDungMa(ma, maKhachHang) > 0)
            {
                return $"Bạn đã dùng mã {ma} rồi, mỗi khách chỉ dùng một lần";
            }
            if (km.DonToiThieu.HasValue && tamTinh < km.DonToiThieu.Value)
            {
                return $"Mã {ma} cần đơn từ {Tien(km.DonToiThieu.Value)}, mua thêm {Tien(km.DonToiThieu.Value - tamTinh)} để dùng";
            }
            return null;
        }

        // Phần trăm: làm tròn xuống tới đồng, không quá mức giảm tối đa. Số tiền: không quá tiền hàng.
        private static decimal TinhTienGiam(KhuyenMai km, decimal tamTinh)
        {
            decimal giam;
            if (km.GiamPhanTram.HasValue)
            {
                giam = Math.Floor(tamTinh * km.GiamPhanTram.Value / 100m);
                if (km.GiamToiDa.HasValue)
                {
                    giam = Math.Min(giam, km.GiamToiDa.Value);
                }
            }
            else
            {
                giam = km.GiamSoTien ?? 0;
            }
            return Math.Max(0, Math.Min(giam, tamTinh));
        }

        // =====================================================================
        // Phía quản trị
        // =====================================================================

        // Đang chạy trước, rồi chưa bắt đầu, còn lại xếp theo ngày kết thúc mới nhất
        public List<KhuyenMaiQuanTri> LayDanhSachQuanTri()
        {
            var thongKe = _donHangDal.ThongKeTungMa();
            var homNay = DateTime.Today;
            int ThuTu(string tt) => tt switch
            {
                TinhTrangKhuyenMai.DangChay => 0,
                TinhTrangKhuyenMai.ChuaBatDau => 1,
                _ => 2
            };

            return _khuyenMaiDal.LayTatCa()
                .Select(km => ChuyenSangQuanTri(km, thongKe.GetValueOrDefault(km.MaKhuyenMai), homNay))
                .OrderBy(km => ThuTu(km.TinhTrang))
                .ThenByDescending(km => km.NgayKetThuc)
                .ThenBy(km => km.MaKhuyenMai)
                .ToList();
        }

        public KhuyenMaiQuanTri Them(KhuyenMaiYeuCau yeuCau, NguoiThucHien nguoi)
        {
            ChiAdmin(nguoi);
            var ma = ChuanHoaMa(yeuCau.MaKhuyenMai);
            var km = KiemTraVaTao(ma, yeuCau, kiemTraMa: true);

            lock (XmlStore.Khoa)
            {
                if (_khuyenMaiDal.LayTheoMa(ma) != null)
                {
                    throw LoiNghiepVuException.XungDot($"Mã {ma} đã có, chọn mã khác");
                }
                _khuyenMaiDal.Them(km);
            }

            _nhatKy.Ghi(nguoi, HanhDongNhatKy.Them, DoiTuongNhatKy.KhuyenMai, ma, $"Thêm mã khuyến mãi {ma}: {MoTaGiam(km)}");
            return LayMotQuanTri(ma);
        }

        // Mã là khóa (đã in lên tờ rơi, đã lưu trong đơn) nên không đổi được; muốn đổi thì tạo mã mới.
        // Đổi mức giảm không ảnh hưởng đơn cũ vì số tiền giảm đã chốt trong DonHang.xml.
        public KhuyenMaiQuanTri CapNhat(string ma, KhuyenMaiYeuCau yeuCau, NguoiThucHien nguoi)
        {
            ChiAdmin(nguoi);
            ma = ChuanHoaMa(ma);
            var moi = KiemTraVaTao(ma, yeuCau, kiemTraMa: false);

            KhuyenMai cu;
            lock (XmlStore.Khoa)
            {
                cu = _khuyenMaiDal.LayTheoMa(ma)
                    ?? throw LoiNghiepVuException.KhongTimThay($"Không tìm thấy mã {ma}");
                _khuyenMaiDal.CapNhat(moi);
            }

            var thayDoi = ThayDoi.MoTa(
                ("MoTa", cu.MoTa, moi.MoTa),
                ("Giam", MoTaGiam(cu), MoTaGiam(moi)),
                ("DonToiThieu", cu.DonToiThieu, moi.DonToiThieu),
                ("NgayBatDau", Ngay(cu.NgayBatDau), Ngay(moi.NgayBatDau)),
                ("NgayKetThuc", Ngay(cu.NgayKetThuc), Ngay(moi.NgayKetThuc)),
                ("SoLuotToiDa", cu.SoLuotToiDa, moi.SoLuotToiDa),
                ("MoiKhachMotLan", cu.MoiKhachMotLan, moi.MoiKhachMotLan),
                ("HoatDong", cu.HoatDong, moi.HoatDong));
            _nhatKy.Ghi(nguoi, HanhDongNhatKy.Sua, DoiTuongNhatKy.KhuyenMai, ma,
                $"Sửa mã {ma}: {(thayDoi.Length > 0 ? thayDoi : "không đổi gì")}");
            return LayMotQuanTri(ma);
        }

        // Mã đã nằm trong đơn (kể cả đơn hủy) thì không xóa, để hóa đơn cũ còn tra được mã; tắt mã thay vì xóa
        public void Xoa(string ma, NguoiThucHien nguoi)
        {
            ChiAdmin(nguoi);
            ma = ChuanHoaMa(ma);
            lock (XmlStore.Khoa)
            {
                var km = _khuyenMaiDal.LayTheoMa(ma)
                    ?? throw LoiNghiepVuException.KhongTimThay($"Không tìm thấy mã {ma}");
                var soDon = _donHangDal.DemLuotDungMa(ma, tinhCaDonHuy: true);
                if (soDon > 0)
                {
                    throw LoiNghiepVuException.XungDot(
                        $"Mã {ma} đã dùng trong {soDon} đơn nên không xóa được. Bỏ chọn \"Đang bật\" để ngừng cho khách dùng.");
                }
                _khuyenMaiDal.Xoa(ma);
                _nhatKy.Ghi(nguoi, HanhDongNhatKy.Xoa, DoiTuongNhatKy.KhuyenMai, ma, $"Xóa mã khuyến mãi {ma}: {MoTaGiam(km)}");
            }
        }

        private KhuyenMaiQuanTri LayMotQuanTri(string ma)
        {
            var km = _khuyenMaiDal.LayTheoMa(ma)!;
            return ChuyenSangQuanTri(km, _donHangDal.ThongKeTungMa().GetValueOrDefault(ma), DateTime.Today);
        }

        private static void ChiAdmin(NguoiThucHien nguoi)
        {
            if (nguoi.VaiTro != VaiTro.Admin)
            {
                throw new LoiNghiepVuException(LoaiLoi.KhongCoQuyen, "Chỉ admin mới quản lý được mã khuyến mãi");
            }
        }

        private static KhuyenMai KiemTraVaTao(string ma, KhuyenMaiYeuCau yc, bool kiemTraMa)
        {
            var moTa = ChuanHoa.MotDong(yc.MoTa);
            var kiemTra = new BoKiemTra();
            if (kiemTraMa)
            {
                kiemTra.Them(!MauMa.IsMatch(ma), "Mã gồm 4–20 chữ cái không dấu hoặc chữ số, viết liền (vd CHAOBANMOI, GIAM20K)");
            }
            kiemTra.BatBuoc(moTa, "Mô tả", 200);

            var laPhanTram = yc.KieuGiam == KieuGiamGia.PhanTram;
            kiemTra.Them(!laPhanTram && yc.KieuGiam != KieuGiamGia.SoTien, "Chọn kiểu giảm: theo phần trăm hoặc số tiền");
            if (laPhanTram)
            {
                kiemTra.Them(yc.GiaTriGiam is not { } pt || pt < 1 || pt > 90 || pt != Math.Floor(pt),
                    "Phần trăm giảm là số nguyên từ 1 đến 90");
                kiemTra.Them(yc.GiamToiDa.HasValue && !LaSoTien(yc.GiamToiDa.Value), "Giảm tối đa phải là số tiền nguyên lớn hơn 0");
            }
            else if (yc.KieuGiam == KieuGiamGia.SoTien)
            {
                kiemTra.Them(yc.GiaTriGiam is not { } st || !LaSoTien(st), "Số tiền giảm phải là số nguyên lớn hơn 0");
            }
            kiemTra.Them(yc.DonToiThieu.HasValue && !LaSoTien(yc.DonToiThieu.Value), "Đơn tối thiểu phải là số tiền nguyên lớn hơn 0");
            kiemTra.Them(!yc.NgayBatDau.HasValue, "Chọn ngày bắt đầu");
            kiemTra.Them(!yc.NgayKetThuc.HasValue, "Chọn ngày kết thúc");
            kiemTra.Them(yc.SoLuotToiDa.HasValue && (yc.SoLuotToiDa < 1 || yc.SoLuotToiDa > 1000000), "Số lượt tối đa từ 1 đến 1.000.000");
            kiemTra.NemNeuCoLoi();

            var km = new KhuyenMai
            {
                MaKhuyenMai = ma,
                MoTa = moTa,
                GiamPhanTram = laPhanTram ? (int)yc.GiaTriGiam!.Value : null,
                GiamToiDa = laPhanTram ? yc.GiamToiDa : null,
                GiamSoTien = laPhanTram ? null : yc.GiaTriGiam,
                DonToiThieu = yc.DonToiThieu,
                NgayBatDau = yc.NgayBatDau!.Value.Date,
                NgayKetThuc = yc.NgayKetThuc!.Value.Date,
                SoLuotToiDa = yc.SoLuotToiDa,
                MoiKhachMotLan = yc.MoiKhachMotLan,
                HoatDong = yc.HoatDong
            };

            var loiQuyTac = LoiQuyTac(km);
            if (loiQuyTac.Count > 0)
            {
                throw new LoiNghiepVuException(LoaiLoi.KhongHopLe, "Dữ liệu chưa hợp lệ", loiQuyTac);
            }
            return km;
        }

        // Quy tắc giữa 2 phần tử mà XSD 1.0 không viết được. DuLieuBLL dùng lại khi nhập KhuyenMai.xml.
        public static List<string> LoiQuyTac(KhuyenMai km)
        {
            var loi = new List<string>();
            if (km.NgayKetThuc.Date < km.NgayBatDau.Date)
            {
                loi.Add($"Ngày kết thúc ({Ngay(km.NgayKetThuc)}) phải từ ngày bắt đầu ({Ngay(km.NgayBatDau)}) trở đi");
            }
            if (km.GiamSoTien.HasValue && km.DonToiThieu.HasValue && km.GiamSoTien.Value >= km.DonToiThieu.Value)
            {
                loi.Add($"Số tiền giảm ({Tien(km.GiamSoTien.Value)}) phải nhỏ hơn đơn tối thiểu ({Tien(km.DonToiThieu.Value)}), nếu không đơn sẽ thành 0 ₫");
            }
            return loi;
        }

        private static bool LaSoTien(decimal so)
        {
            return so > 0 && so <= 100000000 && so == Math.Floor(so);
        }

        private static KhuyenMaiQuanTri ChuyenSangQuanTri(KhuyenMai km, (int LuotDung, int SoDon, decimal TienGiam) thongKe, DateTime homNay)
        {
            string tinhTrang;
            if (!km.HoatDong)
            {
                tinhTrang = TinhTrangKhuyenMai.DaTat;
            }
            else if (homNay < km.NgayBatDau.Date)
            {
                tinhTrang = TinhTrangKhuyenMai.ChuaBatDau;
            }
            else if (homNay > km.NgayKetThuc.Date)
            {
                tinhTrang = TinhTrangKhuyenMai.HetHan;
            }
            else if (km.SoLuotToiDa.HasValue && thongKe.LuotDung >= km.SoLuotToiDa.Value)
            {
                tinhTrang = TinhTrangKhuyenMai.HetLuot;
            }
            else
            {
                tinhTrang = TinhTrangKhuyenMai.DangChay;
            }

            return new KhuyenMaiQuanTri
            {
                MaKhuyenMai = km.MaKhuyenMai,
                MoTa = km.MoTa,
                GiamPhanTram = km.GiamPhanTram,
                GiamToiDa = km.GiamToiDa,
                GiamSoTien = km.GiamSoTien,
                DonToiThieu = km.DonToiThieu,
                NgayBatDau = km.NgayBatDau,
                NgayKetThuc = km.NgayKetThuc,
                SoLuotToiDa = km.SoLuotToiDa,
                MoiKhachMotLan = km.MoiKhachMotLan,
                HoatDong = km.HoatDong,
                SoLuotDaDung = thongKe.LuotDung,
                SoDonDaDung = thongKe.SoDon,
                TongTienDaGiam = thongKe.TienGiam,
                TinhTrang = tinhTrang,
                TenTinhTrang = TinhTrangKhuyenMai.TenHienThi(tinhTrang)
            };
        }

        private static string MoTaGiam(KhuyenMai km)
        {
            return km.GiamPhanTram.HasValue
                ? $"{km.GiamPhanTram}%{(km.GiamToiDa.HasValue ? $" tối đa {Tien(km.GiamToiDa.Value)}" : "")}"
                : Tien(km.GiamSoTien ?? 0);
        }

        private static string Ngay(DateTime ngay)
        {
            return ngay.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);
        }

        private static string Tien(decimal so)
        {
            return so.ToString("#,0", TiengViet) + " ₫";
        }
    }
}
