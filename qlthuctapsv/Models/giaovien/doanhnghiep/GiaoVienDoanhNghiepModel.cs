using System;
using System.Collections.Generic;
using qlthuctapsv.Models.doanhnghiep;

namespace qlthuctapsv.Models.giaovien.doanhnghiep
{
    public class GiaoVienTinTuyenDungModel
    {
        public int MaTinTuyenDung { get; set; }
        public int MaTaiKhoanCongTy { get; set; }
        public int MaDanhMucViTri { get; set; }
        public string TenCongTy { get; set; } = string.Empty;
        public string? LogoCongTy { get; set; }
        public string TenViTri { get; set; } = string.Empty;
        public string TieuDe { get; set; } = string.Empty;
        public int SoLuong { get; set; } = 1;
        public string? MucLuong { get; set; }
        public string? DiaDiem { get; set; }
        public string? TenTinh { get; set; }
        public string? MoTaCongViec { get; set; }
        public string? YeuCau { get; set; }
        public string? QuyenLoi { get; set; }
        public DateTime? HanNopHoSo { get; set; }
        public bool TrangThai { get; set; } = true;
        public DateTime NgayDang { get; set; }
    }

    public class GiaoVienCongTyViewModel
    {
        public List<TaiKhoanCongTyModel> DanhSachCongTy { get; set; } = new List<TaiKhoanCongTyModel>();
        public List<string> DanhSachTinhThanhCongTy { get; set; } = new List<string>();
        public string? TuKhoaCongTy { get; set; }
        public string? TinhThanhCongTy { get; set; }
    }

    public class GiaoVienTuyenDungViewModel
    {
        public List<GiaoVienTinTuyenDungModel> DanhSachTuyenDung { get; set; } = new List<GiaoVienTinTuyenDungModel>();
        public List<string> DanhSachTinhThanhTuyenDung { get; set; } = new List<string>();
        public List<string> DanhSachViTri { get; set; } = new List<string>();
        public string? TuKhoaTuyenDung { get; set; }
        public string? ViTriTuyenDung { get; set; }
        public string? TinhThanhTuyenDung { get; set; }
    }

    public class GiaoVienDoanhNghiepViewModel
    {
        public List<TaiKhoanCongTyModel> DanhSachCongTy { get; set; } = new List<TaiKhoanCongTyModel>();
        public List<GiaoVienTinTuyenDungModel> DanhSachTuyenDung { get; set; } = new List<GiaoVienTinTuyenDungModel>();
        public List<string> DanhSachTinhThanhCongTy { get; set; } = new List<string>();
        public List<string> DanhSachTinhThanhTuyenDung { get; set; } = new List<string>();
        public List<string> DanhSachViTri { get; set; } = new List<string>();

        public string? TuKhoaCongTy { get; set; }
        public string? TinhThanhCongTy { get; set; }

        public string? TuKhoaTuyenDung { get; set; }
        public string? ViTriTuyenDung { get; set; }
        public string? TinhThanhTuyenDung { get; set; }
    }
}
