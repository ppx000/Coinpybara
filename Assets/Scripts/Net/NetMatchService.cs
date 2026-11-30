using System;
using Newtonsoft.Json.Linq;
using UnityEngine;
using Coinpybara.Online;

namespace Coinpybara.Net
{
    /// <summary>
    /// Ván online thật (đợt 2, 29/11/2026). Giữ <see cref="Session"/> (WebSocket ván) từ lúc
    /// màn Loading báo đã load xong tới khi rời / hết ván. "Ván dở dang" hỏi máy chủ (GET /v1/me + /resume).
    /// </summary>
    public sealed class NetMatchService : IMatchService
    {
        public MatchInfo Current { get; private set; }
        public MatchSession Session { get; private set; }

        /// <summary>Luôn hỏi máy chủ (CheckUnfinished) — máy không còn tự nhớ ván.</summary>
        public bool HasUnfinished => Current == null;
        public bool Connected => Session == null || Session.Connected;
        public bool Lost => Session != null && Session.Lost;
        public int PingMs => Session?.PingMs ?? -1;
        /// <summary>Đã bấm RỜI VÁN, đang chờ máy chủ xác nhận (GameManager: không dựng lại bàn, không hiện "Ván này không còn").</summary>
        public bool Leaving => leaveDone != null;

        public event Action<bool> ConnectionChanged;
        public event Action<int> PingChanged;
        public event Action<string, bool> PlayerConnectionChanged;

        private Action leaveDone;

        /// <summary>Phiên của ván này (mở nếu chưa có).</summary>
        public MatchSession Open(MatchInfo match) => Open(match, false);

        /// <summary>
        /// Mở phiên và chuyển tiếp mạng / ping / người khác rớt mạng lên HUD — CHỈ khi phiên đó còn là phiên hiện tại (lỗi soát
        /// Đợt 1, A2): lúc Dựng lại bàn / Rời ván, phiên cũ còn sống tới khi phiên mới có 'state' (Replace) và vẫn nhận tin —
        /// không lọc thì viên "X mất kết nối" hiện hai lần, và tin rớt mạng muộn của phiên cũ để HUD kẹt hộp "Đang kết nối lại…".
        /// </summary>
        private MatchSession Open(MatchInfo match, bool leave)
        {
            if (Session != null && Session.info.matchId == match.matchId) return Session;
            Close();
            var s = new MatchSession(match, leave);
            Session = s;
            s.ConnectionChanged += c => { if (Session == s) ConnectionChanged?.Invoke(c); };
            s.PingChanged += ms => { if (Session == s) PingChanged?.Invoke(ms); };
            s.Presence += (seat, online, left) =>
            {
                if (Session != s) return;
                int k = Coinpybara.Core.MatchLayout.Seats(match.players.Count).IndexOf(seat);
                if (k > 0 && k < match.players.Count) PlayerConnectionChanged?.Invoke(match.players[k].name, online && !left);
            };
            return s;
        }

        /// <summary>
        /// Dựng lại bàn (GameManager, quay lại sau khi lỡ quá nhiều): mở phiên MỚI cho cùng ván — máy chủ gửi ảnh chụp hiện
        /// trạng mới — rồi mới đóng phiên cũ khi phiên mới đã có tin 'state'. Mở trước đóng sau nên máy chủ không báo
        /// "mất kết nối" cho người khác.
        /// </summary>
        public MatchSession Reopen(MatchInfo match) => Replace(match, false);

        /// <summary>Mở phiên mới cho ván (Dựng lại bàn / Rời ván) rồi mới đóng phiên cũ khi phiên mới đã có tin 'state'.</summary>
        private MatchSession Replace(MatchInfo match, bool leave)
        {
            var old = Session;
            Session = null;
            var s = Open(match, leave);
            if (old != null)
            {
                bool dropped = false;
                void Drop()
                {
                    if (dropped) return;
                    dropped = true;
                    s.StateReceived -= Drop;
                    old.Dispose();
                }
                s.StateReceived += Drop;
                OnlineRunner.After(15f, Drop);   // phiên mới mãi không nối được thì cũng thôi giữ phiên cũ
            }
            return s;
        }

        /// <summary>
        /// GET /v1/me → ván đang chơi → /resume. Ván đã xong (<see cref="ResumeInfo.ended"/>) chỉ để màn Loading báo "Ván đã
        /// kết thúc" rồi vào màn hình chính — không ghi hạng gần đây (user chốt 30/11/2026). Máy chủ gỡ "ván đang chơi" lúc
        /// trả /resume của ván đã xong, nên lần mở game sau không báo lại.
        /// </summary>
        public void CheckUnfinished(Action<ResumeInfo> done)
        {
            ServerHttp.Get("/v1/me", (code, text) =>
            {
                string matchId = code == 200 ? (string)NetJson.Parse(text)?["matchId"] : null;
                if (string.IsNullOrEmpty(matchId)) { done?.Invoke(null); return; }
                FetchResume(matchId, done);
            });
        }

