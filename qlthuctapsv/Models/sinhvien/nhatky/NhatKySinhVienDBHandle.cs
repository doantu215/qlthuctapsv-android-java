using System;
using System.Collections.Generic;
using System.Data;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using MySqlConnector;

namespace qlthuctapsv.Models.sinhvien.nhatky
{
    public class NhatKySinhVienDBHandle
    {
        private readonly string connectionString;

        public NhatKySinhVienDBHandle(IConfiguration configuration)
        {
            connectionString = configuration.GetConnectionString("KetNoiSQL")
                ?? throw new InvalidOperationException("Không tìm thấy KetNoiSQL");
        }

        private MySqlConnection Connection() => new MySqlConnection(connectionString);

        public async Task<List<NhatKySinhVienModel>> LayDanhSachNhatKyAsync(
            string tenDangNhap, string? tuKhoa, DateTime? tuNgay, DateTime? denNgay, int? loaiNhatKy, int? trangThai)
        {
            var list = new List<NhatKySinhVienModel>();
            string sql = @"
                SELECT * FROM vw_nhatkythuctap_daydu 
                WHERE LOWER(TRIM(TenDangNhapSinhVien)) = LOWER(TRIM(@TenDangNhap))";

            if (!string.IsNullOrWhiteSpace(tuKhoa))
            {
                sql += @" AND (LOWER(TieuDe) LIKE @TuKhoa 
                             OR LOWER(NoiDung) LIKE @TuKhoa 
                             OR LOWER(COALESCE(TenNhiemVu, '')) LIKE @TuKhoa
                             OR LOWER(COALESCE(TenDanhMuc, '')) LIKE @TuKhoa
                             OR LOWER(COALESCE(TenCongTy, '')) LIKE @TuKhoa)";
            }

            if (tuNgay.HasValue)
            {
                sql += " AND NgayThucHien >= @TuNgay";
            }

            if (denNgay.HasValue)
            {
                sql += " AND NgayThucHien <= @DenNgay";
            }

            if (loaiNhatKy.HasValue && loaiNhatKy.Value > 0)
            {
                sql += " AND LoaiNhatKy = @LoaiNhatKy";
            }

            if (trangThai.HasValue && trangThai.Value >= 0)
            {
                sql += " AND TrangThai = @TrangThai";
            }

            sql += " ORDER BY NgayThucHien DESC, MaNhatKy DESC";

            using var conn = Connection();
            await conn.OpenAsync();
            using var cmd = new MySqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@TenDangNhap", tenDangNhap.Trim());

            if (!string.IsNullOrWhiteSpace(tuKhoa))
            {
                cmd.Parameters.AddWithValue("@TuKhoa", $"%{tuKhoa.Trim().ToLower()}%");
            }
            if (tuNgay.HasValue)
            {
                cmd.Parameters.AddWithValue("@TuNgay", tuNgay.Value.Date);
            }
            if (denNgay.HasValue)
            {
                cmd.Parameters.AddWithValue("@DenNgay", denNgay.Value.Date);
            }
            if (loaiNhatKy.HasValue && loaiNhatKy.Value > 0)
            {
                cmd.Parameters.AddWithValue("@LoaiNhatKy", loaiNhatKy.Value);
            }
            if (trangThai.HasValue && trangThai.Value >= 0)
            {
                cmd.Parameters.AddWithValue("@TrangThai", trangThai.Value);
            }

            using var rd = await cmd.ExecuteReaderAsync();
            while (await rd.ReadAsync())
            {
                list.Add(DocNhatKy(rd));
            }

            return list;
        }

        private static bool _daKiemTraCotNguoiTaoDanhMuc = false;

        private async Task EnsureDanhMucOwnerColumnAsync(MySqlConnection conn)
        {
            if (_daKiemTraCotNguoiTaoDanhMuc) return;
            try
            {
                string checkSql = @"SELECT COUNT(*) FROM INFORMATION_SCHEMA.COLUMNS 
                                    WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = 'DanhMucNhatKy' AND COLUMN_NAME = 'TenDangNhapNguoiTao'";
                using var checkCmd = new MySqlCommand(checkSql, conn);
                var count = Convert.ToInt32(await checkCmd.ExecuteScalarAsync());
                if (count == 0)
                {
                    using var alterCmd = new MySqlCommand("ALTER TABLE DanhMucNhatKy ADD COLUMN TenDangNhapNguoiTao VARCHAR(100) NULL", conn);
                    await alterCmd.ExecuteNonQueryAsync();
                }
                _daKiemTraCotNguoiTaoDanhMuc = true;
            }
            catch
            {
            }
        }

        public async Task<List<DanhMucNhatKyModel>> LayDanhSachDanhMucAsync(string? tenDangNhap = null)
        {
            var list = new List<DanhMucNhatKyModel>();
            if (string.IsNullOrWhiteSpace(tenDangNhap)) return list;

            using var conn = Connection();
            await conn.OpenAsync();
            await EnsureDanhMucOwnerColumnAsync(conn);

            string sql = @"SELECT MaDanhMucNhatKy, TenDanhMuc, MoTa, LoaiDanhMuc, TrangThai
                           FROM DanhMucNhatKy
                           WHERE TrangThai = 1 AND LoaiDanhMuc IN (0, 2)
                             AND LOWER(TenDangNhapNguoiTao) = LOWER(@TenDangNhap)
                           ORDER BY MaDanhMucNhatKy ASC";

            using var cmd = new MySqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@TenDangNhap", tenDangNhap.Trim());
            using var rd = await cmd.ExecuteReaderAsync();
            while (await rd.ReadAsync())
            {
                list.Add(new DanhMucNhatKyModel
                {
                    MaDanhMucNhatKy = Convert.ToInt32(rd["MaDanhMucNhatKy"]),
                    TenDanhMuc = rd["TenDanhMuc"]?.ToString() ?? "",
                    MoTa = rd["MoTa"]?.ToString(),
                    LoaiDanhMuc = Convert.ToInt32(rd["LoaiDanhMuc"]),
                    TrangThai = Convert.ToInt32(rd["TrangThai"])
                });
            }

            return list;
        }

