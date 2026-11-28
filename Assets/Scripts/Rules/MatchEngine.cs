using System.Collections.Generic;
using Coinpybara.Enums;

namespace Coinpybara.Rules
{
    /// <summary>
    /// Lõi luật của một ván — C# thuần, không dùng Unity.
    ///
    /// Cách chạy: tạo bằng <see cref="MatchConfig"/>, lõi chạy tới chỗ đầu tiên cần ai đó quyết định
    /// rồi dừng (<see cref="Pending"/>). Bên ngoài lấy sự kiện ra (<see cref="TakeEvents"/>), phát hoạt
    /// ảnh, rồi gửi lệnh (<see cref="Submit"/>) — lõi chạy tiếp tới chỗ dừng kế. Không có đồng hồ, không
    /// có hoạt ảnh trong này: hết giờ đặt giá là bên ngoài gửi Pass(timeout).
    ///
    /// Mọi chỗ ngẫu nhiên (xáo bài, xúc xắc, đồng xu, Thao túng thị trường) đi qua một máy có hạt giống,
    /// nên hạt giống + chuỗi lệnh (<see cref="Log"/>) dựng lại đúng y ván cũ — máy chủ đợt 2 dựa vào đó.
    ///
    /// Luật chép nguyên từ các manager cũ (TurnManager, AuctionManager, CardResolver, MinigameManager,
    /// DiceManager, CoinFlipManager, DeckManager, PlayerController) — xem MatchEngine.Cards.cs và .Minigames.cs.
    /// </summary>
    public sealed partial class MatchEngine
    {
        public MatchState State { get; } = new MatchState();
        public MatchConfig Config { get; }
        public Pending Pending { get; private set; }

        /// <summary>Mọi lệnh đã nhận, theo thứ tự.</summary>
        public IReadOnlyList<Command> Log => log;

        private readonly List<Command> log = new List<Command>();
        private readonly List<MatchEvent> outbox = new List<MatchEvent>();
        private readonly Rng rng;
        private readonly Queue<int> scriptedDice = new Queue<int>();
        private readonly Queue<CoinSide> scriptedCoins = new Queue<CoinSide>();
        private readonly HashSet<int> skipSeats = new HashSet<int>();
        private readonly IEnumerator<Pending> flow;
        private Command input;

        public MatchEngine(MatchConfig config)
        {
            Config = config;
            rng = new Rng(config.seed);

            foreach (int seat in config.seats)
            {
                var p = new PlayerState { id = seat, coins = config.startCoins };
                if (config.startRelics != null)
                    foreach (int r in config.startRelics)
                        if (r >= 1 && r <= 6) p.relics[r - 1] = true;
                State.players.Add(p);
            }
            if (config.scriptedDice != null)
                foreach (int v in config.scriptedDice) scriptedDice.Enqueue(v < 1 ? 1 : v > 6 ? 6 : v);
            if (config.scriptedCoins != null)
                foreach (var s in config.scriptedCoins) scriptedCoins.Enqueue(s);
            if (config.skipTurnSeats != null)
                foreach (int s in config.skipTurnSeats) skipSeats.Add(s);

            flow = Flow().GetEnumerator();
        }

        /// <summary>
        /// Bắt đầu ván: chạy tới chỗ dừng đầu tiên. Tách khỏi hàm tạo để bên hiển thị kịp đọc trạng thái LÚC MỞ VÁN
        /// (xu khởi đầu, bảo vật có sẵn) trước khi lương vòng 1 được phát.
        /// </summary>
        public void Start()
        {
            if (Pending != null) return;
            Advance();
        }

        /// <summary>Lấy hết sự kiện đang chờ (theo thứ tự xảy ra) và xoá khỏi hàng.</summary>
        public List<MatchEvent> TakeEvents()
        {
            var l = new List<MatchEvent>(outbox);
            outbox.Clear();
            return l;
        }

        /// <summary>
        /// Gửi một lệnh. Sai người, sai loại, hoặc không hợp lệ (đặt dưới giá tối thiểu, quá số xu,
        /// chọn ngoài danh sách) thì bị từ chối: trả false, lõi đứng nguyên chỗ cũ, không sinh sự kiện.
        /// </summary>
        public bool Submit(Command c, out string error)
        {
            error = Validate(c);
            if (error != null) return false;
            log.Add(c);
            input = c;
            Advance();
            return true;
        }

