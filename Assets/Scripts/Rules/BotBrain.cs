using Coinpybara.Enums;

namespace Coinpybara.Rules
{
    /// <summary>
    /// Bot quyết định thế nào — chép nguyên logic cũ (GameManager.AIBidRoutine, CardResolver.GetDefaultTarget,
    /// CardOfferPrompt.WantsToBuy). Quyết định của bot cũng chỉ là một lệnh gửi vào lõi như người thật.
    /// Bot dùng máy ngẫu nhiên RIÊNG (không đụng máy của lõi), nên đổi cách bot nghĩ không làm lệch xúc xắc / bộ bài.
    /// </summary>
    public static class BotBrain
    {
        /// <summary>Đủ xu và giá còn hợp lý thì đặt đúng mức tối thiểu (75%), không thì bỏ cuộc. Thẻ bảo vật: dám trả hết túi.</summary>
        public static Command Bid(MatchState s, Pending p, Rng rng)
        {
            var bot = s.Player(p.player);
            var card = CardCatalog.Get(p.cardId);
            int min = p.minBid;
            if (bot != null && card != null && bot.coins >= min)
            {
                int willing = bot.coins / 2 + 1;
                if (willing < min) willing = min;
                if (card.type == CardType.Artifact) willing = bot.coins;
                if (min <= willing && rng.Next(100) < 75) return Command.Bid(p.player, min);
            }
            return Command.Pass(p.player);
        }

        /// <summary>Nhắm người nhiều bảo vật nhất, hoà thì người nhiều xu nhất, vẫn hoà thì người đứng trước theo thứ tự lượt.</summary>
        public static int Target(MatchState s, int[] options)
        {
            PlayerState best = null;
            foreach (int id in options)
            {
                var p = s.Player(id);
                if (p == null) continue;
                if (best == null || p.RelicCount > best.RelicCount
                    || (p.RelicCount == best.RelicCount && p.coins > best.coins)) best = p;
            }
            return best != null ? best.id : (options.Length > 0 ? options[0] : -1);
        }

        public static int Relic(int[] options, Rng rng) => options[rng.Next(options.Length)];

        /// <summary>Chợ đen: thẻ bảo vật thì mua ngay; thẻ khác chỉ mua khi giá ≤ nửa túi + 1, và 70%.</summary>
        public static bool WantsToBuy(MatchState s, Pending p, Rng rng)
        {
            var buyer = s.Player(p.player);
            var card = CardCatalog.Get(p.cardId);
            if (buyer == null || card == null || buyer.coins < p.price) return false;
            if (card.type == CardType.Artifact) return true;
            int ceiling = buyer.coins / 2 + 1;
            return p.price <= ceiling && rng.Next(100) < 70;
        }

        /// <summary>Câu trả lời của bot cho bất kỳ chỗ chờ nào.</summary>
        public static Command Decide(MatchState s, Pending p, Rng rng)
        {
            switch (p.kind)
            {
                case PendingKind.Bid: return Bid(s, p, rng);
                case PendingKind.Roll: return Command.Roll(p.player);
                case PendingKind.Flip: return Command.Flip(p.player);
                case PendingKind.ChooseOpponent: return Command.Opponent(p.player, Target(s, p.options));
                case PendingKind.ChooseRelic: return Command.Relic(p.player, Relic(p.options, rng));
                case PendingKind.OfferBuy: return Command.Offer(p.player, WantsToBuy(s, p, rng));
            }
            return default;
        }
    }
}
