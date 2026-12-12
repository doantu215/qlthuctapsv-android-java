using Microsoft.AspNetCore.Mvc;

namespace qlthuctapsv.Controllers.giaovien
{
    public class trangChuGiaoVienController : Controller
    {
        public IActionResult Index()
        {
            return View("trangChuGiaoVien");
        }
    }
}