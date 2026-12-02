using System;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using UnityEngine;
using Coinpybara.Online;
using Coinpybara.Rules;

namespace Coinpybara.Net
{
    /// <summary>Lõi đang chờ gì (tin 'state' / 'ev'), đã đổi sang ghế Unity.</summary>
    public sealed class NetTurn
    {
        public Pending pending;
        /// <summary>Mình quyết định (ghế Unity 0, máy chủ chờ người thật). false = người khác / bot / máy chủ làm hộ.</summary>
        public bool mine;
        /// <summary>Hạn chót theo OnlineRunner.Now; &lt; 0 = không có hạn chót ở máy chủ (ván một người, bot).</summary>
        public float deadlineAt = -1f;
    }

    /// <summary>Ván một người: một lần bot quyết định (đã đổi ghế) — Unity diễn cảnh bot nghĩ trước sự kiện số <see cref="at"/>.</summary>
    public sealed class NetAsk
    {
        public int at;
        public Pending pending;
        public Command cmd;
    }

    /// <summary>
    /// Một ván trên máy chủ (WebSocket /v1/matches/{id}) — dùng cho cả ván online lẫn ván một người.
    /// Giữ mọi sự kiện đã nhận (số thứ tự = số máy chủ), chỗ đang chờ, bốc thẻ, ảnh chụp hiện trạng, kết quả.
    /// Rớt mạng thì tự nối lại (1 → 2 → 4 → … 10 s); nối lại máy chủ gửi 'state' đủ sự kiện nên không lỡ gì.
    /// </summary>
    public sealed class MatchSession : IDisposable
    {
        /// <summary>
        /// Câu trong hộp "VÁN ĐÃ KẾT THÚC" khi máy chủ báo 'outdated' (máy chủ vừa cập nhật — mỗi lần deploy xoá ván dở, không
        /// ghi nhận: user chốt 30/11/2026, Đợt 3) — trong ván (GameManager) và ở màn Loading (vào lại ván đã bị xoá).
        /// </summary>
        public const string OutdatedText = "Ván đã kết thúc do máy chủ vừa cập nhật.";

        public readonly MatchInfo info;
        /// <summary>Đổi ghế máy chủ ↔ ghế Unity. Mở ván chưa biết danh sách người (màn Hướng dẫn mở từ màn Loading) thì
        /// dựng lúc nhận tin 'state' đầu tiên, cùng lúc điền <see cref="MatchInfo.players"/>.</summary>
        public SeatMap map { get; private set; }

        /// <summary>Mọi sự kiện từ đầu ván (đã đổi ghế), vị trí = số thứ tự bên máy chủ.</summary>
        public readonly List<MatchEvent> events = new List<MatchEvent>();
        /// <summary>
        /// Lúc từng sự kiện về tới máy (OnlineRunner.Now), cùng vị trí với <see cref="events"/> — GameManager so để biết đang phát
        /// trễ máy chủ bao lâu (dựng lại bàn khi trễ quá xa).
        /// </summary>
        public readonly List<float> eventArrivedAt = new List<float>();
        public NetTurn turn;
        /// <summary>Bốc thẻ (DrawView của máy chủ, picks/first/order đã đổi sang vị trí vòng bàn: 0 = mình).</summary>
        public JObject draw;
        /// <summary>Ảnh chụp hiện trạng ở tin 'state' gần nhất (đã đổi ghế); null nếu chưa có lõi luật.</summary>
        public JObject snapshot;
        /// <summary>Xu / bảo vật / trạng thái từng ghế lúc mở ván (đã đổi ghế); null nếu chưa có lõi luật.</summary>
        public JArray start;
        /// <summary>Ván một người: mọi lần bot quyết định, theo thứ tự (ván online: rỗng — máy chủ đã giãn nhịp sẵn).</summary>
        public readonly List<NetAsk> asks = new List<NetAsk>();
        public JObject result;
        public bool HasState { get; private set; }
        public bool Connected => socket != null && socket.IsOpen;
        /// <summary>
        /// Đang mất kết nối: lần nối gần nhất hỏng, kể cả khi CHƯA nối được lần nào (30/11/2026). Khác <c>!Connected</c>:
        /// lúc đang nối lần đầu thì Connected = false mà Lost cũng false — không báo "Đang kết nối lại…" oan.
        /// Bên nghe ConnectionChanged đăng ký muộn (sau hàm dựng) thì đọc thuộc tính này ngay khi đăng ký.
        /// </summary>
        public bool Lost => up == false;
        /// <summary>Đang chờ máy chủ xác nhận Rời ván (<see cref="LeftConfirmed"/>).</summary>
        public bool Leaving { get; private set; }
        public int PingMs => socket?.PingMs ?? -1;
        /// <summary>Máy chủ báo ván không còn (outdated / notFound / notInMatch) — mã lỗi.</summary>
        public string GoneCode { get; private set; }

