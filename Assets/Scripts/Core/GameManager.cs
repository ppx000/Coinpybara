using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Coinpybara.Cards;
using Coinpybara.Player;
using Coinpybara.Enums;
using Coinpybara.Auction;
using Coinpybara.Dice;
using Coinpybara.Minigames;
using Coinpybara.Tutorial;

namespace Coinpybara.Core
{
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [Header("Game Configuration")]
        [Range(2, 4)]
        [SerializeField] private int playerCount = 4;
        [SerializeField] private bool autoStartGame = true;
        [SerializeField] private bool autoPlayBots = true;

        [Header("Nhip do van dau")]
        [Tooltip("Cho bao lau sau khi bat dau luot moi rut bai")]
        [SerializeField] private float drawDelay = 0.8f;

        [Tooltip("Cho bao lau sau khi lat bai roi moi mo dau gia — de nguoi choi kip doc the")]
        [SerializeField] private float revealDelay = 2.2f;

        [Tooltip("Bot suy nghi it nhat bao nhieu giay truoc khi dat gia")]
        [SerializeField] private float botThinkMin = 3f;

        [Tooltip("Bot suy nghi nhieu nhat bao nhieu giay — moi luot bot random trong khoang nay")]
        [SerializeField] private float botThinkMax = 5f;

        [Tooltip("Cho hoat anh (xuc xac, phong to the) toi da bao nhieu giay roi di tiep du sao — chong treo van")]
        [SerializeField] private float maxPresentationWait = 20f;

        [Header("Runtime State")]
        [SerializeField] private GamePhase currentPhase = GamePhase.Setup;
        [SerializeField] private CardData currentDrawnCard;

        public GamePhase CurrentPhase => currentPhase;
        public CardData CurrentDrawnCard => currentDrawnCard;

