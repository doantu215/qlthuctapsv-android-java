using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using MySqlConnector;
using qlthuctapsv.Models.sinhvien.taikhoan;
using qlthuctapsv.Models.giaovien.xacthuc;
using qlthuctapsv.Services;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Mail;
using System.Threading.Tasks;

namespace qlthuctapsv.Controllers.sinhvien.taikhoan
{
    [ApiController]
    [Route("api/sinh-vien/tai-khoan")]
    public class taiKhoanSinhVienController : ControllerBase
    {
        private readonly taiKhoanSinhVienDBHandle db;
        private readonly IWebHostEnvironment environment;
        private readonly IConfiguration? configuration;
        private readonly FirebaseNotificationService? firebase;
        private static readonly ConcurrentDictionary<string, (string Otp, DateTime HetHan, int MaTK, string Email)> _khoOtp = new(StringComparer.OrdinalIgnoreCase);

        public taiKhoanSinhVienController(
            taiKhoanSinhVienDBHandle dbHandle,
            IWebHostEnvironment environment,
            IConfiguration? configuration = null,
            FirebaseNotificationService? firebaseService = null)
        {
            db = dbHandle;
            this.environment = environment;
            this.configuration = configuration;
            firebase = firebaseService;
        }

        [HttpGet("")]
        public IActionResult TrangChu()
        {
            return Ok(new { success = true, message = "API tài khoản sinh viên đang hoạt động" });
        }

        [HttpPost("dang-nhap")]
        public IActionResult DangNhap([FromBody] taiKhoanSInhVienModel model)
        {
            if (model == null || string.IsNullOrWhiteSpace(model.TenDangNhap) || string.IsNullOrWhiteSpace(model.MatKhau))
                return BadRequest(new { success = false, message = "Vui lòng nhập đầy đủ tên đăng nhập và mật khẩu" });

            if (!db.DangNhap(model.TenDangNhap, model.MatKhau))
                return Unauthorized(new { success = false, message = "Tên đăng nhập hoặc mật khẩu không chính xác" });

            var taiKhoan = db.GetByTenDangNhap(model.TenDangNhap);
            if (taiKhoan == null || taiKhoan.MaTaiKhoanSinhVien <= 0)
                return StatusCode(500, new { success = false, message = "Không lấy được thông tin tài khoản" });

            HttpContext.Session.SetInt32("MaTaiKhoanSinhVien", taiKhoan.MaTaiKhoanSinhVien);
            HttpContext.Session.Remove("MaTaiKhoanCongTy");

            return Ok(new
            {
                success = true,
                message = "Đăng nhập thành công",
                data = taiKhoan
            });
        }

        [HttpGet("thong-tin/{tenDangNhap}")]
        public IActionResult ThongTin(string tenDangNhap)
        {
            var sv = db.GetByTenDangNhap(tenDangNhap);
            return sv != null
                ? Ok(new { success = true, data = sv })
                : NotFound(new { success = false, message = "Không tìm thấy sinh viên" });
        }

        [HttpGet("thong-tin-id/{id:int}")]
        public IActionResult ThongTinId(int id)
        {
            var sv = db.GetById(id);
            return sv != null
                ? Ok(new { success = true, data = sv })
                : NotFound(new { success = false, message = "Không tìm thấy sinh viên" });
        }

        [HttpPost("dang-ky")]
        public IActionResult DangKy([FromBody] taiKhoanSInhVienModel model)
        {
            if (model == null || string.IsNullOrWhiteSpace(model.TenDangNhap) ||
                string.IsNullOrWhiteSpace(model.MatKhau) || string.IsNullOrWhiteSpace(model.Email))
                return BadRequest(new { success = false, message = "Dữ liệu đăng ký không hợp lệ" });

            int res = db.DangKy(model);
            if (res == -1)
                return Conflict(new { success = false, message = "Tên đăng nhập hoặc email đã tồn tại" });

            return res > 0
                ? Ok(new { success = true, message = "Đăng ký thành công" })
                : StatusCode(500, new { success = false, message = "Đăng ký thất bại" });
        }

