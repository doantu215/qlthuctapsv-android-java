using System;
using System.Collections.Generic;
using System.Data;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using MySqlConnector;

namespace qlthuctapsv.Models.chat
{
    public class ChatDBHandle
    {
        private readonly string connectionString;

        public ChatDBHandle(IConfiguration configuration)
        {
            connectionString = configuration.GetConnectionString("KetNoiSQL")
                ?? configuration.GetConnectionString("DefaultConnection")
                ?? "Server=127.0.0.1;Port=3307;Database=qlthuctapsinhvien;User=root;Password=;";
        }

        private MySqlConnection GetConnection()
        {
            return new MySqlConnection(connectionString);
        }

        public async Task<int> LayMaSinhVienTuTenDangNhapAsync(string tenDangNhap)
        {
            await using var conn = GetConnection();
            await conn.OpenAsync();
            var sql = "SELECT MaTaiKhoanSinhVien FROM TaiKhoanSinhVien WHERE TenDangNhap = @ten LIMIT 1;";
            await using var cmd = new MySqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@ten", tenDangNhap);
            var obj = await cmd.ExecuteScalarAsync();
            return obj != null && obj != DBNull.Value ? Convert.ToInt32(obj) : 0;
        }

        public async Task<int> LayHoacTaoCuocTroChuyenAsync(int loaiCuocTroChuyen, int maSinhVien, int? maCongTy, int? maGiaoVien)
        {
            await using var conn = GetConnection();
            await conn.OpenAsync();

            string checkSql;
            if (loaiCuocTroChuyen == 1)
            {
                checkSql = "SELECT MaCuocTroChuyen FROM CuocTroChuyen WHERE LoaiCuocTroChuyen = 1 AND MaTaiKhoanSinhVien = @sv AND MaTaiKhoanCongTy = @cty LIMIT 1;";
            }
            else
            {
                checkSql = "SELECT MaCuocTroChuyen FROM CuocTroChuyen WHERE LoaiCuocTroChuyen = 2 AND MaTaiKhoanSinhVien = @sv AND (MaTaiKhoanGiaoVien = @gv OR @gv IS NULL) LIMIT 1;";
            }

            await using (var checkCmd = new MySqlCommand(checkSql, conn))
            {
                checkCmd.Parameters.AddWithValue("@sv", maSinhVien);
                checkCmd.Parameters.AddWithValue("@cty", (object?)maCongTy ?? DBNull.Value);
                checkCmd.Parameters.AddWithValue("@gv", (object?)maGiaoVien ?? DBNull.Value);

                var existing = await checkCmd.ExecuteScalarAsync();
                if (existing != null && existing != DBNull.Value)
                {
                    return Convert.ToInt32(existing);
                }
            }

            var insertSql = @"INSERT INTO CuocTroChuyen 
                (LoaiCuocTroChuyen, MaTaiKhoanSinhVien, MaTaiKhoanCongTy, MaTaiKhoanGiaoVien, TrangThaiPhanHoi, TinNhanCuoi, LoaiTinNhanCuoi, NguoiGuiCuoi, ThoiGianTinNhanCuoi, SoTinChuaDocSinhVien, SoTinChuaDocDoiTac, NgayTao)
                VALUES (@loai, @sv, @cty, @gv, 1, 'Bắt đầu cuộc trò chuyện', 'text', 'sinh_vien', NOW(), 0, 0, NOW());
                SELECT LAST_INSERT_ID();";

            await using (var insertCmd = new MySqlCommand(insertSql, conn))
            {
                insertCmd.Parameters.AddWithValue("@loai", loaiCuocTroChuyen);
                insertCmd.Parameters.AddWithValue("@sv", maSinhVien);
                insertCmd.Parameters.AddWithValue("@cty", (object?)maCongTy ?? DBNull.Value);
                insertCmd.Parameters.AddWithValue("@gv", (object?)maGiaoVien ?? DBNull.Value);

                var newId = await insertCmd.ExecuteScalarAsync();
                return Convert.ToInt32(newId);
            }
        }

