using System;
using Newtonsoft.Json.Linq;
using UnityEngine;
using Coinpybara.Online;

namespace Coinpybara.Net
{
    /// <summary>
    /// Ghép bàn thật (WebSocket /v1/mm, Server/worker/src/game/matchmaker.ts) + khoá ghép trận (GET /v1/me).
    /// Có từ đợt 2 (29/11/2026); bản giả trên máy đã bỏ.
    /// Mất kết nối (user chốt 30/11/2026 — Đợt 1 cho lúc xác nhận, Đợt 3 cho cả lúc đang tìm, đi một mình hay theo nhóm):
    /// KHÔNG tự coi là bị loại — máy chủ vẫn giữ vé, vé vẫn tìm và vẫn được xếp bàn như thường (đã bấm SẴN SÀNG thì vẫn có
    /// thể được xếp vào ván; tới vòng xác nhận mà chưa về bấm SẴN SÀNG thì bị khoá như hết giờ). Giữ màn ghép
    /// (<see cref="Reconnecting"/>, chữ "Mất kết nối — đang nối lại…"), nối lại bằng vé cũ ('join') và làm theo máy chủ:
    /// 'seats' (vé còn), 'match' / 'expelled' (vé đã xong — máy chủ nhớ kết quả vé), hoặc error 'ticket' (vé không còn) →
    /// hỏi /v1/me một lần: có ván thì vào ván, không thì đóng màn ghép (<see cref="Cancelled"/> TicketGone: đi từ phòng về
    /// lại Phòng chờ, Ghép nhanh về màn hình chính). Lúc nối lại không có nút HUỶ (<see cref="CanCancel"/>) — trừ khi máy
    /// chủ chưa cấp vé (mất kết nối trước tin 'queued'): khi đó nối lại thì gửi lại 'queue'.
    /// Tin 'cancelled' (Đợt 3): người cùng phòng bấm HUỶ GHÉP (by) hoặc máy chủ vừa cập nhật (reason 'update') → Cancelled.
    /// Mỗi kết nối chỉ được nghe khi còn là kết nối hiện tại: tin muộn của kết nối cũ (đã dừng / đã thay, còn sống 0,3 s)
    /// không đổi màn ghép — riêng mức khoá ghép trận trong 'expelled' / 'banned' (trả lời Abandon) vẫn được ghi nhận.
    /// </summary>
    public sealed class NetMatchmakingService : IMatchmakingService
    {
        private ServerSocket socket;
        private MatchTicket ticket;
        private MatchSeats seats;
        private MatchBan ban;
        /// <summary>
        /// Khoá <see cref="ban"/> là của tài khoản nào (Đợt 4, 30/11/2026): đổi tài khoản / đăng nhập lại thì khoá của tài khoản
        /// trước không tính (<see cref="Ban"/> trả null tới khi hỏi lại /v1/me cho tài khoản mới).
        /// </summary>
        private string banUid;
        private bool active, confirming, meReady;
        /// <summary>Đang nối lại (lúc tìm hoặc lúc xác nhận).</summary>
        private bool reconnecting;
        /// <summary>Đã bấm SẴN SÀNG ở lượt xác nhận này — nối lại mà máy chủ chưa nhận thì gửi lại.</summary>
        private bool wantReady;
        /// <summary>Đang hỏi /v1/me sau error 'ticket' (chỉ hỏi một lần).</summary>
        private bool checkingTicket;
        /// <summary>Tăng mỗi lần mở / dừng — hẹn giờ và câu trả lời HTTP của lần cũ thì bỏ qua.</summary>
        private int epoch;
        private int round = 1;
        /// <summary>Lúc mở màn ghép (OnlineRunner.Now) — mốc của đồng hồ "đã chờ"; chỉ đặt ở <see cref="Open"/>.</summary>
        private float searchStartedAt;
        private float confirmEndsAt;
        private Action<MatchTicket> started;

