using Microsoft.Extensions.Configuration;
using MySqlConnector;
using System;
using System.Collections.Generic;
using System.Linq;

namespace qlthuctapsv.Models.congty.nhiemvu
{
    public class NhiemVuDBHandle
    {
        private readonly string connectionString;

        public NhiemVuDBHandle(IConfiguration configuration)
        {
            connectionString = configuration.GetConnectionString("KetNoiSQL")
                ?? throw new InvalidOperationException("Không tìm thấy chuỗi kết nối KetNoiSQL");
        }

        private MySqlConnection Connection() => new MySqlConnection(connectionString);

        private const string SqlSelect = @"
            SELECT 
                v.MaNhiemVu, v.MaTaiKhoanCongTy, v.MaNhanVienThucTap,
                v.TieuDe, v.MoTa, v.MucDoUuTien, v.NgayGiao, v.HanHoanThanh,
                v.TrangThai, v.DaLuuTru, v.LyDoLuuTru, v.NgayLuuTru,
                v.MaTaiKhoanSinhVien, v.MaSinhVien, v.TenNhanVien, v.SDT, v.CCCD,
                v.MaDanhMucViTri, v.TenViTri, v.TenCongTy,
                v.TongChiTiet, v.SoChiTietHoanThanh, v.SoChiTietChoDuyet, v.SoChiTietCanSua, v.TienDo,
                v.MaKhoa, v.TenKhoa, v.MaLop, v.TenLop, v.MaNganh, v.TenNganh
            FROM vw_nhiemvugiaovien v
        ";

        // ============== MAP ==============
        private NhiemVuModel Map(MySqlDataReader r)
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

        // ============== ĐỌC ==============
        public List<NhiemVuModel> GetAll(int maCongTy, string? tuKhoa = null, int? trangThai = null, int? maNhanVien = null)
        {
            var list = new List<NhiemVuModel>();
            string sql = SqlSelect + " WHERE v.MaTaiKhoanCongTy = @MaCongTy";

            if (!string.IsNullOrWhiteSpace(tuKhoa))
                sql += " AND (v.TieuDe LIKE @TuKhoa OR v.TenNhanVien LIKE @TuKhoa)";
            if (trangThai.HasValue)
                sql += " AND v.TrangThai = @TrangThai";
            if (maNhanVien.HasValue)
                sql += " AND v.MaNhanVienThucTap = @MaNhanVien";

            sql += " ORDER BY v.NgayGiao DESC, v.MaNhiemVu DESC";

            using var conn = Connection();
            using var cmd = new MySqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@MaCongTy", maCongTy);
            if (!string.IsNullOrWhiteSpace(tuKhoa))
                cmd.Parameters.AddWithValue("@TuKhoa", "%" + tuKhoa.Trim() + "%");
            if (trangThai.HasValue) cmd.Parameters.AddWithValue("@TrangThai", trangThai.Value);
            if (maNhanVien.HasValue) cmd.Parameters.AddWithValue("@MaNhanVien", maNhanVien.Value);

            conn.Open();
            using var rd = cmd.ExecuteReader();
            while (rd.Read()) list.Add(Map(rd));
            return list;
        }

        public NhiemVuModel? GetById(int maNhiemVu, int maCongTy)
        {
            string sql = SqlSelect + " WHERE v.MaNhiemVu = @MaNhiemVu AND v.MaTaiKhoanCongTy = @MaCongTy LIMIT 1";
            using var conn = Connection();
            using var cmd = new MySqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@MaNhiemVu", maNhiemVu);
            cmd.Parameters.AddWithValue("@MaCongTy", maCongTy);
            conn.Open();
            using var rd = cmd.ExecuteReader();
            return rd.Read() ? Map(rd) : null;
        }

        // ============== COMBOBOX ==============
        public List<ViTriChonModel> GetViTriByCongTy(int maCongTy)
        {
            var list = new List<ViTriChonModel>();
            string sql = @"
                SELECT dm.MaDanhMucViTri, dm.TenViTri
                FROM DanhMucViTri dm
                WHERE dm.MaTaiKhoanCongTy = @MaCongTy
                  AND dm.TrangThai = 1
                  AND EXISTS (
                      SELECT 1 FROM TinTuyenDung td 
                      WHERE td.MaDanhMucViTri = dm.MaDanhMucViTri 
                        AND td.MaTaiKhoanCongTy = dm.MaTaiKhoanCongTy
                  )
                ORDER BY dm.TenViTri";

            using var conn = Connection();
            using var cmd = new MySqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@MaCongTy", maCongTy);
            conn.Open();
            using var rd = cmd.ExecuteReader();
            while (rd.Read())
            {
                list.Add(new ViTriChonModel
                {
                    MaDanhMucViTri = rd.GetInt32("MaDanhMucViTri"),
                    TenViTri = rd.GetString("TenViTri")
                });
            }
            return list;
        }

