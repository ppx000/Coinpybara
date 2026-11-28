using System;
using System.Globalization;
using UnityEngine;

namespace Coinpybara.Online
{
    /// <summary>
    /// Mức khoá ghép trận khi từ chối ghép (không bấm Sẵn sàng) — HANDOFF Chơi online bản 2 mục 2:
    /// lần 1: 5 phút · lần 2: 10 phút · lần 3: 20 phút · lần 4 trở đi: 30 phút. Sau 6 tiếng không vi phạm thì về lại mốc 5 phút.
    /// Có máy chủ thì việc này là của máy chủ; bản giả lưu PlayerPrefs (coinpybara.online.ban.*).
    /// Cờ <see cref="OnlineFakeConfig.ban"/> đè mức khoá để thử.
    /// </summary>
    public static class MatchBanRules
    {
        public static readonly int[] Minutes = { 5, 10, 20, 30 };
        public const double ResetHours = 6;

        private const string KeyLevel = "coinpybara.online.ban.level";
        private const string KeyUntil = "coinpybara.online.ban.until";
        private const string KeyLast = "coinpybara.online.ban.last";

        /// <summary>Mốc thời gian để tính cờ đè (lần đầu đọc trong phiên chạy).</summary>
        private static DateTime overrideStart;
        private static OnlineFakeConfig.BanOverride lastOverride = OnlineFakeConfig.BanOverride.TheoMayChu;

        /// <summary>Null = không bị khoá.</summary>
        public static MatchBan Current
        {
            get
            {
                var o = OnlineFake.Config.ban;
                if (o != lastOverride) { lastOverride = o; overrideStart = DateTime.Now; }
                switch (o)
                {
                    case OnlineFakeConfig.BanOverride.KhongKhoa: return null;
                    case OnlineFakeConfig.BanOverride.TheoMayChu: break;
                    default:
                    {
                        int level = (int)o - 1;
                        var until = overrideStart.AddMinutes(Minutes[level - 1]);
                        return until > DateTime.Now ? new MatchBan { level = level, until = until } : null;
                    }
                }

                if (!TryRead(KeyUntil, out var u) || u <= DateTime.Now) return null;
                return new MatchBan { level = PlayerPrefs.GetInt(KeyLevel, 1), until = u };
            }
        }

        /// <summary>Ghi một lần vi phạm (hết 15 giây mà mình chưa bấm Sẵn sàng) và khoá theo mức mới.</summary>
        public static MatchBan RecordViolation()
        {
            var now = DateTime.Now;
            int level = PlayerPrefs.GetInt(KeyLevel, 0);
            if (!TryRead(KeyLast, out var last) || (now - last).TotalHours >= ResetHours) level = 0;
            level = Mathf.Min(level + 1, Minutes.Length);
            var until = now.AddMinutes(Minutes[level - 1]);

            PlayerPrefs.SetInt(KeyLevel, level);
            PlayerPrefs.SetString(KeyUntil, until.ToString("o", CultureInfo.InvariantCulture));
            PlayerPrefs.SetString(KeyLast, now.ToString("o", CultureInfo.InvariantCulture));
            PlayerPrefs.Save();
            return new MatchBan { level = level, until = until };
        }

        /// <summary>"4:59" — phút:giây còn lại (làm tròn lên giây).</summary>
        public static string FormatLeft(MatchBan ban)
        {
            if (ban == null) return "0:00";
            int s = Mathf.Max(0, Mathf.CeilToInt((float)ban.Left.TotalSeconds));
            return $"{s / 60}:{s % 60:00}";
        }

        private static bool TryRead(string key, out DateTime value)
        {
            value = default;
            string s = PlayerPrefs.GetString(key, string.Empty);
            return !string.IsNullOrEmpty(s) &&
                   DateTime.TryParse(s, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out value);
        }
    }
}
