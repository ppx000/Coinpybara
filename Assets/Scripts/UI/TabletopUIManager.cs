using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Coinpybara.Core;
using Coinpybara.Cards;
using Coinpybara.Player;
using Coinpybara.Enums;
using Coinpybara.Rules;

namespace Coinpybara.UI
{
    public class TabletopUIManager : MonoBehaviour
    {
        public static TabletopUIManager Instance { get; private set; }

        [Header("Top Header HUD")]
        [SerializeField] private TextMeshProUGUI roundText;
        [SerializeField] private TextMeshProUGUI turnStatusText;

        [Header("Card Center Area")]
        [SerializeField] private GameObject cardPanel;
        [SerializeField] private TextMeshProUGUI cardNameText;
        [SerializeField] private TextMeshProUGUI cardTypeText;
        [SerializeField] private TextMeshProUGUI cardDescText;
        [SerializeField] private TextMeshProUGUI cardPriceText;
        [SerializeField] private Image cardHeaderBackground;
        [SerializeField] private GameObject mysteryCardBack;

        [Header("Auction Controls Panel")]
        [SerializeField] private GameObject auctionPanel;
        [Tooltip("O thong tin gia (Gia hien tai | Tra cao nhat) — doi cho theo luot bot / luot ban")]
        [SerializeField] private RectTransform bidInfoPill;
        [SerializeField] private TextMeshProUGUI currentBidText;
        [SerializeField] private TextMeshProUGUI highestBidderText;
        [SerializeField] private TextMeshProUGUI currentTurnBidderText;
        [SerializeField] private Button bidButton;
        [SerializeField] private Button passButton;
        [SerializeField] private TextMeshProUGUI bidButtonText;
        [SerializeField] private TextMeshProUGUI passButtonText;

        [Tooltip("Cum dieu khien cua nguoi choi (thanh keo + 2 nut). CHI hien khi toi luot ban dat gia.")]
        [SerializeField] private GameObject bidControls;

        [Tooltip("Thanh keo chon muc gia. Ve theo CA TUI TIEN (0 -> so xu dang co); nam dung san o muc " +
                 "toi thieu va khong keo xuong duoi muc do duoc.")]
        [SerializeField] private Slider bidSlider;

        [Tooltip("Doan xam phu len thanh keo tu 0 toi gia hien tai - phan khong duoc chon. " +
                 "Nam trong Fill Area de khop toa do voi phan to vang.")]
        [SerializeField] private RectTransform bidSliderLockedZone;

        [Tooltip("Doan to cam tu cuoi doan khoa toi num (Figma 'Doan da chon'). Slider KHONG giu fillRect " +
                 "vi Slider cua Unity luon to tu 0; TabletopUIManager tu dat neo.")]
        [SerializeField] private RectTransform bidSliderFill;

        [Tooltip("Chu canh thanh keo, hien so xu dat THEM so voi gia hien tai (vd. +2 xu).")]
        [SerializeField] private TextMeshProUGUI bidSliderValueText;

        [Header("Player Display Slots (Up to 4 players)")]
        [SerializeField] private List<PlayerSlotUI> playerSlots = new List<PlayerSlotUI>();

        [Header("Bang tin su kien")]
        [Tooltip("Khung bang tin (neo tren-giua). Moi dong la mot vien thuoc rieng xep tu tren xuong.")]
        [SerializeField] private RectTransform announcementRoot;

        [Tooltip("Cac vien thuoc dong tin, moi cai co CanvasGroup va mot TextMeshProUGUI con. So vien = so dong toi da.")]
        [SerializeField] private List<RectTransform> announcementPills = new List<RectTransform>();

        [Tooltip("Moi dong song bao lau roi tu bien mat")]
        [SerializeField] private float announceLifetime = 5f;

        [Tooltip("Mo dan trong bao nhieu giay cuoi doi")]
        [SerializeField] private float announceFadeSeconds = 1.2f;

        [Tooltip("Do mo theo thu tu tu dong moi nhat tro di (Figma: 1, 0.8, 0.55)")]
        [SerializeField] private float[] announceRankAlpha = { 1f, 0.8f, 0.55f };

        [Tooltip("Chu trong vien thuoc rong toi da bay nhieu, dai hon thi xuong hang")]
        [SerializeField] private float announceMaxTextWidth = 1080f;

        // Chỉ đọc — cho màn hướng dẫn biết phải khoanh sáng chỗ nào.
        public GameObject AuctionPanel => auctionPanel;
        public GameObject BidControls => bidControls;
        public Slider BidSlider => bidSlider;
        public Button BidButton => bidButton;
        public Button PassButton => passButton;
        public RectTransform AnnouncementRoot => announcementRoot;

        /// <summary>Bảng góc đang gắn với người chơi này, hoặc null.</summary>
        public PlayerSlotUI GetSlotFor(int playerId)
            => playerSlots.Find(s => s != null && s.gameObject.activeInHierarchy && s.BoundPlayerId == playerId);

        private void Awake()
        {
            if (Instance == null) Instance = this;
            else Destroy(gameObject);
            // Ngay từ Awake: dòng tin đầu ván có thể tới trước Start của script này.
            CacheAnnouncementPills();
        }

