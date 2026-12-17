using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using BanSach.DAL;
using BanSach.DTO;

namespace BanSach.BLL
{
    public class TaiKhoanBLL
    {
        // Hash giả dùng khi tên đăng nhập không tồn tại, để thời gian xử lý giống hệt trường hợp có tài khoản
        private static readonly (string Hash, string Salt) HashGia = MatKhauHelper.TaoHash("khong-dung");

        // Khớp TenDangNhapType trong TaiKhoan.xsd
        private static readonly Regex MauTenDangNhap = new Regex(@"^[A-Za-z0-9_.]{3,30}$");

        // Mật khẩu tạm: bỏ các ký tự dễ đọc nhầm khi báo qua điện thoại (0/O, 1/l/I)
        private const string ChuMatKhauTam = "abcdefghijkmnpqrstuvwxyz";
        private const string SoMatKhauTam = "23456789";
        private const int DoDaiMatKhauTam = 10;

        private readonly TaiKhoanDAL _taiKhoanDal;
        private readonly KhachHangDAL _khachHangDal;
        private readonly DonHangDAL _donHangDal;
        private readonly NhatKyBLL _nhatKyBll;

        public TaiKhoanBLL(TaiKhoanDAL taiKhoanDal, KhachHangDAL khachHangDal, DonHangDAL donHangDal, NhatKyBLL nhatKyBll)
        {
            _taiKhoanDal = taiKhoanDal;
            _khachHangDal = khachHangDal;
            _donHangDal = donHangDal;
            _nhatKyBll = nhatKyBll;
        }

        // Tem bảo mật gắn vào cookie đăng nhập, rút ra từ salt + hash mật khẩu đang lưu trong TaiKhoan.xml.
        // Mỗi lần đổi mật khẩu sinh salt mới nên tem đổi theo: cookie cũ (máy khác, trình duyệt khác) mang tem cũ
        // bị từ chối ở lần gọi kế tiếp. Không cần thêm trường nào vào TaiKhoan.xml / TaiKhoan.xsd.
        public static string TaoTemBaoMat(TaiKhoan taiKhoan)
        {
            var bam = SHA256.HashData(Encoding.UTF8.GetBytes(taiKhoan.Salt + ":" + taiKhoan.MatKhauHash));
            return Convert.ToBase64String(bam, 0, 12);
        }

        // Cookie còn dùng được không: tài khoản còn, chưa bị khóa, tem khớp (chưa đổi mật khẩu), vai trò và hồ sơ khách không đổi.
        // Admin khóa tài khoản là phiên đang mở của tài khoản đó hết hiệu lực ngay ở request kế tiếp
        public bool PhienConHieuLuc(string? maTaiKhoan, string? tem, string? vaiTro, string? maKhachHang)
        {
            if (string.IsNullOrEmpty(maTaiKhoan) || string.IsNullOrEmpty(tem))
            {
                return false;
            }
            var taiKhoan = _taiKhoanDal.LayTheoMa(maTaiKhoan);
            return taiKhoan != null
                && taiKhoan.TrangThai != TrangThaiTaiKhoan.BiKhoa
                && tem == TaoTemBaoMat(taiKhoan)
                && taiKhoan.VaiTro == vaiTro
                && (taiKhoan.MaKhachHang ?? string.Empty) == (maKhachHang ?? string.Empty);
        }

        // Trả về tài khoản nếu đúng tên + mật khẩu, sai thì null (không nói rõ sai tên hay sai mật khẩu)
        public TaiKhoan? DangNhap(string? tenDangNhap, string? matKhau)
        {
            var ten = (tenDangNhap ?? string.Empty).Trim();
            if (ten.Length == 0 || ten.Length > 30 || string.IsNullOrEmpty(matKhau) || matKhau.Length > 100)
            {
                return null;
            }

            var taiKhoan = _taiKhoanDal.LayTheoTenDangNhap(ten);
            if (taiKhoan == null)
            {
                // Vẫn băm một lần để kẻ dò không phân biệt được "sai tên" và "sai mật khẩu" qua thời gian phản hồi
                MatKhauHelper.KiemTra(matKhau, HashGia.Hash, HashGia.Salt);
                return null;
            }

            if (!MatKhauHelper.KiemTra(matKhau, taiKhoan.MatKhauHash, taiKhoan.Salt))
            {
                return null;
            }

            // Chỉ báo "bị khóa" khi mật khẩu đã đúng: người đoán mò không biết được tài khoản nào đang bị khóa
            if (taiKhoan.TrangThai == TrangThaiTaiKhoan.BiKhoa)
            {
                throw new LoiNghiepVuException(LoaiLoi.KhongCoQuyen,
                    $"Tài khoản {taiKhoan.TenDangNhap} đang bị khóa. Liên hệ cửa hàng để được mở lại.",
                    string.IsNullOrEmpty(taiKhoan.LyDoKhoa) ? null : new List<string> { $"Lý do: {taiKhoan.LyDoKhoa}" });
            }
            return taiKhoan;
        }