        [HttpPut("cap-nhat")]
        public async Task<IActionResult> CapNhat([FromBody] taiKhoanSInhVienModel model)
        {
            if (model == null || model.MaTaiKhoanSinhVien <= 0)
                return BadRequest(new { success = false, message = "Mã tài khoản không hợp lệ" });

            if (!string.IsNullOrEmpty(model.GioiTinh) && model.GioiTinh != "Nam" && model.GioiTinh != "Nữ")
                return BadRequest(new { success = false, message = "Giới tính chỉ được Nam hoặc Nữ" });

            try
            {
                bool ketQua = db.CapNhatThongTin(model);
                if (!ketQua)
                    return NotFound(new { success = false, message = "Không tìm thấy tài khoản để cập nhật" });

                try
                {
                    if (firebase != null)
                    {
                        await firebase.GuiThongBaoXacThucAsync(model.MaTaiKhoanSinhVien, 1, "Cập nhật thông tin");
                    }
                }
                catch
                {
                }

                return Ok(new { success = true, message = "Cập nhật thông tin thành công" });
            }
            catch (Exception ex)
            {
                return BadRequest(new { success = false, message = ex.Message });
            }
        }

        [HttpPost("upload-anh")]
        [Consumes("multipart/form-data")]
        [RequestSizeLimit(6 * 1024 * 1024)]
        public async Task<IActionResult> UploadAnh([FromForm] IFormFile anh)
        {
            if (anh == null || anh.Length == 0)
                return BadRequest(new { success = false, message = "Vui lòng chọn ảnh" });

            if (anh.Length > 5 * 1024 * 1024)
                return BadRequest(new { success = false, message = "Ảnh không được vượt quá 5MB" });

            var allowed = new Dictionary<string, string>
            {
                { "image/jpeg", ".jpg" },
                { "image/png", ".png" },
                { "image/webp", ".webp" }
            };

            if (!allowed.TryGetValue(anh.ContentType.ToLowerInvariant(), out string? ext))
                return BadRequest(new { success = false, message = "Chỉ hỗ trợ JPG, PNG, WEBP" });

            string root = environment.WebRootPath ?? Path.Combine(environment.ContentRootPath, "wwwroot");
            string folder = Path.Combine(root, "uploads", "sinhvien");
            Directory.CreateDirectory(folder);
            string fileName = Guid.NewGuid().ToString("N") + ext;
            await using (var stream = new FileStream(Path.Combine(folder, fileName), FileMode.CreateNew))
            {
                await anh.CopyToAsync(stream);
            }

            string path = "/uploads/sinhvien/" + fileName;
            return Ok(new { success = true, message = "Upload ảnh thành công", path });
        }

        [HttpPut("cap-nhat-anh/{id:int}")]
        public async Task<IActionResult> CapNhatAnh(int id, [FromBody] CapNhatAnhRequest request)
        {
            if (id <= 0 || request == null || string.IsNullOrWhiteSpace(request.AnhDaiDien))
                return BadRequest(new { success = false, message = "Thông tin ảnh không hợp lệ" });

            bool ketQua = db.CapNhatAnhDaiDien(id, request.AnhDaiDien);
            if (!ketQua)
                return NotFound(new { success = false, message = "Không tìm thấy tài khoản" });

            try
            {
                if (firebase != null)
                {
                    await firebase.GuiThongBaoXacThucAsync(id, 1, "Cập nhật ảnh đại diện");
                }
            }
            catch
            {
            }

            return Ok(new { success = true, message = "Cập nhật ảnh đại diện thành công", path = request.AnhDaiDien });
        }

        [HttpGet("thong-tin-xac-thuc/{tenDangNhap}")]
        public async Task<IActionResult> ThongTinXacThuc(string tenDangNhap, [FromServices] IConfiguration config)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(tenDangNhap))
                {
                    return BadRequest(new { success = false, message = "Thiếu tên đăng nhập" });
                }

                var xacthucDb = new XacThucSinhVienDBHandle(config);
                var ds = await xacthucDb.LayDanhSachSinhVienAsync(null, null, null, null, tenDangNhap);
                var sv = ds.FirstOrDefault(x => string.Equals(x.TenDangNhap, tenDangNhap, StringComparison.OrdinalIgnoreCase));

                if (sv == null)
                {
                    return NotFound(new { success = false, message = "Không tìm thấy thông tin sinh viên" });
                }

