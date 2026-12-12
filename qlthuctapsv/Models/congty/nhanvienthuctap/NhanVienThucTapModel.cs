using System;

namespace qlthuctapsv.Models.congty.nhanvienthuctap
{
    public class NhanVienThucTapModel
    {
        // ==========================================
        // 1. THÔNG TIN NHÂN VIÊN THỰC TẬP
        // ==========================================
        public int MaNhanVienThucTap { get; set; }
        public int MaNopHoSo { get; set; }
        public DateTime NgayTiepNhan { get; set; }
        public DateTime? NgayBatDau { get; set; }
        public DateTime? NgayKetThuc { get; set; }
        public string? NguoiHuongDan { get; set; }
        public string? SDTNguoiHuongDan { get; set; }
        public string? EmailNguoiHuongDan { get; set; }
        public string? PhongBan { get; set; }
        public string? ChucVuThucTap { get; set; }
        public int TrangThaiThucTap { get; set; } = 1; // 1: Đang thực tập, 2: Nghỉ phép, 3: Kết thúc
        public string? GhiChu { get; set; }
        public DateTime NgayTao { get; set; }
        public DateTime? NgayCapNhat { get; set; }

        // ==========================================
        // 2. THÔNG TIN SINH VIÊN
        // ==========================================
        public int MaTaiKhoanSinhVien { get; set; }
        public string? TenDangNhap { get; set; }
        public string? HoTen { get; set; }
        public string? MaSinhVien { get; set; }
        public string? Email { get; set; }
        public string? SDT { get; set; }
        public string? CCCD { get; set; }

        public int? MaLop { get; set; }
        public int? MaKhoa { get; set; }
        public int? MaNganh { get; set; }

        public string? TenKhoa { get; set; }
        public string? TenLop { get; set; }
        public string? TenNganh { get; set; }

        public string? AnhDaiDien { get; set; }
        public string? GioiTinh { get; set; }
        public DateTime? NgaySinh { get; set; }
        public string? MoTaBanThan { get; set; }
        public string? CV { get; set; }

        public string? MaTinh { get; set; }
        public string? TenTinh { get; set; }
        public string? MaPhuongXa { get; set; }
        public string? TenPhuongXa { get; set; }
        public string? DiaChiChiTiet { get; set; }
        public string? DiaChi { get; set; }

        public bool TrangThaiTaiKhoan { get; set; }
        public DateTime NgayTaoTaiKhoan { get; set; }
        public DateTime? NgayCapNhatTaiKhoan { get; set; }

        // ==========================================
        // 3. THÔNG TIN HỒ SƠ & TIN TUYỂN DỤNG
        // ==========================================
        public int MaTinTuyenDung { get; set; }
        public int TrangThaiHoSo { get; set; }
        public DateTime NgayNop { get; set; }
        public DateTime? NgayXuLy { get; set; }

        public string? TieuDe { get; set; }
        public int MaDanhMucViTri { get; set; }
        public string? TenViTri { get; set; }

        // ==========================================
        // 4. THÔNG TIN CÔNG TY (Bổ sung cho App Android)
        // ==========================================
        public int MaTaiKhoanCongTy { get; set; }
        public string? TenCongTy { get; set; }
        public string? LogoCongTy { get; set; }
        public string? DiaChiCongTy { get; set; }
        public string? SDTCongTy { get; set; }
        public string? EmailCongTy { get; set; }
    }
}