        // Khách tự đăng ký. Nếu số điện thoại trùng một hồ sơ admin đã tạo (chưa có tài khoản) và họ tên khớp
        // thì gắn tài khoản vào hồ sơ đó; còn lại tạo hồ sơ mới. Ghi 2 file: KhachHang.xml (nếu cần) và TaiKhoan.xml.
        public (TaiKhoan TaiKhoan, bool GanHoSoCu) DangKy(DangKyYeuCau yeuCau)
        {
            var tenDangNhap = (yeuCau.TenDangNhap ?? string.Empty).Trim();

            var kiemTra = new BoKiemTra();
            var hoSo = KhachHangBLL.ChuanHoaHoSo(new KhachHang
            {
                HoTen = yeuCau.HoTen ?? string.Empty,
                SoDienThoai = yeuCau.SoDienThoai ?? string.Empty,
                Email = yeuCau.Email,
                DiaChi = yeuCau.DiaChi ?? string.Empty
            }, kiemTra);
            kiemTra.Them(!MauTenDangNhap.IsMatch(tenDangNhap),
                "Tên đăng nhập 3-30 ký tự, chỉ gồm chữ không dấu, số, dấu chấm hoặc gạch dưới");
            KiemTraMatKhauMoi(kiemTra, yeuCau.MatKhau, tenDangNhap);
            kiemTra.NemNeuCoLoi();

            lock (XmlStore.Khoa)
            {
                var trungTen = _taiKhoanDal.LayTatCa()
                    .Any(tk => string.Equals(tk.TenDangNhap, tenDangNhap, StringComparison.OrdinalIgnoreCase));
                if (trungTen)
                {
                    throw LoiNghiepVuException.XungDot($"Tên đăng nhập \"{tenDangNhap}\" đã có người dùng");
                }

                var danhSachKhach = _khachHangDal.LayTatCa();
                var hoSoCoSan = danhSachKhach.FirstOrDefault(kh => kh.SoDienThoai == hoSo.SoDienThoai);
                string maKhachHang;

                if (hoSoCoSan != null)
                {
                    if (_taiKhoanDal.LayTheoMaKhachHang(hoSoCoSan.MaKhachHang) != null)
                    {
                        throw LoiNghiepVuException.XungDot("Số điện thoại này đã đăng ký tài khoản. Hãy đăng nhập, hoặc dùng số khác.");
                    }

                    // Chỉ biết số điện thoại thì chưa đủ để nhận hồ sơ của người khác: họ tên cũng phải khớp
                    if (ChuanHoa.BoDau(hoSoCoSan.HoTen) != ChuanHoa.BoDau(hoSo.HoTen))
                    {
                        throw LoiNghiepVuException.XungDot(
                            "Số điện thoại này đã có hồ sơ ở cửa hàng với họ tên khác. Kiểm tra lại họ tên hoặc liên hệ cửa hàng.");
                    }

                    maKhachHang = hoSoCoSan.MaKhachHang;
                }
                else
                {
                    var trungEmail = hoSo.Email != null && danhSachKhach
                        .Any(kh => string.Equals(kh.Email, hoSo.Email, StringComparison.OrdinalIgnoreCase));
                    if (trungEmail)
                    {
                        throw LoiNghiepVuException.XungDot($"Email {hoSo.Email} đã được dùng cho một khách hàng khác");
                    }

                    hoSo.MaKhachHang = _khachHangDal.TaoMaMoi();
                    _khachHangDal.Them(hoSo);
                    maKhachHang = hoSo.MaKhachHang;
                }

                var (hash, salt) = MatKhauHelper.TaoHash(yeuCau.MatKhau!);
                var taiKhoan = new TaiKhoan
                {
                    MaTaiKhoan = _taiKhoanDal.TaoMaMoi(),
                    VaiTro = VaiTro.KhachHang,
                    MaKhachHang = maKhachHang,
                    TenDangNhap = tenDangNhap,
                    MatKhauHash = hash,
                    Salt = salt
                };
                _taiKhoanDal.Them(taiKhoan);

                // Người thực hiện là chính tài khoản vừa tạo (khách tự đăng ký, chưa có ai đăng nhập)
                var nguoiTao = new NguoiThucHien
                {
                    MaTaiKhoan = taiKhoan.MaTaiKhoan,
                    TenDangNhap = taiKhoan.TenDangNhap,
                    VaiTro = taiKhoan.VaiTro,
                    MaKhachHang = taiKhoan.MaKhachHang
                };
                _nhatKyBll.Ghi(nguoiTao, HanhDongNhatKy.DangKy, DoiTuongNhatKy.TaiKhoan, taiKhoan.MaTaiKhoan,
                    hoSoCoSan != null
                        ? $"Khách tự đăng ký tài khoản {tenDangNhap}, gắn vào hồ sơ có sẵn {maKhachHang} (khớp số điện thoại và họ tên)"
                        : $"Khách tự đăng ký tài khoản {tenDangNhap}, tạo hồ sơ mới {maKhachHang}");

                return (taiKhoan, hoSoCoSan != null);
            }
        }

