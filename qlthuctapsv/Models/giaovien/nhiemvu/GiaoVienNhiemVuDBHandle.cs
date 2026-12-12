using Microsoft.Extensions.Configuration;
using MySqlConnector;
using qlthuctapsv.Models.congty.nhiemvu;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace qlthuctapsv.Models.giaovien.nhiemvu
{
    public class GiaoVienNhiemVuDBHandle
    {
        private readonly string connectionString;

        public GiaoVienNhiemVuDBHandle(IConfiguration configuration)
        {
            connectionString = configuration.GetConnectionString("KetNoiSQL")
                ?? throw new InvalidOperationException("Không tìm thấy KetNoiSQL");
        }

        private MySqlConnection Connection() => new MySqlConnection(connectionString);

        private NhiemVuModel MapNhiemVu(MySqlDataReader r)
        {
            string? S(string n) => r[n] == DBNull.Value ? null : Convert.ToString(r[n]);
            int I(string n) => r[n] == DBNull.Value ? 0 : Convert.ToInt32(r[n]);
            int? NI(string n) => r[n] == DBNull.Value ? null : Convert.ToInt32(r[n]);
            DateTime D(string n) => r[n] == DBNull.Value ? DateTime.MinValue : Convert.ToDateTime(r[n]);
            DateTime? ND(string n) => r[n] == DBNull.Value ? null : Convert.ToDateTime(r[n]);
            decimal M(string n) => r[n] == DBNull.Value ? 0 : Convert.ToDecimal(r[n]);

            return new NhiemVuModel
            {
                MaNhiemVu = I("MaNhiemVu"),
                MaTaiKhoanCongTy = I("MaTaiKhoanCongTy"),
                MaNhanVienThucTap = I("MaNhanVienThucTap"),
                TieuDe = S("TieuDe") ?? "",
                MoTa = S("MoTa"),
                MucDoUuTien = I("MucDoUuTien"),
                NgayGiao = D("NgayGiao"),
                HanHoanThanh = D("HanHoanThanh"),
                TrangThai = I("TrangThai"),
                DaLuuTru = I("DaLuuTru") == 1,
                LyDoLuuTru = S("LyDoLuuTru"),
                NgayLuuTru = ND("NgayLuuTru"),
                MaTaiKhoanSinhVien = I("MaTaiKhoanSinhVien"),
                MaSinhVien = S("MaSinhVien"),
                TenNhanVien = S("TenNhanVien"),
                SDT = S("SDT"),
                CCCD = S("CCCD"),
                MaDanhMucViTri = I("MaDanhMucViTri"),
                TenViTri = S("TenViTri"),
                TenCongTy = S("TenCongTy"),
                TongChiTiet = I("TongChiTiet"),
                SoChiTietHoanThanh = I("SoChiTietHoanThanh"),
                SoChiTietChoDuyet = I("SoChiTietChoDuyet"),
                SoChiTietCanSua = I("SoChiTietCanSua"),
                TienDo = M("TienDo"),
                MaKhoa = NI("MaKhoa"),
                TenKhoa = S("TenKhoa"),
                MaLop = NI("MaLop"),
                TenLop = S("TenLop"),
                MaNganh = NI("MaNganh"),
                TenNganh = S("TenNganh")
            };
        }

        private ChiTietNhiemVuModel MapChiTiet(MySqlDataReader r)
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

        public async Task<List<NhiemVuModel>> LayDanhSachNhiemVuAsync(
            string? tuKhoa, int? maKhoa, int? maNganh, int? maLop, int? trangThai)
        {
            var list = new List<NhiemVuModel>();
            string sql = "SELECT * FROM vw_nhiemvugiaovien WHERE DaLuuTru = 0";

            if (maKhoa.HasValue && maKhoa.Value > 0) sql += " AND MaKhoa = @MaKhoa";
            if (maNganh.HasValue && maNganh.Value > 0) sql += " AND MaNganh = @MaNganh";
            if (maLop.HasValue && maLop.Value > 0) sql += " AND MaLop = @MaLop";
            if (trangThai.HasValue && trangThai.Value >= 0) sql += " AND TrangThai = @TrangThai";

            if (!string.IsNullOrWhiteSpace(tuKhoa))
            {
                sql += @" AND (LOWER(TenNhanVien) LIKE @TuKhoa 
                             OR LOWER(MaSinhVien) LIKE @TuKhoa 
                             OR CCCD LIKE @TuKhoa 
                             OR LOWER(TieuDe) LIKE @TuKhoa 
                             OR LOWER(TenCongTy) LIKE @TuKhoa)";
            }

            sql += " ORDER BY NgayGiao DESC, MaNhiemVu DESC";

            using var conn = Connection();
            await conn.OpenAsync();
            using var cmd = new MySqlCommand(sql, conn);

            if (maKhoa.HasValue && maKhoa.Value > 0) cmd.Parameters.AddWithValue("@MaKhoa", maKhoa.Value);
            if (maNganh.HasValue && maNganh.Value > 0) cmd.Parameters.AddWithValue("@MaNganh", maNganh.Value);
            if (maLop.HasValue && maLop.Value > 0) cmd.Parameters.AddWithValue("@MaLop", maLop.Value);
            if (trangThai.HasValue && trangThai.Value >= 0) cmd.Parameters.AddWithValue("@TrangThai", trangThai.Value);
            if (!string.IsNullOrWhiteSpace(tuKhoa)) cmd.Parameters.AddWithValue("@TuKhoa", $"%{tuKhoa.Trim().ToLower()}%");

            using var rd = await cmd.ExecuteReaderAsync();
            while (await rd.ReadAsync())
            {
                list.Add(MapNhiemVu(rd));
            }

            return list;
        }

        public async Task<NhiemVuModel?> LayNhiemVuTheoIdAsync(int maNhiemVu)
        {
            string sql = "SELECT * FROM vw_nhiemvugiaovien WHERE MaNhiemVu = @MaNV LIMIT 1";
            using var conn = Connection();
            await conn.OpenAsync();
            using var cmd = new MySqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@MaNV", maNhiemVu);

            using var rd = await cmd.ExecuteReaderAsync();
            return await rd.ReadAsync() ? MapNhiemVu(rd) : null;
        }

        public async Task<List<ChiTietNhiemVuModel>> LayDanhSachChiTietAsync(int maNhiemVu)
        {
            var list = new List<ChiTietNhiemVuModel>();
            string sql = "SELECT * FROM vw_chitietnhiemvugiaovien WHERE MaNhiemVu = @MaNV AND DaLuuTru = 0 ORDER BY ThuTu ASC, MaChiTiet ASC";

            using var conn = Connection();
            await conn.OpenAsync();
            using var cmd = new MySqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@MaNV", maNhiemVu);

            using var rd = await cmd.ExecuteReaderAsync();
            while (await rd.ReadAsync())
            {
                list.Add(MapChiTiet(rd));
            }

            return list;
        }

        public async Task<List<BaoCaoModel>> LayBaoCaoChiTietAsync(int maChiTiet)
        {
            var list = new List<BaoCaoModel>();
            string sql = @"
                SELECT * FROM vw_baocaonhiemvudaydu
                WHERE MaChiTiet = @MaCT
                ORDER BY LanGui ASC";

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
                using var cmdTep = new MySqlCommand(
                    "SELECT MaTep, MaBaoCao, LoaiTep, TenTep, DuongDan, LoaiMime, KichThuoc, NgayThem FROM TepBaoCaoNhiemVu WHERE MaBaoCao = @MaBC", conn);
                cmdTep.Parameters.AddWithValue("@MaBC", bc.MaBaoCao);
                using var rdTep = await cmdTep.ExecuteReaderAsync();
                while (await rdTep.ReadAsync())
                {
                    bc.TepDinhKem.Add(new TepBaoCaoModel
                    {
                        MaTep = Convert.ToInt32(rdTep["MaTep"]),
                        MaBaoCao = bc.MaBaoCao,
                        LoaiTep = rdTep["LoaiTep"]?.ToString() ?? "FILE",
                        TenTep = rdTep["TenTep"]?.ToString(),
                        DuongDan = rdTep["DuongDan"]?.ToString() ?? "",
                        LoaiMime = rdTep["LoaiMime"]?.ToString(),
                        KichThuoc = rdTep["KichThuoc"] == DBNull.Value ? null : Convert.ToInt64(rdTep["KichThuoc"]),
                        NgayThem = Convert.ToDateTime(rdTep["NgayThem"])
                    });
                }
            }

            return list;
        }

        public async Task<List<dynamic>> LayDanhSachKhoaAsync()
        {
            var list = new List<dynamic>();
            using var conn = Connection();
            await conn.OpenAsync();
            using var cmd = new MySqlCommand("SELECT MaKhoa, TenKhoa FROM khoa ORDER BY TenKhoa", conn);
            using var rd = await cmd.ExecuteReaderAsync();
            while (await rd.ReadAsync())
            {
                list.Add(new
                {
                    MaKhoa = Convert.ToInt32(rd["MaKhoa"]),
                    TenKhoa = rd["TenKhoa"]?.ToString() ?? ""
                });
            }
            return list;
        }

        public async Task<List<dynamic>> LayDanhSachNganhAsync()
        {
            var list = new List<dynamic>();
            using var conn = Connection();
            await conn.OpenAsync();
            using var cmd = new MySqlCommand("SELECT MaNganh, TenNganh FROM nganh ORDER BY TenNganh", conn);
            using var rd = await cmd.ExecuteReaderAsync();
            while (await rd.ReadAsync())
            {
                list.Add(new
                {
                    MaNganh = Convert.ToInt32(rd["MaNganh"]),
                    TenNganh = rd["TenNganh"]?.ToString() ?? ""
                });
            }
            return list;
        }

        public async Task<List<dynamic>> LayDanhSachLopAsync(int? maKhoa = null, int? maNganh = null)
        {
            var list = new List<dynamic>();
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
                list.Add(new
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
