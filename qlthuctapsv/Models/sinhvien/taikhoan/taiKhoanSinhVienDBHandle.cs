using Microsoft.Extensions.Configuration;
using MySqlConnector;
using System;
using System.Collections.Generic;
using System.Data;

namespace qlthuctapsv.Models.sinhvien.taikhoan
{
    public class taiKhoanSinhVienDBHandle
    {
        private readonly string connectionString;

        public taiKhoanSinhVienDBHandle(IConfiguration configuration)
        {
            connectionString =
                configuration.GetConnectionString("KetNoiSQL")
                ?? throw new InvalidOperationException(
                    "Không tìm thấy chuỗi kết nối KetNoiSQL.");
        }

        private taiKhoanSInhVienModel MapSinhVien(MySqlDataReader reader)
        {
            return new taiKhoanSInhVienModel
            {
                MaTaiKhoanSinhVien =
                    Convert.ToInt32(reader["MaTaiKhoanSinhVien"]),

                TenDangNhap = LayChuoi(reader, "TenDangNhap") ?? "",
                HoTen = LayChuoi(reader, "HoTen"),
                MaSinhVien = LayChuoi(reader, "MaSinhVien"),
                Email = LayChuoi(reader, "Email") ?? "",
                SDT = LayChuoi(reader, "SDT"),
                CCCD = LayChuoi(reader, "CCCD"),
                GioiTinh = LayChuoi(reader, "GioiTinh"),

                NgaySinh = reader["NgaySinh"] == DBNull.Value
                    ? null
                    : Convert.ToDateTime(reader["NgaySinh"]),

                DiaChiChiTiet = LayChuoi(reader, "DiaChiChiTiet"),
                DiaChi = LayChuoi(reader, "DiaChi"),
                MoTaBanThan = LayChuoi(reader, "MoTaBanThan"),

                MaKhoa = LaySo(reader, "MaKhoa"),
                MaLop = LaySo(reader, "MaLop"),
                MaNganh = LaySo(reader, "MaNganh"),

                MaTinh = LayChuoi(reader, "MaTinh"),
                TenTinh = LayChuoi(reader, "TenTinh"),

                MaPhuongXa = LayChuoi(reader, "MaPhuongXa"),
                TenPhuongXa = LayChuoi(reader, "TenPhuongXa"),

                AnhDaiDien = LayChuoi(reader, "AnhDaiDien"),
                CV = LayChuoi(reader, "CV")
            };
        }

        private string? LayChuoi(
            MySqlDataReader reader,
            string tenCot)
        {
            return reader[tenCot] == DBNull.Value
                ? null
                : reader[tenCot].ToString();
        }

        private int? LaySo(
            MySqlDataReader reader,
            string tenCot)
        {
            return reader[tenCot] == DBNull.Value
                ? null
                : Convert.ToInt32(reader[tenCot]);
        }

        public taiKhoanSInhVienModel? GetByTenDangNhap(string tenDangNhap)
        {
            using var conn = new MySqlConnection(connectionString);
            conn.Open();

            string sql = @"
                SELECT
                    MaTaiKhoanSinhVien,
                    TenDangNhap,
                    HoTen,
                    MaSinhVien,
                    Email,
                    SDT,
                    CCCD,
                    GioiTinh,
                    NgaySinh,
                    DiaChiChiTiet,
                    DiaChi,
                    MoTaBanThan,
                    MaKhoa,
                    MaLop,
                    MaNganh,
                    MaTinh,
                    TenTinh,
                    MaPhuongXa,
                    TenPhuongXa,
                    AnhDaiDien,
                    CV
                FROM TaiKhoanSinhVien
                WHERE TenDangNhap = @TenDangNhap
                LIMIT 1";

            using var cmd = new MySqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@TenDangNhap", tenDangNhap);

            using var reader = cmd.ExecuteReader();
            if (reader.Read())
                return MapSinhVien(reader);

            return null;
        }

