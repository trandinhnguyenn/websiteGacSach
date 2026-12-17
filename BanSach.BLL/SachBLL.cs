using BanSach.DAL;
using BanSach.DTO;

namespace BanSach.BLL
{
    public class SachBLL
    {
        private readonly SachDAL _sachDal;
        private readonly TheLoaiDAL _theLoaiDal;
        private readonly DonHangDAL _donHangDal;
        private readonly DanhGiaDAL _danhGiaDal;
        private readonly PhieuNhapDAL _phieuNhapDal;
        private readonly NhatKyBLL _nhatKy;

        public SachBLL(SachDAL sachDal, TheLoaiDAL theLoaiDal, DonHangDAL donHangDal, DanhGiaDAL danhGiaDal, PhieuNhapDAL phieuNhapDal, NhatKyBLL nhatKy)
        {
            _sachDal = sachDal;
            _theLoaiDal = theLoaiDal;
            _donHangDal = donHangDal;
            _danhGiaDal = danhGiaDal;
            _phieuNhapDal = phieuNhapDal;
            _nhatKy = nhatKy;
        }

        // Lọc + sắp xếp + phân trang bằng LINQ trên danh sách đọc từ Sach.xml
        public TrangKetQua<Sach> Loc(BoLocSach boLoc)
        {
            if (boLoc.GiaTu.HasValue && boLoc.GiaDen.HasValue && boLoc.GiaTu.Value > boLoc.GiaDen.Value)
            {
                throw new LoiNghiepVuException(LoaiLoi.KhongHopLe, "Giá từ phải nhỏ hơn hoặc bằng giá đến");
            }

            var truyVan = GanDanhGia(_sachDal.LayTatCa()).AsEnumerable();

            // Mặc định chỉ sách đang bán (trang khách). Admin xem thêm được sách ngừng bán: tầng Web chỉ chuyển
            // tham số TrangThai xuống khi người gọi là admin
            switch (string.IsNullOrWhiteSpace(boLoc.TrangThai) ? null : boLoc.TrangThai.Trim())
            {
                case null:
                case TrangThaiSach.DangBan:
                    truyVan = truyVan.Where(s => s.TrangThai == TrangThaiSach.DangBan);
                    break;
                case TrangThaiSach.NgungBan:
                    truyVan = truyVan.Where(s => s.TrangThai == TrangThaiSach.NgungBan);
                    break;
                case "tat-ca":
                    break;
                default:
                    throw new LoiNghiepVuException(LoaiLoi.KhongHopLe, $"Trạng thái \"{boLoc.TrangThai}\" không hợp lệ");
            }

            // Tìm không dấu, không phân biệt hoa thường bằng XPath translate():
            // gõ "nguyen nhat anh" vẫn ra "Nguyễn Nhật Ánh"
            var tuKhoa = ChuanHoa.BoDau(ChuanHoa.MotDong(boLoc.TuKhoa));
            if (tuKhoa.Length > 0)
            {
                var maPhuHop = _sachDal.TimMaSachBangXPath(tuKhoa).ToHashSet();
                truyVan = truyVan.Where(s => maPhuHop.Contains(s.MaSach));
            }

            if (!string.IsNullOrWhiteSpace(boLoc.MaTheLoai))
            {
                truyVan = truyVan.Where(s => s.MaTheLoai == boLoc.MaTheLoai);
            }

            if (boLoc.GiaTu.HasValue)
            {
                truyVan = truyVan.Where(s => s.GiaBan >= boLoc.GiaTu.Value);
            }

            if (boLoc.GiaDen.HasValue)
            {
                truyVan = truyVan.Where(s => s.GiaBan <= boLoc.GiaDen.Value);
            }

            switch (boLoc.SapXep)
            {
                case "ten":
                    truyVan = truyVan.OrderBy(s => ChuanHoa.BoDau(s.TenSach));
                    break;
                case "gia-tang":
                    truyVan = truyVan.OrderBy(s => s.GiaBan).ThenBy(s => s.MaSach);
                    break;
                case "gia-giam":
                    truyVan = truyVan.OrderByDescending(s => s.GiaBan).ThenBy(s => s.MaSach);
                    break;
                case "moi":
                    truyVan = truyVan.OrderByDescending(s => s.NamXuatBan).ThenByDescending(s => s.MaSach);
                    break;
                case "danh-gia":
                    // Điểm cao trước; cùng điểm thì nhiều lượt đánh giá hơn xếp trên, chưa có đánh giá xuống cuối
                    truyVan = truyVan.OrderByDescending(s => s.DiemDanhGia ?? 0).ThenByDescending(s => s.SoDanhGia).ThenBy(s => s.MaSach);
                    break;
                case "ton-it":
                    truyVan = truyVan.OrderBy(s => s.SoLuongTon).ThenBy(s => s.MaSach);
                    break;
                default:
                    truyVan = truyVan.OrderBy(s => s.MaSach);
                    break;
            }

            return PhanTrang.Tao(truyVan.ToList(), boLoc.Trang, boLoc.KichThuoc, 50);
        }

