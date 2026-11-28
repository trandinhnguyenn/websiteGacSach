using System.Globalization;
using BanSach.DAL;
using BanSach.DTO;

namespace BanSach.BLL
{
    // Phí giao hàng theo khu vực. Khách chọn khu vực lúc đặt; phí chốt vào <PhiGiao> của đơn nên đổi bảng phí không ảnh hưởng đơn cũ.
    // Miễn phí giao khi tiền hàng SAU khi trừ mã giảm giá đạt ngưỡng MienPhiTu.
    public class PhiGiaoHangBLL
    {
        private static readonly CultureInfo TiengViet = CultureInfo.GetCultureInfo("vi-VN");

        private readonly PhiGiaoHangDAL _phiGiaoDal;
        private readonly DonHangDAL _donHangDal;
        private readonly NhatKyBLL _nhatKy;

        public PhiGiaoHangBLL(PhiGiaoHangDAL phiGiaoDal, DonHangDAL donHangDal, NhatKyBLL nhatKy)
        {
            _phiGiaoDal = phiGiaoDal;
            _donHangDal = donHangDal;
            _nhatKy = nhatKy;
        }

        // =====================================================================
        // Phía khách hàng
        // =====================================================================

        // Bảng phí cho trang đặt hàng: chỉ khu vực đang nhận đơn, rẻ trước
        public BangPhiGiao LayBangCongKhai()
        {
            var bang = _phiGiaoDal.LayBang();
            bang.KhuVuc = bang.KhuVuc.Where(kv => kv.HoatDong)
                .OrderBy(kv => kv.PhiGiao)
                .ThenBy(kv => kv.MaKhuVuc)
                .ToList();
            return bang;
        }

        // DonHangBLL gọi khi đặt hàng (trong khóa ghi)
        public (KhuVucGiao KhuVuc, decimal PhiGiao) TinhPhi(string? maKhuVuc, decimal tienHangSauGiam)
        {
            var ma = (maKhuVuc ?? string.Empty).Trim().ToUpperInvariant();
            var kv = ma.Length == 0 ? null : _phiGiaoDal.LayKhuVuc(ma);
            if (kv == null)
            {
                throw new LoiNghiepVuException(LoaiLoi.KhongHopLe, "Chọn khu vực giao hàng");
            }
            if (!kv.HoatDong)
            {
                throw new LoiNghiepVuException(LoaiLoi.KhongHopLe, $"Khu vực \"{kv.TenKhuVuc}\" đang tạm ngưng nhận đơn, chọn khu vực khác");
            }

            var mienPhiTu = _phiGiaoDal.LayBang().MienPhiTu;
            var phi = mienPhiTu.HasValue && tienHangSauGiam >= mienPhiTu.Value ? 0 : kv.PhiGiao;
            return (kv, phi);
        }

        // Tên khu vực của đơn (đơn cũ có thể trỏ tới khu vực đã bị xóa khi nhập file)
        public string? TenKhuVuc(string? maKhuVuc)
        {
            return string.IsNullOrEmpty(maKhuVuc) ? null : _phiGiaoDal.LayKhuVuc(maKhuVuc)?.TenKhuVuc ?? $"Khu vực {maKhuVuc}";
        }

        // =====================================================================
        // Phía quản trị
        // =====================================================================

        public BangPhiGiaoQuanTri LayQuanTri()
        {
            var bang = _phiGiaoDal.LayBang();
            var soDon = _donHangDal.DemTheoTungKhuVuc();
            return new BangPhiGiaoQuanTri
            {
                MienPhiTu = bang.MienPhiTu,
                KhuVuc = bang.KhuVuc
                    .OrderByDescending(kv => kv.HoatDong)
                    .ThenBy(kv => kv.PhiGiao)
                    .ThenBy(kv => kv.MaKhuVuc)
                    .Select(kv => ChuyenSangQuanTri(kv, soDon.GetValueOrDefault(kv.MaKhuVuc)))
                    .ToList()
            };
        }

