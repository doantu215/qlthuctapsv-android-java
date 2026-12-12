using System;
using System.Collections.Generic;
using MySqlConnector;
using Microsoft.Extensions.Configuration;

namespace qlthuctapsv.Models.doanhnghiep;

public class TaiKhoanCongTyDBHandle
{
    private readonly string connectionString;

    public TaiKhoanCongTyDBHandle(IConfiguration configuration)
    {
        connectionString = configuration.GetConnectionString("KetNoiSQL")!;
    }

    private MySqlConnection Connection()
    {
        return new MySqlConnection(connectionString);
    }

    // ============ ĐĂNG NHẬP ============
    public TaiKhoanCongTyModel? DangNhap(string tenDangNhap, string matKhau)
    {
        using (MySqlConnection con = Connection())
        {
            MySqlCommand cmd = new MySqlCommand(
                "SELECT MaTaiKhoanCongTy, TenDangNhap, Email, MatKhau, " +
                "       HoTenNguoiDaiDien, SDT, TenCongTy, MaSoThue, " +
                "       MaTinh, TenTinh, MaPhuongXa, TenPhuongXa, DiaChiChiTiet, " +
                "       DiaChi, LinhVucHoatDong, Website, MoTa, Logo, " +
                "       NgayTao, NgayCapNhat " +
                "FROM TaiKhoanCongTy " +
                "WHERE (LOWER(TRIM(TenDangNhap)) = LOWER(TRIM(@TenDangNhap)) " +
                "       OR LOWER(TRIM(Email)) = LOWER(TRIM(@TenDangNhap))) " +
                "  AND MatKhau = @MatKhau", con);

            cmd.Parameters.AddWithValue("@TenDangNhap", tenDangNhap);
            cmd.Parameters.AddWithValue("@MatKhau", matKhau);

            con.Open();

            using (MySqlDataReader dr = cmd.ExecuteReader())
            {
                if (dr.Read())
                {
                    return MapToModel(dr);
                }
            }
        }
        return null;
    }

    // ============ KIỂM TRA TỒN TẠI ============
    public bool KiemTraTenDangNhapTonTai(string tenDangNhap)
    {
        using (MySqlConnection con = Connection())
        {
            MySqlCommand cmd = new MySqlCommand("SELECT COUNT(*) FROM TaiKhoanCongTy WHERE LOWER(TRIM(TenDangNhap)) = LOWER(TRIM(@TenDangNhap))", con);
            cmd.Parameters.AddWithValue("@TenDangNhap", tenDangNhap);
            con.Open();
            return (long)cmd.ExecuteScalar()! > 0;
        }
    }

    public bool KiemTraEmailTonTai(string email)
    {
        using (MySqlConnection conn = Connection())
        {
            conn.Open();
            string sql = "SELECT COUNT(*) FROM TaiKhoanCongTy WHERE LOWER(TRIM(Email)) = LOWER(TRIM(@Email))";
            using (MySqlCommand cmd = new MySqlCommand(sql, conn))
            {
                cmd.Parameters.AddWithValue("@Email", email);
                return Convert.ToInt32(cmd.ExecuteScalar()) > 0;
            }
        }
    }

    public bool KiemTraSdtTonTai(string sdt)
    {
        using (MySqlConnection conn = Connection())
        {
            conn.Open();
            string sql = "SELECT COUNT(*) FROM TaiKhoanCongTy WHERE LOWER(TRIM(SDT)) = LOWER(TRIM(@SDT))";
            using (MySqlCommand cmd = new MySqlCommand(sql, conn))
            {
                cmd.Parameters.AddWithValue("@SDT", sdt);
                return Convert.ToInt32(cmd.ExecuteScalar()) > 0;
            }
        }
    }

    public bool KiemTraMaSoThueTonTai(string maSoThue)
    {
        using (MySqlConnection conn = Connection())
        {
            conn.Open();
            string sql = "SELECT COUNT(*) FROM TaiKhoanCongTy WHERE LOWER(TRIM(MaSoThue)) = LOWER(TRIM(@MaSoThue))";
            using (MySqlCommand cmd = new MySqlCommand(sql, conn))
            {
                cmd.Parameters.AddWithValue("@MaSoThue", maSoThue);
                return Convert.ToInt32(cmd.ExecuteScalar()) > 0;
            }
        }
    }

