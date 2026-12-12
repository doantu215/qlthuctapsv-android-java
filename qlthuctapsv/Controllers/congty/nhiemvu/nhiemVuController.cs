using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using qlthuctapsv.Models.congty.nhiemvu;
using qlthuctapsv.Services;
using System;
using System.Collections.Generic;

namespace qlthuctapsv.Controllers.congty.nhiemvu
{
    [Route("congty/nhiem-vu")]
    public class nhiemVuController : Controller
    {
        private readonly NhiemVuDBHandle db;
        private readonly FirebaseNotificationService _firebase;

        public nhiemVuController(IConfiguration configuration, FirebaseNotificationService firebase)
        {
            db = new NhiemVuDBHandle(configuration);
            _firebase = firebase;
        }

        private int MaCongTy => HttpContext.Session.GetInt32("MaTaiKhoanCongTy") ?? 0;
        private string TenCongTy => HttpContext.Session.GetString("TenCongTy") ?? HttpContext.Session.GetString("TenDangNhapCongTy") ?? "Doanh nghiệp";

        [HttpGet("")]
        public IActionResult Index(string? tuKhoa, int? trangThai, int? maNhanVien)
        {
            if (MaCongTy == 0) return RedirectToAction("DangNhap", "TaiKhoanCongTy");
            ViewBag.TuKhoa = tuKhoa;
            ViewBag.TrangThai = trangThai;
            ViewBag.MaNhanVien = maNhanVien;
            try
            {
                var list = db.GetAll(MaCongTy, tuKhoa, trangThai, maNhanVien);
                return View("nhiemVu", list ?? new List<NhiemVuModel>());
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine("NV_INDEX: " + ex);
                TempData["Loi"] = "Không thể tải danh sách nhiệm vụ";
                return View("nhiemVu", new List<NhiemVuModel>());
            }
        }

        [HttpGet("chi-tiet/{id:int}")]
        public IActionResult ChiTiet(int id)
        {
            if (MaCongTy == 0) return Unauthorized();
            var data = db.GetById(id, MaCongTy);
            return data == null ? NotFound() : Ok(data);
        }

        [HttpGet("api/vi-tri")]
        public IActionResult GetViTri()
        {
            if (MaCongTy == 0) return Unauthorized(new { success = false });
            return Ok(new { success = true, data = db.GetViTriByCongTy(MaCongTy) });
        }

        [HttpGet("api/nhan-vien")]
        public IActionResult GetNhanVien(int maDanhMucViTri)
        {
            if (MaCongTy == 0) return Unauthorized(new { success = false });
            if (maDanhMucViTri <= 0) return BadRequest(new { success = false, message = "Chưa chọn vị trí" });
            return Ok(new { success = true, data = db.GetNhanVienTheoViTri(MaCongTy, maDanhMucViTri) });
        }

        [HttpPost("them")]
        public IActionResult Them([FromBody] ThemNhiemVuRequest req)
        {
            if (MaCongTy == 0) return Unauthorized(new { success = false });
            if (req == null || req.MaNhanVienThucTap <= 0)
                return BadRequest(new { success = false, message = "Chưa chọn nhân viên" });
            if (string.IsNullOrWhiteSpace(req.TieuDe))
                return BadRequest(new { success = false, message = "Tiêu đề không được trống" });
            if (req.MucDoUuTien < 1 || req.MucDoUuTien > 3)
                return BadRequest(new { success = false, message = "Mức độ ưu tiên không hợp lệ" });
            if (req.HanHoanThanh.Date < DateTime.Now.Date)
                return BadRequest(new { success = false, message = "Hạn phải từ hôm nay" });

            try
            {
                var model = new NhiemVuModel
                {
                    TieuDe = req.TieuDe.Trim(),
                    MoTa = req.MoTa,
                    MaNhanVienThucTap = req.MaNhanVienThucTap,
                    MucDoUuTien = req.MucDoUuTien,
                    HanHoanThanh = req.HanHoanThanh
                };
                int id = db.Them(model, MaCongTy, req.ChiTiet);
                if (id > 0)
                {
                    string tenDangNhapSV = db.LayTenDangNhapTheoNhiemVu(id);
                    _ = _firebase.GuiThongBaoNhiemVuAsync("them", id, 0, req.TieuDe.Trim(), TenCongTy, "", 0, tenDangNhapSV);
                    return Ok(new { success = true, id, message = "Giao nhiệm vụ thành công" });
                }
                return BadRequest(new { success = false, message = "Nhân viên không thuộc công ty hoặc chưa xác nhận tiếp nhận" });
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine("NV_THEM: " + ex);
                return StatusCode(500, new { success = false, message = "Lỗi khi thêm" });
            }
        }

        [HttpPost("cap-nhat")]
        public IActionResult CapNhat([FromForm] NhiemVuModel model)
        {
            if (MaCongTy == 0) return RedirectToAction("DangNhap", "TaiKhoanCongTy");
            if (model == null || model.MaNhiemVu <= 0)
            {
                TempData["Loi"] = "Thông tin không hợp lệ";
                return RedirectToAction(nameof(Index));
            }
            try
            {
                bool ok = db.CapNhat(model, MaCongTy);
                if (ok)
                {
                    string tenDangNhapSV = db.LayTenDangNhapTheoNhiemVu(model.MaNhiemVu);
                    _ = _firebase.GuiThongBaoNhiemVuAsync("sua", model.MaNhiemVu, 0, model.TieuDe?.Trim() ?? "Nhiệm vụ", TenCongTy, "", 0, tenDangNhapSV);
                    TempData["ThongBao"] = "Cập nhật thành công";
                }
                else
                {
                    TempData["Loi"] = "Không tìm thấy nhiệm vụ";
                }
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine("NV_CAPNHAT: " + ex);
                TempData["Loi"] = "Lỗi cập nhật";
            }
            return RedirectToAction(nameof(Index));
        }

        [HttpPost("xoa/{id:int}")]
        public IActionResult Xoa(int id)
        {
            if (MaCongTy == 0) return RedirectToAction("DangNhap", "TaiKhoanCongTy");
            try
            {
                string tenDangNhapSV = db.LayTenDangNhapTheoNhiemVu(id);
                bool ok = db.Xoa(id, MaCongTy);
                if (ok)
                {
                    _ = _firebase.GuiThongBaoNhiemVuAsync("xoa", id, 0, "Nhiệm vụ", TenCongTy, "", 0, tenDangNhapSV);
                    TempData["ThongBao"] = "Đã xóa";
                }
                else
                {
                    TempData["Loi"] = "Không thể xóa";
                }
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine("NV_XOA: " + ex);
                TempData["Loi"] = "Lỗi xóa";
            }
            return RedirectToAction(nameof(Index));
        }
    }
}