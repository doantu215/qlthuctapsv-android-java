using Microsoft.AspNetCore.Mvc;

namespace qlthuctapsv.Controllers.congty
{
    public class trangChuCongTy : Controller
    {
        public IActionResult Index()
        {
            // Trả về đúng file giao diện
            return View("trangChuCongTy"); 
        }
    }
}