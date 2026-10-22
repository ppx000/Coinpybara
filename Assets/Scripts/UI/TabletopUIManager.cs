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
        [SerializeField] private TextMeshProUGUI eventAnnouncementText;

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

        [Tooltip("Chu canh thanh keo, hien so xu dat THEM so voi gia hien tai (vd. +2 xu).")]
        [SerializeField] private TextMeshProUGUI bidSliderValueText;

        [Header("Player Display Slots (Up to 4 players)")]
        [SerializeField] private List<PlayerSlotUI> playerSlots = new List<PlayerSlotUI>();

        [Header("Victory Screen")]
        [SerializeField] private GameObject victoryPanel;
        [SerializeField] private TextMeshProUGUI winnerText;
        [SerializeField] private Button restartButton;

        [Header("Bang tin su kien")]
        [Tooltip("Hien toi da may dong gan nhat cung luc. Dong moi nhat nam duoi cung.")]
        [SerializeField] private int announceMaxLines = 3;

        [Tooltip("Moi dong song bao lau roi tu bien mat")]
        [SerializeField] private float announceLifetime = 5f;

        [Tooltip("Mo dan trong bao nhieu giay cuoi doi")]
        [SerializeField] private float announceFadeSeconds = 1.2f;

        [Tooltip("Do mo cua cac dong CU hon dong moi nhat (0..1)")]
        [Range(0.2f, 1f)][SerializeField] private float announceOlderAlpha = 0.55f;

        // Chỉ đọc — cho màn hướng dẫn biết phải khoanh sáng chỗ nào.
        public GameObject AuctionPanel => auctionPanel;
        public GameObject BidControls => bidControls;
        public Slider BidSlider => bidSlider;
        public Button BidButton => bidButton;
        public Button PassButton => passButton;
        public TextMeshProUGUI AnnouncementText => eventAnnouncementText;

        /// <summary>Bảng góc đang gắn với người chơi này, hoặc null.</summary>
        public PlayerSlotUI GetSlotFor(int playerId)
            => playerSlots.Find(s => s != null && s.gameObject.activeInHierarchy && s.BoundPlayerId == playerId);

        private void Awake()
        {
            if (Instance == null) Instance = this;
            else Destroy(gameObject);
        }

        private void Start()
        {
            SetupListeners();
            SubscribeEvents();

            // Hide panels initially
            if (cardPanel != null) cardPanel.SetActive(false);
            if (auctionPanel != null) auctionPanel.SetActive(false);
            if (victoryPanel != null) victoryPanel.SetActive(false);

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

            if (restartButton != null)
            {
                restartButton.onClick.RemoveAllListeners();
                restartButton.onClick.AddListener(OnUserClickRestart);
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

                TurnManager.Instance.OnGameWon -= ShowVictoryScreen;
                TurnManager.Instance.OnGameWon += ShowVictoryScreen;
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

            if (currentBidText != null) currentBidText.text = $"Giá hiện tại: <color=#FFD700><b>{AuctionManager.Instance.CurrentBid} xu</b></color>";
            if (highestBidderText != null) highestBidderText.text = highest != null ? $"Trả cao nhất: {highest.playerName}" : "Chưa ai đặt giá";

            bool isHumanTurn = (currentBidder != null && !currentBidder.isAI);
            bool canAfford = (currentBidder != null && currentBidder.Coins >= minBid);

            if (currentTurnBidderText != null && currentBidder != null)
            {
                if (isHumanTurn)
                {
                    currentTurnBidderText.text = $"<color=#FFD700><b>>>> ĐẾN LƯỢT BẠN ({currentBidder.playerName}) <<<</b></color>";
                }
                else
                {
                    currentTurnBidderText.text = $"Đang chờ: <color=#{ColorUtility.ToHtmlStringRGB(currentBidder.playerColor)}>{currentBidder.playerName} đang suy nghĩ...</color>";
                }
            }

            if (passButtonText != null)
            {
                passButtonText.text = "Bỏ cuộc";
            }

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

                if (bidSliderLockedZone != null)
                {
                    // Khoá mọi mức DƯỚI mức tối thiểu: có người đặt rồi thì tới đúng giá hiện tại,
                    // chưa ai đặt thì tới ngay dưới giá sàn (lượt đầu được đặt đúng giá sàn).
                    float lockedTo = Mathf.Clamp01((minBid - 1) / (float)coins);
                    bidSliderLockedZone.anchorMin = new Vector2(0f, 0f);
                    bidSliderLockedZone.anchorMax = new Vector2(lockedTo, 1f);
                }
            }

            RefreshBidLabels();
        }

        private void OnBidSliderChanged(float value)
        {
            // Slider của Unity chỉ có một cận dưới là minValue — mà minValue = 0 để thanh vẽ được
            // cả túi tiền. Nên tự chặn ở đây: kéo xuống dưới mức tối thiểu là núm dội lại.
            var auction = AuctionManager.Instance;
            if (bidSlider != null && auction != null && auction.IsAuctionActive && value < auction.MinNextBid)
                bidSlider.SetValueWithoutNotify(auction.MinNextBid);

            RefreshBidLabels();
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

            // Bảng tin trên đầu chỉ giữ 3 dòng rồi cho rụng; ô thoại bên phải giữ tất.
            ChatLogView.Log(message);

            announceLines.Add(new AnnounceLine { text = message, born = Time.time });
            while (announceLines.Count > Mathf.Max(1, announceMaxLines)) announceLines.RemoveAt(0);

            announceDirty = true;
            RenderAnnouncements();
        }

        private void Update()
        {
            // Chỉ vẽ lại khi còn dòng sống — hết thì thôi, không đụng vào ô chữ mỗi frame.
            if (announceDirty) RenderAnnouncements();
        }

        private void RenderAnnouncements()
        {
            if (eventAnnouncementText == null) { announceDirty = false; return; }

            float now = Time.time;
            for (int i = announceLines.Count - 1; i >= 0; i--)
            {
                if (now - announceLines[i].born >= announceLifetime) announceLines.RemoveAt(i);
            }

            if (announceLines.Count == 0)
            {
                eventAnnouncementText.text = string.Empty;
                announceDirty = false;
                return;
            }

            var sb = new System.Text.StringBuilder();
            for (int i = 0; i < announceLines.Count; i++)
            {
                float age = now - announceLines[i].born;
                float left = announceLifetime - age;

                // Mờ dần ở cuối đời, và dòng cũ vốn đã mờ hơn dòng mới nhất.
                float fade = (announceFadeSeconds > 0f) ? Mathf.Clamp01(left / announceFadeSeconds) : 1f;
                bool newest = (i == announceLines.Count - 1);
                float a = fade * (newest ? 1f : announceOlderAlpha);

                if (i > 0) sb.Append('\n');
                sb.Append("<alpha=#").Append(Mathf.RoundToInt(a * 255f).ToString("X2")).Append('>');
                sb.Append(announceLines[i].text);
            }

            eventAnnouncementText.text = sb.ToString();
        }

        private void ShowVictoryScreen(PlayerController winner)
        {
            // Màn hướng dẫn có bảng kết quả riêng (Thử lại / Về danh sách).
            if (Tutorial.TutorialManager.IsActive) return;

            if (victoryPanel != null)
            {
                victoryPanel.SetActive(true);
                if (winnerText != null)
                {
                    winnerText.text = $"CHIẾN THẮNG!\n<color=#{ColorUtility.ToHtmlStringRGB(winner.playerColor)}>{winner.playerName}</color>\nĐã thu thập đủ 6 Bảo Vật!";
                }
            }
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

        private void OnUserClickRestart()
        {
            if (victoryPanel != null) victoryPanel.SetActive(false);
            GameManager.Instance.StartNewMatch(4);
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