        public event Action StateReceived;
        /// <summary>Có sự kiện mới (số thứ tự sự kiện đầu tiên mới).</summary>
        public event Action<int> EventsReceived;
        public event Action DrawStarted;
        /// <summary>(vị trí vòng bàn: 0 = mình, vị trí thẻ).</summary>
        public event Action<int, int> DrawPicked;
        public event Action DrawRevealed;
        public event Action Ended;
        /// <summary>(ghế Unity, đang kết nối, đã rời).</summary>
        public event Action<int, bool, bool> Presence;
        public event Action<string> Rejected;
        public event Action<bool> ConnectionChanged;
        public event Action<int> PingChanged;
        /// <summary>Ván không còn trên máy chủ (mã lỗi).</summary>
        public event Action<string> Gone;
        /// <summary>
        /// Máy chủ đã xác nhận mình rời ván (chỉ phiên mở bằng <c>leave: true</c>, một lần): presence của mình left = true,
        /// hoặc 'state' có ghế mình đã rời / có kết quả, hoặc 'over', hoặc ván không còn.
        /// </summary>
        public event Action LeftConfirmed;

        private ServerSocket socket;
        private bool disposed;
        /// <summary>Kết nối lần gần nhất: null = chưa biết (đang nối lần đầu), true = đã nối, false = hỏng.</summary>
        private bool? up;
        private float retry = 1f;
        private bool loadedPending;
        private bool leftConfirmed;

        /// <param name="leave">
        /// Phiên chỉ để Rời ván (NetMatchService.Leave, 30/11/2026): mỗi lần nối được là gửi 'leave', chờ máy chủ xác nhận
        /// (<see cref="LeftConfirmed"/>). Mở kết nối MỚI cho việc này nên không phụ thuộc kết nối cũ có thể đã chết ngầm.
        /// </param>
        public MatchSession(MatchInfo info, bool leave = false)
        {
            this.info = info;
            Leaving = leave;
            if (info.players.Count > 0) map = new SeatMap(info.players.Count, info.serverYou);
            Connect();
        }

        private void Connect()
        {
            socket?.Dispose();
            var sock = socket = new ServerSocket();
            socket.Opened += () =>
            {
                retry = 1f;
                if (up != true) { up = true; ConnectionChanged?.Invoke(true); }
                if (loadedPending) sock.Send(new { t = "loaded" });
                if (Leaving && !leftConfirmed) sock.Send(new { t = "leave" });
            };
            socket.Message += OnMessage;
            socket.Closed += OnClosed;
            socket.PingChanged += ms => PingChanged?.Invoke(ms);
            socket.Open($"/v1/matches/{info.matchId}");
        }

        private void OnClosed(int code, string reason)
        {
            if (disposed || GoneCode != null) return;
            // Cả lần nối đầu hỏng cũng báo (trước đây chỉ báo khi đã từng nối được → Loading đứng 80% / sân trống không chữ).
            if (up != false) { up = false; ConnectionChanged?.Invoke(false); }
            Debug.LogWarning($"[Ván] Mất kết nối ({code} {reason}) — nối lại sau {retry:0} s.");
            float wait = retry;
            retry = Mathf.Min(10f, retry * 2f);
            OnlineRunner.After(wait, () => { if (!disposed && GoneCode == null) Connect(); });
        }

