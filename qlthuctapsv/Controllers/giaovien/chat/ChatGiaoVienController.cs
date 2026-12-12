using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using qlthuctapsv.Models.chat;
using qlthuctapsv.Services;

namespace qlthuctapsv.Controllers.giaovien.chat
{
    [Route("giaovien/chat")]
    public class ChatGiaoVienController : Controller
    {
        private readonly ChatDBHandle db;
        private readonly FirebaseNotificationService firebase;
        private readonly IWebHostEnvironment environment;

        public ChatGiaoVienController(IConfiguration configuration, FirebaseNotificationService firebaseService, IWebHostEnvironment env)
        {
            db = new ChatDBHandle(configuration);
            firebase = firebaseService;
            environment = env;
        }

        private int MaGiaoVien => HttpContext.Session.GetInt32("MaTaiKhoanGiaoVien") ?? 0;
        private string TenGiaoVien => HttpContext.Session.GetString("TenDangNhapGiaoVien") ?? "";

        [HttpGet("")]
        public async Task<IActionResult> Index(int? id, string? tuKhoa)
        {
            if (string.IsNullOrEmpty(TenGiaoVien))
            {
                return RedirectToAction("DangNhap", "taiKhoanGiaoVien");
            }

            ViewBag.TuKhoa = tuKhoa;
            ViewBag.ActiveId = id ?? 0;

            try
            {
                var list = await db.LayDanhSachCuocTroChuyenGiaoVienAsync(MaGiaoVien, tuKhoa);
                return View("~/Views/giaovien/chat/Index.cshtml", list);
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine("GV_CHAT_INDEX: " + ex);
                return View("~/Views/giaovien/chat/Index.cshtml", new List<CuocTroChuyenModel>());
            }
        }

        [HttpGet("api/danh-sach")]
        [HttpGet("api/kiem-tra-cap-nhat")]
        public async Task<IActionResult> ApiDanhSach(string? tuKhoa)
        {
            if (string.IsNullOrEmpty(TenGiaoVien)) return Unauthorized(new { success = false, message = "Chưa đăng nhập" });

            try
            {
                var list = await db.LayDanhSachCuocTroChuyenGiaoVienAsync(MaGiaoVien, tuKhoa);
                return Ok(new { success = true, data = list });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = ex.Message });
            }
        }

        [HttpGet("api/tin-nhan/{id:int}")]
        public async Task<IActionResult> ApiTinNhan(int id)
        {
            if (string.IsNullOrEmpty(TenGiaoVien)) return Unauthorized(new { success = false, message = "Chưa đăng nhập" });

            try
            {
                var detail = await db.LayChiTietCuocTroChuyenAsync(id);
                if (detail == null || detail.LoaiCuocTroChuyen != 2)
                {
                    return NotFound(new { success = false, message = "Không tìm thấy cuộc trò chuyện" });
                }

                var list = await db.LayLichSuTinNhanAsync(id, "giao_vien");
                return Ok(new { success = true, data = list, conversation = detail });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = ex.Message });
            }
        }

        [HttpPost("api/gui-tin-nhan")]
        public async Task<IActionResult> ApiGuiTinNhan(
            [FromForm] int maCuocTroChuyen,
            [FromForm] string? noiDung,
            [FromForm] string loaiTinNhan = "text",
            [FromForm] IFormFile? file = null)
        {
            if (string.IsNullOrEmpty(TenGiaoVien)) return Unauthorized(new { success = false, message = "Chưa đăng nhập" });

            if (maCuocTroChuyen <= 0)
            {
                return BadRequest(new { success = false, message = "Mã cuộc trò chuyện không hợp lệ" });
            }

            try
            {
                var detail = await db.LayChiTietCuocTroChuyenAsync(maCuocTroChuyen);
                if (detail == null || detail.LoaiCuocTroChuyen != 2)
                {
                    return NotFound(new { success = false, message = "Không tìm thấy cuộc trò chuyện" });
                }

                string? fileUrl = null;
                string? fileName = null;
                long? fileSize = null;

                if (file != null && file.Length > 0)
                {
                    fileName = Path.GetFileName(file.FileName);
                    fileSize = file.Length;
                    var ext = Path.GetExtension(fileName).ToLowerInvariant();

                    string root = environment.WebRootPath ?? Path.Combine(environment.ContentRootPath, "wwwroot");
                    string folder = Path.Combine(root, "uploads", "chat");
                    Directory.CreateDirectory(folder);

                    string savedName = Guid.NewGuid().ToString("N") + ext;
                    string fullPath = Path.Combine(folder, savedName);
                    await using (var stream = new FileStream(fullPath, FileMode.Create))
                    {
                        await file.CopyToAsync(stream);
                    }

                    fileUrl = "/uploads/chat/" + savedName;

                    if (loaiTinNhan == "text")
                    {
                        if (ext == ".jpg" || ext == ".jpeg" || ext == ".png" || ext == ".gif" || ext == ".webp")
                        {
                            loaiTinNhan = "image";
                        }
                        else
                        {
                            loaiTinNhan = "file";
                        }
                    }
                }

                if (string.IsNullOrWhiteSpace(noiDung) && string.IsNullOrEmpty(fileUrl))
                {
                    return BadRequest(new { success = false, message = "Nội dung tin nhắn không được để trống" });
                }

                var msg = await db.LuuTinNhanAsync(
                    maCuocTroChuyen,
                    "giao_vien",
                    MaGiaoVien,
                    loaiTinNhan,
                    noiDung?.Trim(),
                    fileUrl,
                    fileName,
                    fileSize,
                    null
                );

                string senderName = !string.IsNullOrEmpty(TenGiaoVien) ? TenGiaoVien : "Giáo viên hướng dẫn";
                await firebase.GuiThongBaoChatAsync(
                    "giao_vien",
                    maCuocTroChuyen,
                    senderName,
                    noiDung ?? (loaiTinNhan == "image" ? "[Hình ảnh]" : "[Tệp đính kèm]"),
                    loaiTinNhan,
                    detail.TenDangNhapSinhVien ?? "",
                    true
                );

                return Ok(new { success = true, data = msg });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = ex.Message });
            }
        }
    }
}
