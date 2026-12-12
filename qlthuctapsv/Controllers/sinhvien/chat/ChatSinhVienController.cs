using System;
using System.IO;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using qlthuctapsv.Models.chat;
using qlthuctapsv.Services;

namespace qlthuctapsv.Controllers.sinhvien.chat
{
    [ApiController]
    [Route("api/sinh-vien/chat")]
    public class ChatSinhVienController : ControllerBase
    {
        private readonly ChatDBHandle db;
        private readonly FirebaseNotificationService firebase;
        private readonly IWebHostEnvironment environment;

        public ChatSinhVienController(IConfiguration configuration, FirebaseNotificationService firebaseService, IWebHostEnvironment env)
        {
            db = new ChatDBHandle(configuration);
            firebase = firebaseService;
            environment = env;
        }

        [HttpGet("doi-tac/{tenDangNhap}/{loai:int}")]
        public async Task<IActionResult> LayDanhSachDoiTac(string tenDangNhap, int loai)
        {
            if (string.IsNullOrWhiteSpace(tenDangNhap))
            {
                return BadRequest(new { success = false, message = "Thiếu tên đăng nhập" });
            }

            try
            {
                int maSinhVien = await db.LayMaSinhVienTuTenDangNhapAsync(tenDangNhap.Trim());
                if (maSinhVien == 0)
                {
                    return NotFound(new { success = false, message = "Không tìm thấy sinh viên" });
                }

                var list = await db.LayDanhSachDoiTacSinhVienAsync(maSinhVien, loai);
                return Ok(new { success = true, data = list });
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine("API_CHAT_DOITAC: " + ex);
                return StatusCode(500, new { success = false, message = ex.Message });
            }
        }

        [HttpGet("cuoc-tro-chuyen/{tenDangNhap}/{loai:int}/{maDoiTac:int}")]
        public async Task<IActionResult> LayHoacTaoCuocTroChuyen(string tenDangNhap, int loai, int maDoiTac)
        {
            if (string.IsNullOrWhiteSpace(tenDangNhap))
            {
                return BadRequest(new { success = false, message = "Thiếu tên đăng nhập" });
            }

            try
            {
                int maSinhVien = await db.LayMaSinhVienTuTenDangNhapAsync(tenDangNhap.Trim());
                if (maSinhVien == 0)
                {
                    return NotFound(new { success = false, message = "Không tìm thấy sinh viên" });
                }

                int? maCongTy = (loai == 1) ? maDoiTac : null;
                int? maGiaoVien = (loai == 2) ? maDoiTac : null;

                int maCuocTroChuyen = await db.LayHoacTaoCuocTroChuyenAsync(loai, maSinhVien, maCongTy, maGiaoVien);
                var detail = await db.LayChiTietCuocTroChuyenAsync(maCuocTroChuyen);

                return Ok(new { success = true, data = detail });
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine("API_CHAT_GETORCREATE: " + ex);
                return StatusCode(500, new { success = false, message = ex.Message });
            }
        }

        [HttpGet("tin-nhan/{maCuocTroChuyen:int}")]
        public async Task<IActionResult> LayLichSuTinNhan(int maCuocTroChuyen)
        {
            if (maCuocTroChuyen <= 0)
            {
                return BadRequest(new { success = false, message = "Mã cuộc trò chuyện không hợp lệ" });
            }

            try
            {
                var list = await db.LayLichSuTinNhanAsync(maCuocTroChuyen, "sinh_vien");
                var detail = await db.LayChiTietCuocTroChuyenAsync(maCuocTroChuyen);
                return Ok(new { success = true, data = list, conversation = detail });
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine("API_CHAT_MESSAGES: " + ex);
                return StatusCode(500, new { success = false, message = ex.Message });
            }
        }

        [HttpPost("gui-tin-nhan")]
        public async Task<IActionResult> GuiTinNhan(
            [FromForm] int maCuocTroChuyen,
            [FromForm] string tenDangNhap,
            [FromForm] string? noiDung,
            [FromForm] string loaiTinNhan = "text",
            [FromForm] int? thoiLuongAudio = null,
            [FromForm] IFormFile? file = null)
        {
            if (string.IsNullOrWhiteSpace(tenDangNhap) || maCuocTroChuyen <= 0)
            {
                return BadRequest(new { success = false, message = "Dữ liệu gửi không hợp lệ" });
            }

            try
            {
                int maSinhVien = await db.LayMaSinhVienTuTenDangNhapAsync(tenDangNhap.Trim());
                if (maSinhVien == 0)
                {
                    return NotFound(new { success = false, message = "Không tìm thấy tài khoản sinh viên" });
                }

                var detail = await db.LayChiTietCuocTroChuyenAsync(maCuocTroChuyen);
                if (detail == null || detail.MaTaiKhoanSinhVien != maSinhVien)
                {
                    return BadRequest(new { success = false, message = "Cuộc trò chuyện không thuộc về bạn" });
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
                        else if (ext == ".m4a" || ext == ".mp3" || ext == ".aac" || ext == ".wav" || ext == ".ogg" || ext == ".3gp")
                        {
                            loaiTinNhan = "audio";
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
                    "sinh_vien",
                    maSinhVien,
                    loaiTinNhan,
                    noiDung?.Trim(),
                    fileUrl,
                    fileName,
                    fileSize,
                    thoiLuongAudio
                );

                string loaiChatStr = (detail.LoaiCuocTroChuyen == 1) ? "cong_ty" : "giao_vien";
                string studentName = !string.IsNullOrEmpty(detail.HoTenSinhVien) ? detail.HoTenSinhVien : detail.TenDangNhapSinhVien ?? "Sinh viên";
                _ = firebase.GuiThongBaoChatAsync(
                    loaiChatStr,
                    maCuocTroChuyen,
                    studentName,
                    noiDung ?? (loaiTinNhan == "image" ? "[Hình ảnh]" : (loaiTinNhan == "audio" ? "[Tin nhắn thoại]" : "[Tệp đính kèm]")),
                    loaiTinNhan,
                    detail.TenDangNhapSinhVien ?? "",
                    false
                );

                return Ok(new { success = true, data = msg });
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine("API_CHAT_SEND: " + ex);
                return StatusCode(500, new { success = false, message = ex.Message });
            }
        }
    }
}
