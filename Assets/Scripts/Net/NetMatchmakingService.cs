using System;
using Newtonsoft.Json.Linq;
using UnityEngine;
using Coinpybara.Online;

namespace Coinpybara.Net
{
    /// <summary>
    /// Ghép bàn thật (WebSocket /v1/mm, Server/worker/src/game/matchmaker.ts) + khoá ghép trận (GET /v1/me).
    /// Thay bản giả LocalMatchmakingService (đợt 2, 29/11/2026).
    /// Mất kết nối lúc đang tìm: máy chủ huỷ vé → tự nối lại và xếp hàng lại. Lúc đang xác nhận: máy chủ giữ chỗ tới hết
    /// giờ rồi khoá → báo như bị đẩy ra (Expelled).
    /// </summary>
    public sealed class NetMatchmakingService : IMatchmakingService
    {
        private ServerSocket socket;
        private object firstMessage;
        private MatchTicket ticket;
        private MatchSeats seats;
        private MatchBan ban;
        private bool active, confirming, meReady, closingOnPurpose;
        private int round = 1;
        private float searchStartedAt, confirmEndsAt;
        private Action<MatchTicket> started;

        public NetMatchmakingService()
        {
            RefreshBan();
        }

        public MatchBan Ban => ban != null && ban.until > DateTime.Now ? ban : null;
        public bool Active => active;
        public MatchTicket Ticket => ticket;
        public MatchSeats Seats => seats;
        public bool Confirming => confirming;
        public int Round => round;
        public float SearchSeconds => active && !confirming ? Mathf.Max(0f, OnlineRunner.Now - searchStartedAt) : 0f;
        public float ConfirmSecondsLeft => confirming ? Mathf.Max(0f, confirmEndsAt - OnlineRunner.Now) : 0f;
        public bool MeReady => meReady;

        public event Action<MatchSeats> SeatsChanged;
        public event Action<float> ConfirmStarted;
        public event Action Requeued;
        public event Action<ExpelReason> Expelled;
        public event Action<MatchInfo> MatchReady;

        /// <summary>Hỏi máy chủ đang bị khoá ghép trận không (gọi lúc mở dịch vụ và sau mỗi lần bị khoá).</summary>
        public void RefreshBan()
        {
            ServerHttp.Get("/v1/me", (code, text) =>
            {
                if (code != 200) return;
                var o = NetJson.Parse(text);
                if (o != null) ban = NetParse.Ban(o["ban"]);
            });
        }

        public void Queue(int tableSize, Action<MatchTicket> onStarted)
        {
            started = onStarted;
            ticket = new MatchTicket { tableSize = tableSize, fromRoom = false };
            Open(new { t = "queue", size = tableSize });
        }

        public void Resume(MatchTicket t)
        {
            started = null;
            ticket = t;
            Open(new { t = "join", ticketId = t.ticketId });
        }

        private void Open(object first)
        {
            firstMessage = first;
            active = true;
            confirming = meReady = false;
            round = 1;
            searchStartedAt = OnlineRunner.Now;
            seats = null;
            closingOnPurpose = false;
            socket?.Dispose();
            socket = new ServerSocket();
            socket.Opened += () => socket.Send(firstMessage);
            socket.Message += OnMessage;
            socket.Closed += OnClosed;
            socket.Open("/v1/mm");
        }

        private void OnMessage(string text)
        {
            var m = NetJson.Parse(text);
            if (m == null) return;
            switch ((string)m["t"])
            {
                case "queued":
                {
                    var t = new MatchTicket { ticketId = (string)m["ticketId"], tableSize = NetJson.Int(m["tableSize"], 2), fromRoom = ticket?.fromRoom ?? false };
                    t.group.AddRange(NetParse.Players(m["group"]));
                    ticket = t;
                    var s = started;
                    started = null;
                    s?.Invoke(t);
                    return;
                }
                case "seats":
                    ReadSeats(m["seats"] as JObject);
                    return;
                case "requeued":
                    confirming = meReady = false;
                    Requeued?.Invoke();
                    return;
                case "expelled":
                    ban = NetParse.Ban(m["ban"]) ?? ban;
                    Stop();
                    Expelled?.Invoke(NetParse.Enum(m["reason"], ExpelReason.SelfNotReady));
                    return;
                case "banned":
                    ban = NetParse.Ban(m["ban"]);
                    Stop();
                    Expelled?.Invoke(ExpelReason.SelfNotReady);
                    return;
                case "cancelled":
                    Stop();
                    return;
                case "match":
                {
                    var info = NetParse.Match((string)m["matchId"], NetParse.Players(m["players"]), NetJson.Int(m["you"]));
                    Stop();
                    MatchReady?.Invoke(info);
                    return;
                }
                case "error":
                    Debug.LogWarning($"[Ghép bàn] Máy chủ báo: {(string)m["message"]}");
                    return;
            }
        }

        private void ReadSeats(JObject v)
        {
            if (v == null) return;
            var s = new MatchSeats { tableSize = NetJson.Int(v["tableSize"], 2) };
            if (v["seats"] is JArray arr) foreach (var p in arr) s.seats.Add(p.Type == JTokenType.Null ? null : NetParse.Player(p));
            seats = s;
            round = NetJson.Int(v["round"], 1);
            // Đã tìm được bao lâu: tính theo đồng hồ máy chủ trong cùng tin nhắn.
            long now = NetJson.Long(v["serverTime"]), startMs = NetJson.Long(v["searchStartedAt"], now);
            searchStartedAt = OnlineRunner.Now - Mathf.Max(0f, (now - startMs) / 1000f);
            bool nowConfirm = (string)v["phase"] == "confirm";
            if (nowConfirm)
            {
                confirmEndsAt = OnlineRunner.Now + NetParse.SecondsUntil(v["confirmDeadline"], v["serverTime"]);
                if (!confirming) { confirming = true; meReady = false; ConfirmStarted?.Invoke(ConfirmSecondsLeft); }
                var mine = s.seats.Find(p => p != null && p.id == ServerConfig.MyUid);
                if (mine != null) meReady = mine.ready;
            }
            else confirming = false;
            SeatsChanged?.Invoke(s);
        }

        private void OnClosed(int code, string reason)
        {
            if (closingOnPurpose || !active) return;
            if (confirming)
            {
                // Mất kết nối lúc xác nhận: máy chủ giữ chỗ tới hết giờ rồi tính một lần từ chối.
                Stop();
                RefreshBan();
                Expelled?.Invoke(ExpelReason.SelfNotReady);
                return;
            }
            Debug.LogWarning($"[Ghép bàn] Mất kết nối khi đang tìm ({code} {reason}) — nối lại và xếp hàng lại.");
            object again = ticket != null && ticket.fromRoom ? (object)new { t = "join", ticketId = ticket.ticketId } : new { t = "queue", size = ticket?.tableSize ?? 2 };
            OnlineRunner.After(2f, () => { if (active && !closingOnPurpose) Open(again); });
        }

        public void Cancel() => SendAndStop(new { t = "cancel" });
        public void Abandon() => SendAndStop(new { t = "abandon" });

        public void SetReady()
        {
            meReady = true;
            socket?.Send(new { t = "ready" });
        }

        private void SendAndStop(object msg)
        {
            socket?.Send(msg);
            Stop();
        }

        private void Stop()
        {
            active = confirming = false;
            closingOnPurpose = true;
            var s = socket;
            socket = null;
            OnlineRunner.After(0.3f, () => s?.Dispose());
        }
    }
}
