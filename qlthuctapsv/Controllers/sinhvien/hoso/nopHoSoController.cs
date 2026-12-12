using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using qlthuctapsv.Models.sinhvien.hoso;
using qlthuctapsv.Services;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace qlthuctapsv.Controllers.sinhvien.hoso
{
    [ApiController]
    public class nopHoSoController : ControllerBase
    {
        private readonly NopHoSoDBHandle db;
        private readonly IWebHostEnvironment env;
        private readonly FirebaseNotificationService firebase;

        private const long MaxFileSize = 10 * 1024 * 1024;
        private static readonly string[] FileExtensions = { ".pdf", ".doc", ".docx" };
        private static readonly string[] ImageExtensions = { ".jpg", ".jpeg", ".png", ".webp" };

        public nopHoSoController(IConfiguration config, IWebHostEnvironment environment, FirebaseNotificationService firebase)
        {
            db = new NopHoSoDBHandle(config);
            env = environment;
            this.firebase = firebase;
        }

        private int MaSinhVien => HttpContext.Session.GetInt32("MaTaiKhoanSinhVien") ?? 0;
        private int MaCongTy => HttpContext.Session.GetInt32("MaTaiKhoanCongTy") ?? 0;

        private string ThuMucLuu => Path.Combine(env.WebRootPath ?? Path.Combine(env.ContentRootPath, "wwwroot"), "uploads", "nophoso");

        [HttpGet("api/nophoso")]
        public IActionResult Index() => Ok(new { success = true });

        [HttpGet("api/nophoso/kiem-tra-session")]
        public IActionResult KiemTraSession() => Ok(new { success = true, daDangNhapSinhVien = MaSinhVien > 0, daDangNhapCongTy = MaCongTy > 0 });

        [HttpGet("api/nophoso/kiem-tra-da-nop/{maTin:int}")]
        public IActionResult KiemTraDaNop(int maTin)
        {
            if (MaSinhVien <= 0) return Unauthorized(new { success = false, message = "Chưa đăng nhập" });
            bool daNop = db.DaNopHoSo(maTin, MaSinhVien);
            int trangThaiXacThuc = db.LayTrangThaiXacThuc(MaSinhVien);
            return Ok(new
            {
                success = true,
                daNop,
                trangThaiXacThuc,
                daXacThuc = trangThaiXacThuc == 2
            });
        }

        [HttpGet("api/nophoso/cong-khai/{id:int}")]
        public IActionResult ChiTietCongKhai(int id)
        {
            var hoSo = db.GetChiTiet(id);
            return hoSo == null ? NotFound() : Ok(new { success = true, maNopHoSo = hoSo.MaNopHoSo, maTinTuyenDung = hoSo.MaTinTuyenDung, trangThai = hoSo.TrangThai });
        }

        [HttpGet("api/nophoso/cua-toi")]
        public IActionResult DanhSachCuaToi()
        {
            if (MaSinhVien <= 0) return Unauthorized();

            try
            {
                return Ok(new { success = true, data = db.GetHoSoSinhVien(MaSinhVien) });
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine(ex);
                return StatusCode(500, new { success = false });
            }
        }

        [HttpGet("api/nophoso/chi-tiet/{id:int}")]
        public IActionResult ChiTiet(int id)
        {
            if (MaSinhVien <= 0 && MaCongTy <= 0) return Unauthorized();

            try
            {
                var hoSo = db.GetChiTiet(id);
                if (hoSo == null) return NotFound();

                bool coQuyen =
                    (MaSinhVien > 0 && hoSo.MaTaiKhoanSinhVien == MaSinhVien) ||
                    (MaCongTy > 0 && db.ThuocCongTy(id, MaCongTy));

                return coQuyen ? Ok(new { success = true, data = hoSo }) : Forbid();
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine(ex);
                return StatusCode(500, new { success = false });
            }
        }

        [HttpGet("api/nophoso/congty")]
        public IActionResult DanhSachCongTy()
        {
            if (MaCongTy <= 0) return Unauthorized();

            try
            {
                return Ok(new { success = true, data = db.GetHoSoCongTy(MaCongTy) });
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine(ex);
                return StatusCode(500, new { success = false });
            }
        }

        [HttpPost("api/nophoso/nop")]
        [RequestSizeLimit(50 * 1024 * 1024)]
        public async Task<IActionResult> Nop(
            [FromForm] int maTinTuyenDung,
            [FromForm] string? ghiChuSinhVien,
            [FromForm] string? linkCV,
            [FromForm] List<IFormFile>? files,
            [FromForm] List<IFormFile>? images)
        {
            if (MaSinhVien <= 0) return Unauthorized(new { success = false });

            if (maTinTuyenDung <= 0 || ghiChuSinhVien?.Length > 5000)
                return BadRequest(new { success = false });

            int trangThaiXacThuc = db.LayTrangThaiXacThuc(MaSinhVien);
            if (trangThaiXacThuc != 2)
            {
                string thongBao = trangThaiXacThuc switch
                {
                    1 => "Hồ sơ của bạn đang trong trạng thái Chờ xác thực. Vui lòng đợi giáo viên phê duyệt trước khi nộp hồ sơ!",
                    3 => "Hồ sơ xác thực sinh viên của bạn bị yêu cầu xác thực lại. Vui lòng cập nhật lại minh chứng thẻ sinh viên trước khi nộp hồ sơ!",
                    _ => "Bạn cần xác thực sinh viên để nộp hồ sơ ứng tuyển!"
                };
                return BadRequest(new { success = false, message = thongBao });
            }

            if (!string.IsNullOrWhiteSpace(linkCV) &&
                (!Uri.TryCreate(linkCV, UriKind.Absolute, out var uri) ||
                 (uri.Scheme != "http" && uri.Scheme != "https")))
            {
                return BadRequest(new { success = false, message = "Link CV không hợp lệ" });
            }

            var tepGui = new List<(IFormFile File, string Loai)>();

            tepGui.AddRange((files ?? new List<IFormFile>())
                .Where(x => x.Length > 0)
                .Select(x => (x, "FILE")));

            tepGui.AddRange((images ?? new List<IFormFile>())
                .Where(x => x.Length > 0)
                .Select(x => (x, "ANH")));

            if (tepGui.Count > 10)
                return BadRequest(new { success = false, message = "Tối đa 10 tệp" });

            foreach (var item in tepGui)
            {
                string ext = Path.GetExtension(item.File.FileName).ToLowerInvariant();

                bool hopLe = (item.Loai == "ANH" ? ImageExtensions : FileExtensions)
                    .Contains(ext);

                if (!hopLe || item.File.Length > MaxFileSize)
                    return BadRequest(new { success = false, message = "Tệp không hợp lệ hoặc quá 10 MB" });
            }

            int maCongTy = db.LayMaCongTyTheoTinTuyenDung(maTinTuyenDung) ?? 0;

            Console.WriteLine(
                $"[NOP_HO_SO] maTinTuyenDung={maTinTuyenDung}, maSinhVien={MaSinhVien}, maCongTy={maCongTy}");

            if (maCongTy <= 0)
                return NotFound(new { success = false, message = "Tin tuyển dụng không tồn tại" });

            if (db.DaNopHoSo(maTinTuyenDung, MaSinhVien))
                return Conflict(new { success = false, message = "Hồ sơ đã được nộp" });

            var thongTin = db.LayThongTinSinhVien(MaSinhVien);

            if (thongTin == null)
                return NotFound(new { success = false, message = "Không tìm thấy sinh viên" });

            var model = new NopHoSoModel
            {
                MaTinTuyenDung = maTinTuyenDung,
                MaTaiKhoanSinhVien = MaSinhVien,
                HoTen = thongTin.Value.HoTen,
                SoDienThoai = thongTin.Value.SoDienThoai,
                Email = thongTin.Value.Email,
                GhiChuSinhVien = ghiChuSinhVien,
                TrangThai = 0
            };

            if (!string.IsNullOrWhiteSpace(linkCV))
            {
                model.TepDinhKem.Add(new TepDinhKemHoSoModel
                {
                    LoaiTep = "LINK",
                    TenTep = "Link CV",
                    DuongDan = linkCV.Trim()
                });
            }

            var tepDaLuu = new List<string>();

            try
            {
                Directory.CreateDirectory(ThuMucLuu);

                foreach (var item in tepGui)
                {
                    string ext = Path.GetExtension(item.File.FileName).ToLowerInvariant();
                    string tenLuu = Guid.NewGuid().ToString("N") + ext;
                    string path = Path.Combine(ThuMucLuu, tenLuu);

                    await using (var stream = new FileStream(
                        path,
                        FileMode.CreateNew,
                        FileAccess.Write,
                        FileShare.None,
                        81920,
                        true))
                    {
                        await item.File.CopyToAsync(stream);
                    }

                    tepDaLuu.Add(path);

                    model.TepDinhKem.Add(new TepDinhKemHoSoModel
                    {
                        LoaiTep = item.Loai,
                        TenTep = Path.GetFileName(item.File.FileName),
                        DuongDan = "uploads/nophoso/" + tenLuu,
                        LoaiMime = item.File.ContentType,
                        KichThuoc = item.File.Length
                    });
                }

                int maHoSo = db.Them(model);

                if (maHoSo <= 0)
                    throw new Exception("Không tạo được hồ sơ");

                await firebase.GuiThongBaoHoSoAsync("them", maHoSo, MaSinhVien);

                return Ok(new
                {
                    success = true,
                    message = "Nộp hồ sơ thành công",
                    maNopHoSo = maHoSo,
                    trangThai = 0
                });
            }
            catch (Exception ex)
            {
                foreach (string path in tepDaLuu)
                {
                    try
                    {
                        if (System.IO.File.Exists(path))
                            System.IO.File.Delete(path);
                    }
                    catch
                    {
                    }
                }

                Console.Error.WriteLine("[NOP_HO_SO] LỖI LƯU DATABASE: " + ex);

                return StatusCode(500, new
                {
                    success = false,
                    message = "Không thể nộp hồ sơ"
                });
            }
        }

        [HttpPut("api/nophoso/trang-thai/{id:int}")]
        public async Task<IActionResult> CapNhatTrangThai(
            int id,
            [FromBody] CapNhatTrangThaiNopHoSoRequest request)
        {
            if (MaCongTy <= 0) return Unauthorized();

            if (request == null ||
                request.TrangThai < 0 ||
                request.TrangThai > 4 ||
                request.GhiChuCongTy?.Length > 5000)
            {
                return BadRequest();
            }

            if (request.TrangThai == 2 &&
                (!request.NgayHenPhongVan.HasValue ||
                 request.NgayHenPhongVan.Value <= DateTime.Now))
            {
                return BadRequest(new
                {
                    success = false,
                    message = "Ngày phỏng vấn không hợp lệ"
                });
            }

            try
            {
                var (ketQua, maTinTuyenDung, soLuongThayDoi) = db.CapNhatTrangThaiVaTruSoLuong(
                    id,
                    MaCongTy,
                    request.TrangThai,
                    request.GhiChuCongTy,
                    request.NgayHenPhongVan);

                if (ketQua)
                {
                    var hoSo = db.GetChiTiet(id);
                    await firebase.GuiThongBaoHoSoAsync("sua", id, hoSo?.MaTaiKhoanSinhVien ?? 0);

                    if (soLuongThayDoi && maTinTuyenDung > 0)
                    {
                        await firebase.GuiThongBaoTuyenDungAsync("sua", maTinTuyenDung);
                    }

                    if (request.TrangThai == 4)
                    {
                        await firebase.GuiThongBaoNhanVienThucTapAsync("them", 0, "", "", (hoSo?.MaTaiKhoanSinhVien ?? 0).ToString());
                    }
                }

                return ketQua
                    ? Ok(new { success = true, maNopHoSo = id, trangThai = request.TrangThai })
                    : NotFound(new { success = false });
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine(ex);
                return StatusCode(500, new { success = false });
            }
        }

        [HttpPost("api/nophoso/xoa/{id:int}")]
        public async Task<IActionResult> Xoa(int id)
        {
            if (MaCongTy <= 0) return Unauthorized();

            try
            {
                var hoSo = db.GetChiTiet(id);

                bool ketQua = db.XoaHoSo(id, MaCongTy);

                if (ketQua)
                {
                    await firebase.GuiThongBaoHoSoAsync("xoa", id, hoSo?.MaTaiKhoanSinhVien ?? 0);

                    if (hoSo != null && hoSo.MaTinTuyenDung > 0 && hoSo.TrangThai == 4)
                    {
                        await firebase.GuiThongBaoTuyenDungAsync("sua", hoSo.MaTinTuyenDung);
                    }
                }

                return ketQua
                    ? Ok(new { success = true })
                    : NotFound(new { success = false });
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine(ex);
                return StatusCode(500, new { success = false });
            }
        }
    }

    public class CapNhatTrangThaiNopHoSoRequest
    {
        public int TrangThai { get; set; }
        public string? GhiChuCongTy { get; set; }
        public DateTime? NgayHenPhongVan { get; set; }
    }
}