        public Sach LayTheoMa(string ma)
        {
            var sach = _sachDal.LayTheoMa(ma)
                ?? throw LoiNghiepVuException.KhongTimThay($"Không tìm thấy sách {ma}");
            GanDanhGia(new List<Sach> { sach });
            return sach;
        }

        // Gắn điểm trung bình + số đánh giá (tính từ DanhGia.xml) vào từng sách
        private List<Sach> GanDanhGia(List<Sach> danhSach)
        {
            var tomTat = _danhGiaDal.TomTatTungSach();
            foreach (var sach in danhSach)
            {
                if (tomTat.TryGetValue(sach.MaSach, out var dg))
                {
                    sach.DiemDanhGia = dg.Diem;
                    sach.SoDanhGia = dg.So;
                }
            }
            return danhSach;
        }

        // Tìm kiếm nâng cao bằng XPath (DAL dựng biểu thức), trả cả biểu thức để giao diện hiện ra
        public KetQuaTimXPath TimKiemXPath(DieuKienTimSach dieuKien)
        {
            if (dieuKien.GiaTu.HasValue && dieuKien.GiaDen.HasValue && dieuKien.GiaTu.Value > dieuKien.GiaDen.Value)
            {
                throw new LoiNghiepVuException(LoaiLoi.KhongHopLe, "Giá từ phải nhỏ hơn hoặc bằng giá đến");
            }
            if (dieuKien.NamTu.HasValue && dieuKien.NamDen.HasValue && dieuKien.NamTu.Value > dieuKien.NamDen.Value)
            {
                throw new LoiNghiepVuException(LoaiLoi.KhongHopLe, "Năm từ phải nhỏ hơn hoặc bằng năm đến");
            }

            dieuKien.TenSach = ChuanHoa.MotDongTuyChon(dieuKien.TenSach);
            dieuKien.TacGia = ChuanHoa.MotDongTuyChon(dieuKien.TacGia);
            dieuKien.NhaXuatBan = ChuanHoa.MotDongTuyChon(dieuKien.NhaXuatBan);
            var kiemTra = new BoKiemTra();
            kiemTra.ToiDa(dieuKien.TenSach, "Tên sách", 200);
            kiemTra.ToiDa(dieuKien.TacGia, "Tác giả", 100);
            kiemTra.ToiDa(dieuKien.NhaXuatBan, "Nhà xuất bản", 100);
            kiemTra.NemNeuCoLoi();

            // Bỏ dấu + chữ thường trước khi đưa vào XPath (gõ "nha xuat ban tre" vẫn khớp "NXB Trẻ")
            dieuKien.TenSach = dieuKien.TenSach == null ? null : ChuanHoa.BoDau(dieuKien.TenSach);
            dieuKien.TacGia = dieuKien.TacGia == null ? null : ChuanHoa.BoDau(dieuKien.TacGia);
            dieuKien.NhaXuatBan = dieuKien.NhaXuatBan == null ? null : ChuanHoa.BoDau(dieuKien.NhaXuatBan);

            var (ketQua, bieuThuc) = _sachDal.TimKiemXPath(dieuKien);
            return new KetQuaTimXPath
            {
                BieuThuc = bieuThuc,
                SoKetQua = ketQua.Count,
                DuLieu = ketQua.OrderBy(s => s.MaSach).ToList()
            };
        }