        public async Task<List<CuocTroChuyenModel>> LayDanhSachCuocTroChuyenCongTyAsync(int maCongTy, string? tuKhoa)
        {
            var list = new List<CuocTroChuyenModel>();
            await using var conn = GetConnection();
            await conn.OpenAsync();

            var sql = @"SELECT * FROM vw_cuoctrochuyen_chitiet 
                WHERE LoaiCuocTroChuyen = 1 AND MaTaiKhoanCongTy = @cty";

            if (!string.IsNullOrWhiteSpace(tuKhoa))
            {
                sql += " AND (HoTenSinhVien LIKE @kw OR TenDangNhapSinhVien LIKE @kw OR MaSinhVien LIKE @kw OR TenLop LIKE @kw)";
            }

            sql += " ORDER BY ThoiGianTinNhanCuoi DESC;";

            await using var cmd = new MySqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@cty", maCongTy);
            if (!string.IsNullOrWhiteSpace(tuKhoa))
            {
                cmd.Parameters.AddWithValue("@kw", "%" + tuKhoa.Trim() + "%");
            }

            await using var rd = await cmd.ExecuteReaderAsync();
            while (await rd.ReadAsync())
            {
                list.Add(DocCuocTroChuyen(rd));
            }

            return list;
        }

        public async Task<List<CuocTroChuyenModel>> LayDanhSachCuocTroChuyenGiaoVienAsync(int maGiaoVien, string? tuKhoa)
        {
            var list = new List<CuocTroChuyenModel>();
            await using var conn = GetConnection();
            await conn.OpenAsync();

            var sql = @"SELECT * FROM vw_cuoctrochuyen_chitiet 
                WHERE LoaiCuocTroChuyen = 2 AND (MaTaiKhoanGiaoVien = @gv OR MaTaiKhoanGiaoVien IS NULL OR @gv = 0)";

            if (!string.IsNullOrWhiteSpace(tuKhoa))
            {
                sql += " AND (HoTenSinhVien LIKE @kw OR TenDangNhapSinhVien LIKE @kw OR MaSinhVien LIKE @kw OR TenLop LIKE @kw)";
            }

            sql += " ORDER BY ThoiGianTinNhanCuoi DESC;";

            await using var cmd = new MySqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@gv", maGiaoVien);
            if (!string.IsNullOrWhiteSpace(tuKhoa))
            {
                cmd.Parameters.AddWithValue("@kw", "%" + tuKhoa.Trim() + "%");
            }

            await using var rd = await cmd.ExecuteReaderAsync();
            while (await rd.ReadAsync())
            {
                list.Add(DocCuocTroChuyen(rd));
            }

            return list;
        }

        public async Task<CuocTroChuyenModel?> LayChiTietCuocTroChuyenAsync(int maCuocTroChuyen)
        {
            await using var conn = GetConnection();
            await conn.OpenAsync();

            var sql = "SELECT * FROM vw_cuoctrochuyen_chitiet WHERE MaCuocTroChuyen = @id LIMIT 1;";
            await using var cmd = new MySqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@id", maCuocTroChuyen);

            await using var rd = await cmd.ExecuteReaderAsync();
            if (await rd.ReadAsync())
            {
                return DocCuocTroChuyen(rd);
            }

            return null;
        }