        public KhuVucGiaoQuanTri Them(KhuVucGiaoYeuCau yeuCau, NguoiThucHien nguoi)
        {
            ChiAdmin(nguoi);
            lock (XmlStore.Khoa)
            {
                var kv = KiemTraVaTao(_phiGiaoDal.TaoMaMoi(), yeuCau);
                if (_phiGiaoDal.TrungTen(kv.TenKhuVuc, null))
                {
                    throw LoiNghiepVuException.XungDot($"Đã có khu vực tên \"{kv.TenKhuVuc}\"");
                }
                _phiGiaoDal.Them(kv);
                _nhatKy.Ghi(nguoi, HanhDongNhatKy.Them, DoiTuongNhatKy.PhiGiaoHang, kv.MaKhuVuc,
                    $"Thêm khu vực giao {kv.MaKhuVuc} \"{kv.TenKhuVuc}\": {Tien(kv.PhiGiao)}, {ThoiGian(kv)}");
                return ChuyenSangQuanTri(kv, 0);
            }
        }

        public KhuVucGiaoQuanTri CapNhat(string ma, KhuVucGiaoYeuCau yeuCau, NguoiThucHien nguoi)
        {
            ChiAdmin(nguoi);
            lock (XmlStore.Khoa)
            {
                var cu = _phiGiaoDal.LayKhuVuc(ma)
                    ?? throw LoiNghiepVuException.KhongTimThay($"Không tìm thấy khu vực {ma}");
                var moi = KiemTraVaTao(cu.MaKhuVuc, yeuCau);
                if (_phiGiaoDal.TrungTen(moi.TenKhuVuc, moi.MaKhuVuc))
                {
                    throw LoiNghiepVuException.XungDot($"Đã có khu vực tên \"{moi.TenKhuVuc}\"");
                }
                _phiGiaoDal.CapNhat(moi);

                var thayDoi = ThayDoi.MoTa(
                    ("TenKhuVuc", cu.TenKhuVuc, moi.TenKhuVuc),
                    ("MoTa", cu.MoTa, moi.MoTa),
                    ("PhiGiao", cu.PhiGiao, moi.PhiGiao),
                    ("ThoiGian", ThoiGian(cu), ThoiGian(moi)),
                    ("HoatDong", cu.HoatDong, moi.HoatDong));
                _nhatKy.Ghi(nguoi, HanhDongNhatKy.Sua, DoiTuongNhatKy.PhiGiaoHang, ma,
                    $"Sửa khu vực giao {ma}: {(thayDoi.Length > 0 ? thayDoi : "không đổi gì")}");
                return ChuyenSangQuanTri(moi, _donHangDal.DemTheoTungKhuVuc().GetValueOrDefault(ma));
            }
        }

        // Khu vực đã có đơn thì không xóa (đơn cũ còn cần tên khu vực); tắt thay vì xóa
        public void Xoa(string ma, NguoiThucHien nguoi)
        {
            ChiAdmin(nguoi);
            lock (XmlStore.Khoa)
            {
                var kv = _phiGiaoDal.LayKhuVuc(ma)
                    ?? throw LoiNghiepVuException.KhongTimThay($"Không tìm thấy khu vực {ma}");
                var soDon = _donHangDal.DemTheoTungKhuVuc().GetValueOrDefault(ma);
                if (soDon > 0)
                {
                    throw LoiNghiepVuException.XungDot(
                        $"Khu vực \"{kv.TenKhuVuc}\" đã có {soDon} đơn nên không xóa được. Bỏ chọn \"Đang nhận đơn\" để ngừng giao tới đây.");
                }
                _phiGiaoDal.Xoa(ma);
                _nhatKy.Ghi(nguoi, HanhDongNhatKy.Xoa, DoiTuongNhatKy.PhiGiaoHang, ma, $"Xóa khu vực giao {ma} \"{kv.TenKhuVuc}\"");
            }
        }

        public BangPhiGiaoQuanTri DatMienPhi(decimal? mienPhiTu, NguoiThucHien nguoi)
        {
            ChiAdmin(nguoi);
            if (mienPhiTu.HasValue && (mienPhiTu <= 0 || mienPhiTu > 100000000 || mienPhiTu != Math.Floor(mienPhiTu.Value)))
            {
                throw new LoiNghiepVuException(LoaiLoi.KhongHopLe, "Mức miễn phí giao phải là số tiền nguyên lớn hơn 0, hoặc để trống để tắt");
            }

            lock (XmlStore.Khoa)
            {
                var cu = _phiGiaoDal.LayBang().MienPhiTu;
                _phiGiaoDal.DatMienPhiTu(mienPhiTu);
                string MoTa(decimal? so) => so.HasValue ? $"từ {Tien(so.Value)}" : "tắt";
                _nhatKy.Ghi(nguoi, HanhDongNhatKy.Sua, DoiTuongNhatKy.PhiGiaoHang, null,
                    $"Miễn phí giao hàng: {MoTa(cu)} → {MoTa(mienPhiTu)}");
            }
            return LayQuanTri();
        }