        public MatchBan Ban => ban != null && banUid == ServerConfig.MyUid && ban.Left > TimeSpan.Zero ? ban : null;
        public bool Active => active;
        public MatchTicket Ticket => ticket;
        public MatchSeats Seats => seats;
        public bool Confirming => confirming;
        public int Round => round;
        public float SearchSeconds => active && !confirming ? Mathf.Max(0f, OnlineRunner.Now - searchStartedAt) : 0f;
        public float ConfirmSecondsLeft => confirming ? Mathf.Max(0f, confirmEndsAt - OnlineRunner.Now) : 0f;
        public bool MeReady => meReady;
        public bool Reconnecting => reconnecting;
        public bool CanCancel => active && !confirming && (!reconnecting || !HasTicketId);

        /// <summary>Máy chủ đã cấp vé (tin 'queued' / vé nhóm từ phòng).</summary>
        private bool HasTicketId => !string.IsNullOrEmpty(ticket?.ticketId);

        public event Action<MatchSeats> SeatsChanged;
        public event Action<float> ConfirmStarted;
        public event Action Requeued;
        public event Action<ExpelReason> Expelled;
        public event Action<MatchInfo> MatchReady;
        public event Action<MatchCancelKind, string> Cancelled;

        /// <summary>
        /// Hỏi máy chủ tài khoản đang đăng nhập có bị khoá ghép trận không (OnlineMenu gọi mỗi lần vào màn hình chính — sau
        /// đăng nhập / đổi tài khoản cũng vậy). Khoá gắn với uid máy chủ trả về (hoặc uid lúc gửi), không lấy uid lúc nhận: trả
        /// lời của tài khoản cũ về trễ thì không thành khoá của tài khoản mới.
        /// </summary>
        public void RefreshBan()
        {
            string asked = ServerConfig.MyUid;
            ServerHttp.Get("/v1/me", (code, text) =>
            {
                if (code != 200) return;
                var o = NetJson.Parse(text);
                if (o != null) SetBan(NetParse.Ban(o["ban"]), (string)o["uid"] ?? asked);
            });
        }

        private void SetBan(MatchBan b, string uid)
        {
            ban = b;
            banUid = uid;
        }

        /// <summary>Máy chủ báo mình đang bị khoá ghép ở chỗ khác (Phòng chờ từ chối XUẤT PHÁT — rà lỗi 02/12 #18).</summary>
        public void NoteBan(MatchBan b) => SetBan(b, ServerConfig.MyUid);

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
            epoch++;
            active = true;
            confirming = meReady = false;
            reconnecting = wantReady = checkingTicket = false;
            round = 1;
            searchStartedAt = OnlineRunner.Now;
            seats = null;
            Connect(first);
        }

        /// <summary>
        /// Tạo kết nối mới, mở xong thì gửi <paramref name="first"/>. Không đụng trạng thái ghép (nối lại dùng chung). Kết nối
        /// cũ bỏ đi — tin của nó từ giờ là tin muộn (xem đầu lớp).
        /// </summary>
        private void Connect(object first)
        {
            socket?.Dispose();
            var s = new ServerSocket();
            socket = s;
            // Kết nối đã bị bỏ (HUỶ GHÉP ngay sau TÌM VÁN, mở xong trong lúc chờ đóng) thì không gửi gì — kẻo xếp vé sau lệnh huỷ
            // bằng HTTP, ra vé mồ côi rồi bị khoá oan (rà lỗi 02/12 #16).
            s.Opened += () => { if (s == socket) s.Send(first); };
            s.Message += text => OnMessage(s, text);
            s.Closed += (code, reason) => OnClosed(s, code, reason);
            s.Open("/v1/mm");
        }

