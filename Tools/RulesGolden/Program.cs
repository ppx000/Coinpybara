using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Reflection;
using System.Text;
using Coinpybara.Enums;
using Coinpybara.Rules;

// Công cụ ngoài Unity cho lõi luật C# (Assets/Scripts/Rules). Chạy bằng run.ps1:
//
//   run.ps1 sim [N]   — tự đánh N ván (mặc định 3000) + 200 ván kịch bản, kiểm lõi tự nhất quán:
//                       không treo, bản hiển thị dựng từ sự kiện khớp trạng thái, xu không âm,
//                       phát lại cùng hạt giống + lệnh ra y hệt, lệnh sai bị từ chối mà không đổi gì.
//   run.ps1 golden    — sinh bộ ván mẫu Server/golden/*.json.gz cho bản TypeScript (Server/worker, npm test).
//                       Ván nào cũng qua đủ các kiểm như "sim" trước khi được ghi.
//   run.ps1 dump <bộ> <số>  — in một ván mẫu ra JSON dễ đọc (vd: dump random 12).
//
// Định dạng ván mẫu: xem Server/golden/README.md.
static class Program
{
    static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    static int Main(string[] args)
    {
        string mode = args.Length > 0 ? args[0] : "sim";
        try
        {
            switch (mode)
            {
                case "sim": return Sim(args.Length > 1 ? int.Parse(args[1], Inv) : 3000);
                case "golden": return Golden(args.Length > 1 ? args[1] : DefaultGoldenDir());
                case "dump": return Dump(args[1], int.Parse(args[2], Inv), args.Length > 3 ? args[3] : DefaultGoldenDir());
            }
            Console.Error.WriteLine("Cach dung: sim [N] | golden [thu muc] | dump <bo> <so> [thu muc]");
            return 2;
        }
        catch (Exception e)
        {
            Console.Error.WriteLine(e);
            return 3;
        }
    }

    static string DefaultGoldenDir()
    {
        // Tools/RulesGolden/bin/rules.dll → <repo>/Server/golden
        string dir = AppContext.BaseDirectory;
        for (int i = 0; i < 6 && dir != null; i++)
        {
            if (Directory.Exists(Path.Combine(dir, "Assets")) && Directory.Exists(Path.Combine(dir, "Tools")))
                return Path.Combine(dir, "Server", "golden");
            dir = Path.GetDirectoryName(dir.TrimEnd(Path.DirectorySeparatorChar));
        }
        throw new Exception("Khong tim thay thu muc goc du an (co Assets/ va Tools/).");
    }

    // ============================================================
    //  CẤU HÌNH CÁC VÁN
    // ============================================================

    static List<int> SeatsFor(int n) =>
        n == 2 ? new List<int> { 0, 2 } : n == 3 ? new List<int> { 0, 1, 3 } : new List<int> { 0, 1, 2, 3 };

    /// <summary>Ván thường: bộ 88 lá có xáo, 2–4 người, xu khởi đầu 0.</summary>
    static MatchConfig RandomConfig(int g) => new MatchConfig
    {
        seed = unchecked((uint)(g * 2654435761u + 12345)),
        seats = SeatsFor(2 + g % 3),
    };

