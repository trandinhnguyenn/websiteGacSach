using BanSach.BLL;
using BanSach.DTO;
using BanSach.Web.Api;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BanSach.Web.Controllers.Api
{
    // Đánh giá sách: ai cũng xem được, khách đã nhận sách thì viết / sửa / xóa của mình, admin ẩn / xóa
    [Route("api/danhgia")]
    public class DanhGiaApiController : ApiCoBanController
    {
        private readonly DanhGiaBLL _danhGiaBll;

        public DanhGiaApiController(DanhGiaBLL danhGiaBll)
        {
            _danhGiaBll = danhGiaBll;
        }

        // GET /api/danhgia/sach/S001?soSao=&trang=&kichThuoc=
        // Đăng nhập bằng tài khoản khách thì trả kèm đánh giá của chính mình và có được viết hay không
        [HttpGet("sach/{maSach}")]
        [AllowAnonymous]
        public ActionResult<DanhGiaCuaSach> CuaSach(string maSach, [FromQuery] BoLocDanhGiaSach boLoc)
        {
            var nguoi = User.Identity?.IsAuthenticated == true ? NguoiHienTai : null;
            return _danhGiaBll.LayCuaSach(maSach, boLoc, nguoi);
        }

        // PUT /api/danhgia/sach/S001 { soSao, noiDung } - viết mới hoặc sửa đánh giá của mình
        [HttpPut("sach/{maSach}")]
        [Authorize(Roles = VaiTro.KhachHang)]
        public ActionResult<DanhGiaXem> Viet(string maSach, [FromBody] DanhGiaYeuCau yeuCau)
        {
            return _danhGiaBll.Viet(maSach, yeuCau, NguoiHienTai);
        }

        // DELETE /api/danhgia/sach/S001 - xóa đánh giá của mình
        [HttpDelete("sach/{maSach}")]
        [Authorize(Roles = VaiTro.KhachHang)]
        public IActionResult XoaCuaToi(string maSach)
        {
            _danhGiaBll.XoaCuaToi(maSach, NguoiHienTai);
            return NoContent();
        }

        // GET /api/danhgia?trangThai=&soSao=&tuKhoa=&trang=&kichThuoc= (quản trị)
        [HttpGet]
        [Authorize(Roles = VaiTro.Admin)]
        public ActionResult<TrangKetQua<DanhGiaXem>> LayDanhSach([FromQuery] BoLocDanhGia boLoc)
        {
            return _danhGiaBll.LayDanhSach(boLoc);
        }

        // PUT /api/danhgia/DG001/trangthai { trangThai: "An" | "Hien" }
        [HttpPut("{ma}/trangthai")]
        [Authorize(Roles = VaiTro.Admin)]
        public ActionResult<DanhGiaXem> DoiTrangThai(string ma, [FromBody] DoiTrangThaiDanhGiaYeuCau yeuCau)
        {
            return _danhGiaBll.DoiTrangThai(ma, yeuCau.TrangThai, NguoiHienTai);
        }

        [HttpDelete("{ma}")]
        [Authorize(Roles = VaiTro.Admin)]
        public IActionResult Xoa(string ma)
        {
            _danhGiaBll.Xoa(ma, NguoiHienTai);
            return NoContent();
        }
    }
}