        private void Start()
        {
            SetupListeners();
            SubscribeEvents();

            // Hide panels initially
            if (cardPanel != null) cardPanel.SetActive(false);
            if (auctionPanel != null) auctionPanel.SetActive(false);

            if (GameManager.Instance != null && GameManager.Instance.Players.Count > 0)
            {
                HandlePlayersSetup(GameManager.Instance.Players);
                BindPlayers(GameManager.Instance.Players);
            }
        }

        private void OnDestroy()
        {
            MatchFeed.OnEvent -= HandleEvent;
            UnwatchPlayers();
        }

        public void SetupListeners()
        {
            if (bidButton != null)
            {
                bidButton.onClick.RemoveAllListeners();
                bidButton.onClick.AddListener(OnUserClickBid);
            }

            if (passButton != null)
            {
                passButton.onClick.RemoveAllListeners();
                passButton.onClick.AddListener(OnUserClickPass);
            }

            if (bidSlider != null)
            {
                bidSlider.wholeNumbers = true;
                bidSlider.onValueChanged.RemoveAllListeners();
                bidSlider.onValueChanged.AddListener(OnBidSliderChanged);
            }
        }

        public void SubscribeEvents()
        {
            MatchFeed.OnEvent -= HandleEvent;
            MatchFeed.OnEvent += HandleEvent;
            // Màn thắng (podium) do VictoryPodiumView tự nghe GameWon.
        }

        private static PlayerController P(int id) => MatchFeed.Player(id);

        private void HandleEvent(MatchEvent e)
        {
            switch (e)
            {
                case PlayersReady r: HandlePlayersSetup(r.players); BindPlayers(r.players); break;
                case RoundStarted r: UpdateRoundDisplay(r.round); break;
                case TurnStarted t: UpdateTurnDisplay(P(t.player)); break;
                case TurnSkippedJail s: HandlePlayerSkippedJail(P(s.player)); break;

                case CardDrawn d: DisplayDrawnCard(MatchFeed.Card(d.cardId)); break;
                // Lá Chợ đen bốc thêm trả về IM LẶNG — không ẩn lá chính đang giải.
                case CardDiscarded d: if (!d.silent) HideCardDisplay(); break;
                // Xáo lúc mở ván không phải "hết bài".
                case DeckShuffled s: if (!s.initial) HandleDeckReshuffled(); break;

                case AuctionStarted _: HandleAuctionStarted(); break;
                case BidderTurn _: UpdateAuctionUI(); break;
                case BidPlaced b: HandleBidPlaced(P(b.player), b.amount); break;
                case Passed p: HandlePlayerPassed(P(p.player), p.timeout); break;
                case AuctionWon w: HandleAuctionEnded(P(w.player), MatchFeed.Card(w.cardId), w.price); break;
                case AuctionCancelled c: HandleAuctionCancelled(MatchFeed.Card(c.cardId)); break;

                case MinigameStarted m: HandleMinigameStarted(MatchFeed.Card(m.cardId)); break;
                case MinigameFinished _: HandleMinigameFinished(); break;
                case RelicRollResult r: HandleRelicDice(P(r.player), r.value, r.isNew); break;
                case PairTriggered pt: ShowAnnouncement(MatchText.Pair(pt)); break;
                case Notice n: ShowAnnouncement(MatchText.Notice(n)); break;
            }
        }

        private void HandleMinigameStarted(CardData card) => ShowAnnouncement($"[MINIGAME] {(card != null ? card.cardName : "").ToUpper()}!");
        private void HandleMinigameFinished() => ShowAnnouncement("[MINIGAME] Kết thúc minigame.");
        private void HandlePlayerSkippedJail(PlayerController p) => ShowAnnouncement($"[Ở TÙ] {p.playerName} đang ở tù → mất lượt vòng này.");
        private void HandleDeckReshuffled() => ShowAnnouncement("[BỘ BÀI] Hết bài — xáo lại chồng bỏ thành chồng rút.");

        // Kết cục của một phiên đấu giá trước đây không hề được nói ra — chỉ có bảng biến mất.
        private void HandleAuctionEnded(PlayerController w, CardData c, int price)
        {
            HideAuctionPanel();
            if (w == null || c == null) return;
            ShowAnnouncement($"[ĐẤU GIÁ] {w.playerName} thắng '{c.cardName}' với giá {price} xu!");
        }

        private void HandleAuctionCancelled(CardData c)
        {
            HideAuctionPanel();
            ShowAnnouncement(c != null
                ? $"[ĐẤU GIÁ] Không ai mua '{c.cardName}' → thẻ bị bỏ."
                : "[ĐẤU GIÁ] Không ai đặt giá → thẻ bị bỏ.");
        }

        private void HandlePlayerPassed(PlayerController p, bool timedOut)
        {
            if (p == null) return;

            // Tự bấm bỏ cuộc và bị hết giờ là hai chuyện khác nhau — gộp chung thì người chơi
            // không biết mình vừa bị tính là bỏ lượt vì ngồi im.
            ShowAnnouncement(timedOut
                ? $"[ĐẤU GIÁ] {p.playerName} hết giờ suy nghĩ → tự động bỏ cuộc."
                : $"[ĐẤU GIÁ] {p.playerName} bỏ cuộc.");
        }

