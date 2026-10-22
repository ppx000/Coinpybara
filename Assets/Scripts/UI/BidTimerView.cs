using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Coinpybara.Auction;
using Coinpybara.Player;

namespace Coinpybara.UI
{
    /// <summary>
    /// Huy hiệu tròn hiện SỐ GIÂY CÒN LẠI của lượt đặt giá hiện tại.
    /// Chỉ hiện khi tới lượt người chơi thật — bot tự quyết trong khoảng 1 giây nên không cần đếm.
    /// Hết giờ thì AuctionManager tự động Bỏ cuộc hộ.
    ///
    /// Muốn tắt hẳn: đặt `Bid Timeout Seconds` = 0 trên AuctionManager ([GameCore]).
    /// Script đặt trên [Canvas_TabletopUI], KHÔNG đặt trên panel mà nó bật/tắt.
    /// </summary>
    public class BidTimerView : MonoBehaviour
    {
        [Header("Panel")]
        [Tooltip("GameObject cua huy hieu dem nguoc - se duoc bat/tat tu dong")]
        [SerializeField] private GameObject panel;

        /// <summary>Huy hiệu đếm ngược — cho màn hướng dẫn khoanh sáng. Chỉ bật khi đồng hồ đang chạy.</summary>
        public GameObject Panel => panel;

        [Header("Noi dung")]
        [Tooltip("So giay con lai, vd: 8")]
        [SerializeField] private TextMeshProUGUI secondsText;

        [Tooltip("Anh nen vong tron - de trong cung duoc")]
        [SerializeField] private Image ringBackground;

        [Tooltip("Anh Image co Image Type = Filled, Fill Method = Radial 360 - vanh chay voi theo thoi gian. De trong cung duoc.")]
        [SerializeField] private Image ringFill;

        [Header("Mau sac")]
        // Con so nam thang tren mat san sang mau, nen mau chu phai la trang + vien den
        // thi moi doc duoc. Vang tren go cat la chim nghim.
        [SerializeField] private Color normalColor = new Color(1.00f, 0.97f, 0.88f); // Trang nga
        [SerializeField] private Color urgentColor = new Color(1.00f, 0.42f, 0.35f); // Do cam

        [Tooltip("Con duoi bao nhieu giay thi doi sang mau gap")]
        [SerializeField] private float urgentThreshold = 3f;

        [Tooltip("Nhip dap khi sap het gio")]
        [SerializeField] private bool pulseWhenUrgent = true;

        private RectTransform panelRect;
        private float totalSeconds = 1f;

        private void Awake()
        {
            if (panel != null)
            {
                panelRect = panel.GetComponent<RectTransform>();
                panel.SetActive(false);
            }
        }

        private void Start()
        {
            SubscribeEvents();
        }

        private void OnDestroy()
        {
            UnsubscribeEvents();
        }

        private void SubscribeEvents()
        {
            if (AuctionManager.Instance != null)
            {
                AuctionManager.Instance.OnBidTimerTick -= HandleTick;
                AuctionManager.Instance.OnBidTimerTick += HandleTick;

                AuctionManager.Instance.OnBidTimerStopped -= HandleStopped;
                AuctionManager.Instance.OnBidTimerStopped += HandleStopped;
            }
        }

        private void UnsubscribeEvents()
        {
            if (AuctionManager.Instance != null)
            {
                AuctionManager.Instance.OnBidTimerTick -= HandleTick;
                AuctionManager.Instance.OnBidTimerStopped -= HandleStopped;
            }
        }

        private void HandleTick(PlayerController bidder, float secondsLeft)
        {
            if (panel == null) return;

            if (!panel.activeSelf)
            {
                // Tick dau tien cua luot nay -> ghi nho tong thoi gian de tinh vanh chay
                totalSeconds = Mathf.Max(0.01f, secondsLeft);
                panel.SetActive(true);
            }

            bool urgent = secondsLeft <= urgentThreshold;
            Color tint = urgent ? urgentColor : normalColor;

            if (secondsText != null)
            {
                // Ceil de nguoi choi thay 1 truoc khi ve 0, khong nhay thang tu 1 sang het gio
                secondsText.text = Mathf.CeilToInt(secondsLeft).ToString();
                secondsText.color = tint;
            }

            if (ringFill != null)
            {
                ringFill.fillAmount = Mathf.Clamp01(secondsLeft / totalSeconds);
                ringFill.color = tint;
            }

            if (ringBackground != null)
            {
                ringBackground.color = new Color(tint.r, tint.g, tint.b, 0.16f);
            }

            if (panelRect != null)
            {
                float scale = (pulseWhenUrgent && urgent)
                    ? 1f + 0.08f * Mathf.Abs(Mathf.Sin(secondsLeft * Mathf.PI))
                    : 1f;
                panelRect.localScale = Vector3.one * scale;
            }
        }

        private void HandleStopped()
        {
            if (panelRect != null) panelRect.localScale = Vector3.one;
            if (panel != null) panel.SetActive(false);
        }
    }
}
