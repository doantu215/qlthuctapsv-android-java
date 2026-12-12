using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using qlthuctapsv.Models.giaovien.doanhnghiep;

namespace qlthuctapsv.Controllers.giaovien.doanhnghiep
{
    public class DoanhNghiepGiaoVienController : Controller
    {
        private readonly GiaoVienDoanhNghiepDBHandle db;

        public DoanhNghiepGiaoVienController(IConfiguration configuration)
        {
            db = new GiaoVienDoanhNghiepDBHandle(configuration);
        }

        private bool IsLoggedIn => !string.IsNullOrEmpty(HttpContext.Session.GetString("TenDangNhapGiaoVien"));

        [HttpGet("/giaovien/cong-ty")]
        [HttpGet("/giaovien/doanh-nghiep")]
        public async Task<IActionResult> ThongTinCongTy(string? tuKhoaCongTy, string? tinhThanhCongTy)
        {
            if (!IsLoggedIn)
            {
                return RedirectToAction("DangNhap", "taiKhoanGiaoVien");
            }

            var vm = new GiaoVienCongTyViewModel
            {
                TuKhoaCongTy = tuKhoaCongTy,
                TinhThanhCongTy = tinhThanhCongTy,
                DanhSachCongTy = await db.LayDanhSachCongTyAsync(tuKhoaCongTy, tinhThanhCongTy),
                DanhSachTinhThanhCongTy = await db.LayDanhSachTinhThanhCongTyAsync()
            };

            return View("~/Views/giaovien/doanhnghiep/congty.cshtml", vm);
        }

        [HttpGet("/giaovien/cong-ty/api/kiem-tra-cap-nhat")]
        public async Task<IActionResult> ApiKiemTraCapNhatCongTy(string? tuKhoaCongTy, string? tinhThanhCongTy)
        {
            try
            {
                var ds = await db.LayDanhSachCongTyAsync(tuKhoaCongTy, tinhThanhCongTy);
                var data = ds.Select(x => new
                {
                    id = x.MaTaiKhoanCongTy,
                    tenCongTy = x.TenCongTy ?? "",
                    logo = x.Logo ?? "",
                    linhVuc = x.LinhVucHoatDong ?? "",
                    maSoThue = x.MaSoThue ?? "",
                    nguoiDaiDien = x.HoTenNguoiDaiDien ?? "",
                    email = x.Email ?? "",
                    sdt = x.Sdt ?? "",
                    tenTinh = x.TenTinh ?? "",
                    diaChi = x.DiaChi ?? "",
                    website = x.Website ?? "",
                    moTa = x.MoTa ?? ""
                });
                return Json(new { success = true, data });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        [HttpGet("/giaovien/tuyen-dung")]
        public async Task<IActionResult> TinTuyenDung(
            string? tuKhoaTuyenDung,
            string? viTriTuyenDung,
            string? tinhThanhTuyenDung)
        {
            if (!IsLoggedIn)
            {
                return RedirectToAction("DangNhap", "taiKhoanGiaoVien");
            }

            var vm = new GiaoVienTuyenDungViewModel
            {
                TuKhoaTuyenDung = tuKhoaTuyenDung,
                ViTriTuyenDung = viTriTuyenDung,
                TinhThanhTuyenDung = tinhThanhTuyenDung,
                DanhSachTuyenDung = await db.LayDanhSachTuyenDungAsync(tuKhoaTuyenDung, viTriTuyenDung, tinhThanhTuyenDung),
                DanhSachTinhThanhTuyenDung = await db.LayDanhSachTinhThanhTuyenDungAsync(),
                DanhSachViTri = await db.LayDanhSachViTriAsync()
            };

            return View("~/Views/giaovien/doanhnghiep/tuyendung.cshtml", vm);
        }

        [HttpGet("/giaovien/tuyen-dung/api/kiem-tra-cap-nhat")]
        public async Task<IActionResult> ApiKiemTraCapNhatTuyenDung(
            string? tuKhoaTuyenDung,
            string? viTriTuyenDung,
            string? tinhThanhTuyenDung)
        {
            try
            {
                var ds = await db.LayDanhSachTuyenDungAsync(tuKhoaTuyenDung, viTriTuyenDung, tinhThanhTuyenDung);
                var data = ds.Select(x => new
                {
                    id = x.MaTinTuyenDung,
                    maCongTy = x.MaTaiKhoanCongTy,
                    tieuDe = x.TieuDe ?? "",
                    tenCongTy = x.TenCongTy ?? "",
                    logoCongTy = x.LogoCongTy ?? "",
                    tenViTri = x.TenViTri ?? "",
                    soLuong = x.SoLuong,
                    mucLuong = x.MucLuong ?? "",
                    diaDiem = x.DiaDiem ?? "",
                    tenTinh = x.TenTinh ?? "",
                    hanNop = x.HanNopHoSo?.ToString("dd/MM/yyyy") ?? "",
                    trangThai = x.TrangThai,
                    ngayDang = x.NgayDang.ToString("dd/MM/yyyy"),
                    moTa = x.MoTaCongViec ?? "",
                    yeuCau = x.YeuCau ?? "",
                    quyenLoi = x.QuyenLoi ?? ""
                });
                return Json(new { success = true, data });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }
    }
}
