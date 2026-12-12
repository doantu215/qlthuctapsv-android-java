using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using MySqlConnector;
using qlthuctapsv.Models.doanhnghiep;

namespace qlthuctapsv.Models.giaovien.doanhnghiep
{
    public class GiaoVienDoanhNghiepDBHandle
    {
        private readonly string connectionString;

        public GiaoVienDoanhNghiepDBHandle(IConfiguration configuration)
        {
            connectionString = configuration.GetConnectionString("KetNoiSQL")
                ?? throw new InvalidOperationException("Không tìm thấy KetNoiSQL");
        }

        private MySqlConnection Connection() => new MySqlConnection(connectionString);

        public async Task<List<TaiKhoanCongTyModel>> LayDanhSachCongTyAsync(string? tuKhoa, string? tinhThanh)
        {
            var list = new List<TaiKhoanCongTyModel>();
            using var conn = Connection();
            await conn.OpenAsync();

            var sql = new StringBuilder(@"
                SELECT MaTaiKhoanCongTy, TenDangNhap, Email, MatKhau,
                       HoTenNguoiDaiDien, SDT, TenCongTy, MaSoThue,
                       MaTinh, TenTinh, MaPhuongXa, TenPhuongXa, DiaChiChiTiet,
                       DiaChi, LinhVucHoatDong, Website, MoTa, Logo,
                       NgayTao, NgayCapNhat
                FROM TaiKhoanCongTy
                WHERE 1=1");

            using var cmd = new MySqlCommand();
            cmd.Connection = conn;

            if (!string.IsNullOrWhiteSpace(tuKhoa))
            {
                sql.Append(" AND (LOWER(TenCongTy) LIKE @TuKhoa OR LOWER(MaSoThue) LIKE @TuKhoa)");
                cmd.Parameters.AddWithValue("@TuKhoa", $"%{tuKhoa.Trim().ToLower()}%");
            }

            if (!string.IsNullOrWhiteSpace(tinhThanh))
            {
                sql.Append(" AND (LOWER(TenTinh) LIKE @TinhThanh OR LOWER(DiaChi) LIKE @TinhThanh)");
                cmd.Parameters.AddWithValue("@TinhThanh", $"%{tinhThanh.Trim().ToLower()}%");
            }

            sql.Append(" ORDER BY MaTaiKhoanCongTy DESC");
            cmd.CommandText = sql.ToString();

            using var rd = await cmd.ExecuteReaderAsync();
            while (await rd.ReadAsync())
            {
                list.Add(new TaiKhoanCongTyModel
                {
                    MaTaiKhoanCongTy = Convert.ToInt32(rd["MaTaiKhoanCongTy"]),
                    TenDangNhap = rd["TenDangNhap"]?.ToString() ?? "",
                    Email = rd["Email"]?.ToString() ?? "",
                    HoTenNguoiDaiDien = rd["HoTenNguoiDaiDien"] == DBNull.Value ? null : rd["HoTenNguoiDaiDien"].ToString(),
                    Sdt = rd["SDT"] == DBNull.Value ? null : rd["SDT"].ToString(),
                    TenCongTy = rd["TenCongTy"]?.ToString() ?? "",
                    MaSoThue = rd["MaSoThue"] == DBNull.Value ? null : rd["MaSoThue"].ToString(),
                    MaTinh = rd["MaTinh"] == DBNull.Value ? null : rd["MaTinh"].ToString(),
                    TenTinh = rd["TenTinh"] == DBNull.Value ? null : rd["TenTinh"].ToString(),
                    MaPhuongXa = rd["MaPhuongXa"] == DBNull.Value ? null : rd["MaPhuongXa"].ToString(),
                    TenPhuongXa = rd["TenPhuongXa"] == DBNull.Value ? null : rd["TenPhuongXa"].ToString(),
                    DiaChiChiTiet = rd["DiaChiChiTiet"] == DBNull.Value ? null : rd["DiaChiChiTiet"].ToString(),
                    DiaChi = rd["DiaChi"] == DBNull.Value ? null : rd["DiaChi"].ToString(),
                    LinhVucHoatDong = rd["LinhVucHoatDong"] == DBNull.Value ? null : rd["LinhVucHoatDong"].ToString(),
                    Website = rd["Website"] == DBNull.Value ? null : rd["Website"].ToString(),
                    MoTa = rd["MoTa"] == DBNull.Value ? null : rd["MoTa"].ToString(),
                    Logo = rd["Logo"] == DBNull.Value ? null : rd["Logo"].ToString(),
                    NgayTao = rd["NgayTao"] == DBNull.Value ? DateTime.MinValue : Convert.ToDateTime(rd["NgayTao"]),
                    NgayCapNhat = rd["NgayCapNhat"] == DBNull.Value ? null : (DateTime?)Convert.ToDateTime(rd["NgayCapNhat"])
                });
            }

            return list;
        }

        public async Task<List<GiaoVienTinTuyenDungModel>> LayDanhSachTuyenDungAsync(string? tuKhoa, string? viTri, string? tinhThanh)
        {
            var list = new List<GiaoVienTinTuyenDungModel>();
            using var conn = Connection();
            await conn.OpenAsync();

            var sql = new StringBuilder(@"
                SELECT t.MaTinTuyenDung, t.MaTaiKhoanCongTy, t.MaDanhMucViTri,
                       tk.TenCongTy AS TenCongTy, tk.Logo AS LogoCongTy,
                       COALESCE(dm.TenViTri, 'Chưa xác định') AS TenViTri,
                       t.TieuDe, t.SoLuong, t.MucLuong,
                       COALESCE(NULLIF(t.DiaDiem, ''), tk.DiaChi, 'Chưa cập nhật') AS DiaDiem,
                       tk.TenTinh AS TenTinh,
                       t.MoTaCongViec, t.YeuCau, t.QuyenLoi, t.HanNopHoSo, t.TrangThai, t.NgayDang
                FROM TinTuyenDung t
                INNER JOIN TaiKhoanCongTy tk ON t.MaTaiKhoanCongTy = tk.MaTaiKhoanCongTy
                LEFT JOIN DanhMucViTri dm ON t.MaDanhMucViTri = dm.MaDanhMucViTri
                WHERE 1=1");

            using var cmd = new MySqlCommand();
            cmd.Connection = conn;

            if (!string.IsNullOrWhiteSpace(tuKhoa))
            {
                sql.Append(" AND (LOWER(tk.TenCongTy) LIKE @TuKhoa OR LOWER(t.TieuDe) LIKE @TuKhoa)");
                cmd.Parameters.AddWithValue("@TuKhoa", $"%{tuKhoa.Trim().ToLower()}%");
            }

            if (!string.IsNullOrWhiteSpace(viTri))
            {
                sql.Append(" AND (LOWER(dm.TenViTri) LIKE @ViTri OR LOWER(t.TieuDe) LIKE @ViTri)");
                cmd.Parameters.AddWithValue("@ViTri", $"%{viTri.Trim().ToLower()}%");
            }

            if (!string.IsNullOrWhiteSpace(tinhThanh))
            {
                sql.Append(" AND (LOWER(tk.TenTinh) LIKE @TinhThanh OR LOWER(COALESCE(NULLIF(t.DiaDiem, ''), tk.DiaChi)) LIKE @TinhThanh)");
                cmd.Parameters.AddWithValue("@TinhThanh", $"%{tinhThanh.Trim().ToLower()}%");
            }

            sql.Append(" ORDER BY t.NgayDang DESC");
            cmd.CommandText = sql.ToString();

            using var rd = await cmd.ExecuteReaderAsync();
            while (await rd.ReadAsync())
            {
                list.Add(new GiaoVienTinTuyenDungModel
                {
                    MaTinTuyenDung = Convert.ToInt32(rd["MaTinTuyenDung"]),
                    MaTaiKhoanCongTy = Convert.ToInt32(rd["MaTaiKhoanCongTy"]),
                    MaDanhMucViTri = rd["MaDanhMucViTri"] == DBNull.Value ? 0 : Convert.ToInt32(rd["MaDanhMucViTri"]),
                    TenCongTy = rd["TenCongTy"]?.ToString() ?? "",
                    LogoCongTy = rd["LogoCongTy"] == DBNull.Value ? null : rd["LogoCongTy"].ToString(),
                    TenViTri = rd["TenViTri"]?.ToString() ?? "",
                    TieuDe = rd["TieuDe"]?.ToString() ?? "",
                    SoLuong = rd["SoLuong"] == DBNull.Value ? 0 : Convert.ToInt32(rd["SoLuong"]),
                    MucLuong = rd["MucLuong"] == DBNull.Value ? null : rd["MucLuong"].ToString(),
                    DiaDiem = rd["DiaDiem"] == DBNull.Value ? null : rd["DiaDiem"].ToString(),
                    TenTinh = rd["TenTinh"] == DBNull.Value ? null : rd["TenTinh"].ToString(),
                    MoTaCongViec = rd["MoTaCongViec"] == DBNull.Value ? null : rd["MoTaCongViec"].ToString(),
                    YeuCau = rd["YeuCau"] == DBNull.Value ? null : rd["YeuCau"].ToString(),
                    QuyenLoi = rd["QuyenLoi"] == DBNull.Value ? null : rd["QuyenLoi"].ToString(),
                    HanNopHoSo = rd["HanNopHoSo"] == DBNull.Value ? null : (DateTime?)Convert.ToDateTime(rd["HanNopHoSo"]),
                    TrangThai = rd["TrangThai"] != DBNull.Value && Convert.ToBoolean(rd["TrangThai"]),
                    NgayDang = rd["NgayDang"] == DBNull.Value ? DateTime.MinValue : Convert.ToDateTime(rd["NgayDang"])
                });
            }

            return list;
        }

        public async Task<List<string>> LayDanhSachTinhThanhCongTyAsync()
        {
            var list = new List<string>();
            using var conn = Connection();
            await conn.OpenAsync();

            var sql = "SELECT DISTINCT TRIM(TenTinh) AS TenTinh FROM TaiKhoanCongTy WHERE TenTinh IS NOT NULL AND TRIM(TenTinh) != '' ORDER BY TenTinh";
            using var cmd = new MySqlCommand(sql, conn);
            using var rd = await cmd.ExecuteReaderAsync();
            while (await rd.ReadAsync())
            {
                var tinh = rd["TenTinh"]?.ToString()?.Trim();
                if (!string.IsNullOrWhiteSpace(tinh) && !list.Contains(tinh))
                {
                    list.Add(tinh);
                }
            }

            var phoBien = new[]
            {
                "Hà Nội", "TP. Hồ Chí Minh", "Đà Nẵng", "Hải Phòng", "Cần Thơ",
                "Bình Dương", "Đồng Nai", "Bà Rịa - Vũng Tàu", "Thừa Thiên Huế",
                "Khánh Hòa", "Quảng Ninh", "Bắc Ninh", "Thái Nguyên", "Lâm Đồng"
            };

            foreach (var p in phoBien)
            {
                if (!list.Contains(p))
                {
                    list.Add(p);
                }
            }

            list.Sort();
            return list;
        }

        public async Task<List<string>> LayDanhSachTinhThanhTuyenDungAsync()
        {
            var list = new List<string>();
            using var conn = Connection();
            await conn.OpenAsync();

            var sql = @"
                SELECT DISTINCT TRIM(tk.TenTinh) AS TenTinh
                FROM TinTuyenDung t
                INNER JOIN TaiKhoanCongTy tk ON t.MaTaiKhoanCongTy = tk.MaTaiKhoanCongTy
                WHERE tk.TenTinh IS NOT NULL AND TRIM(tk.TenTinh) != ''
                ORDER BY TenTinh";

            using var cmd = new MySqlCommand(sql, conn);
            using var rd = await cmd.ExecuteReaderAsync();
            while (await rd.ReadAsync())
            {
                var tinh = rd["TenTinh"]?.ToString()?.Trim();
                if (!string.IsNullOrWhiteSpace(tinh) && !list.Contains(tinh))
                {
                    list.Add(tinh);
                }
            }

            var phoBien = new[]
            {
                "Hà Nội", "TP. Hồ Chí Minh", "Đà Nẵng", "Hải Phòng", "Cần Thơ",
                "Bình Dương", "Đồng Nai", "Bà Rịa - Vũng Tàu", "Thừa Thiên Huế",
                "Khánh Hòa", "Quảng Ninh", "Bắc Ninh", "Thái Nguyên", "Lâm Đồng"
            };

            foreach (var p in phoBien)
            {
                if (!list.Contains(p))
                {
                    list.Add(p);
                }
            }

            list.Sort();
            return list;
        }

        public async Task<List<string>> LayDanhSachViTriAsync()
        {
            var list = new List<string>();
            using var conn = Connection();
            await conn.OpenAsync();

            var sql = @"
                SELECT DISTINCT TRIM(TenViTri) AS TenViTri
                FROM DanhMucViTri
                WHERE TenViTri IS NOT NULL AND TRIM(TenViTri) != ''
                ORDER BY TenViTri";

            using var cmd = new MySqlCommand(sql, conn);
            using var rd = await cmd.ExecuteReaderAsync();
            while (await rd.ReadAsync())
            {
                var viTri = rd["TenViTri"]?.ToString()?.Trim();
                if (!string.IsNullOrWhiteSpace(viTri) && !list.Contains(viTri))
                {
                    list.Add(viTri);
                }
            }

            return list;
        }
    }
}
