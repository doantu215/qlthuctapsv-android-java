using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using qlthuctapsv.Models.doanhnghiep;

namespace qlthuctapsv.Controllers.doanhnghiep.taikhoan
{
    public class taiKhoanCongTyController : Controller
    {
        private readonly TaiKhoanCongTyDBHandle db;

        public taiKhoanCongTyController(IConfiguration configuration)
        {
            db = new TaiKhoanCongTyDBHandle(configuration);
        }

        // ============ ĐĂNG KÝ ============
        [HttpGet]
        public IActionResult DangKy()
        {
            return View("dangky", new TaiKhoanCongTyModel());
        }

        [HttpPost]
        public IActionResult DangKy(TaiKhoanCongTyModel model)
        {
            if (model.MatKhau != model.NhapLaiMatKhau)
            {
                ViewBag.Loi = "Mật khẩu nhập lại không khớp.";
                return View("dangky", model);
            }

            if (!string.IsNullOrEmpty(model.TenDangNhap) &&
                db.KiemTraTenDangNhapTonTai(model.TenDangNhap))
            {
                ViewBag.Loi = "Tên đăng nhập đã tồn tại. Vui lòng chọn tên khác!";
                return View("dangky", model);
            }

            if (!string.IsNullOrEmpty(model.Email) &&
                db.KiemTraEmailTonTai(model.Email))
            {
                ViewBag.Loi = "Email này đã được sử dụng. Vui lòng dùng email khác!";
                return View("dangky", model);
            }

            if (!string.IsNullOrEmpty(model.Sdt) &&
                db.KiemTraSdtTonTai(model.Sdt))
            {
                ViewBag.Loi = "Số điện thoại này đã được sử dụng.";
                return View("dangky", model);
            }

            if (!string.IsNullOrEmpty(model.MaSoThue) &&
                db.KiemTraMaSoThueTonTai(model.MaSoThue))
            {
                ViewBag.Loi = "Mã số thuế này đã được đăng ký cho một công ty khác.";
                return View("dangky", model);
            }

            db.DangKy(model);

            return RedirectToAction(nameof(DangNhap));
        }

        // ============ ĐĂNG NHẬP ============
        [HttpGet]
        public IActionResult DangNhap()
        {
            return View("dangnhap", new TaiKhoanCongTyModel());
        }

        [HttpPost]
        public IActionResult DangNhap(TaiKhoanCongTyModel model)
        {
            if (string.IsNullOrWhiteSpace(model.TenDangNhap) ||
                string.IsNullOrWhiteSpace(model.MatKhau))
            {
                ViewBag.Loi = "Vui lòng nhập đầy đủ Tên đăng nhập/Email và Mật khẩu.";
                return View("dangnhap", model);
            }

            var congTy = db.DangNhap(model.TenDangNhap, model.MatKhau);

            if (congTy == null)
            {
                ViewBag.Loi = "Tên đăng nhập, Email hoặc mật khẩu không đúng.";
                return View("dangnhap", model);
            }

            HttpContext.Session.SetInt32("MaTaiKhoanCongTy", congTy.MaTaiKhoanCongTy);
            HttpContext.Session.SetString("TenDangNhapCongTy", congTy.TenDangNhap);
            HttpContext.Session.SetString("TenCongTy", congTy.TenCongTy);

            return RedirectToAction("Index", "trangChuCongTy");
        }

        // ============ ĐĂNG XUẤT ============
        [HttpGet]
        public IActionResult DangXuat()
        {
            HttpContext.Session.Remove("MaTaiKhoanCongTy");
            HttpContext.Session.Remove("TenDangNhapCongTy");
            HttpContext.Session.Remove("TenCongTy");

            return RedirectToAction(nameof(DangNhap));
        }
    }
}