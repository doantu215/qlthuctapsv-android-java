using FirebaseAdmin;
using FirebaseAdmin.Messaging;
using Google.Apis.Auth.OAuth2;
using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;

namespace qlthuctapsv.Services
{
    public class FirebaseNotificationService
    {
        private const string ChannelId = "thong_bao_interngo_v2";

        public FirebaseNotificationService()
        {
            if (FirebaseApp.DefaultInstance != null) return;
            string path = Path.Combine(AppContext.BaseDirectory, "Firebase", "serviceAccountKey.json");
            if (!File.Exists(path)) path = Path.Combine(Directory.GetCurrentDirectory(), "Firebase", "serviceAccountKey.json");
            if (!File.Exists(path)) throw new FileNotFoundException("Không tìm thấy Firebase/serviceAccountKey.json", path);
            FirebaseApp.Create(new AppOptions { Credential = GoogleCredential.FromFile(path) });
            Console.WriteLine("Firebase Admin SDK khởi tạo thành công");
        }

        private static AndroidConfig TaoAndroidConfig(string? title = null, string? body = null)
        {
            return new AndroidConfig { Priority = Priority.High };
        }

        public async Task GuiThongBaoTuyenDungAsync(string thaoTac, int maTinTuyenDung = 0)
        {
            if (thaoTac != "them" && thaoTac != "sua" && thaoTac != "xoa") return;

            string? title = thaoTac == "them" ? "Cơ hội tuyển dụng mới" : null;
            string? body = thaoTac == "them" ? "Có vị trí tuyển dụng thực tập mới vừa được đăng tải. Xem chi tiết và nộp hồ sơ ngay." : null;

            var message = new Message
            {
                Topic = "tuyen_dung",
                Data = new Dictionary<string, string>
                {
                    { "type", "tuyen_dung_changed" },
                    { "action", thaoTac },
                    { "maTinTuyenDung", maTinTuyenDung > 0 ? maTinTuyenDung.ToString() : "" }
                },
                Notification = null,
                Android = TaoAndroidConfig(title, body)
            };

            try
            {
                string response = await FirebaseMessaging.DefaultInstance.SendAsync(message);
                Console.WriteLine("FCM gửi thành công tuyển dụng: " + response + " | " + thaoTac);
            }
            catch (Exception ex)
            {
                Console.WriteLine("FCM gửi lỗi: " + ex.Message);
            }
        }

        public async Task GuiThongBaoNhanVienThucTapAsync(
            string thaoTac,
            int maNhanVien = 0,
            string tenCongTy = "",
            string trangThaiText = "",
            string tenDangNhapSinhVien = "")
        {
            if (thaoTac != "them" && thaoTac != "sua" && thaoTac != "xoa") return;

            string actionStr = $"{thaoTac}|{tenCongTy}|{trangThaiText}|{tenDangNhapSinhVien}";

            string? title = null;
            string? body = null;
            string cty = !string.IsNullOrWhiteSpace(tenCongTy) ? tenCongTy : "Doanh nghiệp";
            if (thaoTac == "them")
            {
                title = "Tiếp nhận thực tập mới";
                body = $"{cty} đã thêm bạn vào danh sách nhân viên thực tập.";
            }
            else if (thaoTac == "sua" && !string.IsNullOrWhiteSpace(trangThaiText))
            {
                title = "Cập nhật trạng thái thực tập";
                body = $"{cty} đã cập nhật trạng thái thực tập của bạn thành: {trangThaiText}.";
            }

            var message = new Message
            {
                Topic = "nhan_vien_thuc_tap",
                Data = new Dictionary<string, string>
                {
                    { "type", "nhan_vien_thuc_tap_changed" },
                    { "action", actionStr },
                    { "maNhanVien", maNhanVien > 0 ? maNhanVien.ToString() : "" },
                    { "tenCongTy", tenCongTy ?? "" },
                    { "trangThaiText", trangThaiText ?? "" },
                    { "tenDangNhapSinhVien", tenDangNhapSinhVien ?? "" }
                },
                Notification = null,
                Android = TaoAndroidConfig(title, body)
            };

            try
            {
                string response = await FirebaseMessaging.DefaultInstance.SendAsync(message);
                Console.WriteLine("FCM gửi thành công NVTT: " + response + " | " + actionStr);
            }
            catch (Exception ex)
            {
                Console.WriteLine("FCM gửi lỗi NVTT: " + ex.Message);
            }
        }

