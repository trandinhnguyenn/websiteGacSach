# Gác Sách – Website quản lý bán sách dùng XML

Đồ án môn **Công nghệ XML** (lớp học phần 126CNX03, Trường Đại học Sư phạm Kỹ thuật – Đại học Đà Nẵng).
Toàn bộ dữ liệu của website lưu trong file XML, mỗi file có một XSD đi kèm và mọi lần ghi đều được kiểm tra XSD.

- **Sinh viên:** Trần Đình Nguyên – 2415053122225
- **Giảng viên hướng dẫn:** thầy Ngô Lê Quân
- **Video demo:** _(dán link video vào đây)_

## Chức năng

- **Khách hàng:** xem, lọc, sắp xếp sách; tìm nâng cao bằng XPath (gõ không dấu vẫn tìm được); giỏ hàng; đặt hàng có mã khuyến mãi và phí giao theo khu vực; theo dõi, hủy đơn, in hóa đơn; đăng ký, hồ sơ, đổi mật khẩu; đánh giá sách đã mua.
- **Quản trị viên:** thể loại, sách, ảnh bìa, ngừng bán; nhập hàng (phiếu nhập); xử lý đơn (xác nhận trừ kho, giao, hoàn thành, hủy có lý do hoàn kho, lịch sử từng bước); khách hàng, tài khoản (khóa, mật khẩu tạm, thêm admin); khuyến mãi, khu vực phí giao, duyệt đánh giá; báo cáo XSLT; xuất / nhập file XML; nhật ký thao tác.

## Công nghệ XML dùng trong đồ án

- **XML + XSD:** 10 file dữ liệu trong `BanSach.Web/App_Data`, ràng buộc bằng kiểu dữ liệu, `xs:key`, `xs:unique`, `xs:keyref`, giá trị mặc định.
- **LINQ to XML:** đọc ghi dữ liệu ở tầng DAL (`XDocument`, `XElement`).
- **XPath:** tìm kiếm nâng cao, đếm và kiểm tra nghiệp vụ (`XPathSelectElements`, `XPathEvaluate`).
- **XSLT 1.0:** 5 file trong `BanSach.Web/Xslt` – hóa đơn, phiếu nhập, báo cáo tồn kho, doanh thu, nhập – xuất – tồn.
- **API trả JSON hoặc XML:** gửi header `Accept: application/xml` để nhận XML.

## Cấu trúc solution

```
Website Quản lý bán sách.slnx
├── BanSach.DTO   đối tượng truyền dữ liệu
├── BanSach.DAL   đọc ghi XML (XmlStore, XPathHelper, các lớp *DAL)
├── BanSach.BLL   nghiệp vụ, kiểm tra khóa ngoại giữa các file, XSLT
└── BanSach.Web   ASP.NET Core MVC: trang, API, JavaScript
    ├── App_Data  file XML + XSD
    └── Xslt      file XSLT cho hóa đơn, báo cáo
```

Luồng xử lý: giao diện (Razor + JavaScript `fetch`) → API → BLL → DAL → file XML.

## Chạy chương trình

Cần .NET 8 SDK (hoặc mới hơn). Không dùng gói NuGet ngoài.

- **Visual Studio 2022 trở lên:** mở `Website Quản lý bán sách.slnx`, chọn `BanSach.Web` làm startup project, nhấn F5.
- **Dòng lệnh:** tại thư mục gốc chạy `dotnet run --project BanSach.Web --launch-profile https`, mở https://localhost:7126.

Tài khoản mẫu:

- **Quản trị viên:** `admin` / `admin123`
- **Khách hàng:** `vanan` / `123456`
