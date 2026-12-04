using System;
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Coinpybara.Net
{
    /// <summary>Số liệu một món Cửa hàng trong cấu hình.</summary>
    public sealed class ItemCfg
    {
        public int price;
        /// <summary>Ẩn — cài sẵn trong app, chưa bán (bật trên trang quản trị).</summary>
        public bool hidden;
    }

    /// <summary>Một gói Nạp Ngọc trong cấu hình. <see cref="id"/> = "ngoc_" + số Ngọc GỐC của gói trong app (khoá cố định, đổi <see cref="ngoc"/> thì id không đổi).</summary>
    public sealed class TopUpCfg
    {
        public string id;
        public int ngoc;
        public bool firstTimeDouble;
    }

    /// <summary>Một mức Quýt của Rung Cây.</summary>
    public sealed class GachaTierCfg
    {
        public int amount;
        public float weight;
    }

    public sealed class ChestCfg
    {
        public int points;
        public int ngoc;
    }

    public sealed class QuestCfg
    {
        public int target;
        public int reward;
    }

    public sealed class AchievementCfg
    {
        public int[] targets;
        public int[] rewards;
    }

    /// <summary>
    /// Bản cấu hình tải về từ GET /v1/config (Docs/KeHoach_CauHinhMayChu.md, Phụ lục C) — chỉ phần SỐ LIỆU; hình, tên, thứ tự hiển thị
    /// vẫn nằm trong asset của app. Bất biến sau khi parse. Thiếu / sai kiểu một trường là lỗi (<see cref="FormatException"/> kèm đường dẫn
    /// trường), không đoán giá trị.
    /// </summary>
    public sealed class GameConfigData
    {
        public string version;

        // ---- Cửa hàng ----
        public readonly Dictionary<string, ItemCfg> items = new Dictionary<string, ItemCfg>();
        public string[] offerIds;
        public string offerStart;
        public int offerPeriodDays;
        public int[] dailyQuyt;
        public readonly List<TopUpCfg> topUps = new List<TopUpCfg>();

        // ---- Rung Cây ----
        public string gachaStart;
        public int gachaDays, gachaCostOne, gachaCostTen;
        public string limitedId;
        public float limitedWeight;
        public string[] commonIds;
        public float commonWeight;
        public GachaTierCfg[] quyt;
        public int pity, duplicateQuyt, limitedOwnedQuyt;

        // ---- Nhiệm vụ ----
        public int dailyPointsMax;
        public ChestCfg[] chests;
        public readonly Dictionary<string, QuestCfg> daily = new Dictionary<string, QuestCfg>();
        public readonly Dictionary<string, QuestCfg> journey = new Dictionary<string, QuestCfg>();

        // ---- Thành tựu ----
        public readonly Dictionary<string, AchievementCfg> achievements = new Dictionary<string, AchievementCfg>();

        // ---- Thưởng Quýt màn Hướng dẫn: màn → Quýt ----
        public readonly Dictionary<int, int> tutorialQuyt = new Dictionary<int, int>();

        /// <summary>Bản rỗng (chưa tải được): mọi tra cứu đều "không có". Chỉ để mã không văng lỗi khi đọc trước lúc có cấu hình.</summary>
        internal static GameConfigData Empty() => new GameConfigData
        {
            version = string.Empty, offerIds = new string[0], offerStart = string.Empty, dailyQuyt = new int[0],
            gachaStart = string.Empty, limitedId = string.Empty, commonIds = new string[0], quyt = new GachaTierCfg[0],
            chests = new ChestCfg[0],
        };

        // ============================================================
        //  PARSE
        // ============================================================

        /// <summary>Đọc thân trả lời GET /v1/config. Ném <see cref="FormatException"/> / <see cref="JsonException"/> nếu sai dạng.</summary>
        public static GameConfigData Parse(string text)
        {
            JObject o;
            // Không để Newtonsoft tự đổi chữ "2026-12-03" thành ngày giờ.
            using (var reader = new JsonTextReader(new StringReader(text ?? string.Empty)) { DateParseHandling = DateParseHandling.None })
                o = JObject.Load(reader);

            var c = new GameConfigData { version = Str(o, "version", "") };
            if (c.version.Length == 0) throw new FormatException("version: rỗng");

            var shop = Obj(o, "shop", "");
            foreach (var it in Arr(shop, "items", "shop"))
            {
                string at = "shop.items";
                string id = Str(it, "id", at);
                c.items[id] = new ItemCfg { price = Int(it, "price", at + "." + id), hidden = Bool(it, "hidden", at + "." + id) };
            }
            var offers = Obj(shop, "offers", "shop");
            c.offerIds = Strs(offers, "ids", "shop.offers");
            c.offerStart = Str(offers, "start", "shop.offers");
            c.offerPeriodDays = Int(offers, "periodDays", "shop.offers");
            c.dailyQuyt = Ints(shop, "dailyQuyt", "shop");
            foreach (var t in Arr(shop, "topUps", "shop"))
                c.topUps.Add(new TopUpCfg { id = Str(t, "id", "shop.topUps"), ngoc = Int(t, "ngoc", "shop.topUps"), firstTimeDouble = Bool(t, "firstTimeDouble", "shop.topUps") });

            var g = Obj(o, "gacha", "");
            c.gachaStart = Str(g, "start", "gacha");
            c.gachaDays = Int(g, "days", "gacha");
            c.gachaCostOne = Int(g, "costOne", "gacha");
            c.gachaCostTen = Int(g, "costTen", "gacha");
            var limited = Obj(g, "limited", "gacha");
            c.limitedId = Str(limited, "id", "gacha.limited");
            c.limitedWeight = Num(limited, "weight", "gacha.limited");
            var common = Obj(g, "common", "gacha");
            c.commonIds = Strs(common, "ids", "gacha.common");
            c.commonWeight = Num(common, "weight", "gacha.common");
            var tiers = new List<GachaTierCfg>();
            foreach (var t in Arr(g, "quyt", "gacha"))
                tiers.Add(new GachaTierCfg { amount = Int(t, "amount", "gacha.quyt"), weight = Num(t, "weight", "gacha.quyt") });
            c.quyt = tiers.ToArray();
            c.pity = Int(g, "pity", "gacha");
            c.duplicateQuyt = Int(g, "duplicateQuyt", "gacha");
            c.limitedOwnedQuyt = Int(g, "limitedOwnedQuyt", "gacha");

            var q = Obj(o, "quests", "");
            c.dailyPointsMax = Int(q, "dailyPointsMax", "quests");
            var chests = new List<ChestCfg>();
            foreach (var ch in Arr(q, "chests", "quests"))
                chests.Add(new ChestCfg { points = Int(ch, "points", "quests.chests"), ngoc = Int(ch, "ngoc", "quests.chests") });
            c.chests = chests.ToArray();
            ReadQuests(q, "daily", c.daily);
            ReadQuests(q, "journey", c.journey);

            foreach (var a in Arr(o, "achievements", ""))
            {
                string id = Str(a, "id", "achievements");
                c.achievements[id] = new AchievementCfg { targets = Ints(a, "targets", "achievements." + id), rewards = Ints(a, "rewards", "achievements." + id) };
            }

            foreach (var t in Arr(o, "tutorialQuyt", ""))
                c.tutorialQuyt[Int(t, "level", "tutorialQuyt")] = Int(t, "quyt", "tutorialQuyt");
            return c;
        }

        private static void ReadQuests(JObject quests, string name, Dictionary<string, QuestCfg> into)
        {
            foreach (var d in Arr(quests, name, "quests"))
            {
                string at = "quests." + name;
                string id = Str(d, "id", at);
                into[id] = new QuestCfg { target = Int(d, "target", at + "." + id), reward = Int(d, "reward", at + "." + id) };
            }
        }

        // ---------- Đọc từng kiểu, báo rõ đường dẫn khi sai ----------

        private static string Path(string at, string name) => at.Length == 0 ? name : at + "." + name;

        private static JToken Field(JObject o, string name, string at)
        {
            var t = o[name];
            if (t == null || t.Type == JTokenType.Null) throw new FormatException($"{Path(at, name)}: thiếu");
            return t;
        }

        private static JObject Obj(JObject o, string name, string at)
        {
            var t = Field(o, name, at);
            if (t.Type != JTokenType.Object) throw new FormatException($"{Path(at, name)}: phải là đối tượng");
            return (JObject)t;
        }

        private static IEnumerable<JObject> Arr(JObject o, string name, string at)
        {
            var t = Field(o, name, at);
            if (t.Type != JTokenType.Array) throw new FormatException($"{Path(at, name)}: phải là mảng");
            foreach (var e in (JArray)t)
            {
                if (e.Type != JTokenType.Object) throw new FormatException($"{Path(at, name)}: phần tử phải là đối tượng");
                yield return (JObject)e;
            }
        }

        private static string Str(JObject o, string name, string at)
        {
            var t = Field(o, name, at);
            if (t.Type != JTokenType.String) throw new FormatException($"{Path(at, name)}: phải là chữ");
            return (string)t;
        }

        private static int Int(JObject o, string name, string at)
        {
            var t = Field(o, name, at);
            if (t.Type != JTokenType.Integer) throw new FormatException($"{Path(at, name)}: phải là số nguyên");
            return (int)t;
        }

        private static float Num(JObject o, string name, string at)
        {
            var t = Field(o, name, at);
            if (t.Type != JTokenType.Integer && t.Type != JTokenType.Float) throw new FormatException($"{Path(at, name)}: phải là số");
            return (float)t;
        }

        private static bool Bool(JObject o, string name, string at)
        {
            var t = Field(o, name, at);
            if (t.Type != JTokenType.Boolean) throw new FormatException($"{Path(at, name)}: phải là đúng/sai");
            return (bool)t;
        }

        private static string[] Strs(JObject o, string name, string at)
        {
            var t = Field(o, name, at);
            if (t.Type != JTokenType.Array) throw new FormatException($"{Path(at, name)}: phải là mảng");
            var list = new List<string>();
            foreach (var e in (JArray)t)
            {
                if (e.Type != JTokenType.String) throw new FormatException($"{Path(at, name)}: phần tử phải là chữ");
                list.Add((string)e);
            }
            return list.ToArray();
        }

        private static int[] Ints(JObject o, string name, string at)
        {
            var t = Field(o, name, at);
            if (t.Type != JTokenType.Array) throw new FormatException($"{Path(at, name)}: phải là mảng");
            var list = new List<int>();
            foreach (var e in (JArray)t)
            {
                if (e.Type != JTokenType.Integer) throw new FormatException($"{Path(at, name)}: phần tử phải là số nguyên");
                list.Add((int)e);
            }
            return list.ToArray();
        }
    }
}
