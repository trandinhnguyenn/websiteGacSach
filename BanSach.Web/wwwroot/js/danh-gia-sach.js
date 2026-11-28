// Phần đánh giá ở trang chi tiết sách:
// GET /api/danhgia/sach/{ma} (xem), PUT /api/danhgia/sach/{ma} (viết / sửa), DELETE /api/danhgia/sach/{ma} (xóa của mình)
(() => {
    'use strict';
    const { api, e, ngayGio, sao, diemDanhGia, thongBao, hienLoi, anLoi, phanTrang } = BanSach;

    const ma = document.getElementById('trangChiTiet').dataset.ma;
    const khung = document.getElementById('danhGia');
    const khungViet = document.getElementById('khungVietDanhGia');
    const ds = document.getElementById('dsDanhGia');
    const NOI_DUNG_TOI_DA = 1000;
    const NHAN_SAO = ['', 'Không thích', 'Tạm được', 'Bình thường', 'Hay', 'Rất hay'];

    let duLieu = null;
    let locSao = null;
    let dangSua = false;

    const ngay = (chuoi) => new Date(chuoi).toLocaleDateString('vi-VN');

    async function tai(trang = 1) {
        const thamSo = new URLSearchParams({ trang, kichThuoc: 5 });
        if (locSao) {
            thamSo.set('soSao', locSao);
        }
        try {
            duLieu = await api(`/api/danhgia/sach/${encodeURIComponent(ma)}?${thamSo}`, { boQua401: true });
        } catch (loi) {
            if (loi.maTrangThai !== 404) {
                thongBao(loi.message, 'danger');
            }
            return;
        }
        veTong(duLieu.tomTat);
        veViet();
        veDanhSach(duLieu.danhSach);
        khung.classList.remove('d-none');
    }

    // Điểm trung bình, số đánh giá, thanh tỉ lệ từng mức sao (bấm để lọc) + dòng tóm tắt cạnh giá sách
    function veTong(t) {
        const tomTatTren = document.getElementById('tomTatDanhGia');
        if (t.soDanhGia === 0) {
            document.getElementById('tongDanhGia').innerHTML =
                '<p class="danh-gia__chua-co">Sách này chưa có đánh giá nào.</p>';
            document.getElementById('locSaoDanhGia').innerHTML = '';
            tomTatTren.hidden = true;
            return;
        }

        tomTatTren.innerHTML = `${sao(t.diemTrungBinh)}<span>${diemDanhGia(t.diemTrungBinh)} · ${t.soDanhGia} đánh giá</span>`;
        tomTatTren.hidden = false;

        const thanh = [5, 4, 3, 2, 1].map(muc => {
            const so = t.phanBo[muc - 1];
            const phanTram = Math.round(so / t.soDanhGia * 100);
            return `<li>
                <span class="danh-gia__muc">${muc} ★</span>
                <span class="danh-gia__thanh"><span style="width:${phanTram}%"></span></span>
                <span class="danh-gia__so">${so}</span>
            </li>`;
        }).join('');

        document.getElementById('tongDanhGia').innerHTML = `
            <p class="danh-gia__diem">${diemDanhGia(t.diemTrungBinh)}<small>/5</small></p>
            ${sao(t.diemTrungBinh, 'hang-sao--lon')}
            <p class="danh-gia__dem">${t.soDanhGia} đánh giá</p>
            <ol class="danh-gia__phan-bo">${thanh}</ol>`;

        const nut = (gia, nhan) =>
            `<button type="button" class="chip ${String(locSao ?? '') === gia ? 'dang-chon' : ''}" data-loc-sao="${gia}"
                aria-pressed="${String(locSao ?? '') === gia}">${nhan}</button>`;
        document.getElementById('locSaoDanhGia').innerHTML = nut('', 'Tất cả')
            + [5, 4, 3, 2, 1].filter(m => t.phanBo[m - 1] > 0).map(m => nut(String(m), `${m} ★`)).join('');
    }

    function veDanhSach(trangKq) {
        if (trangKq.tongSo === 0) {
            ds.innerHTML = duLieu.tomTat.soDanhGia === 0
                ? ''
                : '<li class="danh-gia__chua-co">Không có đánh giá nào ở mức sao này.</li>';
            phanTrang(document.getElementById('phanTrangDanhGia'), null, tai);
            return;
        }
        ds.innerHTML = trangKq.duLieu.map(dg => `
            <li class="mot-danh-gia">
                <div class="mot-danh-gia__dau">
                    ${sao(dg.soSao)}
                    <strong>${e(NHAN_SAO[dg.soSao])}</strong>
                </div>
                ${dg.noiDung ? `<div class="mot-danh-gia__noi-dung">${doanVan(dg.noiDung)}</div>` : ''}
                <p class="mot-danh-gia__chan">
                    ${e(dg.tenNguoiViet)}${dg.cuaToi ? ' (bạn)' : ''}
                    <span class="mot-danh-gia__da-mua">Đã mua hàng</span>
                    <span>${ngay(dg.ngayViet)}${dg.ngaySua ? ' · đã sửa' : ''}</span>
                </p>
            </li>`).join('');
        phanTrang(document.getElementById('phanTrangDanhGia'), trangKq, tai);
    }

    // Lời nhận xét là văn bản thuần: escape rồi tách đoạn theo dòng
    function doanVan(noiDung) {
        return noiDung.split(/\n+/).map(d => d.trim()).filter(Boolean).map(d => `<p>${e(d)}</p>`).join('');
    }

    // Khung bên trái dưới điểm số: form viết / sửa, đánh giá của mình, hoặc lý do chưa viết được
    function veViet() {
        const cuaToi = duLieu.cuaToi;

        if (cuaToi && !dangSua) {
            khungViet.innerHTML = `
                <h3>Đánh giá của bạn</h3>
                ${cuaToi.trangThai === 'An'
                    ? '<p class="danh-gia__an">Đánh giá này đang bị quản trị viên ẩn nên người khác không thấy.</p>'
                    : ''}
                ${sao(cuaToi.soSao)}
                ${cuaToi.noiDung ? `<div class="mot-danh-gia__noi-dung">${doanVan(cuaToi.noiDung)}</div>` : ''}
                <p class="mot-danh-gia__chan"><span>${ngayGio(cuaToi.ngaySua || cuaToi.ngayViet)}</span></p>
                <div class="d-flex gap-2">
                    <button type="button" class="btn btn-outline-secondary btn-sm" data-sua-danh-gia>Sửa</button>
                    <button type="button" class="btn btn-outline-danger btn-sm" data-xoa-danh-gia>Xóa</button>
                </div>`;
            return;
        }

        if (!duLieu.duocViet) {
            const canDangNhap = duLieu.lyDoKhongViet && duLieu.lyDoKhongViet.startsWith('Đăng nhập');
            if (canDangNhap) {
                khungViet.innerHTML = `<p><a href="${e(khungViet.dataset.dangNhap)}">Đăng nhập</a> để viết đánh giá. Chỉ khách đã mua và nhận sách mới viết được.</p>`;
            } else if (BanSach.laQuanTri()) {
                khungViet.innerHTML = '<p>Ẩn hoặc xóa đánh giá ở trang <a href="/Admin/DanhGia">Quản trị › Đánh giá</a>.</p>';
            } else {
                khungViet.innerHTML = `<p class="danh-gia__ly-do">${e(duLieu.lyDoKhongViet || '')}</p>`;
            }
            return;
        }

        const soSao = cuaToi ? cuaToi.soSao : 0;
        khungViet.innerHTML = `
            <h3>${cuaToi ? 'Sửa đánh giá' : 'Viết đánh giá'}</h3>
            <form id="formDanhGia" novalidate>
                <fieldset class="chon-sao">
                    <legend class="form-label">Bạn chấm mấy sao?</legend>
                    <div class="chon-sao__hang">
                        ${[1, 2, 3, 4, 5].map(m => `
                            <input type="radio" class="visually-hidden" name="soSao" id="sao${m}" value="${m}" ${m === soSao ? 'checked' : ''}>
                            <label for="sao${m}" data-muc="${m}" title="${NHAN_SAO[m]}"><span aria-hidden="true">★</span><span class="visually-hidden">${m} sao</span></label>`).join('')}
                        <span class="chon-sao__nhan" id="nhanSao">${soSao ? NHAN_SAO[soSao] : ''}</span>
                    </div>
                </fieldset>
                <label class="form-label" for="noiDungDanhGia">Nhận xét <span class="text-muted">(không bắt buộc)</span></label>
                <textarea class="form-control" id="noiDungDanhGia" rows="4" maxlength="${NOI_DUNG_TOI_DA}"
                    placeholder="Sách có gì hay, có gì chưa ổn?">${e(cuaToi?.noiDung || '')}</textarea>
                <div class="danh-gia__dem-chu" id="demChu"></div>
                <div class="alert alert-danger d-none mt-2" id="loiDanhGia"></div>
                <div class="d-flex gap-2 mt-2">
                    <button type="submit" class="btn btn-primary">${cuaToi ? 'Lưu' : 'Gửi đánh giá'}</button>
                    ${cuaToi ? '<button type="button" class="btn btn-outline-secondary" data-huy-sua>Hủy</button>' : ''}
                </div>
            </form>`;
        ganForm();
    }

    function ganForm() {
        const form = document.getElementById('formDanhGia');
        const nhan = document.getElementById('nhanSao');
        const oNoiDung = document.getElementById('noiDungDanhGia');
        const demChu = document.getElementById('demChu');
        const cacNhan = [...form.querySelectorAll('.chon-sao label')];

        const daChon = () => Number(form.querySelector('input[name="soSao"]:checked')?.value || 0);
        const toSao = (muc) => {
            cacNhan.forEach(l => l.classList.toggle('sang', Number(l.dataset.muc) <= muc));
            nhan.textContent = NHAN_SAO[muc] || '';
        };
        cacNhan.forEach(l => {
            l.addEventListener('mouseenter', () => toSao(Number(l.dataset.muc)));
            l.addEventListener('mouseleave', () => toSao(daChon()));
        });
        form.addEventListener('change', () => toSao(daChon()));
        toSao(daChon());

        const capNhatDem = () => { demChu.textContent = `${oNoiDung.value.length}/${NOI_DUNG_TOI_DA}`; };
        oNoiDung.addEventListener('input', capNhatDem);
        capNhatDem();

        form.addEventListener('submit', async (su) => {
            su.preventDefault();
            const khungLoi = document.getElementById('loiDanhGia');
            anLoi(khungLoi);
            const soSao = daChon();
            if (!soSao) {
                hienLoi(khungLoi, { message: 'Hãy chọn từ 1 đến 5 sao' });
                return;
            }
            const nut = form.querySelector('[type="submit"]');
            nut.disabled = true;
            try {
                const coSan = !!duLieu.cuaToi;
                await api(`/api/danhgia/sach/${encodeURIComponent(ma)}`,
                    { method: 'PUT', body: { soSao, noiDung: oNoiDung.value } });
                dangSua = false;
                thongBao(coSan ? 'Đã lưu đánh giá' : 'Cảm ơn bạn đã đánh giá');
                await tai(1);
            } catch (loi) {
                hienLoi(khungLoi, loi);
                nut.disabled = false;
            }
        });
    }

    khungViet.addEventListener('click', async (su) => {
        if (su.target.closest('[data-sua-danh-gia]')) {
            dangSua = true;
            veViet();
            document.getElementById('noiDungDanhGia')?.focus();
        } else if (su.target.closest('[data-huy-sua]')) {
            dangSua = false;
            veViet();
        } else if (su.target.closest('[data-xoa-danh-gia]')) {
            if (!confirm('Xóa đánh giá của bạn cho sách này?')) {
                return;
            }
            try {
                await api(`/api/danhgia/sach/${encodeURIComponent(ma)}`, { method: 'DELETE' });
                thongBao('Đã xóa đánh giá');
                await tai(1);
            } catch (loi) {
                thongBao(loi.message, 'danger');
            }
        }
    });

    document.getElementById('locSaoDanhGia').addEventListener('click', (su) => {
        const nut = su.target.closest('[data-loc-sao]');
        if (nut) {
            locSao = nut.dataset.locSao ? Number(nut.dataset.locSao) : null;
            tai(1);
        }
    });

    // Mở trang bằng .../S001#danhGia (vd quay lại sau khi đăng nhập): khung đánh giá chỉ hiện sau khi tải xong nên cuộn tới sau
    tai(1).then(() => {
        if (location.hash === '#danhGia' && !khung.classList.contains('d-none')) {
            khung.scrollIntoView();
        }
    });
})();
