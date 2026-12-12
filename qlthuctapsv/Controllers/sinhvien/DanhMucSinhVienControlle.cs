
using System;
using System.Linq;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using qlthuctapsv.Models.giaovien.thongtintruong.khoa;
using qlthuctapsv.Models.giaovien.thongtintruong.lop;
using qlthuctapsv.Models.giaovien.thongtintruong.nganh;

namespace qlthuctapsv.Controllers.sinhvien
{
    [ApiController]
    [Route("api/sinh-vien/danh-muc")]
    public class DanhMucSinhVienController : ControllerBase
    {
        private readonly khoaDBHandle khoaDB;
        private readonly lopDBHandle lopDB;
        private readonly nganhDBHandle nganhDB;

        public DanhMucSinhVienController(
            IConfiguration configuration)
        {
            khoaDB = new khoaDBHandle(configuration);
            lopDB = new lopDBHandle(configuration);
            nganhDB = new nganhDBHandle(configuration);
        }

        [HttpGet("khoa")]
        public IActionResult GetDanhSachKhoa()
        {
            try
            {
                var danhSach = khoaDB.GetAll();
                return Ok(danhSach);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    success = false,
                    message = "Không tải được danh sách Khoa",
                    error = ex.Message
                });
            }
        }

        [HttpGet("khoa/{maKhoa:int}")]
        public IActionResult GetKhoaTheoMa(int maKhoa)
        {
            if (maKhoa <= 0)
            {
                return BadRequest(new
                {
                    success = false,
                    message = "Mã Khoa không hợp lệ"
                });
            }

            try
            {
                var khoa = khoaDB.GetById(maKhoa);

                if (khoa == null)
                {
                    return NotFound(new
                    {
                        success = false,
                        message = "Không tìm thấy Khoa"
                    });
                }

                return Ok(khoa);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    success = false,
                    message = "Không lấy được thông tin Khoa",
                    error = ex.Message
                });
            }
        }

        [HttpGet("lop/{maKhoa:int}")]
        public IActionResult GetDanhSachLopTheoKhoa(
            int maKhoa)
        {
            if (maKhoa <= 0)
            {
                return BadRequest(new
                {
                    success = false,
                    message = "Mã Khoa không hợp lệ"
                });
            }

            try
            {
                var khoa = khoaDB.GetById(maKhoa);

                if (khoa == null)
                {
                    return NotFound(new
                    {
                        success = false,
                        message = "Không tìm thấy Khoa"
                    });
                }

                var danhSach = lopDB.GetAll()
                    .Where(lop => lop.MaKhoa == maKhoa)
                    .Select(lop => new
                    {
                        maLop = lop.MaLop,
                        tenLop = lop.TenLop,
                        maKhoa = lop.MaKhoa,
                        maNganh = lop.MaNganh
                    })
                    .ToList();

                return Ok(danhSach);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    success = false,
                    message = "Không tải được danh sách Lớp",
                    error = ex.Message
                });
            }
        }

        [HttpGet("nganh")]
        public IActionResult GetDanhSachNganh()
        {
            try
            {
                var danhSach = nganhDB.GetAll();
                return Ok(danhSach);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    success = false,
                    message = "Không tải được danh sách Ngành",
                    error = ex.Message
                });
            }
        }

        [HttpGet("nganh/{maNganh:int}")]
        public IActionResult GetNganhTheoMa(
            int maNganh)
        {
            if (maNganh <= 0)
            {
                return BadRequest(new
                {
                    success = false,
                    message = "Mã Ngành không hợp lệ"
                });
            }

            try
            {
                var nganh = nganhDB.GetById(maNganh);

                if (nganh == null)
                {
                    return NotFound(new
                    {
                        success = false,
                        message = "Không tìm thấy Ngành"
                    });
                }

                return Ok(nganh);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    success = false,
                    message = "Không lấy được thông tin Ngành",
                    error = ex.Message
                });
            }
        }

        [HttpGet("nganh-theo-lop/{maLop:int}")]
        public IActionResult GetNganhTheoLop(
            int maLop)
        {
            if (maLop <= 0)
            {
                return BadRequest(new
                {
                    success = false,
                    message = "Mã Lớp không hợp lệ"
                });
            }

            try
            {
                var lop = lopDB.GetById(maLop);

                if (lop == null)
                {
                    return NotFound(new
                    {
                        success = false,
                        message = "Không tìm thấy Lớp"
                    });
                }

                var nganh = nganhDB.GetById(
                    lop.MaNganh);

                if (nganh == null)
                {
                    return NotFound(new
                    {
                        success = false,
                        message = "Không tìm thấy Ngành của Lớp"
                    });
                }

                return Ok(new
                {
                    maNganh = nganh.MaNganh,
                    tenNganh = nganh.TenNganh
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    success = false,
                    message = "Không lấy được Ngành theo Lớp",
                    error = ex.Message
                });
            }
        }
    }
}
