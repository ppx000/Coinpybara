using System;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using UnityEngine;
using Coinpybara.Net;

namespace Coinpybara.Profile
{
    /// <summary>Một người trong ván đã xong (Server/worker/src/game/history.ts HistoryPlayer).</summary>
    public sealed class MatchHistoryPlayer
    {
        public int seat;
        public string name;
        /// <summary>Hạng 1..n.</summary>
        public int rank;
        public int coins;
    }

    /// <summary>Một ván trong Lịch sử đấu (K33) — theo hạng 1..n.</summary>
    public sealed class MatchHistoryEntry
    {
        public string matchId;
        /// <summary>Lúc ván xong, giờ máy chủ (mili giây từ 1970).</summary>
        public long endedAt;
        public bool solo;
        public int you;
        public List<MatchHistoryPlayer> players = new List<MatchHistoryPlayer>();

        public DateTime LocalTime => DateTimeOffset.FromUnixTimeMilliseconds(endedAt).ToLocalTime().DateTime;

        /// <summary>Hạng của người xem (0 nếu không thấy ghế — dữ liệu hỏng).</summary>
        public int MyRank
        {
            get
            {
                foreach (var p in players) if (p.seat == you) return p.rank;
                return 0;
            }
        }
    }

    /// <summary>
    /// Lịch sử đấu (K33, 03/12/2026): GET /v1/history (Server/worker/src/game/history.ts) trả tối đa 20 ván gần nhất của chính
    /// người chơi, mới → cũ. Máy chủ ghi cả ván xong lúc người chơi vắng mặt. Không lưu trên máy, không có đường dự phòng —
    /// lỗi thì báo lỗi để người chơi thử lại.
    /// </summary>
    public static class MatchHistoryService
    {
        private const string Path = "/v1/history";

        /// <summary>done(danh sách mới → cũ, có thể rỗng) khi thành công; done(null) khi lỗi (đã ghi log).</summary>
        public static void Fetch(Action<List<MatchHistoryEntry>> done)
        {
            ServerHttp.Get(Path, (code, reply) => done?.Invoke(Parse(code, reply)));
        }

        private static List<MatchHistoryEntry> Parse(long code, string reply)
        {
            if (code == 0) { Debug.LogWarning($"[Lịch sử đấu] Không kết nối được {ServerConfig.Label}."); return null; }
            if (code == ServerHttp.NoToken) { Debug.LogError("[Lịch sử đấu] Chưa đăng nhập nên không có vé để lấy lịch sử."); return null; }
            if (code == 404) { Debug.LogError($"[Lịch sử đấu] Máy chủ chưa có lệnh GET {Path} (404) — chưa deploy? {ServerConfig.Label}."); return null; }
            if (code != 200) { Debug.LogError($"[Lịch sử đấu] Máy chủ trả HTTP {code} — {reply}"); return null; }
            try
            {
                var o = JObject.Parse(reply);
                if (!(o["ok"] != null && o["ok"].Type == JTokenType.Boolean && (bool)o["ok"]) || !(o["entries"] is JArray arr))
                {
                    Debug.LogError($"[Lịch sử đấu] Máy chủ trả dữ liệu lạ — {reply}");
                    return null;
                }
                var list = new List<MatchHistoryEntry>();
                foreach (var e in arr)
                {
                    var entry = new MatchHistoryEntry
                    {
                        matchId = (string)e["matchId"],
                        endedAt = (long)e["endedAt"],
                        solo = (string)e["mode"] == "solo",
                        you = (int)e["you"],
                    };
                    foreach (var p in (JArray)e["players"])
                        entry.players.Add(new MatchHistoryPlayer
                        {
                            seat = (int)p["seat"], name = (string)p["name"], rank = (int)p["rank"],
                            coins = (int)p["coins"],
                        });
                    list.Add(entry);
                }
                return list;
            }
            catch (Exception ex)
            {
                Debug.LogError($"[Lịch sử đấu] Không đọc được dữ liệu máy chủ trả — {ex.Message}\n{reply}");
                return null;
            }
        }
    }
}
