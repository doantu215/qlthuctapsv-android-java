
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using MySqlConnector;
using qlthuctapsv.Models.giaovien.thongtintruong.lop;
using qlthuctapsv.Models.giaovien.thongtintruong.khoa;
using qlthuctapsv.Models.giaovien.thongtintruong.nganh;

namespace qlthuctapsv.Controllers.giaovien.thongtintruong.lop
{
    public class lopController : Controller
    {
        private readonly lopDBHandle db;
        private readonly khoaDBHandle dbKhoa;
        private readonly nganhDBHandle dbNganh;

        public lopController(IConfiguration configuration)
        {
            db = new lopDBHandle(configuration);
            dbKhoa = new khoaDBHandle(configuration);
            dbNganh = new nganhDBHandle(configuration);
        }

        private void NapCombobox()
        {
            ViewBag.DanhSachKhoa = dbKhoa.GetAll();
            ViewBag.DanhSachNganh = dbNganh.GetAll();
        }

        public IActionResult Index()
        {
            NapCombobox();

            var danhSach = db.GetAll();

            return View("lop", danhSach);
        }

        [HttpPost]
        public IActionResult Them(lopModel model)
        {
            if (string.IsNullOrWhiteSpace(model.TenLop))
            {
                TempData["ThongBao"] = "Nhập tên lớp!";
                return RedirectToAction("Index");
            }

            if (model.MaKhoa <= 0 || model.MaNganh <= 0)
            {
                TempData["ThongBao"] =
                    "Vui lòng chọn Khoa và Ngành!";
                return RedirectToAction("Index");
            }

            try
            {
                bool ketQua = db.Them(model);

                TempData["ThongBao"] = ketQua
                    ? "Thêm lớp thành công!"
                    : "Thêm lớp thất bại!";
            }
            catch (MySqlException)
            {
                TempData["ThongBao"] =
                    "Không thể thêm lớp. Kiểm tra Khoa và Ngành!";
            }

            return RedirectToAction("Index");
        }

        [HttpPost]
        public IActionResult Sua(lopModel model)
        {
            if (string.IsNullOrWhiteSpace(model.TenLop))
            {
                TempData["ThongBao"] = "Nhập tên lớp!";
                return RedirectToAction("Index");
            }

            if (model.MaKhoa <= 0 || model.MaNganh <= 0)
            {
                TempData["ThongBao"] =
                    "Vui lòng chọn Khoa và Ngành!";
                return RedirectToAction("Index");
            }

            try
            {
                bool ketQua = db.CapNhat(model);

                TempData["ThongBao"] = ketQua
                    ? "Cập nhật lớp thành công!"
                    : "Cập nhật lớp thất bại!";
            }
            catch (MySqlException)
            {
                TempData["ThongBao"] =
                    "Không thể cập nhật lớp. Kiểm tra Khoa và Ngành!";
            }

            return RedirectToAction("Index");
        }

        [HttpPost]
        public IActionResult Xoa(int id)
        {
            try
            {
                bool ketQua = db.Xoa(id);

                TempData["ThongBao"] = ketQua
                    ? "Xóa lớp thành công!"
                    : "Không tìm thấy lớp cần xóa!";
            }
            catch (MySqlException)
            {
                TempData["ThongBao"] =
                    "Không thể xóa lớp vì dữ liệu đang được sử dụng!";
            }

            return RedirectToAction("Index");
        }
    }
}
