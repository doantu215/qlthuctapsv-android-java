using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using qlthuctapsv.Models.giaovien.nhiemvu;
using qlthuctapsv.Models.sinhvien.nhatky;
using qlthuctapsv.Services;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace qlthuctapsv.Controllers.giaovien.nhatky
{
    [Route("giaovien/nhat-ky")]
    public class NhatKyGiaoVienController : Controller
    {
        private readonly NhatKySinhVienDBHandle db;
        private readonly GiaoVienNhiemVuDBHandle dbGv;
        private readonly FirebaseNotificationService firebase;

        public NhatKyGiaoVienController(IConfiguration configuration, FirebaseNotificationService firebaseNotificationService)
        {
            db = new NhatKySinhVienDBHandle(configuration);
            dbGv = new GiaoVienNhiemVuDBHandle(configuration);
            firebase = firebaseNotificationService;
        }

        private int MaGiaoVien => HttpContext.Session.GetInt32("MaTaiKhoanGiaoVien") ?? 0;
        private string TenGiaoVien => HttpContext.Session.GetString("TenDangNhapGiaoVien") ?? "";

        [HttpGet("")]
        public async Task<IActionResult> Index(
            string? tuKhoa,
            int? maKhoa,
            int? maLop,
            int? trangThai,
            DateTime? tuNgay,
            DateTime? denNgay)
        {
            if (string.IsNullOrEmpty(TenGiaoVien))
            {
                return RedirectToAction("DangNhap", "taiKhoanGiaoVien");
            }

            ViewBag.TuKhoa = tuKhoa;
            ViewBag.MaKhoa = maKhoa;
            ViewBag.MaLop = maLop;
            ViewBag.TrangThai = trangThai;
            ViewBag.TuNgay = tuNgay?.ToString("yyyy-MM-dd");
            ViewBag.DenNgay = denNgay?.ToString("yyyy-MM-dd");

            try
            {
                ViewBag.DanhSachKhoa = await dbGv.LayDanhSachKhoaAsync();
                ViewBag.DanhSachLop = await dbGv.LayDanhSachLopAsync(maKhoa, null);

                var list = await db.LayDanhSachNhatKyGiaoVienAsync(maKhoa, maLop, tuKhoa, trangThai, tuNgay, denNgay);
                return View("~/Views/giaovien/nhatky/Index.cshtml", list ?? new List<NhatKySinhVienModel>());
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine("GV_NHATKY_INDEX: " + ex);
                TempData["Loi"] = "Lỗi khi tải danh sách nhật ký thực tập: " + ex.Message;
                return View("~/Views/giaovien/nhatky/Index.cshtml", new List<NhatKySinhVienModel>());
            }
        }

        [HttpGet("in-danh-sach")]
        public async Task<IActionResult> InDanhSach(
            string? tuKhoa,
            int? maKhoa,
            int? maLop,
            int? trangThai,
            DateTime? tuNgay,
            DateTime? denNgay)
        {
            if (string.IsNullOrEmpty(TenGiaoVien))
            {
                return RedirectToAction("DangNhap", "taiKhoanGiaoVien");
            }

            try
            {
                var list = await db.LayDanhSachNhatKyGiaoVienAsync(maKhoa, maLop, tuKhoa, trangThai, tuNgay, denNgay);
                return View("~/Views/giaovien/nhatky/inDanhSach.cshtml", list ?? new List<NhatKySinhVienModel>());
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine("GV_NHATKY_IN: " + ex);
                return View("~/Views/giaovien/nhatky/inDanhSach.cshtml", new List<NhatKySinhVienModel>());
            }
        }

        [HttpGet("api/danh-sach")]
        [HttpGet("api/kiem-tra-cap-nhat")]
        public async Task<IActionResult> ApiDanhSach(
            string? tuKhoa,
            int? maKhoa,
            int? maLop,
            int? trangThai,
            DateTime? tuNgay,
            DateTime? denNgay)
        {
            if (string.IsNullOrEmpty(TenGiaoVien)) return Unauthorized(new { success = false, message = "Chưa đăng nhập" });

            try
            {
                var list = await db.LayDanhSachNhatKyGiaoVienAsync(maKhoa, maLop, tuKhoa, trangThai, tuNgay, denNgay);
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
            if (string.IsNullOrEmpty(TenGiaoVien)) return Unauthorized(new { success = false, message = "Chưa đăng nhập" });

            try
            {
                var data = await db.LayChiTietNhatKyAsync(id);
                if (data == null)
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
        public async Task<IActionResult> DanhGia([FromForm] int maNhatKy, [FromForm] decimal diem, [FromForm] string? nhanXet, [FromForm] int trangThaiDuyet)
        {
            if (string.IsNullOrEmpty(TenGiaoVien)) return Unauthorized(new { success = false, message = "Chưa đăng nhập" });

            if (diem < 0 || diem > 10)
            {
                return BadRequest(new { success = false, message = "Điểm đánh giá phải từ 0 đến 10" });
            }

            try
            {
                var detail = await db.LayChiTietNhatKyAsync(maNhatKy);
                if (detail == null)
                {
                    return NotFound(new { success = false, message = "Không tìm thấy nhật ký này" });
                }

                bool kq = await db.GiaoVienDanhGiaNhatKyAsync(maNhatKy, MaGiaoVien, diem, nhanXet ?? "", trangThaiDuyet);
                if (kq)
                {
                    _ = firebase.GuiThongBaoNhatKyAsync(
                        "giao_vien_danh_gia",
                        maNhatKy,
                        !string.IsNullOrEmpty(TenGiaoVien) ? TenGiaoVien : "Giáo viên hướng dẫn",
                        detail.TieuDe,
                        detail.TenDangNhapSinhVien ?? "",
                        diem,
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

        [HttpGet("lop-theo-khoa/{maKhoa:int}")]
        public async Task<IActionResult> LopTheoKhoa(int maKhoa)
        {
            try
            {
                var lops = await dbGv.LayDanhSachLopAsync(maKhoa, null);
                return Ok(lops);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message });
            }
        }
    }
}
