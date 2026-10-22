using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Coinpybara.Player;

namespace Coinpybara.UI
{
    /// <summary>
    /// Ngắt nhịp mỗi lượt tung xúc xắc ra thành một khoảnh khắc riêng.
    ///
    /// Tới lượt ai thì hiện tên người đó cùng một nút duy nhất và đồng hồ đếm ngược 5 giây.
    /// Người chơi thật bấm nút để tung, hoặc để hết giờ thì tự tung. Bot chỉ dừng một nhịp
    /// ngắn cho người xem kịp theo dõi rồi tung luôn.
    ///
    /// Trong lúc này thanh đấu giá bị ẩn — chỉ còn đúng một nút trên màn hình, không thể bấm nhầm.
    ///
    /// Script đặt trên [Canvas_TabletopUI].
    /// </summary>
    public class DiceRollPrompt : MonoBehaviour
    {
        public static DiceRollPrompt Instance { get; private set; }

        [Header("Panel")]
        [SerializeField] private GameObject panel;
        [SerializeField] private TextMeshProUGUI ownerText;
        [SerializeField] private TextMeshProUGUI countdownText;
        [SerializeField] private Button rollButton;
        [SerializeField] private TextMeshProUGUI rollButtonText;

        [Tooltip("Thanh dau gia — tu an trong luc dang cho tung xuc xac")]
        [SerializeField] private GameObject auctionBar;

        [Header("Nhip")]
        [Tooltip("Nguoi choi that co bao nhieu giay de bam nut truoc khi tu dong tung")]
        [SerializeField] private float humanSeconds = 5f;

        [Tooltip("Bot dung lai bao lau truoc khi tung")]
        [SerializeField] private float botPauseMin = 0.8f;
        [SerializeField] private float botPauseMax = 1.6f;

        [Header("Mau so dem")]
        [SerializeField] private Color normalColor = new Color(1.00f, 0.97f, 0.88f);
        [SerializeField] private Color urgentColor = new Color(1.00f, 0.42f, 0.35f);
        [SerializeField] private float urgentThreshold = 2f;

        private bool clicked;

        /// <summary>Nút tung — cho màn hướng dẫn khoanh sáng.</summary>
        public Button RollButton => rollButton;

        private void Awake()
        {
            if (Instance == null) Instance = this;
            else { Destroy(this); return; }

            if (panel != null) panel.SetActive(false);
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Start()
        {
            if (rollButton != null)
            {
                rollButton.onClick.RemoveAllListeners();
                rollButton.onClick.AddListener(() => clicked = true);
            }
        }

        /// <summary>
        /// Gọi trước MỖI lượt tung. Không có prompt trong scene thì trả về ngay —
        /// game vẫn chạy, chỉ là không có nhịp chờ.
        /// </summary>
        public static IEnumerator WaitFor(PlayerController player, string action = "TUNG XÚC XẮC")
        {
            // Màn hướng dẫn đang hiện lời thoại chờ bấm Tiếp → chưa mời tung vội.
            if (Tutorial.TutorialManager.IsActive) yield return Tutorial.TutorialManager.WaitIfHeld();
            if (Instance == null) yield break;
            yield return Instance.Run(player, action);
        }

        private IEnumerator Run(PlayerController player, string action)
        {
            if (panel == null || player == null) yield break;

            bool hadAuctionBar = auctionBar != null && auctionBar.activeSelf;
            if (hadAuctionBar) auctionBar.SetActive(false);

            panel.SetActive(true);
            if (ownerText != null) ownerText.text = $"Lượt tung của {player.playerName}";
            if (rollButtonText != null) rollButtonText.text = action;

            bool isHuman = !player.isAI;
            if (rollButton != null) rollButton.gameObject.SetActive(isHuman);

            if (isHuman)
            {
                clicked = false;
                float left = humanSeconds;

                // Màn hướng dẫn có dắt tay: chờ người chơi tự bấm, không đếm ngược tự tung.
                bool untimed = Tutorial.TutorialManager.UntimedDiceRoll;
                if (untimed && countdownText != null) countdownText.text = string.Empty;

                while ((untimed || left > 0f) && !clicked)
                {
                    left -= Time.deltaTime;
                    if (!untimed && countdownText != null)
                    {
                        countdownText.text = Mathf.CeilToInt(Mathf.Max(0f, left)).ToString();
                        countdownText.color = (left <= urgentThreshold) ? urgentColor : normalColor;
                    }
                    yield return null;
                }
            }
            else
            {
                if (countdownText != null) countdownText.text = string.Empty;
                yield return new WaitForSeconds(Random.Range(botPauseMin, botPauseMax));
            }

            panel.SetActive(false);
            if (hadAuctionBar) auctionBar.SetActive(true);
        }
    }
}