        public async Task GuiThongBaoNhiemVuAsync(
            string thaoTac,
            int maNhiemVu = 0,
            int maChiTiet = 0,
            string tieuDe = "",
            string tenCongTy = "",
            string noiDungPhanHoi = "",
            int trangThai = 0,
            string tenDangNhapSinhVien = "")
        {
            if (thaoTac == "xac_thuc")
            {
                await GuiThongBaoXacThucAsync(maNhiemVu, maChiTiet, "");
                return;
            }

            string actionStr = thaoTac;
            string? title = null;
            string? body = null;
            string cty = !string.IsNullOrWhiteSpace(tenCongTy) ? tenCongTy : "Doanh nghiệp";

            if (thaoTac == "danh_gia")
            {
                actionStr = $"danh_gia|{trangThai}|{tieuDe}|{noiDungPhanHoi}|{tenCongTy}|{tenDangNhapSinhVien}";
                title = trangThai == 3 ? "Phản hồi nhiệm vụ: Đạt yêu cầu" : (trangThai == 4 ? "Phản hồi nhiệm vụ: Yêu cầu sửa lại" : "Phản hồi báo cáo nhiệm vụ");
                body = $"{cty} đã đánh giá công việc {(string.IsNullOrWhiteSpace(tieuDe) ? "nhiệm vụ" : $"\"{tieuDe}\"")}{(string.IsNullOrWhiteSpace(noiDungPhanHoi) ? "." : $". Nhận xét: {noiDungPhanHoi}")}";
            }
            else if (thaoTac == "them")
            {
                actionStr = $"them|{tenCongTy}|{tieuDe}|{tenDangNhapSinhVien}";
                title = "Nhiệm vụ mới được giao";
                body = $"{cty} đã giao nhiệm vụ mới{(string.IsNullOrWhiteSpace(tieuDe) ? "" : $": \"{tieuDe}\"")}.";
            }
            else if (thaoTac == "them_con")
            {
                actionStr = $"them_con|{tenCongTy}|{tieuDe}|{tenDangNhapSinhVien}";
                title = "Công việc thực tập mới";
                body = $"{cty} đã thêm công việc con mới{(string.IsNullOrWhiteSpace(tieuDe) ? "" : $": \"{tieuDe}\"")}.";
            }
            else if (thaoTac == "sua" || thaoTac == "sua_con")
            {
                actionStr = $"sua|{tenCongTy}|{tieuDe}|{tenDangNhapSinhVien}";
                title = "Cập nhật công việc thực tập";
                body = $"{cty} đã cập nhật nội dung công việc{(string.IsNullOrWhiteSpace(tieuDe) ? "" : $" \"{tieuDe}\"")}.";
            }
            else if (thaoTac == "xoa" || thaoTac == "xoa_con")
            {
                actionStr = $"xoa|{tieuDe}|{tenDangNhapSinhVien}";
            }
            else if (thaoTac == "nop_bao_cao")
            {
                actionStr = $"nop_bao_cao|{tieuDe}|{tenDangNhapSinhVien}";
            }

            var message = new Message
            {
                Topic = "nhiem_vu",
                Data = new Dictionary<string, string>
                {
                    { "type", "nhiem_vu_changed" },
                    { "action", actionStr },
                    { "maNhiemVu", maNhiemVu > 0 ? maNhiemVu.ToString() : "" },
                    { "maChiTiet", maChiTiet > 0 ? maChiTiet.ToString() : "" },
                    { "tenNhiemVu", tieuDe ?? "" },
                    { "tenCongTy", tenCongTy ?? "" },
                    { "noiDungPhanHoi", noiDungPhanHoi ?? "" },
                    { "trangThai", trangThai.ToString() },
                    { "tenDangNhapSinhVien", tenDangNhapSinhVien ?? "" }
                },
                Notification = null,
                Android = TaoAndroidConfig(title, body)
            };

            try
            {
                string res = await FirebaseMessaging.DefaultInstance.SendAsync(message);
                Console.WriteLine("FCM gửi thành công Nhiệm vụ: " + res + " | " + actionStr);
            }
            catch (Exception ex)
            {
                Console.WriteLine("FCM gửi lỗi Nhiệm vụ: " + ex.Message);
            }
        }

        public async Task GuiThongBaoHoSoAsync(
            string thaoTac,
            int maNopHoSo = 0,
            int maTaiKhoanSinhVien = 0,
            string tenCongTy = "",
            string trangThaiText = "",
            string ghiChu = "",
            string ngayHen = "",
            string tenDangNhapSinhVien = "")
        {
            if (thaoTac != "them" && thaoTac != "sua" && thaoTac != "xoa") return;

            string actionStr = !string.IsNullOrEmpty(trangThaiText)
                ? $"{thaoTac}|{tenCongTy}|{trangThaiText}|{ghiChu}|{ngayHen}"
                : thaoTac;

            string? title = null;
            string? body = null;
            if (thaoTac == "sua" && !string.IsNullOrWhiteSpace(trangThaiText))
            {
                string cty = !string.IsNullOrWhiteSpace(tenCongTy) ? tenCongTy : "Doanh nghiệp";
                title = "Cập nhật hồ sơ ứng tuyển";
                body = $"{cty} đã cập nhật trạng thái hồ sơ: {trangThaiText}{(string.IsNullOrWhiteSpace(ngayHen) ? "" : $" (Lịch hẹn: {ngayHen})")}.";
            }

            string targetSv = !string.IsNullOrWhiteSpace(tenDangNhapSinhVien)
                ? tenDangNhapSinhVien
                : (maTaiKhoanSinhVien > 0 ? maTaiKhoanSinhVien.ToString() : "");

            var message = new Message
            {
                Topic = "ho_so",
                Data = new Dictionary<string, string>
                {
                    { "type", "ho_so_changed" },
                    { "action", actionStr },
                    { "maNopHoSo", maNopHoSo > 0 ? maNopHoSo.ToString() : "" },
                    { "maTaiKhoanSinhVien", targetSv },
                    { "tenCongTy", tenCongTy ?? "" },
                    { "trangThaiText", trangThaiText ?? "" },
                    { "ghiChu", ghiChu ?? "" }
                },
                Notification = null,
                Android = TaoAndroidConfig(title, body)
            };

            try
            {
                string response = await FirebaseMessaging.DefaultInstance.SendAsync(message);
                Console.WriteLine("FCM gửi thành công Hồ sơ: " + response + " | " + actionStr);
            }
            catch (Exception ex)
            {
                Console.WriteLine("FCM gửi lỗi Hồ sơ: " + ex.Message);
            }
        }

        public async Task GuiThongBaoXacThucAsync(int maTaiKhoanSinhVien, int trangThai = 0, string ghiChu = "")
        {
            await GuiThongBaoXacThucAsync(maTaiKhoanSinhVien.ToString(), trangThai, ghiChu);
        }

        public async Task GuiThongBaoXacThucAsync(string maSinhVien = "", int trangThai = 0, string ghiChu = "")
        {
            string actionStr = $"xac_thuc_changed|{trangThai}|{ghiChu}";
            string? title = null;
            string? body = null;
            if (trangThai == 2)
            {
                title = "Xác thực sinh viên thành công";
                body = "Giáo viên đã phê duyệt hồ sơ xác thực sinh viên của bạn.";
            }
            else if (trangThai == 3)
            {
                title = "Yêu cầu xác thực lại thông tin";
                body = string.IsNullOrWhiteSpace(ghiChu)
                    ? "Giáo viên yêu cầu bạn cập nhật và gửi lại thông tin xác thực."
                    : $"Giáo viên yêu cầu xác thực lại: {ghiChu}";
            }

            var message = new Message
            {
                Topic = "xac_thuc",
                Data = new Dictionary<string, string>
                {
                    { "type", "xac_thuc_changed" },
                    { "action", actionStr },
                    { "maTaiKhoanSinhVien", maSinhVien ?? "" },
                    { "maSinhVien", maSinhVien ?? "" },
                    { "trangThai", trangThai.ToString() },
                    { "ghiChu", ghiChu ?? "" }
                },
                Notification = null,
                Android = TaoAndroidConfig(title, body)
            };

            try
            {
                string res = await FirebaseMessaging.DefaultInstance.SendAsync(message);
                Console.WriteLine("FCM gửi thành công Xác thực: " + res + " | SV: " + maSinhVien + " | Trạng thái: " + trangThai);
            }
            catch (Exception ex)
            {
                Console.WriteLine("FCM gửi lỗi Xác thực: " + ex.Message);
            }
        }

        public async Task GuiThongBaoNhatKyAsync(
            string thaoTac,
            int maNhatKy = 0,
            string nguoiGui = "",
            string tieuDe = "",
            string tenDangNhapSinhVien = "",
            decimal? diem = null,
            string nhanXet = "",
            int? trangThaiDuyet = null)
        {
            string actionStr = thaoTac ?? "";
            string diemStr = diem.HasValue ? diem.Value.ToString("0.##") : "";
            string ttStr = trangThaiDuyet == 1 ? "Đạt" : (trangThaiDuyet == 2 || trangThaiDuyet == 3 ? "Yêu cầu sửa" : "Chờ duyệt");

            string? title = null;
            string? body = null;

            if (thaoTac == "cong_ty_danh_gia" || thaoTac == "giao_vien_danh_gia")
            {
                actionStr = $"{thaoTac}|{nguoiGui}|{tieuDe}|{diemStr}|{ttStr}|{nhanXet}";
                title = "Đánh giá nhật ký thực tập";
                body = thaoTac == "cong_ty_danh_gia"
                    ? $"Doanh nghiệp {nguoiGui} đã đánh giá nhật ký: {tieuDe}{(diem.HasValue ? $" ({diem.Value:0.##}đ)" : "")}"
                    : $"Giáo viên {nguoiGui} đã đánh giá nhật ký: {tieuDe}{(diem.HasValue ? $" ({diem.Value:0.##}đ)" : "")}";
            }
            else if (thaoTac == "sinh_vien_gui" || thaoTac == "sinh_vien_sua" || thaoTac == "sinh_vien_xoa")
            {
                actionStr = $"{thaoTac}|{nguoiGui}|{tieuDe}";
            }

            var message = new Message
            {
                Topic = "nhat_ky",
                Data = new Dictionary<string, string>
                {
                    { "type", "nhat_ky_changed" },
                    { "action", actionStr },
                    { "maNhatKy", maNhatKy > 0 ? maNhatKy.ToString() : "" },
                    { "nguoiGui", nguoiGui ?? "" },
                    { "tieuDe", tieuDe ?? "" },
                    { "tenDangNhapSinhVien", tenDangNhapSinhVien ?? "" },
                    { "diem", diemStr },
                    { "nhanXet", nhanXet ?? "" },
                    { "trangThaiDuyet", trangThaiDuyet?.ToString() ?? "" }
                },
                Notification = null,
                Android = TaoAndroidConfig(title, body)
            };

            try
            {
                string res = await FirebaseMessaging.DefaultInstance.SendAsync(message);
                Console.WriteLine("FCM gửi thành công Nhật ký: " + res + " | " + actionStr);
            }
            catch (Exception ex)
            {
                Console.WriteLine("FCM gửi lỗi Nhật ký: " + ex.Message);
            }
        }

        public async Task GuiThongBaoDanhGiaThucTapAsync(
            string thaoTac,
            int maDanhGia = 0,
            string nguoiGui = "",
            string hoTenSinhVien = "",
            string tenDangNhapSinhVien = "",
            decimal? diem = null,
            string nhanXet = "")
        {
            string actionStr = thaoTac ?? "";
            string diemStr = diem.HasValue ? diem.Value.ToString("0.##") : "";

            string? title = null;
            string? body = null;

            if (thaoTac == "cong_ty_danh_gia" || thaoTac == "giao_vien_danh_gia")
            {
                actionStr = $"{thaoTac}|{nguoiGui}|{diemStr}|{nhanXet}";
                title = "Đánh giá thực tập";
                body = thaoTac == "cong_ty_danh_gia"
                    ? $"Doanh nghiệp {nguoiGui} đã đánh giá thực tập của {hoTenSinhVien}{(diem.HasValue ? $" ({diem.Value:0.##}đ)" : "")}"
                    : $"Giáo viên {nguoiGui} đã chấm điểm thực tập của {hoTenSinhVien}{(diem.HasValue ? $" ({diem.Value:0.##}đ)" : "")}";
            }

            var message = new Message
            {
                Topic = "danh_gia_thuc_tap",
                Data = new Dictionary<string, string>
                {
                    { "type", "danh_gia_changed" },
                    { "action", actionStr },
                    { "maDanhGia", maDanhGia > 0 ? maDanhGia.ToString() : "" },
                    { "nguoiGui", nguoiGui ?? "" },
                    { "hoTenSinhVien", hoTenSinhVien ?? "" },
                    { "tenDangNhapSinhVien", tenDangNhapSinhVien ?? "" },
                    { "diem", diemStr },
                    { "nhanXet", nhanXet ?? "" }
                },
                Notification = null,
                Android = TaoAndroidConfig(title, body)
            };

            try
            {
                string res = await FirebaseMessaging.DefaultInstance.SendAsync(message);
                Console.WriteLine("FCM gửi thành công Đánh giá thực tập: " + res + " | " + actionStr);
            }
            catch (Exception ex)
            {
                Console.WriteLine("FCM gửi lỗi Đánh giá thực tập: " + ex.Message);
            }
        }

        public async Task GuiThongBaoChatAsync(
            string loaiChat,
            int maCuocTroChuyen,
            string nguoiGui,
            string noiDung,
            string loaiTinNhan,
            string tenDangNhapSinhVien = "",
            bool guiThongBaoHeThong = true)
        {
            string bodyText = (noiDung ?? "").Trim();
            if (loaiTinNhan == "image") bodyText = "[Hình ảnh]";
            else if (loaiTinNhan == "audio") bodyText = "[Tin nhắn thoại]";
            else if (loaiTinNhan == "file") bodyText = "[Tệp đính kèm]";
            else if (loaiTinNhan == "icon") bodyText = !string.IsNullOrWhiteSpace(bodyText) ? bodyText : "👍";
            else if (string.IsNullOrWhiteSpace(bodyText)) bodyText = "Bạn có tin nhắn mới";

            string senderTitle = !string.IsNullOrWhiteSpace(nguoiGui)
                ? nguoiGui.Trim()
                : (loaiChat == "cong_ty" ? "Doanh nghiệp" : "Giáo viên hướng dẫn");
            string? title = guiThongBaoHeThong ? senderTitle : null;
            string? body = guiThongBaoHeThong ? bodyText : null;

            var message = new Message
            {
                Topic = "chat_thuc_tap",
                Data = new Dictionary<string, string>
                {
                    { "type", "chat_message" },
                    { "action", "new_message" },
                    { "loaiChat", loaiChat ?? "" },
                    { "maCuocTroChuyen", maCuocTroChuyen > 0 ? maCuocTroChuyen.ToString() : "" },
                    { "nguoiGui", nguoiGui ?? "" },
                    { "noiDung", bodyText },
                    { "loaiTinNhan", loaiTinNhan ?? "text" },
                    { "tenDangNhapSinhVien", tenDangNhapSinhVien ?? "" }
                },
                Notification = null,
                Android = TaoAndroidConfig(title, body)
            };

            try
            {
                string res = await FirebaseMessaging.DefaultInstance.SendAsync(message);
                Console.WriteLine("FCM gửi thành công Tin nhắn Chat: " + res + " | " + loaiChat);
            }
            catch (Exception ex)
            {
                Console.WriteLine("FCM gửi lỗi Tin nhắn Chat: " + ex.Message);
            }
        }
    }
}