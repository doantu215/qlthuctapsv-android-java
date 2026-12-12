using Microsoft.Extensions.Configuration;
using MySqlConnector;
using System;
using System.Collections.Generic;

namespace qlthuctapsv.Models.sinhvien.hoso
{
    public class NopHoSoDBHandle
    {
        private readonly string connectionString;

        public NopHoSoDBHandle(IConfiguration configuration)
        {
            connectionString = configuration.GetConnectionString("KetNoiSQL") ?? throw new Exception("Không tìm thấy KetNoiSQL");
        }

        private MySqlConnection Connection() => new MySqlConnection(connectionString);

        private NopHoSoModel MapHoSo(MySqlDataReader r)
        {
            return new NopHoSoModel
            {
                MaNopHoSo = Convert.ToInt32(r["MaNopHoSo"]),
                MaTinTuyenDung = Convert.ToInt32(r["MaTinTuyenDung"]),
                MaTaiKhoanSinhVien = Convert.ToInt32(r["MaTaiKhoanSinhVien"]),
                HoTen = r["HoTen"]?.ToString() ?? "",
                SoDienThoai = r["SoDienThoai"] == DBNull.Value ? null : r["SoDienThoai"].ToString(),
                Email = r["Email"]?.ToString() ?? "",
                GhiChuSinhVien = r["GhiChuSinhVien"] == DBNull.Value ? null : r["GhiChuSinhVien"].ToString(),
                GhiChuCongTy = r["GhiChuCongTy"] == DBNull.Value ? null : r["GhiChuCongTy"].ToString(),
                TrangThai = Convert.ToInt32(r["TrangThai"]),
                NgayHenPhongVan = r["NgayHenPhongVan"] == DBNull.Value ? null : Convert.ToDateTime(r["NgayHenPhongVan"]),
                NgayNop = Convert.ToDateTime(r["NgayNop"]),
                NgayXuLy = r["NgayXuLy"] == DBNull.Value ? null : Convert.ToDateTime(r["NgayXuLy"]),
                TieuDe = r["TieuDe"] == DBNull.Value ? null : r["TieuDe"].ToString(),
                TenCongTy = r["TenCongTy"] == DBNull.Value ? null : r["TenCongTy"].ToString(),
                TenViTri = r["TenViTri"] == DBNull.Value ? null : r["TenViTri"].ToString()
            };
        }

        private string SqlDanhSach()
        {
            return @"SELECT
                h.MaNopHoSo, h.MaTinTuyenDung, h.MaTaiKhoanSinhVien,
                h.HoTen, h.SoDienThoai, h.Email,
                h.GhiChuSinhVien, h.GhiChuCongTy,
                h.TrangThai, h.NgayHenPhongVan, h.NgayNop, h.NgayXuLy,
                t.TieuDe, cty.TenCongTy, dm.TenViTri
            FROM NopHoSo h
            INNER JOIN TinTuyenDung t ON h.MaTinTuyenDung = t.MaTinTuyenDung
            LEFT JOIN TaiKhoanCongTy cty ON t.MaTaiKhoanCongTy = cty.MaTaiKhoanCongTy
            LEFT JOIN DanhMucViTri dm ON t.MaDanhMucViTri = dm.MaDanhMucViTri";
        }

        public (string HoTen, string? SoDienThoai, string Email)? LayThongTinSinhVien(int maTaiKhoanSinhVien)
        {
            using var conn = Connection();
            using var cmd = new MySqlCommand(@"SELECT HoTen, SDT, Email FROM TaiKhoanSinhVien WHERE MaTaiKhoanSinhVien=@id LIMIT 1", conn);
            cmd.Parameters.AddWithValue("@id", maTaiKhoanSinhVien);
            conn.Open();

            using var r = cmd.ExecuteReader();
            if (!r.Read()) return null;

            return (
                r["HoTen"]?.ToString() ?? "",
                r["SDT"] == DBNull.Value ? null : r["SDT"].ToString(),
                r["Email"]?.ToString() ?? ""
            );
        }

        public int LayTrangThaiXacThuc(int maTaiKhoanSinhVien)
        {
            using var conn = Connection();
            using var cmd = new MySqlCommand(@"SELECT TrangThaiXacThuc FROM TaiKhoanSinhVien WHERE MaTaiKhoanSinhVien=@id LIMIT 1", conn);
            cmd.Parameters.AddWithValue("@id", maTaiKhoanSinhVien);
            conn.Open();

            object? result = cmd.ExecuteScalar();
            return result == null || result == DBNull.Value ? 0 : Convert.ToInt32(result);
        }

