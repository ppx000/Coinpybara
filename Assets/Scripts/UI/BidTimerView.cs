using UnityEngine;
using Coinpybara.Core;
using Coinpybara.Player;

namespace Coinpybara.UI
{
    /// <summary>
    /// Đồng hồ lượt đặt giá (người thật lẫn bot). Từ bản Figma 04/11/2026 không còn huy hiệu số riêng: thời gian
    /// còn lại hiện bằng viền sáng giảm dần quanh bảng góc (<see cref="PanelTimer"/>), sắp hết giờ thì đỏ lên.
    /// Hết giờ thì GameManager tự Bỏ cuộc hộ như trước.
    ///
    /// Muốn tắt hẳn: đặt `Bid Timeout Seconds` = 0 trên GameManager ([GameCore]).
    /// Script đặt trên [Canvas_TabletopUI].
    /// </summary>
    public class BidTimerView : MonoBehaviour
    {
        [Tooltip("Con duoi bao nhieu giay thi vien chuyen sang mau gap (TimedUrgent)")]
        [SerializeField] private float urgentThreshold = 3f;

        private void Start()
        {
            if (GameManager.Instance == null) return;
            GameManager.Instance.OnBidTimerTick -= HandleTick;
            GameManager.Instance.OnBidTimerTick += HandleTick;
            GameManager.Instance.OnBidTimerStopped -= HandleStopped;
            GameManager.Instance.OnBidTimerStopped += HandleStopped;
        }

        private void OnDestroy()
        {
            if (GameManager.Instance == null) return;
            GameManager.Instance.OnBidTimerTick -= HandleTick;
            GameManager.Instance.OnBidTimerStopped -= HandleStopped;
        }

        /// <summary>Người và giây (làm tròn lên) của lần kêu tích tắc trước — mỗi giây một tiếng.</summary>
        private PlayerController tickBidder;
        private int tickSecond = -1;

        private void HandleTick(PlayerController bidder, float secondsLeft)
        {
            // Tỉ lệ viền theo tổng cố định của một lượt (như bảng mời tung, Chợ đen). Trước đây lấy số giây của tick
            // đầu phiên làm tổng, nên vào lại ván giữa phiên (còn 6 s) thì cả phiên viền sai tỉ lệ (30/11/2026).
            PanelTimer.Show(bidder, secondsLeft, GameManager.Instance.BidTimeoutSeconds, urgentThreshold);

            // Tích tắc mỗi khi sang giây mới (âm bid_tick, user chọn 30/11/2026); đổi người đặt giá thì đếm lại.
            int s = Mathf.CeilToInt(secondsLeft);
            if (s <= 0 || (bidder == tickBidder && s == tickSecond)) return;
            tickBidder = bidder;
            tickSecond = s;
            Coinpybara.Audio.MatchAudio.BidTick(bidder, s);
        }

        private void HandleStopped()
        {
            PanelTimer.Hide();
            tickBidder = null;
            tickSecond = -1;
        }
    }
}