        // Sách cùng thể loại (trừ chính nó, bỏ sách ngừng bán), còn hàng xếp trước
        public List<Sach> LayLienQuan(string ma, int soLuong)
        {
            var sach = LayTheoMa(ma);
            return GanDanhGia(_sachDal.LayTatCa())
                .Where(s => s.MaTheLoai == sach.MaTheLoai && s.MaSach != ma && s.TrangThai == TrangThaiSach.DangBan)
                .OrderByDescending(s => s.SoLuongTon > 0)
                .ThenByDescending(s => s.NamXuatBan)
                .Take(Math.Clamp(soLuong, 1, 12))
                .ToList();
        }

        public Sach Them(Sach dauVao, NguoiThucHien nguoi)
        {
            var sach = ChuanHoaVaKiemTra(dauVao);

            lock (XmlStore.Khoa)
            {
                KiemTraTheLoai(sach.MaTheLoai);
                KiemTraTrung(sach, null);
                sach.MaSach = _sachDal.TaoMaMoi();
                sach.HinhAnh = null;    // ảnh chỉ gắn qua API upload riêng
                _sachDal.Them(sach);
                _nhatKy.Ghi(nguoi, HanhDongNhatKy.Them, DoiTuongNhatKy.Sach, sach.MaSach,
                    $"Thêm sách \"{sach.TenSach}\" - giá {sach.GiaBan:0}, tồn {sach.SoLuongTon}");
            }

            return sach;
        }

        public Sach CapNhat(string ma, Sach dauVao, NguoiThucHien nguoi)
        {
            var sach = ChuanHoaVaKiemTra(dauVao);
            sach.MaSach = ma;

            lock (XmlStore.Khoa)
            {
                var cu = LayTheoMa(ma);
                KiemTraTheLoai(sach.MaTheLoai);
                KiemTraTrung(sach, ma);
                sach.HinhAnh = cu.HinhAnh;  // giữ ảnh cũ, đổi ảnh đi qua API upload
                sach.TrangThai = cu.TrangThai;  // đổi trạng thái đi qua API riêng (DoiTrangThai), form sửa không động tới
                _sachDal.CapNhat(sach);

                var thayDoi = ThayDoi.MoTa(
                    ("TenSach", cu.TenSach, sach.TenSach),
                    ("MaTheLoai", cu.MaTheLoai, sach.MaTheLoai),
                    ("TacGia", cu.TacGia, sach.TacGia),
                    ("NhaXuatBan", cu.NhaXuatBan, sach.NhaXuatBan),
                    ("NamXuatBan", cu.NamXuatBan, sach.NamXuatBan),
                    ("ISBN", cu.ISBN, sach.ISBN),
                    ("SoTrang", cu.SoTrang, sach.SoTrang),
                    ("KhoSach", cu.KhoSach, sach.KhoSach),
                    ("GiaGoc", cu.GiaGoc, sach.GiaGoc),
                    ("GiaBan", cu.GiaBan, sach.GiaBan),
                    ("SoLuongTon", cu.SoLuongTon, sach.SoLuongTon),
                    ("MoTa", cu.MoTa, sach.MoTa));
                if (thayDoi.Length > 0)
                {
                    _nhatKy.Ghi(nguoi, HanhDongNhatKy.Sua, DoiTuongNhatKy.Sach, ma, $"Sửa sách {ma}: {thayDoi}");
                }
            }

            return sach;
        }

        // Gắn tên file ảnh mới, trả về tên file cũ để tầng Web xóa file cũ nếu khác tên
        public string? CapNhatHinhAnh(string ma, string tenFileAnh, NguoiThucHien nguoi)
        {
            lock (XmlStore.Khoa)
            {
                var sach = LayTheoMa(ma);
                var anhCu = sach.HinhAnh;
                sach.HinhAnh = tenFileAnh;
                _sachDal.CapNhat(sach);
                _nhatKy.Ghi(nguoi, HanhDongNhatKy.Sua, DoiTuongNhatKy.Sach, ma, $"Đổi ảnh bìa sách {ma}: {anhCu ?? "(trống)"} → {tenFileAnh}");
                return anhCu;
            }
        }

