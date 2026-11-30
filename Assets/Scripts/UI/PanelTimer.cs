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
        /// Số giây còn lại của một đồng hồ. Có hạn chót máy chủ (<paramref name="deadlineAt"/> ≥ 0, theo
        /// <see cref="Coinpybara.Online.OnlineRunner.Now"/>) thì tính lại từ hạn chót mỗi khung hình — lúc app bị dừng
        /// (chuyển app, kéo thanh thông báo) không có khung hình nào, trừ dần theo khung hình sẽ chậm hơn máy chủ.
        /// Không có hạn chót thì trừ dần theo khung hình như cũ.
        /// </summary>
        public static float Tick(float left, float deadlineAt, bool paused)
        {
            if (deadlineAt >= 0f) return deadlineAt - Coinpybara.Online.OnlineRunner.Now;
            return paused ? left : left - Time.deltaTime;
        }

        /// <summary>
        /// Ván máy chủ: viền của người khác (người thật hay máy) chạy tới khi <paramref name="until"/> đúng (sự kiện của họ đã
        /// về). <paramref name="deadlineAt"/> = hạn chót máy chủ (&lt; 0 = không có — lượt máy: đếm từ đủ
        /// <paramref name="totalSeconds"/>); viền đứng ở 0 nếu họ quyết muộn hơn.
        /// </summary>
        public static IEnumerator CountdownUntil(PlayerController who, Func<bool> until, float deadlineAt, float totalSeconds, float urgentBelow)
        {
            float left = deadlineAt >= 0f ? deadlineAt - Coinpybara.Online.OnlineRunner.Now : totalSeconds;
            try
            {
                while (!until())
                {
                    left = Tick(left, deadlineAt, paused: false);
                    Show(who, Mathf.Max(0f, left), totalSeconds, urgentBelow);
                    yield return null;
                }
            }
            finally
            {
                Hide();
            }
        }

        /// <summary>
        /// Viền cho lượt máy: bắt đầu đầy như của người thật (tổng <paramref name="totalSeconds"/>),
        /// giảm dần trong <paramref name="thinkSeconds"/> giây máy suy nghĩ, rồi tắt.
        /// </summary>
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
