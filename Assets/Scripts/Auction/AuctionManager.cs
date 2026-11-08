using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Coinpybara.Cards;
using Coinpybara.Player;
using Coinpybara.Enums;

namespace Coinpybara.Auction
{
    public class AuctionManager : MonoBehaviour
    {
        public static AuctionManager Instance { get; private set; }

        [Header("Auction State")]
        [SerializeField] private CardData currentCard;
        [SerializeField] private int currentBid = 0;
        [SerializeField] private PlayerController highestBidder;
        [SerializeField] private PlayerController currentBidder;
        [SerializeField] private List<PlayerController> activeBidders = new List<PlayerController>();
        [SerializeField] private int bidderIndex = 0;
        [SerializeField] private bool hasAnyBidBeenPlaced = false;

        public CardData CurrentCard => currentCard;
        public int CurrentBid => currentBid;
        public PlayerController HighestBidder => highestBidder;
        public PlayerController CurrentBidder => currentBidder;
        public bool IsAuctionActive => currentCard != null;
        public int MinNextBid => hasAnyBidBeenPlaced ? (currentBid + 1) : currentBid;

        public event Action<CardData, int, PlayerController> OnAuctionStarted; // card, startingPrice, firstBidder
        public event Action<PlayerController, int> OnBidPlaced; // bidder, newBidAmount
        public event Action<PlayerController> OnPlayerPassed; // player
        public event Action<PlayerController> OnNextBidderTurn; // next bidder
        public event Action<PlayerController, CardData, int> OnAuctionEnded; // winner, card, finalPrice
        public event Action<CardData> OnAuctionCancelled; // card (all passed, no bids)

        [Header("Dong ho dem nguoc moi luot dat gia")]
        [Tooltip("So giay toi da cho moi luot dat gia cua NGUOI CHOI THAT. Het gio ma khong bam gi thi tu dong Bo cuoc. 0 = tat, cho vo han.")]
        [SerializeField] private float bidTimeoutSeconds = 18f;

        /// <summary>(nguoi dang toi luot, so giay con lai). Ban moi frame khi dong ho chay.</summary>
        public event Action<PlayerController, float> OnBidTimerTick;

        /// <summary>Dong ho dung lai (het luot, het phien dau gia, hoac bot het gio).</summary>
        public event Action OnBidTimerStopped;

        private float bidTimeRemaining;
        private bool bidTimerRunning;

        public bool IsBidTimerRunning => bidTimerRunning;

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

        private void Update()
        {
            if (!bidTimerRunning) return;

            // Màn hướng dẫn có dắt tay: đồng hồ hiện để giới thiệu nhưng đứng yên — người chơi
            // đang đọc lời thoại thì không được tự động bị tính là bỏ cuộc.
            if (Tutorial.TutorialManager.BidTimerFrozen) return;

            bidTimeRemaining -= Time.deltaTime;
            OnBidTimerTick?.Invoke(currentBidder, Mathf.Max(0f, bidTimeRemaining));

            if (bidTimeRemaining <= 0f)
            {
                var timedOut = currentBidder;
                StopBidTimer();
                // Bot không bị tự Bỏ cuộc: đồng hồ của bot chỉ để hiện viền, bot vẫn tự quyết theo nhịp của GameManager.
                if (timedOut != null && timedOut.isAI) return;
                Debug.Log($"[Auction] {timedOut?.playerName} het gio suy nghi -> tu dong BO CUOC.");
                lastPassWasTimeout = true;
                Pass(timedOut);
            }
        }

        /// <summary>
        /// Bật đồng hồ cho lượt hiện tại — cả người thật lẫn bot, để bảng góc nào cũng có viền đếm giờ.
        /// Bot quyết xong (PlaceBid/Pass) là sang lượt khác nên viền tắt theo; hết giờ thì chỉ người thật bị Bỏ cuộc hộ.
        /// </summary>
        private void RestartBidTimer()
        {
            if (bidTimeoutSeconds <= 0f || currentBidder == null
                ||Tutorial.TutorialManager.BidTimerDisabled)
            {
                StopBidTimer();
                return;
            }

            bidTimeRemaining = bidTimeoutSeconds;
            bidTimerRunning = true;
            OnBidTimerTick?.Invoke(currentBidder, bidTimeRemaining);
        }

        private void StopBidTimer()
        {
            if (!bidTimerRunning) return;
            bidTimerRunning = false;
            OnBidTimerStopped?.Invoke();
        }