    public bool KiemTraEmailTonTai(string email, int maHienTai)
    {
        using (MySqlConnection conn = Connection())
        {
            conn.Open();
            string sql = "SELECT COUNT(*) FROM TaiKhoanCongTy WHERE LOWER(TRIM(Email)) = LOWER(TRIM(@Email)) AND MaTaiKhoanCongTy != @Ma";
            using (MySqlCommand cmd = new MySqlCommand(sql, conn))
            {
                cmd.Parameters.AddWithValue("@Email", email);
                cmd.Parameters.AddWithValue("@Ma", maHienTai);
                return Convert.ToInt32(cmd.ExecuteScalar()) > 0;
            }
        }
    }

    public bool KiemTraSdtTonTai(string sdt, int maHienTai)
    {
        using (MySqlConnection conn = Connection())
        {
            conn.Open();
            string sql = "SELECT COUNT(*) FROM TaiKhoanCongTy WHERE LOWER(TRIM(SDT)) = LOWER(TRIM(@SDT)) AND MaTaiKhoanCongTy != @Ma";
            using (MySqlCommand cmd = new MySqlCommand(sql, conn))
            {
                cmd.Parameters.AddWithValue("@SDT", sdt);
                cmd.Parameters.AddWithValue("@Ma", maHienTai);
                return Convert.ToInt32(cmd.ExecuteScalar()) > 0;
            }
        }
    }

    public bool KiemTraMaSoThueTonTai(string maSoThue, int maHienTai)
    {
        using (MySqlConnection conn = Connection())
        {
            conn.Open();
            string sql = "SELECT COUNT(*) FROM TaiKhoanCongTy WHERE LOWER(TRIM(MaSoThue)) = LOWER(TRIM(@MaSoThue)) AND MaTaiKhoanCongTy != @Ma";
            using (MySqlCommand cmd = new MySqlCommand(sql, conn))
            {
                cmd.Parameters.AddWithValue("@MaSoThue", maSoThue);
                cmd.Parameters.AddWithValue("@Ma", maHienTai);
                return Convert.ToInt32(cmd.ExecuteScalar()) > 0;
            }
        }
    }

