using System;
using Microsoft.AspNetCore.Http; // Thêm thư viện này để dùng IFormFile

namespace qlthuctapsv.Models.doanhnghiep
{
    public class TaiKhoanCongTyModel
    {
        public int MaTaiKhoanCongTy { get; set; }

        // Đăng nhập
        public string TenDangNhap { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string MatKhau { get; set; } = string.Empty;
        public string? NhapLaiMatKhau { get; set; }

        // Người đại diện
        public string? HoTenNguoiDaiDien { get; set; }
        public string? Sdt { get; set; }

        // Doanh nghiệp
        public string TenCongTy { get; set; } = string.Empty;
        public string? MaSoThue { get; set; }

        // Địa chỉ
        public string? MaTinh { get; set; }
        public string? TenTinh { get; set; }
        public string? MaPhuongXa { get; set; }
        public string? TenPhuongXa { get; set; }
        public string? DiaChiChiTiet { get; set; }
        public string? DiaChi { get; set; }

        // Thông tin bổ sung
        public string? LinhVucHoatDong { get; set; }
        public string? Website { get; set; }
        public string? MoTa { get; set; }
        public string? Logo { get; set; }

        // Dùng để nhận file ảnh upload từ Form (Không lưu vào Database)
        public IFormFile? LogoFile { get; set; }

        // Hệ thống
        public DateTime NgayTao { get; set; }
        public DateTime? NgayCapNhat { get; set; }
    }
}