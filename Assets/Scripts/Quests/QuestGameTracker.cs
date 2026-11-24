using Coinpybara.Auction;
using Coinpybara.Cards;
using Coinpybara.Core;
using Coinpybara.Dice;
using Coinpybara.Enums;
using Coinpybara.Minigames;
using Coinpybara.Player;
using Coinpybara.Tutorial;

namespace Coinpybara.Quests
{
    /// <summary>
    /// Nghe sự kiện của các manager trong ván và báo QuestEvents (HANDOFF Nhiệm vụ mục 5):
    /// chỉ người chơi (ghế 0, playerId 0), chỉ chế độ Thường (không có màn Hướng dẫn đang chạy).
    /// GameManager.Start gọi <see cref="Attach"/> một lần mỗi ván, trước khi tạo người chơi.
    /// Manager chết cùng scene nên không cần gỡ đăng ký.
    /// </summary>
    public static class QuestGameTracker
    {
        private const int HumanSeat = 0;

        private static bool Counting => !TutorialManager.IsActive;

        private static bool IsHuman(PlayerController p) => p != null && p.playerId == HumanSeat;

        /// <summary>Ghế 0 đã từng vào tù trong ván này chưa (Thành tựu bí mật "Ra Tù Làm Vua").</summary>
        private static bool humanWasJailed;

        public static void Attach()
        {
            humanWasJailed = false;
            if (TurnManager.Instance != null)
            {
                TurnManager.Instance.OnPlayersSetup += players =>
                {
                    foreach (var p in players)
                        if (IsHuman(p))
                        {
                            p.OnRelicChanged += (relic, acquired) =>   // tung trúng, Máy gắp, Cướp kho bạc
                            {
                                if (acquired && Counting) QuestEvents.Report(QuestStat.RelicGained);
                            };
                            // Thành tựu "Đại Gia Phố Hồ": báo số xu đang giữ, AchievementService giữ số lớn nhất.
                            p.OnCoinsChanged += coins =>
                            {
                                if (Counting) QuestEvents.Report(QuestStat.CoinsHeldMax, coins);
                            };
                            p.OnPlayerStatusChanged += who =>
                            {
                                if (who != null && who.IsInJail) humanWasJailed = true;
                            };
                        }
                };
                TurnManager.Instance.OnGameWon += winner =>
                {
                    if (!Counting) return;
                    QuestEvents.Report(QuestStat.NormalGamePlayed);   // kể cả thua
                    if (!IsHuman(winner)) return;
                    QuestEvents.Report(QuestStat.NormalGameWon);
                    if (humanWasJailed) QuestEvents.Report(QuestStat.JailWinner);
                };
            }

            if (AuctionManager.Instance != null)
                AuctionManager.Instance.OnAuctionEnded += (winner, card, price) =>
                {
                    if (!Counting || !IsHuman(winner)) return;
                    QuestEvents.Report(QuestStat.AuctionWon);
                    if (card != null && card.cardType == CardType.Mystery) QuestEvents.Report(QuestStat.MysteryBought);
                };

            if (DiceManager.Instance != null)
                DiceManager.Instance.OnDiceRollStarted += (player, value) =>   // mỗi lần tung tìm bảo vật
                {
                    if (Counting && IsHuman(player)) QuestEvents.Report(QuestStat.RelicDiceRolled);
                };

            if (MinigameManager.Instance != null)
                MinigameManager.Instance.OnMinigameStarted += (type, cardName) =>
                {
                    if (!Counting || TurnManager.Instance == null) return;
                    // Người đang ở tù đứng ngoài minigame (MinigameManager) → không tính.
                    foreach (var p in TurnManager.Instance.Players)
                        if (IsHuman(p) && !p.IsInJail) { QuestEvents.Report(QuestStat.MinigamePlayed); break; }
                };
        }
    }
}
