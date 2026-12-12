using MySqlConnector;
using Microsoft.Extensions.Configuration;
using System.Collections.Generic;

namespace qlthuctapsv.Models.giaovien.thongtintruong.nganh
{
    public class nganhDBHandle
    {
        private readonly string connectionString;

        public nganhDBHandle(IConfiguration configuration)
        {
            connectionString = configuration.GetConnectionString("KetNoiSQL");
        }

        public List<nganhModel> GetAll()
        {
            var danhSach = new List<nganhModel>();

            using (var conn = new MySqlConnection(connectionString))
            {
                conn.Open();

                string sql = "SELECT * FROM nganh ORDER BY MaNganh";

                using (var cmd = new MySqlCommand(sql, conn))
                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        danhSach.Add(new nganhModel
                        {
                            MaNganh = reader.GetInt32("MaNganh"),
                            TenNganh = reader.GetString("TenNganh")
                        });
                    }
                }
            }

            return danhSach;
        }

        public nganhModel GetById(int id)
        {
            using (var conn = new MySqlConnection(connectionString))
            {
                conn.Open();

                string sql = "SELECT * FROM nganh WHERE MaNganh = @MaNganh";

                using (var cmd = new MySqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@MaNganh", id);

                    using (var reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            return new nganhModel
                            {
                                MaNganh = reader.GetInt32("MaNganh"),
                                TenNganh = reader.GetString("TenNganh")
                            };
                        }
                    }
                }
            }

            return null;
        }

        public bool Them(nganhModel model)
        {
            using (var conn = new MySqlConnection(connectionString))
            {
                conn.Open();

                string sql = "INSERT INTO nganh (TenNganh) VALUES (@TenNganh)";

                using (var cmd = new MySqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@TenNganh", model.TenNganh);

                    return cmd.ExecuteNonQuery() > 0;
                }
            }
        }

        public bool CapNhat(nganhModel model)
        {
            using (var conn = new MySqlConnection(connectionString))
            {
                conn.Open();

                string sql = @"UPDATE nganh
                               SET TenNganh = @TenNganh
                               WHERE MaNganh = @MaNganh";

                using (var cmd = new MySqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@MaNganh", model.MaNganh);
                    cmd.Parameters.AddWithValue("@TenNganh", model.TenNganh);

                    return cmd.ExecuteNonQuery() > 0;
                }
            }
        }

        public bool Xoa(int id)
        {
            using (var conn = new MySqlConnection(connectionString))
            {
                conn.Open();

                string sql = "DELETE FROM nganh WHERE MaNganh = @MaNganh";

                using (var cmd = new MySqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@MaNganh", id);

                    return cmd.ExecuteNonQuery() > 0;
                }
            }
        }
    }
}