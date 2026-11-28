using BanSach.BLL;
using BanSach.DTO;
using BanSach.Web.Api;
using BanSach.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BanSach.Web.Controllers.Api
{
    // Mã khuyến mãi: khách xem / thử mã với giỏ trong session; admin thêm / sửa / xóa.
    // Tiền hàng luôn tính lại từ giỏ ở server, không nhận số tiền do client gửi.
    [Route("api/khuyenmai")]
    public class KhuyenMaiApiController : ApiCoBanController
    {
        private readonly KhuyenMaiBLL _khuyenMaiBll;
        private readonly GioHangBLL _gioHangBll;

        public KhuyenMaiApiController(KhuyenMaiBLL khuyenMaiBll, GioHangBLL gioHangBll)
        {
            _khuyenMaiBll = khuyenMaiBll;
            _gioHangBll = gioHangBll;
        }

        // GET /api/khuyenmai/cho-gio - các mã đang chạy, mã nào giỏ hiện tại dùng được và giảm bao nhiêu
        [HttpGet("cho-gio")]
        [Authorize(Roles = VaiTro.KhachHang)]
        public ActionResult<List<KhuyenMaiChoGio>> ChoGio()
        {
            return _khuyenMaiBll.LayChoGio(TienHangTrongGio(), NguoiHienTai);
        }

        // GET /api/khuyenmai/ap-dung/CHAOBANMOI - thử mã với giỏ hiện tại (chưa giữ lượt, lúc đặt hàng kiểm tra lại)
        [HttpGet("ap-dung/{ma}")]
        [Authorize(Roles = VaiTro.KhachHang)]
        public ActionResult<KetQuaApDungMa> ApDung(string ma)
        {
            return _khuyenMaiBll.XemTruoc(ma, TienHangTrongGio(), NguoiHienTai);
        }

        // GET /api/khuyenmai (quản trị)
        [HttpGet]
        [Authorize(Roles = VaiTro.Admin)]
        public ActionResult<List<KhuyenMaiQuanTri>> LayDanhSach()
        {
            return _khuyenMaiBll.LayDanhSachQuanTri();
        }

        [HttpPost]
        [Authorize(Roles = VaiTro.Admin)]
        public IActionResult Them([FromBody] KhuyenMaiYeuCau yeuCau)
        {
            var km = _khuyenMaiBll.Them(yeuCau, NguoiHienTai);
            return StatusCode(StatusCodes.Status201Created, km);
        }

        [HttpPut("{ma}")]
        [Authorize(Roles = VaiTro.Admin)]
        public ActionResult<KhuyenMaiQuanTri> CapNhat(string ma, [FromBody] KhuyenMaiYeuCau yeuCau)
        {
            return _khuyenMaiBll.CapNhat(ma, yeuCau, NguoiHienTai);
        }

        [HttpDelete("{ma}")]
        [Authorize(Roles = VaiTro.Admin)]
        public IActionResult Xoa(string ma)
        {
            _khuyenMaiBll.Xoa(ma, NguoiHienTai);
            return NoContent();
        }

        private decimal TienHangTrongGio()
        {
            var dong = GioHangSession.Lay(HttpContext);
            var gio = _gioHangBll.TinhLai(dong);
            GioHangSession.Luu(HttpContext, dong);
            return gio.TongTien;
        }
    }
}
