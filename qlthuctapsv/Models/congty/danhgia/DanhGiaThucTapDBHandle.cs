using Microsoft.Extensions.Configuration;
using MySqlConnector;
using System;
using System.Collections.Generic;
using System.Data;
using System.Threading.Tasks;

namespace qlthuctapsv.Models.congty.danhgia
{
    public class DanhGiaThucTapDBHandle
    {
        private readonly string connectionString;

        public DanhGiaThucTapDBHandle(IConfiguration configuration)
        {
            connectionString = configuration.GetConnectionString("KetNoiSQL")
                ?? throw new InvalidOperationException("Không tìm thấy chuỗi kết nối KetNoiSQL");
        }

        private MySqlConnection Connection() => new MySqlConnection(connectionString);

        public async Task<List<dynamic>> LayDanhSachViTriCongTyAsync(int maCongTy)
        {
            var list = new List<dynamic>();
            string sql = @"
                SELECT MaDanhMucViTri, TenViTri
                FROM DanhMucViTri
                WHERE MaTaiKhoanCongTy = @MaCongTy AND TrangThai = 1
                ORDER BY TenViTri ASC";

            using var conn = Connection();
            await conn.OpenAsync();
            using var cmd = new MySqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@MaCongTy", maCongTy);

            using var rd = await cmd.ExecuteReaderAsync();
            while (await rd.ReadAsync())
            {
                list.Add(new
                {
                    MaDanhMucViTri = Convert.ToInt32(rd["MaDanhMucViTri"]),
                    TenViTri = rd["TenViTri"]?.ToString() ?? ""
                });
            }
            return list;
        }

        public async Task<List<NhanVienKetThucChonModel>> LayDanhSachNhanVienKetThucTheoViTriAsync(int maCongTy, int? maDanhMucViTri)
        {
            var list = new List<NhanVienKetThucChonModel>();
            string sql = @"
                SELECT 
                    nvt.MaNhanVienThucTap,
                    sv.MaTaiKhoanSinhVien,
                    sv.MaSinhVien,
                    sv.HoTen,
                    COALESCE(l.TenLop, 'Chưa có lớp') AS TenLop,
                    COALESCE(dmvt.TenViTri, td.TieuDe, 'Chưa cập nhật') AS TenViTri,
                    td.MaDanhMucViTri,
                    nvt.TrangThaiThucTap,
                    CASE WHEN dg.MaDanhGia IS NOT NULL THEN 1 ELSE 0 END AS DaDanhGia
                FROM NhanVienThucTap nvt
                JOIN NopHoSo hs ON nvt.MaNopHoSo = hs.MaNopHoSo
                JOIN TaiKhoanSinhVien sv ON hs.MaTaiKhoanSinhVien = sv.MaTaiKhoanSinhVien
                JOIN TinTuyenDung td ON hs.MaTinTuyenDung = td.MaTinTuyenDung
                LEFT JOIN DanhMucViTri dmvt ON td.MaDanhMucViTri = dmvt.MaDanhMucViTri
                LEFT JOIN Lop l ON sv.MaLop = l.MaLop
                LEFT JOIN DanhGiaThucTap dg ON nvt.MaNhanVienThucTap = dg.MaNhanVienThucTap
                WHERE td.MaTaiKhoanCongTy = @MaCongTy
                  AND nvt.TrangThaiThucTap = 3";

            if (maDanhMucViTri.HasValue && maDanhMucViTri.Value > 0)
            {
                sql += " AND td.MaDanhMucViTri = @MaDanhMucViTri";
            }

            sql += " ORDER BY nvt.MaNhanVienThucTap DESC";

            using var conn = Connection();
            await conn.OpenAsync();
            using var cmd = new MySqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@MaCongTy", maCongTy);
            if (maDanhMucViTri.HasValue && maDanhMucViTri.Value > 0)
            {
                cmd.Parameters.AddWithValue("@MaDanhMucViTri", maDanhMucViTri.Value);
            }

            using var rd = await cmd.ExecuteReaderAsync();
            while (await rd.ReadAsync())
            {
                list.Add(new NhanVienKetThucChonModel
                {
                    MaNhanVienThucTap = Convert.ToInt32(rd["MaNhanVienThucTap"]),
                    MaTaiKhoanSinhVien = Convert.ToInt32(rd["MaTaiKhoanSinhVien"]),
                    MaSinhVien = rd["MaSinhVien"]?.ToString() ?? "",
                    HoTen = rd["HoTen"]?.ToString() ?? "",
                    TenLop = rd["TenLop"]?.ToString() ?? "",
                    TenViTri = rd["TenViTri"]?.ToString() ?? "",
                    MaDanhMucViTri = rd["MaDanhMucViTri"] == DBNull.Value ? null : Convert.ToInt32(rd["MaDanhMucViTri"]),
                    TrangThaiThucTap = Convert.ToInt32(rd["TrangThaiThucTap"]),
                    DaDanhGia = Convert.ToInt32(rd["DaDanhGia"]) == 1
                });
            }
            return list;
        }

