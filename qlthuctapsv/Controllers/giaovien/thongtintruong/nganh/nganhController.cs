
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using MySqlConnector;
using qlthuctapsv.Models.giaovien.thongtintruong.nganh;

namespace qlthuctapsv.Controllers.giaovien.thongtintruong.nganh
{
    public class nganhController : Controller
    {
        private readonly nganhDBHandle db;

        public nganhController(
            IConfiguration configuration)
        {
            db = new nganhDBHandle(configuration);
        }

        public IActionResult Index()
        {
            var danhSach = db.GetAll();
            return View("nganh", danhSach);
        }

        [HttpGet]
        public IActionResult Them()
        {
            return View("Them", new nganhModel());
        }

        [HttpPost]
        public IActionResult Them(nganhModel model)
        {
            if (string.IsNullOrWhiteSpace(model.TenNganh))
            {
                ViewBag.Loi = "Nhập tên ngành!";
                return View("Them", model);
            }

            try
            {
                bool ketQua = db.Them(model);

                if (!ketQua)
                {
                    ViewBag.Loi = "Thêm ngành thất bại!";
                    return View("Them", model);
                }

                return RedirectToAction("Index");
            }
            catch (MySqlException)
            {
                ViewBag.Loi = "Không thể thêm ngành!";
                return View("Them", model);
            }
        }

        [HttpGet]
        public IActionResult Sua(int id)
        {
            var model = db.GetById(id);

            if (model == null)
            {
                return NotFound();
            }

            return View("Sua", model);
        }

        [HttpPost]
        public IActionResult Sua(nganhModel model)
        {
            if (string.IsNullOrWhiteSpace(model.TenNganh))
            {
                ViewBag.Loi = "Nhập tên ngành!";
                return View("Sua", model);
            }

            try
            {
                bool ketQua = db.CapNhat(model);

                if (!ketQua)
                {
                    ViewBag.Loi = "Cập nhật ngành thất bại!";
                    return View("Sua", model);
                }

                return RedirectToAction("Index");
            }
            catch (MySqlException)
            {
                ViewBag.Loi = "Không thể cập nhật ngành!";
                return View("Sua", model);
            }
        }

        [HttpPost]
        public IActionResult Xoa(int id)
        {
            try
            {
                bool ketQua = db.Xoa(id);

                TempData["ThongBao"] = ketQua
                    ? "Xóa ngành thành công!"
                    : "Không tìm thấy ngành cần xóa!";
            }
            catch (MySqlException)
            {
                TempData["ThongBao"] =
                    "Không thể xóa ngành vì đang được sử dụng!";
            }

            return RedirectToAction("Index");
        }
    }
}