        public async Task<List<DoiTacChatModel>> LayDanhSachDoiTacSinhVienAsync(int maSinhVien, int loaiCuocTroChuyen)
        {
            var list = new List<DoiTacChatModel>();
            await using var conn = GetConnection();
            await conn.OpenAsync();

            if (loaiCuocTroChuyen == 1)
            {
                var sql = @"
                    SELECT 
                        ct.MaTaiKhoanCongTy AS MaDoiTac,
                        ct.TenCongTy AS TenDoiTac,
                        ct.Logo AS LogoOrAvatar,
                        ct.LinhVucHoatDong AS MoTa,
                        COALESCE(c.MaCuocTroChuyen, 0) AS MaCuocTroChuyen,
                        COALESCE(c.TrangThaiPhanHoi, 2) AS TrangThaiPhanHoi,
                        c.TinNhanCuoi,
                        c.LoaiTinNhanCuoi,
                        c.ThoiGianTinNhanCuoi,
                        COALESCE(c.SoTinChuaDocSinhVien, 0) AS SoTinChuaDoc
                    FROM TaiKhoanCongTy ct
                    LEFT JOIN CuocTroChuyen c ON c.LoaiCuocTroChuyen = 1 AND c.MaTaiKhoanSinhVien = @sv AND c.MaTaiKhoanCongTy = ct.MaTaiKhoanCongTy
                    WHERE ct.MaTaiKhoanCongTy IN (
                        SELECT DISTINCT tt.MaTaiKhoanCongTy 
                        FROM NhanVienThucTap nv
                        JOIN NopHoSo hs ON nv.MaNopHoSo = hs.MaNopHoSo
                        JOIN TinTuyenDung tt ON hs.MaTinTuyenDung = tt.MaTinTuyenDung
                        WHERE hs.MaTaiKhoanSinhVien = @sv
                        UNION
                        SELECT DISTINCT tt.MaTaiKhoanCongTy 
                        FROM NopHoSo hs
                        JOIN TinTuyenDung tt ON hs.MaTinTuyenDung = tt.MaTinTuyenDung
                        WHERE hs.MaTaiKhoanSinhVien = @sv
                    ) OR c.MaCuocTroChuyen IS NOT NULL
                    ORDER BY COALESCE(c.ThoiGianTinNhanCuoi, '2000-01-01') DESC;";

                await using var cmd = new MySqlCommand(sql, conn);
                cmd.Parameters.AddWithValue("@sv", maSinhVien);
                await using var rd = await cmd.ExecuteReaderAsync();
                while (await rd.ReadAsync())
                {
                    list.Add(new DoiTacChatModel
                    {
                        MaDoiTac = rd.GetInt32("MaDoiTac"),
                        TenDoiTac = rd.GetString("TenDoiTac"),
                        LogoOrAvatar = !rd.IsDBNull(rd.GetOrdinal("LogoOrAvatar")) ? rd.GetString("LogoOrAvatar") : null,
                        MoTa = !rd.IsDBNull(rd.GetOrdinal("MoTa")) ? rd.GetString("MoTa") : null,
                        MaCuocTroChuyen = rd.GetInt32("MaCuocTroChuyen"),
                        TrangThaiPhanHoi = rd.GetInt32("TrangThaiPhanHoi"),
                        TinNhanCuoi = !rd.IsDBNull(rd.GetOrdinal("TinNhanCuoi")) ? rd.GetString("TinNhanCuoi") : null,
                        LoaiTinNhanCuoi = !rd.IsDBNull(rd.GetOrdinal("LoaiTinNhanCuoi")) ? rd.GetString("LoaiTinNhanCuoi") : "text",
                        ThoiGianTinNhanCuoi = !rd.IsDBNull(rd.GetOrdinal("ThoiGianTinNhanCuoi")) ? rd.GetDateTime("ThoiGianTinNhanCuoi") : null,
                        SoTinChuaDoc = rd.GetInt32("SoTinChuaDoc")
                    });
                }

                if (list.Count == 0)
                {
                    var sqlFallback = @"
                        SELECT 
                            ct.MaTaiKhoanCongTy AS MaDoiTac,
                            ct.TenCongTy AS TenDoiTac,
                            ct.Logo AS LogoOrAvatar,
                            ct.LinhVucHoatDong AS MoTa,
                            0 AS MaCuocTroChuyen,
                            2 AS TrangThaiPhanHoi,
                            NULL AS TinNhanCuoi,
                            'text' AS LoaiTinNhanCuoi,
                            NULL AS ThoiGianTinNhanCuoi,
                            0 AS SoTinChuaDoc
                        FROM TaiKhoanCongTy ct LIMIT 5;";
                    await using var cmdFb = new MySqlCommand(sqlFallback, conn);
                    await using var rdFb = await cmdFb.ExecuteReaderAsync();
                    while (await rdFb.ReadAsync())
                    {
                        list.Add(new DoiTacChatModel
                        {
                            MaDoiTac = rdFb.GetInt32("MaDoiTac"),
                            TenDoiTac = rdFb.GetString("TenDoiTac"),
                            LogoOrAvatar = !rdFb.IsDBNull(rdFb.GetOrdinal("LogoOrAvatar")) ? rdFb.GetString("LogoOrAvatar") : null,
                            MoTa = !rdFb.IsDBNull(rdFb.GetOrdinal("MoTa")) ? rdFb.GetString("MoTa") : null,
                            MaCuocTroChuyen = 0,
                            TrangThaiPhanHoi = 2,
                            TinNhanCuoi = null,
                            LoaiTinNhanCuoi = "text",
                            ThoiGianTinNhanCuoi = null,
                            SoTinChuaDoc = 0
                        });
                    }
                }
            }
            else
            {
                var sql = @"
                    SELECT 
                        gv.MaTaiKhoanGiaoVien AS MaDoiTac,
                        COALESCE(gv.TenDangNhap, 'Giáo viên hướng dẫn') AS TenDoiTac,
                        NULL AS LogoOrAvatar,
                        'Cố vấn học tập & GV hướng dẫn' AS MoTa,
                        COALESCE(c.MaCuocTroChuyen, 0) AS MaCuocTroChuyen,
                        COALESCE(c.TrangThaiPhanHoi, 2) AS TrangThaiPhanHoi,
                        c.TinNhanCuoi,
                        c.LoaiTinNhanCuoi,
                        c.ThoiGianTinNhanCuoi,
                        COALESCE(c.SoTinChuaDocSinhVien, 0) AS SoTinChuaDoc
                    FROM TaiKhoanGiaoVien gv
                    LEFT JOIN CuocTroChuyen c ON c.LoaiCuocTroChuyen = 2 AND c.MaTaiKhoanSinhVien = @sv AND c.MaTaiKhoanGiaoVien = gv.MaTaiKhoanGiaoVien
                    ORDER BY COALESCE(c.ThoiGianTinNhanCuoi, '2000-01-01') DESC;";

                await using var cmd = new MySqlCommand(sql, conn);
                cmd.Parameters.AddWithValue("@sv", maSinhVien);
                await using var rd = await cmd.ExecuteReaderAsync();
                while (await rd.ReadAsync())
                {
                    list.Add(new DoiTacChatModel
                    {
                        MaDoiTac = rd.GetInt32("MaDoiTac"),
                        TenDoiTac = rd.GetString("TenDoiTac"),
                        LogoOrAvatar = null,
                        MoTa = rd.GetString("MoTa"),
                        MaCuocTroChuyen = rd.GetInt32("MaCuocTroChuyen"),
                        TrangThaiPhanHoi = rd.GetInt32("TrangThaiPhanHoi"),
                        TinNhanCuoi = !rd.IsDBNull(rd.GetOrdinal("TinNhanCuoi")) ? rd.GetString("TinNhanCuoi") : null,
                        LoaiTinNhanCuoi = !rd.IsDBNull(rd.GetOrdinal("LoaiTinNhanCuoi")) ? rd.GetString("LoaiTinNhanCuoi") : "text",
                        ThoiGianTinNhanCuoi = !rd.IsDBNull(rd.GetOrdinal("ThoiGianTinNhanCuoi")) ? rd.GetDateTime("ThoiGianTinNhanCuoi") : null,
                        SoTinChuaDoc = rd.GetInt32("SoTinChuaDoc")
                    });
                }
            }

            return list;
        }

