using System;

namespace qlthuctapsv.Models.giaovien.xacthuc
{
    public class XacThucSinhVienModel
    {
        public int MaTaiKhoanSinhVien { get; set; }
        public string TenDangNhap { get; set; } = "";
        public string Email { get; set; } = "";
        public string? HoTen { get; set; }
        public string? MaSinhVien { get; set; }
        public string? SDT { get; set; }
        public string? CCCD { get; set; }
        public string? GioiTinh { get; set; }
        public DateTime? NgaySinh { get; set; }
        public string? AnhDaiDien { get; set; }
        public string? DiaChi { get; set; }
        public int TrangThai { get; set; }

        public int? MaKhoa { get; set; }
        public string TenKhoa { get; set; } = "";
        public int? MaNganh { get; set; }
        public string TenNganh { get; set; } = "";
        public int? MaLop { get; set; }
        public string TenLop { get; set; } = "";

        public int TrangThaiXacThuc { get; set; }
        public string? AnhXacThuc { get; set; }
        public string? GhiChuXacThuc { get; set; }
        public DateTime? NgayGuiXacThuc { get; set; }
        public DateTime? NgayXacThuc { get; set; }
        public int? MaTaiKhoanGiaoVienXacThuc { get; set; }
        public string? TenGiaoVienXacThuc { get; set; }
    }

    public class XuLyXacThucRequest
    {
        public int MaTaiKhoanSinhVien { get; set; }
        public int TrangThai { get; set; }
        public string? GhiChu { get; set; }
    }

    public class KhoaItem
    {
        public int MaKhoa { get; set; }
        public string TenKhoa { get; set; } = "";
    }

    public class NganhItem
    {
        public int MaNganh { get; set; }
        public string TenNganh { get; set; } = "";
    }

    public class LopItem
    {
        public int MaLop { get; set; }
        public string TenLop { get; set; } = "";
        public int MaKhoa { get; set; }
        public int MaNganh { get; set; }
    }
}