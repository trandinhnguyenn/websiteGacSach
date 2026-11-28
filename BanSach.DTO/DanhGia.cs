namespace BanSach.DTO
{
    // Ánh xạ phần tử <DanhGia MaDanhGia="..." MaSach="..." MaKhachHang="..."> trong DanhGia.xml
    public class DanhGia
    {
        public string MaDanhGia { get; set; } = string.Empty;   // attribute (khóa)
        public string MaSach { get; set; } = string.Empty;      // attribute (khóa ngoại -> Sach.xml)
        public string MaKhachHang { get; set; } = string.Empty; // attribute (khóa ngoại -> KhachHang.xml)
        public int SoSao { get; set; }
        public string? NoiDung { get; set; }
        public DateTime NgayViet { get; set; }
        public DateTime? NgaySua { get; set; }
        public string TrangThai { get; set; } = TrangThaiDanhGia.Hien;
    }

    // Giá trị hợp lệ của TrangThai (khớp xs:enumeration trong DanhGia.xsd)
    public static class TrangThaiDanhGia
    {
        public const string Hien = "Hien";
        public const string An = "An";
    }

    // Một đánh giá đã ghép tên người viết / tên sách để hiển thị
    public class DanhGiaXem
    {
        public string MaDanhGia { get; set; } = string.Empty;
        public string MaSach { get; set; } = string.Empty;
        public string? TenSach { get; set; }
        public string? MaKhachHang { get; set; }    // chỉ trả cho admin
        public string TenNguoiViet { get; set; } = string.Empty;
        public int SoSao { get; set; }
        public string? NoiDung { get; set; }
        public DateTime NgayViet { get; set; }
        public DateTime? NgaySua { get; set; }
        public string TrangThai { get; set; } = string.Empty;
        public bool CuaToi { get; set; }
    }

    // Điểm trung bình và số đánh giá theo từng mức sao (chỉ tính đánh giá đang hiện)
    public class TomTatDanhGia
    {
        public double DiemTrungBinh { get; set; }
        public int SoDanhGia { get; set; }
        public int[] PhanBo { get; set; } = new int[5];     // PhanBo[0] = số đánh giá 1 sao ... PhanBo[4] = 5 sao
    }

    // Toàn bộ phần đánh giá của trang chi tiết sách
    public class DanhGiaCuaSach
    {
        public TomTatDanhGia TomTat { get; set; } = new TomTatDanhGia();
        public TrangKetQua<DanhGiaXem> DanhSach { get; set; } = new TrangKetQua<DanhGiaXem>();
        public DanhGiaXem? CuaToi { get; set; }     // đánh giá của khách đang đăng nhập (kể cả khi bị ẩn)
        public bool DuocViet { get; set; }          // đã mua và nhận sách này thì mới được viết
        public string? LyDoKhongViet { get; set; }
    }

    public class DanhGiaYeuCau
    {
        public int SoSao { get; set; }
        public string? NoiDung { get; set; }
    }

    public class DoiTrangThaiDanhGiaYeuCau
    {
        public string? TrangThai { get; set; }
    }

    // Lọc đánh giá ở trang chi tiết sách
    public class BoLocDanhGiaSach
    {
        public int? SoSao { get; set; }
        public int Trang { get; set; } = 1;
        public int KichThuoc { get; set; } = 5;
    }

    // Lọc đánh giá ở trang quản trị
    public class BoLocDanhGia
    {
        public string? TrangThai { get; set; }
        public int? SoSao { get; set; }
        public string? TuKhoa { get; set; }         // mã / tên sách, tên khách, nội dung
        public int Trang { get; set; } = 1;
        public int KichThuoc { get; set; } = 15;
    }
}
