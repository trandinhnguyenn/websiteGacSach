using System.Text;
using BanSach.BLL;
using BanSach.DTO;
using BanSach.Web.Api;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BanSach.Web.Controllers.Api
{
    // Chuyển dữ liệu XML <-> SQL Server (trang Quản trị > XML ↔ SQL). Chỉ admin.
    [Route("api/quantri/sql")]
    [Authorize(Roles = VaiTro.Admin)]
    public class QuanTriSqlApiController : ApiCoBanController
    {
        private readonly ChuyenDoiSqlBLL _chuyenDoiBll;

        public QuanTriSqlApiController(ChuyenDoiSqlBLL chuyenDoiBll)
        {
            _chuyenDoiBll = chuyenDoiBll;
        }

        // GET /api/quantri/sql/trangthai - kết nối SQL Server, số dòng từng bảng bên XML và bên SQL
        [HttpGet("trangthai")]
        public ActionResult<TrangThaiSql> TrangThai()
        {
            return _chuyenDoiBll.LayTrangThai();
        }

        // POST /api/quantri/sql/xml-sang-sql - xóa 16 bảng rồi nạp lại từ XML
        [HttpPost("xml-sang-sql")]
        public ActionResult<KetQuaChuyenSql> XmlSangSql()
        {
            return _chuyenDoiBll.XmlSangSql(NguoiHienTai);
        }

        // POST /api/quantri/sql/sql-sang-xml/kiemtra - xuất SQL ra App_Data/KiemTra/<thời điểm> và đối chiếu, không ghi đè XML
        [HttpPost("sql-sang-xml/kiemtra")]
        public ActionResult<KetQuaDoiChieu> SqlSangXmlKiemTra()
        {
            return _chuyenDoiBll.SqlSangXmlKiemTra();
        }

        // POST /api/quantri/sql/sql-sang-xml/ghide?xacNhan=true - thay XML đang chạy bằng dữ liệu SQL (có sao lưu)
        [HttpPost("sql-sang-xml/ghide")]
        public ActionResult<KetQuaChuyenSql> SqlSangXmlGhiDe([FromQuery] bool xacNhan = false)
        {
            return _chuyenDoiBll.SqlSangXmlGhiDe(NguoiHienTai, xacNhan);
        }

        // GET /api/quantri/sql/banxuat - các lần xuất từ SQL để kiểm tra
        [HttpGet("banxuat")]
        public ActionResult<List<BanXuatSql>> DanhSachBanXuat()
        {
            return _chuyenDoiBll.LayDanhSachBanXuat();
        }

        // POST /api/quantri/sql/banxuat/20261218_103724/doichieu - đối chiếu lại một bản xuất với XML hiện tại
        [HttpPost("banxuat/{ten}/doichieu")]
        public ActionResult<KetQuaDoiChieu> DoiChieu(string ten)
        {
            return _chuyenDoiBll.DoiChieu(ten);
        }

        // GET /api/quantri/sql/doanhthu - doanh thu từng tháng: tính từ DonHang.xml và đọc từ view SQL
        [HttpGet("doanhthu")]
        public ActionResult<KetQuaSoDoanhThu> SoDoanhThu()
        {
            return _chuyenDoiBll.SoDoanhThu();
        }

        // GET /api/quantri/sql/script - tải script CREATE TABLE / VIEW để xem hoặc chạy tay trong SSMS
        [HttpGet("script")]
        public IActionResult Script()
        {
            var noiDung = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(_chuyenDoiBll.LayScript())).ToArray();
            return File(noiDung, "application/sql", "GacSach_TaoBang.sql");
        }
    }
}
