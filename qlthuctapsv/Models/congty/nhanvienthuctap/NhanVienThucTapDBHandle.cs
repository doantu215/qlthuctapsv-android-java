using Microsoft.Extensions.Configuration;
using MySqlConnector;
using System;
using System.Collections.Generic;

namespace qlthuctapsv.Models.congty.nhanvienthuctap
{
    public class NhanVienThucTapDBHandle
    {
        private readonly string connectionString;

        public NhanVienThucTapDBHandle(IConfiguration configuration)
        {
            connectionString = configuration.GetConnectionString("KetNoiSQL")
                ?? throw new InvalidOperationException("Không tìm thấy chuỗi kết nối KetNoiSQL");
        }

        private MySqlConnection Connection() => new MySqlConnection(connectionString);

        // =========================================================================
        // CÂU LỆNH SELECT DÙNG CHUNG (ĐÃ SỬA CỘT LOGO VÀ LEFT JOIN)
        // =========================================================================
        private const string SqlSelect = @"
            SELECT
                nv.MaNhanVienThucTap, nv.MaNopHoSo, nv.NgayTiepNhan,
                nv.NgayBatDau, nv.NgayKetThuc, nv.NguoiHuongDan,
                nv.SDTNguoiHuongDan, nv.EmailNguoiHuongDan,
                nv.PhongBan, nv.ChucVuThucTap, nv.TrangThaiThucTap,
                nv.GhiChu, nv.NgayTao, nv.NgayCapNhat,

                sv.MaTaiKhoanSinhVien, sv.TenDangNhap, sv.HoTen,
                sv.MaSinhVien, sv.Email, sv.SDT, sv.CCCD,
                sv.MaLop, sv.MaKhoa, sv.MaNganh,
                k.TenKhoa, l.TenLop, n.TenNganh,

                sv.AnhDaiDien, sv.GioiTinh, sv.NgaySinh,
                sv.MoTaBanThan, sv.CV,

                sv.MaTinh, sv.TenTinh,
                sv.MaPhuongXa, sv.TenPhuongXa,
                sv.DiaChiChiTiet,
                COALESCE(
                    NULLIF(sv.DiaChi, ''),
                    NULLIF(CONCAT_WS(', ',
                        NULLIF(sv.DiaChiChiTiet, ''),
                        NULLIF(sv.TenPhuongXa, ''),
                        NULLIF(sv.TenTinh, '')
                    ), '')
                ) AS DiaChiHienThi,

                sv.TrangThai AS TrangThaiTaiKhoan,
                sv.NgayTao AS NgayTaoTaiKhoan,
                sv.NgayCapNhat AS NgayCapNhatTaiKhoan,

                hs.MaTinTuyenDung, hs.TrangThai AS TrangThaiHoSo,
                hs.NgayNop, hs.NgayXuLy,

                td.TieuDe, dm.MaDanhMucViTri, dm.TenViTri,
                
                cty.MaTaiKhoanCongTy,
                cty.TenCongTy,
                cty.Logo AS LogoCongTy,
                cty.DiaChi AS DiaChiCongTy,
                cty.SDT AS SDTCongTy,
                cty.Email AS EmailCongTy

            FROM NhanVienThucTap nv
            INNER JOIN NopHoSo hs
                ON nv.MaNopHoSo = hs.MaNopHoSo
            INNER JOIN TaiKhoanSinhVien sv
                ON hs.MaTaiKhoanSinhVien = sv.MaTaiKhoanSinhVien
            INNER JOIN TinTuyenDung td
                ON hs.MaTinTuyenDung = td.MaTinTuyenDung
            INNER JOIN TaiKhoanCongTy cty
                ON td.MaTaiKhoanCongTy = cty.MaTaiKhoanCongTy
            LEFT JOIN DanhMucViTri dm
                ON td.MaDanhMucViTri = dm.MaDanhMucViTri
            LEFT JOIN Khoa k
                ON sv.MaKhoa = k.MaKhoa
            LEFT JOIN Lop l
                ON sv.MaLop = l.MaLop
            LEFT JOIN Nganh n
                ON sv.MaNganh = n.MaNganh
        ";