        public async Task<List<NhiemVuChonModel>> LayDanhSachNhiemVuChinhAsync(string tenDangNhap)
        {
            var list = new List<NhiemVuChonModel>();
            string sql = @"
                SELECT DISTINCT 
                    nv.MaNhiemVu, 
                    nv.TieuDe AS TenNhiemVu, 
                    nv.HanHoanThanh AS HanHoanThanhNhiemVu, 
                    nv.MaTaiKhoanCongTy, 
                    nv.MaNhanVienThucTap,
                    cty.TenCongTy
                FROM NhiemVu nv
                INNER JOIN NhanVienThucTap nvt ON nv.MaNhanVienThucTap = nvt.MaNhanVienThucTap
                INNER JOIN NopHoSo hs ON nvt.MaNopHoSo = hs.MaNopHoSo
                INNER JOIN TaiKhoanSinhVien sv ON hs.MaTaiKhoanSinhVien = sv.MaTaiKhoanSinhVien
                LEFT JOIN TaiKhoanCongTy cty ON nv.MaTaiKhoanCongTy = cty.MaTaiKhoanCongTy
                WHERE (LOWER(TRIM(sv.TenDangNhap)) = LOWER(TRIM(@TenDangNhap)) OR LOWER(TRIM(sv.Email)) = LOWER(TRIM(@TenDangNhap)))
                  AND nv.DaLuuTru = 0
                ORDER BY nv.HanHoanThanh DESC, nv.MaNhiemVu DESC";

            using var conn = Connection();
            await conn.OpenAsync();
            using var cmd = new MySqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@TenDangNhap", tenDangNhap.Trim());

            using var rd = await cmd.ExecuteReaderAsync();
            while (await rd.ReadAsync())
            {
                list.Add(new NhiemVuChonModel
                {
                    MaNhiemVu = Convert.ToInt32(rd["MaNhiemVu"]),
                    TenNhiemVu = rd["TenNhiemVu"]?.ToString() ?? "",
                    HanHoanThanh = rd["HanHoanThanhNhiemVu"] == DBNull.Value ? null : Convert.ToDateTime(rd["HanHoanThanhNhiemVu"]),
                    MaTaiKhoanCongTy = rd["MaTaiKhoanCongTy"] == DBNull.Value ? null : Convert.ToInt32(rd["MaTaiKhoanCongTy"]),
                    MaNhanVienThucTap = rd["MaNhanVienThucTap"] == DBNull.Value ? null : Convert.ToInt32(rd["MaNhanVienThucTap"]),
                    TenCongTy = rd["TenCongTy"]?.ToString()
                });
            }

            return list;
        }

        public async Task<List<ChiTietNhiemVuChonModel>> LayDanhSachNhiemVuConAsync(int maNhiemVu)
        {
            var list = new List<ChiTietNhiemVuChonModel>();
            string sql = @"
                SELECT MaChiTiet, MaNhiemVu, TenCongViec, NgayKetThucDuKien, TrangThai 
                FROM ChiTietNhiemVu 
                WHERE MaNhiemVu = @MaNhiemVu AND DaLuuTru = 0
                ORDER BY ThuTu ASC, MaChiTiet ASC";

            using var conn = Connection();
            await conn.OpenAsync();
            using var cmd = new MySqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@MaNhiemVu", maNhiemVu);

            using var rd = await cmd.ExecuteReaderAsync();
            while (await rd.ReadAsync())
            {
                list.Add(new ChiTietNhiemVuChonModel
                {
                    MaChiTiet = Convert.ToInt32(rd["MaChiTiet"]),
                    MaNhiemVu = Convert.ToInt32(rd["MaNhiemVu"]),
                    TenCongViec = rd["TenCongViec"]?.ToString() ?? "",
                    NgayKetThucDuKien = rd["NgayKetThucDuKien"] == DBNull.Value ? null : Convert.ToDateTime(rd["NgayKetThucDuKien"]),
                    TrangThai = Convert.ToInt32(rd["TrangThai"])
                });
            }

            return list;
        }

        public async Task<NhatKySinhVienModel?> LayChiTietNhatKyAsync(int maNhatKy)
        {
            NhatKySinhVienModel? item = null;
            string sql = "SELECT * FROM vw_nhatkythuctap_daydu WHERE MaNhatKy = @MaNhatKy";

            using var conn = Connection();
            await conn.OpenAsync();
            using (var cmd = new MySqlCommand(sql, conn))
            {
                cmd.Parameters.AddWithValue("@MaNhatKy", maNhatKy);
                using var rd = await cmd.ExecuteReaderAsync();
                if (await rd.ReadAsync())
                {
                    item = DocNhatKy(rd);
                }
            }

            if (item != null)
            {
                item.DanhSachTep = await LayDanhSachTepAsync(conn, maNhatKy);
            }

            return item;
        }

        public async Task<List<TepNhatKyModel>> LayDanhSachTepAsync(MySqlConnection conn, int maNhatKy)
        {
            var list = new List<TepNhatKyModel>();
            string sql = "SELECT MaTep, MaNhatKy, LoaiTep, TenTep, DuongDan, LoaiMime, KichThuoc FROM TepDinhKemNhatKy WHERE MaNhatKy = @MaNhatKy ORDER BY MaTep ASC";

            using var cmd = new MySqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@MaNhatKy", maNhatKy);
            using var rd = await cmd.ExecuteReaderAsync();
            while (await rd.ReadAsync())
            {
                list.Add(new TepNhatKyModel
                {
                    MaTep = Convert.ToInt32(rd["MaTep"]),
                    MaNhatKy = Convert.ToInt32(rd["MaNhatKy"]),
                    LoaiTep = rd["LoaiTep"]?.ToString() ?? "ANH",
                    TenTep = rd["TenTep"]?.ToString(),
                    DuongDan = rd["DuongDan"]?.ToString() ?? "",
                    LoaiMime = rd["LoaiMime"]?.ToString(),
                    KichThuoc = rd["KichThuoc"] == DBNull.Value ? null : Convert.ToInt64(rd["KichThuoc"])
                });
            }

            return list;
        }

        public async Task<int> LayMaSinhVienTheoTenDangNhapAsync(string tenDangNhap)
        {
            string sql = "SELECT MaTaiKhoanSinhVien FROM TaiKhoanSinhVien WHERE LOWER(TRIM(TenDangNhap)) = LOWER(TRIM(@TenDangNhap))";
            using var conn = Connection();
            await conn.OpenAsync();
            using var cmd = new MySqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@TenDangNhap", tenDangNhap.Trim());
            var res = await cmd.ExecuteScalarAsync();
            return res != null ? Convert.ToInt32(res) : 0;
        }

        public async Task<Tuple<int?, int?>> LayThongTinThucTapAsync(int maSinhVien, int? maNhiemVu)
        {
            int? maNhanVienThucTap = null;
            int? maTaiKhoanCongTy = null;

            if (maNhiemVu.HasValue && maNhiemVu.Value > 0)
            {
                string sqlNV = "SELECT MaNhanVienThucTap, MaTaiKhoanCongTy FROM NhiemVu WHERE MaNhiemVu = @MaNhiemVu";
                using var conn = Connection();
                await conn.OpenAsync();
                using var cmd = new MySqlCommand(sqlNV, conn);
                cmd.Parameters.AddWithValue("@MaNhiemVu", maNhiemVu.Value);
                using var rd = await cmd.ExecuteReaderAsync();
                if (await rd.ReadAsync())
                {
                    maNhanVienThucTap = rd["MaNhanVienThucTap"] == DBNull.Value ? null : Convert.ToInt32(rd["MaNhanVienThucTap"]);
                    maTaiKhoanCongTy = rd["MaTaiKhoanCongTy"] == DBNull.Value ? null : Convert.ToInt32(rd["MaTaiKhoanCongTy"]);
                    return Tuple.Create(maNhanVienThucTap, maTaiKhoanCongTy);
                }
            }

            string sqlTT = @"
                SELECT nvt.MaNhanVienThucTap, td.MaTaiKhoanCongTy 
                FROM NhanVienThucTap nvt
                INNER JOIN NopHoSo hs ON nvt.MaNopHoSo = hs.MaNopHoSo
                INNER JOIN TinTuyenDung td ON hs.MaTinTuyenDung = td.MaTinTuyenDung
                WHERE hs.MaTaiKhoanSinhVien = @MaSinhVien AND nvt.TrangThaiThucTap = 1
                ORDER BY nvt.MaNhanVienThucTap DESC LIMIT 1";

            using (var conn = Connection())
            {
                await conn.OpenAsync();
                using var cmd = new MySqlCommand(sqlTT, conn);
                cmd.Parameters.AddWithValue("@MaSinhVien", maSinhVien);
                using var rd = await cmd.ExecuteReaderAsync();
                if (await rd.ReadAsync())
                {
                    maNhanVienThucTap = rd["MaNhanVienThucTap"] == DBNull.Value ? null : Convert.ToInt32(rd["MaNhanVienThucTap"]);
                    maTaiKhoanCongTy = rd["MaTaiKhoanCongTy"] == DBNull.Value ? null : Convert.ToInt32(rd["MaTaiKhoanCongTy"]);
                }
            }

            return Tuple.Create(maNhanVienThucTap, maTaiKhoanCongTy);
        }

