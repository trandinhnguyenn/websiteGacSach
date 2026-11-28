using System.Globalization;
using BanSach.DAL;
using BanSach.DTO;

namespace BanSach.BLL
{
    // Phiếu nhập kho: lập phiếu thì CỘNG kho, hủy phiếu thì TRỪ lại kho. Phiếu không sửa được.
    // PhieuNhap.xml và Sach.xml ghi trong cùng một khóa; ghi phiếu lỗi thì trả kho về như cũ.
    public class PhieuNhapBLL
    {
        public const int SoDongToiDa = 100;
        private const int TonKhoToiDa = 1000000;   // SoLuongTonType trong Sach.xsd
        private static readonly CultureInfo TiengViet = CultureInfo.GetCultureInfo("vi-VN");

        private readonly PhieuNhapDAL _phieuNhapDal;
        private readonly SachDAL _sachDal;
        private readonly NhatKyBLL _nhatKy;

        public PhieuNhapBLL(PhieuNhapDAL phieuNhapDal, SachDAL sachDal, NhatKyBLL nhatKy)
        {
            _phieuNhapDal = phieuNhapDal;
            _sachDal = sachDal;
            _nhatKy = nhatKy;
        }

        // Mới nhất trước. Tổng hợp chỉ tính phiếu chưa hủy.
        public DanhSachPhieuNhap LayDanhSach(string? tuKhoa)
        {
            var sachTheoMa = LaySachTheoMa();
            var tatCa = _phieuNhapDal.LayTatCa();
            var conHieuLuc = tatCa.Where(p => p.TrangThai == TrangThaiPhieuNhap.DaNhap).ToList();

            var truyVan = tatCa.AsEnumerable();
            var tim = ChuanHoa.BoDau(ChuanHoa.MotDong(tuKhoa));
            if (tim.Length > 0)
            {
                // Tìm theo mã phiếu, nhà cung cấp, hoặc mã / tên sách có trong phiếu
                truyVan = truyVan.Where(p => ChuanHoa.BoDau(string.Join(" ",
                    new[] { p.MaPhieuNhap, p.NhaCungCap }
                        .Concat(p.ChiTiet.Select(ct => ct.MaSach))
                        .Concat(p.ChiTiet.Select(ct => sachTheoMa.GetValueOrDefault(ct.MaSach)?.TenSach ?? string.Empty))))
                    .Contains(tim));
            }

            return new DanhSachPhieuNhap
            {
                DuLieu = truyVan
                    .OrderByDescending(p => p.NgayNhap)
                    .ThenByDescending(p => p.MaPhieuNhap)
                    .Select(p => ChuyenSangXem(p, sachTheoMa))
                    .ToList(),
                NhaCungCap = _phieuNhapDal.LayNhaCungCap(),
                Sach = sachTheoMa.Values
                    .OrderBy(s => s.TenSach, StringComparer.Create(TiengViet, false))
                    .Select(s => new SachChonNhap
                    {
                        MaSach = s.MaSach,
                        TenSach = s.TenSach,
                        TacGia = s.TacGia,
                        GiaBan = s.GiaBan,
                        SoLuongTon = s.SoLuongTon,
                        GiaNhapGanNhat = conHieuLuc
                            .OrderByDescending(p => p.NgayNhap)
                            .SelectMany(p => p.ChiTiet)
                            .FirstOrDefault(ct => ct.MaSach == s.MaSach)?.GiaNhap
                    })
                    .ToList(),
                SoPhieuDaNhap = conHieuLuc.Count,
                TongSoCuonDaNhap = conHieuLuc.Sum(p => p.TongSoLuong),
                TongTienDaNhap = conHieuLuc.Sum(p => p.TongTien)
            };
        }

        public PhieuNhapXem LayChiTiet(string ma)
        {
            var phieu = _phieuNhapDal.LayTheoMa(ma)
                ?? throw LoiNghiepVuException.KhongTimThay($"Không tìm thấy phiếu nhập {ma}");
            return ChuyenSangXem(phieu, LaySachTheoMa());
        }

