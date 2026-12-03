using System;
using Newtonsoft.Json.Linq;
using UnityEngine;
using Coinpybara.Online;
using Coinpybara.Account;

namespace Coinpybara.Net
{
    /// <summary>
    /// Phòng chờ thật (máy chủ: WebSocket /v1/rooms/new để lập đội, /v1/rooms/{mã} để vào phòng — Server/worker/src/game/room.ts).
    /// Có từ đợt 2 (29/11/2026).
    ///   • Kết nối chính (<c>socket</c>): phòng đang ở. Mất kết nối giữa chừng thì 2 giây sau tự vào lại phòng bằng mã. Máy chủ
    ///     giữ ghế người rớt mạng tới khi phòng tự đóng (Đợt 3), nên vào lại thường được; bị từ chối (phòng không còn, hết
    ///     ghế, đã vào trận, bị mời ra lúc vắng) thì bỏ phòng (Current = null) và báo <see cref="Closed"/> (Lost / Kicked) để
    ///     Phòng chờ đóng hẳn, không đứng im với nút bấm không ăn.
    ///   • NHẬP MÃ BẠN BÈ (Đợt 3, 30/11/2026): thử mã trên kết nối THỨ HAI (<c>joinSocket</c>), phòng đang ở giữ nguyên. Chỉ khi
    ///     phòng mới trả 'joined' Ok + 'room' mới rời phòng cũ và chuyển sang phòng mới. Sai mã / hết ghế → báo lỗi, vẫn ở
    ///     phòng cũ; mất mạng → <see cref="JoinResult.NoConnection"/>; trùng mã phòng đang ở → <see cref="JoinResult.SameRoom"/>
    ///     (không nối gì — nối thì máy chủ coi như mình rời rồi vào lại). Phòng cũ đóng / vào trận / sang ghép bàn / bấm RỜI
    ///     PHÒNG giữa lúc thử thì bỏ lượt thử (phòng thử đã nhận mình thì rời luôn phòng đó).
    ///   • RỜI PHÒNG (lỗi soát #1, 30/11/2026): gửi bằng HTTP POST /v1/rooms/{mã}/leave (<see cref="SendLeave"/>), không gửi trên
    ///     kết nối phòng — kết nối đó có thể đang chờ nối lại / chết ngầm, mà đóng kết nối thì máy chủ giữ ghế (ghế ma).
    ///   • Mỗi kết nối chỉ được nghe khi còn là kết nối chính / kết nối đang thử: tin muộn và tin đóng của kết nối đã bỏ (còn
    ///     sống tới lúc lệnh rời có trả lời) bị bỏ qua — không thì tin đóng của phòng cũ làm máy nối lại phòng cũ.
    /// </summary>
    public sealed class NetRoomService : IRoomService
    {
        private ServerSocket socket;
        private Room room;
        private Action<Room> pendingCreate;
        private bool leaving;

        /// <summary>Kết nối đang thử mã phòng bạn (null = không thử).</summary>
        private ServerSocket joinSocket;
        private Action<JoinResult> pendingJoin;
        private string joinCode;
        /// <summary>Phòng đang thử đã nhận mình ('joined' Ok, chưa có tin 'room'): bỏ lượt thử thì phải rời phòng đó.</summary>
        private bool joinAccepted;

        /// <summary>Mã phòng đang chờ lệnh rời qua HTTP (<see cref="SendLeave"/>) — còn trong đây thì mất mạng gửi lại.</summary>
        private readonly System.Collections.Generic.HashSet<string> leavingCodes = new System.Collections.Generic.HashSet<string>();

        public Room Current => room;
        public bool IsHost => room != null && room.hostId == ServerConfig.MyUid;

        public event Action<Room> Changed;
        public event Action<ChatLine> Chat;
        public event Action<RoomClosedReason> Closed;
        public event Action<MatchTicket> GoToMatchmaking;
        public event Action<MatchInfo> GoToMatch;
        public event Action<string> Notice;

