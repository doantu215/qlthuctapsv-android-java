using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using qlthuctapsv.Models.giaovien;

namespace qlthuctapsv.Controllers.giaovien.taikhoan
{
    public class taiKhoanGiaoVienController : Controller
    {
        private readonly taiKhoanGiaoVienDBHandle db;

        public taiKhoanGiaoVienController(IConfiguration configuration)
        {
            db = new taiKhoanGiaoVienDBHandle(configuration);
        }

        [HttpGet]
        public IActionResult DangNhap()
        {
            var model = new taiKhoanGiaoVienModel();
            return View("dangNhap", model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult DangNhap(string tenDangNhap, string matKhau)
        {
            var model = new taiKhoanGiaoVienModel();

            if (string.IsNullOrWhiteSpace(tenDangNhap) || string.IsNullOrWhiteSpace(matKhau))
            {
                ViewBag.Loi = "Vui lòng nhập đầy đủ tên đăng nhập và mật khẩu!";
                return View("dangNhap", model);
            }

            var taiKhoan = db.GetByTenDangNhap(tenDangNhap);

            if (taiKhoan == null || taiKhoan.MatKhau != matKhau)
            {
                ViewBag.Loi = "Tên đăng nhập hoặc mật khẩu không chính xác!";
                return View("dangNhap", model);
            }

            HttpContext.Session.SetInt32("MaTaiKhoanGiaoVien", taiKhoan.MaTaiKhoanGiaoVien);
            HttpContext.Session.SetString("TenDangNhapGiaoVien", taiKhoan.TenDangNhap);

            return RedirectToAction("Index", "trangChuGiaoVien");
        }

        [HttpGet]
        public IActionResult DangXuat()
        {
            HttpContext.Session.Remove("MaTaiKhoanGiaoVien");
            HttpContext.Session.Remove("TenDangNhapGiaoVien");
            return RedirectToAction("DangNhap");
        }
    }
}