        private void OnMessage(string text)
        {
            var m = NetJson.Parse(text);
            if (m == null) return;
            string kind = (string)m["t"];
            if (map == null)
            {
                // Máy chủ luôn gửi 'state' đầu tiên khi nối; chưa có thì chưa đổi ghế được.
                if (kind == "state") AdoptSeats(m);
                else if (kind != "error") return;
            }
            switch (kind)
            {
                case "state":
                {
                    events.Clear();
                    events.AddRange(NetJson.Events(m["events"], map));
                    eventArrivedAt.Clear();
                    for (int i = 0; i < events.Count; i++) eventArrivedAt.Add(OnlineRunner.Now);
                    draw = MapDraw(m["draw"] as JObject, m["serverTime"]);
                    snapshot = MapSnapshot(m["snapshot"] as JObject);
                    start = MapPlayers(m["start"] as JArray);
                    asks.Clear();
                    AddAsks(m["asks"]);
                    turn = Turn(m["turn"], m["serverTime"]);
                    result = m["result"] as JObject;
                    HasState = true;
                    StateReceived?.Invoke();
                    if (result != null) Ended?.Invoke();
                    if (Leaving && (result != null || SeatLeft(m))) ConfirmLeft();
                    return;
                }
                case "ev":
                {
                    int from = NetJson.Int(m["from"]);
                    var list = NetJson.Events(m["events"], map);
                    // Chỉ nhận phần chưa có (tin cũ tới muộn sau khi 'state' đã đủ thì bỏ).
                    int skip = Math.Max(0, events.Count - from);
                    if (from > events.Count) Debug.LogWarning($"[Ván] Hụt sự kiện {events.Count}..{from - 1} — chờ máy chủ gửi lại khi nối lại.");
                    int first = events.Count;
                    for (int i = skip; i < list.Count; i++) { events.Add(list[i]); eventArrivedAt.Add(OnlineRunner.Now); }
                    AddAsks(m["asks"]);
                    turn = Turn(m["turn"], m["serverTime"]);
                    EventsReceived?.Invoke(first);
                    return;
                }
                case "draw":
                    draw = MapDraw(m["draw"] as JObject, m["serverTime"]);
                    DrawStarted?.Invoke();
                    return;
                case "drawPick":
                {
                    int ring = map.RingIndex(NetJson.Int(m["seat"]));
                    int slot = NetJson.Int(m["slot"]);
                    if (draw?["picks"] is JArray picks && ring < picks.Count) picks[ring] = slot;
                    DrawPicked?.Invoke(ring, slot);
                    return;
                }
                case "drawReveal":
                    draw = MapDraw(m["draw"] as JObject, m["serverTime"]);
                    DrawRevealed?.Invoke();
                    return;
                case "over":
                    result = m["result"] as JObject;
                    Ended?.Invoke();
                    if (Leaving) ConfirmLeft();
                    return;
                case "presence":
                {
                    int seat = map.ToUnity(NetJson.Int(m["seat"]));
                    bool left = (bool?)m["left"] ?? false;
                    Presence?.Invoke(seat, (bool?)m["online"] ?? false, left);
                    if (Leaving && left && seat == 0) ConfirmLeft();
                    return;
                }
                case "reject":
                    Debug.LogWarning($"[Ván] Máy chủ từ chối lệnh: {(string)m["error"]}");
                    Rejected?.Invoke((string)m["error"]);
                    return;
                case "error":
                    GoneCode = (string)m["code"] ?? "error";
                    Debug.LogWarning($"[Ván] Máy chủ báo: {(string)m["message"]} ({GoneCode})");
                    Gone?.Invoke(GoneCode);
                    // Ván không còn: máy chủ đã gỡ "ván đang chơi" (hoặc mình không ở ván này) — không còn gì để rời.
                    if (Leaving) ConfirmLeft();
                    return;
            }
        }

        /// <summary>Tin 'state': ghế của mình (trường you) đã rời ván.</summary>
        private static bool SeatLeft(JObject m)
        {
            int you = NetJson.Int(m["you"], -1);
            if (!(m["seats"] is JArray seats)) return false;
            foreach (var s in seats)
                if (s is JObject o && NetJson.Int(o["seat"], -1) == you) return (bool?)o["left"] ?? false;
            return false;
        }

        private void ConfirmLeft()
        {
            if (disposed || leftConfirmed) return;
            leftConfirmed = true;
            Debug.Log("[Ván] Máy chủ đã xác nhận Rời ván.");
            LeftConfirmed?.Invoke();
        }

        /// <summary>
        /// Danh sách người lấy từ tin 'state' (trường seats, you): theo vòng bàn từ mình như MatchInfo.players. Chỉ id + bot —
        /// như SoloMatch dựng trước đây (tên bot GameManager tự đặt như ván offline).
        /// </summary>
        private void AdoptSeats(JObject m)
        {
            var seats = m["seats"] as JArray;
            int n = seats?.Count ?? 0;
            int you = NetJson.Int(m["you"]);
            info.serverYou = you;
            info.players.Clear();
            for (int k = 0; k < n; k++)
            {
                var p = seats[(you + k) % n]?["player"];
                info.players.Add(new OnlinePlayer { id = (string)p?["id"], isBot = (bool?)p?["isBot"] ?? false, ready = true });
            }
            map = new SeatMap(n, you);
        }

        private NetTurn Turn(JToken t, JToken serverTime)
        {
            if (!(t is JObject o)) return null;
            var p = NetJson.Pending(o["pending"], map);
            if (p == null) return null;
            float left = NetParse.SecondsUntil(o["deadline"], serverTime);
            return new NetTurn
            {
                pending = p,
                mine = (string)o["by"] == "human" && p.player == 0,
                deadlineAt = left >= 0f ? OnlineRunner.Now + left : -1f,
            };
        }