        public void StartAuction(CardData card, List<PlayerController> allPlayers, PlayerController startingPlayer)
        {
            if (card == null || allPlayers == null || allPlayers.Count == 0) return;

            currentCard = card;
            highestBidder = null;
            hasAnyBidBeenPlaced = false;

            // Starting bid
            if (card.cardType == CardType.Mystery)
            {
                currentBid = 1;
            }
            else
            {
                currentBid = Mathf.Max(1, card.basePrice);
            }

            // Arrange bidders clockwise starting from the active player
            activeBidders.Clear();
            int startIndex = allPlayers.IndexOf(startingPlayer);
            if (startIndex < 0) startIndex = 0;

            for (int i = 0; i < allPlayers.Count; i++)
            {
                int idx = (startIndex + i) % allPlayers.Count;
                var p = allPlayers[idx];
                // Only include players not in jail
                if (!p.IsInJail)
                {
                    activeBidders.Add(p);
                }
            }

            bidderIndex = 0;
            currentBidder = activeBidders.Count > 0 ? activeBidders[0] : null;

            Debug.Log($"<color=orange>[Auction] AUCTION STARTED for card: {card.cardName} | Base Bid: {currentBid} coins | First Bidder: {currentBidder?.playerName}</color>");
            OnAuctionStarted?.Invoke(card, currentBid, currentBidder);

            if (currentBidder != null)
            {
                RestartBidTimer();
                OnNextBidderTurn?.Invoke(currentBidder);
            }
            else
            {
                // No active bidders available
                CancelAuction();
            }
        }

        public bool PlaceBid(PlayerController player, int bidAmount)
        {
            if (!IsAuctionActive || player != currentBidder)
            {
                Debug.LogWarning($"[Auction] Not {player?.playerName}'s turn to bid!");
                return false;
            }

            int minRequired = MinNextBid;
            if (bidAmount < minRequired)
            {
                Debug.LogWarning($"[Auction] Bid amount {bidAmount} is below min required {minRequired}!");
                return false;
            }

            if (player.Coins < bidAmount)
            {
                Debug.LogWarning($"[Auction] {player.playerName} does not have enough coins ({player.Coins} < {bidAmount})!");
                return false;
            }

            currentBid = bidAmount;
            highestBidder = player;
            hasAnyBidBeenPlaced = true;

            Debug.Log($"[Auction] <b>{player.playerName}</b> BID <b>{bidAmount} xu</b>!");
            OnBidPlaced?.Invoke(player, bidAmount);

            // Check if all other players cannot outbid or if only 1 bidder left
            AdvanceToNextBidder();
            return true;
        }

        /// <summary>
        /// Lượt bỏ cuộc vừa rồi là do HẾT GIỜ chứ không phải người chơi tự bấm. Đọc ngay trong
        /// handler của <c>OnPlayerPassed</c> — bỏ cuộc chủ động và bị hết giờ là hai chuyện khác
        /// nhau, thông báo gộp chung thì người chơi không biết mình vừa bị tính là bỏ lượt.
        /// </summary>
        public bool LastPassWasTimeout { get; private set; }
        private bool lastPassWasTimeout;

        public void Pass(PlayerController player)
        {
            if (!IsAuctionActive || player != currentBidder) return;

            LastPassWasTimeout = lastPassWasTimeout;
            lastPassWasTimeout = false;

            Debug.Log($"[Auction] {player.playerName} PASSED.");
            OnPlayerPassed?.Invoke(player);

            activeBidders.Remove(player);

            // Check if auction is resolved
            if (hasAnyBidBeenPlaced && activeBidders.Count <= 1)
            {
                // Winner is highestBidder!
                ResolveAuctionWinner();
                return;
            }

            if (!hasAnyBidBeenPlaced && activeBidders.Count == 0)
            {
                // Everyone passed without a single bid
                CancelAuction();
                return;
            }

            if (activeBidders.Count == 0)
            {
                if (highestBidder != null)
                {
                    ResolveAuctionWinner();
                }
                else
                {
                    CancelAuction();
                }
                return;
            }

            // Adjust index if needed
            if (bidderIndex >= activeBidders.Count)
            {
                bidderIndex = 0;
            }

            currentBidder = activeBidders[bidderIndex];
            RestartBidTimer();
            OnNextBidderTurn?.Invoke(currentBidder);
        }

        private void AdvanceToNextBidder()
        {
            if (activeBidders.Count <= 1 && highestBidder != null)
            {
                ResolveAuctionWinner();
                return;
            }

            bidderIndex = (bidderIndex + 1) % activeBidders.Count;
            currentBidder = activeBidders[bidderIndex];

            // If it cycled back to highest bidder and everyone else passed, highest bidder wins
            if (currentBidder == highestBidder && activeBidders.Count == 1)
            {
                ResolveAuctionWinner();
                return;
            }

            RestartBidTimer();
            OnNextBidderTurn?.Invoke(currentBidder);
        }

        private void ResolveAuctionWinner()
        {
            StopBidTimer();

            var winner = highestBidder;
            var card = currentCard;
            int price = currentBid;

            // Winner pays the coins into the bank
            winner.TrySpendCoins(price);
            Debug.Log($"<color=green>🏆 [Auction] {winner.playerName} WON {card.cardName} for {price} xu!</color>");

            currentCard = null;
            highestBidder = null;
            currentBidder = null;
            activeBidders.Clear();

            OnAuctionEnded?.Invoke(winner, card, price);
        }

        private void CancelAuction()
        {
            StopBidTimer();

            var card = currentCard;
            Debug.Log($"<color=grey>[Auction] All players passed. Card '{card?.cardName}' DISCARDED.</color>");

            currentCard = null;
            highestBidder = null;
            currentBidder = null;
            activeBidders.Clear();

            OnAuctionCancelled?.Invoke(card);
        }
    }
}
