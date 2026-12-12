using System;

namespace qlthuctapsv.Models.congty.danhgia
{
    public class DanhGiaThucTapModel
    {
        public int MaDanhGia { get; set; }
        public int MaNhanVienThucTap { get; set; }
        public int MaTaiKhoanCongTy { get; set; }
        public string TenCongTy { get; set; } = "";
        public string? DiaChiCongTy { get; set; }
        public string? SDTCongTy { get; set; }
        public string? EmailCongTy { get; set; }

        public int MaTaiKhoanSinhVien { get; set; }
        public string TenDangNhapSinhVien { get; set; } = "";
        public string MaSinhVien { get; set; } = "";
        public string HoTenSinhVien { get; set; } = "";
        public string? SDTSinhVien { get; set; }
        public string? EmailSinhVien { get; set; }
        public string? CCCDSinhVien { get; set; }
        public string? GioiTinh { get; set; }
        public DateTime? NgaySinh { get; set; }

        public int? MaKhoa { get; set; }
        public string TenKhoa { get; set; } = "";
        public int? MaLop { get; set; }
        public string TenLop { get; set; } = "";
        public int? MaNganh { get; set; }
        public string TenNganh { get; set; } = "";

        public string? DiaChiChiTietSinhVien { get; set; }
        public string DiaChiSinhVien { get; set; } = "";

        public int? MaDanhMucViTri { get; set; }
        public string TenViTri { get; set; } = "";
        public string? TieuDeTuyenDung { get; set; }

        public string? NguoiHuongDan { get; set; }
        public string? SDTNguoiHuongDan { get; set; }
        public string? EmailNguoiHuongDan { get; set; }
        public string? PhongBan { get; set; }
        public string? ChucVuThucTap { get; set; }

        public DateTime? NgayBatDau { get; set; }
        public DateTime? NgayKetThuc { get; set; }
        public DateTime NgayTiepNhan { get; set; }
        public int TrangThaiThucTap { get; set; }

        public decimal? DiemCongTy { get; set; }
        public string? NhanXetCongTy { get; set; }
        public string? NguoiDanhGiaCongTy { get; set; }
        public int TrangThaiDuyetCongTy { get; set; }
        public DateTime? NgayCongTyDanhGia { get; set; }

        public int? MaTaiKhoanGiaoVien { get; set; }
        public string? TenGiaoVien { get; set; }
        public decimal? DiemGiaoVien { get; set; }
        public string? NhanXetGiaoVien { get; set; }
        public int TrangThaiDuyetGiaoVien { get; set; }
        public DateTime? NgayGiaoVienDanhGia { get; set; }

        public int TrangThai { get; set; }
        public string TenTrangThai { get; set; } = "";
        public DateTime NgayTao { get; set; }
        public DateTime? NgayCapNhat { get; set; }
    }

    public class NhanVienKetThucChonModel
    {
        public int MaNhanVienThucTap { get; set; }
        public int MaTaiKhoanSinhVien { get; set; }
        public string MaSinhVien { get; set; } = "";
        public string HoTen { get; set; } = "";
        public string TenLop { get; set; } = "";
        public string TenViTri { get; set; } = "";
        public int? MaDanhMucViTri { get; set; }
        public int TrangThaiThucTap { get; set; }
        public bool DaDanhGia { get; set; }
    }

    public class ThongTinSinhVienDanhGiaModel
    {
        public int MaNhanVienThucTap { get; set; }
        public int MaTaiKhoanSinhVien { get; set; }
        public string TenDangNhap { get; set; } = "";
        public string MaSinhVien { get; set; } = "";
        public string HoTen { get; set; } = "";
        public string? SDT { get; set; }
        public string? Email { get; set; }
        public string? CCCD { get; set; }
        public string? GioiTinh { get; set; }
        public DateTime? NgaySinh { get; set; }
        public string TenKhoa { get; set; } = "";
        public string TenLop { get; set; } = "";
        public string TenNganh { get; set; } = "";
        public string? DiaChiChiTiet { get; set; }
        public string? DiaChi { get; set; }
        public int? MaDanhMucViTri { get; set; }
        public string TenViTri { get; set; } = "";
        public string? TieuDeTuyenDung { get; set; }
        public string? NguoiHuongDan { get; set; }
        public string? SDTNguoiHuongDan { get; set; }
        public string? EmailNguoiHuongDan { get; set; }
        public string? PhongBan { get; set; }
        public string? ChucVuThucTap { get; set; }
        public DateTime? NgayBatDau { get; set; }
        public DateTime? NgayKetThuc { get; set; }
        public DateTime NgayTiepNhan { get; set; }
        public int TrangThaiThucTap { get; set; }
    }
}