    /// <summary>Ván kịch bản kiểu màn Hướng dẫn: bộ bài, xúc xắc, đồng xu định sẵn, bỏ lượt, mức thắng, bảo vật có sẵn.</summary>
    static MatchConfig ScriptedConfig(int g)
    {
        var r = new Rng(0x5C21u + (uint)g * 7919u);
        var ids = CardCatalog.All.Select(d => d.id).ToList();
        int n = 2 + r.Next(3);
        var seats = SeatsFor(n);
        var cfg = new MatchConfig
        {
            seed = (uint)g * 104729u + 7u,
            seats = seats,
            startCoins = r.Next(11),
            roundIncome = r.Next(4) == 0 ? 1 + r.Next(4) : 2,
            winRelics = 1 + r.Next(6),
            scriptedDeck = new List<string>(),
        };
        int deck = g == 0 ? 0 : 1 + r.Next(14);   // ván 0: bộ bài rỗng → DrawFailed
        for (int i = 0; i < deck; i++) cfg.scriptedDeck.Add(ids[r.Next(ids.Count)]);
        if (r.Next(2) == 0)
        {
            cfg.scriptedDice = new List<int>();
            int k = r.Next(8);
            for (int i = 0; i < k; i++) cfg.scriptedDice.Add(r.Next(9) - 1);   // có cả số ngoài 1..6 (lõi kẹp lại)
        }
        if (r.Next(2) == 0)
        {
            cfg.scriptedCoins = new List<CoinSide>();
            int k = r.Next(5);
            for (int i = 0; i < k; i++) cfg.scriptedCoins.Add(r.Next(2) == 0 ? CoinSide.Heads : CoinSide.Tails);
        }
        if (r.Next(3) == 0)
        {
            cfg.startRelics = new List<int>();
            int k = r.Next(6);
            for (int i = 0; i < k; i++) cfg.startRelics.Add(r.Next(8));   // có cả số ngoài 1..6 (lõi bỏ qua)
        }
        if (r.Next(3) == 0) cfg.skipTurnSeats = seats.Where(s => s != 0).ToList();

        // Ván 1: ai cũng đủ 6 bảo vật, lá đầu là Máy gắp → ClawFull (rất hiếm ở ván ngẫu nhiên).
        if (g == 1)
        {
            cfg.startRelics = new List<int> { 1, 2, 3, 4, 5, 6 };
            cfg.startCoins = 5;
            cfg.winRelics = 6;
            cfg.skipTurnSeats = null;
            cfg.scriptedDeck = new List<string> { "MYS_06", "MYS_06", "ART_01" };
        }
        return cfg;
    }

    // ============================================================
    //  CHẠY MỘT VÁN
    // ============================================================

    sealed class Step
    {
        public Pending pending;
        public Command bot;
        public Command cmd;
        public List<(Command cmd, string err)> bad = new List<(Command, string)>();
        public List<MatchEvent> events;
    }

    sealed class Match
    {
        public string name;
        public MatchConfig config;
        public uint botSeed;
        public List<MatchEvent> start;
        public List<Step> steps = new List<Step>();
        public List<(Command cmd, string err)> afterOver = new List<(Command, string)>();
        public MatchEngine engine;
    }

    sealed class Shadow { public int coins; public bool[] relics = new bool[6]; public PlayerStatus st; }

