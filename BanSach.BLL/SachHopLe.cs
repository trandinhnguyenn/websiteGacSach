using System.Text.RegularExpressions;

namespace BanSach.BLL
{
    // Kiểm tra những gì XSD không làm được với ISBN / khổ sách
    public static class SachHopLe
    {
        // Cùng mẫu với ISBNType trong Sach.xsd
        private static readonly Regex MauISBN = new Regex(@"^97[89]-[0-9]{1,5}-[0-9]{1,7}-[0-9]{1,6}-[0-9]$", RegexOptions.CultureInvariant);

        // "13x20.5", "13 × 20,5cm", "13 X 20.5 cm"... -> "13 x 20,5 cm"
        private static readonly Regex MauKho = new Regex(
            @"^(?<rong>[0-9]{1,2}(?:[.,][0-9])?)\s*[xX×*]\s*(?<cao>[0-9]{1,2}(?:[.,][0-9])?)\s*(?:cm)?$",
            RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);

        // null = hợp lệ. XSD chỉ xét hình dạng; ở đây tính lại chữ số kiểm tra:
        // nhân 12 chữ số đầu lần lượt với 1, 3, 1, 3...; chữ số cuối = (10 - tổng % 10) % 10
        public static string? LoiISBN(string isbn)
        {
            if (Regex.IsMatch(isbn, "^[0-9]{13}$"))
            {
                return "ISBN cần ghi có gạch nối như in trên bìa, vd 978-604-1-23456-7";
            }
            if (isbn.Length != 17 || !MauISBN.IsMatch(isbn))
            {
                return "ISBN phải là ISBN-13 có gạch nối, bắt đầu bằng 978 hoặc 979, vd 978-604-1-23456-7";
            }

            var chuSo = isbn.Replace("-", string.Empty).Select(c => c - '0').ToArray();
            var tong = 0;
            for (var i = 0; i < 12; i++)
            {
                tong += chuSo[i] * (i % 2 == 0 ? 1 : 3);
            }
            var dung = (10 - tong % 10) % 10;
            return chuSo[12] == dung
                ? null
                : $"ISBN {isbn} sai chữ số kiểm tra (chữ số cuối phải là {dung}), có thể gõ nhầm một số";
        }

        // Trả null khi không nhận ra định dạng
        public static string? ChuanHoaKhoSach(string kho)
        {
            var m = MauKho.Match(kho.Trim());
            if (!m.Success)
            {
                return null;
            }
            string So(string s) => s.Replace('.', ',');
            return $"{So(m.Groups["rong"].Value)} x {So(m.Groups["cao"].Value)} cm";
        }
    }
}
