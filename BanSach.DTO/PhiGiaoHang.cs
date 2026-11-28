namespace BanSach.DTO
{
    // Ánh xạ phần tử <KhuVuc MaKhuVuc="..."> trong PhiGiaoHang.xml
    public class KhuVucGiao
    {
        public string MaKhuVuc { get; set; } = string.Empty;    // attribute (khóa)
        public string TenKhuVuc { get; set; } = string.Empty;
        public string? MoTa { get; set; }
        public decimal PhiGiao { get; set; }
        public int SoNgayToiThieu { get; set; }
        public int SoNgayToiDa { get; set; }
        public bool HoatDong { get; set; } = true;
        public List<string> PhamVi { get; set; } = new List<string>();   // mã các tỉnh, thành giao tới (<PhamVi MaTinh>)
    }

    // <TinhThanh MaTinh="DNG">Đà Nẵng</TinhThanh>
    public class TinhThanh
    {
        public string MaTinh { get; set; } = string.Empty;
        public string TenTinh { get; set; } = string.Empty;
    }

    // Cả file PhiGiaoHang.xml: ngưỡng miễn phí (attribute của phần tử gốc) + các khu vực
    public class BangPhiGiao
    {
        public decimal? MienPhiTu { get; set; }     // null = không có miễn phí giao
        public List<TinhThanh> TinhThanh { get; set; } = new List<TinhThanh>();
        public List<KhuVucGiao> KhuVuc { get; set; } = new List<KhuVucGiao>();
    }

    // Khu vực cho trang quản trị: thêm số đơn đã giao tới (kể cả đơn hủy; > 0 thì không xóa được)
    public class KhuVucGiaoQuanTri : KhuVucGiao
    {
        public int SoDon { get; set; }
    }

    public class BangPhiGiaoQuanTri
    {
        public decimal? MienPhiTu { get; set; }
        public List<TinhThanh> TinhThanh { get; set; } = new List<TinhThanh>();
        public List<KhuVucGiaoQuanTri> KhuVuc { get; set; } = new List<KhuVucGiaoQuanTri>();
        public List<string> TinhChuaGiao { get; set; } = new List<string>();   // tên tỉnh không có khu vực nào đang nhận đơn
    }

    // Admin thêm / sửa khu vực
    public class KhuVucGiaoYeuCau
    {
        public string? TenKhuVuc { get; set; }
        public string? MoTa { get; set; }
        public decimal? PhiGiao { get; set; }
        public int? SoNgayToiThieu { get; set; }
        public int? SoNgayToiDa { get; set; }
        public bool HoatDong { get; set; } = true;
        public List<string>? PhamVi { get; set; }
    }

    // Admin đặt ngưỡng miễn phí giao; null = tắt
    public class MienPhiGiaoYeuCau
    {
        public decimal? MienPhiTu { get; set; }
    }
}