        public int? LayMaCongTyTheoTinTuyenDung(int maTinTuyenDung)
        {
            using var conn = Connection();
            using var cmd = new MySqlCommand(@"SELECT MaTaiKhoanCongTy FROM TinTuyenDung WHERE MaTinTuyenDung=@id LIMIT 1", conn);
            cmd.Parameters.AddWithValue("@id", maTinTuyenDung);
            conn.Open();

            object? result = cmd.ExecuteScalar();
            return result == null || result == DBNull.Value ? null : Convert.ToInt32(result);
        }

        public bool DaNopHoSo(int maTinTuyenDung, int maTaiKhoanSinhVien)
        {
            using var conn = Connection();
            using var cmd = new MySqlCommand(@"SELECT COUNT(*) FROM NopHoSo WHERE MaTinTuyenDung=@tin AND MaTaiKhoanSinhVien=@sv AND TrangThai != 3", conn);
            cmd.Parameters.AddWithValue("@tin", maTinTuyenDung);
            cmd.Parameters.AddWithValue("@sv", maTaiKhoanSinhVien);
            conn.Open();

            return Convert.ToInt32(cmd.ExecuteScalar()) > 0;
        }

        public int Them(NopHoSoModel model)
        {
            using var conn = Connection();
            conn.Open();
            using var transaction = conn.BeginTransaction();

            try
            {
                using var check = new MySqlCommand(@"SELECT COUNT(*) FROM NopHoSo WHERE MaTinTuyenDung=@tin AND MaTaiKhoanSinhVien=@sv AND TrangThai != 3", conn, transaction);
                check.Parameters.AddWithValue("@tin", model.MaTinTuyenDung);
                check.Parameters.AddWithValue("@sv", model.MaTaiKhoanSinhVien);

                if (Convert.ToInt32(check.ExecuteScalar()) > 0)
                    throw new InvalidOperationException("Sinh viên đã nộp hồ sơ cho tin tuyển dụng này");

                using var cmd = new MySqlCommand(@"INSERT INTO NopHoSo (MaTinTuyenDung,MaTaiKhoanSinhVien,HoTen,SoDienThoai,Email,GhiChuSinhVien,TrangThai,NgayNop) VALUES (@tin,@sv,@ten,@sdt,@email,@ghichu,0,NOW())", conn, transaction);

                cmd.Parameters.AddWithValue("@tin", model.MaTinTuyenDung);
                cmd.Parameters.AddWithValue("@sv", model.MaTaiKhoanSinhVien);
                cmd.Parameters.AddWithValue("@ten", model.HoTen);
                cmd.Parameters.AddWithValue("@sdt", (object?)model.SoDienThoai ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@email", model.Email);
                cmd.Parameters.AddWithValue("@ghichu", (object?)model.GhiChuSinhVien ?? DBNull.Value);

                cmd.ExecuteNonQuery();

                int id = Convert.ToInt32(cmd.LastInsertedId);

                foreach (var tep in model.TepDinhKem ?? new List<TepDinhKemHoSoModel>())
                {
                    using var ct = new MySqlCommand(@"INSERT INTO TepDinhKemHoSo (MaNopHoSo,LoaiTep,TenTep,DuongDan,LoaiMime,KichThuoc) VALUES (@id,@loai,@ten,@duongdan,@mime,@size)", conn, transaction);

                    ct.Parameters.AddWithValue("@id", id);
                    ct.Parameters.AddWithValue("@loai", tep.LoaiTep);
                    ct.Parameters.AddWithValue("@ten", (object?)tep.TenTep ?? DBNull.Value);
                    ct.Parameters.AddWithValue("@duongdan", tep.DuongDan);
                    ct.Parameters.AddWithValue("@mime", (object?)tep.LoaiMime ?? DBNull.Value);
                    ct.Parameters.AddWithValue("@size", (object?)tep.KichThuoc ?? DBNull.Value);

                    ct.ExecuteNonQuery();
                }

                transaction.Commit();
                return id;
            }
            catch
            {
                transaction.Rollback();
                throw;
            }
        }

        public List<NopHoSoModel> GetHoSoSinhVien(int maTaiKhoanSinhVien)
        {
            return LayDanhSach("WHERE h.MaTaiKhoanSinhVien=@id", maTaiKhoanSinhVien);
        }

        public List<NopHoSoModel> GetHoSoCongTy(int maTaiKhoanCongTy)
        {
            return LayDanhSach("WHERE t.MaTaiKhoanCongTy=@id", maTaiKhoanCongTy);
        }

        private List<NopHoSoModel> LayDanhSach(string dieuKien, int id)
        {
            var list = new List<NopHoSoModel>();

            using var conn = Connection();
            using var cmd = new MySqlCommand(SqlDanhSach() + " " + dieuKien + " ORDER BY h.NgayNop DESC", conn);

            cmd.Parameters.AddWithValue("@id", id);
            conn.Open();

            using var r = cmd.ExecuteReader();

            while (r.Read())
                list.Add(MapHoSo(r));

            r.Close();

            foreach (var item in list)
                item.TepDinhKem = GetTepDinhKem(item.MaNopHoSo);

            return list;
        }

        public List<NopHoSoModel> TimKiemHoSoCongTy(int maCongTy, string? tuKhoa, DateTime? tuNgay, DateTime? denNgay, int? trangThai, int? maDanhMucViTri = null)
        {
            var list = new List<NopHoSoModel>();

            using var conn = Connection();

            string sql = SqlDanhSach() + @" WHERE t.MaTaiKhoanCongTy=@congty
                AND (@mavitri IS NULL OR t.MaDanhMucViTri=@mavitri)
                AND (@tukhoa IS NULL OR h.HoTen LIKE @timkiem OR h.SoDienThoai LIKE @timkiem OR h.Email LIKE @timkiem)
                AND (@tungay IS NULL OR h.NgayNop>=@tungay)
                AND (@denngay IS NULL OR h.NgayNop<@denngay)
                AND (@trangthai IS NULL OR h.TrangThai=@trangthai)
                ORDER BY h.NgayNop DESC";

            using var cmd = new MySqlCommand(sql, conn);

            cmd.Parameters.AddWithValue("@congty", maCongTy);
            cmd.Parameters.AddWithValue("@mavitri", maDanhMucViTri.HasValue && maDanhMucViTri.Value > 0 ? (object)maDanhMucViTri.Value : DBNull.Value);
            cmd.Parameters.AddWithValue("@tukhoa", string.IsNullOrWhiteSpace(tuKhoa) ? DBNull.Value : tuKhoa.Trim());
            cmd.Parameters.AddWithValue("@timkiem", "%" + (tuKhoa?.Trim() ?? "") + "%");
            cmd.Parameters.AddWithValue("@tungay", tuNgay.HasValue ? (object)tuNgay.Value.Date : DBNull.Value);
            cmd.Parameters.AddWithValue("@denngay", denNgay.HasValue ? (object)denNgay.Value.Date.AddDays(1) : DBNull.Value);
            cmd.Parameters.AddWithValue("@trangthai", trangThai.HasValue ? (object)trangThai.Value : DBNull.Value);

            conn.Open();

            using var r = cmd.ExecuteReader();

            while (r.Read())
                list.Add(MapHoSo(r));

            r.Close();

            foreach (var item in list)
                item.TepDinhKem = GetTepDinhKem(item.MaNopHoSo);

            return list;
        }

        public NopHoSoModel? GetChiTiet(int id)
        {
            using var conn = Connection();
            using var cmd = new MySqlCommand(SqlDanhSach() + " WHERE h.MaNopHoSo=@id LIMIT 1", conn);

            cmd.Parameters.AddWithValue("@id", id);
            conn.Open();

            using var r = cmd.ExecuteReader();

            NopHoSoModel? item = r.Read() ? MapHoSo(r) : null;

            r.Close();

            if (item != null)
                item.TepDinhKem = GetTepDinhKem(id);

            return item;
        }

        public bool ThuocCongTy(int id, int maCongTy)
        {
            using var conn = Connection();
            using var cmd = new MySqlCommand(@"SELECT COUNT(*) FROM NopHoSo h
                INNER JOIN TinTuyenDung t ON h.MaTinTuyenDung=t.MaTinTuyenDung
                WHERE h.MaNopHoSo=@id AND t.MaTaiKhoanCongTy=@cty", conn);

            cmd.Parameters.AddWithValue("@id", id);
            cmd.Parameters.AddWithValue("@cty", maCongTy);

            conn.Open();

            return Convert.ToInt32(cmd.ExecuteScalar()) > 0;
        }

        public List<TepDinhKemHoSoModel> GetTepDinhKem(int maNopHoSo)
        {
            var list = new List<TepDinhKemHoSoModel>();

            using var conn = Connection();
            using var cmd = new MySqlCommand(@"SELECT MaTep,MaNopHoSo,LoaiTep,TenTep,DuongDan,LoaiMime,KichThuoc,NgayThem FROM TepDinhKemHoSo WHERE MaNopHoSo=@id ORDER BY MaTep ASC", conn);

            cmd.Parameters.AddWithValue("@id", maNopHoSo);
            conn.Open();

            using var r = cmd.ExecuteReader();

            while (r.Read())
            {
                list.Add(new TepDinhKemHoSoModel
                {
                    MaTep = Convert.ToInt32(r["MaTep"]),
                    MaNopHoSo = Convert.ToInt32(r["MaNopHoSo"]),
                    LoaiTep = r["LoaiTep"].ToString() ?? "FILE",
                    TenTep = r["TenTep"] == DBNull.Value ? null : r["TenTep"].ToString(),
                    DuongDan = r["DuongDan"].ToString() ?? "",
                    LoaiMime = r["LoaiMime"] == DBNull.Value ? null : r["LoaiMime"].ToString(),
                    KichThuoc = r["KichThuoc"] == DBNull.Value ? null : Convert.ToInt64(r["KichThuoc"]),
                    NgayThem = Convert.ToDateTime(r["NgayThem"])
                });
            }

            return list;
        }

        public (bool Result, int MaTinTuyenDung, bool SoLuongThayDoi) CapNhatTrangThaiVaTruSoLuong(
            int id,
            int maCongTy,
            int trangThai,
            string? ghiChu,
            DateTime? ngayHen)
        {
            if (trangThai < 0 || trangThai > 4)
                return (false, 0, false);

            if (trangThai == 2 && (!ngayHen.HasValue || ngayHen.Value <= DateTime.Now))
                return (false, 0, false);

            using var conn = Connection();
            conn.Open();
            using var trans = conn.BeginTransaction();

            try
            {
                int trangThaiCu = -1;
                int maTinTuyenDung = 0;

                using (var cmdSelect = new MySqlCommand(@"SELECT h.TrangThai, h.MaTinTuyenDung
                    FROM NopHoSo h
                    INNER JOIN TinTuyenDung t ON h.MaTinTuyenDung = t.MaTinTuyenDung
                    WHERE h.MaNopHoSo = @id AND t.MaTaiKhoanCongTy = @cty FOR UPDATE", conn, trans))
                {
                    cmdSelect.Parameters.AddWithValue("@id", id);
                    cmdSelect.Parameters.AddWithValue("@cty", maCongTy);
                    using var reader = cmdSelect.ExecuteReader();
                    if (reader.Read())
                    {
                        trangThaiCu = Convert.ToInt32(reader["TrangThai"]);
                        maTinTuyenDung = Convert.ToInt32(reader["MaTinTuyenDung"]);
                    }
                    else
                    {
                        trans.Rollback();
                        return (false, 0, false);
                    }
                }

                using (var cmdUpdate = new MySqlCommand(@"UPDATE NopHoSo
                    SET TrangThai = @tt,
                        GhiChuCongTy = @gc,
                        NgayHenPhongVan = @ngay,
                        NgayXuLy = NOW()
                    WHERE MaNopHoSo = @id", conn, trans))
                {
                    cmdUpdate.Parameters.AddWithValue("@tt", trangThai);
                    cmdUpdate.Parameters.AddWithValue("@gc", (object?)ghiChu ?? DBNull.Value);
                    cmdUpdate.Parameters.AddWithValue("@ngay", trangThai == 2 ? (object?)ngayHen ?? DBNull.Value : DBNull.Value);
                    cmdUpdate.Parameters.AddWithValue("@id", id);
                    cmdUpdate.ExecuteNonQuery();
                }

                bool soLuongThayDoi = false;

                if (trangThaiCu != 4 && trangThai == 4)
                {
                    using (var cmdTru = new MySqlCommand(@"UPDATE TinTuyenDung
                        SET SoLuong = GREATEST(0, SoLuong - 1)
                        WHERE MaTinTuyenDung = @tin", conn, trans))
                    {
                        cmdTru.Parameters.AddWithValue("@tin", maTinTuyenDung);
                        cmdTru.ExecuteNonQuery();
                    }

                    using (var cmdTaoNv = new MySqlCommand(@"INSERT INTO NhanVienThucTap
                        (MaNopHoSo, NgayTiepNhan, TrangThaiThucTap)
                        VALUES (@id, NOW(), 1)
                        ON DUPLICATE KEY UPDATE TrangThaiThucTap = 1, NgayCapNhat = NOW()", conn, trans))
                    {
                        cmdTaoNv.Parameters.AddWithValue("@id", id);
                        cmdTaoNv.ExecuteNonQuery();
                    }

                    soLuongThayDoi = true;
                }
                else if (trangThaiCu == 4 && trangThai != 4)
                {
                    using (var cmdCong = new MySqlCommand(@"UPDATE TinTuyenDung
                        SET SoLuong = SoLuong + 1
                        WHERE MaTinTuyenDung = @tin", conn, trans))
                    {
                        cmdCong.Parameters.AddWithValue("@tin", maTinTuyenDung);
                        cmdCong.ExecuteNonQuery();
                    }

                    using (var cmdHuyNv = new MySqlCommand(@"UPDATE NhanVienThucTap
                        SET TrangThaiThucTap = 0, NgayCapNhat = NOW()
                        WHERE MaNopHoSo = @id", conn, trans))
                    {
                        cmdHuyNv.Parameters.AddWithValue("@id", id);
                        cmdHuyNv.ExecuteNonQuery();
                    }

                    soLuongThayDoi = true;
                }

                trans.Commit();
                return (true, maTinTuyenDung, soLuongThayDoi);
            }
            catch
            {
                trans.Rollback();
                throw;
            }
        }

        public bool CapNhatTrangThai(int id, int maCongTy, int trangThai, string? ghiChu, DateTime? ngayHen)
        {
            return CapNhatTrangThaiVaTruSoLuong(id, maCongTy, trangThai, ghiChu, ngayHen).Result;
        }

        public bool XoaHoSo(int id, int maCongTy)
        {
            using var conn = Connection();
            conn.Open();

            using var transaction = conn.BeginTransaction();

            try
            {
                int trangThaiCu = -1;
                int maTinTuyenDung = 0;

                using (var check = new MySqlCommand(@"SELECT h.TrangThai, h.MaTinTuyenDung FROM NopHoSo h
                    INNER JOIN TinTuyenDung t ON h.MaTinTuyenDung=t.MaTinTuyenDung
                    WHERE h.MaNopHoSo=@id AND t.MaTaiKhoanCongTy=@cty FOR UPDATE", conn, transaction))
                {
                    check.Parameters.AddWithValue("@id", id);
                    check.Parameters.AddWithValue("@cty", maCongTy);
                    using var reader = check.ExecuteReader();
                    if (reader.Read())
                    {
                        trangThaiCu = Convert.ToInt32(reader["TrangThai"]);
                        maTinTuyenDung = Convert.ToInt32(reader["MaTinTuyenDung"]);
                    }
                    else
                    {
                        transaction.Rollback();
                        return false;
                    }
                }

                using (var nv = new MySqlCommand(@"DELETE FROM NhanVienThucTap WHERE MaNopHoSo=@id", conn, transaction))
                {
                    nv.Parameters.AddWithValue("@id", id);
                    nv.ExecuteNonQuery();
                }

                using var tep = new MySqlCommand(@"DELETE FROM TepDinhKemHoSo WHERE MaNopHoSo=@id", conn, transaction);
                tep.Parameters.AddWithValue("@id", id);
                tep.ExecuteNonQuery();

                using var hoSo = new MySqlCommand(@"DELETE FROM NopHoSo WHERE MaNopHoSo=@id", conn, transaction);
                hoSo.Parameters.AddWithValue("@id", id);
                hoSo.ExecuteNonQuery();

                if (trangThaiCu == 4 && maTinTuyenDung > 0)
                {
                    using var cmdCong = new MySqlCommand(@"UPDATE TinTuyenDung
                        SET SoLuong = SoLuong + 1
                        WHERE MaTinTuyenDung = @tin", conn, transaction);
                    cmdCong.Parameters.AddWithValue("@tin", maTinTuyenDung);
                    cmdCong.ExecuteNonQuery();
                }

                transaction.Commit();
                return true;
            }
            catch
            {
                transaction.Rollback();
                throw;
            }
        }

        public string LayTenDangNhapTheoMaTaiKhoan(int maTaiKhoanSinhVien)
        {
            if (maTaiKhoanSinhVien <= 0) return "";
            try
            {
                using var conn = Connection();
                conn.Open();
                using var cmd = new MySqlCommand(@"
                    SELECT COALESCE(TenDangNhap, '') FROM TaiKhoanSinhVien
                    WHERE MaTaiKhoanSinhVien = @MaTK
                    LIMIT 1", conn);
                cmd.Parameters.AddWithValue("@MaTK", maTaiKhoanSinhVien);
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