        private static void ChiAdmin(NguoiThucHien nguoi)
        {
            if (nguoi.VaiTro != VaiTro.Admin)
            {
                throw new LoiNghiepVuException(LoaiLoi.KhongCoQuyen, "Chỉ admin mới sửa được phí giao hàng");
            }
        }

        private static KhuVucGiao KiemTraVaTao(string ma, KhuVucGiaoYeuCau yc)
        {
            var ten = ChuanHoa.MotDong(yc.TenKhuVuc);
            var moTa = ChuanHoa.MotDong(yc.MoTa);
            var kiemTra = new BoKiemTra();
            kiemTra.BatBuoc(ten, "Tên khu vực", 100);
            kiemTra.ToiDa(moTa, "Mô tả", 300);
            kiemTra.Them(yc.PhiGiao is not { } phi || phi < 0 || phi > 1000000 || phi != Math.Floor(phi),
                "Phí giao là số tiền nguyên từ 0 đến 1.000.000 (0 = giao miễn phí)");
            kiemTra.Them(yc.SoNgayToiThieu is not { } a || a < 0 || a > 30, "Số ngày giao nhanh nhất từ 0 đến 30 (0 = trong ngày)");
            kiemTra.Them(yc.SoNgayToiDa is not { } b || b < 0 || b > 30, "Số ngày giao chậm nhất từ 0 đến 30");
            kiemTra.NemNeuCoLoi();

            var kv = new KhuVucGiao
            {
                MaKhuVuc = ma,
                TenKhuVuc = ten,
                MoTa = moTa.Length == 0 ? null : moTa,
                PhiGiao = yc.PhiGiao!.Value,
                SoNgayToiThieu = yc.SoNgayToiThieu!.Value,
                SoNgayToiDa = yc.SoNgayToiDa!.Value,
                HoatDong = yc.HoatDong
            };
            var loi = LoiQuyTac(kv.SoNgayToiThieu, kv.SoNgayToiDa);
            if (loi != null)
            {
                throw new LoiNghiepVuException(LoaiLoi.KhongHopLe, "Dữ liệu chưa hợp lệ", new List<string> { loi });
            }
            return kv;
        }

        // Quy tắc giữa 2 phần tử mà XSD 1.0 không viết được. DuLieuBLL dùng lại khi nhập PhiGiaoHang.xml.
        public static string? LoiQuyTac(int soNgayToiThieu, int soNgayToiDa)
        {
            return soNgayToiDa < soNgayToiThieu
                ? $"Số ngày giao chậm nhất ({soNgayToiDa}) không được nhỏ hơn số ngày nhanh nhất ({soNgayToiThieu})"
                : null;
        }

        private static KhuVucGiaoQuanTri ChuyenSangQuanTri(KhuVucGiao kv, int soDon)
        {
            return new KhuVucGiaoQuanTri
            {
                MaKhuVuc = kv.MaKhuVuc,
                TenKhuVuc = kv.TenKhuVuc,
                MoTa = kv.MoTa,
                PhiGiao = kv.PhiGiao,
                SoNgayToiThieu = kv.SoNgayToiThieu,
                SoNgayToiDa = kv.SoNgayToiDa,
                HoatDong = kv.HoatDong,
                SoDon = soDon
            };
        }

        private static string ThoiGian(KhuVucGiao kv)
        {
            if (kv.SoNgayToiDa == 0)
            {
                return "trong ngày";
            }
            return kv.SoNgayToiThieu == kv.SoNgayToiDa ? $"{kv.SoNgayToiDa} ngày" : $"{kv.SoNgayToiThieu}-{kv.SoNgayToiDa} ngày";
        }

        private static string Tien(decimal so)
        {
            return so.ToString("#,0", TiengViet) + " ₫";
        }
    }
}
