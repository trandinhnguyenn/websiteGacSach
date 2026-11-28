// Phiếu nhập kho: mọi thao tác đi qua /api/phieunhap. Lập phiếu cộng kho, hủy phiếu trừ lại kho.
(() => {
    'use strict';
    const { api, e, tien, ngayGio, thongBao, hienLoi, anLoi } = BanSach;

    const o = (id) => document.getElementById(id);
    const bang = o('bangPhieuNhap');
    const modalPhieu = new bootstrap.Modal(o('modalPhieuNhap'));
    const formPhieu = o('formPhieuNhap');
    const loiPhieu = formPhieu.querySelector('[data-khung-loi]');
    const thanDong = o('dongNhap');
    const modalHuy = new bootstrap.Modal(o('modalHuy'));
    const formHuy = o('formHuy');
    const loiHuy = formHuy.querySelector('[data-khung-loi]');

    let duLieu = null;       // kết quả GET /api/phieunhap gần nhất
    let maDangHuy = null;
    let henTim = null;

    async function taiDanhSach() {
        try {
            const tuKhoa = o('timPhieu').value.trim();
            duLieu = await api(`/api/phieunhap${tuKhoa ? `?tuKhoa=${encodeURIComponent(tuKhoa)}` : ''}`);
            o('soPhieu').textContent = duLieu.soPhieuDaNhap.toLocaleString('vi-VN');
            o('soCuon').textContent = duLieu.tongSoCuonDaNhap.toLocaleString('vi-VN');
            o('tongTienNhap').textContent = tien(duLieu.tongTienDaNhap);
            o('dsNhaCungCap').innerHTML = duLieu.nhaCungCap.map(t => `<option value="${e(t)}">`).join('');
            veBang();
        } catch (loi) {
            bang.innerHTML = `<tr><td colspan="6" class="text-danger">${e(loi.message)}</td></tr>`;
        }
    }

    function veBang() {
        if (duLieu.duLieu.length === 0) {
            bang.innerHTML = `<tr><td colspan="6" class="text-muted">${o('timPhieu').value.trim() ? 'Không có phiếu nào khớp' : 'Chưa có phiếu nhập nào'}</td></tr>`;
            return;
        }
        bang.innerHTML = duLieu.duLieu.map(p => {
            const daHuy = !p.coTheHuy;
            const sach = p.chiTiet.slice(0, 3).map(ct => e(ct.tenSach)).join(', ')
                + (p.chiTiet.length > 3 ? `, +${p.chiTiet.length - 3} sách khác` : '');
            return `
                <tr class="${daHuy ? 'dong-da-huy' : ''}">
                    <td class="text-nowrap">
                        <strong>${e(p.maPhieuNhap)}</strong>
                        ${daHuy ? '<span class="nhan nhan--do">Đã hủy</span>' : '<span class="nhan nhan--den">Đã nhập</span>'}
                        <div class="dong-phu">${e(ngayGio(p.ngayNhap))} · ${e(p.nguoiLap)}</div>
                    </td>
                    <td>
                        <div class="ten-chinh">${e(p.nhaCungCap)}</div>
                        ${p.ghiChu ? `<div class="dong-phu">${e(p.ghiChu)}</div>` : ''}
                        ${daHuy ? `<div class="dong-phu">Hủy: ${e(p.lyDoHuy || '')} (${e(p.nguoiHuy || '')}, ${e(ngayGio(p.ngayHuy))})</div>` : ''}
                    </td>
                    <td><span class="dong-phu">${p.soDauSach} đầu sách:</span> ${sach}</td>
                    <td class="text-end">${p.tongSoLuong.toLocaleString('vi-VN')}</td>
                    <td class="text-end text-nowrap">${tien(p.tongTien)}</td>
                    <td class="cot-hanh-dong">
                        <a class="btn btn-sm btn-outline-secondary" href="/BaoCao/PhieuNhap/${encodeURIComponent(p.maPhieuNhap)}" target="_blank" rel="noopener">In</a>
                        ${daHuy ? '' : `<button type="button" class="btn btn-sm btn-outline-danger" data-huy="${e(p.maPhieuNhap)}">Hủy</button>`}
                    </td>
                </tr>`;
        }).join('');
    }

    // ---------- Lập phiếu ----------
    function luaChonSach(maChon) {
        return '<option value="">Chọn sách...</option>' + duLieu.sach.map(s =>
            `<option value="${e(s.maSach)}" ${s.maSach === maChon ? 'selected' : ''}>${e(s.tenSach)} (${e(s.maSach)}, còn ${s.soLuongTon})</option>`
        ).join('');
    }

    function themDong() {
        const tr = document.createElement('tr');
        tr.innerHTML = `
            <td>
                <select class="form-select form-select-sm" data-truong="maSach" aria-label="Sách">${luaChonSach('')}</select>
                <div class="dong-phu" data-goi-y></div>
            </td>
            <td><input type="number" class="form-control form-control-sm" data-truong="soLuong" min="1" max="10000" step="1" value="1" placeholder="SL" aria-label="Số lượng"></td>
            <td><input type="number" class="form-control form-control-sm" data-truong="giaNhap" min="1" step="1000" placeholder="Giá nhập" aria-label="Giá nhập"></td>
            <td class="text-end text-nowrap" data-thanh-tien>0 ₫</td>
            <td><button type="button" class="btn btn-sm btn-outline-danger" data-bo-dong aria-label="Bỏ dòng">×</button></td>`;
        thanDong.appendChild(tr);
        capNhatTong();
        return tr;
    }

    function docDong() {
        return [...thanDong.rows].map(tr => ({
            maSach: tr.querySelector('[data-truong="maSach"]').value,
            soLuong: Number(tr.querySelector('[data-truong="soLuong"]').value || 0),
            giaNhap: Number(tr.querySelector('[data-truong="giaNhap"]').value || 0)
        }));
    }

    function capNhatTong() {
        const dong = docDong();
        let tong = 0;
        let soCuon = 0;
        const daChon = new Map();
        [...thanDong.rows].forEach((tr, i) => {
            const d = dong[i];
            tr.querySelector('[data-thanh-tien]').textContent = tien(d.soLuong * d.giaNhap);
            tong += d.soLuong * d.giaNhap;
            soCuon += d.soLuong;
            if (d.maSach) {
                daChon.set(d.maSach, (daChon.get(d.maSach) || 0) + 1);
            }
        });
        // Đánh dấu sách bị chọn ở hai dòng (máy chủ cũng chặn)
        [...thanDong.rows].forEach((tr, i) => {
            tr.querySelector('[data-truong="maSach"]').classList.toggle('is-invalid', daChon.get(dong[i].maSach) > 1);
        });
        const soDong = dong.filter(d => d.maSach).length;
        o('tomTatPhieu').textContent = `${soDong} đầu sách · ${soCuon.toLocaleString('vi-VN')} cuốn · tổng`;
        o('tongPhieu').textContent = tien(tong);
        thanDong.querySelectorAll('[data-bo-dong]').forEach(n => { n.disabled = thanDong.rows.length === 1; });
    }

    thanDong.addEventListener('input', capNhatTong);
    thanDong.addEventListener('change', (su) => {
        const chon = su.target.closest('[data-truong="maSach"]');
        if (!chon) {
            return;
        }
        // Chọn sách: điền sẵn giá nhập lần trước (nếu có), hiện giá bán và tồn kho để so
        const tr = chon.closest('tr');
        const s = duLieu.sach.find(x => x.maSach === chon.value);
        const oGia = tr.querySelector('[data-truong="giaNhap"]');
        tr.querySelector('[data-goi-y]').textContent = s
            ? `Giá bán ${tien(s.giaBan)} · tồn ${s.soLuongTon}${s.giaNhapGanNhat ? ` · lần trước nhập ${tien(s.giaNhapGanNhat)}` : ''}`
            : '';
        if (s && s.giaNhapGanNhat && !oGia.value) {
            oGia.value = s.giaNhapGanNhat;
        }
        capNhatTong();
    });
    thanDong.addEventListener('click', (su) => {
        const nut = su.target.closest('[data-bo-dong]');
        if (nut && thanDong.rows.length > 1) {
            nut.closest('tr').remove();
            capNhatTong();
        }
    });
    o('nutThemDong').addEventListener('click', () => themDong().querySelector('select').focus());

    o('nutLap').addEventListener('click', () => {
        if (!duLieu) {
            return;
        }
        formPhieu.reset();
        thanDong.innerHTML = '';
        themDong();
        anLoi(loiPhieu);
        modalPhieu.show();
    });
    o('modalPhieuNhap').addEventListener('shown.bs.modal', () => o('nhaCungCap').focus());

    formPhieu.addEventListener('submit', async (su) => {
        su.preventDefault();
        anLoi(loiPhieu);
        o('nutLuu').disabled = true;
        try {
            const phieu = await api('/api/phieunhap', {
                method: 'POST',
                body: { nhaCungCap: o('nhaCungCap').value, ghiChu: o('ghiChuPhieu').value, chiTiet: docDong() }
            });
            modalPhieu.hide();
            thongBao(`Đã lập phiếu ${phieu.maPhieuNhap}, kho cộng thêm ${phieu.tongSoLuong} cuốn`);
            await taiDanhSach();
        } catch (loi) {
            hienLoi(loiPhieu, loi);
            loiPhieu.scrollIntoView({ block: 'nearest' });
        } finally {
            o('nutLuu').disabled = false;
        }
    });

    // ---------- Hủy phiếu ----------
    bang.addEventListener('click', (su) => {
        const nut = su.target.closest('[data-huy]');
        if (!nut) {
            return;
        }
        const p = duLieu.duLieu.find(x => x.maPhieuNhap === nut.dataset.huy);
        maDangHuy = p.maPhieuNhap;
        o('tieuDeHuy').textContent = `Hủy phiếu ${p.maPhieuNhap}`;
        o('moTaHuy').textContent = `Tồn kho sẽ bị trừ lại ${p.tongSoLuong} cuốn (${p.soDauSach} đầu sách) đã nhập từ ${p.nhaCungCap}. Phiếu vẫn được giữ, đánh dấu đã hủy.`;
        formHuy.reset();
        anLoi(loiHuy);
        modalHuy.show();
    });
    o('modalHuy').addEventListener('shown.bs.modal', () => o('lyDoHuy').focus());

    formHuy.addEventListener('submit', async (su) => {
        su.preventDefault();
        anLoi(loiHuy);
        o('nutXacNhanHuy').disabled = true;
        try {
            await api(`/api/phieunhap/${encodeURIComponent(maDangHuy)}/huy`, { method: 'POST', body: { lyDo: o('lyDoHuy').value } });
            modalHuy.hide();
            thongBao(`Đã hủy phiếu ${maDangHuy}, kho đã trừ lại`);
            await taiDanhSach();
        } catch (loi) {
            hienLoi(loiHuy, loi);     // vd 409: sách đã bán bớt, kho không đủ để trừ
        } finally {
            o('nutXacNhanHuy').disabled = false;
        }
    });

    o('timPhieu').addEventListener('input', () => {
        clearTimeout(henTim);
        henTim = setTimeout(taiDanhSach, 300);
    });

    taiDanhSach();
})();