        private void HandleRelicDice(PlayerController p, int value, bool isNew)
        {
            if (p == null) return;
            ShowAnnouncement(isNew
                ? $"[BẢO VẬT] {p.playerName} đổ trúng {value} → nhận Bảo Vật #{value} ({p.RelicCount}/6)!"
                : $"[BẢO VẬT] {p.playerName} đổ trúng {value} → đã có Bảo Vật #{value}, hụt lượt này.");
        }

        // ============================================================
        //  TRANG THAI TUNG NGUOI CHOI
        // ============================================================

        private readonly List<PlayerController> watchedPlayers = new List<PlayerController>();

        // OnRelicChanged không truyền người chơi kèm theo, nên phải bọc qua closure. Giữ lại
        // đúng cái delegate đã đăng ký thì ván sau mới gỡ ra được — lambda dựng lại là một
        // object khác, trừ đi không ăn và handler cũ nằm lại vĩnh viễn.
        private readonly List<System.Action<int, bool>> relicWatchers = new List<System.Action<int, bool>>();

        private void HandlePlayersSetup(List<PlayerController> players)
        {
            UnwatchPlayers();
            if (players == null) return;

            foreach (var p in players)
            {
                if (p == null) continue;
                p.OnJailReleased += HandleJailReleased;
                p.OnIncomeFrozenApplied += HandleIncomeFrozen;
                p.OnIncomeBuffExpired += HandleBuffExpired;

                var captured = p;
                System.Action<int, bool> watcher = (n, got) => HandleRelicMilestone(captured, got);
                p.OnRelicChanged += watcher;

                watchedPlayers.Add(p);
                relicWatchers.Add(watcher);
            }
        }

        private void UnwatchPlayers()
        {
            for (int i = 0; i < watchedPlayers.Count; i++)
            {
                var p = watchedPlayers[i];
                if (p == null) continue;
                p.OnJailReleased -= HandleJailReleased;
                p.OnIncomeFrozenApplied -= HandleIncomeFrozen;
                p.OnIncomeBuffExpired -= HandleBuffExpired;
                if (i < relicWatchers.Count) p.OnRelicChanged -= relicWatchers[i];
            }
            watchedPlayers.Clear();
            relicWatchers.Clear();
        }

        private void HandleJailReleased(PlayerController p) => ShowAnnouncement($"[RA TÙ] {p.playerName} mãn hạn tù, vòng này chơi bình thường.");
        private void HandleIncomeFrozen(PlayerController p) => ShowAnnouncement($"[ĐÓNG BĂNG] {p.playerName} bị chặn lương → không nhận xu vòng này.");
        private void HandleBuffExpired(PlayerController p, int perRound) => ShowAnnouncement($"[HẾT BUFF] {p.playerName} hết hạn +{perRound} xu/vòng.");

        // Chạm 5/6 là khoảnh khắc căng nhất ván — cả bàn phải biết để còn chặn.
        private void HandleRelicMilestone(PlayerController p, bool acquired)
        {
            if (!acquired || p == null || p.RelicCount != 5) return;
            ShowAnnouncement($"[SẮP THẮNG] {p.playerName} đã có 5/6 bảo vật — chỉ còn 1 lá nữa!");
        }

        public void BindPlayers(List<PlayerController> players)
        {
            if (playerSlots == null || players == null)
            {
                Debug.LogError("[TabletopUIManager] Thieu bang goc hoac danh sach nguoi choi — chay lai Coinpybara ▸ Dựng Canvas UI.");
                return;
            }
            // Bảng thứ i là bảng của GHẾ i (CanvasBuilder dựng theo ghế: màu nền, vòng sáng, góc màn hình), cho MỌI chế độ.
            // Ván 2 người ngồi ghế 0 và 2, ván 3 người ghế 0, 1, 3 (MatchLayout) — gắn theo thứ tự danh sách thì đối thủ
            // rơi vào bảng của ghế khác, sai góc sai màu so với capy (30/11/2026).
            foreach (var p in players)
                if (p != null && (p.playerId < 0 || p.playerId >= playerSlots.Count))
                {
                    Debug.LogError($"[TabletopUIManager] {p.playerName} ngoi ghe {p.playerId} nhung chi co {playerSlots.Count} bang goc.");
                    return;
                }
            for (int i = 0; i < playerSlots.Count; i++)
            {
                var seated = players.Find(p => p != null && p.playerId == i);
                playerSlots[i].gameObject.SetActive(seated != null);
                if (seated != null) playerSlots[i].Bind(seated);
            }
        }

        private void UpdateRoundDisplay(int round)
        {
            if (roundText != null) roundText.text = $"VÒNG {round}";
            // User chốt 06/12/2026: câu ngắn; bỏ hai dòng báo đầu vòng "[Ở TÙ] … vào tù vòng này…" và "[BUFF] … nhận thêm…" (trùng:
            // lượt người ở tù đã có dòng "[Ở TÙ] … mất lượt", buff đã hiện ở số xu + nhãn dưới khung; trạng thái lúc RoundStarted cũng
            // chưa cập nhật vì máy chủ phát RoundStarted trước lương).
            ShowAnnouncement($"[VÒNG {round}] Mỗi người +2 xu");
        }