    /// <summary>
    /// Đánh một ván tới hết. Ở mỗi chỗ chờ: tính quyết định của bot (máy ngẫu nhiên riêng botSeed, gọi ĐÚNG MỘT LẦN
    /// mỗi bước — bản TS phát lại được), rồi gửi lệnh: 75% làm theo bot, 25% một lệnh hợp lệ ngẫu nhiên (máy driver
    /// riêng — chỉ C# cần). <paramref name="tryBad"/>: thỉnh thoảng thử lệnh sai trước, phải bị từ chối.
    /// </summary>
    static string Play(string name, MatchConfig cfg, uint botSeed, bool tryBad, out Match m, Dictionary<string, int> counts)
    {
        m = new Match { name = name, config = cfg, botSeed = botSeed };
        var eng = new MatchEngine(cfg);
        m.engine = eng;
        var bot = new Rng(botSeed);
        var drv = new Rng(botSeed ^ 0xD21Eu);

        var shadow = new Dictionary<int, Shadow>();
        foreach (var p in eng.State.players)
        {
            var sh = new Shadow { coins = p.coins, st = p.Status() };
            Array.Copy(p.relics, sh.relics, 6);
            shadow[p.id] = sh;
        }

        eng.Start();
        m.start = eng.TakeEvents();
        string err = Check(m.start, eng.State, shadow, counts);
        if (err != null) return err;

        int guard = 0;
        while (!eng.Pending.IsOver)
        {
            if (++guard > 50000) return "qua 50000 lenh — nghi treo";
            if (eng.State.round > 400) return "qua 400 vong";

            var pend = eng.Pending;
            var step = new Step { pending = pend, bot = BotBrain.Decide(eng.State, pend, bot) };

            if (tryBad && drv.Next(4) == 0)
            {
                foreach (var b in BadCommands(eng, pend, drv))
                {
                    int before = eng.Log.Count;
                    if (eng.Submit(b, out string why)) return $"nhan lenh sai {b}";
                    if (why == null) return $"tu choi {b} ma khong co ly do";
                    if (eng.Log.Count != before || eng.TakeEvents().Count != 0 || eng.Pending != pend) return $"lenh sai {b} lam doi trang thai";
                    step.bad.Add((b, why));
                }
            }

            step.cmd = drv.Next(4) == 0 ? RandomValid(eng, pend, drv) : step.bot;
            if (pend.kind == PendingKind.Bid && step.cmd.kind == CommandKind.Pass && drv.Next(20) == 0)
                step.cmd = Command.Pass(pend.player, timeout: true);
            if (!eng.Submit(step.cmd, out string why2)) return $"lenh hop le bi tu choi ({step.cmd}): {why2}";

            step.events = eng.TakeEvents();
            err = Check(step.events, eng.State, shadow, counts);
            if (err != null) return err;
            m.steps.Add(step);
        }

        if (eng.Pending.kind == PendingKind.Halted && cfg.scriptedDeck == null) return "van thuong dung giua chung";
        var any = Command.Roll(eng.State.players[0].id);
        if (eng.Submit(any, out string over)) return "nhan lenh sau khi het van";
        m.afterOver.Add((any, over));

        // Phát lại: cùng hạt giống + cùng chuỗi lệnh → đúng y chuỗi sự kiện.
        var re = new MatchEngine(cfg);
        re.Start();
        var a = new StringBuilder();
        var b2 = new StringBuilder();
        Trace(re.TakeEvents(), a);
        Trace(m.start, b2);
        foreach (var s in m.steps)
        {
            if (!re.Submit(s.cmd, out string e2)) return "phat lai bi tu choi: " + e2;
            Trace(re.TakeEvents(), a);
            Trace(s.events, b2);
        }
        if (a.ToString() != b2.ToString()) return "phat lai ra chuoi su kien khac";
        return null;
    }

    static string Check(List<MatchEvent> evs, MatchState s, Dictionary<int, Shadow> sh, Dictionary<string, int> counts)
    {
        foreach (var e in evs)
        {
            string k = e.GetType().Name;
            counts[k] = counts.TryGetValue(k, out int c) ? c + 1 : 1;
            if (e is Notice nt) { string nk = "Notice." + nt.code; counts[nk] = counts.TryGetValue(nk, out int c2) ? c2 + 1 : 1; }
            switch (e)
            {
                case CoinsChanged x:
                    if (x.total < 0) return $"xu am: ghe {x.player} = {x.total}";
                    if (sh[x.player].coins + x.delta != x.total) return $"CoinsChanged ghe {x.player}: {sh[x.player].coins}+{x.delta} != {x.total}";
                    sh[x.player].coins = x.total; break;
                case RelicChanged r:
                    if (sh[r.player].relics[r.relic - 1] == r.gained) return $"RelicChanged thua: ghe {r.player} #{r.relic}";
                    sh[r.player].relics[r.relic - 1] = r.gained; break;
                case StatusChanged x: sh[x.player].st = x.status; break;
                case JailReleased x: sh[x.player].st = x.status; break;
                case IncomeFrozenApplied x: sh[x.player].st = x.status; break;
                case IncomeBuffExpired x: sh[x.player].st = x.status; break;
            }
        }
        foreach (var p in s.players)
        {
            var x = sh[p.id];
            if (x.coins != p.coins) return $"xu ghe {p.id}: hien {x.coins} / that {p.coins}";
            for (int i = 0; i < 6; i++) if (x.relics[i] != p.relics[i]) return $"bao vat ghe {p.id} #{i + 1}";
            var st = p.Status();
            if (x.st.inJail != st.inJail || x.st.jailLeft != st.jailLeft || x.st.pendingJail != st.pendingJail
                || x.st.frozenNext != st.frozenNext || (x.st.buffs?.Length ?? 0) != st.buffs.Length) return $"trang thai ghe {p.id}";
        }
        return null;
    }

