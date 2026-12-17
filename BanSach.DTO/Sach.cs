namespace BanSach.DTO
{
    // Ánh xạ phần tử <Sach MaSach="..." MaTheLoai="..."> trong Sach.xml
    public class Sach
    {
        public string MaSach { get; set; } = string.Empty;      // attribute (khóa)
        public string MaTheLoai { get; set; } = string.Empty;   // attribute (khóa ngoại -> TheLoai.xml)
        public string TrangThai { get; set; } = TrangThaiSach.DangBan;  // attribute, không có trong XML = DangBan
        public string TenSach { get; set; } = string.Empty;
        public string TacGia { get; set; } = string.Empty;
        public string NhaXuatBan { get; set; } = string.Empty;
        public int NamXuatBan { get; set; }
        public string? ISBN { get; set; }                       // ISBN-13 có gạch nối, không bắt buộc, có thì duy nhất
        public int? SoTrang { get; set; }
        public string? KhoSach { get; set; }                    // "13 x 20,5 cm"
        public decimal? GiaGoc { get; set; }                    // giá bìa; có thì phải lớn hơn giá bán
        public decimal GiaBan { get; set; }
        public int SoLuongTon { get; set; }
        public string? HinhAnh { get; set; }                    // tên file ảnh trong wwwroot/images/sach
        public string? MoTa { get; set; }

        // Không lưu trong Sach.xml: BLL tính từ DanhGia.xml rồi gắn vào để hiện số sao trên thẻ sách
        public double? DiemDanhGia { get; set; }
        public int SoDanhGia { get; set; }
    }

    // Giá trị hợp lệ của attribute TrangThai (khớp xs:enumeration trong Sach.xsd)
    public static class TrangThaiSach
    {
        public const string DangBan = "DangBan";
        public const string NgungBan = "NgungBan";
    }

    // Admin chuyển sách giữa Đang bán / Ngừng bán
    public class DoiTrangThaiSachYeuCau
    {
        public string? TrangThai { get; set; }
    }
}