        private NhanVienThucTapModel Map(MySqlDataReader r)
        {
            string? S(string name) =>
                r[name] == DBNull.Value ? null : Convert.ToString(r[name]);

            int I(string name) =>
                r[name] == DBNull.Value ? 0 : Convert.ToInt32(r[name]);

            int? NI(string name) =>
                r[name] == DBNull.Value ? null : Convert.ToInt32(r[name]);

            DateTime D(string name) =>
                r[name] == DBNull.Value ? DateTime.MinValue : Convert.ToDateTime(r[name]);

            DateTime? ND(string name) =>
                r[name] == DBNull.Value ? null : Convert.ToDateTime(r[name]);

            return new NhanVienThucTapModel
            {
                MaNhanVienThucTap = I("MaNhanVienThucTap"),
                MaNopHoSo = I("MaNopHoSo"),
                NgayTiepNhan = D("NgayTiepNhan"),
                NgayBatDau = ND("NgayBatDau"),
                NgayKetThuc = ND("NgayKetThuc"),

                NguoiHuongDan = S("NguoiHuongDan"),
                SDTNguoiHuongDan = S("SDTNguoiHuongDan"),
                EmailNguoiHuongDan = S("EmailNguoiHuongDan"),
                PhongBan = S("PhongBan"),
                ChucVuThucTap = S("ChucVuThucTap"),
                TrangThaiThucTap = I("TrangThaiThucTap"),
                GhiChu = S("GhiChu"),
                NgayTao = D("NgayTao"),
                NgayCapNhat = ND("NgayCapNhat"),

                MaTaiKhoanSinhVien = I("MaTaiKhoanSinhVien"),
                TenDangNhap = S("TenDangNhap"),
                HoTen = S("HoTen"),
                MaSinhVien = S("MaSinhVien"),
                Email = S("Email"),
                SDT = S("SDT"),
                CCCD = S("CCCD"),

                MaLop = NI("MaLop"),
                MaKhoa = NI("MaKhoa"),
                MaNganh = NI("MaNganh"),
                TenKhoa = S("TenKhoa"),
                TenLop = S("TenLop"),
                TenNganh = S("TenNganh"),

                AnhDaiDien = S("AnhDaiDien"),
                GioiTinh = S("GioiTinh"),
                NgaySinh = ND("NgaySinh"),
                MoTaBanThan = S("MoTaBanThan"),
                CV = S("CV"),

                MaTinh = S("MaTinh"),
                TenTinh = S("TenTinh"),
                MaPhuongXa = S("MaPhuongXa"),
                TenPhuongXa = S("TenPhuongXa"),
                DiaChiChiTiet = S("DiaChiChiTiet"),
                DiaChi = S("DiaChiHienThi"),

                TrangThaiTaiKhoan = I("TrangThaiTaiKhoan") == 1,
                NgayTaoTaiKhoan = D("NgayTaoTaiKhoan"),
                NgayCapNhatTaiKhoan = ND("NgayCapNhatTaiKhoan"),

                MaTinTuyenDung = I("MaTinTuyenDung"),
                TrangThaiHoSo = I("TrangThaiHoSo"),
                NgayNop = D("NgayNop"),
                NgayXuLy = ND("NgayXuLy"),

                TieuDe = S("TieuDe"),
                MaDanhMucViTri = I("MaDanhMucViTri"),
                TenViTri = S("TenViTri"),

                MaTaiKhoanCongTy = I("MaTaiKhoanCongTy"),
                TenCongTy = S("TenCongTy"),
                LogoCongTy = S("LogoCongTy"),
                DiaChiCongTy = S("DiaChiCongTy"),
                SDTCongTy = S("SDTCongTy"),
                EmailCongTy = S("EmailCongTy")
            };
        }

