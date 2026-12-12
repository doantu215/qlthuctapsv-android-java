namespace qlthuctapsv.Models.congty.nhiemvu
{
    // ====== NHIỆM VỤ CHÍNH ======
    public class NhiemVuModel
    {
        public int MaNhiemVu { get; set; }
        public int MaTaiKhoanCongTy { get; set; }
        public int MaNhanVienThucTap { get; set; }
        public string TieuDe { get; set; } = "";
        public string? MoTa { get; set; }
        public int MucDoUuTien { get; set; }
        public DateTime NgayGiao { get; set; }
        public DateTime HanHoanThanh { get; set; }
        public int TrangThai { get; set; }
        public bool DaLuuTru { get; set; }
        public string? LyDoLuuTru { get; set; }
        public DateTime? NgayLuuTru { get; set; }

        // Từ view
        public int MaTaiKhoanSinhVien { get; set; }
        public string? MaSinhVien { get; set; }
        public string? TenNhanVien { get; set; }
        public string? SDT { get; set; }
        public string? CCCD { get; set; }
        public int MaDanhMucViTri { get; set; }
        public string? TenViTri { get; set; }
        public string? TenCongTy { get; set; }
        public int TongChiTiet { get; set; }
        public int SoChiTietHoanThanh { get; set; }
        public int SoChiTietChoDuyet { get; set; }
        public int SoChiTietCanSua { get; set; }
        public decimal TienDo { get; set; }

        public int? MaKhoa { get; set; }
        public string? TenKhoa { get; set; }
        public int? MaLop { get; set; }
        public string? TenLop { get; set; }
        public int? MaNganh { get; set; }
        public string? TenNganh { get; set; }
    }

    // ====== CHI TIẾT NHIỆM VỤ (subtask) ======
    public class ChiTietNhiemVuModel
    {
        public int MaChiTiet { get; set; }
        public int MaNhiemVu { get; set; }
        public string TenCongViec { get; set; } = "";
        public string? MoTa { get; set; }
        public int ThuTu { get; set; }
        public int TrangThai { get; set; }
        public DateTime? NgayBatDauDuKien { get; set; }
        public DateTime? NgayKetThucDuKien { get; set; }
        public DateTime? NgayBatDau { get; set; }
        public DateTime? NgayHoanThanh { get; set; }
        public bool DaLuuTru { get; set; }
        public string? LyDoLuuTru { get; set; }
        public DateTime? NgayLuuTru { get; set; }
        public DateTime NgayTao { get; set; }
        public DateTime? NgayCapNhat { get; set; }

        // Từ view vw_chitietnhiemvugiaovien
        public int MaTaiKhoanCongTy { get; set; }
        public int MaTaiKhoanSinhVien { get; set; }
        public string? MaSinhVien { get; set; }
        public string? TenNhanVien { get; set; }
        public string? TenViTri { get; set; }
        public int SoLanNop { get; set; }
        public DateTime? LanNopGanNhat { get; set; }
    }

    // ====== BÁO CÁO CHI TIẾT NHIỆM VỤ ======
    public class BaoCaoModel
    {
        public int MaBaoCao { get; set; }
        public int MaChiTiet { get; set; }
        public int LanGui { get; set; } = 1;
        public string NoiDungBaoCao { get; set; } = "";
        public DateTime NgayGui { get; set; }
        public int TrangThai { get; set; }  // 2 = chờ duyệt, 3 = duyệt, 4 = cần sửa
        public DateTime? NgayDanhGia { get; set; }

        // From vw_baocaonhiemvudaydu
        public int MaNhiemVu { get; set; }
        public string? TenCongViec { get; set; }
        public int TrangThaiChiTiet { get; set; }
        public int MaTaiKhoanCongTy { get; set; }
        public int MaNhanVienThucTap { get; set; }
        public string? TenNhiemVu { get; set; }

        public int? MaPhanHoi { get; set; }
        public string? NoiDungPhanHoi { get; set; }
        public int? KetQuaDanhGia { get; set; }
        public DateTime? NgayPhanHoi { get; set; }
        public int SoTepDinhKem { get; set; }

        public List<TepBaoCaoModel> TepDinhKem { get; set; } = new();
    }

    // ====== TỆP ĐÍNH KÈM BÁO CÁO ======
    public class TepBaoCaoModel
    {
        public int MaTep { get; set; }
        public int MaBaoCao { get; set; }
        public string LoaiTep { get; set; } = "ANH";  // FILE | ANH | LINK
        public string? TenTep { get; set; }
        public string DuongDan { get; set; } = "";
        public string? LoaiMime { get; set; }
        public long? KichThuoc { get; set; }
        public DateTime NgayThem { get; set; }
    }

    // ====== PHẢN HỒI BÁO CÁO ======
    public class PhanHoiModel
    {
        public int MaPhanHoi { get; set; }
        public int MaBaoCao { get; set; }
        public int MaTaiKhoanCongTy { get; set; }
        public string NoiDungPhanHoi { get; set; } = "";
        public int TrangThai { get; set; }  // 3 = duyệt, 4 = cần sửa
        public DateTime NgayPhanHoi { get; set; }
    }

    // ====== DTO CHO COMBOBOX ======
    public class ViTriChonModel
    {
        public int MaDanhMucViTri { get; set; }
        public string TenViTri { get; set; } = "";
    }

    public class NhanVienChonModel
    {
        public int MaNhanVienThucTap { get; set; }
        public string HoTen { get; set; } = "";
        public string? MaSinhVien { get; set; }
        public string? SDT { get; set; }
    }

    // ====== DTO THÊM NHIỆM VỤ + CON ======
    public class ChiTietInput
    {
        public string TenCongViec { get; set; } = "";
        public string? MoTa { get; set; }
        public int ThuTu { get; set; } = 1;
    }

    public class ThemNhiemVuRequest
    {
        public string TieuDe { get; set; } = "";
        public string? MoTa { get; set; }
        public int MaNhanVienThucTap { get; set; }
        public int MucDoUuTien { get; set; }
        public DateTime HanHoanThanh { get; set; }
        public List<ChiTietInput>? ChiTiet { get; set; }
    }

    public class GuiBaoCaoRequest
    {
        public int MaChiTiet { get; set; }
        public string NoiDungBaoCao { get; set; } = "";
        public List<string>? DanhSachAnhBase64 { get; set; }   // ảnh upload dạng base64 hoặc
        public List<IFormFile>? DanhSachFile { get; set; }     // hoặc file thực
    }

    public class PhanHoiRequest
    {
        public int MaBaoCao { get; set; }
        public string NoiDungPhanHoi { get; set; } = "";
        public int TrangThai { get; set; }   // 3 = duyệt, 4 = cần sửa
    }
}