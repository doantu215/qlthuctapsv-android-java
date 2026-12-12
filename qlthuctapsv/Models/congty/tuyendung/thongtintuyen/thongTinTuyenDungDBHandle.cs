using System;
using System.Collections.Generic;
using MySqlConnector;
using Microsoft.Extensions.Configuration;

namespace qlthuctapsv.Models.congty.tuyendung.thongtintuyen
{
    public class ThongTinTuyenDungDBHandle
    {
        private readonly string connectionString;

        public ThongTinTuyenDungDBHandle(IConfiguration configuration)
        {
            connectionString = configuration.GetConnectionString("KetNoiSQL")!;
        }

        private MySqlConnection Connection() => new MySqlConnection(connectionString);

        public string LayDiaChiCongTy(int maTaiKhoanCongTy)
        {
            using MySqlConnection conn = Connection();
            string sql = "SELECT DiaChi FROM TaiKhoanCongTy WHERE MaTaiKhoanCongTy = @MaTaiKhoanCongTy LIMIT 1";
            using MySqlCommand cmd = new MySqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@MaTaiKhoanCongTy", maTaiKhoanCongTy);
            conn.Open();
            object? result = cmd.ExecuteScalar();
            return result == null || result == DBNull.Value ? "" : result.ToString() ?? "";
        }

        private thongTInTuyenModel MapToModel(MySqlDataReader reader)
        {
            return new thongTInTuyenModel
            {
                MaTinTuyenDung = Convert.ToInt32(reader["MaTinTuyenDung"]),
                MaTaiKhoanCongTy = Convert.ToInt32(reader["MaTaiKhoanCongTy"]),
                MaDanhMucViTri = Convert.ToInt32(reader["MaDanhMucViTri"]),
                TenCongTy = reader["TenCongTy"] == DBNull.Value ? "" : reader["TenCongTy"].ToString() ?? "",
                TenViTri = reader["TenViTri"] == DBNull.Value ? "" : reader["TenViTri"].ToString() ?? "",
                TieuDe = reader["TieuDe"].ToString() ?? "",
                SoLuong = Convert.ToInt32(reader["SoLuong"]),
                MucLuong = reader["MucLuong"] == DBNull.Value ? null : reader["MucLuong"].ToString(),
                DiaDiem = reader["DiaDiem"] == DBNull.Value ? null : reader["DiaDiem"].ToString(),
                MoTaCongViec = reader["MoTaCongViec"] == DBNull.Value ? null : reader["MoTaCongViec"].ToString(),
                YeuCau = reader["YeuCau"] == DBNull.Value ? null : reader["YeuCau"].ToString(),
                QuyenLoi = reader["QuyenLoi"] == DBNull.Value ? null : reader["QuyenLoi"].ToString(),
                HanNopHoSo = reader["HanNopHoSo"] == DBNull.Value ? null : Convert.ToDateTime(reader["HanNopHoSo"]),
                TrangThai = Convert.ToBoolean(reader["TrangThai"]),
                NgayDang = Convert.ToDateTime(reader["NgayDang"])
            };
        }