        /// <summary>
        /// Lập đội: một lần nối WebSocket /v1/rooms/new — máy chủ tạo phòng và cho mình vào luôn, mã phòng về trong tin 'room'
        /// (user chốt 29/11/2026; trước là POST /v1/rooms rồi mới nối, hai lượt đi-về ~1,6–1,9 s). Rớt mạng sau đó thì vào
        /// lại bằng mã như cũ.
        /// </summary>
        public void Create(Action<Room> done)
        {
            pendingCreate = done;
            Connect("new");
        }

        public void JoinByCode(string code, Action<JoinResult> done)
        {
            if (room != null && code == room.code)
            {
                done?.Invoke(JoinResult.SameRoom);
                return;
            }
            CancelJoin();
            // Vào lại đúng phòng vừa rời: thôi gửi lại lệnh rời phòng đó (kẻo lệnh muộn đá mình ra).
            leavingCodes.Remove(code);
            pendingJoin = done;
            joinCode = code;
            var s = NewSocket();
            joinSocket = s;
            s.Open($"/v1/rooms/{code}");
        }

        /// <summary>
        /// Kết nối mới, tin chia theo vai lúc tin tới: đang là kết nối chính → <see cref="OnMessage"/> / <see cref="OnClosed"/>;
        /// đang là kết nối thử → <see cref="OnJoinMessage"/> / <see cref="OnJoinClosed"/>; đã bỏ → bỏ qua. Kết nối thử vào được
        /// phòng thì thành kết nối chính, cùng các hàm nghe này.
        /// </summary>
        private ServerSocket NewSocket()
        {
            var s = new ServerSocket();
            s.Message += text =>
            {
                if (s == socket) OnMessage(text);
                else if (s == joinSocket) OnJoinMessage(text);
            };
            s.Closed += (c, r) =>
            {
                if (s == socket) OnClosed(c, r);
                else if (s == joinSocket) OnJoinClosed(c, r);
            };
            return s;
        }

        // ============================================================
        //  KẾT NỐI CHÍNH (phòng đang ở / lập đội / vào lại sau rớt mạng)
        // ============================================================

        private void Connect(string code)
        {
            leaving = false;
            socket?.Dispose();
            var s = NewSocket();
            socket = s;
            // rejoin=1: chỉ nối lại ghế của mình — đã rời phòng (lệnh rời bằng HTTP tới trước) thì máy chủ không cho vào lại như
            // người mới, không để lại "ghế ma" (rà lỗi 02/12 #49).
            s.Open($"/v1/rooms/{code}?rejoin=1");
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
                    if (pendingCreate != null)
                    {
                        var c = pendingCreate;
                        pendingCreate = null;
                        Drop();
                        c(null);
                        return;
                    }
                    // Vào lại phòng (sau rớt mạng) bị từ chối (Đợt 3, 30/11/2026): bỏ phòng, báo Closed để Phòng chờ đóng hẳn.
                    Debug.LogWarning($"[Phòng] Vào lại phòng {room?.code} bị từ chối ({r}) — đóng Phòng chờ.");
                    room = null;
                    Drop();
                    CancelJoin();
                    Closed?.Invoke(r == JoinResult.Kicked ? RoomClosedReason.Kicked : RoomClosedReason.Lost);
                    return;
                }
                case "room":
                    room = NetParse.Room(m["room"]);
                    if (pendingCreate != null) { var c = pendingCreate; pendingCreate = null; c(room); }
                    Changed?.Invoke(room);
                    return;
                case "chat":
                    Chat?.Invoke(NetParse.Chat(m["line"]));
                    return;
                case "closed":
                    room = null;
                    Drop();
                    CancelJoin();
                    Closed?.Invoke(NetParse.Enum(m["reason"], RoomClosedReason.Timeout));
                    return;
                case "goMatchmaking":
                {
                    CancelJoin();
                    var t = new MatchTicket { ticketId = (string)m["ticketId"], tableSize = NetJson.Int(m["tableSize"], 2), fromRoom = true };
                    if (room != null) foreach (var p in room.players) t.group.Add(p.Copy());
                    GoToMatchmaking?.Invoke(t);
                    return;
                }
                case "goMatch":
                {
                    CancelJoin();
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
                    if ((string)m["code"] == "banned")
                    {
                        // XUẤT PHÁT bị từ chối vì có người đang bị khoá ghép (rà lỗi 02/12 #18). Là mình → câu khoá có sẵn kèm thời
                        // gian còn lại (và ghi mức khoá theo máy chủ); người khác → câu máy chủ gửi.
                        var ban = NetParse.Ban(m["ban"]);
                        bool me = (string)m["uid"] == ServerConfig.MyUid;
                        if (me && ban != null && GameServices.Matchmaking is NetMatchmakingService mm) mm.NoteBan(ban);
                        Notice?.Invoke(me && ban != null
                            ? OnlineMenu.BanText + ". Mở lại sau: " + MatchBanRules.FormatLeft(ban)
                            : (string)m["message"]);
                    }
                    return;
            }
        }

