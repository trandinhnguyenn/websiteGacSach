namespace BanSach.DTO
{
    // Ánh xạ phần tử <PhieuNhap MaPhieuNhap="..."> trong PhieuNhap.xml (chi tiết lồng bên trong)
    public class PhieuNhap
    {
        public string MaPhieuNhap { get; set; } = string.Empty;    // attribute (khóa)
        public DateTime NgayNhap { get; set; }
        public string NhaCungCap { get; set; } = string.Empty;
        public string NguoiLap { get; set; } = string.Empty;        // tên đăng nhập admin
        public string? GhiChu { get; set; }
        public string TrangThai { get; set; } = TrangThaiPhieuNhap.DaNhap;
        public DateTime? NgayHuy { get; set; }                       // <Huy>: chỉ có khi đã hủy
        public string? NguoiHuy { get; set; }
        public string? LyDoHuy { get; set; }
        public List<ChiTietPhieuNhap> ChiTiet { get; set; } = new List<ChiTietPhieuNhap>();

        public int TongSoLuong => ChiTiet.Sum(ct => ct.SoLuong);
        public decimal TongTien => ChiTiet.Sum(ct => ct.ThanhTien);   // tính ra, không lưu trong XML
    }

    public class ChiTietPhieuNhap
    {
        public string MaSach { get; set; } = string.Empty;          // attribute (khóa ngoại -> Sach.xml)
        public int SoLuong { get; set; }
        public decimal GiaNhap { get; set; }

        public decimal ThanhTien => SoLuong * GiaNhap;
    }

    public static class TrangThaiPhieuNhap
    {
        public const string DaNhap = "DaNhap";
        public const string DaHuy = "DaHuy";
    }

    // Phiếu để hiển thị: ghép tên sách, giá bán hiện tại, tồn kho hiện tại (Sach.xml)
    public class PhieuNhapXem
    {
        public string MaPhieuNhap { get; set; } = string.Empty;
        public DateTime NgayNhap { get; set; }
        public string NhaCungCap { get; set; } = string.Empty;
        public string NguoiLap { get; set; } = string.Empty;
        public string? GhiChu { get; set; }
        public string TrangThai { get; set; } = string.Empty;
        public DateTime? NgayHuy { get; set; }
        public string? NguoiHuy { get; set; }
        public string? LyDoHuy { get; set; }
        public List<ChiTietPhieuNhapXem> ChiTiet { get; set; } = new List<ChiTietPhieuNhapXem>();
        public int SoDauSach { get; set; }
        public int TongSoLuong { get; set; }
        public decimal TongTien { get; set; }
        public bool CoTheHuy { get; set; }
    }

    public class ChiTietPhieuNhapXem : ChiTietPhieuNhap
    {
        public string TenSach { get; set; } = string.Empty;
        public string? HinhAnh { get; set; }
        public decimal? GiaBan { get; set; }      // giá bán hiện tại, để admin so với giá nhập
        public int? SoLuongTon { get; set; }      // tồn kho hiện tại
    }

    // Danh sách phiếu + tổng hợp
    public class DanhSachPhieuNhap
    {
        public List<PhieuNhapXem> DuLieu { get; set; } = new List<PhieuNhapXem>();
        public List<string> NhaCungCap { get; set; } = new List<string>();  // các NCC đã từng nhập, để gợi ý
        public List<SachChonNhap> Sach { get; set; } = new List<SachChonNhap>(); // để chọn sách khi lập phiếu
        public int SoPhieuDaNhap { get; set; }
        public int TongSoCuonDaNhap { get; set; }
        public decimal TongTienDaNhap { get; set; }
    }

    public class SachChonNhap
    {
        public string MaSach { get; set; } = string.Empty;
        public string TenSach { get; set; } = string.Empty;
        public string TacGia { get; set; } = string.Empty;
        public decimal GiaBan { get; set; }
        public int SoLuongTon { get; set; }
        public decimal? GiaNhapGanNhat { get; set; }   // giá ở phiếu chưa hủy mới nhất có sách này, để điền sẵn
    }

    // Admin lập phiếu
    public class PhieuNhapYeuCau
    {
        public string? NhaCungCap { get; set; }
        public string? GhiChu { get; set; }
        public List<DongPhieuNhapYeuCau> ChiTiet { get; set; } = new List<DongPhieuNhapYeuCau>();
    }

    public class DongPhieuNhapYeuCau
    {
        public string? MaSach { get; set; }
        public int SoLuong { get; set; }
        public decimal GiaNhap { get; set; }
    }

    public class HuyPhieuNhapYeuCau
    {
        public string? LyDo { get; set; }
    }
}