        // Đổi xong trả về tài khoản mới để tầng Web cấp lại cookie (tem mới) cho phiên đang dùng;
        // các phiên khác của tài khoản này tự hết hiệu lực vì tem cũ không còn khớp
        public TaiKhoan DoiMatKhau(NguoiThucHien nguoi, DoiMatKhauYeuCau yeuCau)
        {
            lock (XmlStore.Khoa)
            {
                var taiKhoan = _taiKhoanDal.LayTheoMa(nguoi.MaTaiKhoan)
                    ?? throw LoiNghiepVuException.KhongTimThay("Không tìm thấy tài khoản");

                if (string.IsNullOrEmpty(yeuCau.MatKhauCu) || yeuCau.MatKhauCu.Length > 100 ||
                    !MatKhauHelper.KiemTra(yeuCau.MatKhauCu, taiKhoan.MatKhauHash, taiKhoan.Salt))
                {
                    throw new SaiMatKhauHienTaiException();
                }

                var kiemTra = new BoKiemTra();
                KiemTraMatKhauMoi(kiemTra, yeuCau.MatKhauMoi, taiKhoan.TenDangNhap);
                kiemTra.Them(yeuCau.MatKhauMoi == yeuCau.MatKhauCu, "Mật khẩu mới phải khác mật khẩu hiện tại");
                kiemTra.NemNeuCoLoi();

                var dungMatKhauTam = taiKhoan.PhaiDoiMatKhau;
                var (hash, salt) = MatKhauHelper.TaoHash(yeuCau.MatKhauMoi!);
                taiKhoan.MatKhauHash = hash;
                taiKhoan.Salt = salt;
                taiKhoan.PhaiDoiMatKhau = false;
                _taiKhoanDal.CapNhat(taiKhoan);

                _nhatKyBll.Ghi(nguoi, HanhDongNhatKy.DoiMatKhau, DoiTuongNhatKy.TaiKhoan, taiKhoan.MaTaiKhoan,
                    dungMatKhauTam
                        ? "Đổi mật khẩu tạm do cửa hàng cấp sang mật khẩu riêng"
                        : "Đổi mật khẩu. Các phiên đăng nhập khác của tài khoản này bị đăng xuất");
                return taiKhoan;
            }
        }

        // =====================================================================
        // Phía quản trị: danh sách, khóa / mở khóa, cấp mật khẩu tạm, thêm admin
        // =====================================================================

