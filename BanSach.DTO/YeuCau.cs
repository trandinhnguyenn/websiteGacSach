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
        public string? MaTinh { get; set; }         // tỉnh, thành giao tới (PhiGiaoHang.xml/TinhThanh), bắt buộc
        public string? MaKhuVuc { get; set; }       // chỉ cần khi tỉnh thuộc nhiều khu vực đang nhận đơn; tỉnh có 1 khu vực thì server tự chọn
    }

    // Admin chuyển trạng thái đơn: ChoXacNhan -> DaXacNhan -> DangGiao -> HoanThanh, hoặc sang DaHuy
    public class DoiTrangThaiYeuCau
    {
        public string? TrangThai { get; set; }
        public string? GhiChu { get; set; }         // bắt buộc khi hủy (lý do, khách sẽ thấy); các bước khác không bắt buộc
    }
}
