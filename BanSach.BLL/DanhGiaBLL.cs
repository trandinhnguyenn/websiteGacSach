using BanSach.DAL;
using BanSach.DTO;

namespace BanSach.BLL
{
    // Đánh giá sách. Quy tắc:
    //  - chỉ khách đã nhận sách (có đơn Hoàn thành chứa sách đó) mới được viết
    //  - mỗi khách một đánh giá cho mỗi sách (XSD xs:unique), viết lại là sửa đánh giá cũ
    //  - admin ẩn / hiện hoặc xóa; đánh giá bị ẩn không tính vào điểm trung bình
    public class DanhGiaBLL
    {
        public const int NoiDungToiDa = 1000;

        private readonly DanhGiaDAL _danhGiaDal;
        private readonly SachDAL _sachDal;
        private readonly KhachHangDAL _khachHangDal;
        private readonly DonHangDAL _donHangDal;
        private readonly NhatKyBLL _nhatKy;

        public DanhGiaBLL(DanhGiaDAL danhGiaDal, SachDAL sachDal, KhachHangDAL khachHangDal, DonHangDAL donHangDal, NhatKyBLL nhatKy)
        {
            _danhGiaDal = danhGiaDal;
            _sachDal = sachDal;
            _khachHangDal = khachHangDal;
            _donHangDal = donHangDal;
            _nhatKy = nhatKy;
        }

        // Phần đánh giá của trang chi tiết sách. nguoi = null khi chưa đăng nhập.
        public DanhGiaCuaSach LayCuaSach(string maSach, BoLocDanhGiaSach boLoc, NguoiThucHien? nguoi)
        {
            LaySach(maSach);
            var tenKhach = LayTenKhach();
            var maKhachToi = nguoi?.VaiTro == VaiTro.KhachHang ? nguoi.MaKhachHang : null;

            var dangHien = _danhGiaDal.LayTheoSach(maSach)
                .Where(dg => dg.TrangThai == TrangThaiDanhGia.Hien)
                .AsEnumerable();
            if (boLoc.SoSao is >= 1 and <= 5)
            {
                dangHien = dangHien.Where(dg => dg.SoSao == boLoc.SoSao.Value);
            }

            // Mới nhất trước; đánh giá có lời nhận xét xếp trên đánh giá chỉ chấm sao
            var danhSach = dangHien
                .OrderByDescending(dg => !string.IsNullOrEmpty(dg.NoiDung))
                .ThenByDescending(dg => dg.NgaySua ?? dg.NgayViet)
                .Select(dg => ChuyenSangXem(dg, tenKhach, null, laAdmin: false, maKhachToi))
                .ToList();

            var ketQua = new DanhGiaCuaSach
            {
                TomTat = _danhGiaDal.TomTatTheoSach(maSach),
                DanhSach = PhanTrang.Tao(danhSach, boLoc.Trang, boLoc.KichThuoc, 20)
            };

            if (nguoi == null)
            {
                ketQua.LyDoKhongViet = "Đăng nhập để viết đánh giá.";
            }
            else if (maKhachToi == null)
            {
                ketQua.LyDoKhongViet = "Tài khoản quản trị không viết đánh giá.";
            }
            else
            {
                var cuaToi = _danhGiaDal.LayCuaKhach(maSach, maKhachToi);
                ketQua.CuaToi = cuaToi == null ? null : ChuyenSangXem(cuaToi, tenKhach, null, laAdmin: false, maKhachToi);
                ketQua.LyDoKhongViet = LyDoKhongDuocViet(maSach, maKhachToi);
                ketQua.DuocViet = ketQua.LyDoKhongViet == null;
            }

            return ketQua;
        }