    static IEnumerable<Command> BadCommands(MatchEngine eng, Pending p, Rng r)
    {
        int me = p.player;
        var other = eng.State.players.First(q => q.id != me).id;
        yield return Command.Roll(other);                 // sai người
        switch (p.kind)
        {
            case PendingKind.Bid:
                yield return Command.Roll(me);            // sai loại
                yield return Command.Bid(me, p.minBid - 1);
                yield return Command.Bid(me, eng.State.Player(me).coins + 1 + r.Next(3));
                break;
            case PendingKind.Roll: yield return Command.Flip(me); break;
            case PendingKind.Flip: yield return Command.Roll(me); break;
            case PendingKind.ChooseOpponent:
                yield return Command.Opponent(me, me);    // chọn chính mình
                yield return Command.Relic(me, 1);
                break;
            case PendingKind.ChooseRelic:
                yield return Command.Relic(me, 99);
                yield return Command.Relic(me, 0);
                yield return Command.Opponent(me, other);
                break;
            case PendingKind.OfferBuy: yield return Command.Pass(me); break;
        }
    }

    static Command RandomValid(MatchEngine eng, Pending p, Rng r)
    {
        int me = p.player;
        switch (p.kind)
        {
            case PendingKind.Bid:
            {
                int coins = eng.State.Player(me).coins;
                if (coins < p.minBid || r.Next(3) == 0) return Command.Pass(me);
                return Command.Bid(me, p.minBid + r.Next(Math.Min(coins - p.minBid, 4) + 1));
            }
            case PendingKind.Roll: return Command.Roll(me);
            case PendingKind.Flip: return Command.Flip(me);
            case PendingKind.ChooseOpponent: return Command.Opponent(me, p.options[r.Next(p.options.Length)]);
            case PendingKind.ChooseRelic: return Command.Relic(me, p.options[r.Next(p.options.Length)]);
            case PendingKind.OfferBuy: return Command.Offer(me, r.Next(2) == 0);
        }
        throw new Exception("Cho khong ro: " + p.kind);
    }

    static void Trace(List<MatchEvent> evs, StringBuilder sb)
    {
        foreach (var e in evs) { WriteValue(sb, e); sb.Append('\n'); }
    }

    // ============================================================
    //  CHẾ ĐỘ sim
    // ============================================================

    static int Sim(int games)
    {
        int fails = 0;
        var counts = new Dictionary<string, int>();
        var rounds = new List<int>();
        long commands = 0;
        for (int g = 0; g < games; g++)
        {
            var cfg = RandomConfig(g);
            string err = Play($"sim{g}", cfg, cfg.seed ^ 0xABCDEFu, g < 300, out var m, counts);
            if (err != null) { fails++; Console.WriteLine($"[LOI] van {g} hat giong {cfg.seed}: {err}"); if (fails > 10) break; continue; }
            rounds.Add(m.engine.State.round);
            commands += m.steps.Count;
        }
        for (int g = 0; g < 200; g++)
        {
            string err = Play($"kb{g}", ScriptedConfig(g), (uint)g, true, out _, counts);
            if (err != null) { fails++; Console.WriteLine($"[LOI] kich ban {g}: {err}"); }
        }
        Console.WriteLine($"So van: {games} (+200 kich ban). Loi: {fails}");
        if (rounds.Count > 0)
            Console.WriteLine($"Vong: trung binh {rounds.Average():F1}, it nhat {rounds.Min()}, nhieu nhat {rounds.Max()}. Lenh trung binh/van: {commands / (double)rounds.Count:F0}");
        Console.WriteLine("So lan moi su kien: " + string.Join(", ", counts.OrderBy(k => k.Key, StringComparer.Ordinal).Select(k => $"{k.Key}={k.Value}")));
        return fails == 0 ? 0 : 1;
    }