        /// <summary>
        /// GET /v1/matches/{id}/resume → ResumeInfo (null nếu không đọc được). Ghép bàn cũng dùng (vé không còn mà có ván).
        /// 404 = máy chủ không còn ván này → ResumeInfo.gone (Đợt 3, 30/11/2026: ván của bản deploy cũ bị máy chủ xoá ngay ở
        /// /resume — Server/worker/src/do/matchDO.ts resumeInfo — nên máy không bao giờ nhận được lỗi 'outdated' của ván đó).
        /// </summary>
        public static void FetchResume(string matchId, Action<ResumeInfo> done)
        {
            ServerHttp.Get($"/v1/matches/{matchId}/resume", (c2, t2) =>
            {
                if (c2 == 404)
                {
                    Debug.LogWarning($"[Ván] Máy chủ không còn ván {matchId} (/resume 404) — coi như ván đã bị xoá do máy chủ vừa cập nhật.");
                    done?.Invoke(new ResumeInfo { gone = true });
                    return;
                }
                var o = c2 == 200 ? NetJson.Parse(t2) : null;
                if (o == null) { done?.Invoke(null); return; }
                int you = NetJson.Int(o["you"]);
                var bySeat = new System.Collections.Generic.List<OnlinePlayer>();
                var raw = o["seats"] as JArray ?? new JArray();
                foreach (var s in raw) bySeat.Add(NetParse.Player(s["player"]));
                var info = new ResumeInfo { match = NetParse.Match(matchId, bySeat, you), ended = (bool?)o["ended"] ?? false };
                for (int k = 0; k < raw.Count; k++)
                {
                    var s = raw[(you + k) % raw.Count];
                    info.seats.Add(new ResumeSeat
                    {
                        player = NetParse.Player(s["player"]),
                        relics = NetJson.Int(s["relics"]),
                        coins = NetJson.Int(s["coins"]),
                        rank = NetJson.Int(s["rank"]),
                    });
                }
                done?.Invoke(info);
            });
        }

        public void ReportLoaded(MatchInfo match, Action allLoaded)
        {
            // Không phải ván online (Chơi với máy, Hướng dẫn): không có ai để chờ.
            if (match == null) { allLoaded?.Invoke(); return; }
            var s = Open(match);
            void Check()
            {
                // Máy chủ mở bốc thẻ (tin 'draw') = cả bàn đã load xong hoặc quá 60 s; vào lại giữa ván thì đã có sự kiện.
                // Ván không còn (máy chủ báo lỗi, không gửi hiện trạng) cũng thôi chờ — vào sân để GameManager hiện hộp
                // "Ván này không còn", kẻo thanh Loading đứng mãi ở 80% (30/11/2026).
                if (s.draw != null || s.events.Count > 0 || s.result != null || s.GoneCode != null)
                {
                    s.StateReceived -= Check;
                    s.DrawStarted -= Check;
                    s.Gone -= OnGone;
                    allLoaded?.Invoke();
                }
            }
            void OnGone(string _) => Check();
            s.StateReceived += Check;
            s.DrawStarted += Check;
            s.Gone += OnGone;
            s.SendLoaded();
            Check();
        }

        public void Enter(MatchInfo match)
        {
            Current = match;
            Open(match);
        }

        /// <summary>
        /// Bấm RỜI VÁN (user chốt 30/11/2026: chờ máy chủ xác nhận). Mở một kết nối MỚI song song gửi 'leave' — kết nối cũ có
        /// thể đã chết ngầm (đổi Wi-Fi ↔ 4G, chưa quá 10 s không pong) mà máy chưa biết — rồi mới đóng kết nối cũ (như Dựng lại
        /// bàn: người khác không thấy "mất kết nối" nhảy qua lại). Mất mạng hẳn thì phiên mới tự nối lại và gửi lại.
        /// <paramref name="done"/> chạy khi máy chủ xác nhận (MatchSession.LeftConfirmed), hoặc ngay nếu ván đã có kết quả /
        /// không còn / không có phiên (máy chủ đã gỡ "ván đang chơi", lệnh rời sẽ không được trả lời).
        /// </summary>
        public void Leave(Action done)
        {
            var old = Session;
            var match = Current ?? old?.info;
            Current = null;
            if (old == null || match == null || old.result != null || old.GoneCode != null)
            {
                Close();
                done?.Invoke();
                return;
            }
            leaveDone = done;
            Debug.Log($"[Ván] Rời ván {match.matchId}: mở kết nối mới gửi lệnh rời, chờ máy chủ xác nhận.");
            var s = Replace(match, true);
            s.LeftConfirmed += () => { if (Session == s) EndLeave(); };
        }

        /// <summary>Rời xong (máy chủ xác nhận / ván đã có kết quả): đóng phiên rồi báo bên gọi.</summary>
        private void EndLeave()
        {
            var done = leaveDone;
            leaveDone = null;
            Current = null;
            Close();
            done?.Invoke();
        }

        public void Finish()
        {
            // Đang chờ xác nhận Rời ván mà ván kết thúc (GameWon / ván không còn): coi như đã rời xong.
            if (leaveDone != null) { EndLeave(); return; }
            Current = null;
            Close();
        }

        /// <summary>Rời scene ván mà ván còn chạy (mất phiên…): đóng kết nối, máy chủ vẫn giữ ván để vào lại.</summary>
        public void Suspend()
        {
            leaveDone = null;
            Current = null;
            Close();
        }

        private void Close()
        {
            Session?.Dispose();
            Session = null;
        }
    }
}
