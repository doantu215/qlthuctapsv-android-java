using System;
using System.Collections.Generic;
using Microsoft.AspNetCore.Http;

namespace qlthuctapsv.Models.chat
{
    public class CuocTroChuyenModel
    {
        public int MaCuocTroChuyen { get; set; }
        public int LoaiCuocTroChuyen { get; set; }
        public int MaTaiKhoanSinhVien { get; set; }
        public int? MaTaiKhoanCongTy { get; set; }
        public int? MaTaiKhoanGiaoVien { get; set; }
        public int TrangThaiPhanHoi { get; set; }
        public string? TinNhanCuoi { get; set; }
        public string? LoaiTinNhanCuoi { get; set; }
        public string NguoiGuiCuoi { get; set; } = "sinh_vien";
        public DateTime ThoiGianTinNhanCuoi { get; set; }
        public int SoTinChuaDocSinhVien { get; set; }
        public int SoTinChuaDocDoiTac { get; set; }
        public DateTime NgayTao { get; set; }
        public DateTime? NgayCapNhat { get; set; }

        public string? HoTenSinhVien { get; set; }
        public string? TenDangNhapSinhVien { get; set; }
        public string? MaSinhVien { get; set; }
        public string? AnhSinhVien { get; set; }
        public string? EmailSinhVien { get; set; }
        public string? SDTSinhVien { get; set; }
        public string? TenLop { get; set; }
        public string? TenKhoa { get; set; }
        public string? TenNganh { get; set; }

        public string? TenCongTy { get; set; }
        public string? TenDangNhapCongTy { get; set; }
        public string? LogoCongTy { get; set; }

        public string? TenDangNhapGiaoVien { get; set; }
    }

    public class TinNhanModel
    {
        public int MaTinNhan { get; set; }
        public int MaCuocTroChuyen { get; set; }
        public string NguoiGui { get; set; } = "";
        public int MaNguoiGui { get; set; }
        public string LoaiTinNhan { get; set; } = "text";
        public string? NoiDung { get; set; }
        public string? FileUrl { get; set; }
        public string? FileName { get; set; }
        public long? FileSize { get; set; }
        public int? ThoiLuongAudio { get; set; }
        public bool DaXem { get; set; }
        public DateTime NgayTao { get; set; }
    }

    public class GuiTinNhanRequest
    {
        public int MaCuocTroChuyen { get; set; }
        public int LoaiCuocTroChuyen { get; set; }
        public string? TenDangNhapSinhVien { get; set; }
        public int? MaTaiKhoanCongTy { get; set; }
        public int? MaTaiKhoanGiaoVien { get; set; }
        public string NguoiGui { get; set; } = "";
        public int MaNguoiGui { get; set; }
        public string LoaiTinNhan { get; set; } = "text";
        public string? NoiDung { get; set; }
        public int? ThoiLuongAudio { get; set; }
        public IFormFile? FileDinhKem { get; set; }
    }

    public class DoiTacChatModel
    {
        public int MaDoiTac { get; set; }
        public string TenDoiTac { get; set; } = "";
        public string? LogoOrAvatar { get; set; }
        public string? MoTa { get; set; }
        public int MaCuocTroChuyen { get; set; }
        public int TrangThaiPhanHoi { get; set; }
        public string? TinNhanCuoi { get; set; }
        public string? LoaiTinNhanCuoi { get; set; }
        public DateTime? ThoiGianTinNhanCuoi { get; set; }
        public int SoTinChuaDoc { get; set; }
    }
}