        // Khách viết mới hoặc sửa đánh giá của mình cho một cuốn sách
        public DanhGiaXem Viet(string maSach, DanhGiaYeuCau yeuCau, NguoiThucHien nguoi)
        {
            var maKhach = LayMaKhach(nguoi);
            var noiDung = ChuanHoa.NhieuDong(yeuCau.NoiDung);

            var kiemTra = new BoKiemTra();
            kiemTra.Them(yeuCau.SoSao < 1 || yeuCau.SoSao > 5, "Hãy chọn từ 1 đến 5 sao");
            kiemTra.ToiDa(noiDung, "Lời nhận xét", NoiDungToiDa);
            kiemTra.NemNeuCoLoi();

            lock (XmlStore.Khoa)
            {
                LaySach(maSach);
                var lyDo = LyDoKhongDuocViet(maSach, maKhach);
                if (lyDo != null)
                {
                    throw new LoiNghiepVuException(LoaiLoi.KhongCoQuyen, lyDo);
                }

                var danhGia = _danhGiaDal.LayCuaKhach(maSach, maKhach);
                if (danhGia == null)
                {
                    danhGia = new DanhGia
                    {
                        MaDanhGia = _danhGiaDal.TaoMaMoi(),
                        MaSach = maSach,
                        MaKhachHang = maKhach,
                        SoSao = yeuCau.SoSao,
                        NoiDung = noiDung,
                        NgayViet = DateTime.Now,
                        TrangThai = TrangThaiDanhGia.Hien
                    };
                    _danhGiaDal.Them(danhGia);
                }
                else
                {
                    // Giữ nguyên trạng thái: đánh giá admin đã ẩn thì sửa xong vẫn ẩn
                    danhGia.SoSao = yeuCau.SoSao;
                    danhGia.NoiDung = noiDung;
                    danhGia.NgaySua = DateTime.Now;
                    _danhGiaDal.CapNhat(danhGia);
                }

                return ChuyenSangXem(danhGia, LayTenKhach(), null, laAdmin: false, maKhach);
            }
        }

        // Khách xóa đánh giá của mình
        public void XoaCuaToi(string maSach, NguoiThucHien nguoi)
        {
            var maKhach = LayMaKhach(nguoi);
            lock (XmlStore.Khoa)
            {
                var danhGia = _danhGiaDal.LayCuaKhach(maSach, maKhach)
                    ?? throw LoiNghiepVuException.KhongTimThay("Bạn chưa đánh giá sách này");
                _danhGiaDal.Xoa(danhGia.MaDanhGia);
            }
        }

        // Trang quản trị: mọi đánh giá, mới nhất trước
        public TrangKetQua<DanhGiaXem> LayDanhSach(BoLocDanhGia boLoc)
        {
            var tenKhach = LayTenKhach();
            var tenSach = _sachDal.LayTatCa().ToDictionary(s => s.MaSach, s => s.TenSach);
            var truyVan = _danhGiaDal.LayTatCa().AsEnumerable();

            if (!string.IsNullOrWhiteSpace(boLoc.TrangThai))
            {
                truyVan = truyVan.Where(dg => dg.TrangThai == boLoc.TrangThai);
            }
            if (boLoc.SoSao is >= 1 and <= 5)
            {
                truyVan = truyVan.Where(dg => dg.SoSao == boLoc.SoSao.Value);
            }

            var tuKhoa = ChuanHoa.BoDau(ChuanHoa.MotDong(boLoc.TuKhoa));
            if (tuKhoa.Length > 0)
            {
                truyVan = truyVan.Where(dg =>
                    ChuanHoa.BoDau(dg.MaSach).Contains(tuKhoa) ||
                    ChuanHoa.BoDau(dg.MaKhachHang).Contains(tuKhoa) ||
                    ChuanHoa.BoDau(tenSach.GetValueOrDefault(dg.MaSach)).Contains(tuKhoa) ||
                    ChuanHoa.BoDau(tenKhach.GetValueOrDefault(dg.MaKhachHang)).Contains(tuKhoa) ||
                    ChuanHoa.BoDau(dg.NoiDung).Contains(tuKhoa));
            }

            var danhSach = truyVan
                .OrderByDescending(dg => dg.NgaySua ?? dg.NgayViet)
                .ThenByDescending(dg => dg.MaDanhGia)
                .Select(dg => ChuyenSangXem(dg, tenKhach, tenSach, laAdmin: true, null))
                .ToList();

            return PhanTrang.Tao(danhSach, boLoc.Trang, boLoc.KichThuoc, 50);
        }

        public DanhGiaXem DoiTrangThai(string ma, string? trangThai, NguoiThucHien nguoi)
        {
            if (trangThai != TrangThaiDanhGia.Hien && trangThai != TrangThaiDanhGia.An)
            {
                throw new LoiNghiepVuException(LoaiLoi.KhongHopLe, "Trạng thái phải là \"Hien\" hoặc \"An\"");
            }

            lock (XmlStore.Khoa)
            {
                var danhGia = LayTheoMa(ma);
                if (danhGia.TrangThai != trangThai)
                {
                    danhGia.TrangThai = trangThai;
                    _danhGiaDal.CapNhat(danhGia);
                    _nhatKy.Ghi(nguoi, HanhDongNhatKy.DoiTrangThai, DoiTuongNhatKy.DanhGia, ma,
                        $"{(trangThai == TrangThaiDanhGia.An ? "Ẩn" : "Hiện lại")} đánh giá {danhGia.SoSao} sao của {danhGia.MaKhachHang} cho sách {danhGia.MaSach}");
                }

                var tenSach = _sachDal.LayTatCa().ToDictionary(s => s.MaSach, s => s.TenSach);
                return ChuyenSangXem(danhGia, LayTenKhach(), tenSach, laAdmin: true, null);
            }
        }