        public taiKhoanSInhVienModel? GetById(int id)
        {
            using var conn = new MySqlConnection(connectionString);
            conn.Open();

            string sql = @"
                SELECT
                    MaTaiKhoanSinhVien,
                    TenDangNhap,
                    HoTen,
                    MaSinhVien,
                    Email,
                    SDT,
                    CCCD,
                    GioiTinh,
                    NgaySinh,
                    DiaChiChiTiet,
                    DiaChi,
                    MoTaBanThan,
                    MaKhoa,
                    MaLop,
                    MaNganh,
                    MaTinh,
                    TenTinh,
                    MaPhuongXa,
                    TenPhuongXa,
                    AnhDaiDien,
                    CV
                FROM TaiKhoanSinhVien
                WHERE MaTaiKhoanSinhVien = @Id
                LIMIT 1";

            using var cmd = new MySqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@Id", id);

            using var reader = cmd.ExecuteReader();
            if (reader.Read())
                return MapSinhVien(reader);

            return null;
        }

        public bool DangNhap(string tenDangNhap, string matKhau)
        {
            using var conn = new MySqlConnection(connectionString);
            conn.Open();

            string sql = @"
                SELECT MatKhau
                FROM TaiKhoanSinhVien
                WHERE TenDangNhap = @TenDangNhap
                LIMIT 1";

            using var cmd = new MySqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@TenDangNhap", tenDangNhap);

            object? result = cmd.ExecuteScalar();
            if (result == null || result == DBNull.Value)
                return false;

            return result.ToString() == matKhau;
        }

        public int DangKy(taiKhoanSInhVienModel model)
        {
            using var conn = new MySqlConnection(connectionString);
            conn.Open();

            string sqlCheck = @"
                SELECT COUNT(*)
                FROM TaiKhoanSinhVien
                WHERE TenDangNhap = @TenDangNhap
                   OR Email = @Email";

            using (var cmd = new MySqlCommand(sqlCheck, conn))
            {
                cmd.Parameters.AddWithValue("@TenDangNhap", model.TenDangNhap);
                cmd.Parameters.AddWithValue("@Email", model.Email);

                if (Convert.ToInt32(cmd.ExecuteScalar()) > 0)
                    return -1;
            }

            string sqlInsert = @"
                INSERT INTO TaiKhoanSinhVien
                    (TenDangNhap, Email, MatKhau)
                VALUES
                    (@TenDangNhap, @Email, @MatKhau)";

            using var insertCmd = new MySqlCommand(sqlInsert, conn);
            insertCmd.Parameters.AddWithValue("@TenDangNhap", model.TenDangNhap);
            insertCmd.Parameters.AddWithValue("@Email", model.Email);
            insertCmd.Parameters.AddWithValue("@MatKhau", model.MatKhau);

            return insertCmd.ExecuteNonQuery();
        }