        /// <summary>picks (theo ghế máy chủ) → theo vị trí vòng bàn; first → vị trí vòng bàn.</summary>
        private JObject MapDraw(JObject d, JToken serverTime)
        {
            if (d == null) return null;
            var c = (JObject)d.DeepClone();
            if (d["picks"] is JArray picks)
            {
                var byRing = new JArray(new object[picks.Count]);
                for (int s = 0; s < picks.Count; s++) byRing[map.RingIndex(s)] = picks[s];
                c["picks"] = byRing;
            }
            if (d["first"] != null && d["first"].Type == JTokenType.Integer) c["first"] = map.RingIndex((int)d["first"]);
            // Hạn chót theo đồng hồ máy mình (OnlineRunner.Now), tính từ giờ máy chủ của cùng tin nhắn.
            c["deadlineAt"] = OnlineRunner.Now + NetParse.SecondsUntil(d["deadline"], serverTime);
            return c;
        }

        private JObject MapSnapshot(JObject s)
        {
            if (s == null) return null;
            var c = (JObject)s.DeepClone();
            if (c["turnPlayer"]?.Type == JTokenType.Integer) c["turnPlayer"] = map.ToUnity((int)c["turnPlayer"]);
            if (c["winner"]?.Type == JTokenType.Integer) c["winner"] = map.ToUnity((int)c["winner"]);
            if (c["auction"] is JObject a && a["highest"]?.Type == JTokenType.Integer) a["highest"] = map.ToUnity((int)a["highest"]);
            c["players"] = MapPlayers(c["players"] as JArray);
            return c;
        }

        /// <summary>Danh sách ghế (snapshot.players / start): đổi trường seat sang ghế Unity.</summary>
        private JArray MapPlayers(JArray ps)
        {
            if (ps == null) return null;
            var c = (JArray)ps.DeepClone();
            foreach (var p in c)
                if (p is JObject po && po["seat"]?.Type == JTokenType.Integer) po["seat"] = map.ToUnity((int)po["seat"]);
            return c;
        }

        /// <summary>Thêm các lần bot quyết định chưa có (tin 'ev' gửi lại cả lần nằm đúng ở mốc from).</summary>
        private void AddAsks(JToken arr)
        {
            if (!(arr is JArray a)) return;
            foreach (var t in a)
            {
                if (!(t is JObject o)) continue;
                var ask = new NetAsk
                {
                    at = NetJson.Int(o["at"]),
                    pending = NetJson.Pending(o["pending"], map),
                    cmd = NetJson.ReadCommand(o["cmd"], map),
                };
                if (ask.pending == null) continue;
                if (asks.Exists(x => x.at == ask.at && x.cmd.player == ask.cmd.player && x.pending.kind == ask.pending.kind)) continue;
                asks.Add(ask);
            }
        }

        // ---------- Gửi ----------

        /// <summary>Đã load xong scene ván (thanh Loading đang dừng ở 80%). Chưa kết nối thì gửi ngay khi kết nối được.</summary>
        public void SendLoaded()
        {
            loadedPending = true;
            if (Connected) socket.Send(new { t = "loaded" });
        }

        public void Pick(int slot) => socket?.Send(new { t = "pick", slot });

        public void Submit(Command cmd)
        {
            // Đang rớt mạng: lệnh không đi được. Nối lại xong máy chủ gửi 'state' → GameManager hỏi lại chỗ đang chờ.
            if (!Connected)
            {
                Debug.LogWarning($"[Ván] Mất kết nối — lệnh {cmd.kind} chưa gửi được, nối lại xong sẽ hỏi lại.");
                return;
            }
            socket.Send(new JObject { ["t"] = "cmd", ["cmd"] = NetJson.Command(cmd, map) });
        }

        /// <summary>
        /// Gửi Rời ván rồi thôi, không chờ trả lời — chỉ cho ván một người (máy chủ xoá ván, không gửi xác nhận). Ván online
        /// rời qua NetMatchService.Leave (phiên mới <c>leave: true</c>, chờ máy chủ xác nhận).
        /// </summary>
        /// <summary>
        /// Rời ván. Kết nối ván chưa mở / đang nối lại thì gửi bằng HTTP POST /v1/matches/{id}/leave (rà lỗi 02/12 #41 — trước
        /// đây tin bị bỏ, ván Chơi với máy mồ côi chạy hết vòng đời trên máy chủ).
        /// </summary>
        public void Leave()
        {
            if (socket != null && socket.IsOpen) { socket.Send(new { t = "leave" }); return; }
            string id = info?.matchId;
            if (string.IsNullOrEmpty(id)) return;
            ServerHttp.Post($"/v1/matches/{id}/leave", null, (code, _) =>
            {
                if (code != 200) UnityEngine.Debug.LogWarning($"[Ván] Rời ván {id} bằng HTTP: mã {code} — {ServerConfig.Label}");
            });
        }

        public void Dispose()
        {
            disposed = true;
            var s = socket;
            socket = null;
            // Gửi nốt tin cuối (leave) rồi mới đóng.
            OnlineRunner.After(0.3f, () => s?.Dispose());
        }
    }
}
