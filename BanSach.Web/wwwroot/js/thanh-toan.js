// Trang đặt hàng: điền sẵn từ GET /api/taikhoan/hoso, gửi POST /api/donhang (giỏ lấy từ session ở server).
// Mã khuyến mãi: thử bằng GET /api/khuyenmai/ap-dung/{ma}; phí giao lấy bảng từ GET /api/phigiaohang.
// Khách chọn tỉnh, thành; khu vực giao suy ra từ tỉnh (chỉ hỏi thêm khi tỉnh thuộc nhiều khu vực đang nhận đơn).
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
    let bangPhi = null;     // { mienPhiTu, tinhThanh: [...], khuVuc: [{ ..., phamVi: [maTinh] }] }
    let maKhuVucChon = '';  // chỉ dùng khi tỉnh có nhiều khu vực
    const oTinh = document.getElementById('tinhThanh');
    const oDiaChi = document.getElementById('diaChiGiao');
    const khungKhuVuc = document.getElementById('khungKhuVuc');
    const KHOA_TINH = 'gacsach.tinhGiao';          // nhớ lựa chọn lần trước trên máy này
    const KHOA_KHU_VUC = 'gacsach.khuVucGiao';
    const doc = (k) => { try { return localStorage.getItem(k) || ''; } catch { return ''; } };
    const ghi = (k, v) => { try { localStorage.setItem(k, v); } catch { /* trình duyệt chặn lưu trữ */ } };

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

    // ----- Tỉnh, thành và khu vực -----
    // Giống PhiGiaoHangBLL.ChuanTen ở server: "TP. Hồ Chí Minh" -> "ho chi minh"
    function chuanTen(chuoi) {
        return (chuoi || '').normalize('NFD').replace(/[\u0300-\u036f]/g, '').replace(/đ/g, 'd').replace(/Đ/g, 'D')
            .toLowerCase().replace(/[^a-z0-9]+/g, ' ').trim().replace(/^(tp|thanh pho|tinh) /, '');
    }

    // Tỉnh ghi ở phần sau dấu phẩy cuối của địa chỉ (nếu có)
    function tinhTrongDiaChi(diaChi) {
        if (!bangPhi) {
            return null;
        }
        const phanCuoi = ` ${chuanTen(diaChi.split(',').pop())} `;
        return bangPhi.tinhThanh
            .map(t => ({ t, ten: chuanTen(t.tenTinh) }))
            .filter(x => x.ten && phanCuoi.includes(` ${x.ten} `))
            .sort((a, b) => b.ten.length - a.ten.length)
            .map(x => x.t)[0] || null;
    }

    const tinhDangChon = () => bangPhi ? bangPhi.tinhThanh.find(t => t.maTinh === oTinh.value) : null;
    const khuVucCuaTinh = (maTinh) => bangPhi ? bangPhi.khuVuc.filter(kv => kv.phamVi.includes(maTinh)) : [];

    function khuVucDangChon() {
        const ds = khuVucCuaTinh(oTinh.value);
        return ds.length === 1 ? ds[0] : ds.find(kv => kv.maKhuVuc === maKhuVucChon) || null;
    }

    // Địa chỉ ghi một tỉnh khác tỉnh đang chọn: báo ngay (server cũng chặn)
    function kiemTraDiaChi() {
        const ghiTinh = tinhTrongDiaChi(oDiaChi.value);
        const tinh = tinhDangChon();
        const lech = ghiTinh && tinh && ghiTinh.maTinh !== tinh.maTinh;
        oDiaChi.classList.toggle('is-invalid', !!lech);
        document.getElementById('loiDiaChi').textContent = lech
            ? `Địa chỉ ghi ${ghiTinh.tenTinh} nhưng tỉnh, thành đang chọn là ${tinh.tenTinh}.`
            : '';
        return !lech;
    }

    const moTaPhi = (kv) => kv.phiGiao > 0 ? tien(kv.phiGiao) : 'miễn phí';

    function veKhuVuc() {
        const tinh = tinhDangChon();
        const ds = tinh ? khuVucCuaTinh(tinh.maTinh) : [];
        khungKhuVuc.hidden = !tinh;
        if (!tinh) {
            khungKhuVuc.innerHTML = '';
        } else if (ds.length === 0) {
            khungKhuVuc.innerHTML = `<p class="khu-vuc-loi">Cửa hàng chưa giao tới ${e(tinh.tenTinh)}.</p>`;
        } else if (ds.length === 1) {
            const kv = ds[0];
            khungKhuVuc.innerHTML = `<p class="khu-vuc-tu-dong">Khu vực giao: <strong>${e(kv.tenKhuVuc)}</strong>
                · ${moTaPhi(kv)} · dự kiến ${thoiGianGiao(kv)}</p>`;
        } else {
            if (!ds.some(kv => kv.maKhuVuc === maKhuVucChon)) {
                maKhuVucChon = ds.some(kv => kv.maKhuVuc === doc(KHOA_KHU_VUC)) ? doc(KHOA_KHU_VUC) : '';
            }
            khungKhuVuc.innerHTML = `
                <fieldset>
                    <legend class="form-label">Khu vực trong ${e(tinh.tenTinh)}</legend>
                    ${ds.map(kv => `
                    <label class="lua-chon-kv">
                        <input class="form-check-input" type="radio" name="khuVuc" value="${e(kv.maKhuVuc)}" ${kv.maKhuVuc === maKhuVucChon ? 'checked' : ''} required>
                        <span class="lua-chon-kv__noi-dung">
                            <span class="lua-chon-kv__ten">${e(kv.tenKhuVuc)}</span>
                            ${kv.moTa ? `<span class="lua-chon-kv__mo-ta">${e(kv.moTa)}</span>` : ''}
                            <span class="lua-chon-kv__mo-ta">Dự kiến ${thoiGianGiao(kv)}</span>
                        </span>
                        <span class="lua-chon-kv__phi">${moTaPhi(kv)}</span>
                    </label>`).join('')}
                </fieldset>`;
        }
        veTien();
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
        document.getElementById('phiGiao').textContent = !kv
            ? (tinhDangChon() && khuVucCuaTinh(oTinh.value).length > 1 ? 'Chọn khu vực' : 'Chọn tỉnh, thành')
            : (phi > 0 ? tien(phi) : 'Miễn phí');
        document.getElementById('tongThanhToan').textContent = tien(tienHang + phi);

        const goiY = document.getElementById('goiYMienPhi');
        goiY.hidden = mienPhiTu == null || tamTinh === 0;
        if (!goiY.hidden) {
            goiY.textContent = duMienPhi
                ? `Đơn từ ${tien(mienPhiTu)} được miễn phí giao hàng.`
                : `Mua thêm ${tien(mienPhiTu - tienHang)} để được miễn phí giao hàng.`;
        }
    }

    async function taiBangPhi() {
        try {
            bangPhi = await api('/api/phigiaohang');
            oTinh.innerHTML = '<option value="">Chọn tỉnh, thành phố</option>' + bangPhi.tinhThanh.map(t =>
                `<option value="${e(t.maTinh)}">${e(t.tenTinh)}</option>`).join('');
            const daChon = doc(KHOA_TINH);
            if (bangPhi.tinhThanh.some(t => t.maTinh === daChon)) {
                oTinh.value = daChon;
            }
        } catch (loi) {
            oTinh.innerHTML = '<option value="">Không tải được danh sách tỉnh, thành</option>';
            thongBao(loi.message, 'danger');
        }
    }

    // Địa chỉ trong hồ sơ ghi đủ tỉnh ("..., TP. Đà Nẵng"): chọn sẵn tỉnh đó và bỏ phần tỉnh khỏi ô địa chỉ
    function tachTinhKhoiDiaChi(diaChi) {
        const tinh = tinhTrongDiaChi(diaChi);
        if (!tinh) {
            return diaChi;
        }
        oTinh.value = tinh.maTinh;
        const cacPhan = diaChi.split(',');
        return cacPhan.length > 1 ? cacPhan.slice(0, -1).join(',').trim() : diaChi;
    }

    oTinh.addEventListener('change', () => {
        ghi(KHOA_TINH, oTinh.value);
        kiemTraDiaChi();
        veKhuVuc();
    });
    oDiaChi.addEventListener('input', () => {
        // Chưa chọn tỉnh mà địa chỉ đã ghi tỉnh: chọn giúp
        const ghiTinh = tinhTrongDiaChi(oDiaChi.value);
        if (ghiTinh && !oTinh.value) {
            oTinh.value = ghiTinh.maTinh;
            veKhuVuc();
        }
        kiemTraDiaChi();
    });
    khungKhuVuc.addEventListener('change', (su) => {
        if (su.target.name === 'khuVuc') {
            maKhuVucChon = su.target.value;
            ghi(KHOA_KHU_VUC, maKhuVucChon);
            veTien();
        }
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
            const [hoSo] = await Promise.all([api('/api/taikhoan/hoso'), taiGio(), taiBangPhi()]);
            document.getElementById('nguoiNhan').value = hoSo.hoTen;
            document.getElementById('soDienThoai').value = hoSo.soDienThoai;
            oDiaChi.value = tachTinhKhoiDiaChi(hoSo.diaChi || '');
        } catch (loi) {
            thongBao(loi.message, 'danger');
        }
        kiemTraDiaChi();
        veKhuVuc();
    }

    form.addEventListener('submit', async (su) => {
        su.preventDefault();
        anLoi(khungLoi);
        if (!kiemTraDiaChi()) {
            oDiaChi.focus();
            return;
        }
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
                    maTinh: oTinh.value,
                    maKhuVuc: khuVucDangChon() ? khuVucDangChon().maKhuVuc : maKhuVucChon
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
})();
