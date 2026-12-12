using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using qlthuctapsv.Models.giaovien.thongtintruong.khoa;

namespace qlthuctapsv.Controllers.giaovien.thongtintruong.khoa
{
    public class khoaController : Controller
    {
        private readonly khoaDBHandle db;

        public khoaController(
            IConfiguration configuration)
        {
            db = new khoaDBHandle(configuration);
        }

        public IActionResult Index()
        {
            var danhSach = db.GetAll();
            return View("khoa", danhSach);
        }

        [HttpGet]
        public IActionResult Them()
        {
            return View("Them", new khoaModel());
        }

        [HttpPost]
        public IActionResult Them(khoaModel model)
        {
            if (string.IsNullOrWhiteSpace(model.TenKhoa))
            {
                ViewBag.Loi = "Nhập tên khoa!";
                return View("Them", model);
            }

            db.Them(model);
            return RedirectToAction("Index");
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
        public IActionResult Sua(khoaModel model)
        {
            if (string.IsNullOrWhiteSpace(model.TenKhoa))
            {
                ViewBag.Loi = "Nhập tên khoa!";
                return View("Sua", model);
            }

            db.CapNhat(model);
            return RedirectToAction("Index");
        }

        [HttpPost]
        public IActionResult Xoa(int id)
        {
            db.Xoa(id);
            return RedirectToAction("Index");
        }
    }
}