                var danhSachAnh = new List<string>();
                if (!string.IsNullOrWhiteSpace(sv.AnhXacThuc))
                {
                    var split = sv.AnhXacThuc.Split(',', StringSplitOptions.RemoveEmptyEntries);
                    foreach (var s in split)
                    {
                        var trimmed = s.Trim();
                        if (!string.IsNullOrEmpty(trimmed))
                        {
                            danhSachAnh.Add(trimmed);
                        }
                    }
                }

                return Ok(new
                {
                    success = true,
                    data = new
                    {
                        maTaiKhoanSinhVien = sv.MaTaiKhoanSinhVien,
                        tenDangNhap = sv.TenDangNhap,
                        hoTen = sv.HoTen ?? sv.TenDangNhap,
                        maSinhVien = sv.MaSinhVien,
                        email = sv.Email,
                        sdt = sv.SDT,
                        cccd = sv.CCCD,
                        gioiTinh = sv.GioiTinh,
                        ngaySinh = sv.NgaySinh?.ToString("yyyy-MM-dd"),
                        anhDaiDien = sv.AnhDaiDien,
                        diaChi = sv.DiaChi,
                        khoa = sv.TenKhoa,
                        nganh = sv.TenNganh,
                        lop = sv.TenLop,
                        trangThaiXacThuc = sv.TrangThaiXacThuc,
                        ghiChuXacThuc = sv.GhiChuXacThuc,
                        ngayGuiXacThuc = sv.NgayGuiXacThuc?.ToString("dd/MM/yyyy HH:mm"),
                        ngayXacThuc = sv.NgayXacThuc?.ToString("dd/MM/yyyy HH:mm"),
                        tenGiaoVienXacThuc = sv.TenGiaoVienXacThuc,
                        anhXacThuc = sv.AnhXacThuc,
                        danhSachAnh = danhSachAnh
                    }
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = "Lỗi hệ thống: " + ex.Message });
            }
        }

        [HttpPost("gui-xac-thuc")]
        [HttpPost("gui-anh-xac-thuc")]
        [Consumes("multipart/form-data")]
        public async Task<IActionResult> GuiAnhXacThuc(
            [FromForm] int? maTaiKhoanSinhVien,
            [FromForm] string? tenDangNhap,
            [FromForm] List<IFormFile>? danhSachAnh,
            [FromServices] IConfiguration config,
            [FromServices] FirebaseNotificationService firebase)
        {
            try
            {
                if ((!maTaiKhoanSinhVien.HasValue || maTaiKhoanSinhVien.Value <= 0) && !string.IsNullOrWhiteSpace(tenDangNhap))
                {
                    var svCheck = db.GetByTenDangNhap(tenDangNhap);
                    if (svCheck != null)
                    {
                        maTaiKhoanSinhVien = svCheck.MaTaiKhoanSinhVien;
                    }
                }

                if (!maTaiKhoanSinhVien.HasValue || maTaiKhoanSinhVien.Value <= 0)
                {
                    return BadRequest(new { success = false, message = "Không xác định được tài khoản sinh viên!" });
                }

                if (Request.Form.Files != null && Request.Form.Files.Count > (danhSachAnh?.Count ?? 0))
                {
                    danhSachAnh = Request.Form.Files.Where(f => f != null && f.Length > 0).ToList();
                }

                if (danhSachAnh == null || danhSachAnh.Count == 0)
                {
                    return BadRequest(new { success = false, message = "Vui lòng chọn ít nhất 1 ảnh xác thực!" });
                }

                var allowed = new Dictionary<string, string>
                {
                    { "image/jpeg", ".jpg" },
                    { "image/png", ".png" },
                    { "image/webp", ".webp" }
                };

                string root = environment.WebRootPath ?? Path.Combine(environment.ContentRootPath, "wwwroot");
                string folder = Path.Combine(root, "uploads", "xacthuc");
                Directory.CreateDirectory(folder);

                var dsDuongDan = new List<string>();

                foreach (var file in danhSachAnh)
                {
                    if (file.Length == 0) continue;
                    if (file.Length > 10 * 1024 * 1024)
                    {
                        return BadRequest(new { success = false, message = $"Ảnh {file.FileName} vượt quá kích thước 10MB!" });
                    }

                    if (!allowed.TryGetValue(file.ContentType.ToLowerInvariant(), out string? ext))
                    {
                        return BadRequest(new { success = false, message = $"Định dạng {file.ContentType} không được hỗ trợ!" });
                    }

                    string fileName = Guid.NewGuid().ToString("N") + ext;
                    string filePath = Path.Combine(folder, fileName);

                    await using (var stream = new FileStream(filePath, FileMode.CreateNew))
                    {
                        await file.CopyToAsync(stream);
                    }

                    dsDuongDan.Add("/uploads/xacthuc/" + fileName);
                }

                if (dsDuongDan.Count == 0)
                {
                    return BadRequest(new { success = false, message = "Không có ảnh hợp lệ nào được lưu!" });
                }

                string chuoiAnh = string.Join(",", dsDuongDan);

                string connStr = config.GetConnectionString("KetNoiSQL")!;
                await using (var conn = new MySqlConnection(connStr))
                {
                    await conn.OpenAsync();
                    string sql = @"UPDATE TaiKhoanSinhVien 
                                   SET AnhXacThuc = @Anh, 
                                       TrangThaiXacThuc = 1, 
                                       NgayGuiXacThuc = NOW() 
                                   WHERE MaTaiKhoanSinhVien = @MaSV";
                    await using (var cmd = new MySqlCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@Anh", chuoiAnh);
                        cmd.Parameters.AddWithValue("@MaSV", maTaiKhoanSinhVien);
                        await cmd.ExecuteNonQueryAsync();
                    }
                }

                try
                {
                    if (firebase != null)
                    {
                        await firebase.GuiThongBaoNhiemVuAsync("xac_thuc", maTaiKhoanSinhVien.Value, 1);
                    }
                }
                catch
                {
                }

                return Ok(new
                {
                    success = true,
                    message = "Gửi hồ sơ xác thực thành công!",
                    soLuongAnh = dsDuongDan.Count,
                    danhSachAnh = dsDuongDan
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = "Lỗi máy chủ: " + ex.Message });
            }
        }

        [HttpPost("doi-mat-khau")]
        public IActionResult DoiMatKhau([FromBody] DoiMatKhauRequest req)
        {
            if (req == null || string.IsNullOrWhiteSpace(req.TenDangNhap) ||
                string.IsNullOrWhiteSpace(req.MatKhauCu) || string.IsNullOrWhiteSpace(req.MatKhauMoi))
            {
                return BadRequest(new { success = false, message = "Vui lòng nhập đầy đủ thông tin mật khẩu" });
            }

            if (req.MatKhauCu.Trim() == req.MatKhauMoi.Trim())
            {
                return BadRequest(new { success = false, message = "Mật khẩu mới không được trùng với mật khẩu hiện tại" });
            }

            int res = db.DoiMatKhau(req.TenDangNhap.Trim(), req.MatKhauCu.Trim(), req.MatKhauMoi.Trim());
            if (res == -1)
            {
                return NotFound(new { success = false, message = "Không tìm thấy tài khoản sinh viên" });
            }
            if (res == -2)
            {
                return BadRequest(new { success = false, message = "Mật khẩu hiện tại không chính xác" });
            }

            return res > 0
                ? Ok(new { success = true, message = "Đổi mật khẩu thành công" })
                : StatusCode(500, new { success = false, message = "Cập nhật mật khẩu thất bại" });
        }

        [HttpPost("quen-mat-khau/gui-otp")]
        public async Task<IActionResult> GuiOtpQuenMatKhau([FromBody] GuiOtpQuenMatKhauRequest req)
        {
            string email = (req?.Email ?? req?.TenDangNhapOrEmail ?? "").Trim();
            if (string.IsNullOrWhiteSpace(email))
            {
                return BadRequest(new { success = false, message = "Vui lòng nhập địa chỉ Gmail" });
            }

            if (!email.Contains('@'))
            {
                return BadRequest(new { success = false, message = "Vui lòng nhập đúng định dạng Gmail (ví dụ: ...@gmail.com)" });
            }

            var sv = db.TimSinhVienTheoEmail(email);
            if (sv == null)
            {
                return NotFound(new { success = false, message = "Không tìm thấy tài khoản sinh viên với Gmail này" });
            }

            if (string.IsNullOrWhiteSpace(sv.Value.Email))
            {
                return BadRequest(new { success = false, message = "Tài khoản chưa cập nhật email để nhận mã OTP" });
            }

            string otp = Random.Shared.Next(100000, 999999).ToString();
            DateTime hetHan = DateTime.UtcNow.AddMinutes(5);

            string emailKey = sv.Value.Email.Trim().ToLower();
            _khoOtp[emailKey] = (otp, hetHan, sv.Value.MaTaiKhoanSinhVien, sv.Value.Email);
            _khoOtp[sv.Value.TenDangNhap.Trim().ToLower()] = (otp, hetHan, sv.Value.MaTaiKhoanSinhVien, sv.Value.Email);

            bool daGuiEmail = await GuiEmailOtpAsync(sv.Value.Email, sv.Value.HoTen, otp);
            if (!daGuiEmail)
            {
                return StatusCode(500, new
                {
                    success = false,
                    message = "Hệ thống chưa kết nối được hòm thư Gmail gửi. Vui lòng cấu hình tài khoản Gmail và Mật khẩu ứng dụng trong appsettings.json."
                });
            }

            return Ok(new
            {
                success = true,
                message = $"Mã OTP đã được gửi về Gmail {CheEmail(sv.Value.Email)}. Vui lòng kiểm tra hộp thư.",
                email = sv.Value.Email,
                emailChe = CheEmail(sv.Value.Email),
                tenDangNhap = sv.Value.TenDangNhap
            });
        }

        [HttpPost("quen-mat-khau/xac-thuc-otp")]
        public IActionResult XacThucOtpQuenMatKhau([FromBody] XacThucOtpRequest req)
        {
            if (req == null || string.IsNullOrWhiteSpace(req.Otp))
            {
                return BadRequest(new { success = false, message = "Vui lòng nhập mã OTP" });
            }

            string email = (req.Email ?? req.TenDangNhapOrEmail ?? "").Trim().ToLower();
            if (string.IsNullOrWhiteSpace(email))
            {
                return BadRequest(new { success = false, message = "Thiếu thông tin Gmail xác thực" });
            }

            if (!_khoOtp.TryGetValue(email, out var item) || item.HetHan < DateTime.UtcNow)
            {
                return BadRequest(new { success = false, message = "Mã OTP không hợp lệ hoặc đã hết hạn (chỉ có hiệu lực trong 5 phút)" });
            }

            if (item.Otp != req.Otp.Trim())
            {
                return BadRequest(new { success = false, message = "Mã OTP không chính xác" });
            }

            return Ok(new { success = true, message = "Xác thực mã OTP thành công" });
        }

        [HttpPost("quen-mat-khau/dat-lai-mat-khau")]
        public IActionResult DatLaiMatKhau([FromBody] DatLaiMatKhauRequest req)
        {
            if (req == null || string.IsNullOrWhiteSpace(req.Otp) || string.IsNullOrWhiteSpace(req.MatKhauMoi))
            {
                return BadRequest(new { success = false, message = "Vui lòng điền đầy đủ mã OTP và mật khẩu mới" });
            }

            string email = (req.Email ?? req.TenDangNhapOrEmail ?? "").Trim().ToLower();
            if (string.IsNullOrWhiteSpace(email))
            {
                return BadRequest(new { success = false, message = "Thiếu thông tin Gmail sinh viên" });
            }

            if (!_khoOtp.TryGetValue(email, out var item) || item.HetHan < DateTime.UtcNow)
            {
                return BadRequest(new { success = false, message = "Mã OTP không hợp lệ hoặc đã hết hạn" });
            }

            if (item.Otp != req.Otp.Trim())
            {
                return BadRequest(new { success = false, message = "Mã OTP không chính xác" });
            }

            bool ok = db.DatLaiMatKhau(item.MaTK, req.MatKhauMoi.Trim());
            if (!ok)
            {
                return StatusCode(500, new { success = false, message = "Đặt lại mật khẩu thất bại" });
            }

            _khoOtp.TryRemove(email, out _);
            _khoOtp.TryRemove(item.Email.Trim().ToLower(), out _);

            return Ok(new { success = true, message = "Đặt lại mật khẩu thành công! Bạn có thể đăng nhập ngay" });
        }

        private async Task<bool> GuiEmailOtpAsync(string emailNguoiNhan, string hoTen, string maOtp)
        {
            try
            {
                string host = configuration?["SmtpSettings:Server"] ?? "smtp.gmail.com";
                int port = int.TryParse(configuration?["SmtpSettings:Port"], out int p) ? p : 587;
                string senderEmail = configuration?["SmtpSettings:SenderEmail"] ?? "";
                string senderPass = configuration?["SmtpSettings:Password"] ?? "";
                string senderName = configuration?["SmtpSettings:SenderName"] ?? "Hệ thống Quản lý Thực tập";
                bool enableSsl = !bool.TryParse(configuration?["SmtpSettings:EnableSsl"], out bool ssl) || ssl;

                if (string.IsNullOrWhiteSpace(senderEmail) || string.IsNullOrWhiteSpace(senderPass))
                {
                    Console.WriteLine("[SMTP ERROR] Chua cau hinh SenderEmail hoac Password trong appsettings.json");
                    return false;
                }

                using var client = new SmtpClient(host, port)
                {
                    EnableSsl = enableSsl,
                    UseDefaultCredentials = false,
                    Credentials = new NetworkCredential(senderEmail.Trim(), senderPass.Trim().Replace(" ", "")),
                    DeliveryMethod = SmtpDeliveryMethod.Network,
                    Timeout = 20000
                };
                using var msg = new MailMessage
                {
                    From = new MailAddress(senderEmail.Trim(), senderName),
                    Subject = "Mã xác thực OTP đặt lại mật khẩu - Quản lý thực tập",
                    Body = $"<div style='font-family:Arial,sans-serif;padding:24px;max-width:520px;margin:auto;border:1px solid #e2e8f0;border-radius:12px;background:#ffffff;'>"
                         + $"<h2 style='color:#2457C5;margin-top:0;'>Xác thực đặt lại mật khẩu</h2>"
                         + $"<p>Xin chào <strong>{(string.IsNullOrWhiteSpace(hoTen) ? "Sinh viên" : hoTen)}</strong>,</p>"
                         + $"<p>Bạn đã yêu cầu đặt lại mật khẩu cho tài khoản sinh viên. Mã xác thực OTP riêng tư của bạn là:</p>"
                         + $"<div style='background:#f0f4ff;padding:18px;text-align:center;font-size:32px;font-weight:bold;letter-spacing:8px;color:#2457C5;border-radius:8px;margin:24px 0;'>{maOtp}</div>"
                         + $"<p>Mã OTP này có hiệu lực trong <strong>5 phút</strong>. Tuyệt đối không chia sẻ mã này cho bất kỳ ai để bảo vệ tài khoản.</p>"
                         + $"<p style='color:#64748b;font-size:12px;margin-top:24px;border-top:1px solid #f1f5f9;padding-top:12px;'>Nếu bạn không yêu cầu đặt lại mật khẩu, vui lòng bỏ qua email này.</p>"
                         + $"</div>",
                    IsBodyHtml = true
                };
                msg.To.Add(emailNguoiNhan);
                await client.SendMailAsync(msg);
                Console.WriteLine("[SMTP SUCCESS] Da gui OTP den " + emailNguoiNhan);
                return true;
            }
            catch (Exception ex)
            {
                Console.WriteLine("Loi gui email OTP: " + ex.Message);
                return false;
            }
        }

        private static string CheEmail(string email)
        {
            if (string.IsNullOrWhiteSpace(email) || !email.Contains('@')) return email;
            var parts = email.Split('@');
            var name = parts[0];
            var domain = parts[1];
            if (name.Length <= 2) return name[0] + "***@" + domain;
            return name[0] + new string('*', Math.Min(name.Length - 2, 4)) + name[^1] + "@" + domain;
        }
    }

    public class CapNhatAnhRequest
    {
        public string? AnhDaiDien { get; set; }
    }

    public class DoiMatKhauRequest
    {
        public string TenDangNhap { get; set; } = string.Empty;
        public string MatKhauCu { get; set; } = string.Empty;
        public string MatKhauMoi { get; set; } = string.Empty;
    }

    public class GuiOtpQuenMatKhauRequest
    {
        public string? Email { get; set; }
        public string? TenDangNhapOrEmail { get; set; }
    }

    public class XacThucOtpRequest
    {
        public string? Email { get; set; }
        public string? TenDangNhapOrEmail { get; set; }
        public string Otp { get; set; } = string.Empty;
    }

    public class DatLaiMatKhauRequest
    {
        public string? Email { get; set; }
        public string? TenDangNhapOrEmail { get; set; }
        public string Otp { get; set; } = string.Empty;
        public string MatKhauMoi { get; set; } = string.Empty;
    }
}