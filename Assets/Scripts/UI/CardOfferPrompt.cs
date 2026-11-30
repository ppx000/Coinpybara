using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Coinpybara.Cards;
using Coinpybara.Enums;
using Coinpybara.Player;

namespace Coinpybara.UI
{
    /// <summary>
    /// Bảng chào mua một lá bài — hiện dùng cho thẻ Chợ đen.
    ///
    /// Thẻ ghi "chỉ bạn ĐƯỢC QUYỀN mua", tức là một cái quyền chứ không phải một nghĩa vụ,
    /// nên phải hỏi. Trước đây code tự trừ tiền và kích hoạt luôn, nên bốc trúng Nghỉ dưỡng
    /// hay Công tắc tự hủy là người thắng lãnh đủ mà không được nói một câu.
    ///
    /// Bảng hiện ảnh lá bài được chào và hai nút MUA / BỎ QUA (giá ghi trên nút). Thời gian còn lại hiện bằng
    /// viền quanh bảng góc (PanelTimer), không còn số đếm riêng. Hết giờ = BỎ QUA — không bao giờ tự tiêu tiền
    /// của người chơi. Ô offerText / countdownText để trống được (Figma bỏ hai dòng này).
    ///
    /// Script đặt trên [Canvas_TabletopUI], KHÔNG đặt trên panel mà nó bật/tắt.
    /// </summary>
    public class CardOfferPrompt : MonoBehaviour
    {
        public static CardOfferPrompt Instance { get; private set; }

        [Header("Panel")]
        [SerializeField] private GameObject panel;
        [SerializeField] private TextMeshProUGUI titleText;
        [SerializeField] private TextMeshProUGUI offerText;
        [SerializeField] private TextMeshProUGUI countdownText;

        [Header("Mat the")]
        [Tooltip("Image hien anh la bai duoc chao mua")]
        [SerializeField] private Image cardFaceImage;

        [Tooltip("Kich thuoc anh the theo chieu DOC. Anh goc 1620x2700 nen ty le phai la 0.6.")]
        [SerializeField] private Vector2 portraitSize = new Vector2(324f, 540f);

        [Tooltip("Cum chu du phong cho the chua co anh — the nao co anh thi cum nay tu tat")]
        [SerializeField] private GameObject textFallbackRoot;
        [SerializeField] private TextMeshProUGUI fallbackNameText;
        [SerializeField] private TextMeshProUGUI fallbackDescText;

        [Header("Nut")]
        [SerializeField] private Button buyButton;
        [SerializeField] private TextMeshProUGUI buyButtonText;
        [SerializeField] private Button skipButton;

        [Tooltip("Thanh dau gia — tu an trong luc dang hoi mua")]
        [SerializeField] private GameObject auctionBar;

        [Header("Nhip")]
        [Tooltip("Nguoi choi that co bao nhieu giay de quyet dinh. Het gio = bo qua.")]
        [SerializeField] private float humanSeconds = 12f;

        [Tooltip("Bot can nhac bao lau truoc khi chot")]
        [SerializeField] private float botPauseMin = 1.2f;
        [SerializeField] private float botPauseMax = 2.4f;

        [Tooltip("Bot khong du tien hoac cho qua thi van giu the tren man hinh bay lau, " +
                 "de nguoi xem kip nhin thay la bai vua bi bo qua")]
        [SerializeField] private float botShowSeconds = 1.4f;

        [Header("Mau so dem")]
        [SerializeField] private Color normalColor = new Color(1.00f, 0.97f, 0.88f);
        [SerializeField] private Color urgentColor = new Color(1.00f, 0.42f, 0.35f);
        [SerializeField] private float urgentThreshold = 3f;

        private bool answered;
        private bool answerWasBuy;
        private static bool warnedMissing;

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
            if (buyButton != null)
            {
                buyButton.onClick.RemoveAllListeners();
                buyButton.onClick.AddListener(() => { answerWasBuy = true; answered = true; });
            }
            if (skipButton != null)
            {
                skipButton.onClick.RemoveAllListeners();
                skipButton.onClick.AddListener(() => { answerWasBuy = false; answered = true; });
            }
        }

        /// <summary>
        /// Hỏi <paramref name="buyer"/> có mua lá bài này với giá <paramref name="price"/> không.
        /// Người thật bấm nút; bot trả lời bằng <paramref name="botWants"/> (lệnh bot đã gửi bên máy chủ). Không có bảng
        /// trong scene thì dùng câu trả lời kiểu bot cho cả hai, và cảnh báo một lần để biết đường chạy lại trình dựng Canvas.
        /// </summary>
        /// <param name="deadlineAt">Ván máy chủ: hạn chót theo OnlineRunner.Now (&lt; 0 = không có, đếm đủ <see cref="humanSeconds"/>).</param>
        /// <param name="until">Ván máy chủ: đúng = máy chủ đã đi tiếp (người khác đã quyết / máy chủ bỏ qua hộ) → đóng bảng.
        /// Có <paramref name="until"/> thì lượt người khác chờ tới lúc đó; kết quả lấy từ sự kiện máy chủ, không hỏi <paramref name="botWants"/>.</param>
        public static IEnumerator Ask(PlayerController buyer, CardData card, int price, Func<bool> botWants, Action<bool> onResult,
                                      float deadlineAt = -1f, Func<bool> until = null)
        {
            if (Instance == null)
            {
                if (!warnedMissing)
                {
                    warnedMissing = true;
                    Debug.LogWarning("[CardOfferPrompt] Khong tim thay bang chao mua trong scene — " +
                                     "chay \"Coinpybara > Dung Canvas UI\" de nguoi choi duoc tu chon.");
                }
                onResult?.Invoke(buyer != null && buyer.Coins >= price && botWants());
                yield break;
            }

            yield return Instance.Run(buyer, card, price, botWants, onResult, deadlineAt, until);
        }