        public PhieuNhapXem Tao(PhieuNhapYeuCau yeuCau, NguoiThucHien nguoi)
        {
            ChiAdmin(nguoi);

            var nhaCungCap = ChuanHoa.MotDong(yeuCau.NhaCungCap);
            var ghiChu = ChuanHoa.NhieuDong(yeuCau.GhiChu);
            var dong = yeuCau.ChiTiet ?? new List<DongPhieuNhapYeuCau>();

            var kiemTra = new BoKiemTra();
            kiemTra.BatBuoc(nhaCungCap, "Nhà cung cấp", 150);
            kiemTra.ToiDa(ghiChu, "Ghi chú", 500);
            kiemTra.Them(dong.Count == 0, "Phiếu phải có ít nhất một dòng sách");
            kiemTra.Them(dong.Count > SoDongToiDa, $"Một phiếu tối đa {SoDongToiDa} dòng");
            var lap = dong.GroupBy(d => ChuanHoa.MotDong(d.MaSach)).Where(n => n.Count() > 1).Select(n => n.Key).ToList();
            kiemTra.Them(lap.Count > 0, $"Mỗi sách chỉ một dòng, đang lặp: {string.Join(", ", lap)}");
            for (var i = 0; i < dong.Count; i++)
            {
                var d = dong[i];
                kiemTra.Them(string.IsNullOrWhiteSpace(d.MaSach), $"Dòng {i + 1}: chưa chọn sách");
                kiemTra.Them(d.SoLuong < 1 || d.SoLuong > 10000, $"Dòng {i + 1}: số lượng từ 1 đến 10.000");
                kiemTra.Them(d.GiaNhap <= 0 || d.GiaNhap > 100000000 || d.GiaNhap != Math.Floor(d.GiaNhap),
                    $"Dòng {i + 1}: giá nhập là số tiền nguyên lớn hơn 0");
            }
            kiemTra.NemNeuCoLoi();

            lock (XmlStore.Khoa)
            {
                var sachTheoMa = LaySachTheoMa();
                var loi = new List<string>();
                foreach (var d in dong)
                {
                    var ma = ChuanHoa.MotDong(d.MaSach);
                    if (!sachTheoMa.TryGetValue(ma, out var sach))
                    {
                        loi.Add($"Không có sách {ma}");
                    }
                    else if (sach.SoLuongTon + d.SoLuong > TonKhoToiDa)
                    {
                        loi.Add($"\"{sach.TenSach}\": tồn kho sau khi nhập vượt {TonKhoToiDa:#,0}");
                    }
                }
                if (loi.Count > 0)
                {
                    throw new LoiNghiepVuException(LoaiLoi.KhongHopLe, "Phiếu nhập chưa hợp lệ", loi);
                }

                var bayGio = DateTime.Now;
                var phieu = new PhieuNhap
                {
                    MaPhieuNhap = _phieuNhapDal.TaoMaMoi(),
                    NgayNhap = new DateTime(bayGio.Year, bayGio.Month, bayGio.Day, bayGio.Hour, bayGio.Minute, bayGio.Second),
                    NhaCungCap = nhaCungCap,
                    NguoiLap = nguoi.TenDangNhap,
                    GhiChu = ghiChu,
                    TrangThai = TrangThaiPhieuNhap.DaNhap,
                    ChiTiet = dong.Select(d => new ChiTietPhieuNhap
                    {
                        MaSach = ChuanHoa.MotDong(d.MaSach),
                        SoLuong = d.SoLuong,
                        GiaNhap = d.GiaNhap
                    }).ToList()
                };

                var thayDoiKho = phieu.ChiTiet.ToDictionary(ct => ct.MaSach, ct => ct.SoLuong);
                var ketQuaKho = _sachDal.CongTonKho(thayDoiKho);
                try
                {
                    _phieuNhapDal.Them(phieu);
                }
                catch
                {
                    _sachDal.CongTonKho(thayDoiKho.ToDictionary(kv => kv.Key, kv => -kv.Value));
                    throw;
                }

                _nhatKy.Ghi(nguoi, HanhDongNhatKy.Them, DoiTuongNhatKy.PhieuNhap, phieu.MaPhieuNhap,
                    ChuanHoa.CatNgan($"Nhập kho {phieu.MaPhieuNhap} từ {nhaCungCap}, {Tien(phieu.TongTien)}. Kho: {MoTaKho(ketQuaKho)}", 500));
                return ChuyenSangXem(phieu, LaySachTheoMa());
            }
        }