        public async Task<ThongTinSinhVienDanhGiaModel?> LayChiTietNhanVienDanhGiaAsync(int maNhanVienThucTap, int maCongTy)
        {
            string sql = @"
                SELECT 
                    nvt.MaNhanVienThucTap,
                    sv.MaTaiKhoanSinhVien,
                    sv.TenDangNhap,
                    sv.MaSinhVien,
                    sv.HoTen,
                    sv.SDT,
                    sv.Email,
                    sv.CCCD,
                    sv.GioiTinh,
                    sv.NgaySinh,
                    COALESCE(k.TenKhoa, 'Chưa có thông tin') AS TenKhoa,
                    COALESCE(l.TenLop, 'Chưa có thông tin') AS TenLop,
                    COALESCE(ng.TenNganh, 'Chưa có thông tin') AS TenNganh,
                    sv.DiaChiChiTiet,
                    COALESCE(NULLIF(sv.DiaChi, ''), CONCAT_WS(', ', NULLIF(sv.DiaChiChiTiet, ''), NULLIF(sv.TenPhuongXa, ''), NULLIF(sv.TenTinh, '')), 'Chưa có thông tin') AS DiaChiHienThi,
                    td.MaDanhMucViTri,
                    COALESCE(dmvt.TenViTri, td.TieuDe, 'Chưa cập nhật') AS TenViTri,
                    td.TieuDe AS TieuDeTuyenDung,
                    nvt.NguoiHuongDan,
                    nvt.SDTNguoiHuongDan,
                    nvt.EmailNguoiHuongDan,
                    nvt.PhongBan,
                    COALESCE(NULLIF(TRIM(nvt.ChucVuThucTap), ''), dmvt.TenViTri, 'Thực tập sinh') AS ChucVuThucTap,
                    nvt.NgayBatDau,
                    nvt.NgayKetThuc,
                    nvt.NgayTiepNhan,
                    nvt.TrangThaiThucTap
                FROM NhanVienThucTap nvt
                JOIN NopHoSo hs ON nvt.MaNopHoSo = hs.MaNopHoSo
                JOIN TaiKhoanSinhVien sv ON hs.MaTaiKhoanSinhVien = sv.MaTaiKhoanSinhVien
                JOIN TinTuyenDung td ON hs.MaTinTuyenDung = td.MaTinTuyenDung
                LEFT JOIN DanhMucViTri dmvt ON td.MaDanhMucViTri = dmvt.MaDanhMucViTri
                LEFT JOIN Khoa k ON sv.MaKhoa = k.MaKhoa
                LEFT JOIN Lop l ON sv.MaLop = l.MaLop
                LEFT JOIN Nganh ng ON sv.MaNganh = ng.MaNganh
                WHERE nvt.MaNhanVienThucTap = @MaNV
                  AND td.MaTaiKhoanCongTy = @MaCongTy
                LIMIT 1";

            using var conn = Connection();
            await conn.OpenAsync();
            using var cmd = new MySqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@MaNV", maNhanVienThucTap);
            cmd.Parameters.AddWithValue("@MaCongTy", maCongTy);

            using var rd = await cmd.ExecuteReaderAsync();
            if (await rd.ReadAsync())
            {
                return new ThongTinSinhVienDanhGiaModel
                {
                    MaNhanVienThucTap = Convert.ToInt32(rd["MaNhanVienThucTap"]),
                    MaTaiKhoanSinhVien = Convert.ToInt32(rd["MaTaiKhoanSinhVien"]),
                    TenDangNhap = rd["TenDangNhap"]?.ToString() ?? "",
                    MaSinhVien = rd["MaSinhVien"]?.ToString() ?? "",
                    HoTen = rd["HoTen"]?.ToString() ?? "",
                    SDT = rd["SDT"]?.ToString(),
                    Email = rd["Email"]?.ToString(),
                    CCCD = rd["CCCD"]?.ToString(),
                    GioiTinh = rd["GioiTinh"]?.ToString(),
                    NgaySinh = rd["NgaySinh"] == DBNull.Value ? null : Convert.ToDateTime(rd["NgaySinh"]),
                    TenKhoa = rd["TenKhoa"]?.ToString() ?? "",
                    TenLop = rd["TenLop"]?.ToString() ?? "",
                    TenNganh = rd["TenNganh"]?.ToString() ?? "",
                    DiaChiChiTiet = rd["DiaChiChiTiet"]?.ToString(),
                    DiaChi = rd["DiaChiHienThi"]?.ToString(),
                    MaDanhMucViTri = rd["MaDanhMucViTri"] == DBNull.Value ? null : Convert.ToInt32(rd["MaDanhMucViTri"]),
                    TenViTri = rd["TenViTri"]?.ToString() ?? "",
                    TieuDeTuyenDung = rd["TieuDeTuyenDung"]?.ToString(),
                    NguoiHuongDan = rd["NguoiHuongDan"]?.ToString(),
                    SDTNguoiHuongDan = rd["SDTNguoiHuongDan"]?.ToString(),
                    EmailNguoiHuongDan = rd["EmailNguoiHuongDan"]?.ToString(),
                    PhongBan = rd["PhongBan"]?.ToString(),
                    ChucVuThucTap = rd["ChucVuThucTap"]?.ToString(),
                    NgayBatDau = rd["NgayBatDau"] == DBNull.Value ? null : Convert.ToDateTime(rd["NgayBatDau"]),
                    NgayKetThuc = rd["NgayKetThuc"] == DBNull.Value ? null : Convert.ToDateTime(rd["NgayKetThuc"]),
                    NgayTiepNhan = Convert.ToDateTime(rd["NgayTiepNhan"]),
                    TrangThaiThucTap = Convert.ToInt32(rd["TrangThaiThucTap"])
                };
            }
            return null;
        }

