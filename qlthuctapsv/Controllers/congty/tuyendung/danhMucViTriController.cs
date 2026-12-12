
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using qlthuctapsv.Models.congty.tuyendung.danhmucvitri;

namespace qlthuctapsv.Controllers.congty.tuyendung.danhmucvitri
{
    public class danhMucViTriController : Controller
    {
        private readonly DanhMucViTriDBHandle db;

        public danhMucViTriController(IConfiguration configuration)
        {
            db = new DanhMucViTriDBHandle(configuration);
        }

        // ============ LẤY MÃ TÀI KHOẢN CÔNG TY ============
        private int? LayMaTaiKhoanCongTy()
        {
            return HttpContext.Session.GetInt32("MaTaiKhoanCongTy");
        }

        // ============ DANH SÁCH VỊ TRÍ ============
        [HttpGet]
        public IActionResult Index()
        {
            int? maTaiKhoanCongTy = LayMaTaiKhoanCongTy();

            if (maTaiKhoanCongTy == null)
            {
                return Unauthorized();
            }

            var danhSachViTri = db.GetAll(maTaiKhoanCongTy.Value);

            return View("danhMucViTri", danhSachViTri);
        }

        // ============ THÊM VỊ TRÍ ============
        [HttpPost]
        public IActionResult Them(DanhMucViTriModel model)
        {
            int? maTaiKhoanCongTy = LayMaTaiKhoanCongTy();

            if (maTaiKhoanCongTy == null)
            {
                return Unauthorized();
            }

            if (string.IsNullOrWhiteSpace(model.TenViTri))
            {
                return RedirectToAction("Index");
            }

            model.TenViTri = model.TenViTri.Trim();

            if (db.KiemTraTenViTriTonTai(
                model.TenViTri,
                maTaiKhoanCongTy.Value))
            {
                return RedirectToAction("Index");
            }

            db.Them(model, maTaiKhoanCongTy.Value);

            return RedirectToAction("Index");
        }

        // ============ CẬP NHẬT VỊ TRÍ ============
        [HttpPost]
        public IActionResult CapNhat(DanhMucViTriModel model)
        {
            int? maTaiKhoanCongTy = LayMaTaiKhoanCongTy();

            if (maTaiKhoanCongTy == null)
            {
                return Unauthorized();
            }

            if (string.IsNullOrWhiteSpace(model.TenViTri))
            {
                return RedirectToAction("Index");
            }

            var viTriHienTai = db.GetById(
                model.MaDanhMucViTri,
                maTaiKhoanCongTy.Value);

            if (viTriHienTai == null)
            {
                return RedirectToAction("Index");
            }

            model.TenViTri = model.TenViTri.Trim();

            if (db.KiemTraTenViTriTonTai(
                model.TenViTri,
                model.MaDanhMucViTri,
                maTaiKhoanCongTy.Value))
            {
                return RedirectToAction("Index");
            }

            db.CapNhat(model, maTaiKhoanCongTy.Value);

            return RedirectToAction("Index");
        }

        // ============ XÓA VỊ TRÍ ============
        [HttpPost]
        public IActionResult Xoa(int maDanhMucViTri)
        {
            int? maTaiKhoanCongTy = LayMaTaiKhoanCongTy();

            if (maTaiKhoanCongTy == null)
            {
                return Unauthorized();
            }

            var viTri = db.GetById(
                maDanhMucViTri,
                maTaiKhoanCongTy.Value);

            if (viTri == null)
            {
                return RedirectToAction("Index");
            }

            db.Xoa(
                maDanhMucViTri,
                maTaiKhoanCongTy.Value);

            return RedirectToAction("Index");
        }

        // ============ CHI TIẾT VỊ TRÍ ============
        [HttpGet]
        public IActionResult ChiTiet(int id)
        {
            int? maTaiKhoanCongTy = LayMaTaiKhoanCongTy();

            if (maTaiKhoanCongTy == null)
            {
                return Unauthorized();
            }

            var viTri = db.GetById(
                id,
                maTaiKhoanCongTy.Value);

            if (viTri == null)
            {
                return RedirectToAction("Index");
            }

            return View("chiTietDanhMucViTri", viTri);
        }

        // ============ CẬP NHẬT TRẠNG THÁI ============
        [HttpPost]
        public IActionResult CapNhatTrangThai(
            int maDanhMucViTri,
            bool trangThai)
        {
            int? maTaiKhoanCongTy = LayMaTaiKhoanCongTy();

            if (maTaiKhoanCongTy == null)
            {
                return Unauthorized();
            }

            var viTri = db.GetById(
                maDanhMucViTri,
                maTaiKhoanCongTy.Value);

            if (viTri == null)
            {
                return RedirectToAction("Index");
            }

            db.CapNhatTrangThai(
                maDanhMucViTri,
                trangThai,
                maTaiKhoanCongTy.Value);

            return RedirectToAction("Index");
        }
    }
}