        public bool Submit(Command c) => Submit(c, out _);

        private void Advance()
        {
            Pending = flow.MoveNext() ? flow.Current : new Pending { kind = PendingKind.Halted };
        }

        private string Validate(Command c)
        {
            var p = Pending;
            if (p == null) return "Ván chưa bắt đầu (chưa gọi Start).";
            if (p.IsOver) return "Ván đã kết thúc.";
            if (c.player != p.player) return $"Chưa tới lượt ghế {c.player} (đang chờ ghế {p.player}).";

            switch (p.kind)
            {
                case PendingKind.Bid:
                    if (c.kind == CommandKind.Pass) return null;
                    if (c.kind != CommandKind.Bid) return "Đang chờ Đặt giá / Bỏ cuộc.";
                    if (c.amount < p.minBid) return $"Giá {c.amount} thấp hơn mức tối thiểu {p.minBid}.";
                    if (State.Player(c.player).coins < c.amount) return $"Không đủ xu để đặt {c.amount}.";
                    return null;
                case PendingKind.Roll:
                    return c.kind == CommandKind.Roll ? null : "Đang chờ tung xúc xắc.";
                case PendingKind.Flip:
                    return c.kind == CommandKind.Flip ? null : "Đang chờ tung đồng xu.";
                case PendingKind.ChooseOpponent:
                    if (c.kind != CommandKind.ChooseOpponent) return "Đang chờ chọn đối thủ.";
                    return Contains(p.options, c.target) ? null : $"Ghế {c.target} không nằm trong danh sách chọn.";
                case PendingKind.ChooseRelic:
                    if (c.kind != CommandKind.ChooseRelic) return "Đang chờ chọn bảo vật.";
                    return Contains(p.options, c.relic) ? null : $"Bảo vật {c.relic} không nằm trong danh sách chọn.";
                case PendingKind.OfferBuy:
                    return c.kind == CommandKind.OfferBuy ? null : "Đang chờ trả lời Chợ đen.";
            }
            return "Lệnh không hợp lệ.";
        }

        private static bool Contains(int[] arr, int v)
        {
            if (arr == null) return false;
            foreach (int x in arr) if (x == v) return true;
            return false;
        }

        private void Emit(MatchEvent e) => outbox.Add(e);

        private void Beat(float seconds) => Emit(new Beat { seconds = seconds });

        private void Note(NoticeCode code, PlayerState actor = null, PlayerState target = null, int a = 0, int b = 0, string cardId = null)
            => Emit(new Notice { code = code, actor = actor != null ? actor.id : -1, target = target != null ? target.id : -1, a = a, b = b, cardId = cardId });

        // ============================================================
        //  VÒNG + LƯỢT (TurnManager + GameManager cũ)
        // ============================================================

        private IEnumerable<Pending> Flow()
        {
            var s = State;
            if (Config.scriptedDeck != null)
            {
                s.scriptedDeck = true;
                foreach (var id in Config.scriptedDeck) s.drawPile.Add(id);
                Emit(new DeckScripted { top = s.Top(), drawCount = s.drawPile.Count });
            }
            else
            {
                s.drawPile.AddRange(CardCatalog.StandardDeckIds());
                Shuffle();
                Emit(new DeckShuffled { initial = true, top = s.Top(), drawCount = s.drawPile.Count });
            }

            while (true)
            {
                s.round++;
                s.turnIndex = 0;
                foreach (var p in s.players) RoundIncome(p);
                Emit(new RoundStarted { round = s.round });

                for (s.turnIndex = 0; s.turnIndex < s.players.Count; s.turnIndex++)
                {
                    var p = s.players[s.turnIndex];

                    if (skipSeats.Contains(p.id)) { }          // Hướng dẫn dắt tay: bot không rút bài
                    else if (p.inJail) Emit(new TurnSkippedJail { player = p.id });
                    else
                    {
                        bool drew = true;
                        foreach (var x in PlayTurn(p, ok => drew = ok)) yield return x;
                        if (!drew)
                        {
                            Emit(new DrawFailed());
                            yield return new Pending { kind = PendingKind.Halted };
                            yield break;
                        }
                        Emit(new TurnEnded { player = p.id });

                        // Bộ bài kịch bản hết: không xáo lại chồng bỏ như ván thường, màn tự kết thúc.
                        if (s.scriptedDeck && s.drawPile.Count == 0)
                        {
                            Emit(new DeckExhausted());
                            yield return new Pending { kind = PendingKind.Halted };
                            yield break;
                        }
                    }

                    // Thắng = người đầu tiên (theo thứ tự lượt) đủ bảo vật, xét lúc sang lượt.
                    foreach (var q in s.players)
                    {
                        if (!ReachedGoal(q)) continue;
                        s.winner = q.id;
                        Emit(new GameWon { player = q.id });
                        yield return new Pending { kind = PendingKind.GameOver, player = q.id };
                        yield break;
                    }
                }
            }
        }

