using System;
using Coinpybara.Settings;

namespace Coinpybara.UI
{
    /// <summary>Mức hiệu ứng chuyển động của giao diện, đi theo Cài đặt ▸ Đồ hoạ ▸ Chất lượng (user chốt 08/12/2026).</summary>
    public enum MotionMode
    {
        /// <summary>Chất lượng Thấp: mọi thứ đứng yên (ánh lấp lánh vẽ một khung cố định, thẻ không nghiêng, nền không trôi).</summary>
        Static,
        /// <summary>Chất lượng Vừa: thẻ nghiêng + ánh lấp lánh chạy; nền trôi và tia toả đứng yên.</summary>
        Reduced,
        /// <summary>Chất lượng Cao: đủ mọi hiệu ứng.</summary>
        Full,
    }

    /// <summary>
    /// Đọc mức hiệu ứng từ <see cref="SettingsService.Quality"/> (0 Thấp → Static, 1 Vừa → Reduced, 2 Cao → Full).
    /// Thay cho "giảm chuyển động" của bàn giao Màn chọn màn mục 4.5 — Cài đặt không có công tắc riêng.
    /// </summary>
    public static class MotionLevel
    {
        public static MotionMode Current
        {
            get
            {
                switch (SettingsService.Quality)
                {
                    case 0: return MotionMode.Static;
                    case 1: return MotionMode.Reduced;
                    default: return MotionMode.Full;
                }
            }
        }

        /// <summary>Cài đặt đổi (có thể là mức Chất lượng) — màn đang mở đọc lại <see cref="Current"/>.</summary>
        public static event Action Changed
        {
            add => SettingsService.Changed += value;
            remove => SettingsService.Changed -= value;
        }

        /// <summary>Thẻ nghiêng, ánh lấp lánh chạy (Vừa + Cao).</summary>
        public static bool CardsMove => Current != MotionMode.Static;

        /// <summary>Nền hoạ tiết trôi, tia toả xoay (chỉ Cao).</summary>
        public static bool BackgroundMoves => Current == MotionMode.Full;
    }
}
