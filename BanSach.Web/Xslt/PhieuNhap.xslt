<?xml version="1.0" encoding="utf-8"?>
<!--
  Phiếu nhập kho của MỘT phiếu: biến đổi PhieuNhap.xml, chọn phiếu theo tham số $maPhieuNhap.
  Tham số $sach (Sach.xml) để ghép tên sách, tác giả và giá bán hiện tại theo khóa ngoại @MaSach.
  Chỉ admin gọi được (kiểm tra ở BaoCaoController).
-->
<xsl:stylesheet version="1.0" xmlns:xsl="http://www.w3.org/1999/XSL/Transform">
  <xsl:output method="html" encoding="utf-8" indent="yes" doctype-system="about:legacy-compat" />
  <xsl:decimal-format name="vn" decimal-separator="," grouping-separator="." />

  <xsl:param name="maPhieuNhap" />
  <xsl:param name="sach" />
  <xsl:param name="tenWeb" select="'Nhà sách'" />
  <xsl:param name="khauHieu" select="''" />
  <xsl:param name="duongCss" select="'/css/bao-cao.css'" />
  <xsl:param name="ngayLap" select="''" />

  <xsl:template match="/">
    <xsl:variable name="phieu" select="/DanhSachPhieuNhap/PhieuNhap[@MaPhieuNhap = $maPhieuNhap]" />
    <html lang="vi">
      <head>
        <meta name="viewport" content="width=device-width, initial-scale=1" />
        <title>Phiếu nhập <xsl:value-of select="$maPhieuNhap" /> - <xsl:value-of select="$tenWeb" /></title>
        <link rel="stylesheet" href="{$duongCss}" />
      </head>
      <body>
        <div class="thanh-cong-cu khong-in">
          <a href="/Admin/PhieuNhap">← Quay lại</a>
          <button type="button" class="nut-in" onclick="window.print()">In phiếu</button>
        </div>
        <main class="to-giay">
          <xsl:choose>
            <xsl:when test="$phieu"><xsl:apply-templates select="$phieu" /></xsl:when>
            <xsl:otherwise><p>Không tìm thấy phiếu nhập <xsl:value-of select="$maPhieuNhap" />.</p></xsl:otherwise>
          </xsl:choose>
        </main>
      </body>
    </html>
  </xsl:template>

  <xsl:template match="PhieuNhap">
    <xsl:if test="TrangThai = 'DaHuy'">
      <div class="dau-huy">ĐÃ HỦY</div>
    </xsl:if>

    <header class="dau-bao-cao">
      <div>
        <p class="ten-hieu"><xsl:value-of select="$tenWeb" /></p>
        <p class="khau-hieu"><xsl:value-of select="$khauHieu" /></p>
      </div>
      <div class="dau-bao-cao__phai">
        <h1>Phiếu nhập kho</h1>
        <p class="phu">
          Số <strong><xsl:value-of select="@MaPhieuNhap" /></strong>
          · Ngày nhập <xsl:call-template name="ngay-gio"><xsl:with-param name="giaTri" select="NgayNhap" /></xsl:call-template>
        </p>
        <p class="phu">
          Trạng thái:
          <xsl:choose>
            <xsl:when test="TrangThai = 'DaHuy'">Đã hủy (đã trừ lại kho)</xsl:when>
            <xsl:otherwise>Đã nhập kho</xsl:otherwise>
          </xsl:choose>
        </p>
      </div>
    </header>

    <section class="hai-cot">
      <div>
        <h2>Nhà cung cấp</h2>
        <p><strong><xsl:value-of select="NhaCungCap" /></strong></p>
        <xsl:if test="GhiChu">
          <p>Ghi chú: <xsl:value-of select="GhiChu" /></p>
        </xsl:if>
      </div>
      <div>
        <h2>Bên nhận</h2>
        <p><strong><xsl:value-of select="$tenWeb" /></strong></p>
        <p>Người lập phiếu: <xsl:value-of select="NguoiLap" /></p>
        <xsl:if test="Huy">
          <p>
            Hủy lúc <xsl:call-template name="ngay-gio"><xsl:with-param name="giaTri" select="Huy/NgayHuy" /></xsl:call-template>
            bởi <xsl:value-of select="Huy/NguoiHuy" />
          </p>
          <p>Lý do: <xsl:value-of select="Huy/LyDo" /></p>
        </xsl:if>
      </div>
    </section>

    <div class="bang-cuon">
      <table class="bang-hoa-don">
        <thead>
          <tr>
            <th class="an-hep">STT</th>
            <th>Tên sách</th>
            <th class="so an-hep">Số lượng</th>
            <th class="so an-hep">Giá nhập</th>
            <th class="so an-hep">Giá bán</th>
            <th class="so">Thành tiền</th>
          </tr>
        </thead>
        <tbody>
          <xsl:for-each select="ChiTiet">
            <xsl:variable name="maSach" select="@MaSach" />
            <xsl:variable name="cuon" select="$sach/DanhSachSach/Sach[@MaSach = $maSach]" />
            <tr>
              <td class="ma an-hep"><xsl:value-of select="position()" /></td>
              <td>
                <span class="ten-sach">
                  <xsl:choose>
                    <xsl:when test="$cuon"><xsl:value-of select="$cuon/TenSach" /></xsl:when>
                    <xsl:otherwise>Sách đã xóa</xsl:otherwise>
                  </xsl:choose>
                </span>
                <br />
                <span class="ma"><xsl:value-of select="$maSach" /><xsl:if test="$cuon"> · <xsl:value-of select="$cuon/TacGia" /></xsl:if></span>
                <span class="chi-hep"><xsl:value-of select="SoLuong" /> × <xsl:value-of select="format-number(GiaNhap, '#.##0', 'vn')" /> ₫</span>
              </td>
              <td class="so an-hep"><xsl:value-of select="SoLuong" /></td>
              <td class="so an-hep"><xsl:value-of select="format-number(GiaNhap, '#.##0', 'vn')" /></td>
              <td class="so an-hep">
                <xsl:if test="$cuon"><xsl:value-of select="format-number($cuon/GiaBan, '#.##0', 'vn')" /></xsl:if>
              </td>
              <td class="so"><xsl:value-of select="format-number(SoLuong * GiaNhap, '#.##0', 'vn')" /></td>
            </tr>
          </xsl:for-each>
        </tbody>
      </table>
    </div>

    <xsl:variable name="tongTien">
      <xsl:call-template name="tong-tien">
        <xsl:with-param name="dong" select="ChiTiet" />
      </xsl:call-template>
    </xsl:variable>
    <div class="tong-hoa-don">
      <div><span>Số đầu sách</span><span><xsl:value-of select="count(ChiTiet)" /></span></div>
      <div><span>Số cuốn</span><span><xsl:value-of select="sum(ChiTiet/SoLuong)" /></span></div>
      <div class="tong"><span>Tổng tiền nhập</span><span><xsl:value-of select="format-number($tongTien, '#.##0', 'vn')" /> ₫</span></div>
    </div>
    <p class="ghi-chu">Giá bán là giá hiện tại trong Sach.xml, chỉ để so sánh với giá nhập.</p>

    <section class="ky-ten">
      <div><p><strong>Người giao hàng</strong></p><p class="phu">(Ký, ghi rõ họ tên)</p></div>
      <div><p><strong>Người lập phiếu</strong></p><p class="phu">(Ký, ghi rõ họ tên)</p></div>
    </section>

    <footer class="chan-bao-cao">
      <span>Sinh bằng XSLT (PhieuNhap.xslt) từ PhieuNhap.xml</span>
      <span>In lúc <xsl:value-of select="$ngayLap" /></span>
    </footer>
  </xsl:template>

  <!-- 2026-10-24T15:50:00 -> 15:50 24/10/2026 -->
  <xsl:template name="ngay-gio">
    <xsl:param name="giaTri" />
    <xsl:value-of select="concat(substring($giaTri, 12, 5), ' ', substring($giaTri, 9, 2), '/', substring($giaTri, 6, 2), '/', substring($giaTri, 1, 4))" />
  </xsl:template>

  <!-- Tổng SoLuong × GiaNhap: XSLT 1.0 không sum() được tích nên cộng đệ quy chia đôi -->
  <xsl:template name="tong-tien">
    <xsl:param name="dong" />
    <xsl:variable name="n" select="count($dong)" />
    <xsl:choose>
      <xsl:when test="$n = 0">0</xsl:when>
      <xsl:when test="$n = 1"><xsl:value-of select="$dong/SoLuong * $dong/GiaNhap" /></xsl:when>
      <xsl:otherwise>
        <xsl:variable name="nua" select="floor($n div 2)" />
        <xsl:variable name="dau">
          <xsl:call-template name="tong-tien">
            <xsl:with-param name="dong" select="$dong[position() &lt;= $nua]" />
          </xsl:call-template>
        </xsl:variable>
        <xsl:variable name="sau">
          <xsl:call-template name="tong-tien">
            <xsl:with-param name="dong" select="$dong[position() &gt; $nua]" />
          </xsl:call-template>
        </xsl:variable>
        <xsl:value-of select="$dau + $sau" />
      </xsl:otherwise>
    </xsl:choose>
  </xsl:template>
</xsl:stylesheet>