        public bool Them(thongTInTuyenModel model, int maTaiKhoanCongTy)
        {
            using MySqlConnection conn = Connection();

            string sql = @"
                INSERT INTO TinTuyenDung
                    (MaTaiKhoanCongTy, MaDanhMucViTri, TieuDe, SoLuong, MucLuong, DiaDiem, MoTaCongViec, YeuCau, QuyenLoi, HanNopHoSo, TrangThai)
                SELECT tk.MaTaiKhoanCongTy, dm.MaDanhMucViTri, @TieuDe, @SoLuong, @MucLuong, tk.DiaChi, @MoTaCongViec, @YeuCau, @QuyenLoi, @HanNopHoSo, @TrangThai
                FROM TaiKhoanCongTy tk
                INNER JOIN DanhMucViTri dm ON dm.MaTaiKhoanCongTy = tk.MaTaiKhoanCongTy
                WHERE tk.MaTaiKhoanCongTy = @MaTaiKhoanCongTy
                  AND dm.MaDanhMucViTri = @MaDanhMucViTri
                  AND dm.TrangThai = 1";

            using MySqlCommand cmd = new MySqlCommand(sql, conn);

            cmd.Parameters.AddWithValue("@MaTaiKhoanCongTy", maTaiKhoanCongTy);
            cmd.Parameters.AddWithValue("@MaDanhMucViTri", model.MaDanhMucViTri);
            cmd.Parameters.AddWithValue("@TieuDe", model.TieuDe);
            cmd.Parameters.AddWithValue("@SoLuong", model.SoLuong);
            cmd.Parameters.AddWithValue("@MucLuong", (object?)model.MucLuong ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@MoTaCongViec", (object?)model.MoTaCongViec ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@YeuCau", (object?)model.YeuCau ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@QuyenLoi", (object?)model.QuyenLoi ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@HanNopHoSo", (object?)model.HanNopHoSo ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@TrangThai", model.TrangThai);

            conn.Open();
            return cmd.ExecuteNonQuery() > 0;
        }

        public bool CapNhat(thongTInTuyenModel model, int maTaiKhoanCongTy)
        {
            using MySqlConnection conn = Connection();

            string sql = @"
                UPDATE TinTuyenDung t
                INNER JOIN TaiKhoanCongTy tk ON t.MaTaiKhoanCongTy = tk.MaTaiKhoanCongTy
                INNER JOIN DanhMucViTri dm ON dm.MaDanhMucViTri = @MaDanhMucViTri AND dm.MaTaiKhoanCongTy = t.MaTaiKhoanCongTy
                SET t.MaDanhMucViTri = dm.MaDanhMucViTri, t.TieuDe = @TieuDe, t.SoLuong = @SoLuong,
                    t.MucLuong = @MucLuong, t.DiaDiem = tk.DiaChi, t.MoTaCongViec = @MoTaCongViec,
                    t.YeuCau = @YeuCau, t.QuyenLoi = @QuyenLoi, t.HanNopHoSo = @HanNopHoSo, t.TrangThai = @TrangThai
                WHERE t.MaTinTuyenDung = @MaTinTuyenDung AND t.MaTaiKhoanCongTy = @MaTaiKhoanCongTy";

            using MySqlCommand cmd = new MySqlCommand(sql, conn);

            cmd.Parameters.AddWithValue("@MaTinTuyenDung", model.MaTinTuyenDung);
            cmd.Parameters.AddWithValue("@MaTaiKhoanCongTy", maTaiKhoanCongTy);
            cmd.Parameters.AddWithValue("@MaDanhMucViTri", model.MaDanhMucViTri);
            cmd.Parameters.AddWithValue("@TieuDe", model.TieuDe);
            cmd.Parameters.AddWithValue("@SoLuong", model.SoLuong);
            cmd.Parameters.AddWithValue("@MucLuong", (object?)model.MucLuong ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@MoTaCongViec", (object?)model.MoTaCongViec ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@YeuCau", (object?)model.YeuCau ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@QuyenLoi", (object?)model.QuyenLoi ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@HanNopHoSo", (object?)model.HanNopHoSo ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@TrangThai", model.TrangThai);

            conn.Open();
            return cmd.ExecuteNonQuery() > 0;
        }

        public bool Xoa(int maTinTuyenDung, int maTaiKhoanCongTy)
        {
            using MySqlConnection conn = Connection();

            string sql = "DELETE FROM TinTuyenDung WHERE MaTinTuyenDung = @MaTinTuyenDung AND MaTaiKhoanCongTy = @MaTaiKhoanCongTy";
            using MySqlCommand cmd = new MySqlCommand(sql, conn);

            cmd.Parameters.AddWithValue("@MaTinTuyenDung", maTinTuyenDung);
            cmd.Parameters.AddWithValue("@MaTaiKhoanCongTy", maTaiKhoanCongTy);

            conn.Open();
            return cmd.ExecuteNonQuery() > 0;
        }

        public thongTInTuyenModel? GetById(int id, int maTaiKhoanCongTy)
        {
            using MySqlConnection conn = Connection();

            string sql = @"
                SELECT t.MaTinTuyenDung, t.MaTaiKhoanCongTy, t.MaDanhMucViTri,
                       tk.TenCongTy AS TenCongTy, dm.TenViTri AS TenViTri,
                       t.TieuDe, t.SoLuong, t.MucLuong, tk.DiaChi AS DiaDiem,
                       t.MoTaCongViec, t.YeuCau, t.QuyenLoi, t.HanNopHoSo, t.TrangThai, t.NgayDang
                FROM TinTuyenDung t
                INNER JOIN DanhMucViTri dm ON t.MaDanhMucViTri = dm.MaDanhMucViTri AND t.MaTaiKhoanCongTy = dm.MaTaiKhoanCongTy
                INNER JOIN TaiKhoanCongTy tk ON t.MaTaiKhoanCongTy = tk.MaTaiKhoanCongTy
                WHERE t.MaTinTuyenDung = @id AND t.MaTaiKhoanCongTy = @MaTaiKhoanCongTy";

            using MySqlCommand cmd = new MySqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@id", id);
            cmd.Parameters.AddWithValue("@MaTaiKhoanCongTy", maTaiKhoanCongTy);

            conn.Open();
            using MySqlDataReader reader = cmd.ExecuteReader();

            return reader.Read() ? MapToModel(reader) : null;
        }

        public thongTInTuyenModel? GetChiTietChoSinhVien(int maTinTuyenDung)
        {
            using MySqlConnection conn = Connection();

            string sql = @"
                SELECT t.MaTinTuyenDung, t.MaTaiKhoanCongTy, t.MaDanhMucViTri,
                       tk.TenCongTy AS TenCongTy, dm.TenViTri AS TenViTri,
                       t.TieuDe, t.SoLuong, t.MucLuong, tk.DiaChi AS DiaDiem,
                       t.MoTaCongViec, t.YeuCau, t.QuyenLoi, t.HanNopHoSo, t.TrangThai, t.NgayDang
                FROM TinTuyenDung t
                INNER JOIN DanhMucViTri dm ON t.MaDanhMucViTri = dm.MaDanhMucViTri AND t.MaTaiKhoanCongTy = dm.MaTaiKhoanCongTy
                INNER JOIN TaiKhoanCongTy tk ON t.MaTaiKhoanCongTy = tk.MaTaiKhoanCongTy
                WHERE t.MaTinTuyenDung = @MaTinTuyenDung
                  AND t.TrangThai = 1
                  AND dm.TrangThai = 1
                  AND t.SoLuong > 0
                  AND (t.HanNopHoSo IS NULL OR t.HanNopHoSo >= CURDATE())
                LIMIT 1";

            using MySqlCommand cmd = new MySqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@MaTinTuyenDung", maTinTuyenDung);

            conn.Open();
            using MySqlDataReader reader = cmd.ExecuteReader();

            return reader.Read() ? MapToModel(reader) : null;
        }

        public List<thongTInTuyenModel> GetAll(int maTaiKhoanCongTy)
        {
            List<thongTInTuyenModel> danhSach = new List<thongTInTuyenModel>();
            using MySqlConnection conn = Connection();

            string sql = @"
                SELECT t.MaTinTuyenDung, t.MaTaiKhoanCongTy, t.MaDanhMucViTri,
                       tk.TenCongTy AS TenCongTy, dm.TenViTri AS TenViTri,
                       t.TieuDe, t.SoLuong, t.MucLuong, tk.DiaChi AS DiaDiem,
                       t.MoTaCongViec, t.YeuCau, t.QuyenLoi, t.HanNopHoSo, t.TrangThai, t.NgayDang
                FROM TinTuyenDung t
                INNER JOIN DanhMucViTri dm ON t.MaDanhMucViTri = dm.MaDanhMucViTri AND t.MaTaiKhoanCongTy = dm.MaTaiKhoanCongTy
                INNER JOIN TaiKhoanCongTy tk ON t.MaTaiKhoanCongTy = tk.MaTaiKhoanCongTy
                WHERE t.MaTaiKhoanCongTy = @MaTaiKhoanCongTy
                ORDER BY t.NgayDang DESC";

            using MySqlCommand cmd = new MySqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@MaTaiKhoanCongTy", maTaiKhoanCongTy);

            conn.Open();
            using MySqlDataReader reader = cmd.ExecuteReader();

            while (reader.Read()) danhSach.Add(MapToModel(reader));
            return danhSach;
        }

        public List<thongTInTuyenModel> GetAllDangHoatDong()
        {
            List<thongTInTuyenModel> danhSach = new List<thongTInTuyenModel>();
            using MySqlConnection conn = Connection();

            string sql = @"
                SELECT t.MaTinTuyenDung, t.MaTaiKhoanCongTy, t.MaDanhMucViTri,
                       tk.TenCongTy AS TenCongTy, dm.TenViTri AS TenViTri,
                       t.TieuDe, t.SoLuong, t.MucLuong, tk.DiaChi AS DiaDiem,
                       t.MoTaCongViec, t.YeuCau, t.QuyenLoi, t.HanNopHoSo, t.TrangThai, t.NgayDang
                FROM TinTuyenDung t
                INNER JOIN DanhMucViTri dm ON t.MaDanhMucViTri = dm.MaDanhMucViTri AND t.MaTaiKhoanCongTy = dm.MaTaiKhoanCongTy
                INNER JOIN TaiKhoanCongTy tk ON t.MaTaiKhoanCongTy = tk.MaTaiKhoanCongTy
                WHERE t.TrangThai = 1 AND dm.TrangThai = 1
                  AND t.SoLuong > 0
                  AND (t.HanNopHoSo IS NULL OR t.HanNopHoSo >= CURDATE())
                ORDER BY t.NgayDang DESC";

            using MySqlCommand cmd = new MySqlCommand(sql, conn);

            conn.Open();
            using MySqlDataReader reader = cmd.ExecuteReader();

            while (reader.Read()) danhSach.Add(MapToModel(reader));
            return danhSach;
        }

        public List<thongTInTuyenModel> GetAllDangHoatDong(int maTaiKhoanCongTy)
        {
            List<thongTInTuyenModel> danhSach = new List<thongTInTuyenModel>();
            using MySqlConnection conn = Connection();

            string sql = @"
                SELECT t.MaTinTuyenDung, t.MaTaiKhoanCongTy, t.MaDanhMucViTri,
                       tk.TenCongTy AS TenCongTy, dm.TenViTri AS TenViTri,
                       t.TieuDe, t.SoLuong, t.MucLuong, tk.DiaChi AS DiaDiem,
                       t.MoTaCongViec, t.YeuCau, t.QuyenLoi, t.HanNopHoSo, t.TrangThai, t.NgayDang
                FROM TinTuyenDung t
                INNER JOIN DanhMucViTri dm ON t.MaDanhMucViTri = dm.MaDanhMucViTri AND t.MaTaiKhoanCongTy = dm.MaTaiKhoanCongTy
                INNER JOIN TaiKhoanCongTy tk ON t.MaTaiKhoanCongTy = tk.MaTaiKhoanCongTy
                WHERE t.MaTaiKhoanCongTy = @MaTaiKhoanCongTy
                  AND t.TrangThai = 1 AND dm.TrangThai = 1
                  AND (t.HanNopHoSo IS NULL OR t.HanNopHoSo >= CURDATE())
                ORDER BY t.NgayDang DESC";

            using MySqlCommand cmd = new MySqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@MaTaiKhoanCongTy", maTaiKhoanCongTy);

            conn.Open();
            using MySqlDataReader reader = cmd.ExecuteReader();

            while (reader.Read()) danhSach.Add(MapToModel(reader));
            return danhSach;
        }

        public bool CapNhatTrangThai(int maTinTuyenDung, bool trangThai, int maTaiKhoanCongTy)
        {
            using MySqlConnection conn = Connection();

            string sql = "UPDATE TinTuyenDung SET TrangThai = @TrangThai WHERE MaTinTuyenDung = @MaTinTuyenDung AND MaTaiKhoanCongTy = @MaTaiKhoanCongTy";
            using MySqlCommand cmd = new MySqlCommand(sql, conn);

            cmd.Parameters.AddWithValue("@MaTinTuyenDung", maTinTuyenDung);
            cmd.Parameters.AddWithValue("@MaTaiKhoanCongTy", maTaiKhoanCongTy);
            cmd.Parameters.AddWithValue("@TrangThai", trangThai);

            conn.Open();
            return cmd.ExecuteNonQuery() > 0;
        }
    }
}