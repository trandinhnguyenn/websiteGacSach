// Quản lý tài khoản (chỉ Admin): GET /api/quantri/taikhoan, khóa / mở khóa, cấp mật khẩu tạm, thêm admin.
// Mọi kiểm tra (không tự khóa mình, lý do khóa, tên đăng nhập trùng) đều do server quyết định.
(() => {
    'use strict';
    const { api, e, thongBao, hienLoi, anLoi, doiGoXong } = BanSach;

    const bang = document.getElementById('bangTaiKhoan');
    const locTuKhoa = document.getElementById('locTuKhoa');
    const locVaiTro = document.getElementById('locVaiTro');
    const locTrangThai = document.getElementById('locTrangThai');

    const modalKhoaEl = document.getElementById('modalKhoa');
    const modalKhoa = new bootstrap.Modal(modalKhoaEl);
    const formKhoa = document.getElementById('formKhoa');
    const loiKhoa = formKhoa.querySelector('[data-khung-loi]');

    const modalThemEl = document.getElementById('modalThemQuanTri');
    const modalThem = new bootstrap.Modal(modalThemEl);
    const formThem = document.getElementById('formThemQuanTri');
    const loiThem = formThem.querySelector('[data-khung-loi]');

    const modalMatKhau = new bootstrap.Modal(document.getElementById('modalMatKhauTam'));

    let danhSach = [];
    let taiKhoanDangKhoa = null;

    // ?tuKhoa=vanan (bấm tên đăng nhập ở trang Khách hàng)
    locTuKhoa.value = new URLSearchParams(location.search).get('tuKhoa') || '';

    function veTrangThai(tk) {
        const nhanTrangThai = tk.trangThai === 'BiKhoa'
            ? `<span class="nhan nhan--do">Bị khóa</span>${tk.lyDoKhoa ? `<div class="dong-phu mt-1">${e(tk.lyDoKhoa)}</div>` : ''}`
            : '<span class="nhan">Hoạt động</span>';
        const nhanMatKhauTam = tk.phaiDoiMatKhau
            ? ' <span class="nhan nhan--vang" title="Đang dùng mật khẩu tạm, chưa đặt mật khẩu mới">Mật khẩu tạm</span>'
            : '';
        return nhanTrangThai + nhanMatKhauTam;
    }

    function veChuTaiKhoan(tk) {
        if (tk.vaiTro === 'Admin') {
            return '<span class="nhan nhan--den">Quản trị</span>';
        }
        if (!tk.maKhachHang) {
            return '<span class="dong-phu">Không có hồ sơ</span>';
        }
        return `<div class="ten-chinh">${e(tk.hoTen || '(hồ sơ đã xóa)')}</div>
            <div class="dong-phu"><span class="ma">${e(tk.maKhachHang)}</span> ${e(tk.soDienThoai || '')}</div>`;
    }

    function dong(tk) {
        const nutKhoa = tk.trangThai === 'BiKhoa'
            ? `<button type="button" class="btn btn-sm btn-outline-secondary" data-mo-khoa="${e(tk.maTaiKhoan)}">Mở khóa</button>`
            : `<button type="button" class="btn btn-sm btn-outline-danger" data-khoa="${e(tk.maTaiKhoan)}">Khóa</button>`;
        // Tài khoản của chính mình: đổi mật khẩu ở trang Tài khoản cá nhân, không tự khóa
        const hanhDong = tk.laToi
            ? '<a class="btn btn-sm btn-outline-secondary" href="/TaiKhoan/HoSo#doi-mat-khau">Đổi mật khẩu</a>'
            : `<button type="button" class="btn btn-sm btn-outline-secondary" data-dat-lai="${e(tk.maTaiKhoan)}">Cấp mật khẩu tạm</button> ${nutKhoa}`;
        return `
            <tr>
                <td><span class="ma">${e(tk.maTaiKhoan)}</span></td>
                <td class="text-nowrap">
                    <span class="ten-chinh">${e(tk.tenDangNhap)}</span>${tk.laToi ? ' <span class="nhan nhan--cham">Bạn</span>' : ''}
                </td>
                <td>${veChuTaiKhoan(tk)}</td>
                <td class="text-end">${tk.soDonHang > 0
                    ? `<a href="/Admin/DonHang?tuKhoa=${encodeURIComponent(tk.maKhachHang)}" title="Xem đơn của khách này">${tk.soDonHang}</a>`
                    : (tk.vaiTro === 'Admin' ? '' : '0')}</td>
                <td>${veTrangThai(tk)}</td>
                <td class="cot-hanh-dong">${hanhDong}</td>
            </tr>`;
    }

    async function taiDanhSach() {
        const thamSo = new URLSearchParams({
            tuKhoa: locTuKhoa.value.trim(),
            vaiTro: locVaiTro.value,
            trangThai: locTrangThai.value
        });
        try {
            danhSach = await api('/api/quantri/taikhoan?' + thamSo);
            const soKhoa = danhSach.filter(tk => tk.trangThai === 'BiKhoa').length;
            document.getElementById('tongSoTaiKhoan').textContent =
                `${danhSach.length} tài khoản${soKhoa ? `, ${soKhoa} đang bị khóa` : ''}`;
            bang.innerHTML = danhSach.length
                ? danhSach.map(dong).join('')
                : '<tr><td colspan="6" class="text-muted">Không có tài khoản phù hợp</td></tr>';
        } catch (loi) {
            bang.innerHTML = `<tr><td colspan="6" class="text-danger">${e(loi.message)}</td></tr>`;
        }
    }

    function hienMatKhauTam(ketQua) {
        document.getElementById('tenMatKhauTam').textContent = ketQua.tenDangNhap;
        document.getElementById('chuMatKhauTam').textContent = ketQua.matKhauTam;
        modalMatKhau.show();
    }

    // ---------- Khóa ----------
    function moKhoa(tk) {
        taiKhoanDangKhoa = tk;
        anLoi(loiKhoa);
        document.getElementById('lyDoKhoa').value = '';
        document.getElementById('moTaKhoa').innerHTML = tk.vaiTro === 'Admin'
            ? `Khóa tài khoản quản trị <strong>${e(tk.tenDangNhap)}</strong>. Người này sẽ bị đăng xuất và không vào trang quản trị được nữa.`
            : `Khóa tài khoản <strong>${e(tk.tenDangNhap)}</strong> của khách ${e(tk.hoTen || tk.maKhachHang || '')}. Khách bị đăng xuất ngay, đơn hàng hiện có vẫn được xử lý bình thường.`;
        modalKhoa.show();
    }

    modalKhoaEl.addEventListener('shown.bs.modal', () => document.getElementById('lyDoKhoa').focus());

    formKhoa.addEventListener('submit', async (su) => {
        su.preventDefault();
        anLoi(loiKhoa);
        const nut = document.getElementById('nutXacNhanKhoa');
        nut.disabled = true;
        try {
            await api(`/api/quantri/taikhoan/${encodeURIComponent(taiKhoanDangKhoa.maTaiKhoan)}/khoa`, {
                method: 'POST',
                body: { lyDo: document.getElementById('lyDoKhoa').value }
            });
            thongBao(`Đã khóa tài khoản ${taiKhoanDangKhoa.tenDangNhap}`);
            modalKhoa.hide();
            await taiDanhSach();
        } catch (loi) {
            hienLoi(loiKhoa, loi);
        } finally {
            nut.disabled = false;
        }
    });

    // ---------- Thêm quản trị ----------
    document.getElementById('nutThemQuanTri').addEventListener('click', () => {
        anLoi(loiThem);
        document.getElementById('tenQuanTriMoi').value = '';
        modalThem.show();
    });
    modalThemEl.addEventListener('shown.bs.modal', () => document.getElementById('tenQuanTriMoi').focus());

    formThem.addEventListener('submit', async (su) => {
        su.preventDefault();
        anLoi(loiThem);
        const nut = document.getElementById('nutTaoQuanTri');
        nut.disabled = true;
        try {
            const ketQua = await api('/api/quantri/taikhoan', {
                method: 'POST',
                body: { tenDangNhap: document.getElementById('tenQuanTriMoi').value }
            });
            modalThem.hide();
            hienMatKhauTam(ketQua);
            await taiDanhSach();
        } catch (loi) {
            hienLoi(loiThem, loi);
        } finally {
            nut.disabled = false;
        }
    });

    // ---------- Các nút trong bảng ----------
    bang.addEventListener('click', async (su) => {
        const nutKhoa = su.target.closest('[data-khoa]');
        const nutMoKhoa = su.target.closest('[data-mo-khoa]');
        const nutDatLai = su.target.closest('[data-dat-lai]');

        if (nutKhoa) {
            moKhoa(danhSach.find(tk => tk.maTaiKhoan === nutKhoa.dataset.khoa));
            return;
        }

        if (nutMoKhoa) {
            const tk = danhSach.find(x => x.maTaiKhoan === nutMoKhoa.dataset.moKhoa);
            if (!confirm(`Mở khóa tài khoản ${tk.tenDangNhap}? Chủ tài khoản đăng nhập lại được ngay.`)) {
                return;
            }
            nutMoKhoa.disabled = true;
            try {
                await api(`/api/quantri/taikhoan/${encodeURIComponent(tk.maTaiKhoan)}/mokhoa`, { method: 'POST' });
                thongBao(`Đã mở khóa tài khoản ${tk.tenDangNhap}`);
                await taiDanhSach();
            } catch (loi) {
                thongBao(loi.message, 'danger');
                nutMoKhoa.disabled = false;
            }
            return;
        }

        if (nutDatLai) {
            const tk = danhSach.find(x => x.maTaiKhoan === nutDatLai.dataset.datLai);
            const nguoi = tk.vaiTro === 'Admin' ? 'quản trị viên này' : `khách ${tk.hoTen || ''} (${tk.soDienThoai || 'chưa có số'})`;
            if (!confirm(`Cấp mật khẩu tạm cho ${tk.tenDangNhap}?\n\nChỉ làm khi đã xác minh đúng là ${nguoi}. `
                + 'Mật khẩu cũ sẽ không dùng được nữa và mọi nơi đang đăng nhập tài khoản này bị đăng xuất.')) {
                return;
            }
            nutDatLai.disabled = true;
            try {
                hienMatKhauTam(await api(`/api/quantri/taikhoan/${encodeURIComponent(tk.maTaiKhoan)}/datlaimatkhau`, { method: 'POST' }));
                await taiDanhSach();
            } catch (loi) {
                thongBao(loi.message, 'danger');
                nutDatLai.disabled = false;
            }
        }
    });

    document.getElementById('nutChepMatKhauTam').addEventListener('click', async (su) => {
        try {
            await navigator.clipboard.writeText(document.getElementById('chuMatKhauTam').textContent);
            su.target.textContent = 'Đã chép';
        } catch {
            thongBao('Trình duyệt không cho chép tự động, hãy bôi đen rồi chép', 'warning');
        }
    });

    // Đóng hộp mật khẩu tạm là xóa luôn chữ trên trang
    document.getElementById('modalMatKhauTam').addEventListener('hidden.bs.modal', () => {
        document.getElementById('chuMatKhauTam').textContent = '';
        document.getElementById('nutChepMatKhauTam').textContent = 'Chép';
    });

    locTuKhoa.addEventListener('input', doiGoXong(taiDanhSach));
    locVaiTro.addEventListener('change', taiDanhSach);
    locTrangThai.addEventListener('change', taiDanhSach);

    taiDanhSach();
})();