        // Ngừng bán / bán lại. Sách ngừng bán: khách không thấy trong danh sách, tìm kiếm, kệ liên quan, không thêm giỏ
        // và không đặt được; trang chi tiết vẫn mở được (đơn cũ có link tới) nhưng báo đã ngừng kinh doanh.
        // Đơn cũ, phiếu nhập, đánh giá, tồn kho giữ nguyên
        public Sach DoiTrangThai(string ma, string? trangThaiMoi, NguoiThucHien nguoi)
        {
            trangThaiMoi = trangThaiMoi?.Trim() ?? string.Empty;
            if (trangThaiMoi != TrangThaiSach.DangBan && trangThaiMoi != TrangThaiSach.NgungBan)
            {
                throw new LoiNghiepVuException(LoaiLoi.KhongHopLe, "Trạng thái sách phải là DangBan hoặc NgungBan");
            }

            lock (XmlStore.Khoa)
            {
                var sach = LayTheoMa(ma);
                if (sach.TrangThai == trangThaiMoi)
                {
                    throw LoiNghiepVuException.XungDot(trangThaiMoi == TrangThaiSach.NgungBan
                        ? $"Sách \"{sach.TenSach}\" đã ngừng bán rồi"
                        : $"Sách \"{sach.TenSach}\" đang bán rồi");
                }

                sach.TrangThai = trangThaiMoi;
                _sachDal.CapNhat(sach);
                _nhatKy.Ghi(nguoi, HanhDongNhatKy.DoiTrangThai, DoiTuongNhatKy.Sach, ma, trangThaiMoi == TrangThaiSach.NgungBan
                    ? $"Ngừng bán sách \"{sach.TenSach}\" (tồn kho {sach.SoLuongTon} giữ nguyên)"
                    : $"Bán lại sách \"{sach.TenSach}\"");
                return sach;
            }
        }

        // Chặn xóa sách đã có trong đơn hàng hoặc phiếu nhập (kiểm tra chéo DonHang.xml, PhieuNhap.xml bằng XPath)
        public Sach Xoa(string ma, NguoiThucHien nguoi)
        {
            lock (XmlStore.Khoa)
            {
                var sach = LayTheoMa(ma);
                var soDon = _donHangDal.DemDonChuaSach(ma);
                if (soDon > 0)
                {
                    throw LoiNghiepVuException.XungDot(
                        $"Sách \"{sach.TenSach}\" đã có trong {soDon} đơn hàng, không xóa được (cần giữ lại để đối chiếu đơn cũ). Muốn gỡ khỏi cửa hàng thì bấm Ngừng bán.");
                }

                var soPhieu = _phieuNhapDal.DemPhieuChuaSach(ma);
                if (soPhieu > 0)
                {
                    throw LoiNghiepVuException.XungDot(
                        $"Sách \"{sach.TenSach}\" đã có trong {soPhieu} phiếu nhập kho, không xóa được (cần giữ lại để đối chiếu phiếu nhập). Muốn gỡ khỏi cửa hàng thì bấm Ngừng bán.");
                }

                _sachDal.Xoa(ma);
                _nhatKy.Ghi(nguoi, HanhDongNhatKy.Xoa, DoiTuongNhatKy.Sach, ma, $"Xóa sách \"{sach.TenSach}\"");
                return sach;
            }
        }

