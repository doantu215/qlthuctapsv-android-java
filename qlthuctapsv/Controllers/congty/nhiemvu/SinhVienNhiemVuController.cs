using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using MySqlConnector;
using qlthuctapsv.Models.congty.nhiemvu;
using qlthuctapsv.Services;
using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;

namespace qlthuctapsv.Controllers.sinhvien.nhiemvu
{
    [ApiController]
    public class SinhVienNhiemVuController : ControllerBase
    {
        private readonly string _connectionString;
        private readonly ChiTietNhiemVuDBHandler _ctHandler;
        private readonly FirebaseNotificationService _firebase;

        public SinhVienNhiemVuController(
            IConfiguration configuration,
            IWebHostEnvironment env,
            FirebaseNotificationService firebase)
        {
            _connectionString = configuration.GetConnectionString("KetNoiSQL")
                ?? throw new InvalidOperationException("Không tìm thấy KetNoiSQL");
            _ctHandler = new ChiTietNhiemVuDBHandler(configuration, env);
            _firebase = firebase;
        }

        private MySqlConnection Connection() => new MySqlConnection(_connectionString);

        [HttpGet("/api/sinh-vien/nhiem-vu/{tenDangNhap}")]
        public async Task<IActionResult> GetDanhSachNhiemVu(string tenDangNhap)
        {
            if (string.IsNullOrWhiteSpace(tenDangNhap))
                return BadRequest(new { success = false, message = "Thiếu tên đăng nhập" });

            try
            {
                var dsNhiemVu = new List<dynamic>();

                string sql = @"
                    SELECT 
                        v.MaNhiemVu, v.MaTaiKhoanCongTy, v.MaNhanVienThucTap,
                        v.TieuDe, v.MoTa, v.MucDoUuTien, v.NgayGiao, v.HanHoanThanh,
                        v.TrangThai, v.MaTaiKhoanSinhVien, v.TenViTri, v.TenCongTy,
                        v.TongChiTiet, v.SoChiTietHoanThanh, v.SoChiTietChoDuyet, v.SoChiTietCanSua, v.TienDo
                    FROM vw_nhiemvugiaovien v
                    INNER JOIN TaiKhoanSinhVien sv ON v.MaTaiKhoanSinhVien = sv.MaTaiKhoanSinhVien
                    WHERE LOWER(TRIM(sv.TenDangNhap)) = LOWER(TRIM(@TenDangNhap))
                      AND v.DaLuuTru = 0
                    ORDER BY v.NgayGiao DESC, v.MaNhiemVu DESC";

                using var conn = Connection();
                await conn.OpenAsync();

                using (var cmd = new MySqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@TenDangNhap", tenDangNhap.Trim());
                    using var rd = await cmd.ExecuteReaderAsync();

                    string S(string n) => rd[n] == DBNull.Value ? "" : Convert.ToString(rd[n]) ?? "";
                    int I(string n) => rd[n] == DBNull.Value ? 0 : Convert.ToInt32(rd[n]);
                    decimal M(string n) => rd[n] == DBNull.Value ? 0 : Convert.ToDecimal(rd[n]);
                    string D(string n) => rd[n] == DBNull.Value ? "" : Convert.ToDateTime(rd[n]).ToString("yyyy-MM-dd HH:mm:ss");

                    while (await rd.ReadAsync())
                    {
                        dsNhiemVu.Add(new
                        {
                            maNhiemVu = I("MaNhiemVu"),
                            maTaiKhoanCongTy = I("MaTaiKhoanCongTy"),
                            maNhanVienThucTap = I("MaNhanVienThucTap"),
                            tieuDe = S("TieuDe"),
                            moTa = rd["MoTa"] == DBNull.Value ? null : Convert.ToString(rd["MoTa"]),
                            mucDoUuTien = I("MucDoUuTien"),
                            ngayGiao = D("NgayGiao"),
                            hanHoanThanh = D("HanHoanThanh"),
                            trangThai = I("TrangThai"),
                            tenViTri = S("TenViTri"),
                            tenCongTy = S("TenCongTy"),
                            tongChiTiet = I("TongChiTiet"),
                            soChiTietHoanThanh = I("SoChiTietHoanThanh"),
                            soChiTietChoDuyet = I("SoChiTietChoDuyet"),
                            soChiTietCanSua = I("SoChiTietCanSua"),
                            tienDo = M("TienDo")
                        });
                    }
                }

                var ketQua = new List<object>();
                foreach (var nv in dsNhiemVu)
                {
                    int maNhiemVu = nv.maNhiemVu;
                    var dsCon = await _ctHandler.GetByMaNhiemVuAsync(maNhiemVu) ?? new List<ChiTietNhiemVuModel>();

                    ketQua.Add(new
                    {
                        maNhiemVu = nv.maNhiemVu,
                        tieuDe = nv.tieuDe,
                        moTa = nv.moTa,
                        mucDoUuTien = nv.mucDoUuTien,
                        ngayGiao = nv.ngayGiao,
                        hanHoanThanh = nv.hanHoanThanh,
                        trangThai = nv.trangThai,
                        tenViTri = nv.tenViTri,
                        tenCongTy = nv.tenCongTy,
                        tongChiTiet = nv.tongChiTiet,
                        soChiTietHoanThanh = nv.soChiTietHoanThanh,
                        soChiTietChoDuyet = nv.soChiTietChoDuyet,
                        soChiTietCanSua = nv.soChiTietCanSua,
                        tienDo = nv.tienDo,
                        danhSachChiTiet = dsCon
                    });
                }

                return Ok(new { success = true, total = ketQua.Count, data = ketQua });
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine("API_SV_NHIEMVU: " + ex);
                return StatusCode(500, new { success = false, message = "Lỗi máy chủ khi tải nhiệm vụ" });
            }
        }

