using System;
using System.Collections.Generic;

namespace qlthuctapsv.Models.sinhvien.nhatky
{
    public class NhatKySinhVienModel
    {
        public int MaNhatKy { get; set; }
        public int MaTaiKhoanSinhVien { get; set; }
        public string? TenDangNhapSinhVien { get; set; }
        public string? HoTenSinhVien { get; set; }
        public string? MaSinhVien { get; set; }
        public string? EmailSinhVien { get; set; }
        public string? SDTSinhVien { get; set; }
        public int? MaKhoa { get; set; }
        public string? TenKhoa { get; set; }
        public int? MaLop { get; set; }
        public string? TenLop { get; set; }
        public int? MaNhanVienThucTap { get; set; }
        public int? MaTaiKhoanCongTy { get; set; }
        public string? TenCongTy { get; set; }
        public string? ChucVuThucTap { get; set; }
        public string? NguoiHuongDan { get; set; }
        public int? MaDanhMucNhatKy { get; set; }
        public string? TenDanhMuc { get; set; }
        public int LoaiNhatKy { get; set; }
        public string? TenLoaiNhatKy { get; set; }
        public int? MaNhiemVu { get; set; }
        public string? TenNhiemVu { get; set; }
        public DateTime? HanHoanThanhNhiemVu { get; set; }
        public int? MaChiTiet { get; set; }
        public string? TenCongViecCon { get; set; }
        public DateTime? HanKetThucCongViecCon { get; set; }
        public string TieuDe { get; set; } = string.Empty;
        public string NoiDung { get; set; } = string.Empty;
        public string? KetQuaDatDuoc { get; set; }
        public string? KhoKhanGiaiPhap { get; set; }
        public DateTime NgayThucHien { get; set; }
        public TimeSpan? GioBatDau { get; set; }
        public TimeSpan? GioKetThuc { get; set; }
        public decimal? SoGioLamViec { get; set; }
        public string? DiaDiemLamViec { get; set; }
        public int TrangThai { get; set; }
        public string? TenTrangThai { get; set; }
        public decimal? DiemCongTy { get; set; }
        public int TrangThaiDuyetCongTy { get; set; }
        public string? TenTrangThaiDuyetCongTy { get; set; }
        public string? NhanXetCongTy { get; set; }
        public DateTime? NgayCongTyDanhGia { get; set; }
        public int? MaTaiKhoanGiaoVien { get; set; }
        public string? TenGiaoVienDanhGia { get; set; }
        public decimal? DiemGiaoVien { get; set; }
        public int TrangThaiDuyetGiaoVien { get; set; }
        public string? TenTrangThaiDuyetGiaoVien { get; set; }
        public string? NhanXetGiaoVien { get; set; }
        public DateTime? NgayGiaoVienDanhGia { get; set; }
        public DateTime NgayTao { get; set; }
        public DateTime? NgayCapNhat { get; set; }
        public int SoTepDinhKem { get; set; }
        public List<TepNhatKyModel> DanhSachTep { get; set; } = new List<TepNhatKyModel>();
    }

    public class DanhMucViTriChonModel
    {
        public int MaDanhMucViTri { get; set; }
        public string TenViTri { get; set; } = string.Empty;
    }

    public class DanhMucNhatKyModel
    {
        public int MaDanhMucNhatKy { get; set; }
        public string TenDanhMuc { get; set; } = string.Empty;
        public string? MoTa { get; set; }
        public int LoaiDanhMuc { get; set; }
        public int TrangThai { get; set; }
    }

    public class NhiemVuChonModel
    {
        public int MaNhiemVu { get; set; }
        public string TenNhiemVu { get; set; } = string.Empty;
        public DateTime? HanHoanThanh { get; set; }
        public int? MaTaiKhoanCongTy { get; set; }
        public int? MaNhanVienThucTap { get; set; }
        public string? TenCongTy { get; set; }
    }

    public class ChiTietNhiemVuChonModel
    {
        public int MaChiTiet { get; set; }
        public int MaNhiemVu { get; set; }
        public string TenCongViec { get; set; } = string.Empty;
        public DateTime? NgayKetThucDuKien { get; set; }
        public int TrangThai { get; set; }
    }

    public class TepNhatKyModel
    {
        public int MaTep { get; set; }
        public int MaNhatKy { get; set; }
        public string LoaiTep { get; set; } = "ANH";
        public string? TenTep { get; set; }
        public string DuongDan { get; set; } = string.Empty;
        public string? LoaiMime { get; set; }
        public long? KichThuoc { get; set; }
    }

    public class TaoNhatKyRequest
    {
        public string TenDangNhap { get; set; } = string.Empty;
        public int LoaiNhatKy { get; set; } = 1;
        public int? MaNhiemVu { get; set; }
        public int? MaChiTiet { get; set; }
        public int? MaDanhMucNhatKy { get; set; }
        public string TieuDe { get; set; } = string.Empty;
        public string NoiDung { get; set; } = string.Empty;
        public string? KetQuaDatDuoc { get; set; }
        public string? KhoKhanGiaiPhap { get; set; }
        public string NgayThucHien { get; set; } = string.Empty;
        public string? GioBatDau { get; set; }
        public string? GioKetThuc { get; set; }
        public decimal? SoGioLamViec { get; set; }
        public string? DiaDiemLamViec { get; set; }
        public int TrangThai { get; set; } = 1;
    }
}