        private void OnMessage(ServerSocket s, string text)
        {
            var m = NetJson.Parse(text);
            if (m == null) return;
            string kind = (string)m["t"];
            if (s != socket)
            {
                // Tin muộn của kết nối cũ: chỉ lấy mức khoá ghép trận (trả lời Abandon), không đổi màn ghép đang mở.
                if ((kind == "expelled" || kind == "banned") && NetParse.Ban(m["ban"]) is MatchBan late) SetBan(late, ServerConfig.MyUid);
                return;
            }
            switch (kind)
            {
                case "queued":
                {
                    var t = new MatchTicket { ticketId = (string)m["ticketId"], tableSize = NetJson.Int(m["tableSize"], 2), fromRoom = ticket?.fromRoom ?? false };
                    t.group.AddRange(NetParse.Players(m["group"]));
                    ticket = t;
                    var cb = started;
                    started = null;
                    cb?.Invoke(t);
                    return;
                }
                case "seats":
                    ReadSeats(m["seats"] as JObject);
                    return;
                case "requeued":
                    confirming = meReady = wantReady = false;
                    Requeued?.Invoke();
                    return;
                case "expelled":
                    if (NetParse.Ban(m["ban"]) is MatchBan expelledBan) SetBan(expelledBan, ServerConfig.MyUid);
                    Stop();
                    Expelled?.Invoke(NetParse.Enum(m["reason"], ExpelReason.SelfNotReady));
                    return;
                case "banned":
                    SetBan(NetParse.Ban(m["ban"]), ServerConfig.MyUid);
                    Stop();
                    Expelled?.Invoke(ExpelReason.SelfNotReady);
                    return;
                case "cancelled":
                    OnRemoteCancel((string)m["by"], (string)m["reason"]);
                    return;
                case "match":
                {
                    var info = NetParse.Match((string)m["matchId"], NetParse.Players(m["players"]), NetJson.Int(m["you"]));
                    Stop();
                    MatchReady?.Invoke(info);
                    return;
                }
                case "error":
                    if ((string)m["code"] == "ticket") { TicketGone(); return; }
                    Debug.LogWarning($"[Ghép bàn] Máy chủ báo: {(string)m["message"]}");
                    return;
            }
        }

        /// <summary>
        /// Tin 'cancelled' trên kết nối hiện tại (Đợt 3, 30/11/2026) — mình bấm HUỶ GHÉP thì đã Stop trước nên không tới đây:
        /// reason 'update' = máy chủ vừa cập nhật; còn lại = người cùng phòng bấm HUỶ GHÉP (by = uid người đó, máy chủ cũ không
        /// gửi). by là chính mình (huỷ từ kết nối khác) thì đóng lặng lẽ như vé không còn.
        /// </summary>
        private void OnRemoteCancel(string by, string reason)
        {
            if (!active) return;
            MatchCancelKind kind;
            if (reason == "update") kind = MatchCancelKind.ServerUpdate;
            else if (!string.IsNullOrEmpty(by) && by == ServerConfig.MyUid) kind = MatchCancelKind.TicketGone;
            else if (reason == "offline") kind = MatchCancelKind.MateOffline;
            else kind = MatchCancelKind.Mate;
            Debug.Log($"[Ghép bàn] Máy chủ huỷ vé ({kind}{(string.IsNullOrEmpty(by) ? "" : ", by " + by)}{(string.IsNullOrEmpty(reason) ? "" : ", reason " + reason)}).");
            Stop();
            Cancelled?.Invoke(kind, by);
        }

        private void ReadSeats(JObject v)
        {
            if (v == null) return;
            var s = new MatchSeats { tableSize = NetJson.Int(v["tableSize"], 2) };
            if (v["seats"] is JArray arr) foreach (var p in arr) s.seats.Add(p.Type == JTokenType.Null ? null : NetParse.Player(p));
            seats = s;
            int r = NetJson.Int(v["round"], 1);
            if (r != round)
            {
                // Bàn đã ghép lại (lỡ tin 'requeued' lúc mất kết nối): lượt xác nhận mới — SẴN SÀNG đã bấm ở lượt cũ không tính.
                wantReady = false;
                if (confirming) confirming = meReady = false;
            }
            round = r;
            // Có danh sách ghế = máy chủ còn giữ vé: thôi trạng thái nối lại.
            reconnecting = false;
            // Đồng hồ "đã chờ" KHÔNG lấy theo máy chủ (user chốt 05/12/2026): searchStartedAt của máy chủ là lúc BÀN bắt đầu tìm —
            // bàn mới thì đồng hồ bị kéo về 0:00 (mất mấy giây đang kết nối), vào bàn có sẵn thì nhảy lên, ghép lại thì về 0:00.
            // Giờ đếm liền từ lúc mở màn ghép (Open), kể cả lúc nối lại và ghép lại.
            bool nowConfirm = (string)v["phase"] == "confirm";
            if (nowConfirm)
            {
                // Vào giữa lượt xác nhận (nối lại, hoặc Ghép nhanh lại khi bàn cũ còn đếm — máy chủ gửi 'queued' vé cũ rồi
                // 'seats' pha confirm, Đợt 3): đồng hồ theo hạn máy chủ, nút SẴN SÀNG theo ghế của mình.
                confirmEndsAt = OnlineRunner.Now + NetParse.SecondsUntil(v["confirmDeadline"], v["serverTime"]);
                if (!confirming) { confirming = true; meReady = wantReady = false; ConfirmStarted?.Invoke(ConfirmSecondsLeft); }
                var mine = s.seats.Find(p => p != null && p.id == ServerConfig.MyUid);
                if (mine != null) meReady = mine.ready;
                // Đã bấm SẴN SÀNG mà máy chủ chưa nhận (gửi vào kết nối đã chết, hoặc bấm lúc đang nối lại): gửi lại.
                if (wantReady && !meReady)
                {
                    Debug.Log("[Ghép bàn] Nối lại xong — gửi lại SẴN SÀNG đã bấm.");
                    meReady = true;
                    socket?.Send(new { t = "ready" });
                }
            }
            else confirming = wantReady = false;
            SeatsChanged?.Invoke(s);
        }