        private void UpdateTurnDisplay(PlayerController activePlayer)
        {
            if (activePlayer == null) return;

            string isYou = (!activePlayer.isAI) ? " (BẠN)" : "";
            string colored = $"<color=#{ColorUtility.ToHtmlStringRGB(activePlayer.playerColor)}><b>{activePlayer.playerName}{isYou}</b></color>";

            // Không còn thanh HUD trên đỉnh nên ô này thường để trống — giữ lại phòng khi
            // scene cũ có gắn.
            if (turnStatusText != null) turnStatusText.text = $"Lượt của: {colored}";

            // Tới lượt ai là dòng quan trọng nhất của cả ván, mà trước đây không hề được nói ra:
            // viền sáng bảng góc là manh mối duy nhất, và nhật ký thì đọc không ra ai làm gì.
            //
            // Dùng tên trơn, KHÔNG bọc <color>: bảng tin mờ dần bằng thẻ <alpha=#XX>, mà một
            // thẻ <color> lồng bên trong sẽ kéo alpha về FF — cả dòng nhạt đi còn mỗi cái tên
            // sáng trưng ở giữa.
            // Lượt của mình: "Tới lượt bạn rút bài." — không kèm tên (user chốt 29/11/2026).
            ShowAnnouncement(activePlayer.isAI ? $"[LƯỢT] Tới lượt {activePlayer.playerName} rút bài." : "[LƯỢT] Tới lượt bạn rút bài.");
        }

        private void DisplayDrawnCard(CardData card)
        {
            if (cardPanel == null || card == null) return;

            cardPanel.SetActive(true);

            bool isMystery = (card.cardType == CardType.Mystery);
            if (mysteryCardBack != null) mysteryCardBack.SetActive(isMystery);

            if (cardNameText != null) cardNameText.text = isMystery ? "THẺ HUYỀN BÍ" : card.cardName;
            if (cardTypeText != null) cardTypeText.text = isMystery ? "Đấu giá mù (mặt trước ẩn)" : GetCardTypeDisplayName(card.cardType);
            if (cardDescText != null) cardDescText.text = isMystery ? "Chỉ lật mở sau khi có người đấu giá thành công!" : card.description;
            if (cardPriceText != null) cardPriceText.text = (card.cardType == CardType.Minigame) ? "Không đấu giá" : $"Giá sàn: {card.basePrice} xu";

            if (cardHeaderBackground != null) cardHeaderBackground.color = card.themeColor;
        }

        private void HideCardDisplay()
        {
            if (cardPanel != null) cardPanel.SetActive(false);
        }

        private void HandleAuctionStarted()
        {
            if (auctionPanel != null) auctionPanel.SetActive(true);
            UpdateAuctionUI();
        }

        private void HandleBidPlaced(PlayerController bidder, int amount)
        {
            UpdateAuctionUI();
            ShowAnnouncement($"[ĐẤU GIÁ] {bidder.playerName} nâng giá lên {amount} xu!");
        }

