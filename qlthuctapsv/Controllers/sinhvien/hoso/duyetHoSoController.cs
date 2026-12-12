using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using qlthuctapsv.Models.sinhvien.hoso;
using qlthuctapsv.Models.congty.tuyendung.danhmucvitri;
using qlthuctapsv.Services;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace qlthuctapsv.Controllers.congty.tuyendung
{
    public class duyetHoSoController : Controller
    {
        private readonly NopHoSoDBHandle db;
        private readonly DanhMucViTriDBHandle dbViTri;
        private readonly FirebaseNotificationService firebase;

        public duyetHoSoController(IConfiguration configuration, FirebaseNotificationService firebase)
        {
            db = new NopHoSoDBHandle(configuration);
            dbViTri = new DanhMucViTriDBHandle(configuration);
            this.firebase = firebase;
        }

        private int MaCongTy => HttpContext.Session.GetInt32("MaTaiKhoanCongTy") ?? 0;
        private string TenCongTy => HttpContext.Session.GetString("TenCongTy") ?? HttpContext.Session.GetString("TenDangNhapCongTy") ?? "Doanh nghiệp";

        [HttpGet("congty/hoso")]
        public IActionResult Index(string? tuKhoa, DateTime? tuNgay, DateTime? denNgay, int? trangThai, int? maViTri)
        {
            if (MaCongTy <= 0)
                return Redirect("/taiKhoanCongTy/dang-nhap");

            ViewBag.TuKhoa = tuKhoa;
            ViewBag.TuNgay = tuNgay?.ToString("yyyy-MM-dd");
            ViewBag.DenNgay = denNgay?.ToString("yyyy-MM-dd");
            ViewBag.TrangThai = trangThai;
            ViewBag.MaViTri = maViTri;
            ViewBag.DanhSachViTri = dbViTri.GetAllDangHoatDong(MaCongTy);

            if (tuNgay.HasValue && denNgay.HasValue && tuNgay.Value.Date > denNgay.Value.Date)
            {
                TempData["Error"] = "Ngày bắt đầu không được lớn hơn ngày kết thúc";
                return View("duyetHoSo", new List<NopHoSoModel>());
            }

            try
            {
                var danhSach = db.TimKiemHoSoCongTy(
                    MaCongTy,
                    tuKhoa,
                    tuNgay,
                    denNgay,
                    trangThai,
                    maViTri);

                return View("duyetHoSo", danhSach ?? new List<NopHoSoModel>());
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine("[DUYET_HO_SO_INDEX] " + ex);

                TempData["Error"] = "Không thể tải danh sách hồ sơ";

                return View("duyetHoSo", new List<NopHoSoModel>());
            }
        }

        [HttpGet("congty/hoso/api/danh-sach")]
        public IActionResult DanhSachApi(
            string? tuKhoa,
            DateTime? tuNgay,
            DateTime? denNgay,
            int? trangThai,
            int? maViTri)
        {
            if (MaCongTy <= 0)
                return Unauthorized(new { success = false });

            if (tuNgay.HasValue && denNgay.HasValue &&
                tuNgay.Value.Date > denNgay.Value.Date)
            {
                return BadRequest(new
                {
                    success = false,
                    message = "Khoảng ngày không hợp lệ"
                });
            }

            try
            {
                var data = db.TimKiemHoSoCongTy(
                    MaCongTy,
                    tuKhoa,
                    tuNgay,
                    denNgay,
                    trangThai,
                    maViTri) ?? new List<NopHoSoModel>();

                return Ok(new
                {
                    success = true,
                    total = data.Count,
                    data
                });
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine("[DUYET_HO_SO_API] " + ex);

                return StatusCode(500, new
                {
                    success = false,
                    message = "Không thể tải danh sách hồ sơ"
                });
            }
        }

        [HttpGet("congty/hoso/chi-tiet/{id:int}")]
        public IActionResult ChiTiet(int id)
        {
            if (MaCongTy <= 0)
            {
                return Unauthorized(new
                {
                    success = false,
                    message = "Vui lòng đăng nhập"
                });
            }

            if (id <= 0)
                return BadRequest(new { success = false });

            try
            {
                var danhSach = db.GetHoSoCongTy(MaCongTy);

                if (danhSach == null ||
                    !danhSach.Any(x => x.MaNopHoSo == id))
                {
                    return NotFound(new
                    {
                        success = false,
                        message = "Hồ sơ không thuộc công ty"
                    });
                }

                var hoSo = db.GetChiTiet(id);

                return hoSo == null
                    ? NotFound(new { success = false })
                    : Ok(new { success = true, data = hoSo });
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine("[DUYET_HO_SO_CHI_TIET] " + ex);

                return StatusCode(500, new
                {
                    success = false,
                    message = "Lỗi tải chi tiết hồ sơ"
                });
            }
        }

        [HttpPost("congty/hoso/cap-nhat")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CapNhat(
            int id,
            int trangThai,
            string? ghiChuCongTy,
            DateTime? ngayHenPhongVan)
        {
            if (MaCongTy <= 0)
                return Unauthorized();

            if (id <= 0 ||
                trangThai < 0 ||
                trangThai > 4 ||
                ghiChuCongTy?.Length > 5000)
            {
                TempData["Error"] = "Thông tin cập nhật không hợp lệ";
                return RedirectToAction(nameof(Index));
            }

            if (trangThai == 2 &&
                (!ngayHenPhongVan.HasValue ||
                 ngayHenPhongVan.Value <= DateTime.Now))
            {
                TempData["Error"] = "Ngày phỏng vấn phải nằm trong tương lai";
                return RedirectToAction(nameof(Index));
            }

            try
            {
                var (result, maTinTuyenDung, soLuongThayDoi) = db.CapNhatTrangThaiVaTruSoLuong(
                    id,
                    MaCongTy,
                    trangThai,
                    ghiChuCongTy,
                    ngayHenPhongVan);

                if (!result)
                {
                    TempData["Error"] = "Không tìm thấy hồ sơ hoặc không có quyền cập nhật";
                    return RedirectToAction(nameof(Index));
                }

                var hoSo = db.GetChiTiet(id);
                string ttHoSo = trangThai switch
                {
                    1 => "Chờ duyệt",
                    2 => "Tiếp nhận hồ sơ",
                    3 => "Mời phỏng vấn",
                    4 => "Tiếp nhận thực tập",
                    5 => "Từ chối hồ sơ",
                    _ => "Cập nhật hồ sơ"
                };
                string henPv = ngayHenPhongVan?.ToString("dd/MM/yyyy HH:mm") ?? "";
                int maTkSv = hoSo?.MaTaiKhoanSinhVien ?? 0;
                string tenDangNhapSV = db.LayTenDangNhapTheoMaTaiKhoan(maTkSv);
                await firebase.GuiThongBaoHoSoAsync("sua", id, maTkSv, TenCongTy, ttHoSo, ghiChuCongTy ?? "", henPv, tenDangNhapSV);

                if (soLuongThayDoi && maTinTuyenDung > 0)
                {
                    await firebase.GuiThongBaoTuyenDungAsync("sua", maTinTuyenDung);
                }

                if (trangThai == 4)
                {
                    string targetNvtt = !string.IsNullOrWhiteSpace(tenDangNhapSV) ? tenDangNhapSV : maTkSv.ToString();
                    await firebase.GuiThongBaoNhanVienThucTapAsync("them", 0, TenCongTy, "", targetNvtt);
                }

                TempData["Success"] = "Cập nhật hồ sơ thành công";
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine("[DUYET_HO_SO_CAP_NHAT] " + ex);

                TempData["Error"] = "Không thể cập nhật hồ sơ";
            }

            return RedirectToAction(nameof(Index));
        }

        [HttpPost("congty/hoso/xoa")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Xoa([FromForm] int maNopHoSo)
        {
            if (MaCongTy <= 0)
                return Unauthorized();

            if (maNopHoSo <= 0)
            {
                TempData["Error"] = "Mã hồ sơ không hợp lệ";
                return RedirectToAction(nameof(Index));
            }

            try
            {
                var hoSo = db.GetChiTiet(maNopHoSo);
                bool result = db.XoaHoSo(maNopHoSo, MaCongTy);

                if (!result)
                {
                    TempData["Error"] = "Không tìm thấy hồ sơ hoặc không có quyền xóa";
                    return RedirectToAction(nameof(Index));
                }

                await firebase.GuiThongBaoHoSoAsync("xoa", maNopHoSo, hoSo?.MaTaiKhoanSinhVien ?? 0);

                if (hoSo != null && hoSo.MaTinTuyenDung > 0 && hoSo.TrangThai == 4)
                {
                    await firebase.GuiThongBaoTuyenDungAsync("sua", hoSo.MaTinTuyenDung);
                }

                TempData["Success"] = "Xóa hồ sơ thành công";
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine("[DUYET_HO_SO_XOA] " + ex);

                TempData["Error"] = "Không thể xóa hồ sơ";
            }

            return RedirectToAction(nameof(Index));
        }
    }
}