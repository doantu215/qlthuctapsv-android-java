using Microsoft.Extensions.Configuration;
using MySqlConnector;
using System.Collections.Generic;

namespace qlthuctapsv.Models.giaovien.thongtintruong.khoa
{
    public class khoaDBHandle
    {
        private readonly string connectionString;

        public khoaDBHandle(IConfiguration configuration)
        {
            connectionString = configuration.GetConnectionString("KetNoiSQL")!;
        }

        // LẤY DANH SÁCH KHOA
        public List<khoaModel> GetAll()
        {
            List<khoaModel> danhSach = new List<khoaModel>();

            using (MySqlConnection conn = new MySqlConnection(connectionString))
            {
                conn.Open();

                string sql = "SELECT * FROM khoa ORDER BY MaKhoa DESC";

                using (MySqlCommand cmd = new MySqlCommand(sql, conn))
                using (MySqlDataReader reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        danhSach.Add(new khoaModel
                        {
                            MaKhoa = reader.GetInt32("MaKhoa"),
                            TenKhoa = reader.GetString("TenKhoa")
                        });
                    }
                }
            }

            return danhSach;
        }

        // LẤY KHOA THEO MÃ
        public khoaModel? GetById(int id)
        {
            using (MySqlConnection conn = new MySqlConnection(connectionString))
            {
                conn.Open();

                string sql = "SELECT * FROM khoa WHERE MaKhoa = @MaKhoa";

                using (MySqlCommand cmd = new MySqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@MaKhoa", id);

                    using (MySqlDataReader reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            return new khoaModel
                            {
                                MaKhoa = reader.GetInt32("MaKhoa"),
                                TenKhoa = reader.GetString("TenKhoa")
                            };
                        }
                    }
                }
            }

            return null;
        }

        // THÊM KHOA
        public bool Them(khoaModel model)
        {
            using (MySqlConnection conn = new MySqlConnection(connectionString))
            {
                conn.Open();

                string sql = "INSERT INTO khoa (TenKhoa) VALUES (@TenKhoa)";

                using (MySqlCommand cmd = new MySqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@TenKhoa", model.TenKhoa);
                    return cmd.ExecuteNonQuery() > 0;
                }
            }
        }

        // CẬP NHẬT KHOA
        public bool CapNhat(khoaModel model)
        {
            using (MySqlConnection conn = new MySqlConnection(connectionString))
            {
                conn.Open();

                string sql = "UPDATE khoa SET TenKhoa = @TenKhoa WHERE MaKhoa = @MaKhoa";

                using (MySqlCommand cmd = new MySqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@MaKhoa", model.MaKhoa);
                    cmd.Parameters.AddWithValue("@TenKhoa", model.TenKhoa);

                    return cmd.ExecuteNonQuery() > 0;
                }
            }
        }

        // XÓA KHOA
        public bool Xoa(int id)
        {
            using (MySqlConnection conn = new MySqlConnection(connectionString))
            {
                conn.Open();

                string sql = "DELETE FROM khoa WHERE MaKhoa = @MaKhoa";

                using (MySqlCommand cmd = new MySqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@MaKhoa", id);
                    return cmd.ExecuteNonQuery() > 0;
                }
            }
        }
    }
}