        /// <summary>
        /// Kết nối hiện tại đóng ngoài ý muốn (Đợt 3, 30/11/2026: lúc tìm cũng như lúc xác nhận): giữ màn ghép, 2 giây sau nối
        /// lại bằng vé cũ ('join'). Chưa có vé (mất kết nối trước tin 'queued') thì gửi lại 'queue' — riêng lúc xác nhận mà
        /// không có vé thì không nối lại được, đóng màn ghép.
        /// </summary>
        private void OnClosed(ServerSocket s, int code, string reason)
        {
            if (s != socket || !active) return;
            // Chưa xong Hướng dẫn 1–3 (máy chủ đóng 4424; ServerRefusal đã báo nhanh): không nối lại, đóng màn ghép.
            if (code == Coinpybara.Account.ServerRefusal.CloseTutorial)
            {
                Debug.LogWarning("[Ghép bàn] Máy chủ từ chối: chưa xong Hướng dẫn 1–3 — đóng màn ghép.");
                Stop();
                Cancelled?.Invoke(MatchCancelKind.TicketGone, null);
                return;
            }
            int e = epoch;
            object first;
            if (HasTicketId) first = new { t = "join", ticketId = ticket.ticketId };
            else if (confirming)
            {
                Debug.LogError("[Ghép bàn] Mất kết nối lúc xác nhận mà không có mã vé — không nối lại được, đóng màn ghép.");
                Stop();
                Cancelled?.Invoke(MatchCancelKind.TicketGone, null);
                return;
            }
            else first = new { t = "queue", size = ticket?.tableSize ?? 2 };
            string phase = confirming ? "xác nhận" : "đang tìm";
            Debug.LogWarning($"[Ghép bàn] Mất kết nối lúc {phase} ({code} {reason}) — giữ màn ghép, nối lại {(HasTicketId ? "bằng vé cũ" : "và xếp hàng lại (chưa có vé)")}.");
            if (!reconnecting)
            {
                reconnecting = true;
                SeatsChanged?.Invoke(seats);
            }
            OnlineRunner.After(2f, () => { if (e == epoch && active) Connect(first); });
        }