    // ============================================================
    //  CHẾ ĐỘ golden
    // ============================================================

    static readonly (string name, int count)[] Sets = { ("random", 240), ("scripted", 120) };

    static Match Build(string set, int i, Dictionary<string, int> counts)
    {
        var cfg = set == "random" ? RandomConfig(i) : ScriptedConfig(i);
        string err = Play($"{set}_{i:000}", cfg, cfg.seed ^ 0xB07u, true, out var m, counts);
        if (err != null) throw new Exception($"Van {set} {i} khong qua kiem tra: {err}");
        return m;
    }

    static int Golden(string dir)
    {
        Directory.CreateDirectory(dir);
        var counts = new Dictionary<string, int>();
        foreach (var (set, count) in Sets)
        {
            var sb = new StringBuilder();
            sb.Append("{\"format\":1,\"set\":\"").Append(set).Append("\",\"matches\":[\n");
            int steps = 0;
            for (int i = 0; i < count; i++)
            {
                var m = Build(set, i, counts);
                steps += m.steps.Count;
                if (i > 0) sb.Append(",\n");
                WriteMatch(sb, m);
            }
            sb.Append("\n]}\n");
            string path = Path.Combine(dir, set + ".json.gz");
            WriteGz(path, sb.ToString());
            Console.WriteLine($"{path}: {count} van, {steps} buoc, {new FileInfo(path).Length / 1024} KB (chua nen {sb.Length / 1024} KB)");
        }
        WriteRngVectors(Path.Combine(dir, "rng.json"));
        var cat = new StringBuilder();
        WriteValue(cat, CardCatalog.All);
        File.WriteAllText(Path.Combine(dir, "catalog.json"), cat.Append('\n').ToString(), new UTF8Encoding(false));
        var missing = AllEventTypes().Where(t => !counts.ContainsKey(t)).ToList();
        Console.WriteLine("So lan moi su kien: " + string.Join(", ", counts.Where(k => !k.Key.StartsWith("Notice.")).OrderBy(k => k.Key, StringComparer.Ordinal).Select(k => $"{k.Key}={k.Value}")));
        Console.WriteLine("Ma bang tin it gap nhat: " + string.Join(", ", counts.Where(k => k.Key.StartsWith("Notice.")).OrderBy(k => k.Value).Take(8).Select(k => $"{k.Key.Substring(7)}={k.Value}")));
        if (missing.Count > 0) { Console.WriteLine("[LOI] Bo van mau chua co su kien: " + string.Join(", ", missing)); return 1; }
        return 0;
    }

    /// <summary>
    /// Mọi loại sự kiện + mọi mã bảng tin phải xuất hiện ít nhất một lần trong bộ ván mẫu.
    /// Trừ MiniAllJailed: theo luật hiện tại không thể xảy ra (người mở minigame — rút bài hoặc mua Chợ đen — luôn
    /// đang không ở tù, vì án tù chỉ có hiệu lực từ đầu vòng sau), nhánh đó trong lõi chỉ để phòng xa.
    /// </summary>
    static IEnumerable<string> AllEventTypes() =>
        typeof(MatchEvent).Assembly.GetTypes().Where(t => t.IsSubclassOf(typeof(MatchEvent)) && !t.IsAbstract).Select(t => t.Name)
            .Concat(Enum.GetNames(typeof(NoticeCode)).Where(n => n != nameof(NoticeCode.MiniAllJailed)).Select(n => "Notice." + n));

