using BanSach.BLL;
using BanSach.DTO;
using BanSach.Web.Api;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BanSach.Web.Controllers.Api
{
    // Quản lý tài khoản đăng nhập (chỉ Admin): xem danh sách, khóa / mở khóa, cấp mật khẩu tạm, thêm admin
    [Route("api/quantri/taikhoan")]
    [Authorize(Roles = VaiTro.Admin)]
    public class QuanTriTaiKhoanApiController : ApiCoBanController
    {
        private readonly TaiKhoanBLL _taiKhoanBll;

        public QuanTriTaiKhoanApiController(TaiKhoanBLL taiKhoanBll)
        {
            _taiKhoanBll = taiKhoanBll;
        }

        // GET /api/quantri/taikhoan?tuKhoa=&vaiTro=KhachHang&trangThai=BiKhoa
        [HttpGet]
        public ActionResult<List<TaiKhoanQuanTri>> LayDanhSach([FromQuery] BoLocTaiKhoan boLoc)
        {
            return _taiKhoanBll.LayDanhSachQuanTri(boLoc, NguoiHienTai);
        }

        // POST /api/quantri/taikhoan  { "tenDangNhap": "nhanvien01" } - trả mật khẩu tạm một lần duy nhất
        [HttpPost]
        public ActionResult<KetQuaMatKhauTam> TaoQuanTri([FromBody] TaoQuanTriYeuCau yeuCau)
        {
            var ketQua = _taiKhoanBll.TaoQuanTri(yeuCau, NguoiHienTai);
            return StatusCode(StatusCodes.Status201Created, ketQua);
        }

        // POST /api/quantri/taikhoan/TK002/khoa  { "lyDo": "..." }
        [HttpPost("{ma}/khoa")]
        public IActionResult Khoa(string ma, [FromBody] KhoaTaiKhoanYeuCau yeuCau)
        {
            _taiKhoanBll.Khoa(ma, yeuCau.LyDo, NguoiHienTai);
            return NoContent();
        }

        // POST /api/quantri/taikhoan/TK002/mokhoa
        [HttpPost("{ma}/mokhoa")]
        public IActionResult MoKhoa(string ma)
        {
            _taiKhoanBll.MoKhoa(ma, NguoiHienTai);
            return NoContent();
        }

        // POST /api/quantri/taikhoan/TK002/datlaimatkhau - trả mật khẩu tạm một lần duy nhất
        [HttpPost("{ma}/datlaimatkhau")]
        public ActionResult<KetQuaMatKhauTam> DatLaiMatKhau(string ma)
        {
            return _taiKhoanBll.DatLaiMatKhau(ma, NguoiHienTai);
        }
    }
}