        public List<NhanVienChonModel> GetNhanVienTheoViTri(int maCongTy, int maDanhMucViTri)
        {
            var list = new List<NhanVienChonModel>();
            string sql = @"
                SELECT MaNhanVienThucTap, HoTen, MaSinhVien, SDT
                FROM vw_nhanviengiaonhiemvu
                WHERE MaTaiKhoanCongTy = @MaCongTy
                  AND MaDanhMucViTri = @MaViTri
                ORDER BY HoTen";

            using var conn = Connection();
            using var cmd = new MySqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@MaCongTy", maCongTy);
            cmd.Parameters.AddWithValue("@MaViTri", maDanhMucViTri);
            conn.Open();
            using var rd = cmd.ExecuteReader();
            while (rd.Read())
            {
                list.Add(new NhanVienChonModel
                {
                    MaNhanVienThucTap = rd.GetInt32("MaNhanVienThucTap"),
                    HoTen = rd.GetString("HoTen"),
                    MaSinhVien = rd.IsDBNull(rd.GetOrdinal("MaSinhVien")) ? null : rd.GetString("MaSinhVien"),
                    SDT = rd.IsDBNull(rd.GetOrdinal("SDT")) ? null : rd.GetString("SDT")
                });
            }
            return list;
        }

        // ============== THÊM ==============
        public int Them(NhiemVuModel model, int maCongTy, List<ChiTietInput>? chiTietList = null)
        {
            string checkSql = @"
                SELECT COUNT(1)
                FROM vw_nhanviengiaonhiemvu
                WHERE MaNhanVienThucTap = @MaNV
                  AND MaTaiKhoanCongTy = @MaCongTy";

            string insertNV = @"
                INSERT INTO NhiemVu 
                    (MaNhanVienThucTap, MaTaiKhoanCongTy, TieuDe, MoTa, MucDoUuTien, NgayGiao, HanHoanThanh, TrangThai)
                VALUES 
                    (@MaNV, @MaCongTy, @TieuDe, @MoTa, @MucDoUuTien, NOW(), @HanHoanThanh, 0);
                SELECT LAST_INSERT_ID();";

            string insertCT = @"
                INSERT INTO ChiTietNhiemVu
                    (MaNhiemVu, TenCongViec, MoTa, ThuTu, TrangThai)
                VALUES
                    (@MaNV, @Ten, @MoTa, @ThuTu, 0);";

            using var conn = Connection();
            conn.Open();
            using var tran = conn.BeginTransaction();

            try
            {
                using (var check = new MySqlCommand(checkSql, conn, tran))
                {
                    check.Parameters.AddWithValue("@MaNV", model.MaNhanVienThucTap);
                    check.Parameters.AddWithValue("@MaCongTy", maCongTy);
                    if (Convert.ToInt32(check.ExecuteScalar()) == 0)
                    {
                        tran.Rollback();
                        return 0;
                    }
                }

                int maNV;
                using (var cmd = new MySqlCommand(insertNV, conn, tran))
                {
                    cmd.Parameters.AddWithValue("@MaNV", model.MaNhanVienThucTap);
                    cmd.Parameters.AddWithValue("@MaCongTy", maCongTy);
                    cmd.Parameters.AddWithValue("@TieuDe", model.TieuDe);
                    cmd.Parameters.AddWithValue("@MoTa", (object?)model.MoTa ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@MucDoUuTien", model.MucDoUuTien);
                    cmd.Parameters.AddWithValue("@HanHoanThanh", model.HanHoanThanh);
                    var result = cmd.ExecuteScalar();
                    if (result == null || result == DBNull.Value) { tran.Rollback(); return 0; }
                    maNV = Convert.ToInt32(result);
                }

                if (chiTietList != null && chiTietList.Count > 0)
                {
                    int i = 1;
                    foreach (var ct in chiTietList.Where(x => !string.IsNullOrWhiteSpace(x.TenCongViec)))
                    {
                        using var c = new MySqlCommand(insertCT, conn, tran);
                        c.Parameters.AddWithValue("@MaNV", maNV);
                        c.Parameters.AddWithValue("@Ten", ct.TenCongViec.Trim());
                        c.Parameters.AddWithValue("@MoTa", (object?)ct.MoTa ?? DBNull.Value);
                        c.Parameters.AddWithValue("@ThuTu", ct.ThuTu > 0 ? ct.ThuTu : i);
                        c.ExecuteNonQuery();
                        i++;
                    }
                }

                tran.Commit();
                return maNV;
            }
            catch { tran.Rollback(); throw; }
        }

        // ============== CẬP NHẬT ==============
        public bool CapNhat(NhiemVuModel model, int maCongTy)
        {
            string sql = @"
                UPDATE NhiemVu 
                SET TieuDe = @TieuDe, MoTa = @MoTa, MucDoUuTien = @MucDoUuTien, 
                    HanHoanThanh = @HanHoanThanh, TrangThai = @TrangThai,
                    DaLuuTru = @DaLuuTru, LyDoLuuTru = @LyDoLuuTru, NgayLuuTru = @NgayLuuTru,
                    NgayCapNhat = NOW()
                WHERE MaNhiemVu = @MaNhiemVu AND MaTaiKhoanCongTy = @MaCongTy";

            using var conn = Connection();
            using var cmd = new MySqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@TieuDe", model.TieuDe);
            cmd.Parameters.AddWithValue("@MoTa", (object?)model.MoTa ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@MucDoUuTien", model.MucDoUuTien);
            cmd.Parameters.AddWithValue("@HanHoanThanh", model.HanHoanThanh);
            cmd.Parameters.AddWithValue("@TrangThai", model.TrangThai);
            cmd.Parameters.AddWithValue("@DaLuuTru", model.DaLuuTru ? 1 : 0);
            cmd.Parameters.AddWithValue("@LyDoLuuTru", (object?)model.LyDoLuuTru ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@NgayLuuTru", model.NgayLuuTru.HasValue ? (object)model.NgayLuuTru.Value : DBNull.Value);
            cmd.Parameters.AddWithValue("@MaNhiemVu", model.MaNhiemVu);
            cmd.Parameters.AddWithValue("@MaCongTy", maCongTy);

            conn.Open();
            return cmd.ExecuteNonQuery() > 0;
        }

        // ============== XÓA (CASCADE TOÀN BỘ CÔNG VIỆC CON & BÁO CÁO) ==============
        public bool Xoa(int maNhiemVu, int maCongTy)
        {
            using var conn = Connection();
            conn.Open();
            using var tran = conn.BeginTransaction();

            try
            {
                // 1. Xóa tệp đính kèm của các báo cáo thuộc nhiệm vụ này
                string sqlTep = @"
                    DELETE t FROM TepBaoCaoNhiemVu t
                    INNER JOIN BaoCaoChiTietNhiemVu bc ON bc.MaBaoCao = t.MaBaoCao
                    INNER JOIN ChiTietNhiemVu ct ON ct.MaChiTiet = bc.MaChiTiet
                    INNER JOIN NhiemVu nv ON nv.MaNhiemVu = ct.MaNhiemVu
                    WHERE nv.MaNhiemVu = @MaNV AND nv.MaTaiKhoanCongTy = @MaCT";
                using (var cmd = new MySqlCommand(sqlTep, conn, tran))
                {
                    cmd.Parameters.AddWithValue("@MaNV", maNhiemVu);
                    cmd.Parameters.AddWithValue("@MaCT", maCongTy);
                    cmd.ExecuteNonQuery();
                }

                // 2. Xóa phản hồi của các báo cáo thuộc nhiệm vụ này
                string sqlPhanHoi = @"
                    DELETE ph FROM PhanHoiBaoCaoNhiemVu ph
                    INNER JOIN BaoCaoChiTietNhiemVu bc ON bc.MaBaoCao = ph.MaBaoCao
                    INNER JOIN ChiTietNhiemVu ct ON ct.MaChiTiet = bc.MaChiTiet
                    INNER JOIN NhiemVu nv ON nv.MaNhiemVu = ct.MaNhiemVu
                    WHERE nv.MaNhiemVu = @MaNV AND nv.MaTaiKhoanCongTy = @MaCT";
                using (var cmd = new MySqlCommand(sqlPhanHoi, conn, tran))
                {
                    cmd.Parameters.AddWithValue("@MaNV", maNhiemVu);
                    cmd.Parameters.AddWithValue("@MaCT", maCongTy);
                    cmd.ExecuteNonQuery();
                }

                // 3. Xóa các báo cáo thuộc nhiệm vụ này
                string sqlBaoCao = @"
                    DELETE bc FROM BaoCaoChiTietNhiemVu bc
                    INNER JOIN ChiTietNhiemVu ct ON ct.MaChiTiet = bc.MaChiTiet
                    INNER JOIN NhiemVu nv ON nv.MaNhiemVu = ct.MaNhiemVu
                    WHERE nv.MaNhiemVu = @MaNV AND nv.MaTaiKhoanCongTy = @MaCT";
                using (var cmd = new MySqlCommand(sqlBaoCao, conn, tran))
                {
                    cmd.Parameters.AddWithValue("@MaNV", maNhiemVu);
                    cmd.Parameters.AddWithValue("@MaCT", maCongTy);
                    cmd.ExecuteNonQuery();
                }

                // 4. Xóa lịch sử sửa công việc con thuộc nhiệm vụ này
                string sqlLichSuCT = @"
                    DELETE ls FROM LichSuSuaChiTietNhiemVu ls
                    INNER JOIN ChiTietNhiemVu ct ON ct.MaChiTiet = ls.MaChiTiet
                    INNER JOIN NhiemVu nv ON nv.MaNhiemVu = ct.MaNhiemVu
                    WHERE nv.MaNhiemVu = @MaNV AND nv.MaTaiKhoanCongTy = @MaCT";
                using (var cmd = new MySqlCommand(sqlLichSuCT, conn, tran))
                {
                    cmd.Parameters.AddWithValue("@MaNV", maNhiemVu);
                    cmd.Parameters.AddWithValue("@MaCT", maCongTy);
                    cmd.ExecuteNonQuery();
                }

                // 5. Xóa các công việc con (ChiTietNhiemVu)
                string sqlChiTiet = @"
                    DELETE ct FROM ChiTietNhiemVu ct
                    INNER JOIN NhiemVu nv ON nv.MaNhiemVu = ct.MaNhiemVu
                    WHERE nv.MaNhiemVu = @MaNV AND nv.MaTaiKhoanCongTy = @MaCT";
                using (var cmd = new MySqlCommand(sqlChiTiet, conn, tran))
                {
                    cmd.Parameters.AddWithValue("@MaNV", maNhiemVu);
                    cmd.Parameters.AddWithValue("@MaCT", maCongTy);
                    cmd.ExecuteNonQuery();
                }

                // 6. Xóa lịch sử sửa nhiệm vụ chính
                string sqlLichSuNV = @"
                    DELETE FROM LichSuSuaNhiemVu 
                    WHERE MaNhiemVu = @MaNV";
                using (var cmd = new MySqlCommand(sqlLichSuNV, conn, tran))
                {
                    cmd.Parameters.AddWithValue("@MaNV", maNhiemVu);
                    cmd.ExecuteNonQuery();
                }

                // 7. Cuối cùng, xóa nhiệm vụ chính
                string sqlNhiemVu = @"
                    DELETE FROM NhiemVu 
                    WHERE MaNhiemVu = @MaNV AND MaTaiKhoanCongTy = @MaCT";
                int affectedRows = 0;
                using (var cmd = new MySqlCommand(sqlNhiemVu, conn, tran))
                {
                    cmd.Parameters.AddWithValue("@MaNV", maNhiemVu);
                    cmd.Parameters.AddWithValue("@MaCT", maCongTy);
                    affectedRows = cmd.ExecuteNonQuery();
                }

                tran.Commit();
                return affectedRows > 0;
            }
            catch
            {
                tran.Rollback();
                throw;
            }
        }

        public string LayTenDangNhapTheoNhiemVu(int maNhiemVu)
        {
            if (maNhiemVu <= 0) return "";
            try
            {
                using var conn = Connection();
                conn.Open();
                using var cmd = new MySqlCommand(@"
                    SELECT COALESCE(tk.TenDangNhap, '') AS TenDangNhap
                    FROM NhiemVu nv
                    INNER JOIN NhanVienThucTap nvtt ON nvtt.MaNhanVienThucTap = nv.MaNhanVienThucTap
                    INNER JOIN NopHoSo hs ON hs.MaNopHoSo = nvtt.MaNopHoSo
                    INNER JOIN TaiKhoanSinhVien tk ON tk.MaTaiKhoanSinhVien = hs.MaTaiKhoanSinhVien
                    WHERE nv.MaNhiemVu = @MaNV
                    LIMIT 1", conn);
                cmd.Parameters.AddWithValue("@MaNV", maNhiemVu);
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