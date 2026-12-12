using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using qlthuctapsv.Models.sinhvien.nhatky;
using qlthuctapsv.Services;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace qlthuctapsv.Controllers.congty.nhatky
{
    [Route("congty/nhat-ky")]
    public class NhatKyCongTyController : Controller
    {
        private readonly NhatKySinhVienDBHandle db;
        private readonly FirebaseNotificationService firebase;

        public NhatKyCongTyController(IConfiguration configuration, FirebaseNotificationService firebaseNotificationService)
        {
            db = new NhatKySinhVienDBHandle(configuration);
            firebase = firebaseNotificationService;
        }

        private int MaCongTy => HttpContext.Session.GetInt32("MaTaiKhoanCongTy") ?? 0;

        [HttpGet("")]
        public async Task<IActionResult> Index(
            string? tuKhoa,
            int? maDanhMucViTri,
            int? trangThai,
            int? maSinhVien,
            DateTime? tuNgay,
            DateTime? denNgay)
        {
            if (MaCongTy == 0)
            {
                return RedirectToAction("DangNhap", "TaiKhoanCongTy");
            }

            ViewBag.TuKhoa = tuKhoa;
            ViewBag.MaDanhMucViTri = maDanhMucViTri;
            ViewBag.TrangThai = trangThai;
            ViewBag.MaSinhVien = maSinhVien;
            ViewBag.TuNgay = tuNgay?.ToString("yyyy-MM-dd");
            ViewBag.DenNgay = denNgay?.ToString("yyyy-MM-dd");

            try
            {
                ViewBag.DanhSachViTri = await db.LayDanhSachViTriCongTyAsync(MaCongTy);
                var list = await db.LayDanhSachNhatKyCongTyAsync(MaCongTy, tuKhoa, trangThai, maSinhVien, tuNgay, denNgay, maDanhMucViTri);
                return View("~/Views/congty/nhatky/Index.cshtml", list ?? new List<NhatKySinhVienModel>());
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine("CT_NHATKY_INDEX: " + ex);
                TempData["Loi"] = "Lỗi khi tải danh sách nhật ký thực tập: " + ex.Message;
                return View("~/Views/congty/nhatky/Index.cshtml", new List<NhatKySinhVienModel>());
            }
        }

        [HttpGet("api/danh-sach")]
        [HttpGet("api/kiem-tra-cap-nhat")]
        public async Task<IActionResult> ApiDanhSach(
            string? tuKhoa,
            int? maDanhMucViTri,
            int? trangThai,
            int? maSinhVien,
            DateTime? tuNgay,
            DateTime? denNgay)
        {
            if (MaCongTy == 0) return Unauthorized(new { success = false, message = "Chưa đăng nhập" });

            try
            {
                var list = await db.LayDanhSachNhatKyCongTyAsync(MaCongTy, tuKhoa, trangThai, maSinhVien, tuNgay, denNgay, maDanhMucViTri);
                return Ok(new { success = true, data = list });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = ex.Message });
            }
        }

        [HttpGet("chi-tiet/{id:int}")]
        public async Task<IActionResult> ChiTiet(int id)
        {
            if (MaCongTy == 0) return Unauthorized(new { success = false, message = "Chưa đăng nhập" });

            try
            {
                var data = await db.LayChiTietNhatKyAsync(id);
                if (data == null || data.MaTaiKhoanCongTy != MaCongTy)
                {
                    return NotFound(new { success = false, message = "Không tìm thấy nhật ký" });
                }
                return Ok(new { success = true, data = data });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = ex.Message });
            }
        }

        [HttpPost("danh-gia")]
        public async Task<IActionResult> DanhGia([FromForm] int maNhatKy, [FromForm] string? diem, [FromForm] string? nhanXet, [FromForm] int trangThaiDuyet)
        {
            if (MaCongTy == 0) return Unauthorized(new { success = false, message = "Chưa đăng nhập" });

            var diemChuan = (diem ?? "").Trim().Replace(',', '.');
            if (!decimal.TryParse(diemChuan, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out decimal diemSo) || diemSo < 0 || diemSo > 10)
            {
                return BadRequest(new { success = false, message = "Điểm đánh giá phải từ 0 đến 10" });
            }

            try
            {
                var detail = await db.LayChiTietNhatKyAsync(maNhatKy);
                if (detail == null || detail.MaTaiKhoanCongTy != MaCongTy)
                {
                    return NotFound(new { success = false, message = "Không tìm thấy nhật ký này" });
                }

                bool kq = await db.CongTyDanhGiaNhatKyAsync(maNhatKy, MaCongTy, diemSo, nhanXet ?? "", trangThaiDuyet);
                if (kq)
                {
                    _ = firebase.GuiThongBaoNhatKyAsync(
                        "cong_ty_danh_gia",
                        maNhatKy,
                        detail.TenCongTy ?? "Doanh nghiệp",
                        detail.TieuDe,
                        detail.TenDangNhapSinhVien ?? "",
                        diemSo,
                        nhanXet ?? "",
                        trangThaiDuyet
                    );

                    return Ok(new { success = true, message = "Đánh giá nhật ký thành công!" });
                }

                return BadRequest(new { success = false, message = "Không thể cập nhật đánh giá" });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = "Lỗi khi lưu đánh giá: " + ex.Message });
            }
        }
    }
}
