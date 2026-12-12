using System.Text.RegularExpressions;

// SỬA TẠI ĐÂY: Đổi namespace cho khớp với vị trí thư mục Controllers/congty
namespace qlthuctapsv.Controllers.congty 
{
    public static class ValidationHelper
    {
        /// <summary>
        /// Kiểm tra Email hợp lệ (Phải có @ và dấu chấm)
        /// </summary>
        public static bool IsValidEmail(string email)
        {
            if (string.IsNullOrWhiteSpace(email))
                return false;

            return Regex.IsMatch(email.Trim(), @"^[^@\s]+@[^@\s]+\.[^@\s]+$");
        }

        /// <summary>
        /// Kiểm tra Số điện thoại Việt Nam (Đúng 10 số, đầu số hợp lệ)
        /// </summary>
        public static bool IsValidPhone(string phone)
        {
            if (string.IsNullOrWhiteSpace(phone))
                return false;

            phone = phone.Trim();
            return Regex.IsMatch(phone, @"^(03|05|07|08|09)[0-9]{8}$");
        }
    }
}