        // Danh sách tài khoản kèm họ tên, số điện thoại (KhachHang.xml) và số đơn (DonHang.xml).
        // Admin xếp trước, rồi theo mã tài khoản
        public List<TaiKhoanQuanTri> LayDanhSachQuanTri(BoLocTaiKhoan boLoc, NguoiThucHien nguoi)
        {
            var vaiTro = string.IsNullOrWhiteSpace(boLoc.VaiTro) ? null : boLoc.VaiTro.Trim();
            var trangThai = string.IsNullOrWhiteSpace(boLoc.TrangThai) ? null : boLoc.TrangThai.Trim();
            if (vaiTro != null && vaiTro != VaiTro.Admin && vaiTro != VaiTro.KhachHang)
            {
                throw new LoiNghiepVuException(LoaiLoi.KhongHopLe, $"Vai trò \"{vaiTro}\" không hợp lệ");
            }
            if (trangThai != null && trangThai != TrangThaiTaiKhoan.HoatDong && trangThai != TrangThaiTaiKhoan.BiKhoa)
            {
                throw new LoiNghiepVuException(LoaiLoi.KhongHopLe, $"Trạng thái \"{trangThai}\" không hợp lệ");
            }

            var khachTheoMa = _khachHangDal.LayTatCa().ToDictionary(kh => kh.MaKhachHang);
            var soDonTheoKhach = _donHangDal.DemTheoTungKhachHang();

            var danhSach = _taiKhoanDal.LayTatCa().Select(tk =>
            {
                KhachHang? kh = null;
                if (tk.MaKhachHang != null)
                {
                    khachTheoMa.TryGetValue(tk.MaKhachHang, out kh);
                }
                return new TaiKhoanQuanTri
                {
                    MaTaiKhoan = tk.MaTaiKhoan,
                    TenDangNhap = tk.TenDangNhap,
                    VaiTro = tk.VaiTro,
                    MaKhachHang = tk.MaKhachHang,
                    HoTen = kh?.HoTen,
                    SoDienThoai = kh?.SoDienThoai,
                    SoDonHang = tk.MaKhachHang == null ? 0 : soDonTheoKhach.GetValueOrDefault(tk.MaKhachHang),
                    TrangThai = tk.TrangThai,
                    LyDoKhoa = tk.LyDoKhoa,
                    PhaiDoiMatKhau = tk.PhaiDoiMatKhau,
                    LaToi = tk.MaTaiKhoan == nguoi.MaTaiKhoan
                };
            });

            if (vaiTro != null)
            {
                danhSach = danhSach.Where(tk => tk.VaiTro == vaiTro);
            }
            if (trangThai != null)
            {
                danhSach = danhSach.Where(tk => tk.TrangThai == trangThai);
            }

            var tim = ChuanHoa.BoDau(ChuanHoa.MotDong(boLoc.TuKhoa));
            if (tim.Length > 0)
            {
                danhSach = danhSach.Where(tk => ChuanHoa.BoDau(string.Join(" ",
                    tk.MaTaiKhoan, tk.TenDangNhap, tk.MaKhachHang, tk.HoTen, tk.SoDienThoai)).Contains(tim));
            }

            return danhSach
                .OrderBy(tk => tk.VaiTro == VaiTro.Admin ? 0 : 1)
                .ThenBy(tk => tk.MaTaiKhoan)
                .ToList();
        }

        // Khóa: tài khoản không đăng nhập được nữa, phiên đang mở bị đăng xuất (PhienConHieuLuc).
        // Đơn hàng, đánh giá của khách vẫn giữ nguyên để cửa hàng xử lý tiếp
        public TaiKhoan Khoa(string ma, string? lyDo, NguoiThucHien nguoi)
        {
            var lyDoChuan = ChuanHoa.MotDong(lyDo);
            var kiemTra = new BoKiemTra();
            kiemTra.Them(lyDoChuan.Length < 5, "Nhập lý do khóa (ít nhất 5 ký tự), khách sẽ thấy lý do này khi đăng nhập");
            kiemTra.ToiDa(lyDoChuan, "Lý do khóa", 200);
            kiemTra.NemNeuCoLoi();

            lock (XmlStore.Khoa)
            {
                var taiKhoan = LayTaiKhoanKhac(ma, nguoi, "Không tự khóa tài khoản đang dùng được");
                if (taiKhoan.TrangThai == TrangThaiTaiKhoan.BiKhoa)
                {
                    throw LoiNghiepVuException.XungDot($"Tài khoản {taiKhoan.TenDangNhap} đã bị khóa rồi");
                }

                taiKhoan.TrangThai = TrangThaiTaiKhoan.BiKhoa;
                taiKhoan.LyDoKhoa = lyDoChuan;
                _taiKhoanDal.CapNhat(taiKhoan);
                _nhatKyBll.Ghi(nguoi, HanhDongNhatKy.DoiTrangThai, DoiTuongNhatKy.TaiKhoan, taiKhoan.MaTaiKhoan,
                    $"Khóa tài khoản {taiKhoan.TenDangNhap}{MoTaChuTaiKhoan(taiKhoan)}. Lý do: {lyDoChuan}");
                return taiKhoan;
            }
        }

