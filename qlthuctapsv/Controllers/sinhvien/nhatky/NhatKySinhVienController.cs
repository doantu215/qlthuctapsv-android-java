using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using qlthuctapsv.Models.sinhvien.nhatky;

using qlthuctapsv.Services;

namespace qlthuctapsv.Controllers.sinhvien.nhatky
{
    [ApiController]
    [Route("api/sinh-vien/nhat-ky")]
    public class NhatKySinhVienController : ControllerBase
    {
        private readonly NhatKySinhVienDBHandle db;
        private readonly IWebHostEnvironment env;
        private readonly FirebaseNotificationService firebase;

        public NhatKySinhVienController(IConfiguration configuration, IWebHostEnvironment environment, FirebaseNotificationService firebaseNotificationService)
        {
            db = new NhatKySinhVienDBHandle(configuration);
            env = environment;
            firebase = firebaseNotificationService;
        }

        [HttpGet("{tenDangNhap}")]
        public async Task<IActionResult> GetDanhSach(
            string tenDangNhap,
            [FromQuery] string? tuKhoa,
            [FromQuery] DateTime? tuNgay,
            [FromQuery] DateTime? denNgay,
            [FromQuery] int? loaiNhatKy,
            [FromQuery] int? trangThai)
        {
            if (string.IsNullOrWhiteSpace(tenDangNhap))
            {
                return BadRequest(new { success = false, message = "Thiếu tên đăng nhập" });
            }

            try
            {
                var ds = await db.LayDanhSachNhatKyAsync(tenDangNhap, tuKhoa, tuNgay, denNgay, loaiNhatKy, trangThai);
                return Ok(new { success = true, data = ds, tongSo = ds.Count });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = "Lỗi khi lấy danh sách nhật ký: " + ex.Message });
            }
        }

        [HttpGet("danh-muc")]
        public async Task<IActionResult> GetDanhMuc([FromQuery] string? tenDangNhap = null)
        {
            try
            {
                string owner = !string.IsNullOrWhiteSpace(tenDangNhap)
                    ? tenDangNhap.Trim()
                    : (HttpContext.Session.GetString("TenDangNhap") ?? "");
                var ds = await db.LayDanhSachDanhMucAsync(owner);
                return Ok(new { success = true, data = ds });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = "Lỗi khi lấy danh mục: " + ex.Message });
            }
        }

        [HttpGet("nhiem-vu-chinh/{tenDangNhap}")]
        public async Task<IActionResult> GetNhiemVuChinh(string tenDangNhap)
        {
            if (string.IsNullOrWhiteSpace(tenDangNhap))
            {
                return BadRequest(new { success = false, message = "Thiếu tên đăng nhập" });
            }

            try
            {
                var ds = await db.LayDanhSachNhiemVuChinhAsync(tenDangNhap);
                return Ok(new { success = true, data = ds });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = "Lỗi khi lấy danh sách nhiệm vụ: " + ex.Message });
            }
        }

        [HttpGet("nhiem-vu-con/{maNhiemVu:int}")]
        public async Task<IActionResult> GetNhiemVuCon(int maNhiemVu)
        {
            if (maNhiemVu <= 0)
            {
                return BadRequest(new { success = false, message = "Mã nhiệm vụ không hợp lệ" });
            }

            try
            {
                var ds = await db.LayDanhSachNhiemVuConAsync(maNhiemVu);
                return Ok(new { success = true, data = ds });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = "Lỗi khi lấy công việc con: " + ex.Message });
            }
        }

        [HttpGet("chi-tiet/{id:int}")]
        public async Task<IActionResult> GetChiTiet(int id)
        {
            try
            {
                var item = await db.LayChiTietNhatKyAsync(id);
                if (item == null)
                {
                    return NotFound(new { success = false, message = "Không tìm thấy nhật ký" });
                }
                return Ok(new { success = true, data = item });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = "Lỗi khi lấy chi tiết: " + ex.Message });
            }
        }

        [HttpPost("them")]
        public async Task<IActionResult> ThemNhatKy(
            [FromForm] string tenDangNhap,
            [FromForm] int loaiNhatKy,
            [FromForm] int? maNhiemVu,
            [FromForm] int? maChiTiet,
            [FromForm] int? maDanhMucNhatKy,
            [FromForm] string tieuDe,
            [FromForm] string noiDung,
            [FromForm] string? ketQuaDatDuoc,
            [FromForm] string? khoKhanGiaiPhap,
            [FromForm] string ngayThucHien,
            [FromForm] string? gioBatDau,
            [FromForm] string? gioKetThuc,
            [FromForm] decimal? soGioLamViec,
            [FromForm] string? diaDiemLamViec,
            [FromForm] int? trangThai,
            [FromForm] List<IFormFile>? tepDinhKem)
        {
            if (string.IsNullOrWhiteSpace(tenDangNhap) || string.IsNullOrWhiteSpace(tieuDe) || string.IsNullOrWhiteSpace(noiDung))
            {
                return BadRequest(new { success = false, message = "Vui lòng nhập đầy đủ tiêu đề và nội dung" });
            }

            try
            {
                int maSinhVien = await db.LayMaSinhVienTheoTenDangNhapAsync(tenDangNhap);
                if (maSinhVien <= 0)
                {
                    return BadRequest(new { success = false, message = "Tài khoản sinh viên không tồn tại" });
                }

                var thongTinThucTap = await db.LayThongTinThucTapAsync(maSinhVien, maNhiemVu);

                DateTime ngayThucHienDate = DateTime.Today;
                if (!string.IsNullOrWhiteSpace(ngayThucHien))
                {
                    DateTime.TryParse(ngayThucHien, out ngayThucHienDate);
                }

                TimeSpan? tsBatDau = null;
                if (!string.IsNullOrWhiteSpace(gioBatDau) && TimeSpan.TryParse(gioBatDau, out var t1))
                {
                    tsBatDau = t1;
                }

                TimeSpan? tsKetThuc = null;
                if (!string.IsNullOrWhiteSpace(gioKetThuc) && TimeSpan.TryParse(gioKetThuc, out var t2))
                {
                    tsKetThuc = t2;
                }

                var model = new NhatKySinhVienModel
                {
                    MaTaiKhoanSinhVien = maSinhVien,
                    MaNhanVienThucTap = thongTinThucTap.Item1,
                    MaTaiKhoanCongTy = thongTinThucTap.Item2,
                    LoaiNhatKy = loaiNhatKy == 2 ? 2 : 1,
                    MaNhiemVu = loaiNhatKy == 1 ? maNhiemVu : null,
                    MaChiTiet = loaiNhatKy == 1 ? maChiTiet : null,
                    MaDanhMucNhatKy = maDanhMucNhatKy,
                    TieuDe = tieuDe.Trim(),
                    NoiDung = noiDung.Trim(),
                    KetQuaDatDuoc = ketQuaDatDuoc?.Trim(),
                    KhoKhanGiaiPhap = khoKhanGiaiPhap?.Trim(),
                    NgayThucHien = ngayThucHienDate,
                    GioBatDau = tsBatDau,
                    GioKetThuc = tsKetThuc,
                    SoGioLamViec = soGioLamViec,
                    DiaDiemLamViec = diaDiemLamViec?.Trim(),
                    TrangThai = trangThai ?? 1
                };

                var dsTep = new List<TepNhatKyModel>();

                if (tepDinhKem != null && tepDinhKem.Count > 0)
                {
                    string uploadFolder = Path.Combine(env.WebRootPath, "uploads", "nhatky");
                    if (!Directory.Exists(uploadFolder))
                    {
                        Directory.CreateDirectory(uploadFolder);
                    }

                    foreach (var file in tepDinhKem)
                    {
                        if (file.Length > 0)
                        {
                            string ext = Path.GetExtension(file.FileName).ToLowerInvariant();
                            string uniqueName = $"{Guid.NewGuid():N}_{Path.GetFileName(file.FileName)}";
                            string fullPath = Path.Combine(uploadFolder, uniqueName);

                            using (var stream = new FileStream(fullPath, FileMode.Create))
                            {
                                await file.CopyToAsync(stream);
                            }

                            bool laAnh = ext == ".jpg" || ext == ".jpeg" || ext == ".png" || ext == ".webp";
                            dsTep.Add(new TepNhatKyModel
                            {
                                LoaiTep = laAnh ? "ANH" : "FILE",
                                TenTep = file.FileName,
                                DuongDan = $"/uploads/nhatky/{uniqueName}",
                                LoaiMime = file.ContentType,
                                KichThuoc = file.Length
                            });
                        }
                    }
                }

                int maNhatKy = await db.ThemNhatKyAsync(model, dsTep);

                _ = firebase.GuiThongBaoNhatKyAsync("sinh_vien_gui", maNhatKy, tenDangNhap, model.TieuDe, tenDangNhap);

                return Ok(new
                {
                    success = true,
                    message = "Thêm nhật ký thành công",
                    maNhatKy = maNhatKy
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = "Lỗi khi lưu nhật ký: " + ex.Message });
            }
        }

        [HttpPost("them-danh-muc")]
        public async Task<IActionResult> ThemDanhMuc([FromForm] string tenDanhMuc, [FromForm] string? moTa, [FromForm] string? tenDangNhap = null)
        {
            if (string.IsNullOrWhiteSpace(tenDanhMuc))
            {
                return BadRequest(new { success = false, message = "Vui lòng nhập tên danh mục" });
            }

            try
            {
                string owner = !string.IsNullOrWhiteSpace(tenDangNhap)
                    ? tenDangNhap.Trim()
                    : (HttpContext.Session.GetString("TenDangNhap") ?? "");
                var dm = await db.ThemDanhMucAsync(tenDanhMuc, moTa, owner);
                return Ok(new { success = true, data = dm, message = "Thêm danh mục thành công" });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = "Lỗi khi thêm danh mục: " + ex.Message });
            }
        }

        [HttpPost("sua/{id:int}")]
        public async Task<IActionResult> SuaNhatKy(
            int id,
            [FromForm] string tenDangNhap,
            [FromForm] int loaiNhatKy,
            [FromForm] int? maNhiemVu,
            [FromForm] int? maChiTiet,
            [FromForm] int? maDanhMucNhatKy,
            [FromForm] string tieuDe,
            [FromForm] string noiDung,
            [FromForm] string? ketQuaDatDuoc,
            [FromForm] string? khoKhanGiaiPhap,
            [FromForm] string ngayThucHien,
            [FromForm] string? gioBatDau,
            [FromForm] string? gioKetThuc,
            [FromForm] decimal? soGioLamViec,
            [FromForm] string? diaDiemLamViec,
            [FromForm] string? danhSachTepXoa,
            [FromForm] List<IFormFile>? tepDinhKem)
        {
            if (string.IsNullOrWhiteSpace(tenDangNhap) || string.IsNullOrWhiteSpace(tieuDe) || string.IsNullOrWhiteSpace(noiDung))
            {
                return BadRequest(new { success = false, message = "Vui lòng nhập đầy đủ tiêu đề và nội dung" });
            }

            try
            {
                DateTime ngayThucHienDate = DateTime.Today;
                if (!string.IsNullOrWhiteSpace(ngayThucHien))
                {
                    DateTime.TryParse(ngayThucHien, out ngayThucHienDate);
                }

                TimeSpan? tsBatDau = null;
                if (!string.IsNullOrWhiteSpace(gioBatDau) && TimeSpan.TryParse(gioBatDau, out var t1))
                {
                    tsBatDau = t1;
                }

                TimeSpan? tsKetThuc = null;
                if (!string.IsNullOrWhiteSpace(gioKetThuc) && TimeSpan.TryParse(gioKetThuc, out var t2))
                {
                    tsKetThuc = t2;
                }

                var model = new NhatKySinhVienModel
                {
                    MaNhatKy = id,
                    LoaiNhatKy = loaiNhatKy == 2 ? 2 : 1,
                    MaNhiemVu = loaiNhatKy == 1 ? maNhiemVu : null,
                    MaChiTiet = loaiNhatKy == 1 ? maChiTiet : null,
                    MaDanhMucNhatKy = maDanhMucNhatKy,
                    TieuDe = tieuDe.Trim(),
                    NoiDung = noiDung.Trim(),
                    KetQuaDatDuoc = ketQuaDatDuoc?.Trim(),
                    KhoKhanGiaiPhap = khoKhanGiaiPhap?.Trim(),
                    NgayThucHien = ngayThucHienDate,
                    GioBatDau = tsBatDau,
                    GioKetThuc = tsKetThuc,
                    SoGioLamViec = soGioLamViec,
                    DiaDiemLamViec = diaDiemLamViec?.Trim(),
                    TrangThai = 1
                };

                var dsTepXoa = new List<int>();
                if (!string.IsNullOrWhiteSpace(danhSachTepXoa))
                {
                    foreach (var s in danhSachTepXoa.Split(',', StringSplitOptions.RemoveEmptyEntries))
                    {
                        if (int.TryParse(s.Trim(), out int mTep)) dsTepXoa.Add(mTep);
                    }
                }

                var dsTepMoi = new List<TepNhatKyModel>();
                if (tepDinhKem != null && tepDinhKem.Count > 0)
                {
                    string uploadFolder = Path.Combine(env.WebRootPath, "uploads", "nhatky");
                    if (!Directory.Exists(uploadFolder))
                    {
                        Directory.CreateDirectory(uploadFolder);
                    }

                    foreach (var file in tepDinhKem)
                    {
                        if (file.Length > 0)
                        {
                            string ext = Path.GetExtension(file.FileName).ToLowerInvariant();
                            string uniqueName = $"{Guid.NewGuid():N}_{Path.GetFileName(file.FileName)}";
                            string fullPath = Path.Combine(uploadFolder, uniqueName);

                            using (var stream = new FileStream(fullPath, FileMode.Create))
                            {
                                await file.CopyToAsync(stream);
                            }

                            bool laAnh = ext == ".jpg" || ext == ".jpeg" || ext == ".png" || ext == ".webp";
                            dsTepMoi.Add(new TepNhatKyModel
                            {
                                LoaiTep = laAnh ? "ANH" : "FILE",
                                TenTep = file.FileName,
                                DuongDan = $"/uploads/nhatky/{uniqueName}",
                                LoaiMime = file.ContentType,
                                KichThuoc = file.Length
                            });
                        }
                    }
                }

                bool kq = await db.CapNhatNhatKyAsync(model, dsTepMoi, dsTepXoa, tenDangNhap);
                if (kq)
                {
                    _ = firebase.GuiThongBaoNhatKyAsync("sinh_vien_sua", id, tenDangNhap, model.TieuDe, tenDangNhap);
                    return Ok(new { success = true, message = "Cập nhật nhật ký thành công" });
                }

                return BadRequest(new { success = false, message = "Không thể sửa nhật ký đã được chấm điểm hoặc không tồn tại" });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = "Lỗi khi cập nhật: " + ex.Message });
            }
        }

        [HttpDelete("xoa/{id:int}")]
        public async Task<IActionResult> XoaNhatKy(int id, [FromQuery] string tenDangNhap)
        {
            if (string.IsNullOrWhiteSpace(tenDangNhap))
            {
                return BadRequest(new { success = false, message = "Thiếu tên đăng nhập" });
            }

            try
            {
                var detail = await db.LayChiTietNhatKyAsync(id);
                bool kq = await db.XoaNhatKyAsync(id, tenDangNhap);
                if (kq)
                {
                    _ = firebase.GuiThongBaoNhatKyAsync("sinh_vien_xoa", id, tenDangNhap, detail?.TieuDe ?? "", tenDangNhap);
                    return Ok(new { success = true, message = "Xóa nhật ký thành công" });
                }
                return BadRequest(new { success = false, message = "Không thể xóa nhật ký đã được đánh giá hoặc không tồn tại" });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = "Lỗi khi xóa nhật ký: " + ex.Message });
            }
        }
    }
}