        public async Task<int> CongTyLuuDanhGiaAsync(int maNhanVienThucTap, int maTaiKhoanCongTy, decimal diem, string nhanXet, string? nguoiDanhGia)
        {
            using var conn = Connection();
            await conn.OpenAsync();

            string sqlCheck = @"
                SELECT sv.MaTaiKhoanSinhVien, td.MaTaiKhoanCongTy, nvt.TrangThaiThucTap
                FROM NhanVienThucTap nvt
                JOIN NopHoSo hs ON nvt.MaNopHoSo = hs.MaNopHoSo
                JOIN TaiKhoanSinhVien sv ON hs.MaTaiKhoanSinhVien = sv.MaTaiKhoanSinhVien
                JOIN TinTuyenDung td ON hs.MaTinTuyenDung = td.MaTinTuyenDung
                WHERE nvt.MaNhanVienThucTap = @MaNV AND td.MaTaiKhoanCongTy = @MaCongTy
                LIMIT 1";

            int maTaiKhoanSinhVien = 0;
            using (var cmdCheck = new MySqlCommand(sqlCheck, conn))
            {
                cmdCheck.Parameters.AddWithValue("@MaNV", maNhanVienThucTap);
                cmdCheck.Parameters.AddWithValue("@MaCongTy", maTaiKhoanCongTy);
                using var rd = await cmdCheck.ExecuteReaderAsync();
                if (await rd.ReadAsync())
                {
                    maTaiKhoanSinhVien = Convert.ToInt32(rd["MaTaiKhoanSinhVien"]);
                }
            }

            if (maTaiKhoanSinhVien == 0) return 0;

            string sqlSave = @"
                INSERT INTO DanhGiaThucTap (
                    MaNhanVienThucTap,
                    MaTaiKhoanCongTy,
                    MaTaiKhoanSinhVien,
                    DiemCongTy,
                    NhanXetCongTy,
                    NguoiDanhGiaCongTy,
                    TrangThaiDuyetCongTy,
                    NgayCongTyDanhGia,
                    TrangThai
                ) VALUES (
                    @MaNhanVienThucTap,
                    @MaCongTy,
                    @MaSinhVien,
                    @Diem,
                    @NhanXet,
                    @NguoiDanhGia,
                    1,
                    NOW(),
                    2
                )
                ON DUPLICATE KEY UPDATE
                    DiemCongTy = VALUES(DiemCongTy),
                    NhanXetCongTy = VALUES(NhanXetCongTy),
                    NguoiDanhGiaCongTy = VALUES(NguoiDanhGiaCongTy),
                    TrangThaiDuyetCongTy = 1,
                    NgayCongTyDanhGia = NOW(),
                    TrangThai = CASE WHEN TrangThaiDuyetGiaoVien = 1 THEN 3 ELSE 2 END;

                SELECT MaDanhGia FROM DanhGiaThucTap WHERE MaNhanVienThucTap = @MaNhanVienThucTap LIMIT 1;";

            using (var cmdSave = new MySqlCommand(sqlSave, conn))
            {
                cmdSave.Parameters.AddWithValue("@MaNhanVienThucTap", maNhanVienThucTap);
                cmdSave.Parameters.AddWithValue("@MaCongTy", maTaiKhoanCongTy);
                cmdSave.Parameters.AddWithValue("@MaSinhVien", maTaiKhoanSinhVien);
                cmdSave.Parameters.AddWithValue("@Diem", Math.Round(diem, 2));
                cmdSave.Parameters.AddWithValue("@NhanXet", nhanXet ?? "");
                cmdSave.Parameters.AddWithValue("@NguoiDanhGia", (object?)nguoiDanhGia ?? DBNull.Value);

                var res = await cmdSave.ExecuteScalarAsync();
                return res != null ? Convert.ToInt32(res) : 0;
            }
        }

