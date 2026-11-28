namespace BanSach.DTO
{
    // Dữ liệu client gửi lên cho các API phía khách hàng

    public class GioHangYeuCau
    {
        public string? MaSach { get; set; }
        public int SoLuong { get; set; } = 1;
    }

    public class DatHangYeuCau
    {
        public string? NguoiNhan { get; set; }
        public string? SoDienThoai { get; set; }
        public string? DiaChiGiao { get; set; }
        public string? GhiChu { get; set; }
        public string? MaKhuyenMai { get; set; }    // không bắt buộc
        public string? MaKhuVuc { get; set; }       // khu vực giao (PhiGiaoHang.xml), bắt buộc
    }

    // Admin chuyển trạng thái đơn: ChoXacNhan -> DaXacNhan -> DangGiao -> HoanThanh, hoặc sang DaHuy
    public class DoiTrangThaiYeuCau
    {
        public string? TrangThai { get; set; }
    }
}
