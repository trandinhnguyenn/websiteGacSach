namespace BanSach.DTO
{
    // Ánh xạ phần tử <KhuyenMai MaKhuyenMai="..."> trong KhuyenMai.xml.
    // Có đúng một trong hai: GiamPhanTram (kèm GiamToiDa nếu có) hoặc GiamSoTien (xs:choice trong XSD).
    public class KhuyenMai
    {
        public string MaKhuyenMai { get; set; } = string.Empty;   // attribute (khóa), admin tự đặt
        public string MoTa { get; set; } = string.Empty;
        public int? GiamPhanTram { get; set; }
        public decimal? GiamToiDa { get; set; }
        public decimal? GiamSoTien { get; set; }
        public decimal? DonToiThieu { get; set; }
        public DateTime NgayBatDau { get; set; }
        public DateTime NgayKetThuc { get; set; }
        public int? SoLuotToiDa { get; set; }
        public bool MoiKhachMotLan { get; set; }
        public bool HoatDong { get; set; } = true;
    }

    // Tình trạng của mã tại một thời điểm (tính ra, không lưu)
    public static class TinhTrangKhuyenMai
    {
        public const string DangChay = "DangChay";
        public const string ChuaBatDau = "ChuaBatDau";
        public const string HetHan = "HetHan";
        public const string HetLuot = "HetLuot";
        public const string DaTat = "DaTat";

        public static string TenHienThi(string tinhTrang) => tinhTrang switch
        {
            DangChay => "Đang chạy",
            ChuaBatDau => "Chưa bắt đầu",
            HetHan => "Hết hạn",
            HetLuot => "Hết lượt",
            DaTat => "Đã tắt",
            _ => tinhTrang
        };
    }

    // Mã cho trang quản trị: thêm số lượt đã dùng (đếm trong DonHang.xml) và tình trạng hiện tại
    public class KhuyenMaiQuanTri : KhuyenMai
    {
        public int SoLuotDaDung { get; set; }         // đơn chưa hủy có dùng mã
        public int SoDonDaDung { get; set; }          // mọi đơn có dùng mã, kể cả đơn đã hủy (> 0 thì không xóa được)
        public decimal TongTienDaGiam { get; set; }   // tổng tiền đã giảm trong các đơn chưa hủy
        public string TinhTrang { get; set; } = string.Empty;
        public string TenTinhTrang { get; set; } = string.Empty;
    }

    // Admin thêm / sửa mã
    public class KhuyenMaiYeuCau
    {
        public string? MaKhuyenMai { get; set; }      // chỉ dùng khi thêm; sửa thì mã lấy từ URL
        public string? MoTa { get; set; }
        public string? KieuGiam { get; set; }         // "PhanTram" | "SoTien"
        public decimal? GiaTriGiam { get; set; }      // số % hoặc số tiền, tùy KieuGiam
        public decimal? GiamToiDa { get; set; }       // chỉ dùng với PhanTram
        public decimal? DonToiThieu { get; set; }
        public DateTime? NgayBatDau { get; set; }
        public DateTime? NgayKetThuc { get; set; }
        public int? SoLuotToiDa { get; set; }
        public bool MoiKhachMotLan { get; set; }
        public bool HoatDong { get; set; } = true;
    }

    public static class KieuGiamGia
    {
        public const string PhanTram = "PhanTram";
        public const string SoTien = "SoTien";
    }

    // Mã đang chạy, xét với giỏ hàng hiện tại của khách (trang đặt hàng)
    public class KhuyenMaiChoGio
    {
        public string MaKhuyenMai { get; set; } = string.Empty;
        public string MoTa { get; set; } = string.Empty;
        public DateTime NgayKetThuc { get; set; }
        public bool ApDungDuoc { get; set; }
        public string? LyDo { get; set; }             // vì sao chưa dùng được (vd: mua thêm 30.000 ₫)
        public decimal GiamGia { get; set; }          // số tiền sẽ giảm nếu dùng được
    }

    // Kết quả áp mã vào giỏ hàng
    public class KetQuaApDungMa
    {
        public string MaKhuyenMai { get; set; } = string.Empty;
        public string MoTa { get; set; } = string.Empty;
        public decimal TamTinh { get; set; }
        public decimal GiamGia { get; set; }
        public decimal TongTien { get; set; }
    }
}
