using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using qlthuctapsv.Models.congty.nhanvienthuctap;
using qlthuctapsv.Services;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace qlthuctapsv.Controllers.congty.nhanvienthuctap
{
    [Route("congty/nhan-vien-thuc-tap")]
    public class nhanVienThucTapController : Controller
    {
        private readonly NhanVienThucTapDBHandle db;
        private readonly FirebaseNotificationService firebase;

        public nhanVienThucTapController(IConfiguration configuration, FirebaseNotificationService firebase)
        {
            db = new NhanVienThucTapDBHandle(configuration);
            this.firebase = firebase;
        }

        private int MaCongTy => HttpContext.Session.GetInt32("MaTaiKhoanCongTy") ?? 0;
        private string TenCongTy => HttpContext.Session.GetString("TenCongTy") ?? HttpContext.Session.GetString("TenDangNhapCongTy") ?? "Doanh nghiệp";

        [HttpGet("")]
        public IActionResult Index(string? tuKhoa, DateTime? tuNgay, DateTime? denNgay, string? viTri, int? trangThai)
        {
            if (MaCongTy == 0)
                return RedirectToAction("DangNhap", "TaiKhoanCongTy");

            ViewBag.TuKhoa = tuKhoa;
            ViewBag.TuNgay = tuNgay?.ToString("yyyy-MM-dd");
            ViewBag.DenNgay = denNgay?.ToString("yyyy-MM-dd");
            ViewBag.ViTri = viTri;
            ViewBag.TrangThai = trangThai;

            try
            {
                var tatCa = db.GetAll(MaCongTy, null, null, null) ?? new List<NhanVienThucTapModel>();
                ViewBag.DanhSachViTri = tatCa
                    .Select(x => x.TenViTri?.Trim())
                    .Where(x => !string.IsNullOrWhiteSpace(x))
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .OrderBy(x => x)
                    .ToList();

                if (tuNgay.HasValue && denNgay.HasValue && tuNgay.Value.Date > denNgay.Value.Date)
                {
                    TempData["Loi"] = "Ngày bắt đầu không được lớn hơn ngày kết thúc";
                    return View("nhanVienThucTap", new List<NhanVienThucTapModel>());
                }

                var danhSach = db.GetAll(MaCongTy, tuKhoa, tuNgay, denNgay) ?? new List<NhanVienThucTapModel>();
                if (!string.IsNullOrWhiteSpace(viTri))
                {
                    danhSach = danhSach.Where(x => string.Equals(x.TenViTri?.Trim(), viTri.Trim(), StringComparison.OrdinalIgnoreCase)).ToList();
                }
                if (trangThai.HasValue && trangThai.Value > 0)
                {
                    danhSach = danhSach.Where(x => x.TrangThaiThucTap == trangThai.Value).ToList();
                }

                return View("nhanVienThucTap", danhSach);
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine("NHAN_VIEN_INDEX: " + ex);
                TempData["Loi"] = "Không thể tải danh sách nhân viên thực tập";
                return View("nhanVienThucTap", new List<NhanVienThucTapModel>());
            }
        }

        [HttpGet("api/kiem-tra-cap-nhat")]
        public IActionResult ApiKiemTraCapNhat(string? tuKhoa, DateTime? tuNgay, DateTime? denNgay, string? viTri, int? trangThai)
        {
            if (MaCongTy == 0)
                return Unauthorized(new { success = false });

            try
            {
                var tatCa = db.GetAll(MaCongTy, null, null, null) ?? new List<NhanVienThucTapModel>();
                var viTriList = tatCa
                    .Select(x => x.TenViTri?.Trim())
                    .Where(x => !string.IsNullOrWhiteSpace(x))
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .OrderBy(x => x)
                    .ToList();

                var danhSach = db.GetAll(MaCongTy, tuKhoa, tuNgay, denNgay) ?? new List<NhanVienThucTapModel>();
                if (!string.IsNullOrWhiteSpace(viTri))
                {
                    danhSach = danhSach.Where(x => string.Equals(x.TenViTri?.Trim(), viTri.Trim(), StringComparison.OrdinalIgnoreCase)).ToList();
                }
                if (trangThai.HasValue && trangThai.Value > 0)
                {
                    danhSach = danhSach.Where(x => x.TrangThaiThucTap == trangThai.Value).ToList();
                }

                return Ok(new { success = true, data = danhSach, viTriList });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = ex.Message });
            }
        }

        [HttpGet("chi-tiet/{id:int}")]
        public IActionResult ChiTiet(int id)
        {
            if (MaCongTy == 0) return Unauthorized();
            if (id <= 0) return BadRequest();

            try
            {
                var data = db.GetById(id, MaCongTy);
                return data == null ? NotFound() : Ok(data);
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine("NHAN_VIEN_CHI_TIET: " + ex);
                return StatusCode(500);
            }
        }

        [HttpPost("them/{maNopHoSo:int}")]
        public async Task<IActionResult> Them(int maNopHoSo)
        {
            if (MaCongTy == 0)
                return Unauthorized(new { success = false });

            if (maNopHoSo <= 0)
                return BadRequest(new { success = false });

            try
            {
                int id = db.Them(maNopHoSo, MaCongTy);

                if (id > 0)
                {
                    string tenDangNhapSV = db.LayTenDangNhapTheoMaNhanVien(id);
                    await firebase.GuiThongBaoNhanVienThucTapAsync("them", id, TenCongTy, "", tenDangNhapSV);
                    return Ok(new { success = true, id, message = "Tiếp nhận nhân viên thực tập thành công" });
                }

                return BadRequest(new { success = false, message = "Hồ sơ chưa đủ điều kiện hoặc đã tồn tại nhân viên thực tập" });
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine("NHAN_VIEN_THEM: " + ex);
                return StatusCode(500, new { success = false, message = "Không thể tiếp nhận nhân viên" });
            }
        }

        [HttpPost("cap-nhat")]
        public async Task<IActionResult> CapNhat([FromForm] NhanVienThucTapModel model)
        {
            if (MaCongTy == 0)
                return RedirectToAction("DangNhap", "TaiKhoanCongTy");

            if (model == null || model.MaNhanVienThucTap <= 0)
            {
                TempData["Loi"] = "Thông tin nhân viên không hợp lệ";
                return RedirectToAction(nameof(Index));
            }

            if (model.TrangThaiThucTap < 1 || model.TrangThaiThucTap > 3)
            {
                TempData["Loi"] = "Trạng thái thực tập không hợp lệ";
                return RedirectToAction(nameof(Index));
            }

            if (model.NgayBatDau.HasValue && model.NgayKetThuc.HasValue && model.NgayBatDau.Value.Date > model.NgayKetThuc.Value.Date)
            {
                TempData["Loi"] = "Ngày bắt đầu không được lớn hơn ngày kết thúc";
                return RedirectToAction(nameof(Index));
            }

            try
            {
                bool ketQua = db.CapNhat(model, MaCongTy);

                if (ketQua)
                {
                    string ttText = model.TrangThaiThucTap switch
                    {
                        1 => "Đang thực tập",
                        2 => "Nghỉ phép",
                        3 => "Kết thúc",
                        _ => "Cập nhật"
                    };
                    string tenDangNhapSV = db.LayTenDangNhapTheoMaNhanVien(model.MaNhanVienThucTap);
                    await firebase.GuiThongBaoNhanVienThucTapAsync("sua", model.MaNhanVienThucTap, TenCongTy, ttText, tenDangNhapSV);
                    TempData["ThongBao"] = "Cập nhật nhân viên thực tập thành công";
                }
                else
                {
                    TempData["Loi"] = "Không tìm thấy nhân viên hoặc không có quyền cập nhật";
                }
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine("NHAN_VIEN_CAP_NHAT: " + ex);
                TempData["Loi"] = "Không thể cập nhật nhân viên thực tập";
            }

            return RedirectToAction(nameof(Index));
        }

        [HttpPost("xoa/{id:int}")]
        public async Task<IActionResult> Xoa(int id)
        {
            if (MaCongTy == 0)
                return RedirectToAction("DangNhap", "TaiKhoanCongTy");

            if (id <= 0)
            {
                TempData["Loi"] = "Mã nhân viên không hợp lệ";
                return RedirectToAction(nameof(Index));
            }

            try
            {
                bool ketQua = db.Xoa(id, MaCongTy);

                if (ketQua)
                {
                    // Tự động bắn thông báo xoá cho App Android
                    await firebase.GuiThongBaoNhanVienThucTapAsync("xoa", id);
                    TempData["ThongBao"] = "Xóa nhân viên thực tập thành công";
                }
                else
                {
                    TempData["Loi"] = "Không tìm thấy nhân viên hoặc không thể xóa";
                }
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine("NHAN_VIEN_XOA: " + ex);
                TempData["Loi"] = "Không thể xóa nhân viên thực tập";
            }

            return RedirectToAction(nameof(Index));
        }

        [HttpGet("api/danh-sach")]
        public IActionResult DanhSachApi(string? tuKhoa, DateTime? tuNgay, DateTime? denNgay)
        {
            if (MaCongTy == 0)
                return Unauthorized(new { success = false });

            if (tuNgay.HasValue && denNgay.HasValue && tuNgay.Value.Date > denNgay.Value.Date)
                return BadRequest(new { success = false, message = "Khoảng ngày không hợp lệ" });

            try
            {
                var data = db.GetAll(MaCongTy, tuKhoa, tuNgay, denNgay)
                    ?? new List<NhanVienThucTapModel>();

                return Ok(new
                {
                    success = true,
                    total = data.Count,
                    data
                });
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine("NHAN_VIEN_API: " + ex);
                return StatusCode(500, new { success = false });
            }
        }

        [HttpGet("/api/sinh-vien/nhan-vien-thuc-tap/{tenDangNhap}")]
        public IActionResult GetThongTinThucTapSinhVien(string tenDangNhap)
        {
            if (string.IsNullOrWhiteSpace(tenDangNhap))
                return BadRequest(new { success = false, message = "Thiếu tên đăng nhập" });

            try
            {
                var list = db.GetByTenDangNhap(tenDangNhap.Trim()) ?? new List<NhanVienThucTapModel>();
                return Ok(new
                {
                    success = true,
                    total = list.Count,
                    data = list
                });
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine("API_NV_SINHVIEN: " + ex);
                return StatusCode(500, new { success = false, message = "Lỗi máy chủ" });
            }
        }

        [HttpGet("/api/sinh-vien/nhan-vien-thuc-tap/id/{maSinhVien:int}")]
        public IActionResult GetThongTinThucTapTheoId(int maSinhVien)
        {
            if (maSinhVien <= 0)
                return BadRequest(new { success = false, message = "Mã sinh viên không hợp lệ" });

            try
            {
                var list = db.GetBySinhVien(maSinhVien) ?? new List<NhanVienThucTapModel>();
                return Ok(new
                {
                    success = true,
                    total = list.Count,
                    data = list
                });
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine("API_NV_SINHVIEN_ID: " + ex);
                return StatusCode(500, new { success = false, message = "Lỗi máy chủ" });
            }
        }
    }
}