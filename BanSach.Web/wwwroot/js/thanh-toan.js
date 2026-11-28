// Trang đặt hàng: điền sẵn từ GET /api/taikhoan/hoso, gửi POST /api/donhang (giỏ lấy từ session ở server).
// Mã khuyến mãi: thử bằng GET /api/khuyenmai/ap-dung/{ma}; phí giao lấy bảng từ GET /api/phigiaohang.
// Số tiền ở đây chỉ để khách xem trước, server tính lại toàn bộ lúc đặt.
(() => {
    'use strict';
    const { thoiGianGiao, api, e, tien, anhBia, taiGio, hienLoi, anLoi, thongBao, coSachHetHang, LOI_HET_HANG } = BanSach;

    const form = document.getElementById('formDatHang');
    const khungLoi = document.getElementById('loiDatHang');
    const nut = document.getElementById('nutDatHang');
    const oMa = document.getElementById('maKhuyenMai');
    const nutApMa = document.getElementById('nutApMa');
    const ketQuaMa = document.getElementById('ketQuaMa');

    let tamTinh = 0;
    let maDangAp = null;    // { maKhuyenMai, giamGia, tongTien } khi đã áp mã thành công
    let bangPhi = null;     // { mienPhiTu, khuVuc: [...] }
    const oKhuVuc = document.getElementById('khuVucGiao');
    const KHOA_KHU_VUC = 'gacsach.khuVucGiao';     // nhớ khu vực lần trước trên máy này

    function veTomTat(gio) {
        if (gio.dong.length === 0) {
            document.getElementById('khungThanhToan').classList.add('d-none');
            document.getElementById('gioTrong').classList.remove('d-none');
            return;
        }
        document.getElementById('dsThanhToan').innerHTML = gio.dong.map(d => `
            <div class="dong-tom-tat ${d.hetHang ? 'het-hang' : ''}">
                <img src="${anhBia(d.hinhAnh)}" alt="">
                <div>
                    <p class="dong-tom-tat__ten">${e(d.tenSach)}</p>
                    <p class="dong-tom-tat__phu">${d.hetHang ? 'Hết hàng' : `${d.soLuong} × ${tien(d.donGia)}`}</p>
                </div>
                <span>${tien(d.thanhTien)}</span>
            </div>`).join('');
        tamTinh = gio.tongTien;
        veTien();
        // Giỏ đổi thì tiền giảm đổi theo (hoặc không đủ điều kiện nữa): kiểm tra lại mã đang áp và danh sách mã
        if (maDangAp) {
            apMa(maDangAp.maKhuyenMai, true);
        } else {
            taiDsMa();
        }

        // Có sách hết hàng thì không cho gửi đơn (server cũng chặn, đây chỉ để khách biết trước)
        const hetHang = coSachHetHang(gio);
        const ghiChu = document.getElementById('ghiChuHetHang');
        ghiChu.innerHTML = `${e(LOI_HET_HANG)} <a href="/GioHang">Sửa giỏ hàng</a>`;
        ghiChu.hidden = !hetHang;
        nut.disabled = hetHang;
    }

    function khuVucDangChon() {
        return bangPhi ? bangPhi.khuVuc.find(kv => kv.maKhuVuc === oKhuVuc.value) : null;
    }

    // Miễn phí giao khi tiền hàng SAU khi trừ mã giảm giá đạt ngưỡng (giống cách server tính)
    function veTien() {
        const giam = maDangAp ? maDangAp.giamGia : 0;
        const tienHang = tamTinh - giam;
        const mienPhiTu = bangPhi ? bangPhi.mienPhiTu : null;
        const duMienPhi = mienPhiTu != null && tienHang >= mienPhiTu;
        const kv = khuVucDangChon();
        const phi = kv && !duMienPhi ? kv.phiGiao : 0;

        document.getElementById('tamTinh').textContent = tien(tamTinh);
        document.getElementById('dongGiam').hidden = !maDangAp;
        document.getElementById('maDaAp').textContent = maDangAp ? maDangAp.maKhuyenMai : '';
        document.getElementById('tienGiam').textContent = `−${tien(giam)}`;
        document.getElementById('phiGiao').textContent = !kv ? 'Chọn khu vực' : (phi > 0 ? tien(phi) : 'Miễn phí');
        document.getElementById('tongThanhToan').textContent = tien(tienHang + phi);

        const goiY = document.getElementById('goiYMienPhi');
        goiY.hidden = mienPhiTu == null || tamTinh === 0;
        if (!goiY.hidden) {
            goiY.textContent = duMienPhi
                ? `Đơn từ ${tien(mienPhiTu)} được miễn phí giao hàng.`
                : `Mua thêm ${tien(mienPhiTu - tienHang)} để được miễn phí giao hàng.`;
        }
        document.getElementById('goiYKhuVuc').textContent = kv
            ? [kv.moTa, `Dự kiến ${thoiGianGiao(kv)}`].filter(Boolean).join(' · ')
            : '';
    }

    async function taiBangPhi() {
        try {
            bangPhi = await api('/api/phigiaohang');
            let daChon = '';
            try { daChon = localStorage.getItem(KHOA_KHU_VUC) || ''; } catch { /* trình duyệt chặn lưu trữ */ }
            oKhuVuc.innerHTML = '<option value="">Chọn khu vực giao hàng</option>' + bangPhi.khuVuc.map(kv =>
                `<option value="${e(kv.maKhuVuc)}">${e(kv.tenKhuVuc)} · ${kv.phiGiao > 0 ? tien(kv.phiGiao) : 'miễn phí'}</option>`).join('');
            if (bangPhi.khuVuc.some(kv => kv.maKhuVuc === daChon)) {
                oKhuVuc.value = daChon;
            }
        } catch (loi) {
            oKhuVuc.innerHTML = '<option value="">Không tải được bảng phí giao</option>';
            thongBao(loi.message, 'danger');
        }
        veTien();
    }

    oKhuVuc.addEventListener('change', () => {
        try { localStorage.setItem(KHOA_KHU_VUC, oKhuVuc.value); } catch { /* bỏ qua */ }
        veTien();
    });

    function veKetQuaMa(noiDung, loai) {
        ketQuaMa.className = `ket-qua-ma ket-qua-ma--${loai}`;
        ketQuaMa.innerHTML = noiDung;
    }

    // Các mã đang chạy: mã dùng được có nút "Dùng", mã chưa đủ điều kiện ghi lý do (vd mua thêm bao nhiêu)
    async function taiDsMa() {
        const khung = document.getElementById('dsMaKm');
        try {
            const ds = await api('/api/khuyenmai/cho-gio');
            khung.innerHTML = ds.length === 0 ? '' : `
                <p class="ds-ma-km__tieu-de">Mã đang có</p>
                ${ds.map(km => {
                    const dangAp = maDangAp && maDangAp.maKhuyenMai === km.maKhuyenMai;
                    return `
                    <div class="the-ma-km ${km.apDungDuoc ? '' : 'the-ma-km--chua'} ${dangAp ? 'the-ma-km--dang-ap' : ''}">
                        <div>
                            <span class="the-ma-km__ma">${e(km.maKhuyenMai)}</span>
                            <p class="the-ma-km__mo-ta">${e(km.moTa)}</p>
                            <p class="the-ma-km__phu">${km.apDungDuoc
                                ? `Giảm ${tien(km.giamGia)} · HSD ${new Date(km.ngayKetThuc).toLocaleDateString('vi-VN')}`
                                : e(km.lyDo)}</p>
                        </div>
                        ${km.apDungDuoc && !dangAp
                            ? `<button type="button" class="btn btn-sm btn-outline-primary" data-dung-ma="${e(km.maKhuyenMai)}">Dùng</button>`
                            : ''}
                    </div>`;
                }).join('')}`;
        } catch {
            khung.innerHTML = '';     // danh sách gợi ý không quan trọng, lỗi thì thôi không hiện
        }
    }

    async function apMa(ma, imLang = false) {
        ma = (ma || '').trim().toUpperCase();
        if (!ma) {
            veKetQuaMa('Nhập mã khuyến mãi trước đã', 'loi');
            oMa.focus();
            return;
        }
        nutApMa.disabled = true;
        try {
            maDangAp = await api(`/api/khuyenmai/ap-dung/${encodeURIComponent(ma)}`);
            oMa.value = maDangAp.maKhuyenMai;
            veKetQuaMa(`Đã áp mã <strong>${e(maDangAp.maKhuyenMai)}</strong>, giảm ${tien(maDangAp.giamGia)}.
                <button type="button" class="btn btn-link btn-sm p-0 align-baseline" id="nutBoMa">Bỏ mã</button>`, 'ok');
        } catch (loi) {
            // Đang áp mà giỏ đổi làm mã không còn hợp lệ: bỏ mã và nói rõ lý do
            const daAp = maDangAp;
            maDangAp = null;
            veKetQuaMa(e(daAp && imLang ? `Đã bỏ mã ${daAp.maKhuyenMai}: ${loi.message}` : loi.message), 'loi');
        } finally {
            nutApMa.disabled = false;
            veTien();
            taiDsMa();
        }
    }

    function boMa() {
        maDangAp = null;
        oMa.value = '';
        veKetQuaMa('', 'ok');
        veTien();
        taiDsMa();
    }

    nutApMa.addEventListener('click', () => apMa(oMa.value));
    oMa.addEventListener('keydown', (su) => {
        if (su.key === 'Enter') {
            su.preventDefault();      // Enter trong ô mã là áp mã, không phải gửi đơn
            apMa(oMa.value);
        }
    });
    ketQuaMa.addEventListener('click', (su) => {
        if (su.target.closest('#nutBoMa')) {
            boMa();
            oMa.focus();
        }
    });
    document.getElementById('dsMaKm').addEventListener('click', (su) => {
        const nutDung = su.target.closest('[data-dung-ma]');
        if (nutDung) {
            apMa(nutDung.dataset.dungMa);
        }
    });

    document.addEventListener('gio-hang:doi', (su) => veTomTat(su.detail));

    async function batDau() {
        try {
            const [hoSo] = await Promise.all([api('/api/taikhoan/hoso'), taiGio()]);
            document.getElementById('nguoiNhan').value = hoSo.hoTen;
            document.getElementById('soDienThoai').value = hoSo.soDienThoai;
            document.getElementById('diaChiGiao').value = hoSo.diaChi;
        } catch (loi) {
            thongBao(loi.message, 'danger');
        }
    }

    form.addEventListener('submit', async (su) => {
        su.preventDefault();
        anLoi(khungLoi);
        nut.disabled = true;
        try {
            const donHang = await api('/api/donhang', {
                method: 'POST',
                body: {
                    nguoiNhan: document.getElementById('nguoiNhan').value,
                    soDienThoai: document.getElementById('soDienThoai').value,
                    diaChiGiao: document.getElementById('diaChiGiao').value,
                    ghiChu: document.getElementById('ghiChu').value,
                    maKhuyenMai: maDangAp ? maDangAp.maKhuyenMai : null,
                    maKhuVuc: oKhuVuc.value
                }
            });
            location.href = `/DonHang/ChiTiet/${encodeURIComponent(donHang.maDonHang)}?moi=1`;
        } catch (loi) {
            hienLoi(khungLoi, loi);     // vd 409: sách trong giỏ không đủ hàng; 400: mã vừa hết lượt / hết hạn
            khungLoi.scrollIntoView({ block: 'nearest' });
            nut.disabled = false;
            taiGio().catch(() => { });
        }
    });

    batDau();
    taiBangPhi();
})();
