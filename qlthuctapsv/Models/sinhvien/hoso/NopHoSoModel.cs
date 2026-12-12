using System;
using System.Collections.Generic;

namespace qlthuctapsv.Models.sinhvien.hoso
{
    public class NopHoSoModel
    {
        public int MaNopHoSo { get; set; }
        public int MaTinTuyenDung { get; set; }
        public int MaTaiKhoanSinhVien { get; set; }
        public string HoTen { get; set; } = "";
        public string? SoDienThoai { get; set; }
        public string Email { get; set; } = "";
        public string? GhiChuSinhVien { get; set; }
        public string? GhiChuCongTy { get; set; }
        public int TrangThai { get; set; } = 0;
        public DateTime? NgayHenPhongVan { get; set; }
        public DateTime NgayNop { get; set; }
        public DateTime? NgayXuLy { get; set; }
        public string? TieuDe { get; set; }
        public string? TenCongTy { get; set; }
        public string? TenViTri { get; set; }
        public List<TepDinhKemHoSoModel> TepDinhKem { get; set; } = new();

        public string TenTrangThai => TrangThai switch
        {
            0 => "Chờ xác nhận",
            1 => "Tiếp nhận",
            2 => "Hẹn phỏng vấn",
            3 => "Từ chối",
            4 => "Tiếp nhận thực tập",
            _ => "Không xác định"
        };
    }

    public class TepDinhKemHoSoModel
    {
        public int MaTep { get; set; }
        public int MaNopHoSo { get; set; }
        public string LoaiTep { get; set; } = "";
        public string? TenTep { get; set; }
        public string DuongDan { get; set; } = "";
        public string? LoaiMime { get; set; }
        public long? KichThuoc { get; set; }
        public DateTime NgayThem { get; set; }
    }
}