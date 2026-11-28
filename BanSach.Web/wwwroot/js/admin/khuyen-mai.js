// Quản lý mã khuyến mãi: mọi thao tác đi qua /api/khuyenmai
(() => {
    'use strict';
    const { api, e, tien, thongBao, hienLoi, anLoi } = BanSach;

    const bang = document.getElementById('bangKhuyenMai');
    const modalEl = document.getElementById('modalKhuyenMai');
    const modal = new bootstrap.Modal(modalEl);
    const form = document.getElementById('formKhuyenMai');
    const khungLoi = form.querySelector('[data-khung-loi]');
    const nutLuu = document.getElementById('nutLuu');
    const o = (id) => document.getElementById(id);

    // Màu nhãn theo tình trạng
    const LOP_TINH_TRANG = {
        DangChay: 'nhan--den', ChuaBatDau: 'nhan--vang', HetHan: '', HetLuot: 'nhan--cham', DaTat: 'nhan--do'
    };

    let danhSach = [];
    let maDangSua = null;   // null = đang thêm mới

    const ngay = (chuoi) => new Date(chuoi).toLocaleDateString('vi-VN');
    const ngayInput = (chuoi) => chuoi ? chuoi.substring(0, 10) : '';

    function moTaGiam(km) {
        const giam = km.giamPhanTram
            ? `Giảm ${km.giamPhanTram}%${km.giamToiDa ? `, tối đa ${tien(km.giamToiDa)}` : ''}`
            : `Giảm ${tien(km.giamSoTien)}`;
        const dieuKien = [
            km.donToiThieu ? `đơn từ ${tien(km.donToiThieu)}` : 'mọi đơn',
            km.moiKhachMotLan ? 'mỗi khách 1 lần' : null
        ].filter(Boolean).join(' · ');
        return `${giam} · ${dieuKien}`;
    }

    async function taiDanhSach() {
        try {
            danhSach = await api('/api/khuyenmai');
            if (danhSach.length === 0) {
                bang.innerHTML = '<tr><td colspan="6" class="text-muted">Chưa có mã nào</td></tr>';
                return;
            }
            bang.innerHTML = danhSach.map(km => `
                <tr>
                    <td>
                        <span class="ma-km-bang">${e(km.maKhuyenMai)}</span>
                        <div><span class="nhan ${LOP_TINH_TRANG[km.tinhTrang] || ''}">${e(km.tenTinhTrang)}</span></div>
                    </td>
                    <td>
                        <div class="ten-chinh">${e(km.moTa)}</div>
                        <div class="dong-phu">${e(moTaGiam(km))}</div>
                    </td>
                    <td class="text-nowrap">${ngay(km.ngayBatDau)}<div class="dong-phu">đến ${ngay(km.ngayKetThuc)}</div></td>
                    <td class="text-end text-nowrap">${km.soLuotDaDung}${km.soLuotToiDa ? ` / ${km.soLuotToiDa}` : ''}
                        ${km.soDonDaDung > km.soLuotDaDung ? `<div class="dong-phu">+${km.soDonDaDung - km.soLuotDaDung} đơn hủy</div>` : ''}</td>
                    <td class="text-end text-nowrap">${tien(km.tongTienDaGiam)}</td>
                    <td class="cot-hanh-dong">
                        <button type="button" class="btn btn-sm btn-outline-secondary" data-sua="${e(km.maKhuyenMai)}">Sửa</button>
                        <button type="button" class="btn btn-sm btn-outline-danger" data-xoa="${e(km.maKhuyenMai)}"
                            ${km.soDonDaDung > 0 ? `disabled title="Đã dùng trong ${km.soDonDaDung} đơn, chỉ tắt được"` : ''}>Xóa</button>
                    </td>
                </tr>`).join('');
        } catch (loi) {
            bang.innerHTML = `<tr><td colspan="6" class="text-danger">${e(loi.message)}</td></tr>`;
        }
    }

    function kieuGiam() {
        return form.querySelector('input[name="kieuGiam"]:checked').value;
    }

    // Theo %: hiện ô "giảm tối đa", giá trị 1–90. Số tiền: ẩn ô đó.
    function doiKieuGiam() {
        const phanTram = kieuGiam() === 'PhanTram';
        o('nhanGiaTri').innerHTML = `${phanTram ? 'Phần trăm giảm' : 'Số tiền giảm (VNĐ)'} <span class="text-danger">*</span>`;
        o('giaTriGiam').max = phanTram ? 90 : '';
        o('giaTriGiam').step = phanTram ? 1 : 1000;
        o('oGiamToiDa').classList.toggle('invisible', !phanTram);
    }
    form.querySelectorAll('input[name="kieuGiam"]').forEach(r => r.addEventListener('change', doiKieuGiam));

    function moForm(km) {
        maDangSua = km ? km.maKhuyenMai : null;
        o('tieuDeModal').textContent = km ? `Sửa mã ${km.maKhuyenMai}` : 'Thêm mã khuyến mãi';
        o('maKm').value = km ? km.maKhuyenMai : '';
        o('maKm').readOnly = !!km;
        o('moTaKm').value = km ? km.moTa : '';
        o(km && !km.giamPhanTram ? 'kieuSoTien' : 'kieuPhanTram').checked = true;
        o('giaTriGiam').value = km ? (km.giamPhanTram || km.giamSoTien) : '';
        o('giamToiDa').value = km && km.giamToiDa ? km.giamToiDa : '';
        o('donToiThieu').value = km && km.donToiThieu ? km.donToiThieu : '';
        const homNay = new Date();
        const iso = (d) => `${d.getFullYear()}-${String(d.getMonth() + 1).padStart(2, '0')}-${String(d.getDate()).padStart(2, '0')}`;
        o('ngayBatDau').value = km ? ngayInput(km.ngayBatDau) : iso(homNay);
        o('ngayKetThuc').value = km ? ngayInput(km.ngayKetThuc) : iso(new Date(homNay.getFullYear(), homNay.getMonth() + 1, 0));
        o('soLuotToiDa').value = km && km.soLuotToiDa ? km.soLuotToiDa : '';
        o('moiKhachMotLan').checked = km ? km.moiKhachMotLan : false;
        o('hoatDong').checked = km ? km.hoatDong : true;
        doiKieuGiam();
        anLoi(khungLoi);
        modal.show();
    }

    modalEl.addEventListener('shown.bs.modal', () => (maDangSua ? o('moTaKm') : o('maKm')).focus());
    o('maKm').addEventListener('input', () => {
        const viTri = o('maKm').selectionStart;
        o('maKm').value = o('maKm').value.toUpperCase();
        o('maKm').setSelectionRange(viTri, viTri);
    });

    o('nutThem').addEventListener('click', () => moForm(null));

    function soTuyChon(id) {
        const giaTri = o(id).value;
        return giaTri === '' ? null : Number(giaTri);
    }

    form.addEventListener('submit', async (su) => {
        su.preventDefault();
        anLoi(khungLoi);
        nutLuu.disabled = true;

        const phanTram = kieuGiam() === 'PhanTram';
        const duLieu = {
            maKhuyenMai: o('maKm').value,
            moTa: o('moTaKm').value,
            kieuGiam: kieuGiam(),
            giaTriGiam: soTuyChon('giaTriGiam'),
            giamToiDa: phanTram ? soTuyChon('giamToiDa') : null,
            donToiThieu: soTuyChon('donToiThieu'),
            ngayBatDau: o('ngayBatDau').value || null,
            ngayKetThuc: o('ngayKetThuc').value || null,
            soLuotToiDa: soTuyChon('soLuotToiDa'),
            moiKhachMotLan: o('moiKhachMotLan').checked,
            hoatDong: o('hoatDong').checked
        };
        try {
            if (maDangSua) {
                await api(`/api/khuyenmai/${encodeURIComponent(maDangSua)}`, { method: 'PUT', body: duLieu });
                thongBao(`Đã cập nhật mã ${maDangSua}`);
            } else {
                const moi = await api('/api/khuyenmai', { method: 'POST', body: duLieu });
                thongBao(`Đã thêm mã ${moi.maKhuyenMai}`);
            }
            modal.hide();
            await taiDanhSach();
        } catch (loi) {
            hienLoi(khungLoi, loi);
        } finally {
            nutLuu.disabled = false;
        }
    });

    bang.addEventListener('click', async (su) => {
        const nutSua = su.target.closest('[data-sua]');
        const nutXoa = su.target.closest('[data-xoa]');

        if (nutSua) {
            moForm(danhSach.find(km => km.maKhuyenMai === nutSua.dataset.sua));
        }

        if (nutXoa) {
            const ma = nutXoa.dataset.xoa;
            if (!confirm(`Xóa mã ${ma}? Khách sẽ không dùng được mã này nữa.`)) {
                return;
            }
            try {
                await api(`/api/khuyenmai/${encodeURIComponent(ma)}`, { method: 'DELETE' });
                thongBao(`Đã xóa mã ${ma}`);
                await taiDanhSach();
            } catch (loi) {
                thongBao(loi.message, 'danger');     // vd 409: mã đã dùng trong đơn
            }
        }
    });

    taiDanhSach();
})();
