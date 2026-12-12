using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using qlthuctapsv.Models.congty.nhiemvu;
using qlthuctapsv.Services;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace qlthuctapsv.Controllers.congty.nhiemvu
{
    [Route("congty/chi-tiet-nhiem-vu")]
    public class ChiTietNhiemVuController : Controller
    {
        private readonly ChiTietNhiemVuDBHandler db;
        private readonly FirebaseNotificationService _firebase;

        public ChiTietNhiemVuController(
            IConfiguration configuration,
            IWebHostEnvironment env,
            FirebaseNotificationService firebase)
        {
            db = new ChiTietNhiemVuDBHandler(configuration, env);
            _firebase = firebase;
        }

        private int MaCongTy => HttpContext.Session.GetInt32("MaTaiKhoanCongTy") ?? 0;
        private string TenCongTy => HttpContext.Session.GetString("TenCongTy") ?? HttpContext.Session.GetString("TenDangNhapCongTy") ?? "Doanh nghiệp";

        [HttpGet("danh-sach/{maNhiemVu:int}")]
        public async Task<IActionResult> GetDanhSach(int maNhiemVu)
        {
            if (MaCongTy == 0) return Unauthorized(new { success = false, message = "Chưa đăng nhập" });
            try
            {
                var list = await db.GetByMaNhiemVuAsync(maNhiemVu);
                return Ok(new { success = true, data = list ?? new List<ChiTietNhiemVuModel>() });
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine("CT_GET_DANHSACH: " + ex);
                return StatusCode(500, new { success = false, message = "Lỗi máy chủ khi tải công việc con" });
            }
        }

        [HttpGet("chi-tiet/{id:int}")]
        public async Task<IActionResult> GetChiTiet(int id)
        {
            if (MaCongTy == 0) return Unauthorized(new { success = false, message = "Chưa đăng nhập" });
            try
            {
                var data = await db.GetByMaChiTietAsync(id);
                if (data == null) return NotFound(new { success = false, message = "Không tìm thấy công việc" });
                return Ok(new { success = true, data });
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine("CT_GET_CHITIET: " + ex);
                return StatusCode(500, new { success = false, message = "Lỗi tải chi tiết" });
            }
        }

        [HttpPost("them")]
        public async Task<IActionResult> Them([FromBody] ChiTietNhiemVuModel model)
        {
            if (MaCongTy == 0) return Unauthorized(new { success = false, message = "Chưa đăng nhập" });
            if (model == null || string.IsNullOrWhiteSpace(model.TenCongViec) || model.MaNhiemVu <= 0)
                return BadRequest(new { success = false, message = "Vui lòng nhập tên công việc hợp lệ" });

            try
            {
                int id = await db.InsertAsync(model);
                if (id > 0)
                {
                    string tenDangNhapSV = await db.LayTenDangNhapTheoNhiemVuHoacChiTietAsync(model.MaNhiemVu, id);
                    _ = _firebase.GuiThongBaoNhiemVuAsync("them_con", model.MaNhiemVu, id, model.TenCongViec, TenCongTy, "", 0, tenDangNhapSV);
                    return Ok(new { success = true, id, message = "Thêm công việc con thành công" });
                }
                return BadRequest(new { success = false, message = "Không thể thêm công việc" });
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine("CT_THEM: " + ex);
                return StatusCode(500, new { success = false, message = "Lỗi khi thêm công việc" });
            }
        }

        [HttpPost("cap-nhat")]
        public async Task<IActionResult> CapNhat([FromBody] ChiTietNhiemVuModel model)
        {
            if (MaCongTy == 0) return Unauthorized(new { success = false, message = "Chưa đăng nhập" });
            if (model == null || model.MaChiTiet <= 0 || string.IsNullOrWhiteSpace(model.TenCongViec))
                return BadRequest(new { success = false, message = "Thông tin không hợp lệ" });

            try
            {
                bool ok = await db.UpdateAsync(model, MaCongTy);
                if (ok)
                {
                    string tenDangNhapSV = await db.LayTenDangNhapTheoNhiemVuHoacChiTietAsync(model.MaNhiemVu, model.MaChiTiet);
                    _ = _firebase.GuiThongBaoNhiemVuAsync("sua_con", model.MaNhiemVu, model.MaChiTiet, model.TenCongViec, TenCongTy, "", 0, tenDangNhapSV);
                    return Ok(new { success = true, message = "Cập nhật thành công" });
                }
                return BadRequest(new { success = false, message = "Không tìm thấy hoặc không có quyền sửa" });
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine("CT_CAPNHAT: " + ex);
                return StatusCode(500, new { success = false, message = "Lỗi cập nhật công việc" });
            }
        }

        [HttpPost("xoa/{id:int}")]
        public async Task<IActionResult> Xoa(int id)
        {
            if (MaCongTy == 0) return Unauthorized(new { success = false, message = "Chưa đăng nhập" });
            try
            {
                string tenDangNhapSV = await db.LayTenDangNhapTheoNhiemVuHoacChiTietAsync(0, id);
                bool ok = await db.DeleteAsync(id, MaCongTy);
                if (ok)
                {
                    _ = _firebase.GuiThongBaoNhiemVuAsync("xoa_con", 0, id, "Công việc", TenCongTy, "", 0, tenDangNhapSV);
                    return Ok(new { success = true, message = "Đã xóa công việc" });
                }
                return BadRequest(new { success = false, message = "Không thể xóa công việc này" });
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine("CT_XOA: " + ex);
                return StatusCode(500, new { success = false, message = "Lỗi xóa công việc" });
            }
        }

        [HttpGet("bao-cao/{maChiTiet:int}")]
        public async Task<IActionResult> GetBaoCao(int maChiTiet)
        {
            if (MaCongTy == 0) return Unauthorized(new { success = false, message = "Chưa đăng nhập" });
            try
            {
                var list = await db.GetBaoCaoByChiTietAsync(maChiTiet);
                return Ok(new { success = true, data = list ?? new List<BaoCaoModel>() });
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine("CT_BAOCAO: " + ex);
                return StatusCode(500, new { success = false, message = "Lỗi tải báo cáo" });
            }
        }

        [HttpPost("phan-hoi")]
        public async Task<IActionResult> PhanHoi([FromBody] PhanHoiRequest req)
        {
            if (MaCongTy == 0) return Unauthorized(new { success = false, message = "Chưa đăng nhập" });
            if (req == null || req.MaBaoCao <= 0 || string.IsNullOrWhiteSpace(req.NoiDungPhanHoi))
                return BadRequest(new { success = false, message = "Vui lòng nhập nội dung phản hồi" });

            try
            {
                bool ok = await db.CongTyPhanHoiAsync(req.MaBaoCao, MaCongTy, req.NoiDungPhanHoi, req.TrangThai);
                if (ok)
                {
                    try
                    {
                        var (tenNV, tenCV, tenDangNhapSV) = await db.LayThongTinCongViecTheoBaoCaoAsync(req.MaBaoCao);
                        string tieuDeThongBao = !string.IsNullOrEmpty(tenCV) ? tenCV : (!string.IsNullOrEmpty(tenNV) ? tenNV : "Công việc");
                        _ = _firebase.GuiThongBaoNhiemVuAsync("danh_gia", 0, req.MaBaoCao, tieuDeThongBao, TenCongTy, req.NoiDungPhanHoi, req.TrangThai, tenDangNhapSV);
                    }
                    catch (Exception exFCM)
                    {
                        Console.Error.WriteLine("FCM_PHANHOI_ERR: " + exFCM.Message);
                    }
                    return Ok(new { success = true, message = req.TrangThai == 3 ? "Đã duyệt hoàn thành" : "Đã gửi yêu cầu sửa lại" });
                }
                return BadRequest(new { success = false, message = "Không thể lưu phản hồi" });
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine("CT_PHANHOI: " + ex);
                return StatusCode(500, new { success = false, message = "Lỗi gửi phản hồi: " + ex.Message });
            }
        }
    }
}