        private bool ReachedGoal(PlayerState p)
        {
            int need = Config.winRelics < 1 ? 1 : Config.winRelics > 6 ? 6 : Config.winRelics;
            return p.RelicCount >= need;
        }

        private IEnumerable<Pending> PlayTurn(PlayerState p, System.Action<bool> drew)
        {
            Emit(new TurnStarted { player = p.id, round = State.round });

            string cardId = Draw(announce: true);
            if (cardId == null) { drew(false); yield break; }
            var def = CardCatalog.Get(cardId);

            if (def.type == CardType.Minigame)
            {
                foreach (var x in Minigame(def)) yield return x;
            }
            else
            {
                PlayerState winner = null;
                int price = 0;
                foreach (var x in Auction(def, p, (w, pr) => { winner = w; price = pr; })) yield return x;
                if (winner != null)
                    foreach (var x in Resolve(winner, def, price, nested: false)) yield return x;
            }
            Discard(cardId, silent: false);
        }

        // ============================================================
        //  ĐẤU GIÁ (AuctionManager cũ)
        // ============================================================

        private IEnumerable<Pending> Auction(CardDef card, PlayerState starter, System.Action<PlayerState, int> won)
        {
            var s = State;
            var a = new AuctionState
            {
                cardId = card.id,
                currentBid = card.type == CardType.Mystery ? 1 : (card.basePrice < 1 ? 1 : card.basePrice),
            };

            // Theo chiều kim đồng hồ từ người rút bài, bỏ người đang ở tù.
            int start = s.IndexOf(starter.id);
            if (start < 0) start = 0;
            for (int i = 0; i < s.players.Count; i++)
            {
                var q = s.players[(start + i) % s.players.Count];
                if (!q.inJail) a.bidders.Add(q.id);
            }
            s.auction = a;
            Emit(new AuctionStarted { cardId = card.id, startBid = a.currentBid, firstBidder = a.Current });

            if (a.bidders.Count == 0) { Cancel(); yield break; }

            while (true)
            {
                int current = a.Current;
                Emit(new BidderTurn { player = current, currentBid = a.currentBid, minBid = a.MinNextBid, highest = a.highest });
                yield return new Pending
                {
                    kind = PendingKind.Bid, player = current,
                    currentBid = a.currentBid, minBid = a.MinNextBid, highest = a.highest, cardId = card.id,
                };

                if (input.kind == CommandKind.Bid)
                {
                    a.currentBid = input.amount;
                    a.highest = current;
                    a.anyBid = true;
                    Emit(new BidPlaced { player = current, amount = input.amount });

                    if (a.bidders.Count <= 1) { Win(won); yield break; }
                    a.index = (a.index + 1) % a.bidders.Count;
                    if (a.Current == a.highest && a.bidders.Count == 1) { Win(won); yield break; }
                }
                else
                {
                    Emit(new Passed { player = current, timeout = input.timeout });
                    a.bidders.RemoveAt(a.index);

                    if (a.anyBid && a.bidders.Count <= 1) { Win(won); yield break; }
                    if (a.bidders.Count == 0) { if (a.highest >= 0) Win(won); else Cancel(); yield break; }
                    if (a.index >= a.bidders.Count) a.index = 0;
                }
            }
        }

        private void Win(System.Action<PlayerState, int> won)
        {
            var a = State.auction;
            var winner = State.Player(a.highest);
            Spend(winner, a.currentBid);   // người thắng trả tiền vào ngân hàng
            State.auction = null;
            Emit(new AuctionWon { player = winner.id, cardId = a.cardId, price = a.currentBid });
            won(winner, a.currentBid);
        }