        public async Task<List<TinNhanModel>> LayLichSuTinNhanAsync(int maCuocTroChuyen, string vaiTroNguoiXem)
        {
            var list = new List<TinNhanModel>();
            await using var conn = GetConnection();
            await conn.OpenAsync();

            var sql = "SELECT * FROM TinNhan WHERE MaCuocTroChuyen = @id ORDER BY NgayTao ASC;";
            await using (var cmd = new MySqlCommand(sql, conn))
            {
                cmd.Parameters.AddWithValue("@id", maCuocTroChuyen);
                await using var rd = await cmd.ExecuteReaderAsync();
                while (await rd.ReadAsync())
                {
                    list.Add(new TinNhanModel
                    {
                        MaTinNhan = rd.GetInt32("MaTinNhan"),
                        MaCuocTroChuyen = rd.GetInt32("MaCuocTroChuyen"),
                        NguoiGui = rd.GetString("NguoiGui"),
                        MaNguoiGui = rd.GetInt32("MaNguoiGui"),
                        LoaiTinNhan = rd.GetString("LoaiTinNhan"),
                        NoiDung = !rd.IsDBNull(rd.GetOrdinal("NoiDung")) ? rd.GetString("NoiDung") : null,
                        FileUrl = !rd.IsDBNull(rd.GetOrdinal("FileUrl")) ? rd.GetString("FileUrl") : null,
                        FileName = !rd.IsDBNull(rd.GetOrdinal("FileName")) ? rd.GetString("FileName") : null,
                        FileSize = !rd.IsDBNull(rd.GetOrdinal("FileSize")) ? rd.GetInt64("FileSize") : null,
                        ThoiLuongAudio = !rd.IsDBNull(rd.GetOrdinal("ThoiLuongAudio")) ? rd.GetInt32("ThoiLuongAudio") : null,
                        DaXem = rd.GetBoolean("DaXem"),
                        NgayTao = rd.GetDateTime("NgayTao")
                    });
                }
            }

            string updateSql;
            if (vaiTroNguoiXem == "sinh_vien")
            {
                updateSql = @"UPDATE TinNhan SET DaXem = 1 WHERE MaCuocTroChuyen = @id AND NguoiGui != 'sinh_vien';
                    UPDATE CuocTroChuyen SET SoTinChuaDocSinhVien = 0 WHERE MaCuocTroChuyen = @id;";
            }
            else
            {
                updateSql = @"UPDATE TinNhan SET DaXem = 1 WHERE MaCuocTroChuyen = @id AND NguoiGui = 'sinh_vien';
                    UPDATE CuocTroChuyen SET SoTinChuaDocDoiTac = 0 WHERE MaCuocTroChuyen = @id;";
            }

            await using (var updateCmd = new MySqlCommand(updateSql, conn))
            {
                updateCmd.Parameters.AddWithValue("@id", maCuocTroChuyen);
                await updateCmd.ExecuteNonQueryAsync();
            }

            return list;
        }