        private void UpdateAuctionUI()
        {
            if (GameManager.Instance == null || !GameManager.Instance.IsAuctionActive) return;

            int minBid = GameManager.Instance.MinNextBid;
            var currentBidder = GameManager.Instance.CurrentBidder;
            var highest = GameManager.Instance.HighestBidder;

            bool isHumanTurn = (currentBidder != null && !currentBidder.isAI);
            bool canAfford = (currentBidder != null && currentBidder.Coins >= minBid);

            // Bố cục thanh PHẢI đổi trước khi NameFit đo bề rộng khung chữ, không thì tên bị cắt còn mỗi "…" (L3, 06/12/2026).
            LayoutAuctionBar(!isHumanTurn ? AuctionLayout.Bot : canAfford ? AuctionLayout.You : AuctionLayout.YouCantAfford);

            if (currentBidText != null) currentBidText.text = $"Giá hiện tại: <color=#FFD45E>{GameManager.Instance.CurrentBid} xu</color>";
            if (highestBidderText != null) NameFit.Set(highestBidderText, highest != null ? "Trả cao nhất: {0}" : "Chưa ai đặt giá", highest?.playerName);

            if (currentTurnBidderText != null && currentBidder != null)
            {
                // Figma: lượt bạn chữ vàng canh trái cạnh ô giá; lượt bot chữ trắng canh giữa phía trên ô giá.
                if (isHumanTurn)
                {
                    currentTurnBidderText.text = "ĐẾN LƯỢT BẠN";   // không kèm tên mình (user chốt 29/11/2026)
                    currentTurnBidderText.color = TurnYou;
                    currentTurnBidderText.alignment = TextAlignmentOptions.MidlineLeft;
                }
                else
                {
                    NameFit.Set(currentTurnBidderText, "{0} đang suy nghĩ…", currentBidder.playerName);
                    currentTurnBidderText.color = Color.white;
                    currentTurnBidderText.alignment = TextAlignmentOptions.Center;
                }
            }

            if (passButtonText != null)
            {
                passButtonText.text = "Bỏ cuộc";
            }


            // Hai nút + thanh kéo chỉ hiện khi tới lượt BẠN. Lượt bot (hay khi bạn ở tù, vốn không
            // được vào phiên) thì ẩn cả cụm — dòng thông tin phía trên vẫn hiện để theo dõi.
            if (bidControls != null) bidControls.SetActive(isHumanTurn);
            // Âm "Tới lượt bạn" mỗi lần bảng đặt giá của bạn hiện ra (bảng được vẽ lại nhiều lần trong một lượt — chỉ kêu lần đầu).
            if (isHumanTurn && !yourBidTurnSounded) Coinpybara.Audio.MatchAudio.YourBidTurn();
            yourBidTurnSounded = isHumanTurn;
            if (!isHumanTurn)
            {
                // Canvas cũ chưa có cụm bidControls thì nút vẫn nằm đó — ít nhất phải khoá lại.
                if (bidButton != null) bidButton.interactable = false;
                if (passButton != null) passButton.interactable = false;
                return;
            }

            // Không đủ xu cho mức tối thiểu thì ẩn hẳn thanh kéo + nút Đặt giá, chỉ còn Bỏ cuộc
            // (ButtonRow là Horizontal Layout nên nút Bỏ cuộc tự dạt vào giữa).
            if (bidSlider != null) bidSlider.gameObject.SetActive(canAfford);
            if (bidSliderValueText != null) bidSliderValueText.gameObject.SetActive(canAfford);
            if (bidButton != null)
            {
                bidButton.gameObject.SetActive(canAfford);
                bidButton.interactable = canAfford;
            }
            if (passButton != null) passButton.interactable = true;
            if (!canAfford) return;

            // Thanh vẽ theo CẢ TÚI TIỀN (1 xu → số xu đang có — không ai đặt được 0 xu): đoạn dưới mức
            // tối thiểu tô xám, núm đứng sẵn ở mức tối thiểu và OnBidSliderChanged chặn không cho kéo xuống dưới.
            // Người thắng trả nguyên giá nên không đặt quá số xu đang có. Mỗi lượt về lại mức
            // tối thiểu, để bấm vội thì vẫn chỉ nâng 1 xu như trước.
            if (bidSlider != null)
            {
                int coins = currentBidder.Coins;
                bidSlider.minValue = MinPossibleBid;
                bidSlider.maxValue = coins;
                bidSlider.SetValueWithoutNotify(minBid);
                // Chỉ có đúng một mức giá thì khoá lại, nhưng vẫn hiện.
                bidSlider.interactable = coins > minBid;

                // Đoạn xám chạy tới MỨC TỐI THIỂU (không phải giá hiện tại như Figma YourBid — user chốt 29/11/2026):
                // núm luôn nằm sát cuối đoạn xám, không còn khúc cam thấy được mà kéo không được. Mức tối thiểu
                // là 1 xu thì không có gì để khoá → ẩn hẳn đoạn xám cùng ổ khoá.
                bidLockedTo = coins > MinPossibleBid
                    ? Mathf.Clamp01((minBid - MinPossibleBid) / (float)(coins - MinPossibleBid)) : 0f;
                if (bidSliderLockedZone != null)
                {
                    bidSliderLockedZone.gameObject.SetActive(minBid > MinPossibleBid);
                    bidSliderLockedZone.anchorMin = new Vector2(0f, 0f);
                    bidSliderLockedZone.anchorMax = new Vector2(bidLockedTo, 1f);
                }
                UpdateBidSliderFill();
            }

            RefreshBidLabels();
        }

        // ============================================================
        //  BỐ CỤC THANH ĐẤU GIÁ (Figma Gameplay_BotBidding / YourBid / YourBid_CantAfford)
        // ============================================================

        private static readonly Color TurnYou = new Color32(0xFF, 0xD4, 0x5E, 255);

        private enum AuctionLayout { Bot, You, YouCantAfford }