    /// <summary>Giá trị mẫu của máy ngẫu nhiên: lệch ở đây thì mọi ván đều lệch — kiểm riêng để chỉ đúng chỗ.</summary>
    static void WriteRngVectors(string path)
    {
        var sb = new StringBuilder("{\"nextUInt\":[");
        uint[] seeds = { 0u, 1u, 12345u, 0xFFFFFFFFu, 2654435761u, 0x80000000u };
        for (int i = 0; i < seeds.Length; i++)
        {
            var r = new Rng(seeds[i]);
            if (i > 0) sb.Append(',');
            sb.Append("{\"seed\":").Append(seeds[i].ToString(Inv)).Append(",\"values\":[");
            for (int k = 0; k < 12; k++) { if (k > 0) sb.Append(','); sb.Append(r.NextUInt().ToString(Inv)); }
            sb.Append("]}");
        }
        sb.Append("],\"next\":[");
        int[] ns = { 0, 1, 2, 6, 7, 88, 100, int.MaxValue };
        for (int i = 0; i < ns.Length; i++)
        {
            var r = new Rng(424242u);
            if (i > 0) sb.Append(',');
            sb.Append("{\"seed\":424242,\"n\":").Append(ns[i].ToString(Inv)).Append(",\"values\":[");
            for (int k = 0; k < 12; k++) { if (k > 0) sb.Append(','); sb.Append(r.Next(ns[i]).ToString(Inv)); }
            sb.Append("]}");
        }
        sb.Append("],\"derive\":[");
        (uint seed, uint salt)[] pairs = { (0u, 0u), (1u, 0xB07u), (12345u, 0xB07u), (0xFFFFFFFFu, 0xFFFFFFFFu), (2654435761u, 7u) };
        for (int i = 0; i < pairs.Length; i++)
        {
            if (i > 0) sb.Append(',');
            sb.Append("{\"seed\":").Append(pairs[i].seed.ToString(Inv)).Append(",\"salt\":").Append(pairs[i].salt.ToString(Inv))
              .Append(",\"value\":").Append(Rng.Derive(pairs[i].seed, pairs[i].salt).ToString(Inv)).Append('}');
        }
        sb.Append("]}\n");
        File.WriteAllText(path, sb.ToString(), new UTF8Encoding(false));
    }

    static void WriteGz(string path, string text)
    {
        using var fs = File.Create(path);
        // Không ghi tên file / giờ vào đầu gzip → cùng nội dung thì cùng byte (git không báo đổi giả).
        using var gz = new GZipStream(fs, CompressionLevel.Optimal);
        var bytes = new UTF8Encoding(false).GetBytes(text);
        gz.Write(bytes, 0, bytes.Length);
    }

    static int Dump(string set, int i, string dir)
    {
        var m = Build(set, i, new Dictionary<string, int>());
        var sb = new StringBuilder();
        WriteMatch(sb, m);
        Console.WriteLine(sb.ToString().Replace("{\"p\":", "\n  {\"p\":"));
        return 0;
    }

    static void WriteMatch(StringBuilder sb, Match m)
    {
        var s = m.engine.State;
        sb.Append("{\"name\":"); Str(sb, m.name);
        sb.Append(",\"botSeed\":").Append(m.botSeed.ToString(Inv));
        sb.Append(",\"config\":"); WriteValue(sb, m.config);
        sb.Append(",\"start\":"); WriteList(sb, m.start);
        sb.Append(",\"steps\":[");
        for (int i = 0; i < m.steps.Count; i++)
        {
            var st = m.steps[i];
            if (i > 0) sb.Append(',');
            sb.Append("{\"p\":"); WriteValue(sb, st.pending);
            sb.Append(",\"bot\":"); WriteValue(sb, st.bot);
            if (st.bad.Count > 0) { sb.Append(",\"bad\":"); WriteBad(sb, st.bad); }
            sb.Append(",\"cmd\":"); WriteValue(sb, st.cmd);
            sb.Append(",\"ev\":"); WriteList(sb, st.events);
            sb.Append('}');
        }
        sb.Append("],\"afterOver\":"); WriteBad(sb, m.afterOver);
        sb.Append(",\"final\":{\"pending\":"); WriteValue(sb, m.engine.Pending);
        sb.Append(",\"round\":").Append(s.round);
        sb.Append(",\"turnIndex\":").Append(s.turnIndex);
        sb.Append(",\"winner\":").Append(s.winner);
        sb.Append(",\"drawPile\":"); WriteValue(sb, s.drawPile);
        sb.Append(",\"discardPile\":"); WriteValue(sb, s.discardPile);
        sb.Append(",\"players\":[");
        for (int i = 0; i < s.players.Count; i++)
        {
            var p = s.players[i];
            if (i > 0) sb.Append(',');
            sb.Append("{\"id\":").Append(p.id).Append(",\"coins\":").Append(p.coins).Append(",\"relics\":");
            WriteValue(sb, p.relics);
            sb.Append(",\"status\":"); WriteValue(sb, p.Status());
            sb.Append('}');
        }
        sb.Append("]}}");
    }

