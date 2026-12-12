using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using qlthuctapsv.Models.doanhnghiep;
using System.IO;
using System.Text.RegularExpressions;
using System.Collections.Generic;

namespace qlthuctapsv.Controllers.congty
{
    public class capNhatThongTinCongTyController : Controller
    {
        private readonly TaiKhoanCongTyDBHandle db;
        private readonly IWebHostEnvironment _environment;

        public capNhatThongTinCongTyController(IConfiguration configuration, IWebHostEnvironment environment)
        {
            db = new TaiKhoanCongTyDBHandle(configuration);
            _environment = environment;
        }

        [HttpGet]
        public IActionResult Index()
        {
            var maCongTy = HttpContext.Session.GetInt32("MaTaiKhoanCongTy");
            if (maCongTy == null) return RedirectToAction("DangNhap", "taiKhoanCongTy");

            var congTy = db.GetById(maCongTy.Value);
            if (congTy == null) return RedirectToAction("DangNhap", "taiKhoanCongTy");

            return View("capNhatThongTinCongTy", congTy); 
        }

        [HttpPost]
        public IActionResult CapNhatThongTin(TaiKhoanCongTyModel model)
        {
            var maCongTy = HttpContext.Session.GetInt32("MaTaiKhoanCongTy");
            if (maCongTy == null) return RedirectToAction("DangNhap", "taiKhoanCongTy");

            // 1. Kiểm tra dữ liệu cơ bản
            if (!string.IsNullOrEmpty(model.Email))
            {
                if (!Regex.IsMatch(model.Email, @"^[^@\s]+@[^@\s]+\.[^@\s]+$"))
                {
                    ViewBag.LoiCapNhat = "Email không hợp lệ.";
                    ViewBag.ActiveTab = "info";
                    return View("capNhatThongTinCongTy", db.GetById(maCongTy.Value));
                }
                if (db.KiemTraEmailTonTai(model.Email, maCongTy.Value))
                {
                    ViewBag.LoiCapNhat = "Email này đã được sử dụng.";
                    ViewBag.ActiveTab = "info";
                    return View("capNhatThongTinCongTy", db.GetById(maCongTy.Value));
                }
            }

            if (!string.IsNullOrEmpty(model.Sdt))
            {
                if (!Regex.IsMatch(model.Sdt, @"^(03|05|07|08|09)\d{8}$"))
                {
                    ViewBag.LoiCapNhat = "Số điện thoại không hợp lệ.";
                    ViewBag.ActiveTab = "info";
                    return View("capNhatThongTinCongTy", db.GetById(maCongTy.Value));
                }
                if (db.KiemTraSdtTonTai(model.Sdt, maCongTy.Value))
                {
                    ViewBag.LoiCapNhat = "Số điện thoại này đã được sử dụng.";
                    ViewBag.ActiveTab = "info";
                    return View("capNhatThongTinCongTy", db.GetById(maCongTy.Value));
                }
            }

            // 2. Xử lý Upload Logo
            var congTyHienTai = db.GetById(maCongTy.Value);
            if (model.LogoFile != null && model.LogoFile.Length > 0)
            {
                var uploadsFolder = Path.Combine(_environment.WebRootPath, "uploads", "logos");
                if (!Directory.Exists(uploadsFolder)) Directory.CreateDirectory(uploadsFolder);

                var uniqueFileName = Guid.NewGuid().ToString() + "_" + model.LogoFile.FileName;
                var filePath = Path.Combine(uploadsFolder, uniqueFileName);

                using (var fileStream = new FileStream(filePath, FileMode.Create))
                {
                    model.LogoFile.CopyTo(fileStream);
                }
                model.Logo = "/uploads/logos/" + uniqueFileName;
            }
            else
            {
                if (congTyHienTai != null) model.Logo = congTyHienTai.Logo;
            }

            // 3. GHÉP ĐỊA CHỈ CHUẨN LOGIC (Quan trọng)
            // Kiểm tra xem người dùng có nhập/chọn địa chỉ không
            if (!string.IsNullOrEmpty(model.DiaChiChiTiet) || !string.IsNullOrEmpty(model.TenPhuongXa) || !string.IsNullOrEmpty(model.TenTinh))
            {
                var diaChiArr = new List<string>();
                
                // Thứ tự ghép: Địa chỉ chi tiết -> Phường/Xã -> Tỉnh/Thành phố
                if (!string.IsNullOrEmpty(model.DiaChiChiTiet)) diaChiArr.Add(model.DiaChiChiTiet.Trim());
                if (!string.IsNullOrEmpty(model.TenPhuongXa)) diaChiArr.Add(model.TenPhuongXa.Trim());
                if (!string.IsNullOrEmpty(model.TenTinh)) diaChiArr.Add(model.TenTinh.Trim());
                
                // Nối bằng dấu phẩy
                model.DiaChi = string.Join(", ", diaChiArr);
            }

            // 4. Kiểm tra tên đăng nhập
            if (congTyHienTai != null && model.TenDangNhap != congTyHienTai.TenDangNhap)
            {
                if (db.KiemTraTenDangNhapTonTai(model.TenDangNhap))
                {
                    ViewBag.LoiCapNhat = "Tên đăng nhập đã tồn tại.";
                    ViewBag.ActiveTab = "info";
                    return View("capNhatThongTinCongTy", db.GetById(maCongTy.Value));
                }
                HttpContext.Session.SetString("TenDangNhapCongTy", model.TenDangNhap);
            }

            // 5. Lưu vào Database
            model.MaTaiKhoanCongTy = maCongTy.Value;
            db.CapNhatThongTin(model);

            ViewBag.ThongBao = "Cập nhật thành công!";
            ViewBag.ActiveTab = "info";
            
            return View("capNhatThongTinCongTy", db.GetById(maCongTy.Value));
        }

        [HttpPost]
        public IActionResult DoiMatKhau(string matKhauCu, string matKhauMoi, string xacNhanMatKhau)
        {
            var maCongTy = HttpContext.Session.GetInt32("MaTaiKhoanCongTy");
            if (maCongTy == null) return RedirectToAction("DangNhap", "taiKhoanCongTy");

            if (matKhauMoi != xacNhanMatKhau)
            {
                ViewBag.LoiDoiMatKhau = "Mật khẩu xác nhận không khớp.";
            }
            else if (!db.DoiMatKhau(maCongTy.Value, matKhauCu, matKhauMoi))
            {
                ViewBag.LoiDoiMatKhau = "Mật khẩu cũ không chính xác.";
            }
            else
            {
                ViewBag.ThongBaoDoiMatKhau = "Đổi mật khẩu thành công!";
            }

            ViewBag.ActiveTab = "password";
            return View("capNhatThongTinCongTy", db.GetById(maCongTy.Value));
        }
    }
}