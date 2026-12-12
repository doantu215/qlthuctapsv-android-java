using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using qlthuctapsv.Models.congty.danhgia;
using qlthuctapsv.Services;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace qlthuctapsv.Controllers.congty.danhgia
{
    [Route("congty/danh-gia")]
    public class DanhGiaCongTyController : Controller
    {
        private readonly DanhGiaThucTapDBHandle db;
        private readonly FirebaseNotificationService firebase;

        public DanhGiaCongTyController(IConfiguration configuration, FirebaseNotificationService firebaseService)
        {
            db = new DanhGiaThucTapDBHandle(configuration);
            firebase = firebaseService;
        }

        private int MaCongTy => HttpContext.Session.GetInt32("MaTaiKhoanCongTy") ?? 0;
        private string TenCongTy => HttpContext.Session.GetString("TenDangNhapCongTy") ?? "";

        [HttpGet("")]
        public async Task<IActionResult> Index(
            string? tuKhoa,
            int? maDanhMucViTri,
            int? trangThai,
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
            ViewBag.TuNgay = tuNgay?.ToString("yyyy-MM-dd");
            ViewBag.DenNgay = denNgay?.ToString("yyyy-MM-dd");

            try
            {
                ViewBag.DanhSachViTri = await db.LayDanhSachViTriCongTyAsync(MaCongTy);
                var list = await db.LayDanhSachDanhGiaCongTyAsync(MaCongTy, tuKhoa, maDanhMucViTri, trangThai, tuNgay, denNgay);
                return View("~/Views/congty/danhgia/Index.cshtml", list ?? new List<DanhGiaThucTapModel>());
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine("CT_DANHGIA_INDEX: " + ex);
                TempData["Loi"] = "Lỗi khi tải danh sách đánh giá thực tập: " + ex.Message;
                return View("~/Views/congty/danhgia/Index.cshtml", new List<DanhGiaThucTapModel>());
            }
        }

        [HttpGet("api/danh-sach")]
        [HttpGet("api/kiem-tra-cap-nhat")]
        public async Task<IActionResult> ApiDanhSach(
            string? tuKhoa,
            int? maDanhMucViTri,
            int? trangThai,
            DateTime? tuNgay,
            DateTime? denNgay)
        {
            if (MaCongTy == 0) return Unauthorized(new { success = false, message = "Chưa đăng nhập" });

            try
            {
                var list = await db.LayDanhSachDanhGiaCongTyAsync(MaCongTy, tuKhoa, maDanhMucViTri, trangThai, tuNgay, denNgay);
                return Ok(new { success = true, data = list });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = ex.Message });
            }
        }

        [HttpGet("api/nhan-vien-ket-thuc")]
        public async Task<IActionResult> ApiNhanVienKetThuc(int? maDanhMucViTri)
        {
            if (MaCongTy == 0) return Unauthorized(new { success = false, message = "Chưa đăng nhập" });

            try
            {
                var list = await db.LayDanhSachNhanVienKetThucTheoViTriAsync(MaCongTy, maDanhMucViTri);
                return Ok(new { success = true, data = list });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = ex.Message });
            }
        }

        [HttpGet("api/thong-tin-nhan-vien/{maNhanVien:int}")]
        public async Task<IActionResult> ApiThongTinNhanVien(int maNhanVien)
        {
            if (MaCongTy == 0) return Unauthorized(new { success = false, message = "Chưa đăng nhập" });
            if (maNhanVien <= 0) return BadRequest(new { success = false, message = "Mã nhân viên không hợp lệ" });

            try
            {
                var info = await db.LayChiTietNhanVienDanhGiaAsync(maNhanVien, MaCongTy);
                if (info == null)
                {
                    return NotFound(new { success = false, message = "Không tìm thấy thông tin nhân viên này" });
                }
                return Ok(new { success = true, data = info });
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
                var data = await db.LayChiTietDanhGiaAsync(id);
                if (data == null || data.MaTaiKhoanCongTy != MaCongTy)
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

        [HttpPost("luu-danh-gia")]
        public async Task<IActionResult> LuuDanhGia(
            [FromForm] int maNhanVienThucTap,
            [FromForm] string? diem,
            [FromForm] string nhanXet,
            [FromForm] string? nguoiDanhGia)
        {
            if (MaCongTy == 0) return Unauthorized(new { success = false, message = "Chưa đăng nhập" });

            if (maNhanVienThucTap <= 0)
            {
                return BadRequest(new { success = false, message = "Vui lòng chọn nhân viên thực tập" });
            }

            var diemChuan = (diem ?? "").Trim().Replace(',', '.');
            if (!decimal.TryParse(diemChuan, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out decimal diemSo) || diemSo < 0 || diemSo > 10)
            {
                return BadRequest(new { success = false, message = "Điểm đánh giá phải từ 0 đến 10" });
            }

            if (string.IsNullOrWhiteSpace(nhanXet))
            {
                return BadRequest(new { success = false, message = "Vui lòng nhập nhận xét đánh giá" });
            }

            try
            {
                var nvInfo = await db.LayChiTietNhanVienDanhGiaAsync(maNhanVienThucTap, MaCongTy);
                if (nvInfo == null)
                {
                    return NotFound(new { success = false, message = "Nhân viên không tồn tại hoặc không thuộc công ty" });
                }

                if (nvInfo.TrangThaiThucTap != 3)
                {
                    return BadRequest(new { success = false, message = "Chỉ nhân viên ở trạng thái Kết thúc mới được đánh giá" });
                }

                int maDanhGia = await db.CongTyLuuDanhGiaAsync(
                    maNhanVienThucTap,
                    MaCongTy,
                    diemSo,
                    nhanXet.Trim(),
                    !string.IsNullOrWhiteSpace(nguoiDanhGia) ? nguoiDanhGia.Trim() : nvInfo.NguoiHuongDan
                );

                if (maDanhGia > 0)
                {
                    _ = firebase.GuiThongBaoDanhGiaThucTapAsync(
                        "cong_ty_danh_gia",
                        maDanhGia,
                        !string.IsNullOrEmpty(TenCongTy) ? TenCongTy : "Doanh nghiệp",
                        nvInfo.HoTen,
                        nvInfo.TenDangNhap,
                        diemSo,
                        nhanXet.Trim()
                    );

                    return Ok(new { success = true, message = "Lưu đánh giá thực tập thành công!", maDanhGia });
                }

                return BadRequest(new { success = false, message = "Không thể lưu đánh giá thực tập" });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = "Lỗi khi lưu đánh giá: " + ex.Message });
            }
        }

        [HttpPost("xoa/{id:int}")]
        public async Task<IActionResult> Xoa(int id)
        {
            if (MaCongTy == 0) return Unauthorized(new { success = false, message = "Chưa đăng nhập" });

            try
            {
                bool kq = await db.XoaDanhGiaAsync(id, MaCongTy);
                if (kq)
                {
                    return Ok(new { success = true, message = "Đã xóa bản đánh giá thực tập" });
                }
                return BadRequest(new { success = false, message = "Không thể xóa hoặc giáo viên đã chấm điểm bản đánh giá này" });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = "Lỗi khi xóa: " + ex.Message });
            }
        }
    }
}