        private void Cancel()
        {
            var a = State.auction;
            State.auction = null;
            Emit(new AuctionCancelled { cardId = a.cardId });
        }

        // ============================================================
        //  CHỒNG BÀI (DeckManager cũ)
        // ============================================================

        private void Shuffle()
        {
            var pile = State.drawPile;
            for (int i = pile.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                var t = pile[i]; pile[i] = pile[j]; pile[j] = t;
            }
        }

        /// <summary>Rút lá trên cùng. Hết chồng rút thì xáo chồng bỏ lên (bộ kịch bản: hết là hết → null).</summary>
        private string Draw(bool announce)
        {
            var s = State;
            if (s.drawPile.Count == 0)
            {
                if (s.scriptedDeck || s.discardPile.Count == 0) return null;
                s.drawPile.AddRange(s.discardPile);
                s.discardPile.Clear();
                Shuffle();
                Emit(new DeckShuffled { initial = false, top = s.Top(), drawCount = s.drawPile.Count });
            }

            string id = s.drawPile[0];
            s.drawPile.RemoveAt(0);
            if (announce) Emit(new CardDrawn { cardId = id, top = s.Top(), drawCount = s.drawPile.Count });
            else Emit(new ExtraCardDrawn { cardId = id, top = s.Top(), drawCount = s.drawPile.Count });
            return id;
        }

        private void Discard(string id, bool silent)
        {
            if (id == null) return;
            State.discardPile.Add(id);
            Emit(new CardDiscarded { cardId = id, silent = silent, top = State.Top(), drawCount = State.drawPile.Count });
        }

        // ============================================================
        //  XÚC XẮC / ĐỒNG XU (DiceManager + CoinFlipManager cũ)
        // ============================================================

        private int RollDie() => scriptedDice.Count > 0 ? scriptedDice.Dequeue() : 1 + rng.Next(6);

        private CoinSide FlipCoin() => scriptedCoins.Count > 0 ? scriptedCoins.Dequeue()
                                     : (rng.Next(2) == 0 ? CoinSide.Heads : CoinSide.Tails);

        /// <summary>Mời tung một lần xúc xắc cho hiệu ứng (không phải tìm bảo vật). Kết quả qua <paramref name="value"/>.</summary>
        private IEnumerable<Pending> RollFor(PlayerState p, string context, System.Action<int> value)
        {
            yield return new Pending { kind = PendingKind.Roll, player = p.id, purpose = RollPurpose.Effect, context = context };
            int v = RollDie();
            Emit(new DiceRolled { player = p.id, value = v, purpose = RollPurpose.Effect, context = context });
            value(v);
        }

        private IEnumerable<Pending> FlipFor(PlayerState p, string context, System.Action<CoinSide> side)
        {
            yield return new Pending { kind = PendingKind.Flip, player = p.id, context = context };
            var r = FlipCoin();
            Emit(new CoinFlipped { player = p.id, side = r, context = context });
            side(r);
        }

        /// <summary>Tung <paramref name="count"/> lần tìm bảo vật: trúng số chưa có thì nhận, trùng thì hụt.</summary>
        private IEnumerable<Pending> RelicRolls(PlayerState p, int count)
        {
            if (count <= 0) yield break;
            Emit(new RelicRollsStarted { player = p.id, count = count });
            for (int i = 0; i < count; i++)
            {
                yield return new Pending { kind = PendingKind.Roll, player = p.id, purpose = RollPurpose.Relic, context = "relic" };
                int v = RollDie();
                Emit(new DiceRolled { player = p.id, value = v, purpose = RollPurpose.Relic, context = "relic" });
                bool isNew = AddRelic(p, v);
                Emit(new RelicRollResult { player = p.id, value = v, isNew = isNew });
                Beat(0.9f);
            }
            Emit(new RelicRollsFinished { player = p.id });
            Beat(0.5f);
        }

        // ============================================================
        //  NGƯỜI CHƠI (PlayerController cũ)
        // ============================================================

        private void Coins(PlayerState p, int delta) => Emit(new CoinsChanged { player = p.id, total = p.coins, delta = delta });

