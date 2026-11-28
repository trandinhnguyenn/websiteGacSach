using BanSach.BLL;
using BanSach.DTO;
using BanSach.Web.Api;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BanSach.Web.Controllers.Api
{
    // Phiếu nhập kho (chỉ admin): lập phiếu cộng kho, hủy phiếu trừ lại kho. Phiếu không sửa / xóa.
    [Route("api/phieunhap")]
    [Authorize(Roles = VaiTro.Admin)]
    public class PhieuNhapApiController : ApiCoBanController
    {
        private readonly PhieuNhapBLL _phieuNhapBll;

        public PhieuNhapApiController(PhieuNhapBLL phieuNhapBll)
        {
            _phieuNhapBll = phieuNhapBll;
        }

        // GET /api/phieunhap?tuKhoa=...
        [HttpGet]
        public ActionResult<DanhSachPhieuNhap> LayDanhSach([FromQuery] string? tuKhoa)
        {
            return _phieuNhapBll.LayDanhSach(tuKhoa);
        }

        // GET /api/phieunhap/PN001
        [HttpGet("{ma}")]
        public ActionResult<PhieuNhapXem> LayChiTiet(string ma)
        {
            return _phieuNhapBll.LayChiTiet(ma);
        }

        // POST /api/phieunhap { nhaCungCap, ghiChu, chiTiet: [{ maSach, soLuong, giaNhap }] }
        [HttpPost]
        public IActionResult Tao([FromBody] PhieuNhapYeuCau yeuCau)
        {
            return StatusCode(StatusCodes.Status201Created, _phieuNhapBll.Tao(yeuCau, NguoiHienTai));
        }

        // POST /api/phieunhap/PN001/huy { lyDo }
        [HttpPost("{ma}/huy")]
        public ActionResult<PhieuNhapXem> Huy(string ma, [FromBody] HuyPhieuNhapYeuCau yeuCau)
        {
            return _phieuNhapBll.Huy(ma, yeuCau.LyDo, NguoiHienTai);
        }
    }
}