        private static Sach ChuanHoaVaKiemTra(Sach dauVao)
        {
            var sach = new Sach
            {
                MaTheLoai = ChuanHoa.MotDong(dauVao.MaTheLoai),
                TenSach = ChuanHoa.MotDong(dauVao.TenSach),
                TacGia = ChuanHoa.MotDong(dauVao.TacGia),
                NhaXuatBan = ChuanHoa.MotDong(dauVao.NhaXuatBan),
                NamXuatBan = dauVao.NamXuatBan,
                ISBN = ChuanHoa.MotDongTuyChon(dauVao.ISBN)?.Replace(" ", string.Empty),
                SoTrang = dauVao.SoTrang is > 0 ? dauVao.SoTrang : null,
                GiaGoc = dauVao.GiaGoc is > 0 ? dauVao.GiaGoc : null,
                GiaBan = dauVao.GiaBan,
                SoLuongTon = dauVao.SoLuongTon,
                MoTa = ChuanHoa.NhieuDong(dauVao.MoTa)
            };
            var khoSach = ChuanHoa.MotDongTuyChon(dauVao.KhoSach);
            sach.KhoSach = khoSach == null ? null : SachHopLe.ChuanHoaKhoSach(khoSach);

            var namToiDa = DateTime.Now.Year + 1;
            var kiemTra = new BoKiemTra();
            kiemTra.Them(sach.MaTheLoai.Length == 0, "Chưa chọn thể loại");
            kiemTra.BatBuoc(sach.TenSach, "Tên sách", 200);
            kiemTra.BatBuoc(sach.TacGia, "Tác giả", 100);
            kiemTra.BatBuoc(sach.NhaXuatBan, "Nhà xuất bản", 100);
            kiemTra.Them(sach.NamXuatBan < 1900 || sach.NamXuatBan > namToiDa, $"Năm xuất bản phải từ 1900 đến {namToiDa}");
            kiemTra.Them(sach.GiaBan <= 0 || sach.GiaBan > 100000000, "Giá bán phải lớn hơn 0 và không quá 100.000.000");
            kiemTra.Them(sach.GiaBan != decimal.Round(sach.GiaBan, 0), "Giá bán phải là số nguyên (VNĐ)");
            kiemTra.Them(sach.SoLuongTon < 0 || sach.SoLuongTon > 1000000, "Số lượng tồn phải từ 0 đến 1.000.000");
            var loiIsbn = sach.ISBN == null ? null : SachHopLe.LoiISBN(sach.ISBN);
            kiemTra.Them(loiIsbn != null, loiIsbn ?? string.Empty);
            kiemTra.Them(dauVao.SoTrang is < 0 or > 10000, "Số trang phải từ 1 đến 10.000");
            kiemTra.Them(khoSach != null && sach.KhoSach == null, "Khổ sách ghi dạng rộng x cao, vd 13 x 20,5 cm");
            if (sach.GiaGoc.HasValue)
            {
                kiemTra.Them(sach.GiaGoc.Value > 100000000 || sach.GiaGoc.Value != decimal.Round(sach.GiaGoc.Value, 0),
                    "Giá gốc phải là số nguyên (VNĐ), không quá 100.000.000");
                // Ràng buộc giữa 2 thẻ GiaGoc và GiaBan: XSD 1.0 không có xs:assert nên kiểm tra ở đây
                kiemTra.Them(sach.GiaGoc.Value <= sach.GiaBan,
                    "Giá gốc phải lớn hơn giá bán (không giảm giá thì để trống giá gốc)");
            }
            kiemTra.ToiDa(sach.MoTa, "Mô tả", 2000);
            kiemTra.NemNeuCoLoi();
            return sach;
        }

        // Cùng tên + tác giả + NXB + năm xuất bản (không phân biệt hoa thường) là cùng một đầu sách:
        // nhập thêm hàng thì tăng tồn kho, không tạo mã mới. Khác năm thì coi là bản tái bản, vẫn cho thêm.
        private void KiemTraTrung(Sach sach, string? maBoQua)
        {
            if (sach.ISBN != null)
            {
                var trungIsbn = _sachDal.LayTatCa().FirstOrDefault(s => s.MaSach != maBoQua && s.ISBN == sach.ISBN);
                if (trungIsbn != null)
                {
                    throw LoiNghiepVuException.XungDot($"ISBN {sach.ISBN} đã dùng cho sách {trungIsbn.MaSach} \"{trungIsbn.TenSach}\".");
                }
            }

            var trung = _sachDal.LayTatCa().FirstOrDefault(s =>
                s.MaSach != maBoQua &&
                s.NamXuatBan == sach.NamXuatBan &&
                string.Equals(s.TenSach, sach.TenSach, StringComparison.OrdinalIgnoreCase) &&
                string.Equals(s.TacGia, sach.TacGia, StringComparison.OrdinalIgnoreCase) &&
                string.Equals(s.NhaXuatBan, sach.NhaXuatBan, StringComparison.OrdinalIgnoreCase));

            if (trung != null)
            {
                throw LoiNghiepVuException.XungDot(
                    $"Đã có sách {trung.MaSach} cùng tên, tác giả, NXB và năm xuất bản. Nhập thêm hàng thì sửa số lượng tồn của {trung.MaSach}.");
            }
        }

        // MaTheLoai là khóa ngoại sang file khác, XSD không keyref được nên BLL kiểm tra
        private void KiemTraTheLoai(string maTheLoai)
        {
            if (_theLoaiDal.LayTheoMa(maTheLoai) == null)
            {
                throw new LoiNghiepVuException(LoaiLoi.KhongHopLe, $"Thể loại {maTheLoai} không tồn tại");
            }
        }
    }
}
