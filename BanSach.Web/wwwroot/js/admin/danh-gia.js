// Quản lý đánh giá: GET /api/danhgia, PUT /api/danhgia/{ma}/trangthai, DELETE /api/danhgia/{ma}
(() => {
    'use strict';
    const { api, e, sao, thongBao, phanTrang, doiGoXong, duongDanSach } = BanSach;

    const bang = document.getElementById('bangDanhGia');
    const locTuKhoa = document.getElementById('locTuKhoa');
    const locTrangThai = document.getElementById('locTrangThai');
    const locSoSao = document.getElementById('locSoSao');
    let trangHienTai = 1;

    async function taiDanhSach(trang = 1) {
        trangHienTai = trang;
        const thamSo = new URLSearchParams({ trang, kichThuoc: 15 });
        if (locTuKhoa.value.trim()) {
            thamSo.set('tuKhoa', locTuKhoa.value.trim());
        }
        if (locTrangThai.value) {
            thamSo.set('trangThai', locTrangThai.value);
        }
        if (locSoSao.value) {
            thamSo.set('soSao', locSoSao.value);
        }

        try {
            const ketQua = await api('/api/danhgia?' + thamSo);
            document.getElementById('tongSoDanhGia').textContent = `${ketQua.tongSo} đánh giá`;
            phanTrang(document.getElementById('phanTrangDanhGia'), ketQua, taiDanhSach);

            if (ketQua.duLieu.length === 0) {
                bang.innerHTML = '<tr><td colspan="4" class="text-muted">Không có đánh giá nào</td></tr>';
                return;
            }
            bang.innerHTML = ketQua.duLieu.map(dg => {
                const an = dg.trangThai === 'An';
                return `<tr class="${an ? 'dong-danh-gia-an' : ''}">
                    <td class="cot-sach-danh-gia">
                        <a class="ten-chinh" href="${duongDanSach(dg.maSach)}#danhGia" target="_blank" rel="noopener">${e(dg.tenSach || dg.maSach)}</a>
                        <div class="dong-phu"><span class="ma">${e(dg.maSach)}</span> <span class="ma">${e(dg.maDanhGia)}</span></div>
                    </td>
                    <td class="text-nowrap">
                        <div class="ten-chinh">${e(dg.tenNguoiViet)}</div>
                        <div class="dong-phu">${e(dg.maKhachHang || '')} · ${new Date(dg.ngayViet).toLocaleDateString('vi-VN')}${dg.ngaySua ? ' · đã sửa' : ''}</div>
                    </td>
                    <td class="cot-noi-dung-danh-gia">
                        ${sao(dg.soSao)}
                        ${an ? '<span class="nhan nhan--vang ms-1">Đã ẩn</span>' : ''}
                        <div class="dong-phu mt-1">${dg.noiDung ? e(dg.noiDung) : '<em>Chỉ chấm sao, không có nhận xét</em>'}</div>
                    </td>
                    <td class="text-end text-nowrap">
                        <button type="button" class="btn btn-outline-secondary btn-sm" data-doi="${e(dg.maDanhGia)}" data-trang-thai="${an ? 'Hien' : 'An'}">${an ? 'Hiện lại' : 'Ẩn'}</button>
                        <button type="button" class="btn btn-outline-danger btn-sm" data-xoa="${e(dg.maDanhGia)}">Xóa</button>
                    </td>
                </tr>`;
            }).join('');
        } catch (loi) {
            bang.innerHTML = `<tr><td colspan="4" class="text-danger">${e(loi.message)}</td></tr>`;
        }
    }

    bang.addEventListener('click', async (su) => {
        const nutDoi = su.target.closest('[data-doi]');
        const nutXoa = su.target.closest('[data-xoa]');
        try {
            if (nutDoi) {
                nutDoi.disabled = true;
                await api(`/api/danhgia/${encodeURIComponent(nutDoi.dataset.doi)}/trangthai`,
                    { method: 'PUT', body: { trangThai: nutDoi.dataset.trangThai } });
                thongBao(nutDoi.dataset.trangThai === 'An' ? 'Đã ẩn đánh giá' : 'Đã hiện lại đánh giá');
                await taiDanhSach(trangHienTai);
            } else if (nutXoa) {
                if (!confirm(`Xóa hẳn đánh giá ${nutXoa.dataset.xoa}? Không khôi phục được (muốn giữ lại thì bấm Ẩn).`)) {
                    return;
                }
                await api(`/api/danhgia/${encodeURIComponent(nutXoa.dataset.xoa)}`, { method: 'DELETE' });
                thongBao('Đã xóa đánh giá');
                await taiDanhSach(trangHienTai);
            }
        } catch (loi) {
            thongBao(loi.message, 'danger');
            if (nutDoi) {
                nutDoi.disabled = false;
            }
        }
    });

    locTuKhoa.addEventListener('input', doiGoXong(() => taiDanhSach(1)));
    locTrangThai.addEventListener('change', () => taiDanhSach(1));
    locSoSao.addEventListener('change', () => taiDanhSach(1));

    taiDanhSach(1);
})();
