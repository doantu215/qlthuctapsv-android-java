using System;

namespace qlthuctapsv.Models.sinhvien.taikhoan;

public class taiKhoanSInhVienModel
{
    // Thông tin tài khoản
    public int MaTaiKhoanSinhVien { get; set; }
    public string TenDangNhap { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string MatKhau { get; set; } = string.Empty;

    // Thông tin sinh viên
    public string? HoTen { get; set; }
    public string? MaSinhVien { get; set; }
    public string? SDT { get; set; }
    public string? CCCD { get; set; }

    // Thông tin học tập
    public int? MaLop { get; set; }
    public int? MaKhoa { get; set; }
    public int? MaNganh { get; set; }

    // Thông tin cá nhân
    public string? AnhDaiDien { get; set; }
    public string? GioiTinh { get; set; }
    public DateTime? NgaySinh { get; set; }
    public string? MoTaBanThan { get; set; }

    // CV
    public string? CV { get; set; }

    // Địa chỉ
    public string? MaTinh { get; set; }
    public string? TenTinh { get; set; }
    public string? MaPhuongXa { get; set; }
    public string? TenPhuongXa { get; set; }
    public string? DiaChiChiTiet { get; set; }
    public string? DiaChi { get; set; }

    // Trạng thái tài khoản
    public bool TrangThai { get; set; } = true;

    // Thời gian
    public DateTime NgayTao { get; set; }
    public DateTime? NgayCapNhat { get; set; }
}