        public List<NhanVienThucTapModel> GetAll(
            int maTaiKhoanCongTy,
            string? tuKhoa = null,
            DateTime? tuNgay = null,
            DateTime? denNgay = null)
        {
            var danhSach = new List<NhanVienThucTapModel>();

            string sql = SqlSelect + @"
                WHERE td.MaTaiKhoanCongTy = @MaCongTy";

            if (!string.IsNullOrWhiteSpace(tuKhoa))
                sql += @" AND (
                    sv.HoTen LIKE @TuKhoa
                    OR sv.SDT LIKE @TuKhoa
                    OR sv.CCCD LIKE @TuKhoa
                    OR sv.MaSinhVien LIKE @TuKhoa
                )";

            if (tuNgay.HasValue)
                sql += " AND nv.NgayTiepNhan >= @TuNgay";

            if (denNgay.HasValue)
                sql += " AND nv.NgayTiepNhan < DATE_ADD(@DenNgay, INTERVAL 1 DAY)";

            sql += " ORDER BY nv.NgayTiepNhan DESC, nv.MaNhanVienThucTap DESC";

            using var conn = Connection();
            using var cmd = new MySqlCommand(sql, conn);

            cmd.Parameters.AddWithValue("@MaCongTy", maTaiKhoanCongTy);

            if (!string.IsNullOrWhiteSpace(tuKhoa))
                cmd.Parameters.AddWithValue("@TuKhoa", "%" + tuKhoa.Trim() + "%");

            if (tuNgay.HasValue)
                cmd.Parameters.AddWithValue("@TuNgay", tuNgay.Value.Date);

            if (denNgay.HasValue)
                cmd.Parameters.AddWithValue("@DenNgay", denNgay.Value.Date);

            conn.Open();

            using var reader = cmd.ExecuteReader();
            while (reader.Read())
                danhSach.Add(Map(reader));

            return danhSach;
        }

        public NhanVienThucTapModel? GetById(
            int maNhanVienThucTap,
            int maTaiKhoanCongTy)
        {
            string sql = SqlSelect + @"
                WHERE nv.MaNhanVienThucTap = @MaNhanVien
                AND td.MaTaiKhoanCongTy = @MaCongTy
                LIMIT 1";

            using var conn = Connection();
            using var cmd = new MySqlCommand(sql, conn);

            cmd.Parameters.AddWithValue("@MaNhanVien", maNhanVienThucTap);
            cmd.Parameters.AddWithValue("@MaCongTy", maTaiKhoanCongTy);

            conn.Open();

            using var reader = cmd.ExecuteReader();
            return reader.Read() ? Map(reader) : null;
        }

        public List<NhanVienThucTapModel> GetBySinhVien(int maTaiKhoanSinhVien)
        {
            var danhSach = new List<NhanVienThucTapModel>();
            string sql = SqlSelect + @"
                WHERE sv.MaTaiKhoanSinhVien = @MaSinhVien
                ORDER BY nv.NgayTiepNhan DESC, nv.MaNhanVienThucTap DESC";

            using var conn = Connection();
            using var cmd = new MySqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@MaSinhVien", maTaiKhoanSinhVien);
            conn.Open();

            using var reader = cmd.ExecuteReader();
            while (reader.Read())
                danhSach.Add(Map(reader));

            return danhSach;
        }

        public List<NhanVienThucTapModel> GetByTenDangNhap(string tenDangNhap)
        {
            var danhSach = new List<NhanVienThucTapModel>();
            string sql = SqlSelect + @"
                WHERE LOWER(TRIM(sv.TenDangNhap)) = LOWER(TRIM(@TenDangNhap))
                ORDER BY nv.NgayTiepNhan DESC, nv.MaNhanVienThucTap DESC";

            using var conn = Connection();
            using var cmd = new MySqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@TenDangNhap", tenDangNhap.Trim());
            conn.Open();

            using var reader = cmd.ExecuteReader();
            while (reader.Read())
                danhSach.Add(Map(reader));

            return danhSach;
        }

