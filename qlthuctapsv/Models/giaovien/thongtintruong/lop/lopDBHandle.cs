using MySqlConnector;
using Microsoft.Extensions.Configuration;
using System.Collections.Generic;

namespace qlthuctapsv.Models.giaovien.thongtintruong.lop
{
    public class lopDBHandle
    {
        private readonly string connectionString;

        public lopDBHandle(IConfiguration configuration)
        {
            connectionString = configuration.GetConnectionString("KetNoiSQL");
        }

        // LẤY DANH SÁCH LỚP
        public List<lopModel> GetAll()
        {
            var danhSach = new List<lopModel>();

            using (var conn = new MySqlConnection(connectionString))
            {
                conn.Open();

                string sql = @"
                    SELECT l.MaLop, l.TenLop, l.MaKhoa, l.MaNganh,
                           k.TenKhoa, n.TenNganh
                    FROM lop l
                    INNER JOIN khoa k ON l.MaKhoa = k.MaKhoa
                    INNER JOIN nganh n ON l.MaNganh = n.MaNganh
                    ORDER BY l.MaLop";

                using (var cmd = new MySqlCommand(sql, conn))
                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        danhSach.Add(new lopModel
                        {
                            MaLop = reader.GetInt32("MaLop"),
                            TenLop = reader.GetString("TenLop"),
                            MaKhoa = reader.GetInt32("MaKhoa"),
                            MaNganh = reader.GetInt32("MaNganh"),
                            TenKhoa = reader.GetString("TenKhoa"),
                            TenNganh = reader.GetString("TenNganh")
                        });
                    }
                }
            }

            return danhSach;
        }

        // LẤY LỚP THEO MÃ
        public lopModel GetById(int id)
        {
            using (var conn = new MySqlConnection(connectionString))
            {
                conn.Open();

                string sql = @"
                    SELECT MaLop, TenLop, MaKhoa, MaNganh
                    FROM lop
                    WHERE MaLop = @MaLop";

                using (var cmd = new MySqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@MaLop", id);

                    using (var reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            return new lopModel
                            {
                                MaLop = reader.GetInt32("MaLop"),
                                TenLop = reader.GetString("TenLop"),
                                MaKhoa = reader.GetInt32("MaKhoa"),
                                MaNganh = reader.GetInt32("MaNganh")
                            };
                        }
                    }
                }
            }

            return null;
        }

        // THÊM LỚP
        public bool Them(lopModel model)
        {
            using (var conn = new MySqlConnection(connectionString))
            {
                conn.Open();

                string sql = @"
                    INSERT INTO lop (TenLop, MaKhoa, MaNganh)
                    VALUES (@TenLop, @MaKhoa, @MaNganh)";

                using (var cmd = new MySqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@TenLop", model.TenLop);
                    cmd.Parameters.AddWithValue("@MaKhoa", model.MaKhoa);
                    cmd.Parameters.AddWithValue("@MaNganh", model.MaNganh);

                    return cmd.ExecuteNonQuery() > 0;
                }
            }
        }

        // CẬP NHẬT LỚP
        public bool CapNhat(lopModel model)
        {
            using (var conn = new MySqlConnection(connectionString))
            {
                conn.Open();

                string sql = @"
                    UPDATE lop
                    SET TenLop = @TenLop,
                        MaKhoa = @MaKhoa,
                        MaNganh = @MaNganh
                    WHERE MaLop = @MaLop";

                using (var cmd = new MySqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@MaLop", model.MaLop);
                    cmd.Parameters.AddWithValue("@TenLop", model.TenLop);
                    cmd.Parameters.AddWithValue("@MaKhoa", model.MaKhoa);
                    cmd.Parameters.AddWithValue("@MaNganh", model.MaNganh);

                    return cmd.ExecuteNonQuery() > 0;
                }
            }
        }

        // XÓA LỚP
        public bool Xoa(int id)
        {
            using (var conn = new MySqlConnection(connectionString))
            {
                conn.Open();

                string sql = "DELETE FROM lop WHERE MaLop = @MaLop";

                using (var cmd = new MySqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@MaLop", id);

                    return cmd.ExecuteNonQuery() > 0;
                }
            }
        }
    }
}