        public async Task<bool> GiaoVienLuuDanhGiaAsync(int maDanhGia, int maGiaoVien, decimal diem, string nhanXet)
        {
            string sql = @"
                UPDATE DanhGiaThucTap
                SET
                    MaTaiKhoanGiaoVien = @MaGiaoVien,
                    DiemGiaoVien = @Diem,
                    NhanXetGiaoVien = @NhanXet,
                    TrangThaiDuyetGiaoVien = 1,
                    NgayGiaoVienDanhGia = NOW(),
                    TrangThai = 3
                WHERE MaDanhGia = @MaDanhGia";

            using var conn = Connection();
            await conn.OpenAsync();
            using var cmd = new MySqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@MaDanhGia", maDanhGia);
            cmd.Parameters.AddWithValue("@MaGiaoVien", maGiaoVien);
            cmd.Parameters.AddWithValue("@Diem", Math.Round(diem, 2));
            cmd.Parameters.AddWithValue("@NhanXet", nhanXet ?? "");

            return await cmd.ExecuteNonQueryAsync() > 0;
        }

        public async Task<List<DanhGiaThucTapModel>> LayDanhSachDanhGiaCongTyAsync(
            int maCongTy,
            string? tuKhoa,
            int? maDanhMucViTri,
            int? trangThai,
            DateTime? tuNgay,
            DateTime? denNgay)
        {
            var list = new List<DanhGiaThucTapModel>();
            string sql = "SELECT * FROM vw_danhgiathuctap_daydu WHERE MaTaiKhoanCongTy = @MaCongTy";

            if (!string.IsNullOrWhiteSpace(tuKhoa))
            {
                sql += @" AND (
                    HoTenSinhVien LIKE @TuKhoa
                    OR MaSinhVien LIKE @TuKhoa
                    OR SDTSinhVien LIKE @TuKhoa
                    OR CCCDSinhVien LIKE @TuKhoa
                    OR TenViTri LIKE @TuKhoa
                    OR NhanXetCongTy LIKE @TuKhoa
                )";
            }