        private void OnClosed(int code, string reason)
        {
            if (pendingCreate != null)
            {
                Debug.LogError($"[Phòng] Không mở được phòng ({code} {reason}) — {ServerConfig.Label}");
                var c = pendingCreate;
                pendingCreate = null;
                Drop();
                c(null);
                return;
            }
            // Rớt mạng giữa lúc ở phòng: vào lại bằng mã (máy chủ giữ ghế tới khi phòng tự đóng).
            if (room != null && !leaving && code != Coinpybara.Account.ServerRefusal.CloseTutorial)   // 4424: chưa xong Hướng dẫn — không vào lại
            {
                string code2 = room.code;
                Debug.LogWarning($"[Phòng] Mất kết nối phòng {code2} ({code} {reason}) — 2 giây sau vào lại.");
                OnlineRunner.After(2f, () => { if (room != null && !leaving && room.code == code2) Connect(code2); });
            }
        }

        // ============================================================
        //  THỬ MÃ PHÒNG BẠN (kết nối thứ hai)
        // ============================================================

        private void OnJoinMessage(string text)
        {
            var m = NetJson.Parse(text);
            if (m == null) return;
            switch ((string)m["t"])
            {
                case "joined":
                {
                    var r = NetParse.Enum(m["result"], JoinResult.NotFound);
                    if (r == JoinResult.Ok) { joinAccepted = true; return; }   // chờ tin 'room' rồi mới chuyển phòng
                    Debug.Log($"[Phòng] Không vào được phòng {joinCode} ({r}) — vẫn ở phòng cũ.");
                    FinishJoin(r);
                    return;
                }
                case "closed":
                    // Phòng mới đóng ngay lúc mình vừa vào (hết giờ…): coi như không còn phòng đó.
                    FinishJoin(JoinResult.NotFound);
                    return;
                case "room":
                    SwitchToJoined(NetParse.Room(m["room"]));
                    return;
            }
        }

        private void OnJoinClosed(int code, string reason)
        {
            Debug.LogError($"[Phòng] Không kết nối được để vào phòng {joinCode} ({code} {reason}) — {ServerConfig.Label}. Vẫn ở phòng cũ.");
            FinishJoin(JoinResult.NoConnection);
        }

        /// <summary>Lượt thử không thành: bỏ kết nối thử, báo kết quả. Phòng và kết nối chính giữ nguyên.</summary>
        private void FinishJoin(JoinResult r)
        {
            var done = pendingJoin;
            CancelJoin();
            done?.Invoke(r);
        }

