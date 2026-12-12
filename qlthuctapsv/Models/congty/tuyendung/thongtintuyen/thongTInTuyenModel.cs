using System;

namespace qlthuctapsv.Models.congty.tuyendung.thongtintuyen
{
    public class thongTInTuyenModel
    {
        public int MaTinTuyenDung { get; set; }
        public int MaTaiKhoanCongTy { get; set; }
        public int MaDanhMucViTri { get; set; }

        public string TenCongTy { get; set; } = string.Empty;
        public string TenViTri { get; set; } = string.Empty;

        public string TieuDe { get; set; } = string.Empty;
        public int SoLuong { get; set; } = 1;
        public string? MucLuong { get; set; }
        public string? DiaDiem { get; set; }
        public string? MoTaCongViec { get; set; }
        public string? YeuCau { get; set; }
        public string? QuyenLoi { get; set; }
        public DateTime? HanNopHoSo { get; set; }
        public bool TrangThai { get; set; } = true;
        public DateTime NgayDang { get; set; }
    }
}