            if (maDanhMucViTri.HasValue && maDanhMucViTri.Value > 0)
            {
                sql += " AND MaDanhMucViTri = @MaDanhMucViTri";
            }

            if (trangThai.HasValue && trangThai.Value > 0)
            {
                sql += " AND TrangThai = @TrangThai";
            }

            if (tuNgay.HasValue)
            {
                sql += " AND NgayTao >= @TuNgay";
            }

            if (denNgay.HasValue)
            {
                sql += " AND NgayTao < DATE_ADD(@DenNgay, INTERVAL 1 DAY)";
            }

            sql += " ORDER BY MaDanhGia DESC";

            using var conn = Connection();
            await conn.OpenAsync();
            using var cmd = new MySqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@MaCongTy", maCongTy);

            if (!string.IsNullOrWhiteSpace(tuKhoa)) cmd.Parameters.AddWithValue("@TuKhoa", "%" + tuKhoa.Trim() + "%");
            if (maDanhMucViTri.HasValue && maDanhMucViTri.Value > 0) cmd.Parameters.AddWithValue("@MaDanhMucViTri", maDanhMucViTri.Value);
            if (trangThai.HasValue && trangThai.Value > 0) cmd.Parameters.AddWithValue("@TrangThai", trangThai.Value);
            if (tuNgay.HasValue) cmd.Parameters.AddWithValue("@TuNgay", tuNgay.Value.Date);
            if (denNgay.HasValue) cmd.Parameters.AddWithValue("@DenNgay", denNgay.Value.Date);

            using var rd = await cmd.ExecuteReaderAsync();
            while (await rd.ReadAsync())
            {
                list.Add(DocDanhGia(rd));
            }
            return list;
        }

        public async Task<List<DanhGiaThucTapModel>> LayDanhSachDanhGiaGiaoVienAsync(
            int? maKhoa,
            int? maLop,
            string? tuKhoa,
            int? trangThai,
            DateTime? tuNgay,
            DateTime? denNgay)
        {
            var list = new List<DanhGiaThucTapModel>();
            string sql = "SELECT * FROM vw_danhgiathuctap_daydu WHERE 1 = 1";

            if (maKhoa.HasValue && maKhoa.Value > 0)
            {
                sql += " AND MaKhoa = @MaKhoa";
            }

            if (maLop.HasValue && maLop.Value > 0)
            {
                sql += " AND MaLop = @MaLop";
            }

            if (trangThai.HasValue && trangThai.Value > 0)
            {
                sql += " AND TrangThai = @TrangThai";
            }

            if (!string.IsNullOrWhiteSpace(tuKhoa))
            {
                sql += @" AND (
                    HoTenSinhVien LIKE @TuKhoa
                    OR MaSinhVien LIKE @TuKhoa
                    OR TenCongTy LIKE @TuKhoa
                    OR TenViTri LIKE @TuKhoa
                    OR NhanXetCongTy LIKE @TuKhoa
                    OR NhanXetGiaoVien LIKE @TuKhoa
                )";
            }

            if (tuNgay.HasValue)
            {
                sql += " AND NgayTao >= @TuNgay";
            }

            if (denNgay.HasValue)
            {
                sql += " AND NgayTao < DATE_ADD(@DenNgay, INTERVAL 1 DAY)";
            }

            sql += " ORDER BY MaDanhGia DESC";

            using var conn = Connection();
            await conn.OpenAsync();
            using var cmd = new MySqlCommand(sql, conn);

            if (maKhoa.HasValue && maKhoa.Value > 0) cmd.Parameters.AddWithValue("@MaKhoa", maKhoa.Value);
            if (maLop.HasValue && maLop.Value > 0) cmd.Parameters.AddWithValue("@MaLop", maLop.Value);
            if (trangThai.HasValue && trangThai.Value > 0) cmd.Parameters.AddWithValue("@TrangThai", trangThai.Value);
            if (!string.IsNullOrWhiteSpace(tuKhoa)) cmd.Parameters.AddWithValue("@TuKhoa", "%" + tuKhoa.Trim() + "%");
            if (tuNgay.HasValue) cmd.Parameters.AddWithValue("@TuNgay", tuNgay.Value.Date);
            if (denNgay.HasValue) cmd.Parameters.AddWithValue("@DenNgay", denNgay.Value.Date);

