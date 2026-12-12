namespace qlthuctapsv.Models.congty.tuyendung.danhmucvitri
{
    public class DanhMucViTriModel
    {
        public int MaDanhMucViTri { get; set; }

        public int MaTaiKhoanCongTy { get; set; }

        public string TenViTri { get; set; } = string.Empty;

        public string? MoTa { get; set; }

        public bool TrangThai { get; set; }

        public DateTime NgayTao { get; set; }
    }
}