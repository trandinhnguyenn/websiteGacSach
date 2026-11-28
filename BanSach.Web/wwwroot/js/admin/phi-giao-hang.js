// Quản lý phí giao hàng: khu vực giao + mức miễn phí, đi qua /api/phigiaohang
(() => {
    'use strict';
    const { api, e, tien, thoiGianGiao, thongBao, hienLoi, anLoi } = BanSach;

    const bang = document.getElementById('bangKhuVuc');
    const modalEl = document.getElementById('modalKhuVuc');
    const modal = new bootstrap.Modal(modalEl);
    const form = document.getElementById('formKhuVuc');
    const khungLoi = form.querySelector('[data-khung-loi]');
    const nutLuu = document.getElementById('nutLuu');
    const o = (id) => document.getElementById(id);

    let danhSach = [];
    let tinhThanh = [];     // danh mục tỉnh, thành trong PhiGiaoHang.xml
    let maDangSua = null;   // null = đang thêm mới

    const tenTinh = (ma) => (tinhThanh.find(t => t.maTinh === ma) || { tenTinh: ma }).tenTinh;
    function moTaPhamVi(kv) {
        const ten = kv.phamVi.map(tenTinh);
        if (ten.length === 0) {
            return '<span class="text-danger">Chưa gán tỉnh nào, khách không chọn được</span>';
        }
        return ten.length <= 4 ? e(ten.join(', ')) : `${e(ten.slice(0, 3).join(', '))} và ${ten.length - 3} tỉnh, thành khác`;
    }

    function ve(duLieu) {
        danhSach = duLieu.khuVuc;
        tinhThanh = duLieu.tinhThanh;
        o('mienPhiTu').value = duLieu.mienPhiTu ?? '';
        const canhBao = o('canhBaoTinh');
        canhBao.classList.toggle('d-none', duLieu.tinhChuaGiao.length === 0);
        canhBao.textContent = `Khách ở ${duLieu.tinhChuaGiao.join(', ')} chưa đặt hàng được vì không có khu vực nào đang nhận đơn giao tới.`;
        if (danhSach.length === 0) {
            bang.innerHTML = '<tr><td colspan="6" class="text-muted">Chưa có khu vực nào, khách sẽ không đặt hàng được</td></tr>';
            return;
        }
        bang.innerHTML = danhSach.map(kv => `
            <tr class="${kv.hoatDong ? '' : 'dong-tat'}">
                <td><span class="ma">${e(kv.maKhuVuc)}</span></td>
                <td>
                    <div class="ten-chinh">${e(kv.tenKhuVuc)} ${kv.hoatDong ? '' : '<span class="nhan nhan--do">Tạm ngưng</span>'}</div>
                    ${kv.moTa ? `<div class="dong-phu">${e(kv.moTa)}</div>` : ''}
                    <div class="dong-phu">Giao tới: ${moTaPhamVi(kv)}</div>
                </td>
                <td class="text-end text-nowrap">${kv.phiGiao > 0 ? tien(kv.phiGiao) : 'Miễn phí'}</td>
                <td class="text-nowrap">${thoiGianGiao(kv)}</td>
                <td class="text-end">${kv.soDon}</td>
                <td class="cot-hanh-dong">
                    <button type="button" class="btn btn-sm btn-outline-secondary" data-sua="${e(kv.maKhuVuc)}">Sửa</button>
                    <button type="button" class="btn btn-sm btn-outline-danger" data-xoa="${e(kv.maKhuVuc)}"
                        ${kv.soDon > 0 ? `disabled title="Đã có ${kv.soDon} đơn, chỉ tạm ngưng được"` : ''}>Xóa</button>
                </td>
            </tr>`).join('');
    }

    async function taiDanhSach() {
        try {
            ve(await api('/api/phigiaohang/quantri'));
        } catch (loi) {
            bang.innerHTML = `<tr><td colspan="6" class="text-danger">${e(loi.message)}</td></tr>`;
        }
    }

    o('formMienPhi').addEventListener('submit', async (su) => {
        su.preventDefault();
        const giaTri = o('mienPhiTu').value;
        o('nutLuuMienPhi').disabled = true;
        try {
            ve(await api('/api/phigiaohang/mienphi', { method: 'PUT', body: { mienPhiTu: giaTri === '' ? null : Number(giaTri) } }));
            thongBao(giaTri === '' ? 'Đã tắt miễn phí giao hàng' : `Miễn phí giao cho đơn từ ${tien(Number(giaTri))}`);
        } catch (loi) {
            thongBao(loi.message, 'danger');
        } finally {
            o('nutLuuMienPhi').disabled = false;
        }
    });

    function moForm(kv) {
        maDangSua = kv ? kv.maKhuVuc : null;
        o('tieuDeModal').textContent = kv ? `Sửa khu vực ${kv.maKhuVuc}` : 'Thêm khu vực';
        o('tenKhuVuc').value = kv ? kv.tenKhuVuc : '';
        o('moTaKhuVuc').value = kv ? (kv.moTa || '') : '';
        o('phiGiao').value = kv ? kv.phiGiao : '';
        o('soNgayToiThieu').value = kv ? kv.soNgayToiThieu : '';
        o('soNgayToiDa').value = kv ? kv.soNgayToiDa : '';
        o('hoatDongKv').checked = kv ? kv.hoatDong : true;
        const daChon = new Set(kv ? kv.phamVi : []);
        o('luoiTinh').innerHTML = tinhThanh.map(t => `
            <label class="form-check">
                <input class="form-check-input" type="checkbox" name="phamVi" value="${e(t.maTinh)}" ${daChon.has(t.maTinh) ? 'checked' : ''}>
                <span class="form-check-label">${e(t.tenTinh)}</span>
            </label>`).join('');
        demTinh();
        anLoi(khungLoi);
        modal.show();
    }

    function demTinh() {
        const so = form.querySelectorAll('input[name="phamVi"]:checked').length;
        o('demTinh').textContent = `(${so} / ${tinhThanh.length})`;
    }
    o('luoiTinh').addEventListener('change', demTinh);

    modalEl.addEventListener('shown.bs.modal', () => o('tenKhuVuc').focus());
    o('nutThem').addEventListener('click', () => moForm(null));

    function so(id) {
        const giaTri = o(id).value;
        return giaTri === '' ? null : Number(giaTri);
    }

    form.addEventListener('submit', async (su) => {
        su.preventDefault();
        anLoi(khungLoi);
        nutLuu.disabled = true;
        const duLieu = {
            tenKhuVuc: o('tenKhuVuc').value,
            moTa: o('moTaKhuVuc').value,
            phiGiao: so('phiGiao'),
            soNgayToiThieu: so('soNgayToiThieu'),
            soNgayToiDa: so('soNgayToiDa'),
            hoatDong: o('hoatDongKv').checked,
            phamVi: [...form.querySelectorAll('input[name="phamVi"]:checked')].map(c => c.value)
        };
        try {
            if (maDangSua) {
                await api(`/api/phigiaohang/khuvuc/${encodeURIComponent(maDangSua)}`, { method: 'PUT', body: duLieu });
                thongBao(`Đã cập nhật khu vực ${maDangSua}`);
            } else {
                const moi = await api('/api/phigiaohang/khuvuc', { method: 'POST', body: duLieu });
                thongBao(`Đã thêm khu vực ${moi.maKhuVuc}`);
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
            moForm(danhSach.find(kv => kv.maKhuVuc === nutSua.dataset.sua));
        }

        if (nutXoa) {
            const kv = danhSach.find(x => x.maKhuVuc === nutXoa.dataset.xoa);
            if (!confirm(`Xóa khu vực "${kv.tenKhuVuc}"?`)) {
                return;
            }
            try {
                await api(`/api/phigiaohang/khuvuc/${encodeURIComponent(kv.maKhuVuc)}`, { method: 'DELETE' });
                thongBao('Đã xóa khu vực');
                await taiDanhSach();
            } catch (loi) {
                thongBao(loi.message, 'danger');     // vd 409: khu vực đã có đơn
            }
        }
    });

    taiDanhSach();
})();