        /// <summary>Cho phép sub-system báo lại pha hiện tại (vd: CardResolver khi đang chờ người chơi chọn mục tiêu).</summary>
        public void SetPhase(GamePhase phase)
        {
            currentPhase = phase;
        }

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
            }
            else
            {
                Destroy(gameObject);
            }
        }

        private void Start()
        {
            // Subscribe to sub-manager events
            TurnManager.Instance.OnTurnStarted += HandleTurnStarted;
            TurnManager.Instance.OnGameWon += HandleGameWon;

            AuctionManager.Instance.OnAuctionEnded += HandleAuctionEnded;
            AuctionManager.Instance.OnAuctionCancelled += HandleAuctionCancelled;
            AuctionManager.Instance.OnNextBidderTurn += HandleNextBidderTurn;

            // Bộ đếm nhiệm vụ (ghế 0, chế độ Thường) — đăng ký trước khi tạo người chơi.
            Coinpybara.Quests.QuestGameTracker.Attach();
            // Rung nhẹ cho ghế 0 (tung xúc xắc, thắng đấu giá, tới lượt) — HANDOFF Cài đặt mục 5.1.
            Coinpybara.Settings.Haptics.AttachToMatch();
            // Nhạc ván + âm rút thẻ, tới lượt, đọc số xúc xắc / đồng xu — HANDOFF Âm thanh đợt 1.
            Coinpybara.Audio.MatchAudio.Attach();

            // Có màn hướng dẫn đang chờ (chọn từ danh sách, Thử lại, Màn tiếp) thì vào màn đó thay vì ván thường.
            if (TutorialManager.Instance != null && TutorialManager.Instance.TryBeginPendingLevel()) return;

            if (autoStartGame)
            {
                StartNewMatch(playerCount);
            }
        }

        private void OnDestroy()
        {
            if (TurnManager.Instance != null)
            {
                TurnManager.Instance.OnTurnStarted -= HandleTurnStarted;
                TurnManager.Instance.OnGameWon -= HandleGameWon;
            }

            if (AuctionManager.Instance != null)
            {
                AuctionManager.Instance.OnAuctionEnded -= HandleAuctionEnded;
                AuctionManager.Instance.OnAuctionCancelled -= HandleAuctionCancelled;
                AuctionManager.Instance.OnNextBidderTurn -= HandleNextBidderTurn;
            }
        }

        public void StartNewMatch(int numPlayers)
        {
            var seats = new List<int>();
            for (int i = 0; i < numPlayers; i++) seats.Add(i);
            StartNewMatch(seats, 0, null, null);
        }

        /// <summary>
        /// Mở ván với ghế ngồi, xu khởi đầu và bộ bài tuỳ chọn — dành cho màn hướng dẫn.
        /// seatIds: id ghế của từng người (ghế 0 là người chơi thật). Ván 1 bot thì bot ngồi
        /// ghế 2 (phía trên), nên id người chơi không còn liền nhau 0..n-1.
        /// scriptedDeck = null → bộ 88 lá có xáo như thường.
        /// beforeStart: chạy sau khi tạo người chơi, trước khi các view gắn vào và vòng 1 bắt đầu.
        /// </summary>
        public void StartNewMatch(List<int> seatIds, int startCoins, List<CardData> scriptedDeck,
                                  System.Action<List<PlayerController>> beforeStart)
        {
            currentPhase = GamePhase.Setup;
            PresentationGate.Reset();   // phong truong hop van truoc co chot bi ket
            ThrowSync.Reset();          // ... hoac con dem xuc xac / dong xu chua nam phang
            TurnSpotlight.Reset();      // ... hoac con ket den chieu o ai do

            // 1. Create or initialize players
            var players = new List<PlayerController>();

            foreach (int i in seatIds)
            {
                var playerObj = new GameObject($"Player_{i + 1}_{GetCapyName(i)}");
                playerObj.transform.SetParent(transform);
                var pc = playerObj.AddComponent<PlayerController>();
                // Player 0 is Human (unless bots enabled for all), Player 1..N can be Bots or Hotseat
                pc.Initialize(i, GetCapyName(i), PlayerPalette.Get(i), ai: (i > 0), initialCoins: startCoins);
                players.Add(pc);
            }

            beforeStart?.Invoke(players);

            // 2. Initialize Deck
            if (scriptedDeck != null) DeckManager.Instance.InitializeScriptedDeck(scriptedDeck);
            else DeckManager.Instance.InitializeDeck();

            // 3. Initialize TurnManager and Start
            TurnManager.Instance.SetupPlayers(players);
            TurnManager.Instance.StartGame();
        }

        private void HandleTurnStarted(PlayerController activePlayer)
        {
            currentPhase = GamePhase.TurnStart;
            StartCoroutine(TurnExecutionRoutine(activePlayer));
        }

        private IEnumerator TurnExecutionRoutine(PlayerController activePlayer)
        {
            yield return new WaitForSeconds(drawDelay);
            if (TutorialManager.IsActive) yield return TutorialManager.WaitIfHeld();

            // 1. Active player draws a card
            currentPhase = GamePhase.CardDrawn;
            currentDrawnCard = DeckManager.Instance.DrawCard();

            if (currentDrawnCard == null)
            {
                Debug.LogError("[GameManager] Could not draw card!");
                TurnManager.Instance.NextTurn();
                yield break;
            }

            Debug.Log($"[GameManager] {activePlayer.playerName} drew: {currentDrawnCard.cardName} [{currentDrawnCard.cardType}]");

            yield return new WaitForSeconds(revealDelay);
            if (TutorialManager.IsActive) yield return TutorialManager.WaitIfHeld();

            // 2. Route based on Card Type
            if (currentDrawnCard.cardType == CardType.Minigame)
            {
                // Minigame: No auction, immediately triggers for all players!
                currentPhase = GamePhase.MinigameRunning;
                MinigameManager.Instance.ExecuteMinigame(currentDrawnCard, TurnManager.Instance.Players, () =>
                {
                    DeckManager.Instance.Discard(currentDrawnCard);
                    currentDrawnCard = null;
                    CheckVictoryOrNextTurn();
                });
            }
            else
            {
                // Artifact, Opportunity, Mystery: English Auction!
                currentPhase = GamePhase.Auction;
                AuctionManager.Instance.StartAuction(currentDrawnCard, TurnManager.Instance.Players, activePlayer);
            }
        }

        private void HandleNextBidderTurn(PlayerController bidder)
        {
            if (bidder == null || currentPhase != GamePhase.Auction) return;

            if (bidder.isAI && autoPlayBots)
            {
                StartCoroutine(AIBidRoutine(bidder));
            }
        }

        private IEnumerator AIBidRoutine(PlayerController bot)
        {
            // Bot nghĩ lâu bằng người thật — để người chơi cũng có thời gian cân nhắc,
            // và để ván đấu có nhịp thở thay vì bot bắn quyết định tức thì.
            yield return new WaitForSeconds(UnityEngine.Random.Range(botThinkMin, botThinkMax));
            if (TutorialManager.IsActive) yield return TutorialManager.WaitIfHeld();

            int minBid = AuctionManager.Instance.MinNextBid;

            // Màn hướng dẫn có dắt tay: bot làm theo kịch bản của lá này, không đoán mò.
            if (TutorialManager.TryGetScriptedBotBid(bot, currentDrawnCard, minBid, out int scriptedBid))
            {
                if (scriptedBid > 0) AuctionManager.Instance.PlaceBid(bot, scriptedBid);
                else AuctionManager.Instance.Pass(bot);
                yield break;
            }

            bool shouldBid = false;

            // AI Decision logic:
            if (bot.Coins >= minBid)
            {
                // AI bids if it has enough money and price is reasonable
                int maxBotWillingToPay = Mathf.Max(bot.Coins / 2 + 1, minBid);
                if (currentDrawnCard.cardType == CardType.Artifact)
                {
                    // Prioritize artifact if missing relics
                    maxBotWillingToPay = bot.Coins;
                }

                if (minBid <= maxBotWillingToPay && UnityEngine.Random.value < 0.75f)
                {
                    shouldBid = true;
                }
            }

            if (shouldBid)
            {
                AuctionManager.Instance.PlaceBid(bot, minBid);
            }
            else
            {
                AuctionManager.Instance.Pass(bot);
            }
        }

        private void HandleAuctionEnded(PlayerController winner, CardData card, int finalPrice)
        {
            currentPhase = GamePhase.CardResolution;
            StartCoroutine(ResolveWhenPresentationDone(winner, card, finalPrice));
        }

        /// <summary>
        /// Đợi thẻ lật xong và phóng to xem xong rồi mới cho hiệu ứng nổ ra.
        ///
        /// Quan trọng nhất với THẺ HUYỀN BÍ: nó úp mặt suốt phiên đấu giá, chỉ lật lên khi có
        /// người thắng. Nếu giải hiệu ứng ngay lúc đó thì với thẻ tức thì (vd Mưa tiền) thẻ bị
        /// bỏ đi trước cả khi lật xong — người chơi trả tiền mù rồi không bao giờ biết mình
        /// vừa mua phải cái gì. Mất hẳn khoảnh khắc đáng giá nhất của cơ chế đấu giá mù.
        /// </summary>
        private IEnumerator ResolveWhenPresentationDone(PlayerController winner, CardData card, int finalPrice)
        {
            yield return WaitForPresentation();

            // Thẻ bay về tay người mua TRƯỚC, hiệu ứng nổ SAU. Làm ngược lại thì xúc xắc lăn
            // trong lúc lá bài vẫn nằm chình ình giữa sân, chẳng ai hiểu thẻ về tay ai.
            //
            // Chỉ cho bay phần HÌNH thôi; thẻ vào chồng bỏ ở cuối như cũ, vì Chợ đen còn bốc
            // thêm bài giữa chừng — bỏ sớm là có ngày bốc trúng lại chính lá đang giải.
            if (Card3DView.Instance != null) Card3DView.Instance.FlyAway();
            yield return WaitForPresentation();

            CardResolver.Instance.ResolveCard(winner, card, finalPrice, () =>
            {
                DeckManager.Instance.Discard(card);
                currentDrawnCard = null;
                CheckVictoryOrNextTurn();
            });
        }

        /// <summary>Chờ mọi hoạt ảnh "phải xem cho xong" nhả chốt, kèm giới hạn chống treo.</summary>
        private IEnumerator WaitForPresentation()
        {
            // Chờ một frame để view kịp giữ chốt — event và lời gọi này có thể cùng một frame.
            yield return null;

            float guard = 0f;
            while (PresentationGate.IsBusy && guard < maxPresentationWait)
            {
                guard += Time.deltaTime;
                yield return null;
            }

            if (guard >= maxPresentationWait)
            {
                Debug.LogWarning("[GameManager] Cho hoat anh qua lau — di tiep de khong treo van dau.");
                PresentationGate.Reset();
            }
        }

        private void HandleAuctionCancelled(CardData card)
        {
            DeckManager.Instance.Discard(card);
            currentDrawnCard = null;
            CheckVictoryOrNextTurn();
        }

        private void CheckVictoryOrNextTurn()
        {
            currentPhase = GamePhase.TurnEnd;
            StartCoroutine(NextTurnWhenPresentationDone());
        }

        /// <summary>
        /// Đợi mọi hoạt ảnh đang trình diễn (xúc xắc lăn, thẻ phóng to…) xem xong rồi mới
        /// sang lượt. Không có bước này thì thẻ mới được rút ra trong lúc xúc xắc còn lăn.
        /// </summary>
        private IEnumerator NextTurnWhenPresentationDone()
        {
            yield return WaitForPresentation();
            if (TutorialManager.IsActive) yield return TutorialManager.WaitIfHeld();

            // Chồng bài kịch bản của màn hướng dẫn đã hết: không xáo lại chồng bỏ như ván thường,
            // màn tự kết thúc. Ván thường luôn trả false ở đây.
            if (TutorialManager.TryHandleDeckExhausted()) yield break;

            TurnManager.Instance.NextTurn();
        }

        private void HandleGameWon(PlayerController winner)
        {
            currentPhase = GamePhase.GameOver;
            Debug.Log($"<color=green>*** GAME OVER! THE SUPREME COINPYBARA IS {winner.playerName.ToUpper()}! ***</color>");
        }

        private string GetCapyName(int index)
        {
            string[] names = new string[] { "Capy Cam", "Capy Xù", "Capy Quý Phái", "Capy Đại Gia" };
            return (index >= 0 && index < names.Length) ? names[index] : $"Capybara #{index + 1}";
        }
    }
}