        public int Them(int maNopHoSo, int maTaiKhoanCongTy)
        {
            using var conn = Connection();
            conn.Open();
            using var tran = conn.BeginTransaction();

            try
            {
                string updateHsSql = @"
                    UPDATE NopHoSo hs
                    INNER JOIN TinTuyenDung td ON hs.MaTinTuyenDung = td.MaTinTuyenDung
                    SET hs.TrangThai = 4, hs.NgayXuLy = NOW()
                    WHERE hs.MaNopHoSo = @MaNopHoSo AND td.MaTaiKhoanCongTy = @MaCongTy";

                using (var cmdUpd = new MySqlCommand(updateHsSql, conn, tran))
                {
                    cmdUpd.Parameters.AddWithValue("@MaNopHoSo", maNopHoSo);
                    cmdUpd.Parameters.AddWithValue("@MaCongTy", maTaiKhoanCongTy);
                    cmdUpd.ExecuteNonQuery();
                }

                string insertNvSql = @"
                    INSERT INTO NhanVienThucTap
                        (MaNopHoSo, NgayTiepNhan, TrangThaiThucTap)
                    SELECT
                        hs.MaNopHoSo, NOW(), 1
                    FROM NopHoSo hs
                    INNER JOIN TinTuyenDung td ON hs.MaTinTuyenDung = td.MaTinTuyenDung
                    WHERE hs.MaNopHoSo = @MaNopHoSo
                        AND td.MaTaiKhoanCongTy = @MaCongTy
                    ON DUPLICATE KEY UPDATE
                        MaNhanVienThucTap = LAST_INSERT_ID(MaNhanVienThucTap);

                    SELECT LAST_INSERT_ID();";

                int idMoi = 0;
                using (var cmdIns = new MySqlCommand(insertNvSql, conn, tran))
                {
                    cmdIns.Parameters.AddWithValue("@MaNopHoSo", maNopHoSo);
                    cmdIns.Parameters.AddWithValue("@MaCongTy", maTaiKhoanCongTy);
                    object? result = cmdIns.ExecuteScalar();
                    if (result != null && result != DBNull.Value)
                        idMoi = Convert.ToInt32(result);
                }

                tran.Commit();
                return idMoi;
            }
            catch
            {
                tran.Rollback();
                throw;
            }
        }

        public bool CapNhat(
            NhanVienThucTapModel model,
            int maTaiKhoanCongTy)
        {
            string sql = @"
                UPDATE NhanVienThucTap nv
                INNER JOIN NopHoSo hs
                    ON nv.MaNopHoSo = hs.MaNopHoSo
                INNER JOIN TinTuyenDung td
                    ON hs.MaTinTuyenDung = td.MaTinTuyenDung
                SET
                    nv.NgayBatDau = @NgayBatDau,
                    nv.NgayKetThuc = @NgayKetThuc,
                    nv.NguoiHuongDan = @NguoiHuongDan,
                    nv.SDTNguoiHuongDan = @SDTNguoiHuongDan,
                    nv.EmailNguoiHuongDan = @EmailNguoiHuongDan,
                    nv.PhongBan = @PhongBan,
                    nv.ChucVuThucTap = @ChucVuThucTap,
                    nv.TrangThaiThucTap = @TrangThaiThucTap,
                    nv.GhiChu = @GhiChu,
                    nv.NgayCapNhat = NOW()
                WHERE nv.MaNhanVienThucTap = @MaNhanVien
                    AND td.MaTaiKhoanCongTy = @MaCongTy";

            using var conn = Connection();
            using var cmd = new MySqlCommand(sql, conn);

            cmd.Parameters.AddWithValue("@NgayBatDau",
                model.NgayBatDau.HasValue
                    ? (object)model.NgayBatDau.Value.Date
                    : DBNull.Value);

            cmd.Parameters.AddWithValue("@NgayKetThuc",
                model.NgayKetThuc.HasValue
                    ? (object)model.NgayKetThuc.Value.Date
                    : DBNull.Value);

            cmd.Parameters.AddWithValue("@NguoiHuongDan",
                (object?)model.NguoiHuongDan ?? DBNull.Value);

            cmd.Parameters.AddWithValue("@SDTNguoiHuongDan",
                (object?)model.SDTNguoiHuongDan ?? DBNull.Value);

            cmd.Parameters.AddWithValue("@EmailNguoiHuongDan",
                (object?)model.EmailNguoiHuongDan ?? DBNull.Value);

            cmd.Parameters.AddWithValue("@PhongBan",
                (object?)model.PhongBan ?? DBNull.Value);

            cmd.Parameters.AddWithValue("@ChucVuThucTap",
                (object?)model.ChucVuThucTap ?? DBNull.Value);

            cmd.Parameters.AddWithValue("@TrangThaiThucTap",
                model.TrangThaiThucTap);

            cmd.Parameters.AddWithValue("@GhiChu",
                (object?)model.GhiChu ?? DBNull.Value);

            cmd.Parameters.AddWithValue("@MaNhanVien",
                model.MaNhanVienThucTap);

            cmd.Parameters.AddWithValue("@MaCongTy",
                maTaiKhoanCongTy);

            conn.Open();

            return cmd.ExecuteNonQuery() > 0;
        }

