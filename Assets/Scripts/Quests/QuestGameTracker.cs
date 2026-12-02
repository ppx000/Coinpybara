using Coinpybara.Core;
using Coinpybara.Enums;
using Coinpybara.Player;
using Coinpybara.Rules;
using Coinpybara.Tutorial;

namespace Coinpybara.Quests
{
    /// <summary>
    /// Nghe dòng sự kiện của ván (MatchFeed) và báo QuestEvents (HANDOFF Nhiệm vụ mục 5):
    /// chỉ người chơi (ghế 0, playerId 0), chỉ chế độ Thường (không có màn Hướng dẫn đang chạy).
    /// GameManager.Start gọi <see cref="Attach"/> một lần mỗi ván, trước khi tạo người chơi.
    /// MatchFeed tự xoá người nghe khi rời scene ván đấu.
    /// </summary>
    public static class QuestGameTracker
    {
        private const int HumanSeat = 0;

        private static bool Counting => !TutorialManager.IsActive;

        private static bool IsHuman(PlayerController p) => p != null && p.playerId == HumanSeat;

        /// <summary>Ghế 0 đã từng vào tù trong ván này chưa (Thành tựu bí mật "Ra Tù Làm Vua").</summary>
        private static bool humanWasJailed;

        /// <summary>
        /// Dựng lại bàn / vào lại ván: ảnh chụp máy chủ báo ghế mình đã từng vào tù (everJailed — rà lỗi 02/12 #47). Gọi SAU
        /// <see cref="Attach"/> (Attach xoá cờ cho ván mới).
        /// </summary>
        public static void MarkHumanJailed() => humanWasJailed = true;

        public static void Attach()
        {
            humanWasJailed = false;
            MatchFeed.OnEvent -= Handle;
            MatchFeed.OnEvent += Handle;
        }

        private static void Handle(MatchEvent e)
        {
            switch (e)
            {
                case PlayersReady r:
                    foreach (var p in r.players)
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
                    break;

                case GameWon w:
                {
                    if (!Counting) return;
                    QuestEvents.Report(QuestStat.NormalGamePlayed);   // kể cả thua
                    var winner = MatchFeed.Player(w.player);
                    // Phong độ 5 ván gần đây (pop-up Hồ sơ): hạng của ghế 0 theo đúng thứ tự bục thắng.
                    var order = Coinpybara.UI.VictoryPodiumView.Rank(winner, GameManager.Instance.Players);
                    int rank = order.FindIndex(IsHuman) + 1;
                    if (rank > 0) PlayerProfile.RecordRecentRank(rank);
                    if (!IsHuman(winner)) return;
                    QuestEvents.Report(QuestStat.NormalGameWon);
                    if (humanWasJailed) QuestEvents.Report(QuestStat.JailWinner);
                    break;
                }

                case AuctionWon a:
                {
                    if (!Counting || a.player != HumanSeat) return;
                    QuestEvents.Report(QuestStat.AuctionWon);
                    var card = CardCatalog.Get(a.cardId);
                    if (card != null && card.type == CardType.Mystery) QuestEvents.Report(QuestStat.MysteryBought);
                    break;
                }

                case DiceRolled d:   // mỗi lần tung tìm bảo vật
                    if (Counting && d.purpose == RollPurpose.Relic && d.player == HumanSeat) QuestEvents.Report(QuestStat.RelicDiceRolled);
                    break;

                case MinigameStarted _:
                {
                    if (!Counting) return;
                    // Người đang ở tù đứng ngoài minigame → không tính.
                    var me = MatchFeed.Player(HumanSeat);
                    if (me != null && !me.IsInJail) QuestEvents.Report(QuestStat.MinigamePlayed);
                    break;
                }
            }
        }
    }
}
