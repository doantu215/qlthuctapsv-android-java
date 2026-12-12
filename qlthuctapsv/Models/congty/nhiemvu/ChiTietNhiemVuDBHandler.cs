
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using MySqlConnector;
using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;

namespace qlthuctapsv.Models.congty.nhiemvu
{
    public class ChiTietNhiemVuDBHandler
    {
        private readonly string _conn;
        private readonly string _webRoot;

        public ChiTietNhiemVuDBHandler(IConfiguration configuration, IWebHostEnvironment env)
        {
            _conn = configuration.GetConnectionString("KetNoiSQL")
                ?? throw new Exception("Không tìm thấy chuỗi kết nối KetNoiSQL.");
            _webRoot = env.WebRootPath;
        }

        private MySqlConnection Connection() => new MySqlConnection(_conn);

        // =====================================================
        // MAP từ vw_chitietnhiemvugiaovien
        // =====================================================
        private ChiTietNhiemVuModel MapCT(MySqlDataReader r)
        {
            string? S(string n) => r[n] == DBNull.Value ? null : Convert.ToString(r[n]);
            int I(string n) => r[n] == DBNull.Value ? 0 : Convert.ToInt32(r[n]);
            DateTime? ND(string n) => r[n] == DBNull.Value ? null : Convert.ToDateTime(r[n]);

            return new ChiTietNhiemVuModel
            {
                MaChiTiet = I("MaChiTiet"),
                MaNhiemVu = I("MaNhiemVu"),
                TenCongViec = S("TenCongViec") ?? "",
                MoTa = S("MoTa"),
                ThuTu = I("ThuTu"),
                TrangThai = I("TrangThai"),
                NgayBatDauDuKien = ND("NgayBatDauDuKien"),
                NgayKetThucDuKien = ND("NgayKetThucDuKien"),
                NgayBatDau = ND("NgayBatDau"),
                NgayHoanThanh = ND("NgayHoanThanh"),
                DaLuuTru = I("DaLuuTru") == 1,
                LyDoLuuTru = S("LyDoLuuTru"),
                NgayLuuTru = ND("NgayLuuTru"),
                NgayTao = ND("NgayTao") ?? DateTime.MinValue,
                NgayCapNhat = ND("NgayCapNhat"),
                MaTaiKhoanCongTy = I("MaTaiKhoanCongTy"),
                MaTaiKhoanSinhVien = I("MaTaiKhoanSinhVien"),
                MaSinhVien = S("MaSinhVien"),
                TenNhanVien = S("TenNhanVien"),
                TenViTri = S("TenViTri"),
                SoLanNop = I("SoLanNop"),
                LanNopGanNhat = ND("LanNopGanNhat")
            };
        }

        // =====================================================
        // 1. DANH SÁCH SUBTASK (dùng view)
        // =====================================================
        public async Task<List<ChiTietNhiemVuModel>> GetByMaNhiemVuAsync(int maNhiemVu, bool includeArchived = false)
        {
            var list = new List<ChiTietNhiemVuModel>();
            string sql = @"SELECT * FROM vw_chitietnhiemvugiaovien WHERE MaNhiemVu = @MaNV";
            if (!includeArchived) sql += " AND DaLuuTru = 0";
            sql += " ORDER BY ThuTu ASC, MaChiTiet ASC";

            using var conn = Connection();
            await conn.OpenAsync();
            using var cmd = new MySqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@MaNV", maNhiemVu);
            using var rd = await cmd.ExecuteReaderAsync();
            while (await rd.ReadAsync()) list.Add(MapCT(rd));
            return list;
        }

        public async Task<ChiTietNhiemVuModel?> GetByMaChiTietAsync(int maChiTiet)
        {
            string sql = @"SELECT * FROM vw_chitietnhiemvugiaovien WHERE MaChiTiet = @MaCT LIMIT 1";
            using var conn = Connection();
            await conn.OpenAsync();
            using var cmd = new MySqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@MaCT", maChiTiet);
            using var rd = await cmd.ExecuteReaderAsync();
            return await rd.ReadAsync() ? MapCT(rd) : null;
        }

