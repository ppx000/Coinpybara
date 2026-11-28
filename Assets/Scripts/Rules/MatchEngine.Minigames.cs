using System.Collections.Generic;
using Coinpybara.Enums;

namespace Coinpybara.Rules
{
    /// <summary>7 minigame (MinigameManager cũ). Người đang ngồi tù đứng ngoài hoàn toàn.</summary>
    public sealed partial class MatchEngine
    {
        private IEnumerable<Pending> Minigame(CardDef card)
        {
            Emit(new MinigameStarted { cardId = card.id, type = card.minigame });
            Beat(1f);

            // Người ĐANG ở tù không tung, không thưởng, không phạt, không phải trả xu cho người thắng.
            // Người mới bị kết án "vòng sau" thì vòng này vẫn chơi.
            var players = new List<PlayerState>();
            foreach (var p in State.players)
            {
                if (p.inJail) Note(NoticeCode.MiniJailOut, p);
                else players.Add(p);
            }

            if (players.Count == 0) Note(NoticeCode.MiniAllJailed, cardId: card.id);
            else
            {
                IEnumerable<Pending> game = null;
                switch (card.minigame)
                {
                    case MinigameType.SoGiDay: game = SoGiDay(players); break;
                    case MinigameType.SoBeThuongTo: game = SoBeThuongTo(players); break;
                    case MinigameType.TaiPhuVoBien: game = TaiPhuVoBien(players); break;
                    case MinigameType.SapHayNgua: game = SapHayNgua(players); break;
                    case MinigameType.SaoKe: game = SaoKe(players); break;
                    case MinigameType.ConSoMayMan: game = ConSoMayMan(players); break;
                    case MinigameType.RanhGioiDinhMenh: game = RanhGioiDinhMenh(players); break;
                }
                if (game != null) foreach (var x in game) yield return x;
            }

            Beat(1f);
            Emit(new MinigameFinished { cardId = card.id });
        }

        // 1. Số gì đây: điểm < xu → xu giảm về điểm; điểm > xu → cộng thêm bằng điểm.
        private IEnumerable<Pending> SoGiDay(List<PlayerState> players)
        {
            foreach (var p in players)
            {
                int r = 0;
                foreach (var x in RollFor(p, "Số gì đây", v => r = v)) yield return x;
                int coins = p.coins;
                if (r < coins) { SetCoins(p, r); Note(NoticeCode.SoGiDayLess, p, a: r, b: coins); }
                else if (r > coins) { Gain(p, r); Note(NoticeCode.SoGiDayMore, p, a: r, b: coins); }
                else Note(NoticeCode.SoGiDayEqual, p, a: r, b: coins);
                Beat(0.6f);
            }
        }

        // 2. Số bé thưởng to: ai tung nhỏ nhất nhận bấy nhiêu xu từ MỖI người khác (hoà thì mỗi người hoà đều nhận).
        private IEnumerable<Pending> SoBeThuongTo(List<PlayerState> players)
        {
            var rolls = new List<int>();
            foreach (var p in players)
            {
                int r = 0;
                foreach (var x in RollFor(p, "Số bé thưởng to", v => r = v)) yield return x;
                rolls.Add(r);
                Note(NoticeCode.SoBeRoll, p, a: r);
                Beat(0.4f);
            }

            int min = int.MaxValue;
            foreach (int r in rolls) if (r < min) min = r;

            for (int i = 0; i < players.Count; i++)
            {
                if (rolls[i] != min) continue;
                var winner = players[i];
                int total = 0;
                foreach (var other in players)
                    if (other != winner) total += Drain(other, min);
                Gain(winner, total);
                Note(NoticeCode.SoBeWin, winner, a: min, b: total);
            }
        }

        // 3. Tài phú vô biên: ai cũng nhận bằng điểm tung được.
        private IEnumerable<Pending> TaiPhuVoBien(List<PlayerState> players)
        {
            foreach (var p in players)
            {
                int r = 0;
                foreach (var x in RollFor(p, "Tài phú vô biên", v => r = v)) yield return x;
                Gain(p, r);
                Note(NoticeCode.TaiPhu, p, a: r);
                Beat(0.5f);
            }
        }

        // 4. Sấp hay ngửa: Sấp +3 xu; Ngửa 1 lượt tìm bảo vật.
        private IEnumerable<Pending> SapHayNgua(List<PlayerState> players)
        {
            foreach (var p in players)
            {
                var side = CoinSide.Heads;
                foreach (var x in FlipFor(p, "Sấp hay ngửa", v => side = v)) yield return x;
                if (side == CoinSide.Heads)
                {
                    Gain(p, 3);
                    Note(NoticeCode.SapHayNguaHeads, p);
                }
                else
                {
                    Note(NoticeCode.SapHayNguaTails, p);
                    foreach (var x in RelicRolls(p, 1)) yield return x;
                }
                Beat(0.6f);
            }
        }

        // 5. Sao kê: Sấp đi tù vòng sau; Ngửa mất hết xu.
        private IEnumerable<Pending> SaoKe(List<PlayerState> players)
        {
            foreach (var p in players)
            {
                var side = CoinSide.Heads;
                foreach (var x in FlipFor(p, "Sao kê", v => side = v)) yield return x;
                if (side == CoinSide.Heads)
                {
                    SendToJail(p);
                    Note(NoticeCode.SaoKeHeads, p);
                }
                else
                {
                    SetCoins(p, 0);
                    Note(NoticeCode.SaoKeTails, p);
                }
                Beat(0.6f);
            }
        }

        // 6. Con số may mắn: 1 hoặc 6 → 3 lượt tìm bảo vật; 2..5 → mất hết xu.
        private IEnumerable<Pending> ConSoMayMan(List<PlayerState> players)
        {
            foreach (var p in players)
            {
                int r = 0;
                foreach (var x in RollFor(p, "Con số may mắn", v => r = v)) yield return x;
                if (r == 1 || r == 6)
                {
                    Note(NoticeCode.ConSoHit, p, a: r);
                    foreach (var x in RelicRolls(p, 3)) yield return x;
                }
                else
                {
                    SetCoins(p, 0);
                    Note(NoticeCode.ConSoMiss, p, a: r);
                }
                Beat(0.6f);
            }
        }

        // 7. Ranh giới định mệnh: ≤ 3 → bấy nhiêu lượt tìm bảo vật; > 3 → đi tù vòng sau.
        private IEnumerable<Pending> RanhGioiDinhMenh(List<PlayerState> players)
        {
            foreach (var p in players)
            {
                int r = 0;
                foreach (var x in RollFor(p, "Ranh giới định mệnh", v => r = v)) yield return x;
                if (r <= 3)
                {
                    Note(NoticeCode.RanhGioiLow, p, a: r);
                    foreach (var x in RelicRolls(p, r)) yield return x;
                }
                else
                {
                    SendToJail(p);
                    Note(NoticeCode.RanhGioiHigh, p, a: r);
                }
                Beat(0.6f);
            }
        }
    }
}