    static void WriteBad(StringBuilder sb, List<(Command cmd, string err)> bad)
    {
        sb.Append('[');
        for (int i = 0; i < bad.Count; i++)
        {
            if (i > 0) sb.Append(',');
            sb.Append("{\"cmd\":"); WriteValue(sb, bad[i].cmd);
            sb.Append(",\"err\":"); Str(sb, bad[i].err);
            sb.Append('}');
        }
        sb.Append(']');
    }

    static void WriteList(StringBuilder sb, List<MatchEvent> evs)
    {
        sb.Append('[');
        for (int i = 0; i < evs.Count; i++) { if (i > 0) sb.Append(','); WriteValue(sb, evs[i]); }
        sb.Append(']');
    }

    // ---------- JSON tối giản (không cần thư viện) ----------

    static void WriteValue(StringBuilder sb, object v)
    {
        switch (v)
        {
            case null: sb.Append("null"); return;
            case string s: Str(sb, s); return;
            case bool b: sb.Append(b ? "true" : "false"); return;
            case int i: sb.Append(i.ToString(Inv)); return;
            case uint u: sb.Append(u.ToString(Inv)); return;
            case float f: sb.Append(f.ToString("R", Inv)); return;
            case Enum e: Str(sb, e.ToString()); return;
            case System.Collections.IEnumerable list:
            {
                sb.Append('[');
                bool first = true;
                foreach (var x in list) { if (!first) sb.Append(','); first = false; WriteValue(sb, x); }
                sb.Append(']');
                return;
            }
        }
        // Đối tượng: mọi field public theo thứ tự khai báo; sự kiện có thêm "type" = tên lớp.
        // MinigameStarted có field tên `type` (loại minigame) — trùng khoá đó, nên ghi thành "minigameType".
        sb.Append('{');
        bool firstField = true;
        bool isEvent = v is MatchEvent;
        if (isEvent) { sb.Append("\"type\":"); Str(sb, v.GetType().Name); firstField = false; }
        foreach (var f in v.GetType().GetFields(BindingFlags.Public | BindingFlags.Instance).OrderBy(f => f.MetadataToken))
        {
            if (!firstField) sb.Append(',');
            firstField = false;
            Str(sb, isEvent && f.Name == "type" ? "minigameType" : f.Name);
            sb.Append(':');
            WriteValue(sb, f.GetValue(v));
        }
        sb.Append('}');
    }

    static void Str(StringBuilder sb, string s)
    {
        sb.Append('"');
        foreach (char c in s)
        {
            switch (c)
            {
                case '"': sb.Append("\\\""); break;
                case '\\': sb.Append("\\\\"); break;
                case '\n': sb.Append("\\n"); break;
                case '\r': sb.Append("\\r"); break;
                case '\t': sb.Append("\\t"); break;
                default:
                    if (c < 0x20) sb.Append("\\u").Append(((int)c).ToString("x4", Inv));
                    else sb.Append(c);
                    break;
            }
        }
        sb.Append('"');
    }
}
