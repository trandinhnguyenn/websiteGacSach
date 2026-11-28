<?xml version="1.0" encoding="utf-8"?>
<!--
  Báo cáo nhập - xuất - tồn theo kỳ và lãi gộp ước tính.
  Đầu vào chính: Sach.xml (tồn kho hiện tại). Tham số node-set: $phieuNhap (PhieuNhap.xml), $donHang (DonHang.xml),
  $theLoai (TheLoai.xml). Kỳ báo cáo: $tuNgay, $denNgay dạng số yyyymmdd (C# truyền, mặc định = mọi thời gian).

  Cách tính (mọi biến động kho đều có trong XML nên suy ngược được tồn của ngày bất kỳ):
    - Nhập  = phiếu nhập chưa hủy (phiếu đã hủy thì cộng rồi trừ lại, coi như không có)
    - Xuất  = đơn đã trừ kho: Đã xác nhận, Đang giao, Hoàn thành (đơn chờ xác nhận chưa trừ, đơn hủy đã trả lại kho)
    - Tồn cuối kỳ = tồn hiện tại - nhập sau kỳ + xuất sau kỳ;  Tồn đầu kỳ = tồn cuối kỳ - nhập trong kỳ + xuất trong kỳ
    - Giá vốn = giá nhập bình quân gia quyền của các phiếu nhập tới hết kỳ
    - Lãi gộp = tiền hàng các đơn HOÀN THÀNH trong kỳ - số cuốn bán × giá vốn (chưa trừ mã giảm giá, chưa tính phí giao)

  Kỹ thuật XSLT 1.0:
    - xsl:key dùng trên tài liệu KHÁC (tham số): đổi nút ngữ cảnh bằng <xsl:for-each select="$phieuNhap"> rồi mới gọi key(),
      vì key() chỉ tìm trong tài liệu chứa nút ngữ cảnh
    - Tính nhiều bước bằng exsl:node-set(): bước 1 gom từng dòng nhập / xuất của mỗi sách, bước 2 tính số liệu mỗi sách,
      bước 3 in bảng và sum() trên kết quả bước 2 (XPath 1.0 không sum() được biểu thức tính trên từng dòng)
    - Nhóm Muenchian theo thể loại trên tập nút tạo ra ở bước 2
-->
<xsl:stylesheet version="1.0" xmlns:xsl="http://www.w3.org/1999/XSL/Transform"
                xmlns:exsl="http://exslt.org/common" exclude-result-prefixes="exsl">
  <xsl:output method="html" encoding="utf-8" indent="yes" doctype-system="about:legacy-compat" />
  <xsl:decimal-format name="vn" decimal-separator="," grouping-separator="." />

  <xsl:param name="phieuNhap" />
  <xsl:param name="donHang" />
  <xsl:param name="theLoai" />
  <xsl:param name="tuNgay" select="0" />
  <xsl:param name="denNgay" select="99991231" />
  <xsl:param name="tuNgayChuoi" select="''" />     <!-- yyyy-MM-dd cho ô chọn ngày -->
  <xsl:param name="denNgayChuoi" select="''" />
  <xsl:param name="tenKy" select="'Toàn bộ thời gian'" />
  <xsl:param name="tenWeb" select="'Nhà sách'" />
  <xsl:param name="khauHieu" select="''" />
  <xsl:param name="duongCss" select="'/css/bao-cao.css'" />
  <xsl:param name="ngayLap" select="''" />

  <!-- Dùng với ngữ cảnh trong PhieuNhap.xml / DonHang.xml -->
  <xsl:key name="nhap-theo-sach" match="PhieuNhap[TrangThai = 'DaNhap']/ChiTiet" use="@MaSach" />
  <xsl:key name="xuat-theo-sach" match="DonHang[TrangThai = 'DaXacNhan' or TrangThai = 'DangGiao' or TrangThai = 'HoanThanh']/ChiTiet" use="@MaSach" />
  <!-- Dùng với ngữ cảnh trong kết quả bước 2 -->
  <xsl:key name="dong-theo-the-loai" match="d" use="@tl" />

  <!-- ===== Bước 1: mỗi sách một <s>, bên trong là các dòng nhập <n> và xuất <x> (ngày dạng số yyyymmdd) ===== -->
  <xsl:variable name="buoc1">
    <xsl:for-each select="/DanhSachSach/Sach">
      <xsl:variable name="ma" select="@MaSach" />
      <s ma="{$ma}" tl="{@MaTheLoai}" ten="{TenSach}" ton="{SoLuongTon}">
        <xsl:for-each select="$phieuNhap">
          <xsl:for-each select="key('nhap-theo-sach', $ma)">
            <n sl="{SoLuong}" tien="{SoLuong * GiaNhap}" ngay="{translate(substring(../NgayNhap, 1, 10), '-', '')}" />
          </xsl:for-each>
        </xsl:for-each>
        <xsl:for-each select="$donHang">
          <xsl:for-each select="key('xuat-theo-sach', $ma)">
            <x sl="{SoLuong}" tien="{SoLuong * DonGia}" ngay="{translate(substring(../NgayDat, 1, 10), '-', '')}"
               xong="{number(../TrangThai = 'HoanThanh')}" />
          </xsl:for-each>
        </xsl:for-each>
      </s>
    </xsl:for-each>
  </xsl:variable>

  <!-- ===== Bước 2: số liệu của từng sách trong kỳ ===== -->
  <xsl:variable name="buoc2">
    <xsl:for-each select="exsl:node-set($buoc1)/s">
      <xsl:variable name="nhapKy" select="sum(n[@ngay &gt;= $tuNgay and @ngay &lt;= $denNgay]/@sl)" />
      <xsl:variable name="xuatKy" select="sum(x[@ngay &gt;= $tuNgay and @ngay &lt;= $denNgay]/@sl)" />
      <xsl:variable name="cuoi" select="@ton - sum(n[@ngay &gt; $denNgay]/@sl) + sum(x[@ngay &gt; $denNgay]/@sl)" />
      <xsl:variable name="slVon" select="sum(n[@ngay &lt;= $denNgay]/@sl)" />
      <xsl:variable name="giaVon">
        <xsl:choose>
          <xsl:when test="$slVon &gt; 0"><xsl:value-of select="round(sum(n[@ngay &lt;= $denNgay]/@tien) div $slVon)" /></xsl:when>
          <xsl:otherwise>0</xsl:otherwise>
        </xsl:choose>
      </xsl:variable>
      <xsl:variable name="ban" select="x[@xong = 1 and @ngay &gt;= $tuNgay and @ngay &lt;= $denNgay]" />
      <d ma="{@ma}" tl="{@tl}" ten="{@ten}"
         dau="{$cuoi - $nhapKy + $xuatKy}" nhap="{$nhapKy}" xuat="{$xuatKy}" cuoi="{$cuoi}"
         tienNhap="{sum(n[@ngay &gt;= $tuNgay and @ngay &lt;= $denNgay]/@tien)}"
         coVon="{number($slVon &gt; 0)}" giaVon="{$giaVon}" giaTriCuoi="{$cuoi * $giaVon}"
         slBan="{sum($ban/@sl)}" doanhThu="{sum($ban/@tien)}" lai="{sum($ban/@tien) - sum($ban/@sl) * $giaVon}" />
    </xsl:for-each>
  </xsl:variable>
  <xsl:variable name="dong" select="exsl:node-set($buoc2)/d" />
  <!-- Lãi chỉ tính được cho sách đã có giá vốn (từng nhập qua phiếu) -->
  <xsl:variable name="dongCoLai" select="$dong[@slBan &gt; 0 and @coVon = 1]" />

  <xsl:template match="/">
    <html lang="vi">
      <head>
        <meta name="viewport" content="width=device-width, initial-scale=1" />
        <title>Nhập - xuất - tồn - <xsl:value-of select="$tenWeb" /></title>
        <link rel="stylesheet" href="{$duongCss}" />
      </head>
      <body>
        <div class="thanh-cong-cu khong-in">
          <a href="/Admin/DuLieu">← Quay lại trang Dữ liệu XML</a>
          <form class="chon-ky" method="get" action="/BaoCao/NhapXuatTon">
            <label>Từ <input type="date" name="tu" value="{$tuNgayChuoi}" /></label>
            <label>đến <input type="date" name="den" value="{$denNgayChuoi}" /></label>
            <button type="submit">Xem</button>
            <a href="/BaoCao/NhapXuatTon">Tất cả</a>
          </form>
          <button type="button" class="nut-in" onclick="window.print()">In báo cáo</button>
        </div>

        <main class="to-giay">
          <header class="dau-bao-cao">
            <div>
              <p class="ten-hieu"><xsl:value-of select="$tenWeb" /></p>
              <p class="khau-hieu"><xsl:value-of select="$khauHieu" /></p>
            </div>
            <div class="dau-bao-cao__phai">
              <h1>Nhập - xuất - tồn</h1>
              <p class="phu">Kỳ: <strong><xsl:value-of select="$tenKy" /></strong></p>
              <p class="phu">Lập lúc <xsl:value-of select="$ngayLap" /> · Nguồn: Sach.xml, PhieuNhap.xml, DonHang.xml</p>
            </div>
          </header>

          <section class="so-lieu">
            <div>
              <strong><xsl:value-of select="format-number(sum($dong/@nhap), '#.##0', 'vn')" /></strong>
              <span>Cuốn nhập trong kỳ · <xsl:value-of select="format-number(sum($dong/@tienNhap), '#.##0', 'vn')" /> ₫</span>
            </div>
            <div>
              <strong><xsl:value-of select="format-number(sum($dong/@xuat), '#.##0', 'vn')" /></strong>
              <span>Cuốn xuất bán trong kỳ</span>
            </div>
            <div>
              <strong><xsl:value-of select="format-number(sum($dong/@giaTriCuoi), '#.##0', 'vn')" /> ₫</strong>
              <span>Giá trị tồn cuối kỳ (theo giá vốn)</span>
            </div>
            <div>
              <strong><xsl:value-of select="format-number(sum($dongCoLai/@lai), '#.##0', 'vn')" /> ₫</strong>
              <span>Lãi gộp ước tính (đơn hoàn thành)</span>
            </div>
          </section>

          <h2>Biến động kho <span class="phu">theo thể loại · số cuốn</span></h2>
          <div class="bang-cuon">
            <table class="bang-nxt">
              <thead>
                <tr>
                  <th>Sách</th>
                  <th class="so">Tồn đầu</th>
                  <th class="so">Nhập</th>
                  <th class="so">Xuất</th>
                  <th class="so">Tồn cuối</th>
                  <th class="so">Giá vốn</th>
                  <th class="so">Giá trị tồn cuối</th>
                </tr>
              </thead>
              <!-- Muenchian trên tập <d> của bước 2: dòng đầu tiên của mỗi thể loại -->
              <xsl:for-each select="$dong[generate-id() = generate-id(key('dong-theo-the-loai', @tl)[1])]">
                <xsl:sort select="$theLoai/DanhSachTheLoai/TheLoai[@MaTheLoai = current()/@tl]/TenTheLoai" />
                <xsl:variable name="nhom" select="key('dong-theo-the-loai', @tl)" />
                <xsl:variable name="tl" select="@tl" />
                <tbody>
                  <tr class="dong-nhom">
                    <td>
                      <xsl:value-of select="$theLoai/DanhSachTheLoai/TheLoai[@MaTheLoai = $tl]/TenTheLoai" />
                      <xsl:text> </xsl:text><span class="ma"><xsl:value-of select="$tl" /></span>
                    </td>
                    <td class="so"><xsl:value-of select="format-number(sum($nhom/@dau), '#.##0', 'vn')" /></td>
                    <td class="so"><xsl:value-of select="format-number(sum($nhom/@nhap), '#.##0', 'vn')" /></td>
                    <td class="so"><xsl:value-of select="format-number(sum($nhom/@xuat), '#.##0', 'vn')" /></td>
                    <td class="so"><xsl:value-of select="format-number(sum($nhom/@cuoi), '#.##0', 'vn')" /></td>
                    <td></td>
                    <td class="so"><xsl:value-of select="format-number(sum($nhom/@giaTriCuoi), '#.##0', 'vn')" /></td>
                  </tr>
                  <xsl:for-each select="$nhom">
                    <xsl:sort select="@ten" />
                    <tr>
                      <td><span class="ten-sach"><xsl:value-of select="@ten" /></span><xsl:text> </xsl:text><span class="ma"><xsl:value-of select="@ma" /></span></td>
                      <td class="so"><xsl:value-of select="@dau" /></td>
                      <td class="so"><xsl:call-template name="so-hoac-gach"><xsl:with-param name="so" select="@nhap" /></xsl:call-template></td>
                      <td class="so"><xsl:call-template name="so-hoac-gach"><xsl:with-param name="so" select="@xuat" /></xsl:call-template></td>
                      <td class="so">
                        <xsl:if test="@cuoi &lt;= 0"><xsl:attribute name="class">so het</xsl:attribute></xsl:if>
                        <xsl:value-of select="@cuoi" />
                      </td>
                      <td class="so">
                        <xsl:choose>
                          <xsl:when test="@coVon = 1"><xsl:value-of select="format-number(@giaVon, '#.##0', 'vn')" /></xsl:when>
                          <xsl:otherwise>–</xsl:otherwise>
                        </xsl:choose>
                      </td>
                      <td class="so">
                        <xsl:choose>
                          <xsl:when test="@coVon = 1"><xsl:value-of select="format-number(@giaTriCuoi, '#.##0', 'vn')" /></xsl:when>
                          <xsl:otherwise>–</xsl:otherwise>
                        </xsl:choose>
                      </td>
                    </tr>
                  </xsl:for-each>
                </tbody>
              </xsl:for-each>
              <tfoot>
                <tr>
                  <td>Cộng <xsl:value-of select="count($dong)" /> đầu sách</td>
                  <td class="so"><xsl:value-of select="format-number(sum($dong/@dau), '#.##0', 'vn')" /></td>
                  <td class="so"><xsl:value-of select="format-number(sum($dong/@nhap), '#.##0', 'vn')" /></td>
                  <td class="so"><xsl:value-of select="format-number(sum($dong/@xuat), '#.##0', 'vn')" /></td>
                  <td class="so"><xsl:value-of select="format-number(sum($dong/@cuoi), '#.##0', 'vn')" /></td>
                  <td></td>
                  <td class="so"><xsl:value-of select="format-number(sum($dong/@giaTriCuoi), '#.##0', 'vn')" /> ₫</td>
                </tr>
              </tfoot>
            </table>
          </div>
          <xsl:if test="$dong[@coVon = 0]">
            <p class="ghi-chu">
              Sách chưa từng nhập qua phiếu (tồn có từ trước khi dùng phiếu nhập) chưa có giá vốn nên không tính giá trị tồn và lãi:
              <xsl:for-each select="$dong[@coVon = 0]">
                <xsl:sort select="@ma" />
                <xsl:value-of select="@ma" />
                <xsl:if test="position() != last()">, </xsl:if>
              </xsl:for-each>.
            </p>
          </xsl:if>

          <h2>Lãi gộp theo sách <span class="phu">đơn hoàn thành trong kỳ, lãi nhiều trước</span></h2>
          <xsl:choose>
            <xsl:when test="$dongCoLai">
              <div class="bang-cuon">
                <table>
                  <thead>
                    <tr>
                      <th>Sách</th>
                      <th class="so">Số cuốn</th>
                      <th class="so">Tiền hàng</th>
                      <th class="so">Giá vốn</th>
                      <th class="so">Lãi gộp</th>
                      <th class="so">Tỷ suất</th>
                    </tr>
                  </thead>
                  <tbody>
                    <xsl:for-each select="$dongCoLai">
                      <xsl:sort select="@lai" data-type="number" order="descending" />
                      <tr>
                        <td><span class="ten-sach"><xsl:value-of select="@ten" /></span><xsl:text> </xsl:text><span class="ma"><xsl:value-of select="@ma" /></span></td>
                        <td class="so"><xsl:value-of select="@slBan" /></td>
                        <td class="so"><xsl:value-of select="format-number(@doanhThu, '#.##0', 'vn')" /></td>
                        <td class="so"><xsl:value-of select="format-number(@slBan * @giaVon, '#.##0', 'vn')" /></td>
                        <td class="so">
                          <xsl:if test="@lai &lt; 0"><xsl:attribute name="class">so het</xsl:attribute></xsl:if>
                          <xsl:value-of select="format-number(@lai, '#.##0', 'vn')" />
                        </td>
                        <td class="so"><xsl:value-of select="format-number(@lai div @doanhThu, '0,0%', 'vn')" /></td>
                      </tr>
                    </xsl:for-each>
                  </tbody>
                  <tfoot>
                    <tr>
                      <td>Cộng</td>
                      <td class="so"><xsl:value-of select="sum($dongCoLai/@slBan)" /></td>
                      <td class="so"><xsl:value-of select="format-number(sum($dongCoLai/@doanhThu), '#.##0', 'vn')" /> ₫</td>
                      <td class="so"><xsl:value-of select="format-number(sum($dongCoLai/@doanhThu) - sum($dongCoLai/@lai), '#.##0', 'vn')" /> ₫</td>
                      <td class="so"><xsl:value-of select="format-number(sum($dongCoLai/@lai), '#.##0', 'vn')" /> ₫</td>
                      <td class="so"><xsl:value-of select="format-number(sum($dongCoLai/@lai) div sum($dongCoLai/@doanhThu), '0,0%', 'vn')" /></td>
                    </tr>
                  </tfoot>
                </table>
              </div>
              <xsl:variable name="banKhongVon" select="$dong[@slBan &gt; 0 and @coVon = 0]" />
              <xsl:if test="$banKhongVon">
                <p class="ghi-chu">
                  Không tính lãi cho <xsl:value-of select="count($banKhongVon)" /> sách đã bán nhưng chưa có giá vốn
                  (<xsl:value-of select="sum($banKhongVon/@slBan)" /> cuốn, <xsl:value-of select="format-number(sum($banKhongVon/@doanhThu), '#.##0', 'vn')" /> ₫ tiền hàng).
                </p>
              </xsl:if>
            </xsl:when>
            <xsl:otherwise>
              <p class="ghi-chu">Không có đơn hoàn thành nào trong kỳ với sách đã có giá vốn.</p>
            </xsl:otherwise>
          </xsl:choose>

          <footer class="chan-bao-cao">
            <span>Sinh bằng XSLT (BaoCaoNhapXuatTon.xslt) từ Sach.xml, PhieuNhap.xml, DonHang.xml</span>
            <span>Xuất tính theo ngày đặt của đơn đã trừ kho. Tồn đầu kỳ suy ngược từ tồn hiện tại.</span>
          </footer>
        </main>
      </body>
    </html>
  </xsl:template>

  <!-- 0 thì in "–" cho bảng đỡ rối -->
  <xsl:template name="so-hoac-gach">
    <xsl:param name="so" />
    <xsl:choose>
      <xsl:when test="$so != 0"><xsl:value-of select="format-number($so, '#.##0', 'vn')" /></xsl:when>
      <xsl:otherwise><span class="phu">–</span></xsl:otherwise>
    </xsl:choose>
  </xsl:template>
</xsl:stylesheet>