        [HttpGet("/api/sinh-vien/nhiem-vu/bao-cao/{maChiTiet:int}")]
        public async Task<IActionResult> GetBaoCao(int maChiTiet)
        {
            if (maChiTiet <= 0) return BadRequest(new { success = false, message = "Mã công việc không hợp lệ" });

            try
            {
                var dsBaoCao = await _ctHandler.GetBaoCaoByChiTietAsync(maChiTiet);
                return Ok(new { success = true, data = dsBaoCao ?? new List<BaoCaoModel>() });
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine("API_SV_BAOCAO: " + ex);
                return StatusCode(500, new { success = false, message = "Lỗi khi tải báo cáo" });
            }
        }

        [HttpPost("/api/sinh-vien/nhiem-vu/nop-bao-cao")]
        public async Task<IActionResult> NopBaoCao([FromForm] int maChiTiet, [FromForm] string noiDungBaoCao, [FromForm] List<IFormFile>? files)
        {
            if (maChiTiet <= 0) return BadRequest(new { success = false, message = "Mã công việc không hợp lệ" });
            if (string.IsNullOrWhiteSpace(noiDungBaoCao)) return BadRequest(new { success = false, message = "Vui lòng nhập ghi chú hoặc nội dung báo cáo" });

            try
            {
                int maBaoCao = await _ctHandler.SinhVienGuiBaoCaoAsync(maChiTiet, noiDungBaoCao.Trim(), files);

                if (maBaoCao > 0)
                {
                    _ = _firebase.GuiThongBaoNhiemVuAsync("nop_bao_cao", 0, maChiTiet);
                    return Ok(new { success = true, maBaoCao, message = "Nộp báo cáo công việc thành công!" });
                }

                return BadRequest(new { success = false, message = "Không thể nộp báo cáo lúc này" });
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine("API_SV_NOPBAOCAO: " + ex);
                return StatusCode(500, new { success = false, message = "Lỗi máy chủ khi nộp báo cáo" });
            }
        }
    }
}