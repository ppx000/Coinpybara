using System;
using System.Globalization;

namespace Coinpybara.Shop
{
    /// <summary>
    /// Giờ "bây giờ" của Cửa hàng: hạn sự kiện Rung Cây, quà mỗi ngày, đếm ngược ưu đãi, giờ ghi lịch sử quay.
    /// Hiện lấy giờ máy. Sau này có server thì chỉ thay <see cref="Now"/> bằng giờ server (user chốt 12/11/2026),
    /// các chỗ khác giữ nguyên.
    /// </summary>
    public static class ShopClock
    {
        public static DateTime Now => DateTime.Now;

        public static DateTime Today => Now.Date;

        /// <summary>Ngày dạng yyyy-MM-dd (cách lưu ngày trong PlayerPrefs và trong danh mục). Sai dạng → false.</summary>
        public static bool TryParseDay(string s, out DateTime day)
        {
            bool ok = DateTime.TryParseExact(s, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out day);
            day = ok ? day.Date : DateTime.MinValue;
            return ok;
        }

        public static string FormatDay(DateTime d) => d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
    }
}
