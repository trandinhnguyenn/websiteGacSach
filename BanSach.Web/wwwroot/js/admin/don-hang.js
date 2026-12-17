// Quản lý đơn hàng (chỉ Admin): danh sách GET /api/quantri/donhang, chi tiết GET /api/quantri/donhang/{ma},
// chuyển trạng thái POST /api/quantri/donhang/{ma}/trangthai. Thứ tự các bước và việc trừ / hoàn kho do server quyết định.
(() => {
    'use strict';
    const { dongTienDon, api, e, tien, ngayGio, anhBia, thongBao, hienLoi, anLoi, phanTrang, doiGoXong } = BanSach;

    const MAU_TRANG_THAI = { ChoXacNhan: 'vang', DaXacNhan: 'cham', DangGiao: 'cham', HoanThanh: 'den', DaHuy: 'do' };
    // Nhãn nút cho từng bước tiến tới (bước hủy đặt nhãn riêng vì còn tùy đơn đã trừ kho hay chưa)
    const NUT_BUOC = { DaXacNhan: 'Xác nhận đơn', DangGiao: 'Bắt đầu giao', HoanThanh: 'Đã giao xong' };
    const NUT_BUOC_NGAN = { DaXacNhan: 'Xác nhận', DangGiao: 'Giao hàng', HoanThanh: 'Hoàn thành' };

    const bang = document.getElementById('bangDonHang');
    const locTrangThai = document.getElementById('locTrangThai');
    const locTuKhoa = document.getElementById('locTuKhoa');
    const modalEl = document.getElementById('modalDon');
    const modal = new bootstrap.Modal(modalEl);
    const khungLoi = modalEl.querySelector('[data-khung-loi]');

    const thamSoDau = new URLSearchParams(location.search);
    const trangThai = {
        trangThai: thamSoDau.get('trangThai') || '',
        tuKhoa: thamSoDau.get('tuKhoa') || '',
        trang: Number(thamSoDau.get('trang')) || 1
    };
    locTuKhoa.value = trangThai.tuKhoa;

    let danhSach = [];
    let donDangMo = null;

    const nhan = (don) => `<span class="nhan nhan--${MAU_TRANG_THAI[don.trangThai] || ''}">${e(don.tenTrangThai)}</span>`;
    const buocTien = (don) => don.buocTiep.find(b => b !== 'DaHuy');
    const coTheHuy = (don) => don.buocTiep.includes('DaHuy');

    function ghiLenDiaChi() {
        const thamSo = new URLSearchParams();
        if (trangThai.trangThai) thamSo.set('trangThai', trangThai.trangThai);
        if (trangThai.tuKhoa) thamSo.set('tuKhoa', trangThai.tuKhoa);
        if (trangThai.trang > 1) thamSo.set('trang', trangThai.trang);
        const chuoi = thamSo.toString();
        history.replaceState(null, '', location.pathname + (chuoi ? '?' + chuoi : ''));
    }

    // ---------- Danh sách ----------
    function veLoc(dem) {
        const tong = dem.reduce((cong, d) => cong + d.soDon, 0);
        const muc = [{ trangThai: '', tenTrangThai: 'Tất cả', soDon: tong }, ...dem];
        locTrangThai.innerHTML = muc.map(m => `
            <button type="button" data-trang-thai="${e(m.trangThai)}" aria-pressed="${m.trangThai === trangThai.trangThai}">
                ${e(m.tenTrangThai)} <span class="dem-loc ${m.trangThai === 'ChoXacNhan' && m.soDon > 0 ? 'dem-loc--can-xu-ly' : ''}">${m.soDon}</span>
            </button>`).join('');
    }

    function dongBang(don) {
        const buoc = buocTien(don);
        const thieu = don.thieuHang.length > 0;
        const nutBuoc = buoc && !thieu
            ? `<button type="button" class="btn btn-sm btn-primary" data-buoc="${buoc}" data-ma="${e(don.maDonHang)}">${NUT_BUOC_NGAN[buoc]}</button>`
            : '';
        return `
            <tr>
                <td><span class="ma">${e(don.maDonHang)}</span></td>
                <td class="text-nowrap small">${e(ngayGio(don.ngayDat))}</td>
                <td>
                    <div class="ten-chinh">${e(don.tenKhachHang)}</div>
                    <div class="dong-phu">Nhận: ${e(don.nguoiNhan)} · ${e(don.soDienThoai)}</div>
                </td>
                <td class="text-end">${don.tongSoLuong}</td>
                <td class="text-end text-nowrap">${tien(don.tongTien)}${don.giamGia
                    ? `<div class="dong-phu">mã ${e(don.maKhuyenMai)} −${tien(don.giamGia)}</div>` : ''}</td>
                <td>${nhan(don)}${thieu ? ' <span class="nhan nhan--do" title="Kho không đủ để xác nhận">Thiếu hàng</span>' : ''}</td>
                <td class="cot-hanh-dong">
                    ${nutBuoc}
                    <button type="button" class="btn btn-sm btn-outline-secondary" data-xem="${e(don.maDonHang)}">Chi tiết</button>
                </td>
            </tr>`;
    }

    async function taiDanhSach() {
        ghiLenDiaChi();
        const thamSo = new URLSearchParams({
            trangThai: trangThai.trangThai,
            tuKhoa: trangThai.tuKhoa,
            trang: trangThai.trang,
            kichThuoc: 15
        });
        try {
            const ketQua = await api('/api/quantri/donhang?' + thamSo);
            danhSach = ketQua.duLieu;
            trangThai.trang = ketQua.trang;
            veLoc(ketQua.demTheoTrangThai);
            document.getElementById('tongSoDon').textContent = `${ketQua.tongSo} đơn`;
            phanTrang(document.getElementById('phanTrangDon'), ketQua, (trang) => {
                trangThai.trang = trang;
                taiDanhSach();
            });
            bang.innerHTML = danhSach.length
                ? danhSach.map(dongBang).join('')
                : '<tr><td colspan="7" class="text-muted">Không có đơn nào khớp điều kiện lọc</td></tr>';
        } catch (loi) {
            bang.innerHTML = `<tr><td colspan="7" class="text-danger">${e(loi.message)}</td></tr>`;
        }
    }

    // ---------- Chi tiết (modal) ----------
    function veModal(don) {
        donDangMo = don;
        document.getElementById('tieuDeModalDon').innerHTML = `Đơn ${e(don.maDonHang)} ${nhan(don)}`;

        const canhBaoThieu = don.thieuHang.length
            ? `<div class="alert alert-warning">
                   <strong>Kho không đủ để xác nhận đơn này.</strong> Nhập thêm hàng ở trang Sách hoặc hủy đơn.
                   <ul class="mb-0 mt-1">${don.thieuHang.map(t => `<li>${e(t)}</li>`).join('')}</ul>
               </div>`
            : '';

        document.getElementById('noiDungModalDon').innerHTML = `
            ${canhBaoThieu}
            <div class="row g-4">
                <div class="col-md-7">
                    <h3 class="tieu-de-nho">Sách trong đơn</h3>
                    ${don.chiTiet.map(ct => `
                        <div class="dong-tom-tat">
                            <img src="${anhBia(ct.hinhAnh)}" alt="">
                            <div>
                                <p class="dong-tom-tat__ten">${e(ct.tenSach)}</p>
                                <p class="dong-tom-tat__phu"><span class="ma">${e(ct.maSach)}</span> · ${ct.soLuong} × ${tien(ct.donGia)}</p>
                            </div>
                            <span>${tien(ct.thanhTien)}</span>
                        </div>`).join('')}
                    ${dongTienDon(don)}
                    <div class="tom-tat__dong tom-tat__dong--tong"><span>Tổng cộng (${don.tongSoLuong} cuốn)</span><strong>${tien(don.tongTien)}</strong></div>
                </div>
                <div class="col-md-5">
                    <h3 class="tieu-de-nho">Khách hàng</h3>
                    <p class="mb-3">${e(don.tenKhachHang)} <span class="ma">${e(don.maKhachHang)}</span></p>
                    <h3 class="tieu-de-nho">Giao đến</h3>
                    <p class="mb-1 fw-semibold">${e(don.nguoiNhan)}</p>
                    <p class="mb-1"><a href="tel:${e(don.soDienThoai)}">${e(don.soDienThoai)}</a></p>
                    <p class="mb-3">${e(don.diaChiGiao)}</p>
                    ${don.ghiChu ? `<p class="small mb-3"><strong>Ghi chú của khách:</strong> ${e(don.ghiChu)}</p>` : ''}
                    <h3 class="tieu-de-nho">Lịch sử</h3>
                    <ol class="lich-su-don">
                        ${don.lichSu.map(b => `
                            <li class="lich-su-don__buoc ${b.trangThai === 'DaHuy' ? 'lich-su-don__buoc--huy' : ''}">
                                <span class="lich-su-don__ten">${e(b.tenTrangThai)}</span>
                                <span class="lich-su-don__phu">${e(ngayGio(b.thoiGian))}${b.nguoiThucHien ? `, ${e(b.nguoiThucHien)}` : ''}</span>
                                ${b.ghiChu ? `<span class="lich-su-don__ghi-chu">${e(b.ghiChu)}</span>` : ''}
                            </li>`).join('')}
                    </ol>
                    ${don.lichSu.length === 1 && don.trangThai !== 'ChoXacNhan'
                        ? '<p class="small text-muted mb-0">Đơn đặt trước khi có lịch sử trạng thái nên chỉ biết giờ đặt.</p>' : ''}
                </div>
            </div>
            <form class="khung-huy-don d-none" id="khungHuyDon" novalidate>
                <label for="lyDoHuyDon" class="form-label fw-semibold">Lý do hủy đơn <span class="text-danger">*</span></label>
                <textarea class="form-control" id="lyDoHuyDon" rows="2" maxlength="200" required aria-describedby="goiYLyDoHuy"></textarea>
                <div class="form-text" id="goiYLyDoHuy">Từ 5 đến 200 ký tự. Khách sẽ thấy lý do này trong trang đơn hàng của họ.${don.daTruKho ? ` Hủy xong, ${don.tongSoLuong} cuốn được cộng lại vào kho.` : ''}</div>
                <div class="d-flex gap-2 justify-content-end mt-2">
                    <button type="button" class="btn btn-outline-secondary btn-sm" data-thoi-huy>Thôi</button>
                    <button type="submit" class="btn btn-danger btn-sm">Xác nhận hủy đơn</button>
                </div>
            </form>`;

        veChanModal(don);
    }

    function veChanModal(don) {
        const chan = document.getElementById('chanModalDon');
        const buoc = buocTien(don);
        const thieu = don.thieuHang.length > 0;

        let ghiChu = '';
        if (buoc === 'DaXacNhan') {
            ghiChu = thieu ? 'Chưa xác nhận được vì kho không đủ.' : `Xác nhận sẽ trừ ${don.tongSoLuong} cuốn khỏi kho.`;
        } else if (don.daTruKho) {
            ghiChu = `Hủy đơn sẽ cộng lại ${don.tongSoLuong} cuốn vào kho.`;
        } else if (!don.buocTiep.length) {
            ghiChu = don.trangThai === 'DaHuy' ? 'Đơn đã hủy, không đổi trạng thái được nữa.' : 'Đơn đã hoàn thành.';
        }

        chan.innerHTML = `
            <p class="chan-modal-don__ghi-chu">${e(ghiChu)}</p>
            <a class="btn btn-outline-secondary" href="/BaoCao/HoaDon/${encodeURIComponent(don.maDonHang)}" target="_blank" rel="noopener">In hóa đơn</a>
            ${coTheHuy(don) ? `<button type="button" class="btn btn-outline-danger" data-mo-huy>${don.daTruKho ? 'Hủy đơn và hoàn kho' : 'Hủy đơn'}</button>` : ''}
            <button type="button" class="btn btn-outline-secondary" data-bs-dismiss="modal">Đóng</button>
            ${buoc ? `<button type="button" class="btn btn-primary" data-buoc-modal="${buoc}" ${thieu ? 'disabled' : ''}>${NUT_BUOC[buoc]}</button>` : ''}`;
    }

    async function moChiTiet(ma) {
        anLoi(khungLoi);
        try {
            veModal(await api(`/api/quantri/donhang/${encodeURIComponent(ma)}`));
            modal.show();
        } catch (loi) {
            thongBao(loi.message, 'danger');
        }
    }

    // Gửi yêu cầu chuyển trạng thái. Hủy đơn đi qua form lý do trong modal (server bắt buộc lý do, khách sẽ thấy)
    async function chuyenTrangThai(ma, trangThaiMoi, nut, tuModal, ghiChu) {
        anLoi(khungLoi);
        nut.disabled = true;
        try {
            const capNhat = await api(`/api/quantri/donhang/${encodeURIComponent(ma)}/trangthai`, {
                method: 'POST',
                body: { trangThai: trangThaiMoi, ghiChu: ghiChu || null }
            });
            thongBao(`Đơn ${ma}: ${capNhat.tenTrangThai}`);
            if (tuModal) {
                veModal(capNhat);
            }
            await taiDanhSach();
        } catch (loi) {
            if (tuModal) {
                hienLoi(khungLoi, loi);     // vd 409 kho không đủ, kèm danh sách sách thiếu
            } else {
                thongBao(loi.chiTiet && loi.chiTiet.length ? `${loi.message}: ${loi.chiTiet.join('; ')}` : loi.message, 'danger');
            }
            nut.disabled = false;
            if (loi.maTrangThai === 409) {
                await taiDanhSach();        // trạng thái trên màn hình đã cũ (người khác vừa xử lý), tải lại
                if (tuModal) {
                    const moi = await api(`/api/quantri/donhang/${encodeURIComponent(ma)}`).catch(() => null);
                    if (moi) veModal(moi);
                }
            }
        }
    }

    // ---------- Sự kiện ----------
    locTrangThai.addEventListener('click', (su) => {
        const nut = su.target.closest('[data-trang-thai]');
        if (!nut) {
            return;
        }
        trangThai.trangThai = nut.dataset.trangThai;
        trangThai.trang = 1;
        locTrangThai.querySelectorAll('[aria-pressed]').forEach(b => b.setAttribute('aria-pressed', String(b === nut)));
        taiDanhSach();
    });

    locTuKhoa.addEventListener('input', doiGoXong(() => {
        trangThai.tuKhoa = locTuKhoa.value.trim();
        trangThai.trang = 1;
        taiDanhSach();
    }));

    bang.addEventListener('click', (su) => {
        const nutXem = su.target.closest('[data-xem]');
        const nutBuoc = su.target.closest('[data-buoc]');
        if (nutXem) {
            moChiTiet(nutXem.dataset.xem);
        } else if (nutBuoc) {
            chuyenTrangThai(nutBuoc.dataset.ma, nutBuoc.dataset.buoc, nutBuoc, false);
        }
    });

    document.getElementById('chanModalDon').addEventListener('click', (su) => {
        const nut = su.target.closest('[data-buoc-modal]');
        if (nut && donDangMo) {
            chuyenTrangThai(donDangMo.maDonHang, nut.dataset.buocModal, nut, true);
            return;
        }
        // Mở form nhập lý do hủy ngay trong modal
        if (su.target.closest('[data-mo-huy]') && donDangMo) {
            const khung = document.getElementById('khungHuyDon');
            khung.classList.remove('d-none');
            khung.scrollIntoView({ block: 'nearest' });
            document.getElementById('lyDoHuyDon').focus();
        }
    });

    document.getElementById('noiDungModalDon').addEventListener('click', (su) => {
        if (su.target.closest('[data-thoi-huy]')) {
            document.getElementById('khungHuyDon').classList.add('d-none');
        }
    });

    document.getElementById('noiDungModalDon').addEventListener('submit', (su) => {
        if (su.target.id !== 'khungHuyDon' || !donDangMo) {
            return;
        }
        su.preventDefault();
        const nut = su.target.querySelector('[type="submit"]');
        chuyenTrangThai(donDangMo.maDonHang, 'DaHuy', nut, true, document.getElementById('lyDoHuyDon').value);
    });

    modalEl.addEventListener('hidden.bs.modal', () => { donDangMo = null; });

    taiDanhSach();
})();