        private IEnumerator Run(PlayerController buyer, CardData card, int price, Func<bool> botWants, Action<bool> onResult,
                                float deadlineAt, Func<bool> until)
        {
            if (panel == null || buyer == null || card == null)
            {
                onResult?.Invoke(false);
                yield break;
            }

            bool hadAuctionBar = auctionBar != null && auctionBar.activeSelf;
            if (hadAuctionBar) auctionBar.SetActive(false);
            Coinpybara.Core.TurnSpotlight.Push(buyer);

            bool affordable = buyer.Coins >= price;
            ApplyFace(card);

            if (titleText != null)
                NameFit.Set(titleText, "CHỢ ĐEN — {0} được quyền mua riêng", buyer.playerName);

            if (offerText != null)
                offerText.text = affordable
                    ? $"{card.cardName}  •  Giá sàn {price} xu  (bạn có {buyer.Coins} xu)"
                    : $"{card.cardName}  •  Giá sàn {price} xu  —  bạn chỉ có {buyer.Coins} xu";

            bool isHuman = !buyer.isAI;
            if (buyButton != null)
            {
                buyButton.gameObject.SetActive(isHuman);
                buyButton.interactable = affordable;
            }
            if (buyButtonText != null)
                buyButtonText.text = affordable ? $"MUA - {price} XU" : "KHÔNG ĐỦ XU";
            if (skipButton != null) skipButton.gameObject.SetActive(isHuman);

            panel.SetActive(true);

            bool buy;

            if (isHuman && affordable)
            {
                answered = false;
                answerWasBuy = false;
                float left = deadlineAt >= 0f ? deadlineAt - Coinpybara.Online.OnlineRunner.Now : humanSeconds;
                // Thời gian còn lại hiện bằng viền quanh bảng góc của người được hỏi (Figma Gameplay_BlackMarket);
                // bảng đó được nhấc lên trên lớp phủ tối.
                try
                {
                    while (left > 0f && !answered && (until == null || !until()))
                    {
                        left = PanelTimer.Tick(left, deadlineAt, Tutorial.TutorialManager.ClocksPaused);   // mở Cài đặt giữa Hướng dẫn: đứng yên
                        PanelTimer.Show(buyer, Mathf.Max(0f, left), humanSeconds, urgentThreshold);
                        if (countdownText != null)
                        {
                            countdownText.text = Mathf.CeilToInt(Mathf.Max(0f, left)).ToString();
                            countdownText.color = (left <= urgentThreshold) ? urgentColor : normalColor;
                        }
                        yield return null;
                    }
                }
                finally
                {
                    PanelTimer.Hide();
                }
                // Hết giờ mà không bấm gì = bỏ qua. Không tự tiêu tiền của người chơi.
                buy = answered && answerWasBuy;
            }
            else if (until != null && !isHuman)
            {
                // Ván máy chủ, lượt người khác: chờ tới khi họ quyết xong (sự kiện về), viền chạy theo hạn chót máy chủ.
                if (countdownText != null) countdownText.text = string.Empty;
                yield return PanelTimer.CountdownUntil(buyer, until, deadlineAt, humanSeconds, urgentThreshold);
                buy = false;
            }
            else
            {
                if (countdownText != null) countdownText.text = string.Empty;
                float pause = UnityEngine.Random.Range(botPauseMin, botPauseMax);
                // Bot cũng có viền đếm giờ như người thật. Người thật thiếu xu cũng rơi vào nhánh này
                // nhưng không có gì để chọn, nên không bấm giờ.
                if (isHuman) yield return new WaitForSeconds(pause);
                else yield return PanelTimer.BotCountdown(buyer, pause, humanSeconds, urgentThreshold);
                buy = affordable && !isHuman && botWants();
                if (!buy) yield return new WaitForSeconds(botShowSeconds);
            }

            panel.SetActive(false);
            if (hadAuctionBar) auctionBar.SetActive(true);
            Coinpybara.Core.TurnSpotlight.Pop();

            onResult?.Invoke(buy);
        }

        private void ApplyFace(CardData card)
        {
            bool useSprite = false;

            if (cardFaceImage != null)
            {
                if (card.cardFace != null)
                {
                    cardFaceImage.enabled = true;
                    cardFaceImage.sprite = card.cardFace;

                    var rt = cardFaceImage.rectTransform;
                    rt.sizeDelta = portraitSize;
                    // Ảnh thẻ Minigame vẽ nằm ngang nhưng lưu trong khung dọc — xoay cả ô Image.
                    rt.localRotation = (card.cardType == CardType.Minigame)
                        ? Quaternion.Euler(0f, 0f, -90f)
                        : Quaternion.identity;

                    useSprite = true;
                }
                else
                {
                    cardFaceImage.enabled = false;
                }
            }

            if (textFallbackRoot != null) textFallbackRoot.SetActive(!useSprite);
            if (!useSprite)
            {
                if (fallbackNameText != null) fallbackNameText.text = card.cardName;
                if (fallbackDescText != null) fallbackDescText.text = card.description;
            }
        }
    }
}
