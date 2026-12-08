using System;
using System.Collections.Generic;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using Newtonsoft.Json.Linq;
using UnityEngine;
using Coinpybara.Core;
using Coinpybara.Rules;

namespace Coinpybara.Net
{
    /// <summary>
    /// Đổi số ghế máy chủ ↔ ghế Unity. Máy chủ đánh số 0..n−1 theo vòng bàn, mình ngồi ghế <c>you</c>; Unity luôn để
    /// mình ở ghế 0 (dưới) và xếp người khác theo vòng bàn vào <see cref="MatchLayout.Seats"/>(n) — 2 người [0,2],
    /// 3 người [0,1,3], 4 người [0,1,2,3].
    /// </summary>
    public sealed class SeatMap
    {
        public readonly int count, you;
        private readonly List<int> unity;

        public SeatMap(int count, int you)
        {
            this.count = count;
            this.you = you;
            unity = MatchLayout.Seats(count);
        }

        /// <summary>Ghế máy chủ → ghế Unity. Số âm (−1 = không có ai) giữ nguyên.</summary>
        public int ToUnity(int s) => s < 0 || s >= count ? s : unity[((s - you) % count + count) % count];

        /// <summary>Ghế Unity → ghế máy chủ.</summary>
        public int ToServer(int u)
        {
            int k = unity.IndexOf(u);
            return k < 0 ? u : (k + you) % count;
        }

        /// <summary>Vị trí trong danh sách theo vòng bàn bắt đầu từ mình (k = 0 là mình) của một ghế máy chủ.</summary>
        public int RingIndex(int s) => ((s - you) % count + count) % count;
    }

    /// <summary>
    /// JSON giữa Unity và máy chủ (Server/worker/src/game/protocol.ts) bằng Newtonsoft. Sự kiện đọc theo trường
    /// <c>type</c> vào đúng lớp C# trong Coinpybara.Rules (tên lớp = tên loại sự kiện, tên trường giống hệt bản TS).
    /// Riêng MinigameStarted: JSON là <c>minigameType</c>, C# là <c>type</c>.
    /// Các trường mang số ghế đổi sang ghế Unity ngay lúc đọc (<see cref="SeatMap"/>), nên phần còn lại của game không
    /// phải biết máy chủ đánh số ghế thế nào.
    /// </summary>
    public static class NetJson
    {
        public static readonly JsonSerializer Serializer = JsonSerializer.Create(new JsonSerializerSettings
        {
            Converters = { new StringEnumConverter() },
            MissingMemberHandling = MissingMemberHandling.Ignore,
        });

        private static readonly Dictionary<string, Type> EventTypes = BuildEventTypes();

        private static Dictionary<string, Type> BuildEventTypes()
        {
            var d = new Dictionary<string, Type>();
            foreach (var t in typeof(MatchEvent).Assembly.GetTypes())
                if (!t.IsAbstract && typeof(MatchEvent).IsAssignableFrom(t) && t.Namespace == "Coinpybara.Rules")
                    d[t.Name] = t;
            return d;
        }

        /// <summary>Các khoá mang số ghế trong sự kiện (Notice: actor / target; −1 = không có).</summary>
        private static readonly HashSet<string> EventSeatKeys = new HashSet<string> { "player", "from", "to", "firstBidder", "highest", "actor", "target" };

        public static string Write(object o) => JsonConvert.SerializeObject(o, Formatting.None, new StringEnumConverter());

        public static JObject Parse(string text)
        {
            try { return JObject.Parse(text); }
            catch (Exception e)
            {
                Debug.LogError($"[Net] Tin nhắn không đọc được: {e.Message}\n{(text.Length > 300 ? text.Substring(0, 300) + "…" : text)}");
                return null;
            }
        }

        /// <summary>Một sự kiện (đã đổi ghế). Loại lạ thì báo lỗi, trả null.</summary>
        public static MatchEvent Event(JObject o, SeatMap map)
        {
            string type = (string)o["type"];
            if (type == null || !EventTypes.TryGetValue(type, out var t))
            {
                Debug.LogError($"[Net] Loại sự kiện lạ từ máy chủ: {type}");
                return null;
            }
            var c = (JObject)o.DeepClone();
            MapSeats(c, EventSeatKeys, map);
            c.Remove("type");
            if (type == "MinigameStarted" && c["minigameType"] != null)
            {
                c["type"] = c["minigameType"];
                c.Remove("minigameType");
            }
            // PairsDealt: số ghế nằm trong từng phần tử của mảng pairs (MapSeats chỉ đổi khoá cấp ngoài).
            if (type == "PairsDealt" && c["pairs"] is JArray pairs)
                foreach (var p in pairs) if (p is JObject po) MapSeats(po, EventSeatKeys, map);
            return (MatchEvent)c.ToObject(t, Serializer);
        }

        public static List<MatchEvent> Events(JToken arr, SeatMap map)
        {
            var list = new List<MatchEvent>();
            if (arr is JArray a)
                foreach (var e in a)
                    if (e is JObject o && Event(o, map) is MatchEvent ev) list.Add(ev);
            return list;
        }

        /// <summary>Chỗ lõi đang chờ (đã đổi ghế). Chọn đối thủ thì options là ghế; chọn bảo vật thì là số bảo vật — giữ nguyên.</summary>
        public static Pending Pending(JToken t, SeatMap map)
        {
            if (!(t is JObject o)) return null;
            var c = (JObject)o.DeepClone();
            MapSeats(c, new HashSet<string> { "player", "highest", "trayOwner" }, map);
            if ((string)c["kind"] == "ChooseOpponent" && c["options"] is JArray opts)
                for (int i = 0; i < opts.Count; i++) opts[i] = map.ToUnity((int)opts[i]);
            return c.ToObject<Pending>(Serializer);
        }

        /// <summary>Lệnh gửi máy chủ: đổi ghế đích (chọn đối thủ) về số ghế máy chủ.</summary>
        public static JObject Command(Command cmd, SeatMap map)
        {
            var o = JObject.FromObject(cmd, Serializer);
            o["player"] = map.ToServer(cmd.player);
            if (cmd.kind == CommandKind.ChooseOpponent) o["target"] = map.ToServer(cmd.target);
            return o;
        }

        /// <summary>Lệnh máy chủ gửi về (ván một người: lệnh của bot) → ghế Unity.</summary>
        public static Command ReadCommand(JToken t, SeatMap map)
        {
            if (!(t is JObject o)) return default;
            var cmd = o.ToObject<Command>(Serializer);
            cmd.player = map.ToUnity(cmd.player);
            if (cmd.kind == CommandKind.ChooseOpponent) cmd.target = map.ToUnity(cmd.target);
            return cmd;
        }

        private static void MapSeats(JObject o, HashSet<string> keys, SeatMap map)
        {
            foreach (var p in o.Properties())
                if (keys.Contains(p.Name) && p.Value.Type == JTokenType.Integer)
                    p.Value = map.ToUnity((int)p.Value);
        }

        public static int Int(JToken t, int fallback = 0) => t != null && t.Type == JTokenType.Integer ? (int)t : fallback;
        public static long Long(JToken t, long fallback = 0) => t != null && (t.Type == JTokenType.Integer || t.Type == JTokenType.Float) ? (long)t : fallback;
    }
}