        public TaiKhoan MoKhoa(string ma, NguoiThucHien nguoi)
        {
            lock (XmlStore.Khoa)
            {
                var taiKhoan = LayTaiKhoanKhac(ma, nguoi, "Không tự mở khóa tài khoản đang dùng được");
                if (taiKhoan.TrangThai != TrangThaiTaiKhoan.BiKhoa)
                {
                    throw LoiNghiepVuException.XungDot($"Tài khoản {taiKhoan.TenDangNhap} đang hoạt động, không cần mở khóa");
                }

                var lyDoCu = taiKhoan.LyDoKhoa;
                taiKhoan.TrangThai = TrangThaiTaiKhoan.HoatDong;
                taiKhoan.LyDoKhoa = null;
                _taiKhoanDal.CapNhat(taiKhoan);
                _nhatKyBll.Ghi(nguoi, HanhDongNhatKy.DoiTrangThai, DoiTuongNhatKy.TaiKhoan, taiKhoan.MaTaiKhoan,
                    $"Mở khóa tài khoản {taiKhoan.TenDangNhap}{MoTaChuTaiKhoan(taiKhoan)} (lý do khóa trước đó: {lyDoCu ?? "không ghi"})");
                return taiKhoan;
            }
        }

        // Quên mật khẩu: web không gửi email nên khách gọi cửa hàng, admin đối chiếu họ tên + số điện thoại rồi cấp mật khẩu tạm.
        // Salt mới làm tem bảo mật đổi theo: mọi phiên đang mở của tài khoản đó bị đăng xuất.
        // Mật khẩu tạm chỉ trả về một lần ở đây, TaiKhoan.xml và nhật ký không lưu bản gốc
        public KetQuaMatKhauTam DatLaiMatKhau(string ma, NguoiThucHien nguoi)
        {
            lock (XmlStore.Khoa)
            {
                var taiKhoan = LayTaiKhoanKhac(ma, nguoi, "Đổi mật khẩu của chính bạn ở trang Tài khoản");
                var matKhauTam = TaoMatKhauTam(taiKhoan.TenDangNhap);
                var (hash, salt) = MatKhauHelper.TaoHash(matKhauTam);
                taiKhoan.MatKhauHash = hash;
                taiKhoan.Salt = salt;
                taiKhoan.PhaiDoiMatKhau = true;
                _taiKhoanDal.CapNhat(taiKhoan);

                _nhatKyBll.Ghi(nguoi, HanhDongNhatKy.DoiMatKhau, DoiTuongNhatKy.TaiKhoan, taiKhoan.MaTaiKhoan,
                    $"Cấp mật khẩu tạm cho {taiKhoan.TenDangNhap}{MoTaChuTaiKhoan(taiKhoan)}. Phải đổi ở lần đăng nhập tới, các phiên đang mở bị đăng xuất");
                return new KetQuaMatKhauTam
                {
                    MaTaiKhoan = taiKhoan.MaTaiKhoan,
                    TenDangNhap = taiKhoan.TenDangNhap,
                    MatKhauTam = matKhauTam
                };
            }
        }

