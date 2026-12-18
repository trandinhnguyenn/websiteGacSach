namespace BanSach.DAL
{
    // Một bảng SQL lấy dữ liệu từ đâu bên XML. NguonXml là XPath trả về các dòng của bảng (đếm bằng count()).
    public sealed record BangSql(string TenBang, string TenFile, string NguonXml);

    // Câu lệnh nạp một bảng từ file XML: tham số @x kiểu xml chứa nguyên nội dung file
    public sealed record LenhNap(string TenBang, string TenFile, string Sql);

    // Toàn bộ câu lệnh SQL của phần chuyển đổi XML <-> SQL Server.
    // Mô hình quan hệ giống mục "Mô hình dữ liệu mức quan hệ" trong báo cáo: phần tử lặp lồng bên trong
    // (ChiTiet, Buoc, PhamVi, TinhThanh) tách thành bảng riêng, có cột ThuTu để giữ đúng thứ tự trong file XML.
    //  - XML -> SQL: xml.nodes() tách mỗi phần tử thành một dòng, .value() lấy từng thuộc tính / phần tử con
    //  - SQL -> XML: SELECT ... FOR XML PATH dựng lại đúng cấu trúc theo file .xsd
    public static class LuocDoSql
    {
        public const string TenView = "vw_DoanhThuHoanThanh";

        // Thứ tự tạo bảng = thứ tự nạp dữ liệu (bảng cha trước bảng con); xóa thì đi ngược lại
        public static readonly IReadOnlyList<BangSql> DanhSachBang = new List<BangSql>
        {
            new BangSql("TheLoai", "TheLoai.xml", "/DanhSachTheLoai/TheLoai"),
            new BangSql("Sach", "Sach.xml", "/DanhSachSach/Sach"),
            new BangSql("KhachHang", "KhachHang.xml", "/DanhSachKhachHang/KhachHang"),
            new BangSql("TaiKhoan", "TaiKhoan.xml", "/DanhSachTaiKhoan/TaiKhoan"),
            new BangSql("KhuyenMai", "KhuyenMai.xml", "/DanhSachKhuyenMai/KhuyenMai"),
            new BangSql("TinhThanh", "PhiGiaoHang.xml", "/BangPhiGiaoHang/TinhThanh"),
            new BangSql("CauHinhGiaoHang", "PhiGiaoHang.xml", "/BangPhiGiaoHang"),
            new BangSql("KhuVuc", "PhiGiaoHang.xml", "/BangPhiGiaoHang/KhuVuc"),
            new BangSql("PhamVi", "PhiGiaoHang.xml", "/BangPhiGiaoHang/KhuVuc/PhamVi"),
            new BangSql("DonHang", "DonHang.xml", "/DanhSachDonHang/DonHang"),
            new BangSql("ChiTietDonHang", "DonHang.xml", "/DanhSachDonHang/DonHang/ChiTiet"),
            new BangSql("LichSuDonHang", "DonHang.xml", "/DanhSachDonHang/DonHang/LichSu/Buoc"),
            new BangSql("PhieuNhap", "PhieuNhap.xml", "/DanhSachPhieuNhap/PhieuNhap"),
            new BangSql("ChiTietPhieuNhap", "PhieuNhap.xml", "/DanhSachPhieuNhap/PhieuNhap/ChiTiet"),
            new BangSql("DanhGia", "DanhGia.xml", "/DanhSachDanhGia/DanhGia"),
            new BangSql("NhatKy", "NhatKy.xml", "/DanhSachNhatKy/NhatKy"),
        };

        // Các file XML tham gia chuyển đổi (mỗi file một câu SELECT ... FOR XML)
        public static readonly IReadOnlyList<string> DanhSachFile = new List<string>
        {
            "TheLoai.xml", "Sach.xml", "KhachHang.xml", "TaiKhoan.xml", "KhuyenMai.xml",
            "PhiGiaoHang.xml", "DonHang.xml", "PhieuNhap.xml", "DanhGia.xml", "NhatKy.xml"
        };

        public const string XoaBang = @"
DROP VIEW IF EXISTS vw_DoanhThuHoanThanh;
DROP TABLE IF EXISTS NhatKy;
DROP TABLE IF EXISTS DanhGia;
DROP TABLE IF EXISTS ChiTietPhieuNhap;
DROP TABLE IF EXISTS PhieuNhap;
DROP TABLE IF EXISTS LichSuDonHang;
DROP TABLE IF EXISTS ChiTietDonHang;
DROP TABLE IF EXISTS DonHang;
DROP TABLE IF EXISTS PhamVi;
DROP TABLE IF EXISTS KhuVuc;
DROP TABLE IF EXISTS CauHinhGiaoHang;
DROP TABLE IF EXISTS TinhThanh;
DROP TABLE IF EXISTS KhuyenMai;
DROP TABLE IF EXISTS TaiKhoan;
DROP TABLE IF EXISTS KhachHang;
DROP TABLE IF EXISTS Sach;
DROP TABLE IF EXISTS TheLoai;";

        public const string TaoBang = @"
CREATE TABLE TheLoai (
    MaTheLoai   varchar(10)    NOT NULL CONSTRAINT PK_TheLoai PRIMARY KEY,
    TenTheLoai  nvarchar(100)  NOT NULL CONSTRAINT UQ_TheLoai_TenTheLoai UNIQUE,
    MoTa        nvarchar(500)  NULL
);

CREATE TABLE Sach (
    MaSach      varchar(10)    NOT NULL CONSTRAINT PK_Sach PRIMARY KEY,
    MaTheLoai   varchar(10)    NOT NULL CONSTRAINT FK_Sach_TheLoai REFERENCES TheLoai (MaTheLoai),
    TrangThai   varchar(10)    NOT NULL CONSTRAINT DF_Sach_TrangThai DEFAULT 'DangBan'
                               CONSTRAINT CK_Sach_TrangThai CHECK (TrangThai IN ('DangBan', 'NgungBan')),
    TenSach     nvarchar(200)  NOT NULL,
    TacGia      nvarchar(100)  NOT NULL,
    NhaXuatBan  nvarchar(100)  NOT NULL,
    NamXuatBan  int            NOT NULL,
    ISBN        varchar(20)    NULL,
    SoTrang     int            NULL,
    KhoSach     nvarchar(20)   NULL,
    GiaGoc      decimal(18, 0) NULL,
    GiaBan      decimal(18, 0) NOT NULL CONSTRAINT CK_Sach_GiaBan CHECK (GiaBan > 0),
    SoLuongTon  int            NOT NULL CONSTRAINT CK_Sach_SoLuongTon CHECK (SoLuongTon >= 0),
    HinhAnh     varchar(100)   NULL,
    MoTa        nvarchar(2000) NULL
);
CREATE UNIQUE INDEX UX_Sach_ISBN ON Sach (ISBN) WHERE ISBN IS NOT NULL;

CREATE TABLE KhachHang (
    MaKhachHang varchar(10)    NOT NULL CONSTRAINT PK_KhachHang PRIMARY KEY,
    HoTen       nvarchar(100)  NOT NULL,
    SoDienThoai varchar(10)    NOT NULL CONSTRAINT UQ_KhachHang_SoDienThoai UNIQUE,
    Email       nvarchar(100)  NULL,
    DiaChi      nvarchar(200)  NOT NULL
);
CREATE UNIQUE INDEX UX_KhachHang_Email ON KhachHang (Email) WHERE Email IS NOT NULL;

CREATE TABLE TaiKhoan (
    MaTaiKhoan     varchar(10)   NOT NULL CONSTRAINT PK_TaiKhoan PRIMARY KEY,
    VaiTro         varchar(10)   NOT NULL CONSTRAINT CK_TaiKhoan_VaiTro CHECK (VaiTro IN ('Admin', 'KhachHang')),
    MaKhachHang    varchar(10)   NULL CONSTRAINT FK_TaiKhoan_KhachHang REFERENCES KhachHang (MaKhachHang),
    TrangThai      varchar(10)   NOT NULL CONSTRAINT DF_TaiKhoan_TrangThai DEFAULT 'HoatDong'
                                 CONSTRAINT CK_TaiKhoan_TrangThai CHECK (TrangThai IN ('HoatDong', 'BiKhoa')),
    PhaiDoiMatKhau bit           NOT NULL CONSTRAINT DF_TaiKhoan_PhaiDoiMatKhau DEFAULT 0,
    TenDangNhap    varchar(30)   NOT NULL CONSTRAINT UQ_TaiKhoan_TenDangNhap UNIQUE,
    MatKhauHash    varchar(200)  NOT NULL,
    Salt           varchar(200)  NOT NULL,
    LyDoKhoa       nvarchar(200) NULL
);
CREATE UNIQUE INDEX UX_TaiKhoan_MaKhachHang ON TaiKhoan (MaKhachHang) WHERE MaKhachHang IS NOT NULL;

CREATE TABLE KhuyenMai (
    MaKhuyenMai    varchar(20)    NOT NULL CONSTRAINT PK_KhuyenMai PRIMARY KEY,
    MoTa           nvarchar(200)  NOT NULL,
    GiamPhanTram   int            NULL,
    GiamToiDa      decimal(18, 0) NULL,
    GiamSoTien     decimal(18, 0) NULL,
    DonToiThieu    decimal(18, 0) NULL,
    NgayBatDau     date           NOT NULL,
    NgayKetThuc    date           NOT NULL,
    SoLuotToiDa    int            NULL,
    MoiKhachMotLan bit            NOT NULL,
    HoatDong       bit            NOT NULL,
    -- Giảm theo % (có thể kèm mức tối đa) hoặc giảm số tiền cố định, không được cả hai: giống xs:choice trong XSD
    CONSTRAINT CK_KhuyenMai_KieuGiam CHECK ((GiamPhanTram IS NOT NULL AND GiamSoTien IS NULL)
                                         OR (GiamPhanTram IS NULL AND GiamToiDa IS NULL AND GiamSoTien IS NOT NULL)),
    CONSTRAINT CK_KhuyenMai_Ngay CHECK (NgayKetThuc >= NgayBatDau)
);

CREATE TABLE TinhThanh (
    MaTinh  varchar(4)   NOT NULL CONSTRAINT PK_TinhThanh PRIMARY KEY,
    TenTinh nvarchar(50) NOT NULL CONSTRAINT UQ_TinhThanh_TenTinh UNIQUE,
    ThuTu   int          NOT NULL
);

-- Thuộc tính MienPhiTu của phần tử gốc <BangPhiGiaoHang>: bảng chỉ có đúng 1 dòng
CREATE TABLE CauHinhGiaoHang (
    Id        tinyint        NOT NULL CONSTRAINT PK_CauHinhGiaoHang PRIMARY KEY
                             CONSTRAINT CK_CauHinhGiaoHang_MotDong CHECK (Id = 1),
    MienPhiTu decimal(18, 0) NULL
);

CREATE TABLE KhuVuc (
    MaKhuVuc       varchar(10)    NOT NULL CONSTRAINT PK_KhuVuc PRIMARY KEY,
    TenKhuVuc      nvarchar(100)  NOT NULL CONSTRAINT UQ_KhuVuc_TenKhuVuc UNIQUE,
    MoTa           nvarchar(300)  NULL,
    PhiGiao        decimal(18, 0) NOT NULL,
    SoNgayToiThieu int            NOT NULL,
    SoNgayToiDa    int            NOT NULL,
    HoatDong       bit            NOT NULL
);

CREATE TABLE PhamVi (
    MaKhuVuc varchar(10) NOT NULL CONSTRAINT FK_PhamVi_KhuVuc REFERENCES KhuVuc (MaKhuVuc),
    MaTinh   varchar(4)  NOT NULL CONSTRAINT FK_PhamVi_TinhThanh REFERENCES TinhThanh (MaTinh),
    ThuTu    int         NOT NULL,
    CONSTRAINT PK_PhamVi PRIMARY KEY (MaKhuVuc, MaTinh)
);

CREATE TABLE DonHang (
    MaDonHang   varchar(10)    NOT NULL CONSTRAINT PK_DonHang PRIMARY KEY,
    MaKhachHang varchar(10)    NOT NULL CONSTRAINT FK_DonHang_KhachHang REFERENCES KhachHang (MaKhachHang),
    NgayDat     datetime2(0)   NOT NULL,
    TrangThai   varchar(20)    NOT NULL CONSTRAINT CK_DonHang_TrangThai
                               CHECK (TrangThai IN ('ChoXacNhan', 'DaXacNhan', 'DangGiao', 'HoanThanh', 'DaHuy')),
    NguoiNhan   nvarchar(100)  NOT NULL,
    SoDienThoai varchar(10)    NOT NULL,
    DiaChiGiao  nvarchar(200)  NOT NULL,
    GhiChu      nvarchar(500)  NULL,
    GiamGia     decimal(18, 0) NULL,
    MaKhuyenMai varchar(20)    NULL CONSTRAINT FK_DonHang_KhuyenMai REFERENCES KhuyenMai (MaKhuyenMai),
    PhiGiao     decimal(18, 0) NULL,
    MaKhuVuc    varchar(10)    NULL CONSTRAINT FK_DonHang_KhuVuc REFERENCES KhuVuc (MaKhuVuc)
);

CREATE TABLE ChiTietDonHang (
    MaDonHang varchar(10)    NOT NULL CONSTRAINT FK_ChiTietDonHang_DonHang REFERENCES DonHang (MaDonHang),
    MaSach    varchar(10)    NOT NULL CONSTRAINT FK_ChiTietDonHang_Sach REFERENCES Sach (MaSach),
    ThuTu     int            NOT NULL,
    SoLuong   int            NOT NULL CONSTRAINT CK_ChiTietDonHang_SoLuong CHECK (SoLuong >= 1),
    DonGia    decimal(18, 0) NOT NULL CONSTRAINT CK_ChiTietDonHang_DonGia CHECK (DonGia > 0),
    CONSTRAINT PK_ChiTietDonHang PRIMARY KEY (MaDonHang, MaSach)
);

CREATE TABLE LichSuDonHang (
    MaDonHang  varchar(10)   NOT NULL CONSTRAINT FK_LichSuDonHang_DonHang REFERENCES DonHang (MaDonHang),
    ThuTu      int           NOT NULL,
    TrangThai  varchar(20)   NOT NULL,
    ThoiGian   datetime2(0)  NOT NULL,
    MaTaiKhoan varchar(10)   NOT NULL CONSTRAINT FK_LichSuDonHang_TaiKhoan REFERENCES TaiKhoan (MaTaiKhoan),
    GhiChu     nvarchar(200) NULL,
    CONSTRAINT PK_LichSuDonHang PRIMARY KEY (MaDonHang, ThuTu)
);

CREATE TABLE PhieuNhap (
    MaPhieuNhap varchar(10)   NOT NULL CONSTRAINT PK_PhieuNhap PRIMARY KEY,
    NgayNhap    datetime2(0)  NOT NULL,
    NhaCungCap  nvarchar(150) NOT NULL,
    NguoiLap    varchar(30)   NOT NULL,
    GhiChu      nvarchar(500) NULL,
    TrangThai   varchar(10)   NOT NULL CONSTRAINT CK_PhieuNhap_TrangThai CHECK (TrangThai IN ('DaNhap', 'DaHuy')),
    NgayHuy     datetime2(0)  NULL,
    NguoiHuy    varchar(30)   NULL,
    LyDoHuy     nvarchar(200) NULL
);

CREATE TABLE ChiTietPhieuNhap (
    MaPhieuNhap varchar(10)    NOT NULL CONSTRAINT FK_ChiTietPhieuNhap_PhieuNhap REFERENCES PhieuNhap (MaPhieuNhap),
    MaSach      varchar(10)    NOT NULL CONSTRAINT FK_ChiTietPhieuNhap_Sach REFERENCES Sach (MaSach),
    ThuTu       int            NOT NULL,
    SoLuong     int            NOT NULL CONSTRAINT CK_ChiTietPhieuNhap_SoLuong CHECK (SoLuong >= 1),
    GiaNhap     decimal(18, 0) NOT NULL CONSTRAINT CK_ChiTietPhieuNhap_GiaNhap CHECK (GiaNhap > 0),
    CONSTRAINT PK_ChiTietPhieuNhap PRIMARY KEY (MaPhieuNhap, MaSach)
);

CREATE TABLE DanhGia (
    MaDanhGia   varchar(10)    NOT NULL CONSTRAINT PK_DanhGia PRIMARY KEY,
    MaSach      varchar(10)    NOT NULL CONSTRAINT FK_DanhGia_Sach REFERENCES Sach (MaSach),
    MaKhachHang varchar(10)    NOT NULL CONSTRAINT FK_DanhGia_KhachHang REFERENCES KhachHang (MaKhachHang),
    SoSao       int            NOT NULL CONSTRAINT CK_DanhGia_SoSao CHECK (SoSao BETWEEN 1 AND 5),
    NoiDung     nvarchar(1000) NULL,
    NgayViet    datetime2(0)   NOT NULL,
    NgaySua     datetime2(0)   NULL,
    TrangThai   varchar(10)    NOT NULL CONSTRAINT CK_DanhGia_TrangThai CHECK (TrangThai IN ('Hien', 'An')),
    CONSTRAINT UQ_DanhGia_SachKhach UNIQUE (MaSach, MaKhachHang)
);

CREATE TABLE NhatKy (
    MaNhatKy    varchar(10)   NOT NULL CONSTRAINT PK_NhatKy PRIMARY KEY,
    MaTaiKhoan  varchar(10)   NOT NULL CONSTRAINT FK_NhatKy_TaiKhoan REFERENCES TaiKhoan (MaTaiKhoan),
    MaDoiTuong  varchar(20)   NULL,
    ThoiGian    datetime2(0)  NOT NULL,
    TenDangNhap varchar(30)   NOT NULL,
    HanhDong    varchar(20)   NOT NULL,
    DoiTuong    varchar(20)   NOT NULL,
    NoiDung     nvarchar(500) NOT NULL
);";

        // View doanh thu theo tháng, cùng công thức với BaoCaoDoanhThu.xslt:
        // chỉ đơn HoanThanh, doanh thu = tiền hàng (SoLuong x DonGia) - GiamGia + PhiGiao.
        // CREATE VIEW phải là câu lệnh đầu tiên của batch nên chạy riêng.
        public const string TaoView = @"
CREATE VIEW vw_DoanhThuHoanThanh AS
SELECT CONVERT(char(7), d.NgayDat, 126)                              AS Thang,
       COUNT(*)                                                      AS SoDon,
       SUM(ct.SoCuon)                                                AS SoCuon,
       SUM(ct.TienHang)                                              AS TienHang,
       SUM(ISNULL(d.GiamGia, 0))                                     AS GiamGia,
       SUM(ISNULL(d.PhiGiao, 0))                                     AS PhiGiao,
       SUM(ct.TienHang - ISNULL(d.GiamGia, 0) + ISNULL(d.PhiGiao, 0)) AS DoanhThu
FROM DonHang d
CROSS APPLY (SELECT ISNULL(SUM(c.SoLuong), 0) AS SoCuon, ISNULL(SUM(c.SoLuong * c.DonGia), 0) AS TienHang
             FROM ChiTietDonHang c
             WHERE c.MaDonHang = d.MaDonHang) ct
WHERE d.TrangThai = 'HoanThanh'
GROUP BY CONVERT(char(7), d.NgayDat, 126);";

        // Thứ tự của phần tử trong cha (giữ thứ tự dòng chi tiết, bước lịch sử...):
        // đếm các anh em đứng trước nó bằng toán tử so thứ tự nút << của XQuery
        private static string ThuTu(string tenPhanTu) =>
            $"'for $i in . return count(../{tenPhanTu}[. << $i]) + 1', 'int'";

        // true / 1 -> 1, còn lại -> 0 (xs:boolean nhận cả 4 cách viết)
        private static string Bit(string duongDan) =>
            $"CASE {duongDan} WHEN 'true' THEN 1 WHEN '1' THEN 1 ELSE 0 END";

        // ===== XML -> SQL: mỗi câu đọc tham số @x (nội dung một file) bằng nodes() / value() =====
        public static readonly IReadOnlyList<LenhNap> NapDuLieu = new List<LenhNap>
        {
            new LenhNap("TheLoai", "TheLoai.xml", @"
INSERT INTO TheLoai (MaTheLoai, TenTheLoai, MoTa)
SELECT t.c.value('@MaTheLoai', 'varchar(10)'),
       t.c.value('(TenTheLoai/text())[1]', 'nvarchar(100)'),
       t.c.value('(MoTa/text())[1]', 'nvarchar(500)')
FROM @x.nodes('/DanhSachTheLoai/TheLoai') AS t(c);"),

            new LenhNap("Sach", "Sach.xml", @"
INSERT INTO Sach (MaSach, MaTheLoai, TrangThai, TenSach, TacGia, NhaXuatBan, NamXuatBan, ISBN, SoTrang, KhoSach,
                  GiaGoc, GiaBan, SoLuongTon, HinhAnh, MoTa)
SELECT s.c.value('@MaSach', 'varchar(10)'),
       s.c.value('@MaTheLoai', 'varchar(10)'),
       ISNULL(s.c.value('@TrangThai', 'varchar(10)'), 'DangBan'),
       s.c.value('(TenSach/text())[1]', 'nvarchar(200)'),
       s.c.value('(TacGia/text())[1]', 'nvarchar(100)'),
       s.c.value('(NhaXuatBan/text())[1]', 'nvarchar(100)'),
       s.c.value('(NamXuatBan/text())[1]', 'int'),
       s.c.value('(ISBN/text())[1]', 'varchar(20)'),
       s.c.value('(SoTrang/text())[1]', 'int'),
       s.c.value('(KhoSach/text())[1]', 'nvarchar(20)'),
       s.c.value('(GiaGoc/text())[1]', 'decimal(18, 0)'),
       s.c.value('(GiaBan/text())[1]', 'decimal(18, 0)'),
       s.c.value('(SoLuongTon/text())[1]', 'int'),
       s.c.value('(HinhAnh/text())[1]', 'varchar(100)'),
       s.c.value('(MoTa/text())[1]', 'nvarchar(2000)')
FROM @x.nodes('/DanhSachSach/Sach') AS s(c);"),

            new LenhNap("KhachHang", "KhachHang.xml", @"
INSERT INTO KhachHang (MaKhachHang, HoTen, SoDienThoai, Email, DiaChi)
SELECT k.c.value('@MaKhachHang', 'varchar(10)'),
       k.c.value('(HoTen/text())[1]', 'nvarchar(100)'),
       k.c.value('(SoDienThoai/text())[1]', 'varchar(10)'),
       k.c.value('(Email/text())[1]', 'nvarchar(100)'),
       k.c.value('(DiaChi/text())[1]', 'nvarchar(200)')
FROM @x.nodes('/DanhSachKhachHang/KhachHang') AS k(c);"),

            new LenhNap("TaiKhoan", "TaiKhoan.xml", $@"
INSERT INTO TaiKhoan (MaTaiKhoan, VaiTro, MaKhachHang, TrangThai, PhaiDoiMatKhau, TenDangNhap, MatKhauHash, Salt, LyDoKhoa)
SELECT t.c.value('@MaTaiKhoan', 'varchar(10)'),
       t.c.value('@VaiTro', 'varchar(10)'),
       t.c.value('@MaKhachHang', 'varchar(10)'),
       ISNULL(t.c.value('@TrangThai', 'varchar(10)'), 'HoatDong'),
       {Bit("t.c.value('@PhaiDoiMatKhau', 'varchar(5)')")},
       t.c.value('(TenDangNhap/text())[1]', 'varchar(30)'),
       t.c.value('(MatKhauHash/text())[1]', 'varchar(200)'),
       t.c.value('(Salt/text())[1]', 'varchar(200)'),
       t.c.value('(LyDoKhoa/text())[1]', 'nvarchar(200)')
FROM @x.nodes('/DanhSachTaiKhoan/TaiKhoan') AS t(c);"),

            new LenhNap("KhuyenMai", "KhuyenMai.xml", $@"
INSERT INTO KhuyenMai (MaKhuyenMai, MoTa, GiamPhanTram, GiamToiDa, GiamSoTien, DonToiThieu, NgayBatDau, NgayKetThuc,
                       SoLuotToiDa, MoiKhachMotLan, HoatDong)
SELECT k.c.value('@MaKhuyenMai', 'varchar(20)'),
       k.c.value('(MoTa/text())[1]', 'nvarchar(200)'),
       k.c.value('(GiamPhanTram/text())[1]', 'int'),
       k.c.value('(GiamToiDa/text())[1]', 'decimal(18, 0)'),
       k.c.value('(GiamSoTien/text())[1]', 'decimal(18, 0)'),
       k.c.value('(DonToiThieu/text())[1]', 'decimal(18, 0)'),
       k.c.value('(NgayBatDau/text())[1]', 'date'),
       k.c.value('(NgayKetThuc/text())[1]', 'date'),
       k.c.value('(SoLuotToiDa/text())[1]', 'int'),
       {Bit("k.c.value('(MoiKhachMotLan/text())[1]', 'varchar(5)')")},
       {Bit("k.c.value('(HoatDong/text())[1]', 'varchar(5)')")}
FROM @x.nodes('/DanhSachKhuyenMai/KhuyenMai') AS k(c);"),

            new LenhNap("TinhThanh", "PhiGiaoHang.xml", $@"
INSERT INTO TinhThanh (MaTinh, TenTinh, ThuTu)
SELECT t.c.value('@MaTinh', 'varchar(4)'),
       t.c.value('(text())[1]', 'nvarchar(50)'),
       t.c.value({ThuTu("TinhThanh")})
FROM @x.nodes('/BangPhiGiaoHang/TinhThanh') AS t(c);"),

            new LenhNap("CauHinhGiaoHang", "PhiGiaoHang.xml", @"
INSERT INTO CauHinhGiaoHang (Id, MienPhiTu)
SELECT 1, @x.value('(/BangPhiGiaoHang/@MienPhiTu)[1]', 'decimal(18, 0)');"),

            new LenhNap("KhuVuc", "PhiGiaoHang.xml", $@"
INSERT INTO KhuVuc (MaKhuVuc, TenKhuVuc, MoTa, PhiGiao, SoNgayToiThieu, SoNgayToiDa, HoatDong)
SELECT k.c.value('@MaKhuVuc', 'varchar(10)'),
       k.c.value('(TenKhuVuc/text())[1]', 'nvarchar(100)'),
       k.c.value('(MoTa/text())[1]', 'nvarchar(300)'),
       k.c.value('(PhiGiao/text())[1]', 'decimal(18, 0)'),
       k.c.value('(SoNgayToiThieu/text())[1]', 'int'),
       k.c.value('(SoNgayToiDa/text())[1]', 'int'),
       {Bit("k.c.value('(HoatDong/text())[1]', 'varchar(5)')")}
FROM @x.nodes('/BangPhiGiaoHang/KhuVuc') AS k(c);"),

            new LenhNap("PhamVi", "PhiGiaoHang.xml", $@"
INSERT INTO PhamVi (MaKhuVuc, MaTinh, ThuTu)
SELECT k.c.value('@MaKhuVuc', 'varchar(10)'),
       p.c.value('@MaTinh', 'varchar(4)'),
       p.c.value({ThuTu("PhamVi")})
FROM @x.nodes('/BangPhiGiaoHang/KhuVuc') AS k(c)
CROSS APPLY k.c.nodes('PhamVi') AS p(c);"),

            new LenhNap("DonHang", "DonHang.xml", @"
INSERT INTO DonHang (MaDonHang, MaKhachHang, NgayDat, TrangThai, NguoiNhan, SoDienThoai, DiaChiGiao, GhiChu,
                     GiamGia, MaKhuyenMai, PhiGiao, MaKhuVuc)
SELECT d.c.value('@MaDonHang', 'varchar(10)'),
       d.c.value('@MaKhachHang', 'varchar(10)'),
       d.c.value('(NgayDat/text())[1]', 'datetime2(0)'),
       d.c.value('(TrangThai/text())[1]', 'varchar(20)'),
       d.c.value('(NguoiNhan/text())[1]', 'nvarchar(100)'),
       d.c.value('(SoDienThoai/text())[1]', 'varchar(10)'),
       d.c.value('(DiaChiGiao/text())[1]', 'nvarchar(200)'),
       d.c.value('(GhiChu/text())[1]', 'nvarchar(500)'),
       d.c.value('(GiamGia/text())[1]', 'decimal(18, 0)'),
       d.c.value('(GiamGia/@MaKhuyenMai)[1]', 'varchar(20)'),
       d.c.value('(PhiGiao/text())[1]', 'decimal(18, 0)'),
       d.c.value('(PhiGiao/@MaKhuVuc)[1]', 'varchar(10)')
FROM @x.nodes('/DanhSachDonHang/DonHang') AS d(c);"),

            new LenhNap("ChiTietDonHang", "DonHang.xml", $@"
INSERT INTO ChiTietDonHang (MaDonHang, MaSach, ThuTu, SoLuong, DonGia)
SELECT d.c.value('@MaDonHang', 'varchar(10)'),
       ct.c.value('@MaSach', 'varchar(10)'),
       ct.c.value({ThuTu("ChiTiet")}),
       ct.c.value('(SoLuong/text())[1]', 'int'),
       ct.c.value('(DonGia/text())[1]', 'decimal(18, 0)')
FROM @x.nodes('/DanhSachDonHang/DonHang') AS d(c)
CROSS APPLY d.c.nodes('ChiTiet') AS ct(c);"),

            new LenhNap("LichSuDonHang", "DonHang.xml", $@"
INSERT INTO LichSuDonHang (MaDonHang, ThuTu, TrangThai, ThoiGian, MaTaiKhoan, GhiChu)
SELECT d.c.value('@MaDonHang', 'varchar(10)'),
       b.c.value({ThuTu("Buoc")}),
       b.c.value('@TrangThai', 'varchar(20)'),
       b.c.value('@ThoiGian', 'datetime2(0)'),
       b.c.value('@MaTaiKhoan', 'varchar(10)'),
       NULLIF(b.c.value('(text())[1]', 'nvarchar(200)'), N'')
FROM @x.nodes('/DanhSachDonHang/DonHang') AS d(c)
CROSS APPLY d.c.nodes('LichSu/Buoc') AS b(c);"),

            new LenhNap("PhieuNhap", "PhieuNhap.xml", @"
INSERT INTO PhieuNhap (MaPhieuNhap, NgayNhap, NhaCungCap, NguoiLap, GhiChu, TrangThai, NgayHuy, NguoiHuy, LyDoHuy)
SELECT p.c.value('@MaPhieuNhap', 'varchar(10)'),
       p.c.value('(NgayNhap/text())[1]', 'datetime2(0)'),
       p.c.value('(NhaCungCap/text())[1]', 'nvarchar(150)'),
       p.c.value('(NguoiLap/text())[1]', 'varchar(30)'),
       p.c.value('(GhiChu/text())[1]', 'nvarchar(500)'),
       p.c.value('(TrangThai/text())[1]', 'varchar(10)'),
       p.c.value('(Huy/NgayHuy/text())[1]', 'datetime2(0)'),
       p.c.value('(Huy/NguoiHuy/text())[1]', 'varchar(30)'),
       p.c.value('(Huy/LyDo/text())[1]', 'nvarchar(200)')
FROM @x.nodes('/DanhSachPhieuNhap/PhieuNhap') AS p(c);"),

            new LenhNap("ChiTietPhieuNhap", "PhieuNhap.xml", $@"
INSERT INTO ChiTietPhieuNhap (MaPhieuNhap, MaSach, ThuTu, SoLuong, GiaNhap)
SELECT p.c.value('@MaPhieuNhap', 'varchar(10)'),
       ct.c.value('@MaSach', 'varchar(10)'),
       ct.c.value({ThuTu("ChiTiet")}),
       ct.c.value('(SoLuong/text())[1]', 'int'),
       ct.c.value('(GiaNhap/text())[1]', 'decimal(18, 0)')
FROM @x.nodes('/DanhSachPhieuNhap/PhieuNhap') AS p(c)
CROSS APPLY p.c.nodes('ChiTiet') AS ct(c);"),

            new LenhNap("DanhGia", "DanhGia.xml", @"
INSERT INTO DanhGia (MaDanhGia, MaSach, MaKhachHang, SoSao, NoiDung, NgayViet, NgaySua, TrangThai)
SELECT g.c.value('@MaDanhGia', 'varchar(10)'),
       g.c.value('@MaSach', 'varchar(10)'),
       g.c.value('@MaKhachHang', 'varchar(10)'),
       g.c.value('(SoSao/text())[1]', 'int'),
       g.c.value('(NoiDung/text())[1]', 'nvarchar(1000)'),
       g.c.value('(NgayViet/text())[1]', 'datetime2(0)'),
       g.c.value('(NgaySua/text())[1]', 'datetime2(0)'),
       g.c.value('(TrangThai/text())[1]', 'varchar(10)')
FROM @x.nodes('/DanhSachDanhGia/DanhGia') AS g(c);"),

            new LenhNap("NhatKy", "NhatKy.xml", NapNhatKy),
        };

        // Nhật ký: chỉ thêm dòng chưa có trong bảng. Dùng cả khi nạp lại toàn bộ (bảng rỗng)
        // lẫn khi chỉ cần đẩy thêm dòng nhật ký mới ghi sau một lần đồng bộ.
        public const string NapNhatKy = @"
INSERT INTO NhatKy (MaNhatKy, MaTaiKhoan, MaDoiTuong, ThoiGian, TenDangNhap, HanhDong, DoiTuong, NoiDung)
SELECT n.c.value('@MaNhatKy', 'varchar(10)'),
       n.c.value('@MaTaiKhoan', 'varchar(10)'),
       n.c.value('@MaDoiTuong', 'varchar(20)'),
       n.c.value('(ThoiGian/text())[1]', 'datetime2(0)'),
       n.c.value('(TenDangNhap/text())[1]', 'varchar(30)'),
       n.c.value('(HanhDong/text())[1]', 'varchar(20)'),
       n.c.value('(DoiTuong/text())[1]', 'varchar(20)'),
       n.c.value('(NoiDung/text())[1]', 'nvarchar(500)')
FROM @x.nodes('/DanhSachNhatKy/NhatKy') AS n(c)
WHERE NOT EXISTS (SELECT 1 FROM NhatKy k WHERE k.MaNhatKy = n.c.value('@MaNhatKy', 'varchar(10)'));";

        // ===== SQL -> XML: mỗi file một câu SELECT ... FOR XML PATH, dựng đúng thứ tự phần tử như trong .xsd =====
        // Câu ngoài cùng luôn trả 1 dòng nên bảng rỗng vẫn ra được phần tử gốc rỗng.
        // Cột NULL không sinh phần tử / thuộc tính, đúng với minOccurs="0" và use="optional".
        public static readonly IReadOnlyDictionary<string, string> XuatXml = new Dictionary<string, string>
        {
            ["TheLoai.xml"] = @"
SELECT (SELECT t.MaTheLoai  AS '@MaTheLoai',
               t.TenTheLoai AS 'TenTheLoai',
               t.MoTa       AS 'MoTa'
        FROM TheLoai t
        ORDER BY t.MaTheLoai
        FOR XML PATH('TheLoai'), TYPE)
FOR XML PATH('DanhSachTheLoai'), TYPE;",

            ["Sach.xml"] = @"
SELECT (SELECT s.MaSach     AS '@MaSach',
               s.MaTheLoai  AS '@MaTheLoai',
               CASE WHEN s.TrangThai <> 'DangBan' THEN s.TrangThai END AS '@TrangThai',
               s.TenSach    AS 'TenSach',
               s.TacGia     AS 'TacGia',
               s.NhaXuatBan AS 'NhaXuatBan',
               s.NamXuatBan AS 'NamXuatBan',
               s.ISBN       AS 'ISBN',
               s.SoTrang    AS 'SoTrang',
               s.KhoSach    AS 'KhoSach',
               s.GiaGoc     AS 'GiaGoc',
               s.GiaBan     AS 'GiaBan',
               s.SoLuongTon AS 'SoLuongTon',
               s.HinhAnh    AS 'HinhAnh',
               s.MoTa       AS 'MoTa'
        FROM Sach s
        ORDER BY s.MaSach
        FOR XML PATH('Sach'), TYPE)
FOR XML PATH('DanhSachSach'), TYPE;",

            ["KhachHang.xml"] = @"
SELECT (SELECT k.MaKhachHang AS '@MaKhachHang',
               k.HoTen       AS 'HoTen',
               k.SoDienThoai AS 'SoDienThoai',
               k.Email       AS 'Email',
               k.DiaChi      AS 'DiaChi'
        FROM KhachHang k
        ORDER BY k.MaKhachHang
        FOR XML PATH('KhachHang'), TYPE)
FOR XML PATH('DanhSachKhachHang'), TYPE;",

            ["TaiKhoan.xml"] = @"
SELECT (SELECT t.MaTaiKhoan  AS '@MaTaiKhoan',
               t.VaiTro      AS '@VaiTro',
               t.MaKhachHang AS '@MaKhachHang',
               CASE WHEN t.TrangThai <> 'HoatDong' THEN t.TrangThai END AS '@TrangThai',
               CASE WHEN t.PhaiDoiMatKhau = 1 THEN 'true' END AS '@PhaiDoiMatKhau',
               t.TenDangNhap AS 'TenDangNhap',
               t.MatKhauHash AS 'MatKhauHash',
               t.Salt        AS 'Salt',
               t.LyDoKhoa    AS 'LyDoKhoa'
        FROM TaiKhoan t
        ORDER BY t.MaTaiKhoan
        FOR XML PATH('TaiKhoan'), TYPE)
FOR XML PATH('DanhSachTaiKhoan'), TYPE;",

            ["KhuyenMai.xml"] = @"
SELECT (SELECT k.MaKhuyenMai  AS '@MaKhuyenMai',
               k.MoTa         AS 'MoTa',
               k.GiamPhanTram AS 'GiamPhanTram',
               k.GiamToiDa    AS 'GiamToiDa',
               k.GiamSoTien   AS 'GiamSoTien',
               k.DonToiThieu  AS 'DonToiThieu',
               k.NgayBatDau   AS 'NgayBatDau',
               k.NgayKetThuc  AS 'NgayKetThuc',
               k.SoLuotToiDa  AS 'SoLuotToiDa',
               CASE WHEN k.MoiKhachMotLan = 1 THEN 'true' ELSE 'false' END AS 'MoiKhachMotLan',
               CASE WHEN k.HoatDong = 1 THEN 'true' ELSE 'false' END AS 'HoatDong'
        FROM KhuyenMai k
        ORDER BY k.MaKhuyenMai
        FOR XML PATH('KhuyenMai'), TYPE)
FOR XML PATH('DanhSachKhuyenMai'), TYPE;",

            ["PhiGiaoHang.xml"] = @"
SELECT (SELECT c.MienPhiTu FROM CauHinhGiaoHang c WHERE c.Id = 1) AS '@MienPhiTu',
       (SELECT t.MaTinh  AS '@MaTinh',
               t.TenTinh AS 'text()'
        FROM TinhThanh t
        ORDER BY t.ThuTu
        FOR XML PATH('TinhThanh'), TYPE),
       (SELECT k.MaKhuVuc       AS '@MaKhuVuc',
               k.TenKhuVuc      AS 'TenKhuVuc',
               k.MoTa           AS 'MoTa',
               k.PhiGiao        AS 'PhiGiao',
               k.SoNgayToiThieu AS 'SoNgayToiThieu',
               k.SoNgayToiDa    AS 'SoNgayToiDa',
               CASE WHEN k.HoatDong = 1 THEN 'true' ELSE 'false' END AS 'HoatDong',
               (SELECT p.MaTinh AS '@MaTinh'
                FROM PhamVi p
                WHERE p.MaKhuVuc = k.MaKhuVuc
                ORDER BY p.ThuTu
                FOR XML PATH('PhamVi'), TYPE)
        FROM KhuVuc k
        ORDER BY k.MaKhuVuc
        FOR XML PATH('KhuVuc'), TYPE)
FOR XML PATH('BangPhiGiaoHang'), TYPE;",

            ["DonHang.xml"] = @"
SELECT (SELECT d.MaDonHang   AS '@MaDonHang',
               d.MaKhachHang AS '@MaKhachHang',
               d.NgayDat     AS 'NgayDat',
               d.TrangThai   AS 'TrangThai',
               d.NguoiNhan   AS 'NguoiNhan',
               d.SoDienThoai AS 'SoDienThoai',
               d.DiaChiGiao  AS 'DiaChiGiao',
               d.GhiChu      AS 'GhiChu',
               (SELECT d.MaKhuyenMai AS '@MaKhuyenMai', d.GiamGia AS 'text()'
                WHERE d.GiamGia IS NOT NULL
                FOR XML PATH('GiamGia'), TYPE),
               (SELECT d.MaKhuVuc AS '@MaKhuVuc', d.PhiGiao AS 'text()'
                WHERE d.PhiGiao IS NOT NULL
                FOR XML PATH('PhiGiao'), TYPE),
               (SELECT c.MaSach AS '@MaSach', c.SoLuong AS 'SoLuong', c.DonGia AS 'DonGia'
                FROM ChiTietDonHang c
                WHERE c.MaDonHang = d.MaDonHang
                ORDER BY c.ThuTu
                FOR XML PATH('ChiTiet'), TYPE),
               (SELECT b.TrangThai AS '@TrangThai', b.ThoiGian AS '@ThoiGian', b.MaTaiKhoan AS '@MaTaiKhoan',
                       b.GhiChu AS 'text()'
                FROM LichSuDonHang b
                WHERE b.MaDonHang = d.MaDonHang
                ORDER BY b.ThuTu
                FOR XML PATH('Buoc'), ROOT('LichSu'), TYPE)
        FROM DonHang d
        ORDER BY d.MaDonHang
        FOR XML PATH('DonHang'), TYPE)
FOR XML PATH('DanhSachDonHang'), TYPE;",

            ["PhieuNhap.xml"] = @"
SELECT (SELECT p.MaPhieuNhap AS '@MaPhieuNhap',
               p.NgayNhap    AS 'NgayNhap',
               p.NhaCungCap  AS 'NhaCungCap',
               p.NguoiLap    AS 'NguoiLap',
               p.GhiChu      AS 'GhiChu',
               p.TrangThai   AS 'TrangThai',
               (SELECT p.NgayHuy AS 'NgayHuy', p.NguoiHuy AS 'NguoiHuy', p.LyDoHuy AS 'LyDo'
                WHERE p.NgayHuy IS NOT NULL
                FOR XML PATH('Huy'), TYPE),
               (SELECT c.MaSach AS '@MaSach', c.SoLuong AS 'SoLuong', c.GiaNhap AS 'GiaNhap'
                FROM ChiTietPhieuNhap c
                WHERE c.MaPhieuNhap = p.MaPhieuNhap
                ORDER BY c.ThuTu
                FOR XML PATH('ChiTiet'), TYPE)
        FROM PhieuNhap p
        ORDER BY p.MaPhieuNhap
        FOR XML PATH('PhieuNhap'), TYPE)
FOR XML PATH('DanhSachPhieuNhap'), TYPE;",

            ["DanhGia.xml"] = @"
SELECT (SELECT g.MaDanhGia   AS '@MaDanhGia',
               g.MaSach      AS '@MaSach',
               g.MaKhachHang AS '@MaKhachHang',
               g.SoSao       AS 'SoSao',
               g.NoiDung     AS 'NoiDung',
               g.NgayViet    AS 'NgayViet',
               g.NgaySua     AS 'NgaySua',
               g.TrangThai   AS 'TrangThai'
        FROM DanhGia g
        ORDER BY g.MaDanhGia
        FOR XML PATH('DanhGia'), TYPE)
FOR XML PATH('DanhSachDanhGia'), TYPE;",

            ["NhatKy.xml"] = @"
SELECT (SELECT n.MaNhatKy    AS '@MaNhatKy',
               n.MaTaiKhoan  AS '@MaTaiKhoan',
               n.MaDoiTuong  AS '@MaDoiTuong',
               n.ThoiGian    AS 'ThoiGian',
               n.TenDangNhap AS 'TenDangNhap',
               n.HanhDong    AS 'HanhDong',
               n.DoiTuong    AS 'DoiTuong',
               n.NoiDung     AS 'NoiDung'
        FROM NhatKy n
        ORDER BY n.MaNhatKy
        FOR XML PATH('NhatKy'), TYPE)
FOR XML PATH('DanhSachNhatKy'), TYPE;",
        };

        // Script tải về để chạy tay trong SSMS: tạo bảng + view (chưa có dữ liệu)
        public static string TaoScript(string tenCoSoDuLieu, string mayChu)
        {
            return $@"-- Gác Sách: lược đồ SQL Server tương ứng với các file XML trong App_Data
-- Máy chủ cấu hình: {mayChu}
-- Sinh tự động từ trang Quản trị > XML <-> SQL. Dữ liệu được nạp bằng nút ""Ghi XML vào SQL"".

IF DB_ID(N'{tenCoSoDuLieu}') IS NULL
    CREATE DATABASE [{tenCoSoDuLieu}];
GO
USE [{tenCoSoDuLieu}];
GO
{XoaBang.Trim()}
GO
{TaoBang.Trim()}
GO
{TaoView.Trim()}
GO
";
        }
    }
}