            using var rd = await cmd.ExecuteReaderAsync();
            while (await rd.ReadAsync())
            {
                list.Add(DocDanhGia(rd));
            }
            return list;
        }

        public async Task<DanhGiaThucTapModel?> LayChiTietDanhGiaAsync(int maDanhGia)
        {
            string sql = "SELECT * FROM vw_danhgiathuctap_daydu WHERE MaDanhGia = @MaDanhGia LIMIT 1";
            using var conn = Connection();
            await conn.OpenAsync();
            using var cmd = new MySqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@MaDanhGia", maDanhGia);

            using var rd = await cmd.ExecuteReaderAsync();
            if (await rd.ReadAsync())
            {
                return DocDanhGia(rd);
            }
            return null;
        }

        public async Task<List<DanhGiaThucTapModel>> LayDanhGiaSinhVienAsync(string tenDangNhap)
        {
            var list = new List<DanhGiaThucTapModel>();
            string sql = @"
                SELECT 
                    COALESCE(dg.MaDanhGia, 0) AS MaDanhGia,
                    nvt.MaNhanVienThucTap,
                    td.MaTaiKhoanCongTy,
                    cty.TenCongTy,
                    cty.DiaChi AS DiaChiCongTy,
                    cty.SDT AS SDTCongTy,
                    cty.Email AS EmailCongTy,
                    sv.MaTaiKhoanSinhVien,
                    sv.TenDangNhap AS TenDangNhapSinhVien,
                    sv.MaSinhVien,
                    sv.HoTen AS HoTenSinhVien,
                    sv.SDT AS SDTSinhVien,
                    sv.Email AS EmailSinhVien,
                    sv.CCCD AS CCCDSinhVien,
                    sv.GioiTinh,
                    sv.NgaySinh,
                    sv.MaKhoa,
                    COALESCE(k.TenKhoa, 'Chưa chọn') AS TenKhoa,
                    sv.MaLop,
                    COALESCE(l.TenLop, 'Chưa chọn') AS TenLop,
                    sv.MaNganh,
                    COALESCE(ng.TenNganh, 'Chưa chọn') AS TenNganh,
                    sv.DiaChiChiTiet AS DiaChiChiTietSinhVien,
                    COALESCE(NULLIF(sv.DiaChi, ''), CONCAT_WS(', ', NULLIF(sv.DiaChiChiTiet, ''), NULLIF(sv.TenPhuongXa, ''), NULLIF(sv.TenTinh, '')), '---') AS DiaChiSinhVien,
                    td.MaDanhMucViTri,
                    COALESCE(dmvt.TenViTri, td.TieuDe, 'Chưa cập nhật') AS TenViTri,
                    td.TieuDe AS TieuDeTuyenDung,
                    nvt.NguoiHuongDan,
                    nvt.SDTNguoiHuongDan,
                    nvt.EmailNguoiHuongDan,
                    nvt.PhongBan,
                    COALESCE(NULLIF(TRIM(nvt.ChucVuThucTap), ''), dmvt.TenViTri, 'Thực tập sinh') AS ChucVuThucTap,
                    nvt.NgayBatDau,
                    nvt.NgayKetThuc,
                    nvt.NgayTiepNhan,
                    nvt.TrangThaiThucTap,
                    dg.DiemCongTy,
                    dg.NhanXetCongTy,
                    dg.NguoiDanhGiaCongTy,
                    COALESCE(dg.TrangThaiDuyetCongTy, 0) AS TrangThaiDuyetCongTy,
                    dg.NgayCongTyDanhGia,
                    dg.MaTaiKhoanGiaoVien,
                    gv.TenDangNhap AS TenGiaoVien,
                    dg.DiemGiaoVien,
                    dg.NhanXetGiaoVien,
                    COALESCE(dg.TrangThaiDuyetGiaoVien, 0) AS TrangThaiDuyetGiaoVien,
                    dg.NgayGiaoVienDanhGia,
                    COALESCE(dg.TrangThai, 1) AS TrangThai,
                    CASE 
                        WHEN dg.TrangThai = 2 THEN 'Công ty đã đánh giá'
                        WHEN dg.TrangThai = 3 THEN 'Hoàn thành đánh giá'
                        ELSE 'Chờ đánh giá'
                    END AS TenTrangThai,
                    COALESCE(dg.NgayTao, nvt.NgayTao) AS NgayTao,
                    dg.NgayCapNhat
                FROM NhanVienThucTap nvt
                JOIN NopHoSo hs ON nvt.MaNopHoSo = hs.MaNopHoSo
                JOIN TaiKhoanSinhVien sv ON hs.MaTaiKhoanSinhVien = sv.MaTaiKhoanSinhVien
                JOIN TinTuyenDung td ON hs.MaTinTuyenDung = td.MaTinTuyenDung
                LEFT JOIN DanhMucViTri dmvt ON td.MaDanhMucViTri = dmvt.MaDanhMucViTri
                JOIN TaiKhoanCongTy cty ON td.MaTaiKhoanCongTy = cty.MaTaiKhoanCongTy
                LEFT JOIN DanhGiaThucTap dg ON nvt.MaNhanVienThucTap = dg.MaNhanVienThucTap
                LEFT JOIN TaiKhoanGiaoVien gv ON dg.MaTaiKhoanGiaoVien = gv.MaTaiKhoanGiaoVien
                LEFT JOIN Khoa k ON sv.MaKhoa = k.MaKhoa
                LEFT JOIN Lop l ON sv.MaLop = l.MaLop
                LEFT JOIN Nganh ng ON sv.MaNganh = ng.MaNganh
                WHERE LOWER(TRIM(sv.TenDangNhap)) = LOWER(TRIM(@TenDangNhap))
                  AND nvt.TrangThaiThucTap = 3
                ORDER BY nvt.MaNhanVienThucTap DESC";

            using var conn = Connection();
            await conn.OpenAsync();
            using var cmd = new MySqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@TenDangNhap", tenDangNhap.Trim());

            using var rd = await cmd.ExecuteReaderAsync();
            while (await rd.ReadAsync())
            {
                list.Add(DocDanhGia(rd));
            }
            return list;
        }

        public async Task<bool> XoaDanhGiaAsync(int maDanhGia, int maCongTy)
        {
            string sql = @"
                DELETE FROM DanhGiaThucTap
                WHERE MaDanhGia = @MaDanhGia 
                  AND MaTaiKhoanCongTy = @MaCongTy
                  AND TrangThaiDuyetGiaoVien = 0";

            using var conn = Connection();
            await conn.OpenAsync();
            using var cmd = new MySqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@MaDanhGia", maDanhGia);
            cmd.Parameters.AddWithValue("@MaCongTy", maCongTy);

            return await cmd.ExecuteNonQueryAsync() > 0;
        }

        private DanhGiaThucTapModel DocDanhGia(MySqlDataReader rd)
        {
            return new DanhGiaThucTapModel
            {
                MaDanhGia = Convert.ToInt32(rd["MaDanhGia"]),
                MaNhanVienThucTap = Convert.ToInt32(rd["MaNhanVienThucTap"]),
                MaTaiKhoanCongTy = Convert.ToInt32(rd["MaTaiKhoanCongTy"]),
                TenCongTy = rd["TenCongTy"]?.ToString() ?? "",
                DiaChiCongTy = rd["DiaChiCongTy"]?.ToString(),
                SDTCongTy = rd["SDTCongTy"]?.ToString(),
                EmailCongTy = rd["EmailCongTy"]?.ToString(),

                MaTaiKhoanSinhVien = Convert.ToInt32(rd["MaTaiKhoanSinhVien"]),
                TenDangNhapSinhVien = rd["TenDangNhapSinhVien"]?.ToString() ?? "",
                MaSinhVien = rd["MaSinhVien"]?.ToString() ?? "",
                HoTenSinhVien = rd["HoTenSinhVien"]?.ToString() ?? "",
                SDTSinhVien = rd["SDTSinhVien"]?.ToString(),
                EmailSinhVien = rd["EmailSinhVien"]?.ToString(),
                CCCDSinhVien = rd["CCCDSinhVien"]?.ToString(),
                GioiTinh = rd["GioiTinh"]?.ToString(),
                NgaySinh = rd["NgaySinh"] == DBNull.Value ? null : Convert.ToDateTime(rd["NgaySinh"]),

                MaKhoa = rd["MaKhoa"] == DBNull.Value ? null : Convert.ToInt32(rd["MaKhoa"]),
                TenKhoa = rd["TenKhoa"]?.ToString() ?? "",
                MaLop = rd["MaLop"] == DBNull.Value ? null : Convert.ToInt32(rd["MaLop"]),
                TenLop = rd["TenLop"]?.ToString() ?? "",
                MaNganh = rd["MaNganh"] == DBNull.Value ? null : Convert.ToInt32(rd["MaNganh"]),
                TenNganh = rd["TenNganh"]?.ToString() ?? "",

                DiaChiChiTietSinhVien = rd["DiaChiChiTietSinhVien"]?.ToString(),
                DiaChiSinhVien = rd["DiaChiSinhVien"]?.ToString() ?? "",

                MaDanhMucViTri = rd["MaDanhMucViTri"] == DBNull.Value ? null : Convert.ToInt32(rd["MaDanhMucViTri"]),
                TenViTri = rd["TenViTri"]?.ToString() ?? "",
                TieuDeTuyenDung = rd["TieuDeTuyenDung"]?.ToString(),

                NguoiHuongDan = rd["NguoiHuongDan"]?.ToString(),
                SDTNguoiHuongDan = rd["SDTNguoiHuongDan"]?.ToString(),
                EmailNguoiHuongDan = rd["EmailNguoiHuongDan"]?.ToString(),
                PhongBan = rd["PhongBan"]?.ToString(),
                ChucVuThucTap = rd["ChucVuThucTap"]?.ToString(),

                NgayBatDau = rd["NgayBatDau"] == DBNull.Value ? null : Convert.ToDateTime(rd["NgayBatDau"]),
                NgayKetThuc = rd["NgayKetThuc"] == DBNull.Value ? null : Convert.ToDateTime(rd["NgayKetThuc"]),
                NgayTiepNhan = Convert.ToDateTime(rd["NgayTiepNhan"]),
                TrangThaiThucTap = Convert.ToInt32(rd["TrangThaiThucTap"]),

                DiemCongTy = rd["DiemCongTy"] == DBNull.Value ? null : Convert.ToDecimal(rd["DiemCongTy"]),
                NhanXetCongTy = rd["NhanXetCongTy"]?.ToString(),
                NguoiDanhGiaCongTy = rd["NguoiDanhGiaCongTy"]?.ToString(),
                TrangThaiDuyetCongTy = Convert.ToInt32(rd["TrangThaiDuyetCongTy"]),
                NgayCongTyDanhGia = rd["NgayCongTyDanhGia"] == DBNull.Value ? null : Convert.ToDateTime(rd["NgayCongTyDanhGia"]),

                MaTaiKhoanGiaoVien = rd["MaTaiKhoanGiaoVien"] == DBNull.Value ? null : Convert.ToInt32(rd["MaTaiKhoanGiaoVien"]),
                TenGiaoVien = rd["TenGiaoVien"]?.ToString(),
                DiemGiaoVien = rd["DiemGiaoVien"] == DBNull.Value ? null : Convert.ToDecimal(rd["DiemGiaoVien"]),
                NhanXetGiaoVien = rd["NhanXetGiaoVien"]?.ToString(),
                TrangThaiDuyetGiaoVien = Convert.ToInt32(rd["TrangThaiDuyetGiaoVien"]),
                NgayGiaoVienDanhGia = rd["NgayGiaoVienDanhGia"] == DBNull.Value ? null : Convert.ToDateTime(rd["NgayGiaoVienDanhGia"]),

                TrangThai = Convert.ToInt32(rd["TrangThai"]),
                TenTrangThai = rd["TenTrangThai"]?.ToString() ?? "",
                NgayTao = Convert.ToDateTime(rd["NgayTao"]),
                NgayCapNhat = rd["NgayCapNhat"] == DBNull.Value ? null : Convert.ToDateTime(rd["NgayCapNhat"])
            };
        }
    }
}