        public bool CapNhatThongTin(taiKhoanSInhVienModel model)
        {
            if (model == null || model.MaTaiKhoanSinhVien <= 0) return false;

            using var conn = new MySqlConnection(connectionString);
            conn.Open();

            string? msv = string.IsNullOrWhiteSpace(model.MaSinhVien) ? null : model.MaSinhVien.Trim();
            string? cccd = string.IsNullOrWhiteSpace(model.CCCD) ? null : model.CCCD.Trim();
            string? sdt = string.IsNullOrWhiteSpace(model.SDT) ? null : model.SDT.Trim();
            string? email = string.IsNullOrWhiteSpace(model.Email) ? null : model.Email.Trim();

            string sqlCheck = @"
                SELECT 
                    SUM(CASE WHEN @MSV IS NOT NULL AND MaSinhVien = @MSV THEN 1 ELSE 0 END) AS DupMSV,
                    SUM(CASE WHEN @CCCD IS NOT NULL AND CCCD = @CCCD THEN 1 ELSE 0 END) AS DupCCCD,
                    SUM(CASE WHEN @SDT IS NOT NULL AND SDT = @SDT THEN 1 ELSE 0 END) AS DupSDT,
                    SUM(CASE WHEN @Email IS NOT NULL AND Email = @Email THEN 1 ELSE 0 END) AS DupEmail
                FROM TaiKhoanSinhVien
                WHERE MaTaiKhoanSinhVien != @Id";

            using (var cmdCheck = new MySqlCommand(sqlCheck, conn))
            {
                cmdCheck.Parameters.AddWithValue("@Id", model.MaTaiKhoanSinhVien);
                cmdCheck.Parameters.AddWithValue("@MSV", (object?)msv ?? DBNull.Value);
                cmdCheck.Parameters.AddWithValue("@CCCD", (object?)cccd ?? DBNull.Value);
                cmdCheck.Parameters.AddWithValue("@SDT", (object?)sdt ?? DBNull.Value);
                cmdCheck.Parameters.AddWithValue("@Email", (object?)email ?? DBNull.Value);

                using var rdCheck = cmdCheck.ExecuteReader();
                if (rdCheck.Read())
                {
                    if (Convert.ToInt32(rdCheck["DupMSV"]) > 0)
                        throw new InvalidOperationException("Mã sinh viên đã được sử dụng bởi tài khoản khác.");
                    if (Convert.ToInt32(rdCheck["DupCCCD"]) > 0)
                        throw new InvalidOperationException("Số CCCD đã được sử dụng bởi tài khoản khác.");
                    if (Convert.ToInt32(rdCheck["DupSDT"]) > 0)
                        throw new InvalidOperationException("Số điện thoại đã được sử dụng bởi tài khoản khác.");
                    if (Convert.ToInt32(rdCheck["DupEmail"]) > 0)
                        throw new InvalidOperationException("Email đã được sử dụng bởi tài khoản khác.");
                }
            }

            var diaChiParts = new List<string>();
            if (!string.IsNullOrWhiteSpace(model.DiaChiChiTiet)) diaChiParts.Add(model.DiaChiChiTiet.Trim());
            if (!string.IsNullOrWhiteSpace(model.TenPhuongXa)) diaChiParts.Add(model.TenPhuongXa.Trim());
            if (!string.IsNullOrWhiteSpace(model.TenTinh)) diaChiParts.Add(model.TenTinh.Trim());
            string? diaChiTongHop = diaChiParts.Count > 0 ? string.Join(", ", diaChiParts) : null;

            string sql = @"
                UPDATE TaiKhoanSinhVien SET
                    HoTen = COALESCE(NULLIF(TRIM(@HoTen), ''), HoTen),
                    MaSinhVien = COALESCE(@MaSinhVien, MaSinhVien),
                    Email = COALESCE(NULLIF(TRIM(@Email), ''), Email),
                    SDT = COALESCE(@SDT, SDT),
                    CCCD = COALESCE(@CCCD, CCCD),
                    GioiTinh = COALESCE(NULLIF(TRIM(@GioiTinh), ''), GioiTinh),
                    NgaySinh = COALESCE(@NgaySinh, NgaySinh),
                    DiaChiChiTiet = COALESCE(NULLIF(TRIM(@DiaChiChiTiet), ''), DiaChiChiTiet),
                    DiaChi = COALESCE(@DiaChi, DiaChi),
                    MoTaBanThan = COALESCE(NULLIF(TRIM(@MoTaBanThan), ''), MoTaBanThan),
                    MaKhoa = CASE WHEN @MaKhoa IS NOT NULL AND @MaKhoa > 0 THEN @MaKhoa ELSE MaKhoa END,
                    MaLop = CASE WHEN @MaLop IS NOT NULL AND @MaLop > 0 THEN @MaLop ELSE MaLop END,
                    MaNganh = CASE WHEN @MaNganh IS NOT NULL AND @MaNganh > 0 THEN @MaNganh ELSE MaNganh END,
                    MaTinh = COALESCE(NULLIF(TRIM(@MaTinh), ''), MaTinh),
                    TenTinh = COALESCE(NULLIF(TRIM(@TenTinh), ''), TenTinh),
                    MaPhuongXa = COALESCE(NULLIF(TRIM(@MaPhuongXa), ''), MaPhuongXa),
                    TenPhuongXa = COALESCE(NULLIF(TRIM(@TenPhuongXa), ''), TenPhuongXa),
                    AnhDaiDien = COALESCE(NULLIF(TRIM(@AnhDaiDien), ''), AnhDaiDien),
                    CV = COALESCE(NULLIF(TRIM(@CV), ''), CV),
                    NgayCapNhat = NOW()
                WHERE MaTaiKhoanSinhVien = @Id";

            using var cmd = new MySqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@Id", model.MaTaiKhoanSinhVien);
            cmd.Parameters.AddWithValue("@HoTen", string.IsNullOrWhiteSpace(model.HoTen) ? DBNull.Value : model.HoTen.Trim());
            cmd.Parameters.AddWithValue("@MaSinhVien", (object?)msv ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@Email", (object?)email ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@SDT", (object?)sdt ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@CCCD", (object?)cccd ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@GioiTinh", string.IsNullOrWhiteSpace(model.GioiTinh) ? DBNull.Value : model.GioiTinh.Trim());
            cmd.Parameters.AddWithValue("@NgaySinh", (!model.NgaySinh.HasValue || model.NgaySinh.Value.Year < 1900) ? DBNull.Value : model.NgaySinh.Value);
            cmd.Parameters.AddWithValue("@DiaChiChiTiet", string.IsNullOrWhiteSpace(model.DiaChiChiTiet) ? DBNull.Value : model.DiaChiChiTiet.Trim());
            cmd.Parameters.AddWithValue("@DiaChi", (object?)diaChiTongHop ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@MoTaBanThan", string.IsNullOrWhiteSpace(model.MoTaBanThan) ? DBNull.Value : model.MoTaBanThan.Trim());
            cmd.Parameters.AddWithValue("@MaKhoa", (!model.MaKhoa.HasValue || model.MaKhoa.Value <= 0) ? DBNull.Value : model.MaKhoa.Value);
            cmd.Parameters.AddWithValue("@MaLop", (!model.MaLop.HasValue || model.MaLop.Value <= 0) ? DBNull.Value : model.MaLop.Value);
            cmd.Parameters.AddWithValue("@MaNganh", (!model.MaNganh.HasValue || model.MaNganh.Value <= 0) ? DBNull.Value : model.MaNganh.Value);
            cmd.Parameters.AddWithValue("@MaTinh", string.IsNullOrWhiteSpace(model.MaTinh) ? DBNull.Value : model.MaTinh.Trim());
            cmd.Parameters.AddWithValue("@TenTinh", string.IsNullOrWhiteSpace(model.TenTinh) ? DBNull.Value : model.TenTinh.Trim());
            cmd.Parameters.AddWithValue("@MaPhuongXa", string.IsNullOrWhiteSpace(model.MaPhuongXa) ? DBNull.Value : model.MaPhuongXa.Trim());
            cmd.Parameters.AddWithValue("@TenPhuongXa", string.IsNullOrWhiteSpace(model.TenPhuongXa) ? DBNull.Value : model.TenPhuongXa.Trim());
            cmd.Parameters.AddWithValue("@AnhDaiDien", string.IsNullOrWhiteSpace(model.AnhDaiDien) ? DBNull.Value : model.AnhDaiDien.Trim());
            cmd.Parameters.AddWithValue("@CV", string.IsNullOrWhiteSpace(model.CV) ? DBNull.Value : model.CV.Trim());

            return cmd.ExecuteNonQuery() >= 0;
        }

        public bool CapNhatAnhDaiDien(int maTaiKhoanSinhVien, string duongDanAnh)
        {
            using var conn = new MySqlConnection(connectionString);
            conn.Open();

            string sql = @"
                UPDATE TaiKhoanSinhVien
                SET AnhDaiDien = @AnhDaiDien
                WHERE MaTaiKhoanSinhVien = @Id";

            using var cmd = new MySqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@Id", maTaiKhoanSinhVien);
            cmd.Parameters.AddWithValue("@AnhDaiDien", duongDanAnh);

            return cmd.ExecuteNonQuery() > 0;
        }

        public int DoiMatKhau(string tenDangNhap, string matKhauCu, string matKhauMoi)
        {
            using var conn = new MySqlConnection(connectionString);
            conn.Open();

            string sqlCheck = @"SELECT MatKhau FROM TaiKhoanSinhVien WHERE TenDangNhap = @TenDangNhap LIMIT 1";
            using (var cmdCheck = new MySqlCommand(sqlCheck, conn))
            {
                cmdCheck.Parameters.AddWithValue("@TenDangNhap", tenDangNhap);
                var curPass = cmdCheck.ExecuteScalar();
                if (curPass == null || curPass == DBNull.Value) return -1;
                if (curPass.ToString() != matKhauCu) return -2;
            }

            string sqlUpdate = @"UPDATE TaiKhoanSinhVien SET MatKhau = @MatKhauMoi, NgayCapNhat = NOW() WHERE TenDangNhap = @TenDangNhap";
            using (var cmdUpdate = new MySqlCommand(sqlUpdate, conn))
            {
                cmdUpdate.Parameters.AddWithValue("@MatKhauMoi", matKhauMoi);
                cmdUpdate.Parameters.AddWithValue("@TenDangNhap", tenDangNhap);
                return cmdUpdate.ExecuteNonQuery() > 0 ? 1 : 0;
            }
        }

        public (int MaTaiKhoanSinhVien, string TenDangNhap, string Email, string HoTen)? TimSinhVienTheoTenHoacEmail(string tenOrEmail)
        {
            using var conn = new MySqlConnection(connectionString);
            conn.Open();

            string sql = @"SELECT MaTaiKhoanSinhVien, TenDangNhap, Email, HoTen FROM TaiKhoanSinhVien WHERE TenDangNhap = @Val OR Email = @Val LIMIT 1";
            using var cmd = new MySqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@Val", tenOrEmail);

            using var reader = cmd.ExecuteReader();
            if (reader.Read())
            {
                return (
                    Convert.ToInt32(reader["MaTaiKhoanSinhVien"]),
                    reader["TenDangNhap"]?.ToString() ?? "",
                    reader["Email"]?.ToString() ?? "",
                    reader["HoTen"]?.ToString() ?? ""
                );
            }
            return null;
        }

        public (int MaTaiKhoanSinhVien, string TenDangNhap, string Email, string HoTen)? TimSinhVienTheoEmail(string email)
        {
            using var conn = new MySqlConnection(connectionString);
            conn.Open();

            string sql = @"SELECT MaTaiKhoanSinhVien, TenDangNhap, Email, HoTen FROM TaiKhoanSinhVien WHERE LOWER(TRIM(Email)) = LOWER(TRIM(@Email)) LIMIT 1";
            using var cmd = new MySqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@Email", email);

            using var reader = cmd.ExecuteReader();
            if (reader.Read())
            {
                return (
                    Convert.ToInt32(reader["MaTaiKhoanSinhVien"]),
                    reader["TenDangNhap"]?.ToString() ?? "",
                    reader["Email"]?.ToString() ?? "",
                    reader["HoTen"]?.ToString() ?? ""
                );
            }
            return null;
        }

        public bool DatLaiMatKhau(int maTaiKhoanSinhVien, string matKhauMoi)
        {
            using var conn = new MySqlConnection(connectionString);
            conn.Open();

            string sql = @"UPDATE TaiKhoanSinhVien SET MatKhau = @MatKhauMoi, NgayCapNhat = NOW() WHERE MaTaiKhoanSinhVien = @Id";
            using var cmd = new MySqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@MatKhauMoi", matKhauMoi);
            cmd.Parameters.AddWithValue("@Id", maTaiKhoanSinhVien);

            return cmd.ExecuteNonQuery() > 0;
        }
    }
}