        /// <summary>
        /// Thanh neo dưới-giữa, nên đổi chiều cao là mép trên nhích lên; các phần con neo theo mép trên.
        /// Toạ độ (x, y) tính từ góc trên-trái của thanh, chép từ frame Figma. Bề ngang tự co theo phần trống giữa hai dải cặp
        /// (HANDOFF_Coinpybara_XungKhacCongHuong 3.7): FIT = bề ngang vùng chứa − 2 × (26 + 356 + 10 + 112 + 10);
        /// lượt bạn min(900, FIT), lượt người khác min(680, FIT). Cụm điều khiển (BidControls) toạ độ tính từ y = 52 của thanh.
        /// </summary>
        private void LayoutAuctionBar(AuctionLayout layout)
        {
            var bar = (auctionPanel != null) ? auctionPanel.transform as RectTransform : null;
            if (bar == null) return;

            lastAuctionLayout = layout;
            float fit = FitWidth();
            var turn = currentTurnBidderText != null ? currentTurnBidderText.rectTransform : null;
            var controls = bidControls != null ? bidControls.transform as RectTransform : null;
            var passRt = passButton != null ? passButton.transform as RectTransform : null;
            var bidRt = bidButton != null ? bidButton.transform as RectTransform : null;
            var sliderRt = bidSlider != null ? bidSlider.transform as RectTransform : null;
            var valueRt = bidSliderValueText != null ? bidSliderValueText.rectTransform : null;

            if (layout == AuctionLayout.Bot)
            {
                // W < 680 (4:3: FIT ≈ 634): chữ lượt rộng W − 40, ô giá thu theo W − 40 và căn giữa — bàn giao không ghi, tự suy cho cân.
                float w = Mathf.Min(680f, fit);
                bar.sizeDelta = new Vector2(w, 106f);
                PlaceTopLeft(turn, 20f, 6f, w - 40f, 44f);
                float pw = Mathf.Min(520f, w - 40f);
                LayoutInfoPill((w - pw) * 0.5f, 52f, pw, pw < 520f ? 21f : 24f);
                return;
            }

            float W = Mathf.Min(900f, fit);
            bool wide = W >= 900f;
            bar.sizeDelta = new Vector2(W, layout == AuctionLayout.You ? 186f : 142f);
            if (controls != null) controls.sizeDelta = new Vector2(W, controls.sizeDelta.y);

            if (wide)
            {
                PlaceTopLeft(turn, 22f, 6f, 330f, 44f);
                LayoutInfoPill(360f, 6f, 520f, 24f);
            }
            else
            {
                PlaceTopLeft(turn, 22f, 6f, 230f, 44f);
                LayoutInfoPill(258f, 6f, W - 278f, 21f);
            }

            if (layout == AuctionLayout.You)
            {
                // y trong cụm điều khiển = y trong thanh − 52. Thanh kéo + số + hai nút luôn bám W (W = 900 trùng số cũ).
                PlaceTopLeft(sliderRt, 26f, 2f, W - 186f, 44f);
                PlaceTopLeft(valueRt, W - 150f, 2f, 124f, 44f);
                // Bỏ cuộc (lựa chọn tiêu cực) BÊN TRÁI, Đặt giá bên phải (user chốt 06/12/2026).
                PlaceTopLeft(passRt, W * 0.5f - 292f, 52f, 280f, 72f);
                PlaceTopLeft(bidRt, W * 0.5f + 12f, 52f, 280f, 72f);
            }
            else
            {
                // Không đủ xu: chỉ còn nút Bỏ cuộc (W/2 − 120, y 60 trong thanh), dạt vào giữa, thanh thấp lại.
                PlaceTopLeft(passRt, W * 0.5f - 120f, 8f, 240f, 72f);
            }
        }

        /// <summary>Ô giá "Giá hiện tại | Trả cao nhất" cao 44: hai phần chia theo tỉ lệ 190 / 304 của bề rộng 520 (lề + vạch cố định 26).</summary>
        private void LayoutInfoPill(float x, float y, float w, float fontSize)
        {
            PlaceTopLeft(bidInfoPill, x, y, w, 44f);
            float inner = Mathf.Max(0f, w - 26f);
            float cur = inner * 190f / 494f;
            PlaceTopLeft(currentBidText != null ? currentBidText.rectTransform : null, 10f, 0f, cur, 44f);
            PlaceTopLeft(bidInfoPill != null ? bidInfoPill.Find("Divider") as RectTransform : null, 10f + cur + 4f, 9f, 2f, 26f);
            PlaceTopLeft(highestBidderText != null ? highestBidderText.rectTransform : null, 10f + cur + 8f, 0f, inner - cur, 44f);
            if (currentBidText != null) currentBidText.fontSize = fontSize;
            if (highestBidderText != null) highestBidderText.fontSize = fontSize;
        }

        private AuctionLayout lastAuctionLayout = AuctionLayout.Bot;
        private float lastWidthSeen = -1f;

        /// <summary>Bề ngang vùng chứa thanh đấu giá (vùng an toàn của Canvas) — cùng hệ toạ độ với dải cặp.</summary>
        private float ParentWidth()
        {
            var bar = (auctionPanel != null) ? auctionPanel.transform as RectTransform : null;
            var parent = bar != null ? bar.parent as RectTransform : null;
            return (parent != null && parent.rect.width > 1f) ? parent.rect.width : 1920f;
        }

        /// <summary>Phần trống giữa hai dải cặp: bề ngang − 2 × (26 + 356 + 10 + 112 + 10).</summary>
        private float FitWidth() => Mathf.Max(300f, ParentWidth() - 2f * PairStyle.SideReserve);

        /// <summary>Đổi cỡ màn / vùng an toàn: tính lại thanh đấu giá và dải tin (HANDOFF 3.7).</summary>
        private void OnRectTransformDimensionsChange() => RefreshForWidth();

        private void RefreshForWidth()
        {
            if (Mathf.Approximately(ParentWidth(), lastWidthSeen)) return;
            lastWidthSeen = ParentWidth();
            if (auctionPanel != null && auctionPanel.activeSelf) LayoutAuctionBar(lastAuctionLayout);
            announceLayoutDirty = true;
            if (announceLines.Count > 0) announceDirty = true;
        }

        private static void PlaceTopLeft(RectTransform rt, float x, float y, float w, float h)
        {
            if (rt == null) return;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(x, -y);
            rt.sizeDelta = new Vector2(w, h);
        }

