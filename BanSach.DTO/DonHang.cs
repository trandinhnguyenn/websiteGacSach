namespace BanSach.DTO
{
    // Ánh xạ phần tử <DonHang MaDonHang="..." MaKhachHang="..."> trong DonHang.xml
    public class DonHang
    {
        public string MaDonHang { get; set; } = string.Empty;   // attribute (khóa)
        public string MaKhachHang { get; set; } = string.Empty; // attribute (khóa ngoại -> KhachHang.xml)
        public DateTime NgayDat { get; set; }
        public string TrangThai { get; set; } = TrangThaiDonHang.ChoXacNhan;
        public string NguoiNhan { get; set; } = string.Empty;
        public string SoDienThoai { get; set; } = string.Empty;
        public string DiaChiGiao { get; set; } = string.Empty;
        public string? GhiChu { get; set; }
        public string? MaKhuyenMai { get; set; }    // <GiamGia MaKhuyenMai="...">, null nếu không dùng mã
        public decimal GiamGia { get; set; }        // số tiền giảm chốt lúc đặt, 0 nếu không dùng mã
        public string? MaKhuVuc { get; set; }       // <PhiGiao MaKhuVuc="...">, null ở đơn đặt trước khi có bảng phí
        public decimal PhiGiao { get; set; }        // phí giao chốt lúc đặt, 0 nếu miễn phí
        public List<ChiTietDonHang> ChiTiet { get; set; } = new List<ChiTietDonHang>();
        public List<BuocDonHang> LichSu { get; set; } = new List<BuocDonHang>();  // <LichSu><Buoc .../></LichSu>, đơn cũ có thể rỗng

        // Tính ra, không lưu trong XML
        public decimal TamTinh => ChiTiet.Sum(ct => ct.ThanhTien);
        public decimal TongTien => TamTinh - GiamGia + PhiGiao;     // khách phải trả
    }

    // Ánh xạ <Buoc TrangThai="..." ThoiGian="..." MaTaiKhoan="...">ghi chú</Buoc> lồng trong <LichSu>
    public class BuocDonHang
    {
        public string TrangThai { get; set; } = string.Empty;   // attribute: trạng thái đơn chuyển sang
        public DateTime ThoiGian { get; set; }                  // attribute
        public string MaTaiKhoan { get; set; } = string.Empty;  // attribute (khóa ngoại -> TaiKhoan.xml): ai làm
        public string? GhiChu { get; set; }                     // nội dung phần tử: lý do hủy, ghi chú giao hàng...
    }
}
