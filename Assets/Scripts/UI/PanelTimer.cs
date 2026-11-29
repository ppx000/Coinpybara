using System;
using System.Collections;
using UnityEngine;
using Coinpybara.Player;

namespace Coinpybara.UI
{
    /// <summary>
    /// Đồng hồ của lượt người chơi (cả người thật lẫn bot), hiện bằng viền sáng giảm dần quanh bảng góc (Figma: PlayerPanel
    /// Timed / TimedUrgent) thay cho các số đếm ngược riêng. Ba chỗ đếm giờ cùng báo về đây:
    /// đặt giá (GameManager qua BidTimerView), bảng mời tung (DiceRollPrompt), Chợ đen (CardOfferPrompt).
    /// Bảng góc nào gắn đúng người đó thì tự vẽ (PlayerSlotUI nghe <see cref="OnChanged"/>).
    /// Mỗi lúc chỉ có một đồng hồ chạy. Bot dùng cùng tổng thời gian với người thật; bot quyết xong
    /// (sau vài giây suy nghĩ) thì viền tắt ngay.
    /// </summary>
    public static class PanelTimer
    {
        public static event Action OnChanged;

        /// <summary>Id người đang bị đếm giờ, -1 = không ai.</summary>
        public static int PlayerId { get; private set; } = -1;

        /// <summary>Phần thời gian còn lại, 1 → 0.</summary>
        public static float Fraction { get; private set; }

        /// <summary>Sắp hết giờ (chuyển sang TimedUrgent).</summary>
        public static bool Urgent { get; private set; }

        public static void Show(PlayerController player, float secondsLeft, float totalSeconds, float urgentBelow)
        {
            if (player == null) { Hide(); return; }
            PlayerId = player.playerId;
            Fraction = (totalSeconds > 0f) ? Mathf.Clamp01(secondsLeft / totalSeconds) : 1f;
            Urgent = secondsLeft <= urgentBelow;
            OnChanged?.Invoke();
        }

        public static void Hide()
        {
            if (PlayerId < 0) return;
            PlayerId = -1;
            Fraction = 0f;
            Urgent = false;
            OnChanged?.Invoke();
        }

        /// <summary>
        /// Viền cho lượt bot: bắt đầu đầy như của người thật (tổng <paramref name="totalSeconds"/>),
        /// giảm dần trong <paramref name="thinkSeconds"/> giây bot suy nghĩ, rồi tắt.
        /// </summary>
        /// <summary>
        /// Ván máy chủ: viền của người khác (người thật hay bot) chạy tới khi <paramref name="until"/> đúng (sự kiện của họ đã
        /// về). <paramref name="secondsLeft"/> = giờ còn lại tới hạn chót máy chủ; viền đứng ở 0 nếu họ quyết muộn hơn.
        /// </summary>
        public static IEnumerator CountdownUntil(PlayerController who, Func<bool> until, float secondsLeft, float totalSeconds, float urgentBelow)
        {
            float left = secondsLeft;
            try
            {
                while (!until())
                {
                    left -= Time.deltaTime;
                    Show(who, Mathf.Max(0f, left), totalSeconds, urgentBelow);
                    yield return null;
                }
            }
            finally
            {
                Hide();
            }
        }

        public static IEnumerator BotCountdown(PlayerController bot, float thinkSeconds, float totalSeconds, float urgentBelow)
        {
            float elapsed = 0f;
            try
            {
                while (elapsed < thinkSeconds)
                {
                    elapsed += Time.deltaTime;
                    Show(bot, Mathf.Max(0f, totalSeconds - elapsed), totalSeconds, urgentBelow);
                    yield return null;
                }
            }
            finally
            {
                Hide();
            }
        }
    }
}