        public async Task<int> ThemNhatKyAsync(NhatKySinhVienModel model, List<TepNhatKyModel> dsTep)
        {
            using var conn = Connection();
            await conn.OpenAsync();
            using var trans = await conn.BeginTransactionAsync();

            try
            {
                string sql = @"
                    INSERT INTO NhatKyThucTap (
                        MaTaiKhoanSinhVien, MaNhanVienThucTap, MaTaiKhoanCongTy, MaDanhMucNhatKy,
                        LoaiNhatKy, MaNhiemVu, MaChiTiet, TieuDe, NoiDung, KetQuaDatDuoc,
                        KhoKhanGiaiPhap, NgayThucHien, GioBatDau, GioKetThuc, SoGioLamViec,
                        DiaDiemLamViec, TrangThai
                    ) VALUES (
                        @MaTaiKhoanSinhVien, @MaNhanVienThucTap, @MaTaiKhoanCongTy, @MaDanhMucNhatKy,
                        @LoaiNhatKy, @MaNhiemVu, @MaChiTiet, @TieuDe, @NoiDung, @KetQuaDatDuoc,
                        @KhoKhanGiaiPhap, @NgayThucHien, @GioBatDau, @GioKetThuc, @SoGioLamViec,
                        @DiaDiemLamViec, @TrangThai
                    );
                    SELECT LAST_INSERT_ID();";

                int maNhatKyMoi = 0;
                using (var cmd = new MySqlCommand(sql, conn, trans))
                {
                    cmd.Parameters.AddWithValue("@MaTaiKhoanSinhVien", model.MaTaiKhoanSinhVien);
                    cmd.Parameters.AddWithValue("@MaNhanVienThucTap", (object?)model.MaNhanVienThucTap ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@MaTaiKhoanCongTy", (object?)model.MaTaiKhoanCongTy ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@MaDanhMucNhatKy", (object?)model.MaDanhMucNhatKy ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@LoaiNhatKy", model.LoaiNhatKy);
                    cmd.Parameters.AddWithValue("@MaNhiemVu", (object?)model.MaNhiemVu ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@MaChiTiet", (object?)model.MaChiTiet ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@TieuDe", model.TieuDe);
                    cmd.Parameters.AddWithValue("@NoiDung", model.NoiDung);
                    cmd.Parameters.AddWithValue("@KetQuaDatDuoc", (object?)model.KetQuaDatDuoc ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@KhoKhanGiaiPhap", (object?)model.KhoKhanGiaiPhap ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@NgayThucHien", model.NgayThucHien.Date);
                    cmd.Parameters.AddWithValue("@GioBatDau", (object?)model.GioBatDau ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@GioKetThuc", (object?)model.GioKetThuc ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@SoGioLamViec", (object?)model.SoGioLamViec ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@DiaDiemLamViec", (object?)model.DiaDiemLamViec ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@TrangThai", model.TrangThai);

                    var idObj = await cmd.ExecuteScalarAsync();
                    maNhatKyMoi = Convert.ToInt32(idObj);
                }

                if (maNhatKyMoi > 0 && dsTep != null && dsTep.Count > 0)
                {
                    string sqlTep = @"
                        INSERT INTO TepDinhKemNhatKy (
                            MaNhatKy, LoaiTep, TenTep, DuongDan, LoaiMime, KichThuoc
                        ) VALUES (
                            @MaNhatKy, @LoaiTep, @TenTep, @DuongDan, @LoaiMime, @KichThuoc
                        )";

                    foreach (var tep in dsTep)
                    {
                        using var cmdTep = new MySqlCommand(sqlTep, conn, trans);
                        cmdTep.Parameters.AddWithValue("@MaNhatKy", maNhatKyMoi);
                        cmdTep.Parameters.AddWithValue("@LoaiTep", tep.LoaiTep);
                        cmdTep.Parameters.AddWithValue("@TenTep", (object?)tep.TenTep ?? DBNull.Value);
                        cmdTep.Parameters.AddWithValue("@DuongDan", tep.DuongDan);
                        cmdTep.Parameters.AddWithValue("@LoaiMime", (object?)tep.LoaiMime ?? DBNull.Value);
                        cmdTep.Parameters.AddWithValue("@KichThuoc", (object?)tep.KichThuoc ?? DBNull.Value);
                        await cmdTep.ExecuteNonQueryAsync();
                    }
                }

                await trans.CommitAsync();
                return maNhatKyMoi;
            }
            catch
            {
                await trans.RollbackAsync();
                throw;
            }
        }

        public async Task<DanhMucNhatKyModel> ThemDanhMucAsync(string tenDanhMuc, string? moTa, string? tenDangNhap = null)
        {
            using var conn = Connection();
            await conn.OpenAsync();
            await EnsureDanhMucOwnerColumnAsync(conn);

            string owner = tenDangNhap?.Trim() ?? "";
            string checkSql = @"SELECT MaDanhMucNhatKy, TenDanhMuc, MoTa, LoaiDanhMuc, TrangThai, NgayTao
                                FROM DanhMucNhatKy
                                WHERE LOWER(TRIM(TenDanhMuc)) = LOWER(TRIM(@Ten))
                                  AND (TenDangNhapNguoiTao IS NULL OR TenDangNhapNguoiTao = '' OR LOWER(TenDangNhapNguoiTao) = LOWER(@Owner))
                                LIMIT 1";
            using var checkCmd = new MySqlCommand(checkSql, conn);
            checkCmd.Parameters.AddWithValue("@Ten", tenDanhMuc.Trim());
            checkCmd.Parameters.AddWithValue("@Owner", owner);
            using (var rd = await checkCmd.ExecuteReaderAsync())
            {
                if (await rd.ReadAsync())
                {
                    return new DanhMucNhatKyModel
                    {
                        MaDanhMucNhatKy = Convert.ToInt32(rd["MaDanhMucNhatKy"]),
                        TenDanhMuc = rd["TenDanhMuc"]?.ToString() ?? "",
                        MoTa = rd["MoTa"]?.ToString(),
                        LoaiDanhMuc = Convert.ToInt32(rd["LoaiDanhMuc"]),
                        TrangThai = Convert.ToInt32(rd["TrangThai"])
                    };
                }
            }

            string insertSql = @"
                INSERT INTO DanhMucNhatKy (TenDanhMuc, MoTa, LoaiDanhMuc, TrangThai, NgayTao, TenDangNhapNguoiTao)
                VALUES (@Ten, @MoTa, 2, 1, NOW(), @Owner);
                SELECT LAST_INSERT_ID();";

            using var insertCmd = new MySqlCommand(insertSql, conn);
            insertCmd.Parameters.AddWithValue("@Ten", tenDanhMuc.Trim());
            insertCmd.Parameters.AddWithValue("@MoTa", string.IsNullOrWhiteSpace(moTa) ? "Danh mục do sinh viên tự thêm" : moTa.Trim());
            insertCmd.Parameters.AddWithValue("@Owner", string.IsNullOrEmpty(owner) ? DBNull.Value : owner);

            var newIdObj = await insertCmd.ExecuteScalarAsync();
            int newId = Convert.ToInt32(newIdObj);

            return new DanhMucNhatKyModel
            {
                MaDanhMucNhatKy = newId,
                TenDanhMuc = tenDanhMuc.Trim(),
                MoTa = string.IsNullOrWhiteSpace(moTa) ? "Danh mục do sinh viên tự thêm" : moTa.Trim(),
                LoaiDanhMuc = 2,
                TrangThai = 1
            };
        }

        public async Task<bool> CapNhatNhatKyAsync(NhatKySinhVienModel model, List<TepNhatKyModel>? tepMoi, List<int>? dsMaTepXoa, string tenDangNhap)
        {
            using var conn = Connection();
            await conn.OpenAsync();
            using var trans = await conn.BeginTransactionAsync();

            try
            {
                string checkSql = @"
                    SELECT nk.MaNhatKy, nk.TrangThai, nk.TrangThaiDuyetCongTy, nk.TrangThaiDuyetGiaoVien, nk.DiemCongTy, nk.DiemGiaoVien
                    FROM NhatKyThucTap nk
                    INNER JOIN TaiKhoanSinhVien sv ON nk.MaTaiKhoanSinhVien = sv.MaTaiKhoanSinhVien
                    WHERE nk.MaNhatKy = @MaNhatKy 
                      AND LOWER(TRIM(sv.TenDangNhap)) = LOWER(TRIM(@TenDangNhap))
                    FOR UPDATE";

                using var checkCmd = new MySqlCommand(checkSql, conn, trans);
                checkCmd.Parameters.AddWithValue("@MaNhatKy", model.MaNhatKy);
                checkCmd.Parameters.AddWithValue("@TenDangNhap", tenDangNhap.Trim());

                using (var rd = await checkCmd.ExecuteReaderAsync())
                {
                    if (!await rd.ReadAsync())
                    {
                        await trans.RollbackAsync();
                        return false;
                    }

                    int tt = Convert.ToInt32(rd["TrangThai"]);
                    int ttCt = rd["TrangThaiDuyetCongTy"] == DBNull.Value ? 0 : Convert.ToInt32(rd["TrangThaiDuyetCongTy"]);
                    int ttGv = rd["TrangThaiDuyetGiaoVien"] == DBNull.Value ? 0 : Convert.ToInt32(rd["TrangThaiDuyetGiaoVien"]);
                    bool coDiemCt = rd["DiemCongTy"] != DBNull.Value;
                    bool coDiemGv = rd["DiemGiaoVien"] != DBNull.Value;

                    if (ttCt != 0 || ttGv != 0 || coDiemCt || coDiemGv || (tt != 0 && tt != 1 && tt != 5))
                    {
                        await trans.RollbackAsync();
                        return false;
                    }
                }

                string updateSql = @"
                    UPDATE NhatKyThucTap
                    SET LoaiNhatKy = @LoaiNhatKy,
                        MaNhiemVu = @MaNhiemVu,
                        MaChiTiet = @MaChiTiet,
                        MaDanhMucNhatKy = @MaDanhMucNhatKy,
                        TieuDe = @TieuDe,
                        NoiDung = @NoiDung,
                        KetQuaDatDuoc = @KetQuaDatDuoc,
                        KhoKhanGiaiPhap = @KhoKhanGiaiPhap,
                        NgayThucHien = @NgayThucHien,
                        GioBatDau = @GioBatDau,
                        GioKetThuc = @GioKetThuc,
                        SoGioLamViec = @SoGioLamViec,
                        DiaDiemLamViec = @DiaDiemLamViec,
                        TrangThai = 1,
                        NgayCapNhat = NOW()
                    WHERE MaNhatKy = @MaNhatKy";

                using var updateCmd = new MySqlCommand(updateSql, conn, trans);
                updateCmd.Parameters.AddWithValue("@MaNhatKy", model.MaNhatKy);
                updateCmd.Parameters.AddWithValue("@LoaiNhatKy", model.LoaiNhatKy);
                updateCmd.Parameters.AddWithValue("@MaNhiemVu", model.MaNhiemVu.HasValue ? model.MaNhiemVu.Value : DBNull.Value);
                updateCmd.Parameters.AddWithValue("@MaChiTiet", model.MaChiTiet.HasValue ? model.MaChiTiet.Value : DBNull.Value);
                updateCmd.Parameters.AddWithValue("@MaDanhMucNhatKy", model.MaDanhMucNhatKy.HasValue ? model.MaDanhMucNhatKy.Value : DBNull.Value);
                updateCmd.Parameters.AddWithValue("@TieuDe", model.TieuDe);
                updateCmd.Parameters.AddWithValue("@NoiDung", model.NoiDung);
                updateCmd.Parameters.AddWithValue("@KetQuaDatDuoc", string.IsNullOrWhiteSpace(model.KetQuaDatDuoc) ? DBNull.Value : model.KetQuaDatDuoc);
                updateCmd.Parameters.AddWithValue("@KhoKhanGiaiPhap", string.IsNullOrWhiteSpace(model.KhoKhanGiaiPhap) ? DBNull.Value : model.KhoKhanGiaiPhap);
                updateCmd.Parameters.AddWithValue("@NgayThucHien", model.NgayThucHien.Date);
                updateCmd.Parameters.AddWithValue("@GioBatDau", model.GioBatDau.HasValue ? model.GioBatDau.Value : DBNull.Value);
                updateCmd.Parameters.AddWithValue("@GioKetThuc", model.GioKetThuc.HasValue ? model.GioKetThuc.Value : DBNull.Value);
                updateCmd.Parameters.AddWithValue("@SoGioLamViec", model.SoGioLamViec.HasValue ? model.SoGioLamViec.Value : DBNull.Value);
                updateCmd.Parameters.AddWithValue("@DiaDiemLamViec", string.IsNullOrWhiteSpace(model.DiaDiemLamViec) ? DBNull.Value : model.DiaDiemLamViec);

                int rows = await updateCmd.ExecuteNonQueryAsync();
                if (rows <= 0)
                {
                    await trans.RollbackAsync();
                    return false;
                }

                if (dsMaTepXoa != null && dsMaTepXoa.Count > 0)
                {
                    string delTepSql = $"DELETE FROM TepDinhKemNhatKy WHERE MaNhatKy = @MaNhatKy AND MaTep IN ({string.Join(",", dsMaTepXoa)})";
                    using var delTepCmd = new MySqlCommand(delTepSql, conn, trans);
                    delTepCmd.Parameters.AddWithValue("@MaNhatKy", model.MaNhatKy);
                    await delTepCmd.ExecuteNonQueryAsync();
                }

                if (tepMoi != null && tepMoi.Count > 0)
                {
                    string insTepSql = @"
                        INSERT INTO TepDinhKemNhatKy (MaNhatKy, LoaiTep, TenTep, DuongDan, LoaiMime, KichThuoc, NgayThem)
                        VALUES (@MaNhatKy, @LoaiTep, @TenTep, @DuongDan, @LoaiMime, @KichThuoc, NOW())";

                    foreach (var t in tepMoi)
                    {
                        using var cmdTep = new MySqlCommand(insTepSql, conn, trans);
                        cmdTep.Parameters.AddWithValue("@MaNhatKy", model.MaNhatKy);
                        cmdTep.Parameters.AddWithValue("@LoaiTep", t.LoaiTep);
                        cmdTep.Parameters.AddWithValue("@TenTep", t.TenTep);
                        cmdTep.Parameters.AddWithValue("@DuongDan", t.DuongDan);
                        cmdTep.Parameters.AddWithValue("@LoaiMime", t.LoaiMime);
                        cmdTep.Parameters.AddWithValue("@KichThuoc", t.KichThuoc.HasValue ? t.KichThuoc.Value : DBNull.Value);
                        await cmdTep.ExecuteNonQueryAsync();
                    }
                }

                await trans.CommitAsync();
                return true;
            }
            catch
            {
                await trans.RollbackAsync();
                throw;
            }
        }

        public async Task<bool> XoaNhatKyAsync(int maNhatKy, string tenDangNhap)
        {
            string sql = @"
                DELETE nk FROM NhatKyThucTap nk
                INNER JOIN TaiKhoanSinhVien sv ON nk.MaTaiKhoanSinhVien = sv.MaTaiKhoanSinhVien
                WHERE nk.MaNhatKy = @MaNhatKy 
                  AND LOWER(TRIM(sv.TenDangNhap)) = LOWER(TRIM(@TenDangNhap))
                  AND nk.TrangThai IN (0, 1)
                  AND nk.TrangThaiDuyetCongTy = 0
                  AND nk.TrangThaiDuyetGiaoVien = 0
                  AND nk.DiemCongTy IS NULL
                  AND nk.DiemGiaoVien IS NULL";

            using var conn = Connection();
            await conn.OpenAsync();
            using var cmd = new MySqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@MaNhatKy", maNhatKy);
            cmd.Parameters.AddWithValue("@TenDangNhap", tenDangNhap.Trim());
            return await cmd.ExecuteNonQueryAsync() > 0;
        }

        public async Task<List<DanhMucViTriChonModel>> LayDanhSachViTriCongTyAsync(int maCongTy)
        {
            var list = new List<DanhMucViTriChonModel>();
            string sql = @"
                SELECT DISTINCT dm.MaDanhMucViTri, dm.TenViTri
                FROM DanhMucViTri dm
                WHERE dm.MaTaiKhoanCongTy = @MaCongTy AND dm.TrangThai = 1
                ORDER BY dm.TenViTri ASC";
            using var conn = Connection();
            await conn.OpenAsync();
            using var cmd = new MySqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@MaCongTy", maCongTy);
            using var rd = await cmd.ExecuteReaderAsync();
            while (await rd.ReadAsync())
            {
                list.Add(new DanhMucViTriChonModel
                {
                    MaDanhMucViTri = Convert.ToInt32(rd["MaDanhMucViTri"]),
                    TenViTri = rd["TenViTri"]?.ToString() ?? ""
                });
            }
            return list;
        }

        public async Task<List<NhatKySinhVienModel>> LayDanhSachNhatKyCongTyAsync(
            int maCongTy,
            string? tuKhoa = null,
            int? trangThai = null,
            int? maSinhVien = null,
            DateTime? tuNgay = null,
            DateTime? denNgay = null,
            int? maDanhMucViTri = null)
        {
            var list = new List<NhatKySinhVienModel>();
            var where = new List<string> { "nk.MaTaiKhoanCongTy = @MaCongTy" };

            if (!string.IsNullOrWhiteSpace(tuKhoa))
            {
                where.Add("(LOWER(nk.TieuDe) LIKE @TuKhoa OR LOWER(nk.NoiDung) LIKE @TuKhoa OR LOWER(sv.HoTen) LIKE @TuKhoa OR LOWER(sv.MaSinhVien) LIKE @TuKhoa)");
            }
            if (trangThai.HasValue)
            {
                where.Add("nk.TrangThai = @TrangThai");
            }
            if (maSinhVien.HasValue)
            {
                where.Add("nk.MaTaiKhoanSinhVien = @MaSinhVien");
            }
            if (tuNgay.HasValue)
            {
                where.Add("nk.NgayThucHien >= @TuNgay");
            }
            if (denNgay.HasValue)
            {
                where.Add("nk.NgayThucHien <= @DenNgay");
            }
            if (maDanhMucViTri.HasValue && maDanhMucViTri.Value > 0)
            {
                where.Add("td.MaDanhMucViTri = @MaDanhMucViTri");
            }

            string sql = $@"
                SELECT 
                    nk.MaNhatKy, nk.MaTaiKhoanSinhVien, sv.TenDangNhap AS TenDangNhapSinhVien, sv.HoTen AS HoTenSinhVien,
                    sv.MaSinhVien, sv.Email AS EmailSinhVien, sv.SDT AS SDTSinhVien, sv.MaKhoa, COALESCE(k.TenKhoa, 'Chưa chọn') AS TenKhoa,
                    sv.MaLop, COALESCE(l.TenLop, 'Chưa chọn') AS TenLop, nk.MaNhanVienThucTap, nk.MaTaiKhoanCongTy,
                    COALESCE(cty.TenCongTy, 'Chưa có') AS TenCongTy,
                    COALESCE(NULLIF(TRIM(nvt.ChucVuThucTap), ''), dmvt.TenViTri, td.TieuDe, 'Chưa cập nhật') AS ChucVuThucTap,
                    nvt.NguoiHuongDan, nk.MaDanhMucNhatKy,
                    dm.TenDanhMuc AS TenDanhMuc, nk.LoaiNhatKy,
                    CASE WHEN nk.LoaiNhatKy = 1 THEN 'Theo nhiệm vụ' ELSE 'Tự do' END AS TenLoaiNhatKy,
                    nk.MaNhiemVu, nv.TieuDe AS TenNhiemVu, nv.HanHoanThanh AS HanHoanThanhNhiemVu,
                    nk.MaChiTiet, ct.TenCongViec AS TenCongViecCon, ct.NgayKetThucDuKien AS HanKetThucCongViecCon,
                    nk.TieuDe, nk.NoiDung, nk.KetQuaDatDuoc, nk.KhoKhanGiaiPhap, nk.NgayThucHien, nk.GioBatDau, nk.GioKetThuc,
                    nk.SoGioLamViec, nk.DiaDiemLamViec, nk.TrangThai,
                    CASE 
                        WHEN nk.TrangThai = 0 THEN 'Bản nháp' 
                        WHEN nk.TrangThai = 1 THEN 'Chờ phản hồi' 
                        WHEN nk.TrangThai = 2 THEN 'Công ty đã đánh giá' 
                        WHEN nk.TrangThai = 3 THEN 'Giáo viên đã đánh giá' 
                        WHEN nk.TrangThai = 4 THEN 'Đã đánh giá' 
                        WHEN nk.TrangThai = 5 THEN 'Yêu cầu sửa lại' 
                        ELSE 'Không xác định' 
                    END AS TenTrangThai,
                    nk.DiemCongTy, nk.TrangThaiDuyetCongTy,
                    CASE WHEN nk.TrangThaiDuyetCongTy = 1 THEN 'Đã đánh giá' WHEN nk.TrangThaiDuyetCongTy = 2 THEN 'Yêu cầu sửa' ELSE 'Chưa đánh giá' END AS TenTrangThaiDuyetCongTy,
                    nk.NhanXetCongTy, nk.NgayCongTyDanhGia,
                    nk.MaTaiKhoanGiaoVien, gv.TenDangNhap AS TenGiaoVienDanhGia,
                    nk.DiemGiaoVien, nk.TrangThaiDuyetGiaoVien,
                    CASE WHEN nk.TrangThaiDuyetGiaoVien = 1 THEN 'Đã đánh giá' WHEN nk.TrangThaiDuyetGiaoVien = 2 THEN 'Yêu cầu sửa' ELSE 'Chưa đánh giá' END AS TenTrangThaiDuyetGiaoVien,
                    nk.NhanXetGiaoVien, nk.NgayGiaoVienDanhGia, nk.NgayTao, nk.NgayCapNhat,
                    COALESCE(t.SoTepDinhKem, 0) AS SoTepDinhKem
                FROM NhatKyThucTap nk
                INNER JOIN TaiKhoanSinhVien sv ON nk.MaTaiKhoanSinhVien = sv.MaTaiKhoanSinhVien
                LEFT JOIN khoa k ON sv.MaKhoa = k.MaKhoa
                LEFT JOIN lop l ON sv.MaLop = l.MaLop
                LEFT JOIN DanhMucNhatKy dm ON nk.MaDanhMucNhatKy = dm.MaDanhMucNhatKy
                LEFT JOIN NhanVienThucTap nvt ON nk.MaNhanVienThucTap = nvt.MaNhanVienThucTap
                LEFT JOIN NopHoSo hs ON nvt.MaNopHoSo = hs.MaNopHoSo
                LEFT JOIN TinTuyenDung td ON hs.MaTinTuyenDung = td.MaTinTuyenDung
                LEFT JOIN DanhMucViTri dmvt ON td.MaDanhMucViTri = dmvt.MaDanhMucViTri
                LEFT JOIN TaiKhoanCongTy cty ON nk.MaTaiKhoanCongTy = cty.MaTaiKhoanCongTy
                LEFT JOIN TaiKhoanGiaoVien gv ON nk.MaTaiKhoanGiaoVien = gv.MaTaiKhoanGiaoVien
                LEFT JOIN NhiemVu nv ON nk.MaNhiemVu = nv.MaNhiemVu
                LEFT JOIN ChiTietNhiemVu ct ON nk.MaChiTiet = ct.MaChiTiet
                LEFT JOIN (
                    SELECT MaNhatKy, COUNT(*) AS SoTepDinhKem 
                    FROM TepDinhKemNhatKy 
                    GROUP BY MaNhatKy
                ) t ON nk.MaNhatKy = t.MaNhatKy
                WHERE {string.Join(" AND ", where)}
                ORDER BY nk.NgayThucHien DESC, nk.MaNhatKy DESC";

            using var conn = Connection();
            await conn.OpenAsync();
            using var cmd = new MySqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@MaCongTy", maCongTy);
            if (!string.IsNullOrWhiteSpace(tuKhoa)) cmd.Parameters.AddWithValue("@TuKhoa", "%" + tuKhoa.Trim().ToLower() + "%");
            if (trangThai.HasValue) cmd.Parameters.AddWithValue("@TrangThai", trangThai.Value);
            if (maSinhVien.HasValue) cmd.Parameters.AddWithValue("@MaSinhVien", maSinhVien.Value);
            if (tuNgay.HasValue) cmd.Parameters.AddWithValue("@TuNgay", tuNgay.Value.Date);
            if (denNgay.HasValue) cmd.Parameters.AddWithValue("@DenNgay", denNgay.Value.Date);
            if (maDanhMucViTri.HasValue && maDanhMucViTri.Value > 0) cmd.Parameters.AddWithValue("@MaDanhMucViTri", maDanhMucViTri.Value);

            using var rd = await cmd.ExecuteReaderAsync();
            while (await rd.ReadAsync())
            {
                list.Add(DocNhatKy(rd));
            }

            return list;
        }

        public async Task<bool> CongTyDanhGiaNhatKyAsync(int maNhatKy, int maCongTy, decimal diem, string nhanXet, int trangThaiDuyet)
        {
            using var conn = Connection();
            await conn.OpenAsync();

            int trangThaiMoi = 2;
            if (trangThaiDuyet == 2)
            {
                trangThaiMoi = 5;
            }
            else
            {
                string checkGvSql = "SELECT TrangThaiDuyetGiaoVien FROM NhatKyThucTap WHERE MaNhatKy = @MaNhatKy AND MaTaiKhoanCongTy = @MaCongTy";
                using var checkCmd = new MySqlCommand(checkGvSql, conn);
                checkCmd.Parameters.AddWithValue("@MaNhatKy", maNhatKy);
                checkCmd.Parameters.AddWithValue("@MaCongTy", maCongTy);
                var gvDuyetObj = await checkCmd.ExecuteScalarAsync();
                int gvDuyet = gvDuyetObj == null || gvDuyetObj == DBNull.Value ? 0 : Convert.ToInt32(gvDuyetObj);
                if (gvDuyet == 1)
                {
                    trangThaiMoi = 4;
                }
            }

            string sql = @"
                UPDATE NhatKyThucTap
                SET DiemCongTy = @Diem,
                    NhanXetCongTy = @NhanXet,
                    TrangThaiDuyetCongTy = @TrangThaiDuyet,
                    NgayCongTyDanhGia = NOW(),
                    TrangThai = @TrangThaiMoi
                WHERE MaNhatKy = @MaNhatKy AND MaTaiKhoanCongTy = @MaCongTy";

            using var cmd = new MySqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@Diem", diem);
            cmd.Parameters.AddWithValue("@NhanXet", nhanXet ?? "");
            cmd.Parameters.AddWithValue("@TrangThaiDuyet", trangThaiDuyet);
            cmd.Parameters.AddWithValue("@TrangThaiMoi", trangThaiMoi);
            cmd.Parameters.AddWithValue("@MaNhatKy", maNhatKy);
            cmd.Parameters.AddWithValue("@MaCongTy", maCongTy);

            return await cmd.ExecuteNonQueryAsync() > 0;
        }

        public async Task<List<NhatKySinhVienModel>> LayDanhSachNhatKyGiaoVienAsync(
            int? maKhoa = null,
            int? maLop = null,
            string? tuKhoa = null,
            int? trangThai = null,
            DateTime? tuNgay = null,
            DateTime? denNgay = null)
        {
            var list = new List<NhatKySinhVienModel>();
            var where = new List<string> { "1=1" };

            if (maKhoa.HasValue && maKhoa.Value > 0)
            {
                where.Add("sv.MaKhoa = @MaKhoa");
            }
            if (maLop.HasValue && maLop.Value > 0)
            {
                where.Add("sv.MaLop = @MaLop");
            }
            if (!string.IsNullOrWhiteSpace(tuKhoa))
            {
                where.Add("(LOWER(nk.TieuDe) LIKE @TuKhoa OR LOWER(nk.NoiDung) LIKE @TuKhoa OR LOWER(sv.HoTen) LIKE @TuKhoa OR LOWER(sv.MaSinhVien) LIKE @TuKhoa OR LOWER(cty.TenCongTy) LIKE @TuKhoa)");
            }
            if (trangThai.HasValue)
            {
                where.Add("nk.TrangThai = @TrangThai");
            }
            if (tuNgay.HasValue)
            {
                where.Add("nk.NgayThucHien >= @TuNgay");
            }
            if (denNgay.HasValue)
            {
                where.Add("nk.NgayThucHien <= @DenNgay");
            }

            string sql = $@"
                SELECT 
                    nk.MaNhatKy, nk.MaTaiKhoanSinhVien, sv.TenDangNhap AS TenDangNhapSinhVien, sv.HoTen AS HoTenSinhVien,
                    sv.MaSinhVien, sv.Email AS EmailSinhVien, sv.SDT AS SDTSinhVien, sv.MaKhoa, COALESCE(k.TenKhoa, 'Chưa chọn') AS TenKhoa,
                    sv.MaLop, COALESCE(l.TenLop, 'Chưa chọn') AS TenLop, nk.MaNhanVienThucTap, nk.MaTaiKhoanCongTy,
                    COALESCE(cty.TenCongTy, 'Chưa có') AS TenCongTy,
                    COALESCE(NULLIF(TRIM(nvt.ChucVuThucTap), ''), dmvt.TenViTri, td.TieuDe, 'Chưa cập nhật') AS ChucVuThucTap,
                    nvt.NguoiHuongDan, nk.MaDanhMucNhatKy,
                    dm.TenDanhMuc AS TenDanhMuc, nk.LoaiNhatKy,
                    CASE WHEN nk.LoaiNhatKy = 1 THEN 'Theo nhiệm vụ' ELSE 'Tự do' END AS TenLoaiNhatKy,
                    nk.MaNhiemVu, nv.TieuDe AS TenNhiemVu, nv.HanHoanThanh AS HanHoanThanhNhiemVu,
                    nk.MaChiTiet, ct.TenCongViec AS TenCongViecCon, ct.NgayKetThucDuKien AS HanKetThucCongViecCon,
                    nk.TieuDe, nk.NoiDung, nk.KetQuaDatDuoc, nk.KhoKhanGiaiPhap, nk.NgayThucHien, nk.GioBatDau, nk.GioKetThuc,
                    nk.SoGioLamViec, nk.DiaDiemLamViec, nk.TrangThai,
                    CASE 
                        WHEN nk.TrangThai = 0 THEN 'Bản nháp' 
                        WHEN nk.TrangThai = 1 THEN 'Chờ phản hồi' 
                        WHEN nk.TrangThai = 2 THEN 'Công ty đã đánh giá' 
                        WHEN nk.TrangThai = 3 THEN 'Giáo viên đã đánh giá' 
                        WHEN nk.TrangThai = 4 THEN 'Đã đánh giá' 
                        WHEN nk.TrangThai = 5 THEN 'Yêu cầu sửa lại' 
                        ELSE 'Không xác định' 
                    END AS TenTrangThai,
                    nk.DiemCongTy, nk.TrangThaiDuyetCongTy,
                    CASE WHEN nk.TrangThaiDuyetCongTy = 1 THEN 'Đã đánh giá' WHEN nk.TrangThaiDuyetCongTy = 2 THEN 'Yêu cầu sửa' ELSE 'Chưa đánh giá' END AS TenTrangThaiDuyetCongTy,
                    nk.NhanXetCongTy, nk.NgayCongTyDanhGia,
                    nk.MaTaiKhoanGiaoVien, gv.TenDangNhap AS TenGiaoVienDanhGia,
                    nk.DiemGiaoVien, nk.TrangThaiDuyetGiaoVien,
                    CASE WHEN nk.TrangThaiDuyetGiaoVien = 1 THEN 'Đã đánh giá' WHEN nk.TrangThaiDuyetGiaoVien = 2 THEN 'Yêu cầu sửa' ELSE 'Chưa đánh giá' END AS TenTrangThaiDuyetGiaoVien,
                    nk.NhanXetGiaoVien, nk.NgayGiaoVienDanhGia, nk.NgayTao, nk.NgayCapNhat,
                    COALESCE(t.SoTepDinhKem, 0) AS SoTepDinhKem
                FROM NhatKyThucTap nk
                INNER JOIN TaiKhoanSinhVien sv ON nk.MaTaiKhoanSinhVien = sv.MaTaiKhoanSinhVien
                LEFT JOIN khoa k ON sv.MaKhoa = k.MaKhoa
                LEFT JOIN lop l ON sv.MaLop = l.MaLop
                LEFT JOIN DanhMucNhatKy dm ON nk.MaDanhMucNhatKy = dm.MaDanhMucNhatKy
                LEFT JOIN NhanVienThucTap nvt ON nk.MaNhanVienThucTap = nvt.MaNhanVienThucTap
                LEFT JOIN NopHoSo hs ON nvt.MaNopHoSo = hs.MaNopHoSo
                LEFT JOIN TinTuyenDung td ON hs.MaTinTuyenDung = td.MaTinTuyenDung
                LEFT JOIN DanhMucViTri dmvt ON td.MaDanhMucViTri = dmvt.MaDanhMucViTri
                LEFT JOIN TaiKhoanCongTy cty ON nk.MaTaiKhoanCongTy = cty.MaTaiKhoanCongTy
                LEFT JOIN TaiKhoanGiaoVien gv ON nk.MaTaiKhoanGiaoVien = gv.MaTaiKhoanGiaoVien
                LEFT JOIN NhiemVu nv ON nk.MaNhiemVu = nv.MaNhiemVu
                LEFT JOIN ChiTietNhiemVu ct ON nk.MaChiTiet = ct.MaChiTiet
                LEFT JOIN (
                    SELECT MaNhatKy, COUNT(*) AS SoTepDinhKem 
                    FROM TepDinhKemNhatKy 
                    GROUP BY MaNhatKy
                ) t ON nk.MaNhatKy = t.MaNhatKy
                WHERE {string.Join(" AND ", where)}
                ORDER BY nk.NgayThucHien DESC, nk.MaNhatKy DESC";

            using var conn = Connection();
            await conn.OpenAsync();
            using var cmd = new MySqlCommand(sql, conn);
            if (maKhoa.HasValue && maKhoa.Value > 0) cmd.Parameters.AddWithValue("@MaKhoa", maKhoa.Value);
            if (maLop.HasValue && maLop.Value > 0) cmd.Parameters.AddWithValue("@MaLop", maLop.Value);
            if (!string.IsNullOrWhiteSpace(tuKhoa)) cmd.Parameters.AddWithValue("@TuKhoa", "%" + tuKhoa.Trim().ToLower() + "%");
            if (trangThai.HasValue) cmd.Parameters.AddWithValue("@TrangThai", trangThai.Value);
            if (tuNgay.HasValue) cmd.Parameters.AddWithValue("@TuNgay", tuNgay.Value.Date);
            if (denNgay.HasValue) cmd.Parameters.AddWithValue("@DenNgay", denNgay.Value.Date);

            using var rd = await cmd.ExecuteReaderAsync();
            while (await rd.ReadAsync())
            {
                list.Add(DocNhatKy(rd));
            }
            return list;
        }

        public async Task<bool> GiaoVienDanhGiaNhatKyAsync(int maNhatKy, int maGiaoVien, decimal diem, string nhanXet, int trangThaiDuyet)
        {
            using var conn = Connection();
            await conn.OpenAsync();

            int trangThaiMoi = 3;
            if (trangThaiDuyet == 2)
            {
                trangThaiMoi = 5;
            }
            else
            {
                string checkCtSql = "SELECT TrangThaiDuyetCongTy FROM NhatKyThucTap WHERE MaNhatKy = @MaNhatKy";
                using var checkCmd = new MySqlCommand(checkCtSql, conn);
                checkCmd.Parameters.AddWithValue("@MaNhatKy", maNhatKy);
                var ctDuyetObj = await checkCmd.ExecuteScalarAsync();
                int ctDuyet = ctDuyetObj == null || ctDuyetObj == DBNull.Value ? 0 : Convert.ToInt32(ctDuyetObj);
                if (ctDuyet == 1)
                {
                    trangThaiMoi = 4;
                }
            }

            string sql = @"
                UPDATE NhatKyThucTap
                SET MaTaiKhoanGiaoVien = @MaGiaoVien,
                    DiemGiaoVien = @Diem,
                    NhanXetGiaoVien = @NhanXet,
                    TrangThaiDuyetGiaoVien = @TrangThaiDuyet,
                    NgayGiaoVienDanhGia = NOW(),
                    TrangThai = @TrangThaiMoi
                WHERE MaNhatKy = @MaNhatKy";

            using var cmd = new MySqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@MaGiaoVien", maGiaoVien);
            cmd.Parameters.AddWithValue("@Diem", diem);
            cmd.Parameters.AddWithValue("@NhanXet", nhanXet ?? "");
            cmd.Parameters.AddWithValue("@TrangThaiDuyet", trangThaiDuyet);
            cmd.Parameters.AddWithValue("@TrangThaiMoi", trangThaiMoi);
            cmd.Parameters.AddWithValue("@MaNhatKy", maNhatKy);

            return await cmd.ExecuteNonQueryAsync() > 0;
        }

        private NhatKySinhVienModel DocNhatKy(MySqlDataReader rd)
        {
            string S(string n) => rd[n] == DBNull.Value ? "" : Convert.ToString(rd[n]) ?? "";
            int I(string n) => rd[n] == DBNull.Value ? 0 : Convert.ToInt32(rd[n]);
            int? INull(string n) => rd[n] == DBNull.Value ? null : Convert.ToInt32(rd[n]);
            decimal? MNull(string n) => rd[n] == DBNull.Value ? null : Convert.ToDecimal(rd[n]);
            DateTime? DNull(string n) => rd[n] == DBNull.Value ? null : Convert.ToDateTime(rd[n]);

            TimeSpan? TNull(string n)
            {
                if (rd[n] == DBNull.Value) return null;
                try { return (TimeSpan)rd[n]; } catch { return TimeSpan.Parse(rd[n].ToString()!); }
            }

            int tt = I("TrangThai");
            string tenTT = tt switch
            {
                0 => "Bản nháp",
                1 => "Chờ phản hồi",
                2 => "Công ty đã đánh giá",
                3 => "Giáo viên đã đánh giá",
                4 => "Đã đánh giá",
                5 => "Yêu cầu sửa lại",
                _ => "Chờ phản hồi"
            };

            int ttCT = I("TrangThaiDuyetCongTy");
            string tenTTCT = ttCT switch
            {
                1 => "Đã đánh giá",
                2 => "Yêu cầu sửa",
                _ => "Chưa đánh giá"
            };

            int ttGV = I("TrangThaiDuyetGiaoVien");
            string tenTTGV = ttGV switch
            {
                1 => "Đã đánh giá",
                2 => "Yêu cầu sửa",
                _ => "Chưa đánh giá"
            };

            return new NhatKySinhVienModel
            {
                MaNhatKy = I("MaNhatKy"),
                MaTaiKhoanSinhVien = I("MaTaiKhoanSinhVien"),
                TenDangNhapSinhVien = S("TenDangNhapSinhVien"),
                HoTenSinhVien = S("HoTenSinhVien"),
                MaSinhVien = S("MaSinhVien"),
                EmailSinhVien = S("EmailSinhVien"),
                SDTSinhVien = S("SDTSinhVien"),
                MaKhoa = INull("MaKhoa"),
                TenKhoa = S("TenKhoa"),
                MaLop = INull("MaLop"),
                TenLop = S("TenLop"),
                MaNhanVienThucTap = INull("MaNhanVienThucTap"),
                MaTaiKhoanCongTy = INull("MaTaiKhoanCongTy"),
                TenCongTy = S("TenCongTy"),
                ChucVuThucTap = S("ChucVuThucTap"),
                NguoiHuongDan = S("NguoiHuongDan"),
                MaDanhMucNhatKy = INull("MaDanhMucNhatKy"),
                TenDanhMuc = S("TenDanhMuc"),
                LoaiNhatKy = I("LoaiNhatKy"),
                TenLoaiNhatKy = S("TenLoaiNhatKy"),
                MaNhiemVu = INull("MaNhiemVu"),
                TenNhiemVu = S("TenNhiemVu"),
                HanHoanThanhNhiemVu = DNull("HanHoanThanhNhiemVu"),
                MaChiTiet = INull("MaChiTiet"),
                TenCongViecCon = S("TenCongViecCon"),
                HanKetThucCongViecCon = DNull("HanKetThucCongViecCon"),
                TieuDe = S("TieuDe"),
                NoiDung = S("NoiDung"),
                KetQuaDatDuoc = S("KetQuaDatDuoc"),
                KhoKhanGiaiPhap = S("KhoKhanGiaiPhap"),
                NgayThucHien = Convert.ToDateTime(rd["NgayThucHien"]),
                GioBatDau = TNull("GioBatDau"),
                GioKetThuc = TNull("GioKetThuc"),
                SoGioLamViec = MNull("SoGioLamViec"),
                DiaDiemLamViec = S("DiaDiemLamViec"),
                TrangThai = tt,
                TenTrangThai = tenTT,
                DiemCongTy = MNull("DiemCongTy"),
                TrangThaiDuyetCongTy = ttCT,
                TenTrangThaiDuyetCongTy = tenTTCT,
                NhanXetCongTy = S("NhanXetCongTy"),
                NgayCongTyDanhGia = DNull("NgayCongTyDanhGia"),
                MaTaiKhoanGiaoVien = INull("MaTaiKhoanGiaoVien"),
                TenGiaoVienDanhGia = S("TenGiaoVienDanhGia"),
                DiemGiaoVien = MNull("DiemGiaoVien"),
                TrangThaiDuyetGiaoVien = ttGV,
                TenTrangThaiDuyetGiaoVien = tenTTGV,
                NhanXetGiaoVien = S("NhanXetGiaoVien"),
                NgayGiaoVienDanhGia = DNull("NgayGiaoVienDanhGia"),
                NgayTao = Convert.ToDateTime(rd["NgayTao"]),
                NgayCapNhat = DNull("NgayCapNhat"),
                SoTepDinhKem = I("SoTepDinhKem")
            };
        }
    }
}
