using Microsoft.Extensions.Configuration;
using MySqlConnector;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace qlthuctapsv.Models.giaovien.xacthuc
{
    public class XacThucSinhVienDBHandle
    {
        private readonly string connectionString;

        public XacThucSinhVienDBHandle(IConfiguration configuration)
        {
            connectionString = configuration.GetConnectionString("KetNoiSQL")
                ?? throw new InvalidOperationException("Không tìm thấy KetNoiSQL");
        }

        private MySqlConnection Connection() => new MySqlConnection(connectionString);

        public async Task<List<XacThucSinhVienModel>> LayDanhSachSinhVienAsync(
            int? maKhoa, int? maNganh, int? maLop, int? trangThaiXacThuc, string? tuKhoa)
        {
            var list = new List<XacThucSinhVienModel>();
            string sql = "SELECT * FROM vw_sinhvien_xacthuc WHERE 1=1";

            if (maKhoa.HasValue && maKhoa.Value > 0) sql += " AND MaKhoa = @MaKhoa";
            if (maNganh.HasValue && maNganh.Value > 0) sql += " AND MaNganh = @MaNganh";
            if (maLop.HasValue && maLop.Value > 0) sql += " AND MaLop = @MaLop";
            if (trangThaiXacThuc.HasValue && trangThaiXacThuc.Value >= 0) sql += " AND TrangThaiXacThuc = @TrangThaiXacThuc";
            if (!string.IsNullOrWhiteSpace(tuKhoa))
            {
                sql += @" AND (LOWER(TenDangNhap) LIKE @TuKhoa 
                             OR LOWER(HoTen) LIKE @TuKhoa 
                             OR LOWER(MaSinhVien) LIKE @TuKhoa 
                             OR LOWER(Email) LIKE @TuKhoa 
                             OR SDT LIKE @TuKhoa 
                             OR CCCD LIKE @TuKhoa)";
            }

            sql += " ORDER BY MaTaiKhoanSinhVien DESC";

            using var conn = Connection();
            await conn.OpenAsync();
            using var cmd = new MySqlCommand(sql, conn);

            if (maKhoa.HasValue && maKhoa.Value > 0) cmd.Parameters.AddWithValue("@MaKhoa", maKhoa.Value);
            if (maNganh.HasValue && maNganh.Value > 0) cmd.Parameters.AddWithValue("@MaNganh", maNganh.Value);
            if (maLop.HasValue && maLop.Value > 0) cmd.Parameters.AddWithValue("@MaLop", maLop.Value);
            if (trangThaiXacThuc.HasValue && trangThaiXacThuc.Value >= 0) cmd.Parameters.AddWithValue("@TrangThaiXacThuc", trangThaiXacThuc.Value);
            if (!string.IsNullOrWhiteSpace(tuKhoa)) cmd.Parameters.AddWithValue("@TuKhoa", $"%{tuKhoa.Trim().ToLower()}%");

            using var rd = await cmd.ExecuteReaderAsync();
            while (await rd.ReadAsync())
            {
                list.Add(new XacThucSinhVienModel
                {
                    MaTaiKhoanSinhVien = Convert.ToInt32(rd["MaTaiKhoanSinhVien"]),
                    TenDangNhap = rd["TenDangNhap"]?.ToString() ?? "",
                    Email = rd["Email"]?.ToString() ?? "",
                    HoTen = rd["HoTen"]?.ToString(),
                    MaSinhVien = rd["MaSinhVien"]?.ToString(),
                    SDT = rd["SDT"]?.ToString(),
                    CCCD = rd["CCCD"]?.ToString(),
                    GioiTinh = rd["GioiTinh"]?.ToString(),
                    NgaySinh = rd["NgaySinh"] == DBNull.Value ? null : Convert.ToDateTime(rd["NgaySinh"]),
                    AnhDaiDien = rd["AnhDaiDien"]?.ToString(),
                    DiaChi = LayDiaChiDayDu(rd),
                    TrangThai = Convert.ToInt32(rd["TrangThai"]),
                    MaKhoa = rd["MaKhoa"] == DBNull.Value ? null : Convert.ToInt32(rd["MaKhoa"]),
                    TenKhoa = rd["TenKhoa"]?.ToString() ?? "Chưa chọn",
                    MaNganh = rd["MaNganh"] == DBNull.Value ? null : Convert.ToInt32(rd["MaNganh"]),
                    TenNganh = rd["TenNganh"]?.ToString() ?? "Chưa chọn",
                    MaLop = rd["MaLop"] == DBNull.Value ? null : Convert.ToInt32(rd["MaLop"]),
                    TenLop = rd["TenLop"]?.ToString() ?? "Chưa chọn",
                    TrangThaiXacThuc = Convert.ToInt32(rd["TrangThaiXacThuc"]),
                    AnhXacThuc = rd["AnhXacThuc"]?.ToString(),
                    GhiChuXacThuc = rd["GhiChuXacThuc"]?.ToString(),
                    NgayGuiXacThuc = rd["NgayGuiXacThuc"] == DBNull.Value ? null : Convert.ToDateTime(rd["NgayGuiXacThuc"]),
                    NgayXacThuc = rd["NgayXacThuc"] == DBNull.Value ? null : Convert.ToDateTime(rd["NgayXacThuc"]),
                    MaTaiKhoanGiaoVienXacThuc = rd["MaTaiKhoanGiaoVienXacThuc"] == DBNull.Value ? null : Convert.ToInt32(rd["MaTaiKhoanGiaoVienXacThuc"]),
                    TenGiaoVienXacThuc = rd["TenGiaoVienXacThuc"]?.ToString()
                });
            }
            return list;
        }

        private string LayDiaChiDayDu(MySqlDataReader rd)
        {
            string diaChi = "";
            try { diaChi = rd["DiaChi"]?.ToString() ?? ""; } catch {}
            if (!string.IsNullOrWhiteSpace(diaChi) && diaChi != "---") return diaChi;

            var parts = new List<string>();
            try
            {
                var ct = rd["DiaChiChiTiet"]?.ToString()?.Trim();
                if (!string.IsNullOrEmpty(ct)) parts.Add(ct);
            }
            catch {}
            try
            {
                var px = rd["TenPhuongXa"]?.ToString()?.Trim();
                if (!string.IsNullOrEmpty(px)) parts.Add(px);
            }
            catch {}
            try
            {
                var tt = rd["TenTinh"]?.ToString()?.Trim();
                if (!string.IsNullOrEmpty(tt)) parts.Add(tt);
            }
            catch {}

            return parts.Count > 0 ? string.Join(", ", parts) : "---";
        }

        public async Task<XacThucSinhVienModel?> LayChiTietSinhVienAsync(int id)
        {
            string sql = "SELECT * FROM vw_sinhvien_xacthuc WHERE MaTaiKhoanSinhVien = @Id LIMIT 1";
            using var conn = Connection();
            await conn.OpenAsync();
            using var cmd = new MySqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@Id", id);
            using var rd = await cmd.ExecuteReaderAsync();
            if (await rd.ReadAsync())
            {
                var sv = new XacThucSinhVienModel
                {
                    MaTaiKhoanSinhVien = Convert.ToInt32(rd["MaTaiKhoanSinhVien"]),
                    TenDangNhap = rd["TenDangNhap"]?.ToString() ?? "",
                    Email = rd["Email"]?.ToString() ?? "",
                    HoTen = rd["HoTen"]?.ToString(),
                    MaSinhVien = rd["MaSinhVien"]?.ToString(),
                    SDT = rd["SDT"]?.ToString(),
                    CCCD = rd["CCCD"]?.ToString(),
                    GioiTinh = rd["GioiTinh"]?.ToString(),
                    NgaySinh = rd["NgaySinh"] == DBNull.Value ? null : Convert.ToDateTime(rd["NgaySinh"]),
                    AnhDaiDien = rd["AnhDaiDien"]?.ToString(),
                    DiaChi = LayDiaChiDayDu(rd),
                    MaKhoa = rd["MaKhoa"] == DBNull.Value ? null : Convert.ToInt32(rd["MaKhoa"]),
                    TenKhoa = rd["TenKhoa"]?.ToString() ?? "",
                    MaNganh = rd["MaNganh"] == DBNull.Value ? null : Convert.ToInt32(rd["MaNganh"]),
                    TenNganh = rd["TenNganh"]?.ToString() ?? "",
                    MaLop = rd["MaLop"] == DBNull.Value ? null : Convert.ToInt32(rd["MaLop"]),
                    TenLop = rd["TenLop"]?.ToString() ?? "",
                    TrangThaiXacThuc = Convert.ToInt32(rd["TrangThaiXacThuc"]),
                    AnhXacThuc = rd["AnhXacThuc"]?.ToString(),
                    GhiChuXacThuc = rd["GhiChuXacThuc"]?.ToString(),
                    NgayGuiXacThuc = rd["NgayGuiXacThuc"] == DBNull.Value ? null : Convert.ToDateTime(rd["NgayGuiXacThuc"]),
                    NgayXacThuc = rd["NgayXacThuc"] == DBNull.Value ? null : Convert.ToDateTime(rd["NgayXacThuc"]),
                    MaTaiKhoanGiaoVienXacThuc = rd["MaTaiKhoanGiaoVienXacThuc"] == DBNull.Value ? null : Convert.ToInt32(rd["MaTaiKhoanGiaoVienXacThuc"]),
                    TenGiaoVienXacThuc = rd["TenGiaoVienXacThuc"]?.ToString()
                };

                if (string.IsNullOrWhiteSpace(sv.DiaChi) || sv.DiaChi == "---")
                {
                    await rd.CloseAsync();
                    using var cmd2 = new MySqlCommand("SELECT DiaChiChiTiet, TenPhuongXa, TenTinh, DiaChi FROM TaiKhoanSinhVien WHERE MaTaiKhoanSinhVien = @Id LIMIT 1", conn);
                    cmd2.Parameters.AddWithValue("@Id", id);
                    using var rd2 = await cmd2.ExecuteReaderAsync();
                    if (await rd2.ReadAsync())
                    {
                        var parts = new List<string>();
                        var ct = rd2["DiaChiChiTiet"]?.ToString()?.Trim();
                        var px = rd2["TenPhuongXa"]?.ToString()?.Trim();
                        var tt = rd2["TenTinh"]?.ToString()?.Trim();
                        if (!string.IsNullOrEmpty(ct)) parts.Add(ct);
                        if (!string.IsNullOrEmpty(px)) parts.Add(px);
                        if (!string.IsNullOrEmpty(tt)) parts.Add(tt);
                        if (parts.Count > 0) sv.DiaChi = string.Join(", ", parts);
                        else
                        {
                            var dc = rd2["DiaChi"]?.ToString()?.Trim();
                            if (!string.IsNullOrEmpty(dc)) sv.DiaChi = dc;
                        }
                    }
                }

                return sv;
            }
            return null;
        }

        public async Task<bool> XuLyXacThucAsync(int maSinhVien, int trangThai, string? ghiChu, int maGiaoVien)
        {
            string sql = @"
                UPDATE TaiKhoanSinhVien
                SET TrangThaiXacThuc = @TrangThai,
                    GhiChuXacThuc = @GhiChu,
                    NgayXacThuc = NOW(),
                    MaTaiKhoanGiaoVienXacThuc = @MaGiaoVien
                WHERE MaTaiKhoanSinhVien = @MaSV";

            using var conn = Connection();
            await conn.OpenAsync();
            using var cmd = new MySqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@TrangThai", trangThai);
            cmd.Parameters.AddWithValue("@GhiChu", (object?)ghiChu ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@MaGiaoVien", maGiaoVien);
            cmd.Parameters.AddWithValue("@MaSV", maSinhVien);

            return await cmd.ExecuteNonQueryAsync() > 0;
        }

        public async Task<List<XacThucSinhVienModel>> LayDanhSachKhoaAsync()
        {
            var list = new List<XacThucSinhVienModel>();
            using var conn = Connection();
            await conn.OpenAsync();
            using var cmd = new MySqlCommand("SELECT MaKhoa, TenKhoa FROM khoa ORDER BY TenKhoa", conn);
            using var rd = await cmd.ExecuteReaderAsync();
            while (await rd.ReadAsync())
            {
                list.Add(new XacThucSinhVienModel
                {
                    MaKhoa = Convert.ToInt32(rd["MaKhoa"]),
                    TenKhoa = rd["TenKhoa"]?.ToString() ?? ""
                });
            }
            return list;
        }

        public async Task<List<XacThucSinhVienModel>> LayDanhSachNganhAsync()
        {
            var list = new List<XacThucSinhVienModel>();
            using var conn = Connection();
            await conn.OpenAsync();
            using var cmd = new MySqlCommand("SELECT MaNganh, TenNganh FROM nganh ORDER BY TenNganh", conn);
            using var rd = await cmd.ExecuteReaderAsync();
            while (await rd.ReadAsync())
            {
                list.Add(new XacThucSinhVienModel
                {
                    MaNganh = Convert.ToInt32(rd["MaNganh"]),
                    TenNganh = rd["TenNganh"]?.ToString() ?? ""
                });
            }
            return list;
        }

        public async Task<List<XacThucSinhVienModel>> LayDanhSachLopAsync(int? maKhoa = null, int? maNganh = null)
        {
            var list = new List<XacThucSinhVienModel>();
            string sql = "SELECT MaLop, TenLop, MaKhoa, MaNganh FROM lop WHERE 1=1";
            if (maKhoa.HasValue && maKhoa.Value > 0) sql += " AND MaKhoa = @MaKhoa";
            if (maNganh.HasValue && maNganh.Value > 0) sql += " AND MaNganh = @MaNganh";
            sql += " ORDER BY TenLop";

            using var conn = Connection();
            await conn.OpenAsync();
            using var cmd = new MySqlCommand(sql, conn);
            if (maKhoa.HasValue && maKhoa.Value > 0) cmd.Parameters.AddWithValue("@MaKhoa", maKhoa.Value);
            if (maNganh.HasValue && maNganh.Value > 0) cmd.Parameters.AddWithValue("@MaNganh", maNganh.Value);

            using var rd = await cmd.ExecuteReaderAsync();
            while (await rd.ReadAsync())
            {
                list.Add(new XacThucSinhVienModel
                {
                    MaLop = Convert.ToInt32(rd["MaLop"]),
                    TenLop = rd["TenLop"]?.ToString() ?? "",
                    MaKhoa = Convert.ToInt32(rd["MaKhoa"]),
                    MaNganh = Convert.ToInt32(rd["MaNganh"])
                });
            }
            return list;
        }
    }
}