// XML <-> SQL Server (chỉ Admin): GET /api/quantri/sql/trangthai, POST xml-sang-sql, POST sql-sang-xml/kiemtra,
// POST sql-sang-xml/ghide?xacNhan=true, GET banxuat, POST banxuat/{ten}/doichieu, GET doanhthu
(() => {
    'use strict';
    const { api, e, tien, ngayGio, thongBao } = BanSach;

    const khungTrangThai = document.getElementById('trangThaiSql');
    const khungKetQua = document.getElementById('ketQuaSql');
    const bangBanXuat = document.getElementById('bangBanXuat');
    const bangSoDong = document.getElementById('bangSoDong');
    const nutKiemTra = document.getElementById('nutKiemTra');
    const nutDoanhThu = document.getElementById('nutDoanhThu');
    const nutXmlSangSql = document.getElementById('nutXmlSangSql');
    const nutSqlSangXml = document.getElementById('nutSqlSangXml');
    const oXacNhan = document.getElementById('xacNhanGhiDe');

    // Tình trạng SQL lần tải gần nhất: quyết định nút nào bấm được
    const tinhTrang = { ketNoiDuoc: false, daCoBang: false };

    // Nút đọc SQL (kiểm tra, so doanh thu, khởi tạo XML) chỉ mở khi CSDL đã có đủ bảng;
    // "Ghi XML vào SQL" mở khi kết nối được (CSDL chưa có thì nó tự tạo)
    function capNhatNut() {
        nutXmlSangSql.disabled = !tinhTrang.ketNoiDuoc;
        nutKiemTra.disabled = !tinhTrang.daCoBang;
        nutDoanhThu.disabled = !tinhTrang.daCoBang;
        oXacNhan.disabled = !tinhTrang.daCoBang;
        if (!tinhTrang.daCoBang) {
            oXacNhan.checked = false;
        }
        nutSqlSangXml.disabled = !tinhTrang.daCoBang || !oXacNhan.checked;
    }

    const nhan = (chu, lop) => `<span class="nhan nhan--${lop}">${e(chu)}</span>`;
    const so = (n) => Number(n || 0).toLocaleString('vi-VN');

    // ===== Tình trạng kết nối + số dòng từng bảng =====
    function veTrangThai(tt) {
        let moTa;
        if (!tt.ketNoiDuoc) {
            moTa = `${nhan('Chưa kết nối', 'do')} <span class="small">${e(tt.loiKetNoi)}</span>`;
        } else if (!tt.daCoCoSoDuLieu) {
            moTa = `${nhan('Đã kết nối', 'cham')} <span class="small">Chưa có CSDL ${e(tt.coSoDuLieu)}. Bấm "Ghi XML vào SQL" ở phần Thao tác ghi đè bên dưới để tạo CSDL và nạp dữ liệu trước.</span>`;
        } else if (!tt.daCoBang) {
            moTa = `${nhan('Đã kết nối', 'cham')} <span class="small">CSDL chưa đủ bảng, bấm "Ghi XML vào SQL" để tạo.</span>`;
        } else {
            moTa = nhan('Đã kết nối', 'cham');
        }
        khungTrangThai.innerHTML = `
            <span>Máy chủ <strong>${e(tt.mayChu)}</strong></span>
            <span>CSDL <strong>${e(tt.coSoDuLieu)}</strong></span>
            <span>${moTa}</span>`;
        veSoDong(tt.bang);
        tinhTrang.ketNoiDuoc = tt.ketNoiDuoc;
        tinhTrang.daCoBang = tt.ketNoiDuoc && tt.daCoBang;
        capNhatNut();
    }

    function veSoDong(dsBang) {
        bangSoDong.innerHTML = dsBang.map(b => {
            const coSql = b.soDongSql !== null && b.soDongSql !== undefined;
            const ketQua = !coSql ? '' : b.soDongSql === b.soDongXml ? nhan('Khớp', 'cham') : nhan('Lệch', 'do');
            return `
                <tr>
                    <td><span class="ten-chinh">${e(b.tenBang)}</span></td>
                    <td class="dong-phu">${e(b.tenFile)} <code class="ma-xpath">${e(b.nguonXml)}</code></td>
                    <td class="text-end">${so(b.soDongXml)}</td>
                    <td class="text-end">${coSql ? so(b.soDongSql) : '<span class="text-muted">—</span>'}</td>
                    <td>${ketQua}</td>
                </tr>`;
        }).join('');
    }

    async function taiTrangThai() {
        try {
            veTrangThai(await api('/api/quantri/sql/trangthai'));
        } catch (loi) {
            khungTrangThai.innerHTML = `<span class="text-danger">${e(loi.message)}</span>`;
            tinhTrang.ketNoiDuoc = true;    // không đọc được tình trạng: vẫn cho thử "Ghi XML vào SQL"
            capNhatNut();
        }
    }

    // ===== Danh sách bản xuất =====
    async function taiBanXuat() {
        try {
            const ds = await api('/api/quantri/sql/banxuat');
            bangBanXuat.innerHTML = ds.length === 0
                ? '<tr><td colspan="4" class="text-muted">Chưa có bản xuất nào. Bấm "SQL → XML (kiểm tra)" để tạo.</td></tr>'
                : ds.map(b => `
                    <tr>
                        <td><span class="ten-chinh">KiemTra/${e(b.ten)}</span></td>
                        <td class="text-nowrap small">${e(ngayGio(b.thoiDiem))}</td>
                        <td class="text-end">${b.soFile}</td>
                        <td class="cot-hanh-dong"><button type="button" class="btn btn-sm btn-outline-secondary" data-doi-chieu="${e(b.ten)}">Đối chiếu</button></td>
                    </tr>`).join('');
        } catch (loi) {
            bangBanXuat.innerHTML = `<tr><td colspan="4" class="text-danger">${e(loi.message)}</td></tr>`;
        }
    }

    // ===== Vẽ kết quả =====
    function hienKetQua(html) {
        khungKetQua.innerHTML = html;
        khungKetQua.classList.remove('d-none');
        khungKetQua.scrollIntoView({ behavior: 'smooth', block: 'nearest' });
    }

    function hienLoiKetQua(loi) {
        const chiTiet = (loi.chiTiet || []).map(c => `<li>${e(c)}</li>`).join('');
        hienKetQua(`<div class="alert alert-danger mb-0"><strong>${e(loi.message)}</strong>${chiTiet ? `<ul class="mb-0 mt-1">${chiTiet}</ul>` : ''}</div>`);
    }

    function veDoiChieu(kq) {
        const dong = kq.file.map(f => {
            const ketQua = f.khop ? nhan('Khớp', 'cham') : nhan('Lệch', 'do');
            const xsd = f.hopLeXsd ? nhan('Hợp lệ', 'cham') : nhan(`${f.loiXsd.length} lỗi`, 'do');
            const viDu = [...f.loiXsd.map(l => `XSD: ${l}`), ...f.viDu];
            return `
                <tr>
                    <td><span class="ten-chinh">${e(f.tenFile)}</span>
                        ${viDu.length ? `<ul class="ds-lech">${viDu.map(v => `<li>${e(v)}</li>`).join('')}</ul>` : ''}</td>
                    <td class="text-end">${f.soBanGhiXml}</td>
                    <td class="text-end">${f.soBanGhiSql}</td>
                    <td class="text-end">${f.chiCoTrongXml || ''}</td>
                    <td class="text-end">${f.chiCoTrongSql || ''}</td>
                    <td class="text-end">${f.khacNhau || ''}</td>
                    <td>${xsd}</td>
                    <td>${ketQua}</td>
                </tr>`;
        }).join('');
        const soLech = kq.file.filter(f => !f.khop).length;
        hienKetQua(`
            <p class="ket-qua-sql__tieu-de">Đối chiếu ${e(kq.thuMuc)} với XML đang chạy:
                ${kq.khop ? nhan('Khớp toàn bộ', 'cham') : nhan(`Lệch ${soLech} file`, 'do')}</p>
            <div class="table-responsive">
                <table class="table table-sm bang-quan-tri mb-0">
                    <thead>
                        <tr>
                            <th>File</th>
                            <th class="text-end">Bản ghi XML</th>
                            <th class="text-end">Bản ghi SQL</th>
                            <th class="text-end">Chỉ có ở XML</th>
                            <th class="text-end">Chỉ có ở SQL</th>
                            <th class="text-end">Khác nhau</th>
                            <th>XSD</th>
                            <th></th>
                        </tr>
                    </thead>
                    <tbody>${dong}</tbody>
                </table>
            </div>`);
    }

    function veDoanhThu(kq) {
        const o = (d, truong) => d ? tien(d[truong]) : '<span class="text-muted">—</span>';
        const dong = kq.thang.map(t => `
            <tr>
                <td><span class="ten-chinh">${e(t.thang)}</span></td>
                <td class="text-end">${t.xml ? t.xml.soDon : '—'} / ${t.sql ? t.sql.soDon : '—'}</td>
                <td class="text-end">${t.xml ? t.xml.soCuon : '—'} / ${t.sql ? t.sql.soCuon : '—'}</td>
                <td class="text-end text-nowrap">${o(t.xml, 'doanhThu')}</td>
                <td class="text-end text-nowrap">${o(t.sql, 'doanhThu')}</td>
                <td>${t.khop ? nhan('Khớp', 'cham') : nhan('Lệch', 'do')}</td>
            </tr>`).join('');
        hienKetQua(`
            <p class="ket-qua-sql__tieu-de">Doanh thu đơn hoàn thành: DonHang.xml so với view ${e(kq.tenView)}:
                ${kq.khop ? nhan('Khớp', 'cham') : nhan('Lệch', 'do')}</p>
            <div class="table-responsive">
                <table class="table table-sm bang-quan-tri mb-0">
                    <thead>
                        <tr>
                            <th>Tháng</th>
                            <th class="text-end">Số đơn (XML / SQL)</th>
                            <th class="text-end">Số cuốn (XML / SQL)</th>
                            <th class="text-end">Doanh thu từ XML</th>
                            <th class="text-end">Doanh thu từ SQL</th>
                            <th></th>
                        </tr>
                    </thead>
                    <tbody>${dong || '<tr><td colspan="6" class="text-muted">Chưa có đơn hoàn thành</td></tr>'}</tbody>
                    <tfoot>
                        <tr>
                            <th colspan="3">Tổng</th>
                            <th class="text-end text-nowrap">${tien(kq.tongXml)}</th>
                            <th class="text-end text-nowrap">${tien(kq.tongSql)}</th>
                            <th></th>
                        </tr>
                    </tfoot>
                </table>
            </div>`);
    }

    function veKetQuaChuyen(kq) {
        const tieuDe = kq.huong === 'XmlSangSql'
            ? `Đã ghi XML vào SQL Server: ${so(kq.tongSoDong)} dòng`
            : `Đã khởi tạo XML từ SQL Server: ${kq.fileDaGhi.length} file, ${so(kq.tongSoDong)} bản ghi`;
        const saoLuu = kq.thuMucSaoLuu ? `<p class="small mb-0 mt-2">XML cũ sao lưu tại <code>App_Data/${e(kq.thuMucSaoLuu)}</code></p>` : '';
        hienKetQua(`
            <p class="ket-qua-sql__tieu-de">${e(tieuDe)} ${nhan(`${so(kq.thoiGianMs)} ms`, 'cham')}</p>
            <p class="small mb-0">Số dòng từng bảng xem ở bảng cuối trang.</p>
            ${saoLuu}`);
    }

    // ===== Nút bấm =====
    // Khóa mọi nút khi một thao tác đang chạy, xong thì mở lại
    async function chay(nut, chuDangChay, viec) {
        const tatCa = [nutKiemTra, nutDoanhThu, nutXmlSangSql, nutSqlSangXml];
        const chuCu = nut.textContent;
        tatCa.forEach(n => { n.disabled = true; });
        nut.textContent = chuDangChay;
        try {
            await viec();
        } catch (loi) {
            hienLoiKetQua(loi);
        } finally {
            nut.textContent = chuCu;
            capNhatNut();
        }
    }

    nutKiemTra.addEventListener('click', () => chay(nutKiemTra, 'Đang xuất...', async () => {
        const kq = await api('/api/quantri/sql/sql-sang-xml/kiemtra', { method: 'POST' });
        veDoiChieu(kq);
        await taiBanXuat();
    }));

    nutDoanhThu.addEventListener('click', () => chay(nutDoanhThu, 'Đang so...', async () => {
        veDoanhThu(await api('/api/quantri/sql/doanhthu'));
    }));

    nutXmlSangSql.addEventListener('click', () => {
        if (!confirm('Xóa toàn bộ 16 bảng trong SQL Server rồi nạp lại từ XML?')) {
            return;
        }
        chay(nutXmlSangSql, 'Đang ghi...', async () => {
            const kq = await api('/api/quantri/sql/xml-sang-sql', { method: 'POST' });
            veKetQuaChuyen(kq);
            veSoDong(kq.bang);
            thongBao('Đã ghi XML vào SQL Server');
            await taiTrangThai();
        });
    });

    oXacNhan.addEventListener('change', capNhatNut);

    nutSqlSangXml.addEventListener('click', () => {
        if (!oXacNhan.checked || !confirm('Thay toàn bộ XML đang chạy bằng dữ liệu SQL Server? XML cũ được sao lưu trước.')) {
            return;
        }
        chay(nutSqlSangXml, 'Đang ghi...', async () => {
            const kq = await api('/api/quantri/sql/sql-sang-xml/ghide?xacNhan=true', { method: 'POST' });
            veKetQuaChuyen(kq);
            veSoDong(kq.bang);
            oXacNhan.checked = false;
            thongBao('Đã khởi tạo XML từ SQL Server');
            await taiTrangThai();
        });
    });

    bangBanXuat.addEventListener('click', (su) => {
        const nut = su.target.closest('[data-doi-chieu]');
        if (!nut) {
            return;
        }
        nut.disabled = true;
        api(`/api/quantri/sql/banxuat/${encodeURIComponent(nut.dataset.doiChieu)}/doichieu`, { method: 'POST' })
            .then(veDoiChieu)
            .catch(hienLoiKetQua)
            .finally(() => { nut.disabled = false; });
    });

    taiTrangThai();
    taiBanXuat();
})();
