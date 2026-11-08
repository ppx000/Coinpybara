using UnityEngine;
using Coinpybara.Auction;
using Coinpybara.Player;

namespace Coinpybara.UI
{
    /// <summary>
    /// Đồng hồ lượt đặt giá (người thật lẫn bot). Từ bản Figma 04/11/2026 không còn huy hiệu số riêng: thời gian
    /// còn lại hiện bằng viền sáng giảm dần quanh bảng góc (<see cref="PanelTimer"/>), sắp hết giờ thì đỏ lên.
    /// Hết giờ thì AuctionManager tự Bỏ cuộc hộ như trước.
    ///
    /// Muốn tắt hẳn: đặt `Bid Timeout Seconds` = 0 trên AuctionManager ([GameCore]).
    /// Script đặt trên [Canvas_TabletopUI].
    /// </summary>
    public class BidTimerView : MonoBehaviour
    {
        [Tooltip("Con duoi bao nhieu giay thi vien chuyen sang mau gap (TimedUrgent)")]
        [SerializeField] private float urgentThreshold = 3f;

        private float totalSeconds = 1f;
        private bool running;

        private void Start()
        {
            if (AuctionManager.Instance == null) return;
            AuctionManager.Instance.OnBidTimerTick -= HandleTick;
            AuctionManager.Instance.OnBidTimerTick += HandleTick;
            AuctionManager.Instance.OnBidTimerStopped -= HandleStopped;
            AuctionManager.Instance.OnBidTimerStopped += HandleStopped;
        }

        private void OnDestroy()
        {
            if (AuctionManager.Instance == null) return;
            AuctionManager.Instance.OnBidTimerTick -= HandleTick;
            AuctionManager.Instance.OnBidTimerStopped -= HandleStopped;
        }

        private void HandleTick(PlayerController bidder, float secondsLeft)
        {
            // Tick đầu của lượt này → ghi nhớ tổng thời gian để tính độ dài viền.
            if (!running)
            {
                totalSeconds = Mathf.Max(0.01f, secondsLeft);
                running = true;
            }
            PanelTimer.Show(bidder, secondsLeft, totalSeconds, urgentThreshold);
        }

        private void HandleStopped()
        {
            running = false;
            PanelTimer.Hide();
        }
    }
}
