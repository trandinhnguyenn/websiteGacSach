// Hồ sơ: GET/PUT /api/taikhoan/hoso (chỉ khách), POST /api/taikhoan/doimatkhau (mọi tài khoản).
// Trang /TaiKhoan/DoiMatKhau (đặt mật khẩu mới thay mật khẩu tạm) dùng chung phần đổi mật khẩu, đổi xong thì chuyển trang
// theo data-sau-khi-doi của form
(() => {
    'use strict';
    const { api, thongBao, hienLoi, anLoi, theoDoiMatKhau, thongBaoTrangSau } = BanSach;
    const giaTri = id => document.getElementById(id).value;

    const formHoSo = document.getElementById('formHoSo');
    if (formHoSo) {
        const khungLoi = formHoSo.querySelector('[data-khung-loi]');

        api('/api/taikhoan/hoso')
            .then(hs => {
                document.getElementById('hoTen').value = hs.hoTen;
                document.getElementById('soDienThoai').value = hs.soDienThoai;
                document.getElementById('email').value = hs.email || '';
                document.getElementById('diaChi').value = hs.diaChi;
            })
            .catch(loi => thongBao(loi.message, 'danger'));

        formHoSo.addEventListener('submit', async (su) => {
            su.preventDefault();
            anLoi(khungLoi);
            try {
                await api('/api/taikhoan/hoso', {
                    method: 'PUT',
                    body: { hoTen: giaTri('hoTen'), soDienThoai: giaTri('soDienThoai'), email: giaTri('email'), diaChi: giaTri('diaChi') }
                });
                thongBao('Đã lưu thông tin');
            } catch (loi) {
                hienLoi(khungLoi, loi);
            }
        });
    }

    const formMatKhau = document.getElementById('formDoiMatKhau');
    const loiMatKhau = formMatKhau.querySelector('[data-khung-loi]');
    const xongMatKhau = formMatKhau.querySelector('[data-khung-xong]');
    const oMatKhauMoi = document.getElementById('matKhauMoi');
    const kiemTraMatKhauMoi = theoDoiMatKhau(oMatKhauMoi, document.getElementById('quyTacMatKhau'), {
        layTenDangNhap: () => formMatKhau.dataset.tenDangNhap,
        quyTacThem: (matKhau) => ({ khacMatKhauCu: matKhau.length > 0 && matKhau !== giaTri('matKhauCu') })
    });
    document.getElementById('matKhauCu').addEventListener('input', kiemTraMatKhauMoi);

    formMatKhau.addEventListener('submit', async (su) => {
        su.preventDefault();
        anLoi(loiMatKhau);
        xongMatKhau?.classList.add('d-none');
        const chuaDat = kiemTraMatKhauMoi();
        if (chuaDat.length) {
            hienLoi(loiMatKhau, { message: 'Mật khẩu mới chưa đạt yêu cầu', chiTiet: chuaDat });
            return;
        }
        if (giaTri('matKhauMoi') !== giaTri('nhapLaiMatKhauMoi')) {
            hienLoi(loiMatKhau, { message: 'Hai lần nhập mật khẩu mới không khớp', chiTiet: [] });
            return;
        }
        try {
            await api('/api/taikhoan/doimatkhau', {
                method: 'POST',
                body: { matKhauCu: giaTri('matKhauCu'), matKhauMoi: giaTri('matKhauMoi') }
            });
            // Trang đặt mật khẩu mới (thay mật khẩu tạm): chuyển trang, thông báo hiện ở trang kế tiếp
            if (formMatKhau.dataset.sauKhiDoi) {
                thongBaoTrangSau('Đã đặt mật khẩu mới. Lần sau đăng nhập bằng mật khẩu này.');
                location.href = formMatKhau.dataset.sauKhiDoi;
                return;
            }
            formMatKhau.reset();
            kiemTraMatKhauMoi();
            // Cookie mới không còn đánh dấu mật khẩu yếu: bỏ luôn thanh nhắc, khỏi chờ tải lại trang
            document.getElementById('nhacMatKhau')?.remove();
            // Báo ngay trong form (không tự mất như toast) để chắc chắn người dùng thấy đã đổi xong
            const gio = new Date().toLocaleTimeString('vi-VN', { hour: '2-digit', minute: '2-digit', hour12: false });
            xongMatKhau.innerHTML = `<strong>Đã đổi mật khẩu lúc ${gio}.</strong> Lần sau đăng nhập bằng mật khẩu mới. `
                + 'Các máy và trình duyệt khác đang đăng nhập tài khoản này đã bị đăng xuất.';
            xongMatKhau.classList.remove('d-none');
            thongBao('Đã đổi mật khẩu');
        } catch (loi) {
            hienLoi(loiMatKhau, loi);
        }
    });
})();