    // ============ ĐĂNG KÝ ============
    public bool DangKy(TaiKhoanCongTyModel model)
    {
        using (MySqlConnection con = Connection())
        {
            MySqlCommand cmd = new MySqlCommand(
                "INSERT INTO TaiKhoanCongTy " +
                "(TenDangNhap, Email, MatKhau, HoTenNguoiDaiDien, SDT, " +
                " TenCongTy, MaSoThue, MaTinh, TenTinh, MaPhuongXa, TenPhuongXa, DiaChiChiTiet, DiaChi, " +
                " LinhVucHoatDong, Website, MoTa) " +
                "VALUES (@TenDangNhap, @Email, @MatKhau, @HoTen, @SDT, " +
                "        @TenCongTy, @MaSoThue, @MaTinh, @TenTinh, @MaPhuongXa, @TenPhuongXa, @DiaChiChiTiet, @DiaChi, " +
                "        @LinhVuc, @Website, @MoTa)", con);

            cmd.Parameters.AddWithValue("@TenDangNhap", model.TenDangNhap);
            cmd.Parameters.AddWithValue("@Email", model.Email);
            cmd.Parameters.AddWithValue("@MatKhau", model.MatKhau);
            cmd.Parameters.AddWithValue("@HoTen", (object?)model.HoTenNguoiDaiDien ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@SDT", (object?)model.Sdt ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@TenCongTy", model.TenCongTy);
            cmd.Parameters.AddWithValue("@MaSoThue", (object?)model.MaSoThue ?? DBNull.Value);
            
            // Thêm các tham số địa chỉ mới
            cmd.Parameters.AddWithValue("@MaTinh", (object?)model.MaTinh ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@TenTinh", (object?)model.TenTinh ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@MaPhuongXa", (object?)model.MaPhuongXa ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@TenPhuongXa", (object?)model.TenPhuongXa ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@DiaChiChiTiet", (object?)model.DiaChiChiTiet ?? DBNull.Value);
            
            cmd.Parameters.AddWithValue("@DiaChi", (object?)model.DiaChi ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@LinhVuc", (object?)model.LinhVucHoatDong ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@Website", (object?)model.Website ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@MoTa", (object?)model.MoTa ?? DBNull.Value);

            con.Open();
            return cmd.ExecuteNonQuery() > 0;
        }
    }

    // ============ LẤY THEO ID ============
    public TaiKhoanCongTyModel? GetById(int id)
    {
        using (MySqlConnection con = Connection())
        {
            MySqlCommand cmd = new MySqlCommand(
                "SELECT MaTaiKhoanCongTy, TenDangNhap, Email, MatKhau, " +
                "       HoTenNguoiDaiDien, SDT, TenCongTy, MaSoThue, " +
                "       MaTinh, TenTinh, MaPhuongXa, TenPhuongXa, DiaChiChiTiet, " +
                "       DiaChi, LinhVucHoatDong, Website, MoTa, Logo, " +
                "       NgayTao, NgayCapNhat " +
                "FROM TaiKhoanCongTy WHERE MaTaiKhoanCongTy = @Ma", con);

            cmd.Parameters.AddWithValue("@Ma", id);
            con.Open();

            using (MySqlDataReader dr = cmd.ExecuteReader())
            {
                if (dr.Read())
                {
                    return MapToModel(dr);
                }
            }
        }
        return null;
    }

    // ============ CẬP NHẬT ============
    public bool CapNhatThongTin(TaiKhoanCongTyModel model)
    {
        using (MySqlConnection con = Connection())
        {
            MySqlCommand cmd = new MySqlCommand(
                "UPDATE TaiKhoanCongTy SET " +
                "  TenDangNhap = @TenDangNhap, " +
                "  Email = @Email, " +
                "  HoTenNguoiDaiDien = @HoTen, " +
                "  SDT = @SDT, " +
                "  TenCongTy = @TenCongTy, " +
                "  MaSoThue = @MaSoThue, " +
                "  MaTinh = @MaTinh, " +
                "  TenTinh = @TenTinh, " +
                "  MaPhuongXa = @MaPhuongXa, " +
                "  TenPhuongXa = @TenPhuongXa, " +
                "  DiaChiChiTiet = @DiaChiChiTiet, " +
                "  DiaChi = @DiaChi, " +
                "  LinhVucHoatDong = @LinhVuc, " +
                "  Website = @Website, " +
                "  MoTa = @MoTa, " +
                "  Logo = @Logo " +
                "WHERE MaTaiKhoanCongTy = @Ma", con);

            cmd.Parameters.AddWithValue("@Ma", model.MaTaiKhoanCongTy);
            cmd.Parameters.AddWithValue("@TenDangNhap", model.TenDangNhap);
            cmd.Parameters.AddWithValue("@Email", model.Email);
            cmd.Parameters.AddWithValue("@HoTen", (object?)model.HoTenNguoiDaiDien ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@SDT", (object?)model.Sdt ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@TenCongTy", model.TenCongTy);
            cmd.Parameters.AddWithValue("@MaSoThue", (object?)model.MaSoThue ?? DBNull.Value);
            
            // Thêm các tham số địa chỉ
            cmd.Parameters.AddWithValue("@MaTinh", (object?)model.MaTinh ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@TenTinh", (object?)model.TenTinh ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@MaPhuongXa", (object?)model.MaPhuongXa ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@TenPhuongXa", (object?)model.TenPhuongXa ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@DiaChiChiTiet", (object?)model.DiaChiChiTiet ?? DBNull.Value);
            
            cmd.Parameters.AddWithValue("@DiaChi", (object?)model.DiaChi ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@LinhVuc", (object?)model.LinhVucHoatDong ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@Website", (object?)model.Website ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@MoTa", (object?)model.MoTa ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@Logo", (object?)model.Logo ?? DBNull.Value);

            con.Open();
            int rows = cmd.ExecuteNonQuery();
            if (rows > 0 && !string.IsNullOrWhiteSpace(model.DiaChi))
            {
                using MySqlCommand cmdTin = new MySqlCommand("UPDATE TinTuyenDung SET DiaDiem = @DiaChi WHERE MaTaiKhoanCongTy = @Ma", con);
                cmdTin.Parameters.AddWithValue("@DiaChi", model.DiaChi);
                cmdTin.Parameters.AddWithValue("@Ma", model.MaTaiKhoanCongTy);
                cmdTin.ExecuteNonQuery();
            }
            return rows > 0;
        }
    }

    // ============ ĐỔI MẬT KHẨU ============
    public bool DoiMatKhau(int maTaiKhoan, string matKhauCu, string matKhauMoi)
    {
        using (MySqlConnection con = Connection())
        {
            MySqlCommand cmd = new MySqlCommand(
                "UPDATE TaiKhoanCongTy SET MatKhau = @MatKhauMoi WHERE MaTaiKhoanCongTy = @Ma AND MatKhau = @MatKhauCu", con);

            cmd.Parameters.AddWithValue("@Ma", maTaiKhoan);
            cmd.Parameters.AddWithValue("@MatKhauCu", matKhauCu);
            cmd.Parameters.AddWithValue("@MatKhauMoi", matKhauMoi);

            con.Open();
            return cmd.ExecuteNonQuery() > 0;
        }
    }

    // ============ LẤY TẤT CẢ ============
    public List<TaiKhoanCongTyModel> GetAll()
    {
        List<TaiKhoanCongTyModel> list = new List<TaiKhoanCongTyModel>();
        using (MySqlConnection con = Connection())
        {
            MySqlCommand cmd = new MySqlCommand(
                "SELECT MaTaiKhoanCongTy, TenDangNhap, Email, MatKhau, " +
                "       HoTenNguoiDaiDien, SDT, TenCongTy, MaSoThue, " +
                "       MaTinh, TenTinh, MaPhuongXa, TenPhuongXa, DiaChiChiTiet, " +
                "       DiaChi, LinhVucHoatDong, Website, MoTa, Logo, " +
                "       NgayTao, NgayCapNhat " +
                "FROM TaiKhoanCongTy ORDER BY MaTaiKhoanCongTy DESC", con);

            con.Open();
            using (MySqlDataReader dr = cmd.ExecuteReader())
            {
                while (dr.Read())
                {
                    list.Add(MapToModel(dr));
                }
            }
        }
        return list;
    }

    // ============ HÀM HỖ TRỢ MAP DỮ LIỆU ============
    private TaiKhoanCongTyModel MapToModel(MySqlDataReader dr)
    {
        return new TaiKhoanCongTyModel
        {
            MaTaiKhoanCongTy = Convert.ToInt32(dr["MaTaiKhoanCongTy"]),
            TenDangNhap = Convert.ToString(dr["TenDangNhap"])!,
            Email = Convert.ToString(dr["Email"])!,
            MatKhau = Convert.ToString(dr["MatKhau"])!,
            HoTenNguoiDaiDien = dr["HoTenNguoiDaiDien"] == DBNull.Value ? null : Convert.ToString(dr["HoTenNguoiDaiDien"]),
            Sdt = dr["SDT"] == DBNull.Value ? null : Convert.ToString(dr["SDT"]),
            TenCongTy = Convert.ToString(dr["TenCongTy"])!,
            MaSoThue = dr["MaSoThue"] == DBNull.Value ? null : Convert.ToString(dr["MaSoThue"]),
            
            // Map các cột địa chỉ
            MaTinh = dr["MaTinh"] == DBNull.Value ? null : Convert.ToString(dr["MaTinh"]),
            TenTinh = dr["TenTinh"] == DBNull.Value ? null : Convert.ToString(dr["TenTinh"]),
            MaPhuongXa = dr["MaPhuongXa"] == DBNull.Value ? null : Convert.ToString(dr["MaPhuongXa"]),
            TenPhuongXa = dr["TenPhuongXa"] == DBNull.Value ? null : Convert.ToString(dr["TenPhuongXa"]),
            DiaChiChiTiet = dr["DiaChiChiTiet"] == DBNull.Value ? null : Convert.ToString(dr["DiaChiChiTiet"]),
            
            DiaChi = dr["DiaChi"] == DBNull.Value ? null : Convert.ToString(dr["DiaChi"]),
            LinhVucHoatDong = dr["LinhVucHoatDong"] == DBNull.Value ? null : Convert.ToString(dr["LinhVucHoatDong"]),
            Website = dr["Website"] == DBNull.Value ? null : Convert.ToString(dr["Website"]),
            MoTa = dr["MoTa"] == DBNull.Value ? null : Convert.ToString(dr["MoTa"]),
            Logo = dr["Logo"] == DBNull.Value ? null : Convert.ToString(dr["Logo"]),
            NgayTao = Convert.ToDateTime(dr["NgayTao"]),
            NgayCapNhat = dr["NgayCapNhat"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(dr["NgayCapNhat"])
        };
    }
}