        public void Xoa(string ma, NguoiThucHien nguoi)
        {
            lock (XmlStore.Khoa)
            {
                var danhGia = LayTheoMa(ma);
                _danhGiaDal.Xoa(ma);
                var trich = string.IsNullOrEmpty(danhGia.NoiDung) ? "(không có lời nhận xét)" : $"\"{ChuanHoa.CatNgan(danhGia.NoiDung, 120)}\"";
                _nhatKy.Ghi(nguoi, HanhDongNhatKy.Xoa, DoiTuongNhatKy.DanhGia, ma,
                    $"Xóa đánh giá {danhGia.SoSao} sao của {danhGia.MaKhachHang} cho sách {danhGia.MaSach}: {trich}");
            }
        }

        // Điểm + số đánh giá của mọi sách, để SachBLL gắn vào thẻ sách
        public Dictionary<string, (double Diem, int So)> TomTatTungSach()
        {
            return _danhGiaDal.TomTatTungSach();
        }

        private DanhGia LayTheoMa(string ma)
        {
            return _danhGiaDal.LayTheoMa(ma)
                ?? throw LoiNghiepVuException.KhongTimThay($"Không tìm thấy đánh giá {ma}");
        }

        private void LaySach(string maSach)
        {
            if (_sachDal.LayTheoMa(maSach) == null)
            {
                throw LoiNghiepVuException.KhongTimThay($"Không tìm thấy sách {maSach}");
            }
        }

        private static string LayMaKhach(NguoiThucHien nguoi)
        {
            if (nguoi.VaiTro != VaiTro.KhachHang || string.IsNullOrEmpty(nguoi.MaKhachHang))
            {
                throw new LoiNghiepVuException(LoaiLoi.KhongCoQuyen, "Chỉ tài khoản khách hàng mới viết đánh giá được");
            }
            return nguoi.MaKhachHang;
        }

        // null = được viết. Kiểm tra chéo DonHang.xml bằng XPath.
        private string? LyDoKhongDuocViet(string maSach, string maKhach)
        {
            if (_donHangDal.DemDonCuaKhachCoSach(maKhach, maSach, TrangThaiDonHang.HoanThanh) > 0)
            {
                return null;
            }

            var conDangXuLy = _donHangDal.DemDonCuaKhachCoSach(maKhach, maSach)
                - _donHangDal.DemDonCuaKhachCoSach(maKhach, maSach, TrangThaiDonHang.DaHuy);
            return conDangXuLy > 0
                ? "Bạn viết được đánh giá khi đơn có sách này giao xong."
                : "Chỉ khách đã mua và nhận sách này mới viết được đánh giá.";
        }

        private Dictionary<string, string> LayTenKhach()
        {
            return _khachHangDal.LayTatCa().ToDictionary(k => k.MaKhachHang, k => k.HoTen);
        }

        // Trang công khai không hiện đủ họ tên: "Trần Thị Bích Ngọc" -> "Trần T. B. Ngọc". Admin thấy đủ.
        private static string TenRutGon(string hoTen)
        {
            var cacTu = hoTen.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (cacTu.Length <= 2)
            {
                return hoTen;
            }
            var giua = cacTu.Skip(1).Take(cacTu.Length - 2).Select(t => t.Substring(0, 1) + ".");
            return string.Join(" ", new[] { cacTu[0] }.Concat(giua).Append(cacTu[^1]));
        }

        private static DanhGiaXem ChuyenSangXem(DanhGia dg, Dictionary<string, string> tenKhach,
            Dictionary<string, string>? tenSach, bool laAdmin, string? maKhachToi)
        {
            var hoTen = tenKhach.GetValueOrDefault(dg.MaKhachHang) ?? "Khách hàng";
            return new DanhGiaXem
            {
                MaDanhGia = dg.MaDanhGia,
                MaSach = dg.MaSach,
                TenSach = tenSach?.GetValueOrDefault(dg.MaSach),
                MaKhachHang = laAdmin ? dg.MaKhachHang : null,
                TenNguoiViet = laAdmin ? hoTen : TenRutGon(hoTen),
                SoSao = dg.SoSao,
                NoiDung = dg.NoiDung,
                NgayViet = dg.NgayViet,
                NgaySua = dg.NgaySua,
                TrangThai = dg.TrangThai,
                CuaToi = maKhachToi != null && dg.MaKhachHang == maKhachToi
            };
        }
    }
}
