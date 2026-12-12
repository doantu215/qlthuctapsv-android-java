using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using qlthuctapsv.Models.congty.danhgia;
using qlthuctapsv.Models.giaovien.nhiemvu;
using qlthuctapsv.Services;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace qlthuctapsv.Controllers.giaovien.danhgia
{
    [Route("giaovien/danh-gia")]
    public class DanhGiaGiaoVienController : Controller
    {
        private readonly DanhGiaThucTapDBHandle db;
        private readonly GiaoVienNhiemVuDBHandle dbGv;
        private readonly FirebaseNotificationService firebase;

        public DanhGiaGiaoVienController(IConfiguration configuration, FirebaseNotificationService firebaseService)
        {
            db = new DanhGiaThucTapDBHandle(configuration);
            dbGv = new GiaoVienNhiemVuDBHandle(configuration);
            firebase = firebaseService;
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

                var list = await db.LayDanhSachDanhGiaGiaoVienAsync(maKhoa, maLop, tuKhoa, trangThai, tuNgay, denNgay);
                return View("~/Views/giaovien/danhgia/Index.cshtml", list ?? new List<DanhGiaThucTapModel>());
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine("GV_DANHGIA_INDEX: " + ex);
                TempData["Loi"] = "Lỗi khi tải danh sách đánh giá thực tập: " + ex.Message;
                return View("~/Views/giaovien/danhgia/Index.cshtml", new List<DanhGiaThucTapModel>());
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
                var list = await db.LayDanhSachDanhGiaGiaoVienAsync(maKhoa, maLop, tuKhoa, trangThai, tuNgay, denNgay);
                return View("~/Views/giaovien/danhgia/inDanhSach.cshtml", list ?? new List<DanhGiaThucTapModel>());
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine("GV_DANHGIA_IN: " + ex);
                return View("~/Views/giaovien/danhgia/inDanhSach.cshtml", new List<DanhGiaThucTapModel>());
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
                var list = await db.LayDanhSachDanhGiaGiaoVienAsync(maKhoa, maLop, tuKhoa, trangThai, tuNgay, denNgay);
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
                var data = await db.LayChiTietDanhGiaAsync(id);
                if (data == null)
                {
                    return NotFound(new { success = false, message = "Không tìm thấy bản đánh giá" });
                }
                return Ok(new { success = true, data = data });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = ex.Message });
            }
        }

        [HttpPost("cham-diem")]
        public async Task<IActionResult> ChamDiem(
            [FromForm] int maDanhGia,
            [FromForm] decimal diem,
            [FromForm] string nhanXet)
        {
            if (string.IsNullOrEmpty(TenGiaoVien)) return Unauthorized(new { success = false, message = "Chưa đăng nhập" });

            if (maDanhGia <= 0)
            {
                return BadRequest(new { success = false, message = "Mã đánh giá không hợp lệ" });
            }

            if (diem < 0 || diem > 10)
            {
                return BadRequest(new { success = false, message = "Điểm đánh giá phải từ 0 đến 10" });
            }

            if (string.IsNullOrWhiteSpace(nhanXet))
            {
                return BadRequest(new { success = false, message = "Vui lòng nhập nhận xét của giáo viên" });
            }

            try
            {
                var detail = await db.LayChiTietDanhGiaAsync(maDanhGia);
                if (detail == null)
                {
                    return NotFound(new { success = false, message = "Không tìm thấy bản đánh giá này" });
                }

                bool kq = await db.GiaoVienLuuDanhGiaAsync(maDanhGia, MaGiaoVien, diem, nhanXet.Trim());
                if (kq)
                {
                    _ = firebase.GuiThongBaoDanhGiaThucTapAsync(
                        "giao_vien_danh_gia",
                        maDanhGia,
                        !string.IsNullOrEmpty(TenGiaoVien) ? TenGiaoVien : "Giáo viên hướng dẫn",
                        detail.HoTenSinhVien,
                        detail.TenDangNhapSinhVien,
                        diem,
                        nhanXet.Trim()
                    );

                    return Ok(new { success = true, message = "Giáo viên chấm điểm & đánh giá thành công!" });
                }

                return BadRequest(new { success = false, message = "Không thể cập nhật đánh giá của giáo viên" });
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
