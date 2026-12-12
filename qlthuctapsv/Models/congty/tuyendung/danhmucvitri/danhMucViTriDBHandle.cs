
using System;
using System.Collections.Generic;
using MySqlConnector;
using Microsoft.Extensions.Configuration;

namespace qlthuctapsv.Models.congty.tuyendung.danhmucvitri
{
    public class DanhMucViTriDBHandle
    {
        private readonly string connectionString;

        public DanhMucViTriDBHandle(IConfiguration configuration)
        {
            connectionString = configuration.GetConnectionString("KetNoiSQL")!;
        }

        private MySqlConnection Connection()
        {
            return new MySqlConnection(connectionString);
        }

        // ============ THÊM VỊ TRÍ ============
        public bool Them(DanhMucViTriModel model, int maTaiKhoanCongTy)
        {
            using (MySqlConnection con = Connection())
            {
                MySqlCommand cmd = new MySqlCommand(
                    "INSERT INTO DanhMucViTri " +
                    "(MaTaiKhoanCongTy, TenViTri, MoTa, TrangThai) " +
                    "VALUES (@MaTaiKhoanCongTy, @TenViTri, @MoTa, @TrangThai)", con);

                cmd.Parameters.AddWithValue("@MaTaiKhoanCongTy", maTaiKhoanCongTy);
                cmd.Parameters.AddWithValue("@TenViTri", model.TenViTri);
                cmd.Parameters.AddWithValue("@MoTa", (object?)model.MoTa ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@TrangThai", model.TrangThai);

                con.Open();
                return cmd.ExecuteNonQuery() > 0;
            }
        }

        // ============ CẬP NHẬT VỊ TRÍ ============
        public bool CapNhat(DanhMucViTriModel model, int maTaiKhoanCongTy)
        {
            using (MySqlConnection con = Connection())
            {
                MySqlCommand cmd = new MySqlCommand(
                    "UPDATE DanhMucViTri SET " +
                    "TenViTri = @TenViTri, " +
                    "MoTa = @MoTa, " +
                    "TrangThai = @TrangThai " +
                    "WHERE MaDanhMucViTri = @Ma " +
                    "AND MaTaiKhoanCongTy = @MaTaiKhoanCongTy", con);

                cmd.Parameters.AddWithValue("@Ma", model.MaDanhMucViTri);
                cmd.Parameters.AddWithValue("@MaTaiKhoanCongTy", maTaiKhoanCongTy);
                cmd.Parameters.AddWithValue("@TenViTri", model.TenViTri);
                cmd.Parameters.AddWithValue("@MoTa", (object?)model.MoTa ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@TrangThai", model.TrangThai);

                con.Open();
                return cmd.ExecuteNonQuery() > 0;
            }
        }

        // ============ XÓA VỊ TRÍ ============
        public bool Xoa(int maDanhMucViTri, int maTaiKhoanCongTy)
        {
            using (MySqlConnection con = Connection())
            {
                MySqlCommand cmd = new MySqlCommand(
                    "DELETE FROM DanhMucViTri " +
                    "WHERE MaDanhMucViTri = @Ma " +
                    "AND MaTaiKhoanCongTy = @MaTaiKhoanCongTy", con);

                cmd.Parameters.AddWithValue("@Ma", maDanhMucViTri);
                cmd.Parameters.AddWithValue("@MaTaiKhoanCongTy", maTaiKhoanCongTy);

                con.Open();
                return cmd.ExecuteNonQuery() > 0;
            }
        }

        // ============ LẤY THEO ID ============
        public DanhMucViTriModel? GetById(int id, int maTaiKhoanCongTy)
        {
            using (MySqlConnection con = Connection())
            {
                MySqlCommand cmd = new MySqlCommand(
                    "SELECT MaDanhMucViTri, MaTaiKhoanCongTy, " +
                    "TenViTri, MoTa, TrangThai, NgayTao " +
                    "FROM DanhMucViTri " +
                    "WHERE MaDanhMucViTri = @Ma " +
                    "AND MaTaiKhoanCongTy = @MaTaiKhoanCongTy", con);

                cmd.Parameters.AddWithValue("@Ma", id);
                cmd.Parameters.AddWithValue("@MaTaiKhoanCongTy", maTaiKhoanCongTy);

                con.Open();

                using (MySqlDataReader dr = cmd.ExecuteReader())
                {
                    if (dr.Read())
                    {
                        return MapToModel(dr);
                    }
                }
            }

            return null;
        }

        // ============ LẤY TẤT CẢ VỊ TRÍ CỦA CÔNG TY ============
        public List<DanhMucViTriModel> GetAll(int maTaiKhoanCongTy)
        {
            List<DanhMucViTriModel> list = new List<DanhMucViTriModel>();

            using (MySqlConnection con = Connection())
            {
                MySqlCommand cmd = new MySqlCommand(
                    "SELECT MaDanhMucViTri, MaTaiKhoanCongTy, " +
                    "TenViTri, MoTa, TrangThai, NgayTao " +
                    "FROM DanhMucViTri " +
                    "WHERE MaTaiKhoanCongTy = @MaTaiKhoanCongTy " +
                    "ORDER BY MaDanhMucViTri DESC", con);

                cmd.Parameters.AddWithValue("@MaTaiKhoanCongTy", maTaiKhoanCongTy);

                con.Open();

                using (MySqlDataReader dr = cmd.ExecuteReader())
                {
                    while (dr.Read())
                    {
                        list.Add(MapToModel(dr));
                    }
                }
            }

            return list;
        }

        // ============ LẤY VỊ TRÍ ĐANG HOẠT ĐỘNG CỦA CÔNG TY ============
        public List<DanhMucViTriModel> GetAllDangHoatDong(int maTaiKhoanCongTy)
        {
            List<DanhMucViTriModel> list = new List<DanhMucViTriModel>();

            using (MySqlConnection con = Connection())
            {
                MySqlCommand cmd = new MySqlCommand(
                    "SELECT MaDanhMucViTri, MaTaiKhoanCongTy, " +
                    "TenViTri, MoTa, TrangThai, NgayTao " +
                    "FROM DanhMucViTri " +
                    "WHERE TrangThai = 1 " +
                    "AND MaTaiKhoanCongTy = @MaTaiKhoanCongTy " +
                    "ORDER BY TenViTri ASC", con);

                cmd.Parameters.AddWithValue("@MaTaiKhoanCongTy", maTaiKhoanCongTy);

                con.Open();

                using (MySqlDataReader dr = cmd.ExecuteReader())
                {
                    while (dr.Read())
                    {
                        list.Add(MapToModel(dr));
                    }
                }
            }

            return list;
        }

        // ============ KIỂM TRA TÊN VỊ TRÍ TỒN TẠI ============
        public bool KiemTraTenViTriTonTai(
            string tenViTri,
            int maTaiKhoanCongTy)
        {
            using (MySqlConnection con = Connection())
            {
                MySqlCommand cmd = new MySqlCommand(
                    "SELECT COUNT(*) FROM DanhMucViTri " +
                    "WHERE LOWER(TRIM(TenViTri)) = LOWER(TRIM(@TenViTri)) " +
                    "AND MaTaiKhoanCongTy = @MaTaiKhoanCongTy", con);

                cmd.Parameters.AddWithValue("@TenViTri", tenViTri);
                cmd.Parameters.AddWithValue("@MaTaiKhoanCongTy", maTaiKhoanCongTy);

                con.Open();

                return Convert.ToInt32(cmd.ExecuteScalar()) > 0;
            }
        }

        // ============ KIỂM TRA TÊN VỊ TRÍ KHI CẬP NHẬT ============
        public bool KiemTraTenViTriTonTai(
            string tenViTri,
            int maHienTai,
            int maTaiKhoanCongTy)
        {
            using (MySqlConnection con = Connection())
            {
                MySqlCommand cmd = new MySqlCommand(
                    "SELECT COUNT(*) FROM DanhMucViTri " +
                    "WHERE LOWER(TRIM(TenViTri)) = LOWER(TRIM(@TenViTri)) " +
                    "AND MaDanhMucViTri != @Ma " +
                    "AND MaTaiKhoanCongTy = @MaTaiKhoanCongTy", con);

                cmd.Parameters.AddWithValue("@TenViTri", tenViTri);
                cmd.Parameters.AddWithValue("@Ma", maHienTai);
                cmd.Parameters.AddWithValue("@MaTaiKhoanCongTy", maTaiKhoanCongTy);

                con.Open();

                return Convert.ToInt32(cmd.ExecuteScalar()) > 0;
            }
        }

        // ============ ĐỔI TRẠNG THÁI ============
        public bool CapNhatTrangThai(
            int maDanhMucViTri,
            bool trangThai,
            int maTaiKhoanCongTy)
        {
            using (MySqlConnection con = Connection())
            {
                MySqlCommand cmd = new MySqlCommand(
                    "UPDATE DanhMucViTri SET TrangThai = @TrangThai " +
                    "WHERE MaDanhMucViTri = @Ma " +
                    "AND MaTaiKhoanCongTy = @MaTaiKhoanCongTy", con);

                cmd.Parameters.AddWithValue("@Ma", maDanhMucViTri);
                cmd.Parameters.AddWithValue("@TrangThai", trangThai);
                cmd.Parameters.AddWithValue("@MaTaiKhoanCongTy", maTaiKhoanCongTy);

                con.Open();

                return cmd.ExecuteNonQuery() > 0;
            }
        }

        // ============ ĐỔ DỮ LIỆU VÀO MODEL ============
        private DanhMucViTriModel MapToModel(MySqlDataReader dr)
        {
            return new DanhMucViTriModel
            {
                MaDanhMucViTri = Convert.ToInt32(dr["MaDanhMucViTri"]),

                MaTaiKhoanCongTy = Convert.ToInt32(dr["MaTaiKhoanCongTy"]),

                TenViTri = Convert.ToString(dr["TenViTri"])!,

                MoTa = dr["MoTa"] == DBNull.Value
                    ? null
                    : Convert.ToString(dr["MoTa"]),

                TrangThai = Convert.ToBoolean(dr["TrangThai"]),

                NgayTao = Convert.ToDateTime(dr["NgayTao"])
            };
        }
    }
}
