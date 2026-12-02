using System;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using Coinpybara.Online;

namespace Coinpybara.Net
{
    /// <summary>Đọc các kiểu dữ liệu chung của máy chủ (protocol.ts) sang kiểu Unity có sẵn (OnlineTypes).</summary>
    public static class NetParse
    {
        public static OnlinePlayer Player(JToken t) => t is JObject o ? o.ToObject<OnlinePlayer>(NetJson.Serializer) : null;

        public static List<OnlinePlayer> Players(JToken t)
        {
            var list = new List<OnlinePlayer>();
            if (t is JArray a) foreach (var p in a) list.Add(Player(p));
            return list;
        }

        /// <summary>
        /// Ván từ máy chủ (goMatch / match / resume): danh sách người theo ghế máy chủ + ghế của mình →
        /// MatchInfo của Unity (MÌNH ĐỨNG ĐẦU rồi theo vòng bàn), nhớ ghế máy chủ của mình để đổi số ghế.
        /// </summary>
        public static MatchInfo Match(string matchId, List<OnlinePlayer> bySeat, int you)
        {
            var m = new MatchInfo { matchId = matchId, serverYou = you };
            int n = bySeat.Count;
            for (int k = 0; k < n; k++) m.players.Add(bySeat[(you + k) % n]);
            return m;
        }

        public static Room Room(JToken t)
        {
            if (!(t is JObject o)) return null;
            var r = new Room { code = (string)o["code"], hostId = (string)o["hostId"], seatCount = NetJson.Int(o["seatCount"], 2) };
            r.players.AddRange(Players(o["players"]));
            return r;
        }

        public static ChatLine Chat(JToken t) => t is JObject o
            ? new ChatLine { whoId = (string)o["whoId"], who = (string)o["who"], text = (string)o["text"], system = (bool?)o["system"] ?? false }
            : null;

        public static MatchBan Ban(JToken t)
        {
            if (!(t is JObject o)) return null;
            long untilMs = NetJson.Long(o["until"]);
            return new MatchBan
            {
                level = NetJson.Int(o["level"], 1),
                untilMs = untilMs,
                until = DateTimeOffset.FromUnixTimeMilliseconds(untilMs).LocalDateTime,
            };
        }

        public static T Enum<T>(JToken t, T fallback) where T : struct =>
            t != null && System.Enum.TryParse((string)t, out T v) ? v : fallback;

        /// <summary>Giây còn lại tới một mốc giờ máy chủ (ms), tính theo serverTime của cùng tin nhắn.</summary>
        public static float SecondsUntil(JToken atMs, JToken serverTimeMs)
        {
            if (atMs == null || atMs.Type == JTokenType.Null) return -1f;
            long at = NetJson.Long(atMs), now = NetJson.Long(serverTimeMs, DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
            return Math.Max(0f, (at - now) / 1000f);
        }
    }
}