        /// <summary>
        /// Phòng mới đã nhận mình: rời phòng cũ (<see cref="SendLeave"/> — không gọi <see cref="Leave"/> vì hàm đó bật cờ
        /// leaving), lấy kết nối thử làm kết nối chính, báo xong rồi vẽ lại.
        /// </summary>
        private void SwitchToJoined(Room joined)
        {
            var done = pendingJoin;
            var old = socket;
            string oldCode = room?.code;
            socket = joinSocket;
            joinSocket = null;
            pendingJoin = null;
            joinCode = null;
            joinAccepted = false;
            leaving = false;
            room = joined;
            // Tin / tin đóng của kết nối cũ từ giờ bị bỏ qua (không còn là kết nối chính).
            if (oldCode != null) SendLeave(oldCode, old);
            else if (old != null) OnlineRunner.After(0.1f, () => old.Dispose());
            Debug.Log($"[Phòng] Đã vào phòng {joined?.code}{(oldCode != null ? $", rời phòng {oldCode}" : "")}.");
            done?.Invoke(JoinResult.Ok);
            Changed?.Invoke(room);
        }

        /// <summary>
        /// Bỏ lượt thử mã đang chạy (không gọi callback). Phòng đó đã nhận mình ('joined' Ok, chưa có tin 'room' — vd chủ phòng
        /// cũ vừa XUẤT PHÁT) thì rời luôn phòng đó, kẻo để lại ghế ma (lỗi soát #1).
        /// </summary>
        private void CancelJoin()
        {
            var s = joinSocket;
            string code = joinCode;
            bool accepted = joinAccepted;
            joinSocket = null;
            pendingJoin = null;
            joinCode = null;
            joinAccepted = false;
            if (accepted && code != null) SendLeave(code, s);
            else if (s != null) OnlineRunner.After(0.1f, () => s.Dispose());
        }

        // ============================================================
        //  RỜI PHÒNG
        // ============================================================

        public void Leave()
        {
            CancelJoin();
            leaving = true;
            string code = room?.code;
            room = null;
            var s = socket;
            socket = null;
            if (code != null)
            {
                SendLeave(code, s);
                return;
            }
            // Chưa biết mã (đang lập đội, chưa có tin 'room'): chỉ gửi được trên kết nối đang có, gửi xong mới đóng.
            s?.Send(new { t = "leave" });
            OnlineRunner.After(0.3f, () => s?.Dispose());
        }

        /// <summary>
        /// Rời phòng <paramref name="code"/> bằng POST /v1/rooms/{mã}/leave (lỗi soát #1, 30/11/2026). Trước đây gửi 'leave'
        /// trên kết nối phòng: kết nối đó đang chờ nối lại hoặc chết ngầm (chưa quá 10 s không có pong) thì lệnh mất, mà từ
        /// Đợt 3 máy chủ coi đóng kết nối là rớt mạng — phòng giữ "ghế ma" (chủ phòng không XUẤT PHÁT được, hoặc vương miện kẹt
        /// 60 s). Kết nối cũ <paramref name="old"/> (có thể null) giữ tới lần trả lời đầu — rời được thì máy chủ tự đóng nó,
        /// người khác không thấy "mất kết nối" nhảy qua lại — rồi bỏ. Không tới được máy chủ (mất mạng / lỗi 5xx) thì 2 s sau
        /// gửi lại như kết nối phòng tự nối lại, tới khi máy chủ trả lời hoặc mình vào lại đúng phòng đó.
        /// </summary>
        private void SendLeave(string code, ServerSocket old)
        {
            leavingCodes.Add(code);
            ServerHttp.Post($"/v1/rooms/{code}/leave", null, (status, _) =>
            {
                old?.Dispose();
                old = null;
                if (!leavingCodes.Contains(code)) return;
                if (status == 0 || status >= 500)
                {
                    Debug.LogWarning($"[Phòng] Chưa gửi được lệnh rời phòng {code} (mã {status}) — 2 giây sau gửi lại.");
                    OnlineRunner.After(2f, () => { if (leavingCodes.Contains(code)) SendLeave(code, null); });
                    return;
                }
                leavingCodes.Remove(code);
                if (status == 200) Debug.Log($"[Phòng] Đã rời phòng {code}.");
                else Debug.LogError($"[Phòng] Máy chủ không nhận lệnh rời phòng {code} (mã {status}) — {ServerConfig.Label}");
            });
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
