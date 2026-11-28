using BanSach.BLL;
using BanSach.DTO;
using BanSach.Web.Api;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BanSach.Web.Controllers.Api
{
    // Phí giao hàng: ai cũng xem được bảng phí (khu vực đang nhận đơn); admin sửa khu vực và mức miễn phí
    [Route("api/phigiaohang")]
    public class PhiGiaoHangApiController : ApiCoBanController
    {
        private readonly PhiGiaoHangBLL _phiGiaoBll;

        public PhiGiaoHangApiController(PhiGiaoHangBLL phiGiaoBll)
        {
            _phiGiaoBll = phiGiaoBll;
        }

        // GET /api/phigiaohang
        [HttpGet]
        [AllowAnonymous]
        public ActionResult<BangPhiGiao> LayBang()
        {
            return _phiGiaoBll.LayBangCongKhai();
        }

        // GET /api/phigiaohang/quantri - mọi khu vực kể cả đang tắt, kèm số đơn
        [HttpGet("quantri")]
        [Authorize(Roles = VaiTro.Admin)]
        public ActionResult<BangPhiGiaoQuanTri> LayQuanTri()
        {
            return _phiGiaoBll.LayQuanTri();
        }

        // PUT /api/phigiaohang/mienphi { mienPhiTu: 300000 | null }
        [HttpPut("mienphi")]
        [Authorize(Roles = VaiTro.Admin)]
        public ActionResult<BangPhiGiaoQuanTri> DatMienPhi([FromBody] MienPhiGiaoYeuCau yeuCau)
        {
            return _phiGiaoBll.DatMienPhi(yeuCau.MienPhiTu, NguoiHienTai);
        }

        [HttpPost("khuvuc")]
        [Authorize(Roles = VaiTro.Admin)]
        public IActionResult Them([FromBody] KhuVucGiaoYeuCau yeuCau)
        {
            return StatusCode(StatusCodes.Status201Created, _phiGiaoBll.Them(yeuCau, NguoiHienTai));
        }

        [HttpPut("khuvuc/{ma}")]
        [Authorize(Roles = VaiTro.Admin)]
        public ActionResult<KhuVucGiaoQuanTri> CapNhat(string ma, [FromBody] KhuVucGiaoYeuCau yeuCau)
        {
            return _phiGiaoBll.CapNhat(ma, yeuCau, NguoiHienTai);
        }

        [HttpDelete("khuvuc/{ma}")]
        [Authorize(Roles = VaiTro.Admin)]
        public IActionResult Xoa(string ma)
        {
            _phiGiaoBll.Xoa(ma, NguoiHienTai);
            return NoContent();
        }
    }
}