        // =====================================================
        // 2. THÊM / SỬA / XÓA SUBTASK
        // =====================================================
        public async Task<int> InsertAsync(ChiTietNhiemVuModel m)
        {
            string sql = @"
                INSERT INTO ChiTietNhiemVu
                    (MaNhiemVu, TenCongViec, MoTa, ThuTu, TrangThai,
                     NgayBatDauDuKien, NgayKetThucDuKien)
                VALUES (@MaNV, @Ten, @MoTa, @ThuTu, @TrangThai, @BatDau, @KetThuc);
                SELECT LAST_INSERT_ID();";

            using var conn = Connection();
            await conn.OpenAsync();
            using var cmd = new MySqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@MaNV", m.MaNhiemVu);
            cmd.Parameters.AddWithValue("@Ten", m.TenCongViec);
            cmd.Parameters.AddWithValue("@MoTa", (object?)m.MoTa ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@ThuTu", m.ThuTu);
            cmd.Parameters.AddWithValue("@TrangThai", m.TrangThai);
            cmd.Parameters.AddWithValue("@BatDau", (object?)m.NgayBatDauDuKien ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@KetThuc", (object?)m.NgayKetThucDuKien ?? DBNull.Value);
            var r = await cmd.ExecuteScalarAsync();
            return Convert.ToInt32(r);
        }

        // UPDATE CÓ LƯU TRẠNG THÁI + NGÀY HOÀN THÀNH + GHI LOG
        public async Task<bool> UpdateAsync(ChiTietNhiemVuModel m, int maCongTy)
        {
            using var conn = Connection();
            await conn.OpenAsync();
            using var tran = conn.BeginTransaction();

            try
            {
                // 1. Kiểm tra quyền và lấy bản ghi cũ
                ChiTietNhiemVuModel? old = null;
                string selectOldSql = @"
                    SELECT ct.* 
                    FROM ChiTietNhiemVu ct
                    INNER JOIN NhiemVu nv ON nv.MaNhiemVu = ct.MaNhiemVu
                    WHERE ct.MaChiTiet = @MaCT 
                      AND nv.MaTaiKhoanCongTy = @MaCTy 
                      AND ct.DaLuuTru = 0";

                using (var get = new MySqlCommand(selectOldSql, conn, tran))
                {
                    get.Parameters.AddWithValue("@MaCT", m.MaChiTiet);
                    get.Parameters.AddWithValue("@MaCTy", maCongTy);
                    using var rd = await get.ExecuteReaderAsync();
                    if (await rd.ReadAsync())
                    {
                        old = new ChiTietNhiemVuModel
                        {
                            MaChiTiet = rd.GetInt32("MaChiTiet"),
                            MaNhiemVu = rd.GetInt32("MaNhiemVu"),
                            TenCongViec = rd.GetString("TenCongViec"),
                            MoTa = rd.IsDBNull(rd.GetOrdinal("MoTa")) ? null : rd.GetString("MoTa"),
                            ThuTu = rd.GetInt32("ThuTu"),
                            TrangThai = rd.GetInt32("TrangThai"),
                            NgayBatDauDuKien = rd.IsDBNull(rd.GetOrdinal("NgayBatDauDuKien")) ? null : rd.GetDateTime("NgayBatDauDuKien"),
                            NgayKetThucDuKien = rd.IsDBNull(rd.GetOrdinal("NgayKetThucDuKien")) ? null : rd.GetDateTime("NgayKetThucDuKien")
                        };
                    }
                    else 
                    { 
                        tran.Rollback(); 
                        return false; 
                    }
                }

                // 2. Cập nhật ChiTietNhiemVu (bao gồm cả TrangThai, NgayBatDau và NgayHoanThanh)
                string updateSql = @"
                    UPDATE ChiTietNhiemVu
                    SET TenCongViec = @Ten,
                        MoTa = @MoTa,
                        ThuTu = @ThuTu,
                        TrangThai = @TrangThai,
                        NgayBatDau = CASE 
                            WHEN @TrangThai IN (1, 2, 3) THEN COALESCE(NgayBatDau, NOW()) 
                            ELSE NgayBatDau 
                        END,
                        NgayHoanThanh = CASE 
                            WHEN @TrangThai = 3 THEN COALESCE(NgayHoanThanh, NOW()) 
                            WHEN @TrangThai < 3 THEN NULL 
                            ELSE NgayHoanThanh 
                        END,
                        NgayBatDauDuKien = @BatDau,
                        NgayKetThucDuKien = @KetThuc,
                        NgayCapNhat = NOW()
                    WHERE MaChiTiet = @MaCT AND DaLuuTru = 0";

                using (var cmd = new MySqlCommand(updateSql, conn, tran))
                {
                    cmd.Parameters.AddWithValue("@Ten", m.TenCongViec);
                    cmd.Parameters.AddWithValue("@MoTa", (object?)m.MoTa ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@ThuTu", m.ThuTu);
                    cmd.Parameters.AddWithValue("@TrangThai", m.TrangThai);
                    cmd.Parameters.AddWithValue("@BatDau", (object?)m.NgayBatDauDuKien ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@KetThuc", (object?)m.NgayKetThucDuKien ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@MaCT", m.MaChiTiet);
                    if (await cmd.ExecuteNonQueryAsync() == 0) 
                    { 
                        tran.Rollback(); 
                        return false; 
                    }
                }

                // 3. Ghi log lịch sử thay đổi (có đầy đủ TrangThaiCu & TrangThaiMoi)
                string logSql = @"
                    INSERT INTO LichSuSuaChiTietNhiemVu
                        (MaChiTiet, MaTaiKhoanCongTy, TenCongViecCu, TenCongViecMoi,
                         MoTaCu, MoTaMoi, ThuTuCu, ThuTuMoi,
                         NgayBatDauDuKienCu, NgayBatDauDuKienMoi,
                         NgayKetThucDuKienCu, NgayKetThucDuKienMoi,
                         TrangThaiCu, TrangThaiMoi, GhiChuThayDoi)
                    VALUES (@MaCT, @MaCTy, @TenCu, @TenMoi, @MoTaCu, @MoTaMoi,
                            @ThuTuCu, @ThuTuMoi, @BatDauCu, @BatDauMoi,
                            @KetThucCu, @KetThucMoi,
                            @TrangThaiCu, @TrangThaiMoi, @GhiChu)";

                using (var log = new MySqlCommand(logSql, conn, tran))
                {
                    log.Parameters.AddWithValue("@MaCT", m.MaChiTiet);
                    log.Parameters.AddWithValue("@MaCTy", maCongTy);
                    log.Parameters.AddWithValue("@TenCu", (object?)old!.TenCongViec ?? DBNull.Value);
                    log.Parameters.AddWithValue("@TenMoi", m.TenCongViec);
                    log.Parameters.AddWithValue("@MoTaCu", (object?)old.MoTa ?? DBNull.Value);
                    log.Parameters.AddWithValue("@MoTaMoi", (object?)m.MoTa ?? DBNull.Value);
                    log.Parameters.AddWithValue("@ThuTuCu", old.ThuTu);
                    log.Parameters.AddWithValue("@ThuTuMoi", m.ThuTu);
                    log.Parameters.AddWithValue("@BatDauCu", (object?)old.NgayBatDauDuKien ?? DBNull.Value);
                    log.Parameters.AddWithValue("@BatDauMoi", (object?)m.NgayBatDauDuKien ?? DBNull.Value);
                    log.Parameters.AddWithValue("@KetThucCu", (object?)old.NgayKetThucDuKien ?? DBNull.Value);
                    log.Parameters.AddWithValue("@KetThucMoi", (object?)m.NgayKetThucDuKien ?? DBNull.Value);
                    log.Parameters.AddWithValue("@TrangThaiCu", old.TrangThai);
                    log.Parameters.AddWithValue("@TrangThaiMoi", m.TrangThai);
                    log.Parameters.AddWithValue("@GhiChu", "Công ty cập nhật công việc con");
                    await log.ExecuteNonQueryAsync();
                }

                tran.Commit();
                return true;
            }
            catch 
            { 
                tran.Rollback(); 
                throw; 
            }
        }

              public async Task<bool> DeleteAsync(int maChiTiet, int maCongTy)
        {
            using var conn = Connection();
            await conn.OpenAsync();
            using var tran = await conn.BeginTransactionAsync();

            try
            {
                // 1. Xóa tệp đính kèm của các báo cáo thuộc công việc con này
                string sqlTep = @"
                    DELETE t FROM TepBaoCaoNhiemVu t
                    INNER JOIN BaoCaoChiTietNhiemVu bc ON bc.MaBaoCao = t.MaBaoCao
                    INNER JOIN ChiTietNhiemVu ct ON ct.MaChiTiet = bc.MaChiTiet
                    INNER JOIN NhiemVu nv ON nv.MaNhiemVu = ct.MaNhiemVu
                    WHERE ct.MaChiTiet = @MaCT AND nv.MaTaiKhoanCongTy = @MaCTy";
                using (var cmd = new MySqlCommand(sqlTep, conn, tran))
                {
                    cmd.Parameters.AddWithValue("@MaCT", maChiTiet);
                    cmd.Parameters.AddWithValue("@MaCTy", maCongTy);
                    await cmd.ExecuteNonQueryAsync();
                }

                // 2. Xóa phản hồi báo cáo thuộc công việc con này
                string sqlPhanHoi = @"
                    DELETE ph FROM PhanHoiBaoCaoNhiemVu ph
                    INNER JOIN BaoCaoChiTietNhiemVu bc ON bc.MaBaoCao = ph.MaBaoCao
                    INNER JOIN ChiTietNhiemVu ct ON ct.MaChiTiet = bc.MaChiTiet
                    INNER JOIN NhiemVu nv ON nv.MaNhiemVu = ct.MaNhiemVu
                    WHERE ct.MaChiTiet = @MaCT AND nv.MaTaiKhoanCongTy = @MaCTy";
                using (var cmd = new MySqlCommand(sqlPhanHoi, conn, tran))
                {
                    cmd.Parameters.AddWithValue("@MaCT", maChiTiet);
                    cmd.Parameters.AddWithValue("@MaCTy", maCongTy);
                    await cmd.ExecuteNonQueryAsync();
                }

                // 3. Xóa các báo cáo thuộc công việc con này
                string sqlBaoCao = @"
                    DELETE bc FROM BaoCaoChiTietNhiemVu bc
                    INNER JOIN ChiTietNhiemVu ct ON ct.MaChiTiet = bc.MaChiTiet
                    INNER JOIN NhiemVu nv ON nv.MaNhiemVu = ct.MaNhiemVu
                    WHERE ct.MaChiTiet = @MaCT AND nv.MaTaiKhoanCongTy = @MaCTy";
                using (var cmd = new MySqlCommand(sqlBaoCao, conn, tran))
                {
                    cmd.Parameters.AddWithValue("@MaCT", maChiTiet);
                    cmd.Parameters.AddWithValue("@MaCTy", maCongTy);
                    await cmd.ExecuteNonQueryAsync();
                }

                // 4. Xóa lịch sử sửa đổi của công việc con này
                string sqlLichSu = @"
                    DELETE ls FROM LichSuSuaChiTietNhiemVu ls
                    INNER JOIN ChiTietNhiemVu ct ON ct.MaChiTiet = ls.MaChiTiet
                    INNER JOIN NhiemVu nv ON nv.MaNhiemVu = ct.MaNhiemVu
                    WHERE ct.MaChiTiet = @MaCT AND nv.MaTaiKhoanCongTy = @MaCTy";
                using (var cmd = new MySqlCommand(sqlLichSu, conn, tran))
                {
                    cmd.Parameters.AddWithValue("@MaCT", maChiTiet);
                    cmd.Parameters.AddWithValue("@MaCTy", maCongTy);
                    await cmd.ExecuteNonQueryAsync();
                }

                // 5. Cuối cùng, xóa chính công việc con (ChiTietNhiemVu)
                string sqlChiTiet = @"
                    DELETE ct 
                    FROM ChiTietNhiemVu ct
                    INNER JOIN NhiemVu nv ON nv.MaNhiemVu = ct.MaNhiemVu
                    WHERE ct.MaChiTiet = @MaCT 
                      AND nv.MaTaiKhoanCongTy = @MaCTy";
                int affectedRows = 0;
                using (var cmd = new MySqlCommand(sqlChiTiet, conn, tran))
                {
                    cmd.Parameters.AddWithValue("@MaCT", maChiTiet);
                    cmd.Parameters.AddWithValue("@MaCTy", maCongTy);
                    affectedRows = await cmd.ExecuteNonQueryAsync();
                }

                await tran.CommitAsync();
                return affectedRows > 0;
            }
            catch
            {
                await tran.RollbackAsync();
                throw;
            }
        }
        // =====================================================
        // 3. LUỒNG 1 — SINH VIÊN GỬI BÁO CÁO
        // =====================================================
        public async Task<int> SinhVienGuiBaoCaoAsync(
            int maChiTiet, string noiDung, List<IFormFile>? files)
        {
            using var conn = Connection();
            await conn.OpenAsync();
            using var tran = conn.BeginTransaction();

            try
            {
                int lanGui = 1;
                using (var get = new MySqlCommand(
                    "SELECT COALESCE(MAX(LanGui),0)+1 FROM BaoCaoChiTietNhiemVu WHERE MaChiTiet=@MaCT",
                    conn, tran))
                {
                    get.Parameters.AddWithValue("@MaCT", maChiTiet);
                    lanGui = Convert.ToInt32(await get.ExecuteScalarAsync());
                }

                int maBaoCao;
                using (var cmd = new MySqlCommand(@"
                    INSERT INTO BaoCaoChiTietNhiemVu (MaChiTiet, LanGui, NoiDungBaoCao, TrangThai)
                    VALUES (@MaCT, @Lan, @NoiDung, 2);
                    SELECT LAST_INSERT_ID();", conn, tran))
                {
                    cmd.Parameters.AddWithValue("@MaCT", maChiTiet);
                    cmd.Parameters.AddWithValue("@Lan", lanGui);
                    cmd.Parameters.AddWithValue("@NoiDung", noiDung);
                    maBaoCao = Convert.ToInt32(await cmd.ExecuteScalarAsync());
                }

                using (var upd = new MySqlCommand(@"
                    UPDATE ChiTietNhiemVu
                    SET TrangThai=2,
                        NgayBatDau = COALESCE(NgayBatDau, NOW())
                    WHERE MaChiTiet=@MaCT", conn, tran))
                {
                    upd.Parameters.AddWithValue("@MaCT", maChiTiet);
                    await upd.ExecuteNonQueryAsync();
                }

                if (files != null && files.Count > 0)
                {
                    string folder = Path.Combine(_webRoot, "uploads", "baocao", maBaoCao.ToString());
                    Directory.CreateDirectory(folder);

                    foreach (var f in files)
                    {
                        if (f.Length == 0) continue;
                        string ext = Path.GetExtension(f.FileName);
                        string name = $"{Guid.NewGuid():N}{ext}";
                        string full = Path.Combine(folder, name);

                        using (var fs = new FileStream(full, FileMode.Create))
                            await f.CopyToAsync(fs);

                        string relPath = $"/uploads/baocao/{maBaoCao}/{name}";
                        string loaiTep = (f.ContentType ?? "").StartsWith("image/") ? "ANH" : "FILE";

                        using var ins = new MySqlCommand(@"
                            INSERT INTO TepBaoCaoNhiemVu
                                (MaBaoCao, LoaiTep, TenTep, DuongDan, LoaiMime, KichThuoc)
                            VALUES (@MaBC, @Loai, @Ten, @Path, @Mime, @Size)", conn, tran);
                        ins.Parameters.AddWithValue("@MaBC", maBaoCao);
                        ins.Parameters.AddWithValue("@Loai", loaiTep);
                        ins.Parameters.AddWithValue("@Ten", f.FileName);
                        ins.Parameters.AddWithValue("@Path", relPath);
                        ins.Parameters.AddWithValue("@Mime", (object?)f.ContentType ?? DBNull.Value);
                        ins.Parameters.AddWithValue("@Size", f.Length);
                        await ins.ExecuteNonQueryAsync();
                    }
                }

                tran.Commit();
                return maBaoCao;
            }
            catch { tran.Rollback(); throw; }
        }

        // =====================================================
        // 4. LUỒNG 2 — CÔNG TY PHẢN HỒI BÁO CÁO
        // =====================================================
        public async Task<bool> CongTyPhanHoiAsync(
            int maBaoCao, int maCongTy, string noiDung, int trangThai)
        {
            using var conn = Connection();
            await conn.OpenAsync();
            using var tran = conn.BeginTransaction();

            try
            {
                int maChiTiet;
                using (var check = new MySqlCommand(@"
                    SELECT bc.MaChiTiet
                    FROM BaoCaoChiTietNhiemVu bc
                    INNER JOIN ChiTietNhiemVu ct ON ct.MaChiTiet = bc.MaChiTiet
                    INNER JOIN NhiemVu nv ON nv.MaNhiemVu = ct.MaNhiemVu
                    WHERE bc.MaBaoCao = @MaBC AND nv.MaTaiKhoanCongTy = @MaCT
                    LIMIT 1", conn, tran))
                {
                    check.Parameters.AddWithValue("@MaBC", maBaoCao);
                    check.Parameters.AddWithValue("@MaCT", maCongTy);
                    var r = await check.ExecuteScalarAsync();
                    if (r == null || r == DBNull.Value) { tran.Rollback(); return false; }
                    maChiTiet = Convert.ToInt32(r);
                }

                using (var cmd = new MySqlCommand(@"
                    INSERT INTO PhanHoiBaoCaoNhiemVu
                        (MaBaoCao, MaTaiKhoanCongTy, NoiDungPhanHoi, TrangThai)
                    VALUES (@MaBC, @MaCT, @NoiDung, @TrangThai)
                    ON DUPLICATE KEY UPDATE
                        NoiDungPhanHoi=@NoiDung,
                        TrangThai=@TrangThai,
                        NgayPhanHoi=NOW()", conn, tran))
                {
                    cmd.Parameters.AddWithValue("@MaBC", maBaoCao);
                    cmd.Parameters.AddWithValue("@MaCT", maCongTy);
                    cmd.Parameters.AddWithValue("@NoiDung", noiDung);
                    cmd.Parameters.AddWithValue("@TrangThai", trangThai);
                    await cmd.ExecuteNonQueryAsync();
                }

                using (var cmd = new MySqlCommand(@"
                    UPDATE BaoCaoChiTietNhiemVu
                    SET TrangThai=@TrangThai, NgayDanhGia=NOW()
                    WHERE MaBaoCao=@MaBC", conn, tran))
                {
                    cmd.Parameters.AddWithValue("@TrangThai", trangThai);
                    cmd.Parameters.AddWithValue("@MaBC", maBaoCao);
                    await cmd.ExecuteNonQueryAsync();
                }

                if (trangThai == 3)
                {
                    using var cmd = new MySqlCommand(@"
                        UPDATE ChiTietNhiemVu
                        SET TrangThai = 3, NgayHoanThanh = NOW()
                        WHERE MaChiTiet = @MaCT", conn, tran);
                    cmd.Parameters.AddWithValue("@MaCT", maChiTiet);
                    await cmd.ExecuteNonQueryAsync();
                }
                else if (trangThai == 4)
                {
                    using var cmd = new MySqlCommand(@"
                        UPDATE ChiTietNhiemVu 
                        SET TrangThai = 4 
                        WHERE MaChiTiet = @MaCT", conn, tran);
                    cmd.Parameters.AddWithValue("@MaCT", maChiTiet);
                    await cmd.ExecuteNonQueryAsync();
                }

                tran.Commit();
                return true;
            }
            catch { tran.Rollback(); throw; }
        }

        public async Task<(string tenNhiemVu, string tenCongViec, string tenDangNhap)> LayThongTinCongViecTheoBaoCaoAsync(int maBaoCao)
        {
            try
            {
                using var conn = Connection();
                await conn.OpenAsync();
                using var cmd = new MySqlCommand(@"
                    SELECT nv.TieuDe, ct.TenCongViec, COALESCE(tk.TenDangNhap, '') AS TenDangNhap
                    FROM BaoCaoChiTietNhiemVu bc
                    INNER JOIN ChiTietNhiemVu ct ON ct.MaChiTiet = bc.MaChiTiet
                    INNER JOIN NhiemVu nv ON nv.MaNhiemVu = ct.MaNhiemVu
                    LEFT JOIN NhanVienThucTap nvtt ON nvtt.MaNhanVienThucTap = nv.MaNhanVienThucTap
                    LEFT JOIN NopHoSo hs ON hs.MaNopHoSo = nvtt.MaNopHoSo
                    LEFT JOIN TaiKhoanSinhVien tk ON tk.MaTaiKhoanSinhVien = hs.MaTaiKhoanSinhVien
                    WHERE bc.MaBaoCao = @MaBC
                    LIMIT 1", conn);
                cmd.Parameters.AddWithValue("@MaBC", maBaoCao);
                using var rd = await cmd.ExecuteReaderAsync();
                if (await rd.ReadAsync())
                {
                    return (
                        rd["TieuDe"]?.ToString() ?? "",
                        rd["TenCongViec"]?.ToString() ?? "",
                        rd["TenDangNhap"]?.ToString() ?? ""
                    );
                }
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine("LAY_TT_CONG_VIEC: " + ex.Message);
            }
            return ("", "", "");
        }

        public async Task<string> LayTenDangNhapTheoNhiemVuHoacChiTietAsync(int maNhiemVu, int maChiTiet)
        {
            try
            {
                using var conn = Connection();
                await conn.OpenAsync();
                string sql = maNhiemVu > 0
                    ? @"SELECT COALESCE(tk.TenDangNhap, '') FROM NhiemVu nv
                        INNER JOIN NhanVienThucTap nvtt ON nvtt.MaNhanVienThucTap = nv.MaNhanVienThucTap
                        INNER JOIN NopHoSo hs ON hs.MaNopHoSo = nvtt.MaNopHoSo
                        INNER JOIN TaiKhoanSinhVien tk ON tk.MaTaiKhoanSinhVien = hs.MaTaiKhoanSinhVien
                        WHERE nv.MaNhiemVu = @Id LIMIT 1"
                    : @"SELECT COALESCE(tk.TenDangNhap, '') FROM ChiTietNhiemVu ct
                        INNER JOIN NhiemVu nv ON nv.MaNhiemVu = ct.MaNhiemVu
                        INNER JOIN NhanVienThucTap nvtt ON nvtt.MaNhanVienThucTap = nv.MaNhanVienThucTap
                        INNER JOIN NopHoSo hs ON hs.MaNopHoSo = nvtt.MaNopHoSo
                        INNER JOIN TaiKhoanSinhVien tk ON tk.MaTaiKhoanSinhVien = hs.MaTaiKhoanSinhVien
                        WHERE ct.MaChiTiet = @Id LIMIT 1";
                using var cmd = new MySqlCommand(sql, conn);
                cmd.Parameters.AddWithValue("@Id", maNhiemVu > 0 ? maNhiemVu : maChiTiet);
                var result = await cmd.ExecuteScalarAsync();
                return result?.ToString() ?? "";
            }
            catch
            {
                return "";
            }
        }

        // =====================================================
        // 5. LẤY BÁO CÁO + PHẢN HỒI + TỆP
        // =====================================================
        public async Task<List<BaoCaoModel>> GetBaoCaoByChiTietAsync(int maChiTiet)
        {
            var list = new List<BaoCaoModel>();
            string sql = @"
                SELECT * FROM vw_baocaonhiemvudaydu
                WHERE MaChiTiet = @MaCT
                ORDER BY LanGui DESC";

            using var conn = Connection();
            await conn.OpenAsync();

            using (var cmd = new MySqlCommand(sql, conn))
            {
                cmd.Parameters.AddWithValue("@MaCT", maChiTiet);
                using var rd = await cmd.ExecuteReaderAsync();
                while (await rd.ReadAsync())
                {
                    list.Add(new BaoCaoModel
                    {
                        MaBaoCao = Convert.ToInt32(rd["MaBaoCao"]),
                        MaChiTiet = Convert.ToInt32(rd["MaChiTiet"]),
                        LanGui = Convert.ToInt32(rd["LanGui"]),
                        NoiDungBaoCao = rd["NoiDungBaoCao"]?.ToString() ?? "",
                        NgayGui = Convert.ToDateTime(rd["NgayGui"]),
                        TrangThai = Convert.ToInt32(rd["TrangThaiBaoCao"]),
                        NgayDanhGia = rd["NgayDanhGia"] == DBNull.Value ? null : Convert.ToDateTime(rd["NgayDanhGia"]),
                        MaNhiemVu = Convert.ToInt32(rd["MaNhiemVu"]),
                        TenCongViec = rd["TenCongViec"]?.ToString(),
                        TrangThaiChiTiet = Convert.ToInt32(rd["TrangThaiChiTiet"]),
                        MaTaiKhoanCongTy = Convert.ToInt32(rd["MaTaiKhoanCongTy"]),
                        MaNhanVienThucTap = Convert.ToInt32(rd["MaNhanVienThucTap"]),
                        TenNhiemVu = rd["TenNhiemVu"]?.ToString(),
                        MaPhanHoi = rd["MaPhanHoi"] == DBNull.Value ? null : Convert.ToInt32(rd["MaPhanHoi"]),
                        NoiDungPhanHoi = rd["NoiDungPhanHoi"]?.ToString(),
                        KetQuaDanhGia = rd["KetQuaDanhGia"] == DBNull.Value ? null : Convert.ToInt32(rd["KetQuaDanhGia"]),
                        NgayPhanHoi = rd["NgayPhanHoi"] == DBNull.Value ? null : Convert.ToDateTime(rd["NgayPhanHoi"]),
                        SoTepDinhKem = Convert.ToInt32(rd["SoTepDinhKem"])
                    });
                }
            }

            foreach (var bc in list)
            {
                using var cmd = new MySqlCommand(
                    "SELECT * FROM TepBaoCaoNhiemVu WHERE MaBaoCao = @MaBC", conn);
                cmd.Parameters.AddWithValue("@MaBC", bc.MaBaoCao);
                using var rd = await cmd.ExecuteReaderAsync();
                while (await rd.ReadAsync())
                {
                    bc.TepDinhKem.Add(new TepBaoCaoModel
                    {
                        MaTep = Convert.ToInt32(rd["MaTep"]),
                        MaBaoCao = bc.MaBaoCao,
                        LoaiTep = rd["LoaiTep"]?.ToString() ?? "FILE",
                        TenTep = rd["TenTep"]?.ToString(),
                        DuongDan = rd["DuongDan"]?.ToString() ?? "",
                        LoaiMime = rd["LoaiMime"]?.ToString(),
                        KichThuoc = rd["KichThuoc"] == DBNull.Value ? null : Convert.ToInt64(rd["KichThuoc"]),
                        NgayThem = Convert.ToDateTime(rd["NgayThem"])
                    });
                }
            }

            return list;
        }
    }
}
