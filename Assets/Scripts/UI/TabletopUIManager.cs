using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Coinpybara.Core;
using Coinpybara.Cards;
using Coinpybara.Player;
using Coinpybara.Auction;
using Coinpybara.Dice;
using Coinpybara.Minigames;
using Coinpybara.Enums;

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

            if (TurnManager.Instance != null && TurnManager.Instance.Players != null && TurnManager.Instance.Players.Count > 0)
            {
                BindPlayers(TurnManager.Instance.Players);
            }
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
            if (TurnManager.Instance != null)
            {
                TurnManager.Instance.OnPlayersSetup -= HandlePlayersSetup;
                TurnManager.Instance.OnPlayersSetup += HandlePlayersSetup;

                TurnManager.Instance.OnPlayersSetup -= BindPlayers;
                TurnManager.Instance.OnPlayersSetup += BindPlayers;

                TurnManager.Instance.OnRoundStarted -= UpdateRoundDisplay;
                TurnManager.Instance.OnRoundStarted += UpdateRoundDisplay;

                TurnManager.Instance.OnTurnStarted -= UpdateTurnDisplay;
                TurnManager.Instance.OnTurnStarted += UpdateTurnDisplay;

                TurnManager.Instance.OnPlayerSkippedJail -= HandlePlayerSkippedJail;
                TurnManager.Instance.OnPlayerSkippedJail += HandlePlayerSkippedJail;
                // Màn thắng (podium) do VictoryPodiumView tự nghe OnGameWon.
            }

            if (DeckManager.Instance != null)
            {
                DeckManager.Instance.OnCardDrawn -= DisplayDrawnCard;
                DeckManager.Instance.OnCardDrawn += DisplayDrawnCard;

                DeckManager.Instance.OnCardDiscarded -= HandleCardDiscarded;
                DeckManager.Instance.OnCardDiscarded += HandleCardDiscarded;

                DeckManager.Instance.OnDeckReshuffled -= HandleDeckReshuffled;
                DeckManager.Instance.OnDeckReshuffled += HandleDeckReshuffled;
            }

            if (AuctionManager.Instance != null)
            {
                AuctionManager.Instance.OnAuctionStarted -= HandleAuctionStarted;
                AuctionManager.Instance.OnAuctionStarted += HandleAuctionStarted;

                AuctionManager.Instance.OnNextBidderTurn -= HandleNextBidder;
                AuctionManager.Instance.OnNextBidderTurn += HandleNextBidder;

                AuctionManager.Instance.OnBidPlaced -= HandleBidPlaced;
                AuctionManager.Instance.OnBidPlaced += HandleBidPlaced;

                AuctionManager.Instance.OnPlayerPassed -= HandlePlayerPassed;
                AuctionManager.Instance.OnPlayerPassed += HandlePlayerPassed;

                AuctionManager.Instance.OnAuctionEnded -= HandleAuctionEnded;
                AuctionManager.Instance.OnAuctionEnded += HandleAuctionEnded;

                AuctionManager.Instance.OnAuctionCancelled -= HandleAuctionCancelled;
                AuctionManager.Instance.OnAuctionCancelled += HandleAuctionCancelled;
            }

            if (MinigameManager.Instance != null)
            {
                MinigameManager.Instance.OnMinigameStarted -= HandleMinigameStarted;
                MinigameManager.Instance.OnMinigameStarted += HandleMinigameStarted;

                MinigameManager.Instance.OnMinigameAnnouncement -= ShowAnnouncement;
                MinigameManager.Instance.OnMinigameAnnouncement += ShowAnnouncement;

                MinigameManager.Instance.OnMinigameFinished -= HandleMinigameFinished;
                MinigameManager.Instance.OnMinigameFinished += HandleMinigameFinished;
            }

            if (DiceManager.Instance != null)
            {
                DiceManager.Instance.OnSingleDiceResult -= HandleRelicDice;
                DiceManager.Instance.OnSingleDiceResult += HandleRelicDice;
            }

            if (CardResolver.Instance != null)
            {
                CardResolver.Instance.OnEffectMessage -= ShowAnnouncement;
                CardResolver.Instance.OnEffectMessage += ShowAnnouncement;
            }
        }

        private void HandleCardDiscarded(CardData c) => HideCardDisplay();
        private void HandleMinigameStarted(MinigameType type, string name) => ShowAnnouncement($"[MINIGAME] {name.ToUpper()}!");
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

        private void HandlePlayerPassed(PlayerController p)
        {
            if (p == null) return;

            // Tự bấm bỏ cuộc và bị hết giờ là hai chuyện khác nhau — gộp chung thì người chơi
            // không biết mình vừa bị tính là bỏ lượt vì ngồi im.
            bool timedOut = AuctionManager.Instance != null && AuctionManager.Instance.LastPassWasTimeout;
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
            if (playerSlots == null) return;
            for (int i = 0; i < playerSlots.Count; i++)
            {
                // Màn hướng dẫn xếp theo GHẾ: bot duy nhất ngồi ghế 2 (trên), nên bảng thứ i gắn
                // với người có playerId = i chứ không phải người thứ i trong danh sách.
                if (Tutorial.TutorialManager.IsActive)
                {
                    var seated = players.Find(p => p != null && p.playerId == i);
                    playerSlots[i].gameObject.SetActive(seated != null);
                    if (seated != null) playerSlots[i].Bind(seated);
                    continue;
                }

                if (i < players.Count)
                {
                    playerSlots[i].gameObject.SetActive(true);
                    playerSlots[i].Bind(players[i]);
                }
                else
                {
                    playerSlots[i].gameObject.SetActive(false);
                }
            }
        }

        private void UpdateRoundDisplay(int round)
        {
            if (roundText != null) roundText.text = $"VÒNG {round}";
            ShowAnnouncement($"[VÒNG {round}] Bắt đầu vòng mới — tất cả nhận +2 xu.");

            // Ai bi phat thi phai noi ra ngay dau vong, khong thi den luot ho nguoi choi moi
            // ngo ra vi sao ho bi bo qua / khong duoc phat tien.
            if (TurnManager.Instance == null || TurnManager.Instance.Players == null) return;
            foreach (var p in TurnManager.Instance.Players)
            {
                if (p == null) continue;
                if (p.IsInJail) ShowAnnouncement($"[Ở TÙ] {p.playerName} vào tù vòng này → không lương, không đấu giá.");
                else if (p.activeIncomeBuffs.Count > 0)
                {
                    var b = p.activeIncomeBuffs[0];
                    ShowAnnouncement($"[BUFF] {p.playerName} nhận thêm +{b.coinsPerRound} xu (còn {b.roundsRemaining} vòng).");
                }
            }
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
            ShowAnnouncement($"[LƯỢT] Tới lượt {activePlayer.playerName}{isYou} rút bài.");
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

        private void HandleAuctionStarted(CardData card, int startBid, PlayerController firstBidder)
        {
            if (auctionPanel != null) auctionPanel.SetActive(true);
            UpdateAuctionUI();
        }

        private void HandleNextBidder(PlayerController bidder)
        {
            UpdateAuctionUI();
        }

        private void HandleBidPlaced(PlayerController bidder, int amount)
        {
            UpdateAuctionUI();
            ShowAnnouncement($"[ĐẤU GIÁ] {bidder.playerName} nâng giá lên {amount} xu!");
        }

        private void UpdateAuctionUI()
        {
            if (AuctionManager.Instance == null || !AuctionManager.Instance.IsAuctionActive) return;

            int minBid = AuctionManager.Instance.MinNextBid;
            var currentBidder = AuctionManager.Instance.CurrentBidder;
            var highest = AuctionManager.Instance.HighestBidder;

            if (currentBidText != null) currentBidText.text = $"Giá hiện tại: <color=#FFD45E>{AuctionManager.Instance.CurrentBid} xu</color>";
            if (highestBidderText != null) highestBidderText.text = highest != null ? $"Trả cao nhất: {highest.playerName}" : "Chưa ai đặt giá";

            bool isHumanTurn = (currentBidder != null && !currentBidder.isAI);
            bool canAfford = (currentBidder != null && currentBidder.Coins >= minBid);

            if (currentTurnBidderText != null && currentBidder != null)
            {
                // Figma: lượt bạn chữ vàng canh trái cạnh ô giá; lượt bot chữ trắng canh giữa phía trên ô giá.
                if (isHumanTurn)
                {
                    currentTurnBidderText.text = $"ĐẾN LƯỢT BẠN ({currentBidder.playerName})";
                    currentTurnBidderText.color = TurnYou;
                    currentTurnBidderText.alignment = TextAlignmentOptions.MidlineLeft;
                }
                else
                {
                    currentTurnBidderText.text = $"Đang chờ: {currentBidder.playerName} đang suy nghĩ...";
                    currentTurnBidderText.color = Color.white;
                    currentTurnBidderText.alignment = TextAlignmentOptions.Center;
                }
            }

            if (passButtonText != null)
            {
                passButtonText.text = "Bỏ cuộc";
            }

            LayoutAuctionBar(!isHumanTurn ? AuctionLayout.Bot : canAfford ? AuctionLayout.You : AuctionLayout.YouCantAfford);

            // Hai nút + thanh kéo chỉ hiện khi tới lượt BẠN. Lượt bot (hay khi bạn ở tù, vốn không
            // được vào phiên) thì ẩn cả cụm — dòng thông tin phía trên vẫn hiện để theo dõi.
            if (bidControls != null) bidControls.SetActive(isHumanTurn);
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

            // Thanh vẽ theo CẢ TÚI TIỀN (0 → số xu đang có): đoạn tới giá hiện tại tô xám,
            // núm đứng sẵn ở mức tối thiểu và OnBidSliderChanged chặn không cho kéo xuống dưới.
            // Người thắng trả nguyên giá nên không đặt quá số xu đang có. Mỗi lượt về lại mức
            // tối thiểu, để bấm vội thì vẫn chỉ nâng 1 xu như trước.
            if (bidSlider != null)
            {
                int coins = currentBidder.Coins;
                bidSlider.minValue = 0;
                bidSlider.maxValue = coins;
                bidSlider.SetValueWithoutNotify(minBid);
                // Chỉ có đúng một mức giá thì khoá lại, nhưng vẫn hiện.
                bidSlider.interactable = coins > minBid;

                // Figma YourBid: đoạn xám luôn từ 0 tới GIÁ HIỆN TẠI. Chưa ai đặt thì núm đứng ngay
                // cuối đoạn xám (được đặt đúng giá sàn); có người đặt rồi thì núm cách đó 1 xu.
                bidLockedTo = Mathf.Clamp01(AuctionManager.Instance.CurrentBid / (float)coins);
                if (bidSliderLockedZone != null)
                {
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
        /// Toạ độ (x, y) tính từ góc trên-trái của thanh, chép từ frame Figma.
        /// </summary>
        private void LayoutAuctionBar(AuctionLayout layout)
        {
            var bar = (auctionPanel != null) ? auctionPanel.transform as RectTransform : null;
            if (bar == null) return;

            switch (layout)
            {
                case AuctionLayout.Bot:
                    bar.sizeDelta = new Vector2(680f, 106f);
                    PlaceTopLeft(currentTurnBidderText != null ? currentTurnBidderText.rectTransform : null, 20f, 6f, 640f, 44f);
                    PlaceTopLeft(bidInfoPill, 80f, 52f, 520f, 44f);
                    break;

                case AuctionLayout.You:
                    bar.sizeDelta = new Vector2(900f, 186f);
                    PlaceTopLeft(currentTurnBidderText != null ? currentTurnBidderText.rectTransform : null, 22f, 6f, 330f, 44f);
                    PlaceTopLeft(bidInfoPill, 360f, 6f, 520f, 44f);
                    PlaceTopLeft(passButton != null ? passButton.transform as RectTransform : null, 462f, 52f, 280f, 72f);
                    break;

                default:
                    // Không đủ xu: chỉ còn nút Bỏ cuộc, dạt vào giữa, thanh thấp lại.
                    bar.sizeDelta = new Vector2(900f, 142f);
                    PlaceTopLeft(currentTurnBidderText != null ? currentTurnBidderText.rectTransform : null, 22f, 6f, 330f, 44f);
                    PlaceTopLeft(bidInfoPill, 360f, 6f, 520f, 44f);
                    PlaceTopLeft(passButton != null ? passButton.transform as RectTransform : null, 330f, 8f, 240f, 72f);
                    break;
            }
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
            // Slider của Unity chỉ có một cận dưới là minValue — mà minValue = 0 để thanh vẽ được
            // cả túi tiền. Nên tự chặn ở đây: kéo xuống dưới mức tối thiểu là núm dội lại.
            var auction = AuctionManager.Instance;
            if (bidSlider != null && auction != null && auction.IsAuctionActive && value < auction.MinNextBid)
                bidSlider.SetValueWithoutNotify(auction.MinNextBid);

            UpdateBidSliderFill();
            RefreshBidLabels();
        }

        /// <summary>Tỉ lệ (0..1) trên thanh tại giá hiện tại — mép phải đoạn xám, mép trái đoạn cam.</summary>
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
            var auction = AuctionManager.Instance;
            int min = auction.MinNextBid;
            if (bidSlider == null) return min;

            int coins = (auction.CurrentBidder != null) ? auction.CurrentBidder.Coins : min;
            return Mathf.Clamp(Mathf.RoundToInt(bidSlider.value), min, Mathf.Max(min, coins));
        }

        private void RefreshBidLabels()
        {
            var auction = AuctionManager.Instance;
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

        private void HideAuctionPanel()
        {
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
        public void ShowAnnouncement(string message)
        {
            if (string.IsNullOrEmpty(message)) return;

            // Bảng tin trên đầu chỉ giữ vài dòng rồi cho rụng; ô thoại bên phải giữ tất.
            ChatLogView.Log(message);

            announceLines.Add(new AnnounceLine { text = message, born = Time.time });
            while (announceLines.Count > Mathf.Max(1, announcementPills.Count)) announceLines.RemoveAt(0);

            announceLayoutDirty = true;
            announceDirty = true;
            RenderAnnouncements();
        }

        private void Update()
        {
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
            for (int i = announceLines.Count - 1; i >= 0; i--)
            {
                if (now - announceLines[i].born >= announceLifetime) { announceLines.RemoveAt(i); announceLayoutDirty = true; }
            }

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
                    Vector2 pref = txt.GetPreferredValues(txt.text, announceMaxTextWidth, 0f);
                    float w = Mathf.Min(pref.x, announceMaxTextWidth) + PillPadX * 2f;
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
            var bidder = AuctionManager.Instance.CurrentBidder;
            if (bidder != null && !bidder.isAI)
            {
                int amount = SelectedBid();
                // Màn hướng dẫn: đặt sai mức giá thì bị chặn lại và nhắc làm lại bước đó.
                if (!Tutorial.TutorialManager.AllowHumanBid(amount)) return;
                AuctionManager.Instance.PlaceBid(bidder, amount);
            }
        }

        private void OnUserClickPass()
        {
            var bidder = AuctionManager.Instance.CurrentBidder;
            if (bidder != null && !bidder.isAI)
            {
                if (!Tutorial.TutorialManager.AllowHumanPass()) return;
                AuctionManager.Instance.Pass(bidder);
            }
        }

        private string GetCardTypeDisplayName(CardType type)
        {
            switch (type)
            {
                case CardType.Artifact: return "THE BAO VAT";
                case CardType.Opportunity: return "THE CO HOI";
                case CardType.Mystery: return "THẺ HUYỀN BÍ";
                case CardType.Minigame: return "THE MINIGAME";
                default: return "THE BAI";
            }
        }
    }
}
