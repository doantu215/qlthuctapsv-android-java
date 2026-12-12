using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using qlthuctapsv.Models.congty.danhgia;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace qlthuctapsv.Controllers.sinhvien.danhgia
{
    [ApiController]
    [Route("api/sinh-vien/danh-gia")]
    public class DanhGiaSinhVienController : ControllerBase
    {
        private readonly DanhGiaThucTapDBHandle db;

        public DanhGiaSinhVienController(IConfiguration configuration)
        {
            db = new DanhGiaThucTapDBHandle(configuration);
        }

        [HttpGet("{tenDangNhap}")]
        public async Task<IActionResult> LayDanhGiaSinhVien(string tenDangNhap)
        {
            if (string.IsNullOrWhiteSpace(tenDangNhap))
            {
                return BadRequest(new { success = false, message = "Thiếu tên đăng nhập" });
            }

            try
            {
                var list = await db.LayDanhGiaSinhVienAsync(tenDangNhap.Trim());
                return Ok(new
                {
                    success = true,
                    total = list.Count,
                    data = list
                });
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine("API_DANHGIA_SV: " + ex);
                return StatusCode(500, new { success = false, message = "Lỗi máy chủ: " + ex.Message });
            }
        }

        [HttpGet("chi-tiet/{id:int}")]
        public async Task<IActionResult> ChiTiet(int id)
        {
            if (id <= 0) return BadRequest(new { success = false, message = "Mã đánh giá không hợp lệ" });

            try
            {
                var data = await db.LayChiTietDanhGiaAsync(id);
                if (data == null)
                {
                    return NotFound(new { success = false, message = "Không tìm thấy đánh giá này" });
                }
                return Ok(new { success = true, data });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { success = false, message = ex.Message });
            }
        }
    }
}
