using Microsoft.Extensions.Configuration;
using MySqlConnector;
using System;

namespace qlthuctapsv.Models.giaovien
{
    public class taiKhoanGiaoVienDBHandle
    {
        private readonly string connectionString;

        public taiKhoanGiaoVienDBHandle(IConfiguration configuration)
        {
            connectionString = configuration.GetConnectionString("KetNoiSQL")
                ?? throw new InvalidOperationException(
                    "Không tìm thấy chuỗi kết nối KetNoiSQL.");
        }

        // Lấy tài khoản theo tên đăng nhập
        public taiKhoanGiaoVienModel? GetByTenDangNhap(string tenDangNhap)
        {
            using (MySqlConnection conn = new MySqlConnection(connectionString))
            {
                conn.Open();

                string sql = @"
                    SELECT 
                        MaTaiKhoanGiaoVien,
                        TenDangNhap,
                        MatKhau
                    FROM TaiKhoanGiaoVien
                    WHERE TenDangNhap = @TenDangNhap
                    LIMIT 1";

                using (MySqlCommand cmd = new MySqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@TenDangNhap", tenDangNhap);

                    using (MySqlDataReader reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            return new taiKhoanGiaoVienModel
                            {
                                MaTaiKhoanGiaoVien = Convert.ToInt32(
                                    reader["MaTaiKhoanGiaoVien"]),

                                TenDangNhap = reader["TenDangNhap"].ToString()
                                    ?? string.Empty,

                                MatKhau = reader["MatKhau"].ToString()
                                    ?? string.Empty
                            };
                        }
                    }
                }
            }

            return null;
        }

        // Kiểm tra đăng nhập
        public bool DangNhap(string tenDangNhap, string matKhau)
        {
            var taiKhoan = GetByTenDangNhap(tenDangNhap);

            if (taiKhoan == null)
                return false;

            return taiKhoan.MatKhau == matKhau;
        }
    }
}