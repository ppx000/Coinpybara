using System;
using System.Globalization;
using UnityEngine;
using Coinpybara.Account;
using Coinpybara.Tutorial;

namespace Coinpybara.Menu
{
    /// <summary>
    /// Nhắc khách liên kết (HANDOFF Đăng nhập mục 7). Chỉ ở màn hình chính, không bao giờ giữa ván, mỗi lần vào màn
    /// hình chính tối đa một hộp. Hiện khi:
    /// 1) lần đầu về màn hình chính sau khi xong Hướng dẫn (cùng điều kiện mở Xếp hạng) → đặt cờ remindedAfterTutorial;
    /// 2) mỗi lần MỞ GAME vào màn hình chính, nếu đã qua (1) và lần nhắc trước cách từ 3 ngày (giờ máy);
    /// 3) trước lần nạp Ngọc đầu tiên (trang Nạp Ngọc gọi <see cref="BeforeFirstTopUp"/>).
    /// </summary>
    public static class LinkReminder
    {
        // Cờ gắn theo uid tài khoản đang đăng nhập (không dùng chung cả máy): đổi tài khoản / đăng nhập khách mới thì có lượt nhắc riêng.
        public static string KLast => "coinpybara.link.remindLast." + ServerState.CurrentUid;
        public static string KAfterTutorial => "coinpybara.link.remindedAfterTutorial." + ServerState.CurrentUid;
        private const int GapDays = 3;

        /// <summary>Đã xét điều kiện (2) trong lần mở game này chưa.</summary>
        private static bool checkedThisLaunch;

        /// <summary>LIÊN KẾT NGAY bấm từ Cửa hàng: đóng Cửa hàng xong thì màn hình chính mở Cài đặt ▸ Tài khoản.</summary>
        public static bool SettingsRequested;

        private static string Today => DateTime.Now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

        /// <summary>Vào màn hình chính: có nên hiện hộp nhắc không. Gọi một lần mỗi lần vào.</summary>
        public static bool ShouldRemindOnMenu()
        {
            bool firstCheck = !checkedThisLaunch;
            checkedThisLaunch = true;
            if (!GameServices.Account.IsGuest) return false;
            // Xếp hạng chỉ mở khi xong màn 10: giữ lúc nhắc như cũ (Cửa hàng giờ mở sớm từ màn 3 — user chốt 04/12/2026).
            if (!PlayerProfile.IsFeatureUnlocked(PlayerProfile.FeatureRanking)) return false;   // chưa xong Hướng dẫn
            if (PlayerPrefs.GetInt(KAfterTutorial, 0) == 0) return true;
            if (!firstCheck) return false;
            string last = PlayerPrefs.GetString(KLast, string.Empty);
            if (!DateTime.TryParseExact(last, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var d)) return true;
            return (DateTime.Now.Date - d.Date).TotalDays >= GapDays;
        }

        /// <summary>Hộp vừa hiện: ghi ngày nhắc + cờ sau Hướng dẫn.</summary>
        public static void MarkShown()
        {
            PlayerPrefs.SetInt(KAfterTutorial, 1);
            PlayerPrefs.SetString(KLast, Today);
            PlayerPrefs.Save();
        }

        /// <summary>Khách, chưa nạp Ngọc lần nào → hiện hộp nhắc trước khi mua (ĐỂ SAU vẫn cho mua).</summary>
        public static bool BeforeFirstTopUp => GameServices.Account.IsGuest && !PlayerProfile.HasAnyTopUp;
    }
}
