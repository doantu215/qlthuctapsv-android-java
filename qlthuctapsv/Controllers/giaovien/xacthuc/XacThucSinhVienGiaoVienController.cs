using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using qlthuctapsv.Models.giaovien.xacthuc;
using qlthuctapsv.Services;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace qlthuctapsv.Controllers.giaovien.xacthuc
{
    [Route("giaovien/sinh-vien")]
    [Route("giaovien/xacthuc")]
    public class XacThucSinhVienGiaoVienController : Controller
    {
#pragma warning disable IDE1006
        private readonly XacThucSinhVienDBHandle db;
        private readonly FirebaseNotificationService firebase;
#pragma warning restore IDE1006

        public XacThucSinhVienGiaoVienController(
            IConfiguration configuration,
            FirebaseNotificationService firebaseService,
            XacThucSinhVienDBHandle? dbHandle = null)
        {
            db = dbHandle ?? new XacThucSinhVienDBHandle(configuration);
            firebase = firebaseService;
        }

        private int MaGiaoVien => HttpContext.Session.GetInt32("MaTaiKhoanGiaoVien") ?? 1;

        [HttpGet("")]
        public async Task<IActionResult> Index(
            int? maKhoa, int? maNganh, int? maLop, int? trangThaiXacThuc, string? tuKhoa)
        {
            ViewBag.DanhSachKhoa = await db.LayDanhSachKhoaAsync();
            ViewBag.DanhSachNganh = await db.LayDanhSachNganhAsync();
            ViewBag.DanhSachLop = await db.LayDanhSachLopAsync(maKhoa, maNganh);

            ViewBag.SelectedKhoa = maKhoa;
            ViewBag.SelectedNganh = maNganh;
            ViewBag.SelectedLop = maLop;
            ViewBag.SelectedTrangThai = trangThaiXacThuc;
            ViewBag.TuKhoa = tuKhoa;

            var dsSinhVien = await db.LayDanhSachSinhVienAsync(maKhoa, maNganh, maLop, trangThaiXacThuc, tuKhoa);

            return View("~/Views/giaovien/xacthuc/xacthucsinhvien.cshtml", dsSinhVien);
        }

        [HttpGet("in-danh-sach")]
        public async Task<IActionResult> InDanhSach(
            int? maKhoa, int? maNganh, int? maLop, int? trangThaiXacThuc, string? tuKhoa)
        {
            var dsSinhVien = await db.LayDanhSachSinhVienAsync(maKhoa, maNganh, maLop, trangThaiXacThuc, tuKhoa);
            return View("~/Views/giaovien/xacthuc/in_danh_sach.cshtml", dsSinhVien);
        }

        [HttpGet("api/kiem-tra-cap-nhat")]
        public async Task<IActionResult> ApiKiemTraCapNhat(
            int? maKhoa, int? maNganh, int? maLop, int? trangThaiXacThuc, string? tuKhoa)
        {
            try
            {
                var ds = await db.LayDanhSachSinhVienAsync(maKhoa, maNganh, maLop, trangThaiXacThuc, tuKhoa);
                var data = ds.Select(x => new
                {
                    id = x.MaTaiKhoanSinhVien,
                    trangThai = x.TrangThaiXacThuc,
                    ngayGui = x.NgayGuiXacThuc?.ToString("dd/MM/yyyy HH:mm") ?? "",
                    anh = x.AnhXacThuc ?? "",
                    maSinhVien = x.MaSinhVien ?? "",
                    hoTen = x.HoTen ?? x.TenDangNhap ?? "",
                    tenDangNhap = x.TenDangNhap ?? "",
                    email = x.Email ?? "",
                    sdt = x.SDT ?? "",
                    tenLop = x.TenLop ?? "",
                    tenNganh = x.TenNganh ?? "",
                    tenKhoa = x.TenKhoa ?? "",
                    cccd = x.CCCD ?? "",
                    ngaySinh = x.NgaySinh.HasValue ? x.NgaySinh.Value.ToString("dd/MM/yyyy") : "",
                    gioiTinh = x.GioiTinh ?? "",
                    diaChi = x.DiaChi ?? ""
                });
                return Json(new { success = true, data });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        [HttpGet("api/lop")]
        public async Task<IActionResult> ApiLayDanhSachLop(int? maKhoa, int? maNganh)
        {
            try
            {
                var dsLop = await db.LayDanhSachLopAsync(maKhoa, maNganh);
                return Json(new { success = true, data = dsLop });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        [HttpGet("api/chi-tiet/{id}")]
        public async Task<IActionResult> ApiLayChiTiet(int id)
        {
            try
            {
                var sv = await db.LayChiTietSinhVienAsync(id);
                if (sv == null)
                {
                    return Json(new { success = false, message = "Không tìm thấy thông tin sinh viên." });
                }
                return Json(new { success = true, data = sv });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        [HttpPost("api/xu-ly-xac-thuc")]
        public async Task<IActionResult> ApiXuLyXacThuc([FromBody] XuLyXacThucRequest? req)
        {
            if (req == null || req.MaTaiKhoanSinhVien <= 0)
            {
                return Json(new { success = false, message = "Dữ liệu gửi lên không hợp lệ." });
            }

            try
            {
                var thanhCong = await db.XuLyXacThucAsync(req.MaTaiKhoanSinhVien, req.TrangThai, req.GhiChu, MaGiaoVien);
                if (thanhCong)
                {
                    try
                    {
                        var sv = await db.LayChiTietSinhVienAsync(req.MaTaiKhoanSinhVien);
                        string targetSv = !string.IsNullOrWhiteSpace(sv?.TenDangNhap) ? sv.TenDangNhap : req.MaTaiKhoanSinhVien.ToString();
                        await firebase.GuiThongBaoXacThucAsync(
                            targetSv,
                            req.TrangThai,
                            req.GhiChu ?? ""
                        );
                    }
                    catch
                    {
                    }

                    string thongBao = req.TrangThai switch
                    {
                        2 => "Xác thực thành công!",
                        3 => "Đã gửi yêu cầu xác thực lại kèm phản hồi cho sinh viên!",
                        0 => "Đã từ chối hồ sơ xác thực!",
                        _ => "Cập nhật trạng thái thành công!"
                    };

                    return Json(new { success = true, message = thongBao });
                }

                return Json(new { success = false, message = "Cập nhật thất bại. Vui lòng thử lại!" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Lỗi hệ thống: " + ex.Message });
            }
        }
    }

    public class XuLyXacThucRequest
    {
        public int MaTaiKhoanSinhVien { get; set; }
        public int TrangThai { get; set; }
        public string? GhiChu { get; set; }
    }
}