        private void Gain(PlayerState p, int amount)
        {
            if (amount <= 0) return;
            p.coins += amount;
            Coins(p, amount);
        }

        /// <summary>Trả đủ hoặc không trả gì.</summary>
        private bool Spend(PlayerState p, int amount)
        {
            if (amount < 0 || p.coins < amount) return false;
            p.coins -= amount;
            Coins(p, -amount);
            return true;
        }

        /// <summary>Trừ xu, không đủ thì vét sạch. Trả số xu THỰC SỰ lấy được (không tạo xu từ hư không).</summary>
        private int Drain(PlayerState p, int amount)
        {
            if (amount <= 0) return 0;
            int taken = amount < p.coins ? amount : p.coins;
            if (taken <= 0) return 0;
            p.coins -= taken;
            Coins(p, -taken);
            return taken;
        }

        private void SetCoins(PlayerState p, int value)
        {
            int before = p.coins;
            p.coins = value < 0 ? 0 : value;
            Coins(p, p.coins - before);
        }

        private bool AddRelic(PlayerState p, int n)
        {
            if (n < 1 || n > 6 || p.relics[n - 1]) return false;
            p.relics[n - 1] = true;
            Emit(new RelicChanged { player = p.id, relic = n, gained = true });
            return true;
        }

        private bool RemoveRelic(PlayerState p, int n)
        {
            if (n < 1 || n > 6 || !p.relics[n - 1]) return false;
            p.relics[n - 1] = false;
            Emit(new RelicChanged { player = p.id, relic = n, gained = false });
            return true;
        }

        private void RemoveRandomRelic(PlayerState p)
        {
            var owned = p.OwnedRelics();
            if (owned.Count > 0) RemoveRelic(p, owned[rng.Next(owned.Count)]);
        }

        private void StatusOf(PlayerState p) => Emit(new StatusChanged { player = p.id, status = p.Status() });

        /// <summary>Tuyên án tù, ngồi từ đầu vòng sau. Đang có án thì lấy án NẶNG hơn, không cộng dồn.</summary>
        private void SendToJail(PlayerState p, int rounds = 1)
        {
            int sentence = rounds < 1 ? 1 : rounds;
            if (sentence > p.pendingJail) p.pendingJail = sentence;
            StatusOf(p);
        }

        private void SetFrozen(PlayerState p)
        {
            if (p.frozenNext) return;
            p.frozenNext = true;
            StatusOf(p);
        }

        private void AddBuff(PlayerState p, int perRound, int rounds)
        {
            p.buffs.Add(new IncomeBuffState { perRound = perRound, roundsLeft = rounds });
            StatusOf(p);
        }

        /// <summary>Đầu vòng: tính lại án tù, phát lương (trừ khi ở tù / bị đóng băng), chạy buff.</summary>
        private void RoundIncome(PlayerState p)
        {
            bool wasInJail = p.inJail;
            if (p.jailLeft > 0) p.jailLeft--;
            if (p.pendingJail > 0)
            {
                p.jailLeft += p.pendingJail;
                p.pendingJail = 0;
            }
            p.inJail = p.jailLeft > 0;
            if (wasInJail && !p.inJail) Emit(new JailReleased { player = p.id, status = p.Status() });

            // Án đóng băng LUÔN bị tiêu ở đây, kể cả khi đang ở tù (không phạt hai lần cho một lá bài).
            bool frozen = p.frozenNext;
            p.frozenNext = false;

            if (p.inJail) { }
            else if (frozen) Emit(new IncomeFrozenApplied { player = p.id, status = p.Status() });
            else Gain(p, Config.roundIncome);

            if (!p.inJail)
            {
                for (int i = p.buffs.Count - 1; i >= 0; i--)
                {
                    var b = p.buffs[i];
                    Gain(p, b.perRound);
                    b.roundsLeft--;
                    if (b.roundsLeft <= 0)
                    {
                        p.buffs.RemoveAt(i);
                        Emit(new IncomeBuffExpired { player = p.id, perRound = b.perRound, status = p.Status() });
                    }
                }
            }
            StatusOf(p);
        }

        private static int[] Ids(List<PlayerState> l)
        {
            var a = new int[l.Count];
            for (int i = 0; i < l.Count; i++) a[i] = l[i].id;
            return a;
        }
    }
}
