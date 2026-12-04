using System;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;

namespace Coinpybara.Account
{
    /// <summary>Một dòng lịch sử Rung Cây trong state (mới nhất ở đầu). Dạng khớp GachaHistoryEntry của máy chủ.</summary>
    public sealed class GachaEntry
    {
        public int n;
        /// <summary>Tên GachaKind: LimitedNew, LimitedConverted, CharacterNew, CharacterConverted, Quyt.</summary>
        public string kind;
        public string itemId;
        public int quyt, tier;
        /// <summary>Giờ máy chủ lúc quay (ms từ 1970).</summary>
        public long at;

        public static GachaEntry Parse(JToken t) => new GachaEntry
        {
            n = (int)t["n"], kind = (string)t["kind"], itemId = (string)t["itemId"] ?? string.Empty,
            quyt = (int)t["quyt"], tier = (int)t["tier"], at = (long)t["at"],
        };
    }

    /// <summary>
    /// Bản chụp state của tài khoản do MÁY CHỦ giữ (Server/worker/src/game/economy/state.ts, kiểu PublicState). Chỉ đọc.
    /// Đọc tay từ JSON (không dùng ToObject) để khỏi phụ thuộc phản chiếu khi build IL2CPP. Thiếu / sai dạng trường nào thì ném
    /// lỗi — người gọi (<see cref="ServerState"/>) báo, không ghi gì.
    /// </summary>
    public sealed class PlayerState
    {
        public int rev;
        public int quyt, ngoc;
        /// <summary>Máy chủ đã tặng thư quà (chào mừng / liên kết) cho tài khoản này — mỗi tài khoản một lần trong đời.</summary>
        public bool giftGiven;
        public readonly HashSet<string> items = new HashSet<string>();
        public readonly HashSet<string> unseen = new HashSet<string>();
        public readonly HashSet<string> features = new HashSet<string>();
        /// <summary>Ô → id đồ đang dùng (Character, Dice, CardBack, CardFace, Outfit). Ô trống thì vắng.</summary>
        public readonly Dictionary<string, string> equipped = new Dictionary<string, string>();

        public readonly HashSet<int> completedLevels = new HashSet<int>();
        public readonly Dictionary<int, int> losses = new Dictionary<int, int>();

        public int dailyCount;
        public string dailyLast = string.Empty;

        public int gachaPity, gachaSpins;
        public readonly List<GachaEntry> gachaHistory = new List<GachaEntry>();
        public readonly HashSet<string> topUps = new HashSet<string>();

        public string questDay = string.Empty;
        /// <summary>Bộ đếm hôm nay / tích luỹ, theo TÊN QuestStat.</summary>
        public readonly Dictionary<string, int> questDaily = new Dictionary<string, int>();
        public readonly Dictionary<string, int> questTotal = new Dictionary<string, int>();
        public readonly HashSet<int> questChests = new HashSet<int>();
        public readonly HashSet<string> questClaimed = new HashSet<string>();

        public readonly Dictionary<string, int> achTiers = new Dictionary<string, int>();
        public readonly List<string> achRecent = new List<string>();
        public int achCoinsMax, achStreak, achStreakBest;
        public bool achFullSet;

        /// <summary>Hạng các ván Thường gần đây, ván cũ trước.</summary>
        public readonly List<int> recentRanks = new List<int>();
        public int statPlayed, statWins, statRelics, statAuctions;

        public static PlayerState Parse(JObject o)
        {
            if (o == null) throw new ArgumentNullException(nameof(o));
            var s = new PlayerState
            {
                rev = (int)o["rev"], quyt = (int)o["quyt"], ngoc = (int)o["ngoc"], giftGiven = (bool)o["giftGiven"],
            };
            Fill(s.items, o["items"]);
            Fill(s.unseen, o["unseen"]);
            Fill(s.features, o["features"]);
            foreach (var p in (JObject)o["equipped"]) s.equipped[p.Key] = (string)p.Value;

            var tut = (JObject)o["tutorial"];
            foreach (var t in (JArray)tut["completed"]) s.completedLevels.Add((int)t);
            foreach (var p in (JObject)tut["losses"]) s.losses[int.Parse(p.Key)] = (int)p.Value;

            var daily = (JObject)o["daily"];
            s.dailyCount = (int)daily["count"];
            s.dailyLast = (string)daily["last"] ?? string.Empty;

            var g = (JObject)o["gacha"];
            s.gachaPity = (int)g["pity"];
            s.gachaSpins = (int)g["spins"];
            foreach (var h in (JArray)g["history"]) s.gachaHistory.Add(GachaEntry.Parse(h));
            Fill(s.topUps, o["topUps"]);

            var q = (JObject)o["quest"];
            s.questDay = (string)q["day"] ?? string.Empty;
            Counts(s.questDaily, q["daily"]);
            Counts(s.questTotal, q["total"]);
            foreach (var c in (JArray)q["chests"]) s.questChests.Add((int)c);
            Fill(s.questClaimed, q["claimed"]);

            var a = (JObject)o["ach"];
            Counts(s.achTiers, a["tiers"]);
            foreach (var r in (JArray)a["recent"]) s.achRecent.Add((string)r);
            s.achCoinsMax = (int)a["coinsMax"];
            s.achStreak = (int)a["streak"];
            s.achStreakBest = (int)a["streakBest"];
            s.achFullSet = (bool)a["fullset"];

            foreach (var r in (JArray)o["recentRanks"]) s.recentRanks.Add((int)r);
            var st = (JObject)o["stats"];
            s.statPlayed = (int)st["played"];
            s.statWins = (int)st["wins"];
            s.statRelics = (int)st["relics"];
            s.statAuctions = (int)st["auctions"];
            return s;
        }

        private static void Fill(HashSet<string> set, JToken arr)
        {
            foreach (var t in (JArray)arr) set.Add((string)t);
        }

        private static void Counts(Dictionary<string, int> dict, JToken obj)
        {
            foreach (var p in (JObject)obj) dict[p.Key] = (int)p.Value;
        }
    }
}
