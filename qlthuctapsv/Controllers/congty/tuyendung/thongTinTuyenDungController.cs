using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using qlthuctapsv.Models.congty.tuyendung.thongtintuyen;
using qlthuctapsv.Models.congty.tuyendung.danhmucvitri;
using qlthuctapsv.Services;
using System;
using System.Threading.Tasks;

namespace qlthuctapsv.Controllers.congty.tuyendung
{
    public class thongTinTuyenDungController : Controller
    {
        private readonly ThongTinTuyenDungDBHandle db;
        private readonly DanhMucViTriDBHandle dbViTri;
        private readonly FirebaseNotificationService firebase;

        public thongTinTuyenDungController(IConfiguration configuration, FirebaseNotificationService firebase)
        {
            db = new ThongTinTuyenDungDBHandle(configuration);
            dbViTri = new DanhMucViTriDBHandle(configuration);
            this.firebase = firebase;
        }

        private int? LayMaTaiKhoanCongTy() => HttpContext.Session.GetInt32("MaTaiKhoanCongTy");

        [HttpGet("api/tuyen-dung")]
        [Produces("application/json")]
        public IActionResult ApiDanhSachTuyenDung()
        {
            try { return Ok(db.GetAllDangHoatDong()); }
            catch (Exception ex) { Console.WriteLine(ex.Message); return StatusCode(500, new { success = false, message = "Lỗi lấy danh sách tuyển dụng" }); }
        }

        [HttpGet("api/tuyen-dung/chi-tiet/{id:int}")]
        [Produces("application/json")]
        public IActionResult ApiChiTietTuyenDung(int id)
        {
            if (id <= 0) return BadRequest(new { success = false, message = "Mã tin tuyển dụng không hợp lệ" });
            try
            {
                var tin = db.GetChiTietChoSinhVien(id);
                if (tin == null) return NotFound(new { success = false, message = "Tin tuyển dụng không tồn tại hoặc đã hết hạn" });
                return Ok(tin);
            }
            catch (Exception ex) { Console.WriteLine(ex.Message); return StatusCode(500, new { success = false, message = "Lỗi lấy chi tiết tuyển dụng" }); }
        }

        [HttpGet("congty/tuyendung/dang-tuyen-dung")]
        public IActionResult Index()
        {
            int? ma = LayMaTaiKhoanCongTy();
            if (ma == null) return Unauthorized();
            string diaChi = HttpContext.Session.GetString("DiaDiemCongTy") ?? "";
            if (string.IsNullOrWhiteSpace(diaChi))
            {
                diaChi = db.LayDiaChiCongTy(ma.Value);
                if (!string.IsNullOrWhiteSpace(diaChi))
                {
                    HttpContext.Session.SetString("DiaDiemCongTy", diaChi);
                }
            }
            ViewBag.DiaDiem = string.IsNullOrWhiteSpace(diaChi) ? "Chưa cập nhật" : diaChi;
            ViewBag.DanhSachViTri = dbViTri.GetAllDangHoatDong(ma.Value);
            return View("thongTinTuyenDung", db.GetAll(ma.Value));
        }

        [HttpPost("congty/tuyendung/Them")]
        public async Task<IActionResult> Them(thongTInTuyenModel model)
        {
            int? ma = LayMaTaiKhoanCongTy();
            if (ma == null) return Unauthorized();
            if (ModelState.IsValid)
            {
                try
                {
                    db.Them(model, ma.Value);
                    await firebase.GuiThongBaoTuyenDungAsync("them", model.MaTinTuyenDung);
                }
                catch (Exception ex) { Console.WriteLine("Lỗi thêm tin: " + ex.Message); }
            }
            return RedirectToAction(nameof(Index));
        }

        [HttpPost("congty/tuyendung/CapNhat")]
        public async Task<IActionResult> CapNhat(thongTInTuyenModel model)
        {
            int? ma = LayMaTaiKhoanCongTy();
            if (ma == null) return Unauthorized();
            if (ModelState.IsValid)
            {
                try
                {
                    db.CapNhat(model, ma.Value);
                    await firebase.GuiThongBaoTuyenDungAsync("sua", model.MaTinTuyenDung);
                }
                catch (Exception ex) { Console.WriteLine("Lỗi cập nhật tin: " + ex.Message); }
            }
            return RedirectToAction(nameof(Index));
        }

        [HttpPost("congty/tuyendung/Xoa")]
        public async Task<IActionResult> Xoa(int maTinTuyenDung)
        {
            int? ma = LayMaTaiKhoanCongTy();
            if (ma == null) return Unauthorized();
            try
            {
                db.Xoa(maTinTuyenDung, ma.Value);
                await firebase.GuiThongBaoTuyenDungAsync("xoa", maTinTuyenDung);
            }
            catch (Exception ex) { Console.WriteLine("Lỗi xóa tin: " + ex.Message); }
            return RedirectToAction(nameof(Index));
        }
    }
}