        /// <summary>
        /// Máy chủ báo vé không còn (error 'ticket') — lúc nào cũng vậy, không chỉ khi nối lại. Hỏi /v1/me một lần (cập nhật
        /// luôn khoá ghép trận): có ván chưa xong thì vào ván như nhận tin 'match'; không có thì đóng màn ghép (Cancelled).
        /// Câu trả lời tới lúc đã sang lượt khác (tin 'match' tới trước, huỷ, mở lại) thì bỏ qua.
        /// </summary>
        private void TicketGone()
        {
            if (checkingTicket) return;
            checkingTicket = true;
            int e = epoch;
            string asked = ServerConfig.MyUid;
            Debug.LogWarning("[Ghép bàn] Vé ghép bàn không còn trên máy chủ — hỏi máy chủ mình có ván không.");
            ServerHttp.Get("/v1/me", (code, text) =>
            {
                if (e != epoch || !active) return;
                var o = code == 200 ? NetJson.Parse(text) : null;
                if (o == null) Debug.LogError($"[Ghép bàn] Không đọc được /v1/me ({code}) — coi như không có ván, đóng màn ghép.");
                else SetBan(NetParse.Ban(o["ban"]), (string)o["uid"] ?? asked);
                string matchId = (string)o?["matchId"];
                if (string.IsNullOrEmpty(matchId)) { GiveUp(); return; }
                NetMatchService.FetchResume(matchId, info =>
                {
                    if (e != epoch || !active) return;
                    // Ván đã xong là ván cũ (vắng lúc hết ván), không phải ván vừa ghép. Máy chủ vừa gỡ "ván đang chơi" lúc trả
                    // /resume này, nên phải báo "Ván đã kết thúc" ngay (OnlineMenu đọc cờ lúc màn ghép đóng) — không thì mất hộp.
                    if (info != null && info.ended)
                    {
                        Debug.Log($"[Ghép bàn] Ván cũ {matchId} đã kết thúc lúc vắng — báo \"Ván đã kết thúc\".");
                        OnlineSession.MenuMatchEnded = true;
                    }
                    if (info == null || info.ended || info.gone) { GiveUp(); return; }
                    Debug.Log($"[Ghép bàn] Có ván {matchId} — vào ván.");
                    Stop();
                    MatchReady?.Invoke(info.match);
                });
            });
        }

        private void GiveUp()
        {
            Debug.LogWarning("[Ghép bàn] Không có ván nào — đóng màn ghép.");
            Stop();
            Cancelled?.Invoke(MatchCancelKind.TicketGone, null);
        }

        /// <summary>
        /// HUỶ GHÉP (lỗi soát #4, 30/11/2026): gửi bằng HTTP POST /v1/mm/cancel, không gửi trên kết nối ghép — kết nối đó có
        /// thể đang nối lại (chưa có mã vé) hoặc chết ngầm (chưa quá 10 s không có pong); lệnh mất thì vé vẫn tìm, được xếp
        /// bàn, hết giờ xác nhận là bị khoá ghép trận. Kèm mã vé nếu có (máy chủ chỉ huỷ đúng vé đó). Không tới được máy chủ
        /// (mất mạng / 5xx) thì 2 s sau gửi lại, tới khi máy chủ trả lời hoặc mình mở lượt ghép mới.
        /// </summary>
        public void Cancel()
        {
            string id = ticket?.ticketId;
            Stop();
            SendCancel(id, epoch);
        }

        private void SendCancel(string ticketId, int e)
        {
            string body = NetJson.Write(new { ticketId });
            ServerHttp.Post("/v1/mm/cancel", body, (code, _) =>
            {
                if (code == 200) { Debug.Log($"[Ghép bàn] Đã huỷ vé {ticketId ?? "(chưa có mã)"}."); return; }
                // Đã mở lượt ghép mới: thôi gửi lại (lệnh không mã vé gửi muộn có thể huỷ nhầm vé mới).
                if ((code == 0 || code >= 500) && e == epoch)
                {
                    Debug.LogWarning($"[Ghép bàn] Chưa gửi được lệnh huỷ ghép (mã {code}) — 2 giây sau gửi lại.");
                    OnlineRunner.After(2f, () => { if (e == epoch) SendCancel(ticketId, e); });
                    return;
                }
                if (code != 0 && code < 500) Debug.LogError($"[Ghép bàn] Máy chủ không nhận lệnh huỷ ghép (mã {code}) — {ServerConfig.Label}");
            });
        }

        public void Abandon() => SendAndStop(new { t = "abandon" });

        public void SetReady()
        {
            meReady = wantReady = true;
            socket?.Send(new { t = "ready" });
        }

        private void SendAndStop(object msg)
        {
            socket?.Send(msg);
            Stop();
        }

        private void Stop()
        {
            epoch++;
            active = confirming = false;
            reconnecting = wantReady = checkingTicket = false;
            var s = socket;
            socket = null;
            OnlineRunner.After(0.3f, () => s?.Dispose());
        }
    }
}