        private void OnBidSliderChanged(float value)
        {
            // Slider của Unity chỉ có một cận dưới là minValue — mà minValue = 1 xu để thanh vẽ được
            // cả túi tiền. Nên tự chặn ở đây: kéo xuống dưới mức tối thiểu là núm dội lại.
            var auction = GameManager.Instance;
            if (bidSlider != null && auction != null && auction.IsAuctionActive && value < auction.MinNextBid)
                bidSlider.SetValueWithoutNotify(auction.MinNextBid);

            UpdateBidSliderFill();
            RefreshBidLabels();
        }

        /// <summary>Mức đặt giá nhỏ nhất có thể — đầu trái thanh kéo.</summary>
        private const int MinPossibleBid = 1;

        /// <summary>Tỉ lệ (0..1) trên thanh tại mức tối thiểu — mép phải đoạn xám, mép trái đoạn cam.</summary>
        private float bidLockedTo;

        /// <summary>Đoạn cam chạy từ cuối đoạn xám tới tâm núm, hai viên chạm đầu nhau như Figma.</summary>
        private void UpdateBidSliderFill()
        {
            if (bidSlider == null || bidSliderFill == null) return;
            float to = Mathf.Max(bidLockedTo, bidSlider.normalizedValue);
            bidSliderFill.anchorMin = new Vector2(bidLockedTo, 0f);
            bidSliderFill.anchorMax = new Vector2(to, 1f);
            bidSliderFill.offsetMin = bidSliderFill.offsetMax = Vector2.zero;
        }

        /// <summary>Mức giá đang chọn trên thanh kéo, luôn nằm trong [mức tối thiểu, số xu đang có].</summary>
        private int SelectedBid()
        {
            var auction = GameManager.Instance;
            int min = auction.MinNextBid;
            if (bidSlider == null) return min;

            int coins = (auction.CurrentBidder != null) ? auction.CurrentBidder.Coins : min;
            return Mathf.Clamp(Mathf.RoundToInt(bidSlider.value), min, Mathf.Max(min, coins));
        }

        private void RefreshBidLabels()
        {
            var auction = GameManager.Instance;
            if (auction == null || !auction.IsAuctionActive) return;

            var bidder = auction.CurrentBidder;
            bool canAfford = bidder != null && bidder.Coins >= auction.MinNextBid;
            int amount = SelectedBid();
            int raise = amount - auction.CurrentBid;   // chưa ai đặt thì mức đầu là giá sàn → +0

            if (bidButtonText != null)
                bidButtonText.text = canAfford ? $"Đặt {amount} xu" : "Không đủ xu";

            if (bidSliderValueText != null)
                bidSliderValueText.text = !canAfford ? "—" : (raise > 0 ? $"+{raise} xu" : "Giá sàn");
        }

        /// <summary>Bảng đặt giá của bạn đang hiện và đã kêu "Tới lượt bạn" — hết lượt bạn / hết phiên thì về false.</summary>
        private bool yourBidTurnSounded;

        private void HideAuctionPanel()
        {
            yourBidTurnSounded = false;
            if (auctionPanel != null) auctionPanel.SetActive(false);
        }

        private class AnnounceLine
        {
            public string text;
            public float born;
        }

        private readonly List<AnnounceLine> announceLines = new List<AnnounceLine>();
        private bool announceDirty;

        /// <summary>
        /// Đẩy một dòng vào bảng tin.
        ///
        /// Đây là BẢNG TIN chứ không phải hàng đợi, và đó là điểm mấu chốt: dòng mới hiện ra
        /// NGAY lúc sự kiện xảy ra, không chờ dòng trước hết giờ. Xếp hàng thì chữ chạy chậm
        /// hơn sân đấu — giải một lá bài bắn ra bốn năm dòng liền nhau là thông báo tụt lại
        /// cả chục giây, người chơi đang nhìn xúc xắc lượt sau mà chữ còn kể chuyện lượt trước.
        ///
        /// Đổi lại, mấy dòng gần nhất cùng nằm trên màn hình, dòng cũ mờ dần rồi tự rụng, nên
        /// không mất dòng nào mà cũng không dòng nào bị trễ.
        /// </summary>
        /// <param name="logAtTop">Chép vào Nhật ký ở dòng ĐẦU thay vì cuối (dòng mẫu của Hướng dẫn, không phải sự kiện).</param>
        public void ShowAnnouncement(string message, bool logAtTop = false)
        {
            if (string.IsNullOrEmpty(message)) return;

            // Bảng tin trên đầu chỉ giữ vài dòng rồi cho rụng; ô thoại bên phải giữ tất.
            ChatLogView.Log(message, logAtTop);

            announceLines.Add(new AnnounceLine { text = message, born = Time.time });
            while (announceLines.Count > Mathf.Max(1, announcementPills.Count)) announceLines.RemoveAt(0);

            announceLayoutDirty = true;
            announceDirty = true;
            RenderAnnouncements();
        }

        private void Update()
        {
            RefreshForWidth();   // vùng an toàn đổi bề ngang (OnRectTransformDimensionsChange chỉ bắt đổi của Canvas)
            // Chỉ vẽ lại khi còn dòng sống — hết thì thôi, không đụng vào bảng tin mỗi frame.
            if (announceDirty) RenderAnnouncements();
        }

