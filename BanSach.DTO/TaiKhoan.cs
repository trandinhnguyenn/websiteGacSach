namespace BanSach.DTO
{
    // Ánh xạ phần tử <TaiKhoan MaTaiKhoan="..." VaiTro="..." MaKhachHang="..." TrangThai="..." PhaiDoiMatKhau="..."> trong TaiKhoan.xml
    public class TaiKhoan
    {
        public string MaTaiKhoan { get; set; } = string.Empty;  // attribute (khóa)
        public string VaiTro { get; set; } = string.Empty;      // attribute: Admin | KhachHang
        public string? MaKhachHang { get; set; }                // attribute, chỉ có khi VaiTro = KhachHang
        public string TrangThai { get; set; } = TrangThaiTaiKhoan.HoatDong;  // attribute, không có trong XML = HoatDong
        public bool PhaiDoiMatKhau { get; set; }                // attribute, true khi đang dùng mật khẩu tạm admin cấp
        public string TenDangNhap { get; set; } = string.Empty;
        public string MatKhauHash { get; set; } = string.Empty; // PBKDF2 (base64)
        public string Salt { get; set; } = string.Empty;        // base64
        public string? LyDoKhoa { get; set; }                   // element, chỉ có khi bị khóa
    }

    // Giá trị hợp lệ của attribute TrangThai (khớp xs:enumeration trong TaiKhoan.xsd)
    public static class TrangThaiTaiKhoan
    {
        public const string HoatDong = "HoatDong";
        public const string BiKhoa = "BiKhoa";
    }

    // Một dòng ở trang quản lý tài khoản: ghép hồ sơ khách (KhachHang.xml) và số đơn (DonHang.xml). Không lưu trong XML.
    public class TaiKhoanQuanTri
    {
        public string MaTaiKhoan { get; set; } = string.Empty;
        public string TenDangNhap { get; set; } = string.Empty;
        public string VaiTro { get; set; } = string.Empty;
        public string? MaKhachHang { get; set; }
        public string? HoTen { get; set; }
        public string? SoDienThoai { get; set; }
        public int SoDonHang { get; set; }
        public string TrangThai { get; set; } = TrangThaiTaiKhoan.HoatDong;
        public string? LyDoKhoa { get; set; }
        public bool PhaiDoiMatKhau { get; set; }
        public bool LaToi { get; set; }             // tài khoản của chính admin đang xem: không tự khóa / tự đặt lại được
    }

    // Lọc danh sách tài khoản
    public class BoLocTaiKhoan
    {
        public string? TuKhoa { get; set; }         // tên đăng nhập, họ tên, số điện thoại, mã
        public string? VaiTro { get; set; }         // rỗng = mọi vai trò
        public string? TrangThai { get; set; }      // rỗng = mọi trạng thái
    }

    public class KhoaTaiKhoanYeuCau
    {
        public string? LyDo { get; set; }
    }

    public class TaoQuanTriYeuCau
    {
        public string? TenDangNhap { get; set; }
    }

    // Mật khẩu tạm chỉ trả về đúng một lần, ngay sau khi tạo. TaiKhoan.xml chỉ giữ bản băm
    public class KetQuaMatKhauTam
    {
        public string MaTaiKhoan { get; set; } = string.Empty;
        public string TenDangNhap { get; set; } = string.Empty;
        public string MatKhauTam { get; set; } = string.Empty;
    }
}
