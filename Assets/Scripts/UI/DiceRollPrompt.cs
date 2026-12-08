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
    /// Tới lượt ai thì hiện tên người đó cùng một nút duy nhất. Người chơi thật có 5 giây để bấm — thời gian
    /// còn lại hiện bằng viền giảm dần quanh bảng góc của họ (PanelTimer, Figma Gameplay_RollPrompt), hết giờ
    /// thì tự tung. Bot chỉ hiện dòng "Lượt của …" (bảng nhỏ lại), dừng một nhịp ngắn rồi tung luôn.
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
        [Tooltip("De trong: thoi gian hien bang vien quanh bang goc (PanelTimer)")]
        [SerializeField] private TextMeshProUGUI countdownText;
        [SerializeField] private Button rollButton;
        [SerializeField] private TextMeshProUGUI rollButtonText;

        [Tooltip("Icon tren nut: xuc xac hay dong xu tuy luot tung")]
        [SerializeField] private Image rollIcon;
        [SerializeField] private Sprite diceIcon;
        [SerializeField] private Sprite coinIcon;

        [Tooltip("Co bang: luot ban (co nut) va luot bot (chi mot dong chu) — Figma RollPrompt / RollPrompt_Bot")]
        [SerializeField] private Vector2 humanPanelSize = new Vector2(660f, 150f);
        [SerializeField] private Vector2 botPanelSize = new Vector2(520f, 68f);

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
        /// <param name="deadlineAt">Ván máy chủ: hạn chót theo OnlineRunner.Now (&lt; 0 = không có, đếm đủ <see cref="humanSeconds"/>).</param>
        /// <param name="until">Ván máy chủ: đúng = máy chủ đã đi tiếp (người khác tung xong / máy chủ tung hộ) → đóng bảng.
        /// Có <paramref name="until"/> thì lượt người khác chờ tới lúc đó thay vì tự nghỉ vài giây như máy trên máy.</param>
        public static IEnumerator WaitFor(PlayerController player, string action = "TUNG XÚC XẮC", float deadlineAt = -1f, System.Func<bool> until = null)
        {
            // Màn hướng dẫn đang hiện lời thoại chờ bấm Tiếp → chưa mời tung vội.
            if (Tutorial.TutorialManager.IsActive) yield return Tutorial.TutorialManager.WaitIfHeld();
            if (Instance == null) yield break;
            yield return Instance.Run(player, action, deadlineAt, until);
        }

        private IEnumerator Run(PlayerController player, string action, float deadlineAt, System.Func<bool> until)
        {
            if (panel == null || player == null) yield break;

            bool hadAuctionBar = auctionBar != null && auctionBar.activeSelf;
            if (hadAuctionBar) auctionBar.SetActive(false);

            bool isHuman = !player.isAI;
            if (panel.transform is RectTransform prt) prt.sizeDelta = isHuman ? humanPanelSize : botPanelSize;

            panel.SetActive(true);
            // Lượt của chính mình: chỉ còn nút tung — bỏ dòng tên và khung navy phía sau (user chốt 06/12/2026).
            // Lượt người khác giữ khung + dòng "Lượt của {tên}". Dùng chung cho tung đồng xu lẫn tung xúc xắc.
            var bg = panel.transform.Find("Bg");
            if (bg != null) bg.gameObject.SetActive(!isHuman);
            if (ownerText != null)
            {
                ownerText.gameObject.SetActive(!isHuman);
                if (!isHuman)
                {
                    NameFit.Set(ownerText, "Lượt của {0}", player.playerName);
                    // Neo trên, giãn ngang: lượt bot chữ căn giữa bảng thấp.
                    var ort = ownerText.rectTransform;
                    ort.anchoredPosition = new Vector2(ort.anchoredPosition.x, -4f);
                    ort.sizeDelta = new Vector2(ort.sizeDelta.x, 60f);
                }
            }
            if (rollButtonText != null) rollButtonText.text = action;
            if (rollIcon != null)
            {
                bool coin = action.Contains("ĐỒNG XU");
                var icon = coin ? coinIcon : diceIcon;
                if (icon != null) rollIcon.sprite = icon;
            }

            if (rollButton != null) rollButton.gameObject.SetActive(isHuman);

            if (isHuman)
            {
                clicked = false;
                float left = deadlineAt >= 0f ? deadlineAt - Coinpybara.Online.OnlineRunner.Now : humanSeconds;

                // Màn hướng dẫn có dắt tay: chờ người chơi tự bấm, không đếm ngược tự tung.
                bool untimed = Tutorial.TutorialManager.UntimedDiceRoll;
                if (untimed && countdownText != null) countdownText.text = string.Empty;

                try
                {
                    while ((untimed || left > 0f) && !clicked && (until == null || !until()))
                    {
                        left = PanelTimer.Tick(left, deadlineAt, Tutorial.TutorialManager.ClocksPaused);   // mở Cài đặt giữa Hướng dẫn: đứng yên
                        if (!untimed)
                        {
                            PanelTimer.Show(player, Mathf.Max(0f, left), humanSeconds, urgentThreshold);
                            if (countdownText != null)
                            {
                                countdownText.text = Mathf.CeilToInt(Mathf.Max(0f, left)).ToString();
                                countdownText.color = (left <= urgentThreshold) ? urgentColor : normalColor;
                            }
                        }
                        yield return null;
                    }
                }
                finally
                {
                    PanelTimer.Hide();
                }
            }
            else
            {
                if (countdownText != null) countdownText.text = string.Empty;
                float pause = Random.Range(botPauseMin, botPauseMax);
                // Ván máy chủ: chờ tới khi người đó tung xong (sự kiện về), viền chạy theo hạn chót máy chủ.
                if (until != null) yield return PanelTimer.CountdownUntil(player, until, deadlineAt, humanSeconds, urgentThreshold);
                // Bot cũng có viền đếm giờ như người thật — trừ màn hướng dẫn không bấm giờ.
                else if (Tutorial.TutorialManager.UntimedDiceRoll) yield return new WaitForSeconds(pause);
                else yield return PanelTimer.BotCountdown(player, pause, humanSeconds, urgentThreshold);
            }

            panel.SetActive(false);
            if (hadAuctionBar) auctionBar.SetActive(true);
        }
    }
}