        // Thêm tài khoản quản trị: admin hiện tại không đặt mật khẩu hộ, hệ thống cấp mật khẩu tạm và bắt đổi ở lần đăng nhập đầu
        public KetQuaMatKhauTam TaoQuanTri(TaoQuanTriYeuCau yeuCau, NguoiThucHien nguoi)
        {
            var tenDangNhap = (yeuCau.TenDangNhap ?? string.Empty).Trim();
            if (!MauTenDangNhap.IsMatch(tenDangNhap))
            {
                throw new LoiNghiepVuException(LoaiLoi.KhongHopLe,
                    "Tên đăng nhập 3-30 ký tự, chỉ gồm chữ không dấu, số, dấu chấm hoặc gạch dưới");
            }

            lock (XmlStore.Khoa)
            {
                var trungTen = _taiKhoanDal.LayTatCa()
                    .Any(tk => string.Equals(tk.TenDangNhap, tenDangNhap, StringComparison.OrdinalIgnoreCase));
                if (trungTen)
                {
                    throw LoiNghiepVuException.XungDot($"Tên đăng nhập \"{tenDangNhap}\" đã có người dùng");
                }

                var matKhauTam = TaoMatKhauTam(tenDangNhap);
                var (hash, salt) = MatKhauHelper.TaoHash(matKhauTam);
                var taiKhoan = new TaiKhoan
                {
                    MaTaiKhoan = _taiKhoanDal.TaoMaMoi(),
                    VaiTro = VaiTro.Admin,
                    TenDangNhap = tenDangNhap,
                    MatKhauHash = hash,
                    Salt = salt,
                    PhaiDoiMatKhau = true
                };
                _taiKhoanDal.Them(taiKhoan);
                _nhatKyBll.Ghi(nguoi, HanhDongNhatKy.Them, DoiTuongNhatKy.TaiKhoan, taiKhoan.MaTaiKhoan,
                    $"Thêm tài khoản quản trị {tenDangNhap} (mật khẩu tạm, phải đổi ở lần đăng nhập đầu)");
                return new KetQuaMatKhauTam
                {
                    MaTaiKhoan = taiKhoan.MaTaiKhoan,
                    TenDangNhap = taiKhoan.TenDangNhap,
                    MatKhauTam = matKhauTam
                };
            }
        }

        // Tài khoản cần thao tác, không phải của chính admin đang đăng nhập (tự khóa mình là mất quyền vào trang quản trị)
        private TaiKhoan LayTaiKhoanKhac(string ma, NguoiThucHien nguoi, string loiTuThaoTac)
        {
            var taiKhoan = _taiKhoanDal.LayTheoMa(ma)
                ?? throw LoiNghiepVuException.KhongTimThay($"Không tìm thấy tài khoản {ma}");
            if (taiKhoan.MaTaiKhoan == nguoi.MaTaiKhoan)
            {
                throw new LoiNghiepVuException(LoaiLoi.KhongHopLe, loiTuThaoTac);
            }
            return taiKhoan;
        }

        private string MoTaChuTaiKhoan(TaiKhoan taiKhoan)
        {
            if (taiKhoan.VaiTro == VaiTro.Admin)
            {
                return " (quản trị)";
            }
            var kh = taiKhoan.MaKhachHang == null ? null : _khachHangDal.LayTheoMa(taiKhoan.MaKhachHang);
            return kh == null ? string.Empty : $" (khách {kh.MaKhachHang} {kh.HoTen})";
        }

        // 10 ký tự chữ thường + số, đạt đủ ChinhSachMatKhau (có chữ và số, không chứa tên đăng nhập, không phổ biến)
        private static string TaoMatKhauTam(string tenDangNhap)
        {
            var tatCa = ChuMatKhauTam + SoMatKhauTam;
            while (true)
            {
                var kyTu = new char[DoDaiMatKhauTam];
                for (var i = 0; i < kyTu.Length; i++)
                {
                    kyTu[i] = tatCa[RandomNumberGenerator.GetInt32(tatCa.Length)];
                }
                // Bảo đảm có ít nhất một chữ và một số ở 2 vị trí ngẫu nhiên khác nhau
                var viTriChu = RandomNumberGenerator.GetInt32(kyTu.Length);
                var viTriSo = (viTriChu + 1 + RandomNumberGenerator.GetInt32(kyTu.Length - 1)) % kyTu.Length;
                kyTu[viTriChu] = ChuMatKhauTam[RandomNumberGenerator.GetInt32(ChuMatKhauTam.Length)];
                kyTu[viTriSo] = SoMatKhauTam[RandomNumberGenerator.GetInt32(SoMatKhauTam.Length)];

                var matKhau = new string(kyTu);
                if (ChinhSachMatKhau.DatYeuCau(matKhau, tenDangNhap))
                {
                    return matKhau;
                }
            }
        }

        private static void KiemTraMatKhauMoi(BoKiemTra kiemTra, string? matKhau, string tenDangNhap)
        {
            foreach (var loi in ChinhSachMatKhau.KiemTra(matKhau, tenDangNhap))
            {
                kiemTra.Them(true, loi);
            }
        }
    }
}
