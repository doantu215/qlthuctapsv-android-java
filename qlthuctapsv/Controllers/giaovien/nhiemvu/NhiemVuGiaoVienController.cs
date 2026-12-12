using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using qlthuctapsv.Models.congty.nhiemvu;
using qlthuctapsv.Models.giaovien.nhiemvu;
using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;

namespace qlthuctapsv.Controllers.giaovien.nhiemvu
{
    [Route("giaovien/nhiem-vu")]
    public class NhiemVuGiaoVienController : Controller
    {
        private readonly GiaoVienNhiemVuDBHandle db;

        public NhiemVuGiaoVienController(IConfiguration configuration)
        {
            db = new GiaoVienNhiemVuDBHandle(configuration);
        }

        private bool IsLoggedIn => !string.IsNullOrEmpty(HttpContext.Session.GetString("TenDangNhapGiaoVien"));

        [HttpGet("")]
        public async Task<IActionResult> Index(
            string? tuKhoa, int? maKhoa, int? maLop, int? trangThai)
        {
            if (!IsLoggedIn)
            {
                return RedirectToAction("DangNhap", "taiKhoanGiaoVien");
            }

            ViewBag.TuKhoa = tuKhoa;
            ViewBag.MaKhoa = maKhoa;
            ViewBag.MaLop = maLop;
            ViewBag.TrangThai = trangThai;

            ViewBag.DanhSachKhoa = await db.LayDanhSachKhoaAsync();
            ViewBag.DanhSachLop = await db.LayDanhSachLopAsync(maKhoa, null);

            try
            {
                var list = await db.LayDanhSachNhiemVuAsync(tuKhoa, maKhoa, null, maLop, trangThai);
                return View("~/Views/giaovien/nhiemvu/index.cshtml", list);
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine("GV_NHIEMVU_INDEX: " + ex);
                TempData["Loi"] = "Lỗi khi tải danh sách nhiệm vụ";
                return View("~/Views/giaovien/nhiemvu/index.cshtml", new List<NhiemVuModel>());
            }
        }

        [HttpGet("api/lop-theo-khoa")]
        public async Task<IActionResult> GetLopTheoKhoa(int? maKhoa)
        {
            if (!IsLoggedIn) return Unauthorized(new { success = false, message = "Chưa đăng nhập" });
            try
            {
                var data = await db.LayDanhSachLopAsync(maKhoa, null);
                return Ok(new { success = true, data });
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine("GV_GET_LOP_THEO_KHOA: " + ex);
                return StatusCode(500, new { success = false, message = "Lỗi tải danh sách lớp" });
            }
        }

        [HttpGet("api/chi-tiet-con/{maNhiemVu:int}")]
        public async Task<IActionResult> GetChiTietCon(int maNhiemVu)
        {
            if (!IsLoggedIn) return Unauthorized(new { success = false, message = "Chưa đăng nhập" });
            try
            {
                var data = await db.LayDanhSachChiTietAsync(maNhiemVu);
                return Ok(new { success = true, data });
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine("GV_GET_CON: " + ex);
                return StatusCode(500, new { success = false, message = "Lỗi tải công việc con" });
            }
        }

        [HttpGet("api/bao-cao/{maChiTiet:int}")]
        public async Task<IActionResult> GetBaoCao(int maChiTiet)
        {
            if (!IsLoggedIn) return Unauthorized(new { success = false, message = "Chưa đăng nhập" });
            try
            {
                var data = await db.LayBaoCaoChiTietAsync(maChiTiet);
                return Ok(new { success = true, data });
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine("GV_GET_BAOCAO: " + ex);
                return StatusCode(500, new { success = false, message = "Lỗi tải báo cáo" });
            }
        }

        [HttpGet("xuat-excel")]
        public async Task<IActionResult> XuatExcel(
            string? tuKhoa, int? maKhoa, int? maLop, int? trangThai)
        {
            if (!IsLoggedIn) return RedirectToAction("DangNhap", "taiKhoanGiaoVien");

            var list = await db.LayDanhSachNhiemVuAsync(tuKhoa, maKhoa, null, maLop, trangThai);

            var sb = new StringBuilder();
            sb.Append('\uFEFF');

            sb.AppendLine("STT,Mã sinh viên,Họ và tên,CCCD,Lớp,Ngành,Khoa,Doanh nghiệp,Vị trí thực tập,Tiêu đề nhiệm vụ,Mức độ ưu tiên,Hạn hoàn thành,Số việc hoàn thành,Tổng việc con,Tiến độ (%),Trạng thái");

            int stt = 1;
            foreach (var item in list)
            {
                string uuTien = item.MucDoUuTien switch { 1 => "Thấp", 2 => "Trung bình", 3 => "Cao", _ => "Không rõ" };
                string trangThaiText = item.TrangThai switch { 0 => "Chưa thực hiện", 1 => "Đang thực hiện", 2 => "Hoàn thành", 3 => "Tạm dừng", 4 => "Quá hạn", _ => "Không rõ" };
                string han = item.HanHoanThanh == default ? "" : item.HanHoanThanh.ToString("dd/MM/yyyy");

                string Escape(string? val)
                {
                    if (string.IsNullOrEmpty(val)) return "";
                    return "\"" + val.Replace("\"", "\"\"") + "\"";
                }

                sb.AppendLine($"{stt++}," +
                              $"{Escape(item.MaSinhVien)}," +
                              $"{Escape(item.TenNhanVien)}," +
                              $"{Escape(item.CCCD)}," +
                              $"{Escape(item.TenLop)}," +
                              $"{Escape(item.TenNganh)}," +
                              $"{Escape(item.TenKhoa)}," +
                              $"{Escape(item.TenCongTy)}," +
                              $"{Escape(item.TenViTri)}," +
                              $"{Escape(item.TieuDe)}," +
                              $"{Escape(uuTien)}," +
                              $"{Escape(han)}," +
                              $"{item.SoChiTietHoanThanh}," +
                              $"{item.TongChiTiet}," +
                              $"{item.TienDo}%, " +
                              $"{Escape(trangThaiText)}");
            }

            byte[] bytes = Encoding.UTF8.GetBytes(sb.ToString());
            string fileName = $"BaoCao_NhiemVu_SinhVien_{DateTime.Now:yyyyMMdd_HHmmss}.csv";
            return File(bytes, "text/csv; charset=utf-8", fileName);
        }

        [HttpGet("in-danh-sach")]
        public async Task<IActionResult> InDanhSach(
            string? tuKhoa, int? maKhoa, int? maLop, int? trangThai)
        {
            if (!IsLoggedIn) return RedirectToAction("DangNhap", "taiKhoanGiaoVien");

            var list = await db.LayDanhSachNhiemVuAsync(tuKhoa, maKhoa, null, maLop, trangThai);
            return View("~/Views/giaovien/nhiemvu/inDanhSach.cshtml", list);
        }
    }
}