        public async Task<TinNhanModel> LuuTinNhanAsync(
            int maCuocTroChuyen,
            string nguoiGui,
            int maNguoiGui,
            string loaiTinNhan,
            string? noiDung,
            string? fileUrl,
            string? fileName,
            long? fileSize,
            int? thoiLuongAudio)
        {
            await using var conn = GetConnection();
            await conn.OpenAsync();

            var sqlInsert = @"INSERT INTO TinNhan 
                (MaCuocTroChuyen, NguoiGui, MaNguoiGui, LoaiTinNhan, NoiDung, FileUrl, FileName, FileSize, ThoiLuongAudio, DaXem, NgayTao)
                VALUES (@id, @nguoiGui, @maNguoiGui, @loai, @noiDung, @fileUrl, @fileName, @fileSize, @audio, 0, NOW());
                SELECT LAST_INSERT_ID();";

            int newId;
            await using (var cmd = new MySqlCommand(sqlInsert, conn))
            {
                cmd.Parameters.AddWithValue("@id", maCuocTroChuyen);
                cmd.Parameters.AddWithValue("@nguoiGui", nguoiGui);
                cmd.Parameters.AddWithValue("@maNguoiGui", maNguoiGui);
                cmd.Parameters.AddWithValue("@loai", loaiTinNhan);
                cmd.Parameters.AddWithValue("@noiDung", (object?)noiDung ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@fileUrl", (object?)fileUrl ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@fileName", (object?)fileName ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@fileSize", (object?)fileSize ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@audio", (object?)thoiLuongAudio ?? DBNull.Value);

                var obj = await cmd.ExecuteScalarAsync();
                newId = Convert.ToInt32(obj);
            }

            string preview = noiDung ?? "";
            if (loaiTinNhan == "image") preview = "[Hình ảnh]";
            else if (loaiTinNhan == "audio") preview = "[Tin nhắn thoại]";
            else if (loaiTinNhan == "file") preview = "[Tệp đính kèm] " + (fileName ?? "");
            else if (loaiTinNhan == "icon") preview = noiDung ?? "👍";

            int trangThaiPhanHoi = (nguoiGui == "sinh_vien") ? 1 : 2;

            string updateSql;
            if (nguoiGui == "sinh_vien")
            {
                updateSql = @"UPDATE CuocTroChuyen SET 
                    TinNhanCuoi = @preview,
                    LoaiTinNhanCuoi = @loai,
                    NguoiGuiCuoi = @nguoiGui,
                    ThoiGianTinNhanCuoi = NOW(),
                    TrangThaiPhanHoi = 1,
                    SoTinChuaDocDoiTac = SoTinChuaDocDoiTac + 1
                    WHERE MaCuocTroChuyen = @id;";
            }
            else
            {
                updateSql = @"UPDATE CuocTroChuyen SET 
                    TinNhanCuoi = @preview,
                    LoaiTinNhanCuoi = @loai,
                    NguoiGuiCuoi = @nguoiGui,
                    ThoiGianTinNhanCuoi = NOW(),
                    TrangThaiPhanHoi = 2,
                    SoTinChuaDocSinhVien = SoTinChuaDocSinhVien + 1
                    WHERE MaCuocTroChuyen = @id;";
            }

            await using (var cmdUpdate = new MySqlCommand(updateSql, conn))
            {
                cmdUpdate.Parameters.AddWithValue("@preview", preview);
                cmdUpdate.Parameters.AddWithValue("@loai", loaiTinNhan);
                cmdUpdate.Parameters.AddWithValue("@nguoiGui", nguoiGui);
                cmdUpdate.Parameters.AddWithValue("@id", maCuocTroChuyen);
                await cmdUpdate.ExecuteNonQueryAsync();
            }

            return new TinNhanModel
            {
                MaTinNhan = newId,
                MaCuocTroChuyen = maCuocTroChuyen,
                NguoiGui = nguoiGui,
                MaNguoiGui = maNguoiGui,
                LoaiTinNhan = loaiTinNhan,
                NoiDung = noiDung,
                FileUrl = fileUrl,
                FileName = fileName,
                FileSize = fileSize,
                ThoiLuongAudio = thoiLuongAudio,
                DaXem = false,
                NgayTao = DateTime.Now
            };
        }

