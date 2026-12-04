using System;
using System.Globalization;
using UnityEngine;

namespace Coinpybara.Shop
{
    /// <summary>
    /// Giờ "bây giờ" của mọi chỗ tính ngày: Quà mỗi ngày, Nhiệm vụ Hằng ngày, đếm ngược Ưu đãi, Chuỗi ngày ghé (Thành tựu),
    /// hạn Rung Cây, giờ ghi lịch sử quay.
    ///
    /// Đợt 5 (user chốt 30/11/2026): theo GIỜ MÁY CHỦ, không theo giờ điện thoại (người chơi chỉnh được). Ngày mới bắt đầu lúc
    /// 0 giờ giờ Việt Nam (UTC+7 cố định), không theo múi giờ điện thoại. Màn Loading hỏi giờ máy chủ một lần
    /// (<see cref="Coinpybara.Net.ServerClock"/>, bước bắt buộc — không có mạng thì không vào game) rồi gọi
    /// <see cref="SetServerTime"/>; từ đó giờ = giờ máy chủ lúc hỏi + thời gian trôi theo đồng hồ đơn điệu
    /// (Time.realtimeSinceStartupAsDouble, không đổi khi người chơi chỉnh giờ máy). Vào game rồi mất mạng vẫn chạy tiếp.
    ///
    /// Chưa có giờ máy chủ (chỉ xảy ra khi mở thẳng một scene trong Editor, không qua Loading): <see cref="TryNow"/> trả false
    /// và log lỗi một lần — các luật tính ngày dừng lại (không nhận quà, không làm mới nhiệm vụ, Rung Cây coi như chưa mở).
    /// Ngày trong cấu hình máy chủ (gacha.start, ưu đãi offers.start) và ngày lưu trong PlayerPrefs (yyyy-MM-dd) cũng hiểu là ngày giờ Việt Nam.
    /// </summary>
    public static class ShopClock
    {
        /// <summary>Giờ Việt Nam: UTC+7, không có giờ mùa hè.</summary>
        public static readonly TimeSpan VietnamOffset = TimeSpan.FromHours(7);

        private static bool synced;
        private static long baseServerMs;
        private static double baseRealtime;
        private static bool warned;

        /// <summary>Đã có giờ máy chủ (màn Loading đã hỏi xong).</summary>
        public static bool Synced => synced;

        /// <summary>
        /// Giờ máy chủ <paramref name="serverMs"/> (ms từ 1970, UTC) ứng với mốc <paramref name="realtime"/> của
        /// Time.realtimeSinceStartupAsDouble. Gọi lại (hỏi lại máy chủ) thì thay mốc cũ — trừ khi mốc mới làm giờ LÙI (lệch vài
        /// trăm ms do đường truyền): giờ không bao giờ lùi trong một lần mở game, nên không thể qua 0 giờ hai lần.
        /// </summary>
        public static void SetServerTime(long serverMs, double realtime)
        {
            if (synced && serverMs < baseServerMs + (long)Math.Round((realtime - baseRealtime) * 1000d)) return;
            baseServerMs = serverMs;
            baseRealtime = realtime;
            synced = true;
        }

        /// <summary>Giờ Việt Nam hiện tại theo máy chủ (Kind = Unspecified, so được với ngày trong danh mục / PlayerPrefs).</summary>
        public static bool TryNow(out DateTime now)
        {
            if (!synced)
            {
                if (!warned)
                {
                    warned = true;
                    Debug.LogError("[ShopClock] Chưa có giờ máy chủ — quà ngày, nhiệm vụ ngày, chuỗi ngày, Rung Cây tạm dừng. " +
                                   "Vào game qua scene Loading (bước lấy giờ máy chủ), đừng mở thẳng scene khác.");
                }
                now = DateTime.MinValue;
                return false;
            }
            double elapsedMs = (Time.realtimeSinceStartupAsDouble - baseRealtime) * 1000d;
            long ms = baseServerMs + (long)Math.Round(elapsedMs);
            var vn = DateTimeOffset.FromUnixTimeMilliseconds(ms).UtcDateTime + VietnamOffset;
            now = DateTime.SpecifyKind(vn, DateTimeKind.Unspecified);
            return true;
        }

        /// <summary>Giờ máy chủ dạng ms từ epoch (so với mốc máy chủ gửi, vd hạn khoá ghép — rà lỗi 02/12 #48). Chưa có → false.</summary>
        public static bool TryNowMs(out long ms)
        {
            ms = 0;
            if (!synced) return false;
            ms = baseServerMs + (long)Math.Round((Time.realtimeSinceStartupAsDouble - baseRealtime) * 1000d);
            return true;
        }

        /// <summary>Hôm nay (0 giờ giờ Việt Nam) theo máy chủ.</summary>
        public static bool TryToday(out DateTime today)
        {
            bool ok = TryNow(out var now);
            today = ok ? now.Date : DateTime.MinValue;
            return ok;
        }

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