        // Hủy phiếu (nhập nhầm, trả hàng): trừ lại đúng số đã cộng. Sách đã bán bớt làm kho không đủ thì chặn.
        public PhieuNhapXem Huy(string ma, string? lyDo, NguoiThucHien nguoi)
        {
            ChiAdmin(nguoi);
            lyDo = ChuanHoa.MotDong(lyDo);
            var kiemTra = new BoKiemTra();
            kiemTra.BatBuoc(lyDo, "Lý do hủy", 200);
            kiemTra.NemNeuCoLoi();

            lock (XmlStore.Khoa)
            {
                var phieu = _phieuNhapDal.LayTheoMa(ma)
                    ?? throw LoiNghiepVuException.KhongTimThay($"Không tìm thấy phiếu nhập {ma}");
                if (phieu.TrangThai == TrangThaiPhieuNhap.DaHuy)
                {
                    throw LoiNghiepVuException.XungDot($"Phiếu {ma} đã hủy rồi");
                }

                var sachTheoMa = LaySachTheoMa();
                var thieu = phieu.ChiTiet
                    .Where(ct => sachTheoMa.TryGetValue(ct.MaSach, out var s) && s.SoLuongTon < ct.SoLuong)
                    .Select(ct => $"\"{sachTheoMa[ct.MaSach].TenSach}\": phiếu nhập {ct.SoLuong}, kho chỉ còn {sachTheoMa[ct.MaSach].SoLuongTon}")
                    .ToList();
                if (thieu.Count > 0)
                {
                    throw new LoiNghiepVuException(LoaiLoi.XungDot,
                        $"Không hủy được phiếu {ma}: một phần sách đã bán, kho không đủ để trừ lại", thieu);
                }

                var thayDoiKho = phieu.ChiTiet
                    .Where(ct => sachTheoMa.ContainsKey(ct.MaSach))
                    .ToDictionary(ct => ct.MaSach, ct => -ct.SoLuong);
                var ketQuaKho = _sachDal.CongTonKho(thayDoiKho);

                var bayGio = DateTime.Now;
                phieu.TrangThai = TrangThaiPhieuNhap.DaHuy;
                phieu.NgayHuy = new DateTime(bayGio.Year, bayGio.Month, bayGio.Day, bayGio.Hour, bayGio.Minute, bayGio.Second);
                phieu.NguoiHuy = nguoi.TenDangNhap;
                phieu.LyDoHuy = lyDo;
                try
                {
                    _phieuNhapDal.CapNhat(phieu);
                }
                catch
                {
                    _sachDal.CongTonKho(thayDoiKho.ToDictionary(kv => kv.Key, kv => -kv.Value));
                    throw;
                }

                _nhatKy.Ghi(nguoi, HanhDongNhatKy.HuyPhieu, DoiTuongNhatKy.PhieuNhap, ma,
                    ChuanHoa.CatNgan($"Hủy phiếu nhập {ma} ({lyDo}). Trừ kho: {MoTaKho(ketQuaKho)}", 500));
                return ChuyenSangXem(phieu, LaySachTheoMa());
            }
        }

        private static void ChiAdmin(NguoiThucHien nguoi)
        {
            if (nguoi.VaiTro != VaiTro.Admin)
            {
                throw new LoiNghiepVuException(LoaiLoi.KhongCoQuyen, "Chỉ admin mới quản lý được phiếu nhập");
            }
        }

        private Dictionary<string, Sach> LaySachTheoMa()
        {
            return _sachDal.LayTatCa().ToDictionary(s => s.MaSach);
        }

        private static string MoTaKho(Dictionary<string, (int Cu, int Moi)> ketQua)
        {
            return string.Join(", ", ketQua.Select(kv => $"{kv.Key} {kv.Value.Cu} → {kv.Value.Moi}"));
        }

        private static string Tien(decimal so)
        {
            return so.ToString("#,0", TiengViet) + " ₫";
        }

        private static PhieuNhapXem ChuyenSangXem(PhieuNhap p, Dictionary<string, Sach> sachTheoMa)
        {
            return new PhieuNhapXem
            {
                MaPhieuNhap = p.MaPhieuNhap,
                NgayNhap = p.NgayNhap,
                NhaCungCap = p.NhaCungCap,
                NguoiLap = p.NguoiLap,
                GhiChu = p.GhiChu,
                TrangThai = p.TrangThai,
                NgayHuy = p.NgayHuy,
                NguoiHuy = p.NguoiHuy,
                LyDoHuy = p.LyDoHuy,
                ChiTiet = p.ChiTiet.Select(ct =>
                {
                    sachTheoMa.TryGetValue(ct.MaSach, out var sach);
                    return new ChiTietPhieuNhapXem
                    {
                        MaSach = ct.MaSach,
                        SoLuong = ct.SoLuong,
                        GiaNhap = ct.GiaNhap,
                        TenSach = sach?.TenSach ?? $"Sách {ct.MaSach} (đã xóa)",
                        HinhAnh = sach?.HinhAnh,
                        GiaBan = sach?.GiaBan,
                        SoLuongTon = sach?.SoLuongTon
                    };
                }).ToList(),
                SoDauSach = p.ChiTiet.Count,
                TongSoLuong = p.TongSoLuong,
                TongTien = p.TongTien,
                CoTheHuy = p.TrangThai == TrangThaiPhieuNhap.DaNhap
            };
        }
    }
}