        public bool Xoa(
            int maNhanVienThucTap,
            int maTaiKhoanCongTy)
        {
            using var conn = Connection();
            conn.Open();
            using var tran = conn.BeginTransaction();

            try
            {
                string sqlTep = @"
                    DELETE t FROM TepBaoCaoNhiemVu t
                    INNER JOIN BaoCaoChiTietNhiemVu bc ON bc.MaBaoCao = t.MaBaoCao
                    INNER JOIN ChiTietNhiemVu ct ON ct.MaChiTiet = bc.MaChiTiet
                    INNER JOIN NhiemVu nv ON nv.MaNhiemVu = ct.MaNhiemVu
                    WHERE nv.MaNhanVienThucTap = @MaNV AND nv.MaTaiKhoanCongTy = @MaCT";
                using (var cmd = new MySqlCommand(sqlTep, conn, tran))
                {
                    cmd.Parameters.AddWithValue("@MaNV", maNhanVienThucTap);
                    cmd.Parameters.AddWithValue("@MaCT", maTaiKhoanCongTy);
                    cmd.ExecuteNonQuery();
                }

                string sqlPhanHoi = @"
                    DELETE ph FROM PhanHoiBaoCaoNhiemVu ph
                    INNER JOIN BaoCaoChiTietNhiemVu bc ON bc.MaBaoCao = ph.MaBaoCao
                    INNER JOIN ChiTietNhiemVu ct ON ct.MaChiTiet = bc.MaChiTiet
                    INNER JOIN NhiemVu nv ON nv.MaNhiemVu = ct.MaNhiemVu
                    WHERE nv.MaNhanVienThucTap = @MaNV AND nv.MaTaiKhoanCongTy = @MaCT";
                using (var cmd = new MySqlCommand(sqlPhanHoi, conn, tran))
                {
                    cmd.Parameters.AddWithValue("@MaNV", maNhanVienThucTap);
                    cmd.Parameters.AddWithValue("@MaCT", maTaiKhoanCongTy);
                    cmd.ExecuteNonQuery();
                }

                string sqlBaoCao = @"
                    DELETE bc FROM BaoCaoChiTietNhiemVu bc
                    INNER JOIN ChiTietNhiemVu ct ON ct.MaChiTiet = bc.MaChiTiet
                    INNER JOIN NhiemVu nv ON nv.MaNhiemVu = ct.MaNhiemVu
                    WHERE nv.MaNhanVienThucTap = @MaNV AND nv.MaTaiKhoanCongTy = @MaCT";
                using (var cmd = new MySqlCommand(sqlBaoCao, conn, tran))
                {
                    cmd.Parameters.AddWithValue("@MaNV", maNhanVienThucTap);
                    cmd.Parameters.AddWithValue("@MaCT", maTaiKhoanCongTy);
                    cmd.ExecuteNonQuery();
                }

                string sqlLsChiTiet = @"
                    DELETE ls FROM LichSuSuaChiTietNhiemVu ls
                    INNER JOIN ChiTietNhiemVu ct ON ct.MaChiTiet = ls.MaChiTiet
                    INNER JOIN NhiemVu nv ON nv.MaNhiemVu = ct.MaNhiemVu
                    WHERE nv.MaNhanVienThucTap = @MaNV AND nv.MaTaiKhoanCongTy = @MaCT";
                using (var cmd = new MySqlCommand(sqlLsChiTiet, conn, tran))
                {
                    cmd.Parameters.AddWithValue("@MaNV", maNhanVienThucTap);
                    cmd.Parameters.AddWithValue("@MaCT", maTaiKhoanCongTy);
                    cmd.ExecuteNonQuery();
                }

                string sqlChiTiet = @"
                    DELETE ct FROM ChiTietNhiemVu ct
                    INNER JOIN NhiemVu nv ON nv.MaNhiemVu = ct.MaNhiemVu
                    WHERE nv.MaNhanVienThucTap = @MaNV AND nv.MaTaiKhoanCongTy = @MaCT";
                using (var cmd = new MySqlCommand(sqlChiTiet, conn, tran))
                {
                    cmd.Parameters.AddWithValue("@MaNV", maNhanVienThucTap);
                    cmd.Parameters.AddWithValue("@MaCT", maTaiKhoanCongTy);
                    cmd.ExecuteNonQuery();
                }

                string sqlLsNhiemVu = @"
                    DELETE ls FROM LichSuSuaNhiemVu ls
                    INNER JOIN NhiemVu nv ON nv.MaNhiemVu = ls.MaNhiemVu
                    WHERE nv.MaNhanVienThucTap = @MaNV AND nv.MaTaiKhoanCongTy = @MaCT";
                using (var cmd = new MySqlCommand(sqlLsNhiemVu, conn, tran))
                {
                    cmd.Parameters.AddWithValue("@MaNV", maNhanVienThucTap);
                    cmd.Parameters.AddWithValue("@MaCT", maTaiKhoanCongTy);
                    cmd.ExecuteNonQuery();
                }

                string sqlNhiemVu = @"
                    DELETE FROM NhiemVu
                    WHERE MaNhanVienThucTap = @MaNV AND MaTaiKhoanCongTy = @MaCT";
                using (var cmd = new MySqlCommand(sqlNhiemVu, conn, tran))
                {
                    cmd.Parameters.AddWithValue("@MaNV", maNhanVienThucTap);
                    cmd.Parameters.AddWithValue("@MaCT", maTaiKhoanCongTy);
                    cmd.ExecuteNonQuery();
                }

                string sqlNv = @"
                    DELETE nv FROM NhanVienThucTap nv
                    INNER JOIN NopHoSo hs ON nv.MaNopHoSo = hs.MaNopHoSo
                    INNER JOIN TinTuyenDung td ON hs.MaTinTuyenDung = td.MaTinTuyenDung
                    WHERE nv.MaNhanVienThucTap = @MaNV AND td.MaTaiKhoanCongTy = @MaCT";
                int rows = 0;
                using (var cmd = new MySqlCommand(sqlNv, conn, tran))
                {
                    cmd.Parameters.AddWithValue("@MaNV", maNhanVienThucTap);
                    cmd.Parameters.AddWithValue("@MaCT", maTaiKhoanCongTy);
                    rows = cmd.ExecuteNonQuery();
                }

                tran.Commit();
                return rows > 0;
            }
            catch
            {
                tran.Rollback();
                throw;
            }
        }

        public string LayTenDangNhapTheoMaNhanVien(int maNhanVien)
        {
            if (maNhanVien <= 0) return "";
            try
            {
                using var conn = Connection();
                conn.Open();
                using var cmd = new MySqlCommand(@"
                    SELECT COALESCE(tk.TenDangNhap, '') AS TenDangNhap
                    FROM NhanVienThucTap nvtt
                    INNER JOIN NopHoSo hs ON hs.MaNopHoSo = nvtt.MaNopHoSo
                    INNER JOIN TaiKhoanSinhVien tk ON tk.MaTaiKhoanSinhVien = hs.MaTaiKhoanSinhVien
                    WHERE nvtt.MaNhanVienThucTap = @MaNV
                    LIMIT 1", conn);
                cmd.Parameters.AddWithValue("@MaNV", maNhanVien);
                var result = cmd.ExecuteScalar();
                return result?.ToString() ?? "";
            }
            catch
            {
                return "";
            }
        }
    }
}