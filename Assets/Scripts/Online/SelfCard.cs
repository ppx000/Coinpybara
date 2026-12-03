using Coinpybara.Achievements;
using Coinpybara.Quests;
using Coinpybara.Shop;
using Coinpybara.Tutorial;

namespace Coinpybara.Online
{
    /// <summary>Hồ sơ của chính mình — đọc bản chụp state máy chủ (Nhiệm vụ, Thành tựu, đồ đang dùng, hạng gần đây).</summary>
    public static class SelfCard
    {
        public static PlayerCard Build(ShopCatalog shop, AchievementCatalog achievements)
        {
            var acc = Account.GameServices.Account;
            var card = new PlayerCard
            {
                self = true,
                name = acc.DisplayName,
                idText = acc.PlayerId,
                played = QuestService.Total(QuestStat.NormalGamePlayed),
                wins = QuestService.Total(QuestStat.NormalGameWon),
                relics = QuestService.Total(QuestStat.RelicGained),
                auctions = QuestService.Total(QuestStat.AuctionWon),
                streak = AchievementService.CurrentStreak,
            };
            card.recent.AddRange(PlayerProfile.RecentRanks);

            string ch = EquippedCharacter.CurrentId;
            card.characterId = string.IsNullOrEmpty(ch) ? ShopIds.CapyCa : ch;
            if (shop != null)
            {
                card.diceId = ShopService.EquippedId(shop, ShopCategory.Dice);
                card.backId = ShopService.EquippedId(shop, ShopCategory.CardBack);
            }

            if (achievements != null && achievements.areas != null)
                for (int i = 0; i < 3 && i < achievements.areas.Count; i++)
                {
                    card.areaDone[i] = AchievementService.Done(achievements.areas[i]);
                    card.areaTotal[i] = AchievementService.Count(achievements.areas[i]);
                }
            return card;
        }
    }
}
