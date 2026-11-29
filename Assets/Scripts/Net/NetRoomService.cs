using System;
using Newtonsoft.Json.Linq;
using UnityEngine;
using Coinpybara.Online;

namespace Coinpybara.Net
{
    /// <summary>
    /// Phòng chờ thật (máy chủ: POST /v1/rooms + WebSocket /v1/rooms/{mã}, Server/worker/src/game/room.ts).
    /// Thay bản giả LocalRoomService (đợt 2, 29/11/2026). Mất kết nối giữa chừng thì tự vào lại phòng bằng mã.
    /// </summary>
    public sealed class NetRoomService : IRoomService
    {
        private ServerSocket socket;
        private Room room;
        private Action<Room> pendingCreate;
        private Action<JoinResult> pendingJoin;
        private bool leaving;

        public Room Current => room;
        public bool IsHost => room != null && room.hostId == ServerConfig.MyUid;

        public event Action<Room> Changed;
        public event Action<ChatLine> Chat;
        public event Action<RoomClosedReason> Closed;
        public event Action<MatchTicket> GoToMatchmaking;
        public event Action<MatchInfo> GoToMatch;

        public void Create(Action<Room> done)
        {
            ServerHttp.Post("/v1/rooms", null, (code, text) =>
            {
                string roomCode = code == 200 ? (string)NetJson.Parse(text)?["code"] : null;
                if (string.IsNullOrEmpty(roomCode))
                {
                    Debug.LogError($"[Phòng] Không mở được phòng ({code}) — {ServerConfig.Label}");
                    done?.Invoke(null);
                    return;
                }
                pendingCreate = done;
                Connect(roomCode);
            });
        }

        public void JoinByCode(string code, Action<JoinResult> done)
        {
            pendingJoin = done;
            Connect(code);
        }

        private void Connect(string code)
        {
            leaving = false;
            socket?.Dispose();
            socket = new ServerSocket();
            socket.Message += OnMessage;
            socket.Closed += OnClosed;
            socket.Open($"/v1/rooms/{code}");
        }

        private void OnMessage(string text)
        {
            var m = NetJson.Parse(text);
            if (m == null) return;
            switch ((string)m["t"])
            {
                case "joined":
                {
                    var r = NetParse.Enum(m["result"], JoinResult.NotFound);
                    if (r == JoinResult.Ok) return;   // chờ tin 'room' rồi mới báo xong
                    var d = pendingJoin;
                    pendingJoin = null;
                    if (pendingCreate != null) { var c = pendingCreate; pendingCreate = null; c(null); }
                    Drop();
                    d?.Invoke(r);
                    return;
                }
                case "room":
                    room = NetParse.Room(m["room"]);
                    if (pendingCreate != null) { var c = pendingCreate; pendingCreate = null; c(room); }
                    if (pendingJoin != null) { var d = pendingJoin; pendingJoin = null; d(JoinResult.Ok); }
                    Changed?.Invoke(room);
                    return;
                case "chat":
                    Chat?.Invoke(NetParse.Chat(m["line"]));
                    return;
                case "closed":
                    room = null;
                    Drop();
                    Closed?.Invoke(NetParse.Enum(m["reason"], RoomClosedReason.Timeout));
                    return;
                case "goMatchmaking":
                {
                    var t = new MatchTicket { ticketId = (string)m["ticketId"], tableSize = NetJson.Int(m["tableSize"], 2), fromRoom = true };
                    if (room != null) foreach (var p in room.players) t.group.Add(p.Copy());
                    GoToMatchmaking?.Invoke(t);
                    return;
                }
                case "goMatch":
                {
                    var info = NetParse.Match((string)m["matchId"], NetParse.Players(m["players"]), NetJson.Int(m["you"]));
                    room = null;
                    Drop();
                    GoToMatch?.Invoke(info);
                    return;
                }
                case "back":
                    Changed?.Invoke(room);
                    return;
                case "error":
                    Debug.LogWarning($"[Phòng] Máy chủ báo: {(string)m["message"]}");
                    return;
            }
        }

        private void OnClosed(int code, string reason)
        {
            if (pendingCreate != null || pendingJoin != null)
            {
                Debug.LogError($"[Phòng] Không vào được phòng ({code} {reason}) — {ServerConfig.Label}");
                var c = pendingCreate; pendingCreate = null;
                var j = pendingJoin; pendingJoin = null;
                c?.Invoke(null);
                j?.Invoke(JoinResult.NotFound);
                return;
            }
            // Rớt mạng giữa lúc ở phòng: vào lại bằng mã (máy chủ giữ chỗ trong lúc nhóm đang ghép bàn).
            if (room != null && !leaving)
            {
                string code2 = room.code;
                OnlineRunner.After(2f, () => { if (room != null && !leaving && room.code == code2) Connect(code2); });
            }
        }

        public void Leave()
        {
            leaving = true;
            socket?.Send(new { t = "leave" });
            room = null;
            var s = socket;
            socket = null;
            // Gửi xong mới đóng.
            OnlineRunner.After(0.3f, () => s?.Dispose());
        }

        private void Drop()
        {
            leaving = true;
            var s = socket;
            socket = null;
            OnlineRunner.After(0.1f, () => s?.Dispose());
        }

        public void SetSeatCount(int count) => socket?.Send(new { t = "seats", count });
        public void AddBot() => socket?.Send(new { t = "addBot" });
        public void RemoveBot(string botId) => socket?.Send(new { t = "removeBot", id = botId });
        public void Kick(string playerId) => socket?.Send(new { t = "kick", id = playerId });
        public void SetReady(bool ready) => socket?.Send(new { t = "ready", ready });
        public void SendChat(string text) => socket?.Send(new { t = "chat", text });
        public void Start() => socket?.Send(new { t = "start" });
        /// <summary>Máy chủ tự đưa cả phòng về (tin 'back') khi huỷ ghép — ở đây chỉ vẽ lại phòng.</summary>
        public void BackFromMatchmaking() => Changed?.Invoke(room);
    }
}