        private TextMeshProUGUI[] pillTexts = new TextMeshProUGUI[0];
        private CanvasGroup[] pillGroups = new CanvasGroup[0];
        private bool announceLayoutDirty;

        private void CacheAnnouncementPills()
        {
            int n = announcementPills.Count;
            pillTexts = new TextMeshProUGUI[n];
            pillGroups = new CanvasGroup[n];
            for (int i = 0; i < n; i++)
            {
                var p = announcementPills[i];
                if (p == null) continue;
                pillTexts[i] = p.GetComponentInChildren<TextMeshProUGUI>(true);
                pillGroups[i] = p.GetComponent<CanvasGroup>();
                p.gameObject.SetActive(false);
            }
        }

        private const float PillPadX = 20f, PillMinH = 42f, PillGap = 2f;

        /// <summary>
        /// Mỗi dòng một viên thuốc (Figma Bảng tin sự kiện), canh giữa, xếp từ trên xuống, dòng mới nhất dưới
        /// cùng. Dòng cũ mờ hơn dòng mới theo thứ tự (announceRankAlpha), và mờ dần trong giây cuối đời.
        /// Độ mờ đi qua CanvasGroup nên thẻ màu của nhãn [ ... ] không bị kéo về đậm như khi dùng thẻ &lt;alpha&gt;.
        /// </summary>
        private void RenderAnnouncements()
        {
            if (pillTexts.Length == 0) { announceDirty = false; return; }

            float now = Time.time;
            // Hướng dẫn đang khoanh Bảng tin: giữ các dòng sáng đủ, không cho rụng; bấm Tiếp xong còn sống thêm vài giây.
            bool hold = Tutorial.TutorialManager.HoldingAnnouncements;
            for (int i = announceLines.Count - 1; i >= 0; i--)
            {
                if (hold) announceLines[i].born = Mathf.Max(announceLines[i].born, now - Mathf.Max(0f, announceLifetime - announceFadeSeconds - 1.5f));
                else if (now - announceLines[i].born >= announceLifetime) { announceLines.RemoveAt(i); announceLayoutDirty = true; }
            }

            // Mỗi viên tin rộng tối đa FIT để không đè dải cặp hai góc trên (HANDOFF 3.7).
            float maxTextW = Mathf.Min(announceMaxTextWidth, FitWidth() - PillPadX * 2f);
            int count = announceLines.Count;
            float y = 0f;
            for (int i = 0; i < pillTexts.Length; i++)
            {
                var pill = announcementPills[i];
                if (pill == null) continue;
                bool used = i < count;
                if (pill.gameObject.activeSelf != used) pill.gameObject.SetActive(used);
                if (!used) continue;

                var line = announceLines[i];
                var txt = pillTexts[i];
                if (announceLayoutDirty && txt != null)
                {
                    txt.text = EventTagColors.Decorate(line.text, null);
                    Vector2 pref = txt.GetPreferredValues(txt.text, maxTextW, 0f);
                    float w = Mathf.Min(pref.x, maxTextW) + PillPadX * 2f;
                    float h = Mathf.Max(PillMinH, pref.y + 4f);
                    pill.anchorMin = pill.anchorMax = pill.pivot = new Vector2(0.5f, 1f);
                    pill.anchoredPosition = new Vector2(0f, -y);
                    pill.sizeDelta = new Vector2(w, h);
                    y += h + PillGap;
                }

                float left = announceLifetime - (now - line.born);
                float fade = (announceFadeSeconds > 0f) ? Mathf.Clamp01(left / announceFadeSeconds) : 1f;
                int rank = count - 1 - i;   // 0 = mới nhất
                float a = (announceRankAlpha != null && announceRankAlpha.Length > 0)
                    ? announceRankAlpha[Mathf.Min(rank, announceRankAlpha.Length - 1)] : 1f;
                if (pillGroups[i] != null) pillGroups[i].alpha = fade * a;
            }
            announceLayoutDirty = false;
            if (count == 0) announceDirty = false;
        }

        private void OnUserClickBid()
        {
            var bidder = GameManager.Instance.CurrentBidder;
            if (bidder != null && !bidder.isAI)
            {
                int amount = SelectedBid();
                // Màn hướng dẫn: đặt sai mức giá thì bị chặn lại và nhắc làm lại bước đó.
                if (!Tutorial.TutorialManager.AllowHumanBid(amount)) return;
                GameManager.Instance.SubmitHumanBid(amount);
            }
        }

        private void OnUserClickPass()
        {
            var bidder = GameManager.Instance.CurrentBidder;
            if (bidder != null && !bidder.isAI)
            {
                if (!Tutorial.TutorialManager.AllowHumanPass()) return;
                GameManager.Instance.SubmitHumanPass();
            }
        }

        private string GetCardTypeDisplayName(CardType type)
        {
            switch (type)
            {
                case CardType.Artifact: return "THẺ BẢO VẬT";
                case CardType.Opportunity: return "THẺ CƠ HỘI";
                case CardType.Mystery: return "THẺ HUYỀN BÍ";
                case CardType.Minigame: return "THẺ MINIGAME";
                default: return "THẺ BÀI";
            }
        }
    }
}