        private CuocTroChuyenModel DocCuocTroChuyen(MySqlDataReader rd)
        {
            return new CuocTroChuyenModel
            {
                MaCuocTroChuyen = rd.GetInt32("MaCuocTroChuyen"),
                LoaiCuocTroChuyen = rd.GetInt32("LoaiCuocTroChuyen"),
                MaTaiKhoanSinhVien = rd.GetInt32("MaTaiKhoanSinhVien"),
                MaTaiKhoanCongTy = !rd.IsDBNull(rd.GetOrdinal("MaTaiKhoanCongTy")) ? rd.GetInt32("MaTaiKhoanCongTy") : null,
                MaTaiKhoanGiaoVien = !rd.IsDBNull(rd.GetOrdinal("MaTaiKhoanGiaoVien")) ? rd.GetInt32("MaTaiKhoanGiaoVien") : null,
                TrangThaiPhanHoi = rd.GetInt32("TrangThaiPhanHoi"),
                TinNhanCuoi = !rd.IsDBNull(rd.GetOrdinal("TinNhanCuoi")) ? rd.GetString("TinNhanCuoi") : null,
                LoaiTinNhanCuoi = !rd.IsDBNull(rd.GetOrdinal("LoaiTinNhanCuoi")) ? rd.GetString("LoaiTinNhanCuoi") : "text",
                NguoiGuiCuoi = rd.GetString("NguoiGuiCuoi"),
                ThoiGianTinNhanCuoi = rd.GetDateTime("ThoiGianTinNhanCuoi"),
                SoTinChuaDocSinhVien = rd.GetInt32("SoTinChuaDocSinhVien"),
                SoTinChuaDocDoiTac = rd.GetInt32("SoTinChuaDocDoiTac"),
                NgayTao = rd.GetDateTime("NgayTao"),
                NgayCapNhat = !rd.IsDBNull(rd.GetOrdinal("NgayCapNhat")) ? rd.GetDateTime("NgayCapNhat") : null,

                HoTenSinhVien = !rd.IsDBNull(rd.GetOrdinal("HoTenSinhVien")) ? rd.GetString("HoTenSinhVien") : null,
                TenDangNhapSinhVien = !rd.IsDBNull(rd.GetOrdinal("TenDangNhapSinhVien")) ? rd.GetString("TenDangNhapSinhVien") : null,
                MaSinhVien = !rd.IsDBNull(rd.GetOrdinal("MaSinhVien")) ? rd.GetString("MaSinhVien") : null,
                AnhSinhVien = !rd.IsDBNull(rd.GetOrdinal("AnhSinhVien")) ? rd.GetString("AnhSinhVien") : null,
                EmailSinhVien = !rd.IsDBNull(rd.GetOrdinal("EmailSinhVien")) ? rd.GetString("EmailSinhVien") : null,
                SDTSinhVien = !rd.IsDBNull(rd.GetOrdinal("SDTSinhVien")) ? rd.GetString("SDTSinhVien") : null,
                TenLop = !rd.IsDBNull(rd.GetOrdinal("TenLop")) ? rd.GetString("TenLop") : null,
                TenKhoa = !rd.IsDBNull(rd.GetOrdinal("TenKhoa")) ? rd.GetString("TenKhoa") : null,
                TenNganh = !rd.IsDBNull(rd.GetOrdinal("TenNganh")) ? rd.GetString("TenNganh") : null,

                TenCongTy = !rd.IsDBNull(rd.GetOrdinal("TenCongTy")) ? rd.GetString("TenCongTy") : null,
                TenDangNhapCongTy = !rd.IsDBNull(rd.GetOrdinal("TenDangNhapCongTy")) ? rd.GetString("TenDangNhapCongTy") : null,
                LogoCongTy = !rd.IsDBNull(rd.GetOrdinal("LogoCongTy")) ? rd.GetString("LogoCongTy") : null,

                TenDangNhapGiaoVien = !rd.IsDBNull(rd.GetOrdinal("TenDangNhapGiaoVien")) ? rd.GetString("TenDangNhapGiaoVien") : null
            };
        }
    }
}
