using System.Collections.Generic;
using Coinpybara.Enums;

namespace Coinpybara.Rules
{
    /// <summary>Cấu hình một ván. Ván thường chỉ cần seats + seed; màn Hướng dẫn đặt thêm phần kịch bản.</summary>
    public sealed class MatchConfig
    {
        public uint seed;
        /// <summary>Id ghế của từng người theo thứ tự lượt (ghế 0 là người chơi trên máy này ở ván offline).</summary>
        public List<int> seats = new List<int>();
        public int startCoins;
        /// <summary>Lương đầu vòng.</summary>
        public int roundIncome = 2;
        /// <summary>Đủ bấy nhiêu bảo vật là thắng (1–6). Ván thường 6; màn Hướng dẫn có thể hạ.</summary>
        public int winRelics = 6;

        /// <summary>Bộ bài kịch bản: rút đúng thứ tự, không xáo, hết là hết. null = bộ 88 lá có xáo.</summary>
        public List<string> scriptedDeck;
        /// <summary>Kết quả xúc xắc định sẵn, dùng trước khi tới máy ngẫu nhiên.</summary>
        public List<int> scriptedDice;
        public List<CoinSide> scriptedCoins;
        /// <summary>Bảo vật mọi người có sẵn khi vào ván (màn Hướng dẫn).</summary>
        public List<int> startRelics;
        /// <summary>Ghế bị bỏ lượt hẳn (màn Hướng dẫn dắt tay: bot không rút bài).</summary>
        public List<int> skipTurnSeats;
    }

    public sealed class IncomeBuffState
    {
        public int perRound;
        public int roundsLeft;
    }

    public sealed class PlayerState
    {
        public int id;
        public int coins;
        public readonly bool[] relics = new bool[6];   // 0..5 = bảo vật 1..6
        public int pendingJail;     // án đã tuyên, ngồi từ đầu vòng sau
        public int jailLeft;        // còn ngồi bao nhiêu vòng, kể cả vòng đang chạy
        public bool inJail;
        public bool frozenNext;     // không nhận lương đầu vòng sau
        public readonly List<IncomeBuffState> buffs = new List<IncomeBuffState>();

        public bool HasRelic(int n) => n >= 1 && n <= 6 && relics[n - 1];

        public int RelicCount
        {
            get { int c = 0; foreach (var r in relics) if (r) c++; return c; }
        }

        public List<int> OwnedRelics()
        {
            var l = new List<int>();
            for (int i = 0; i < 6; i++) if (relics[i]) l.Add(i + 1);
            return l;
        }

        public List<int> MissingRelics()
        {
            var l = new List<int>();
            for (int i = 0; i < 6; i++) if (!relics[i]) l.Add(i + 1);
            return l;
        }

        public PlayerStatus Status()
        {
            var b = new BuffInfo[buffs.Count];
            for (int i = 0; i < buffs.Count; i++) b[i] = new BuffInfo { perRound = buffs[i].perRound, roundsLeft = buffs[i].roundsLeft };
            return new PlayerStatus { inJail = inJail, jailLeft = jailLeft, pendingJail = pendingJail, frozenNext = frozenNext, buffs = b };
        }
    }

    /// <summary>Phiên đấu giá đang mở.</summary>
    public sealed class AuctionState
    {
        public string cardId;
        public int currentBid;
        public bool anyBid;
        public int highest = -1;                      // id ghế, -1 = chưa ai đặt
        public readonly List<int> bidders = new List<int>();
        public int index;
        public int MinNextBid => anyBid ? currentBid + 1 : currentBid;
        public int Current => index >= 0 && index < bidders.Count ? bidders[index] : -1;
    }

    public sealed class MatchState
    {
        public readonly List<PlayerState> players = new List<PlayerState>();
        public int round;
        public int turnIndex;
        public readonly List<string> drawPile = new List<string>();
        public readonly List<string> discardPile = new List<string>();
        public bool scriptedDeck;
        public AuctionState auction;
        public int winner = -1;

        public PlayerState Player(int id)
        {
            foreach (var p in players) if (p.id == id) return p;
            return null;
        }

        public int IndexOf(int id)
        {
            for (int i = 0; i < players.Count; i++) if (players[i].id == id) return i;
            return -1;
        }

        /// <summary>Mọi người trừ <paramref name="self"/>, theo thứ tự lượt (kể cả người đang ở tù).</summary>
        public List<PlayerState> Opponents(PlayerState self)
        {
            var l = new List<PlayerState>();
            foreach (var p in players) if (p.id != self.id) l.Add(p);
            return l;
        }

        /// <summary>Mặt lưng lá trên cùng chồng rút — đúng như chồng bài úp thật (2 loại lưng).</summary>
        public DeckTop Top()
        {
            if (drawPile.Count == 0) return DeckTop.Empty;
            var d = CardCatalog.Get(drawPile[0]);
            return d != null && d.type == CardType.Mystery ? DeckTop.Mystery : DeckTop.Normal;
        }
    }
}
