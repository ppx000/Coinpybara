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
        public int PingMs => Session?.PingMs ?? -1;

        public event Action<bool> ConnectionChanged;
        public event Action<int> PingChanged;
        public event Action<string, bool> PlayerConnectionChanged;

        /// <summary>Phiên của ván này (mở nếu chưa có).</summary>
        public MatchSession Open(MatchInfo match)
        {
            if (Session != null && Session.info.matchId == match.matchId) return Session;
            Close();
            Session = new MatchSession(match);
            Session.ConnectionChanged += c => ConnectionChanged?.Invoke(c);
            Session.PingChanged += ms => PingChanged?.Invoke(ms);
            Session.Presence += (seat, online, left) =>
            {
                int k = Coinpybara.Core.MatchLayout.Seats(match.players.Count).IndexOf(seat);
                if (k > 0 && k < match.players.Count) PlayerConnectionChanged?.Invoke(match.players[k].name, online && !left);
            };
            return Session;
        }

        /// <summary>
        /// Dựng lại bàn (GameManager, quay lại sau khi lỡ quá nhiều): mở phiên MỚI cho cùng ván — máy chủ gửi ảnh chụp hiện
        /// trạng mới — rồi mới đóng phiên cũ khi phiên mới đã có tin 'state'. Mở trước đóng sau nên máy chủ không báo
        /// "mất kết nối" cho người khác.
        /// </summary>
        public MatchSession Reopen(MatchInfo match)
        {
            var old = Session;
            Session = null;
            var s = Open(match);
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

        public void CheckUnfinished(Action<ResumeInfo> done)
        {
            ServerHttp.Get("/v1/me", (code, text) =>
            {
                string matchId = code == 200 ? (string)NetJson.Parse(text)?["matchId"] : null;
                if (string.IsNullOrEmpty(matchId)) { done?.Invoke(null); return; }
                ServerHttp.Get($"/v1/matches/{matchId}/resume", (c2, t2) =>
                {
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
                    if (info.ended) Coinpybara.Tutorial.PlayerProfile.RecordRecentRank(info.seats.Count > 0 ? Math.Max(1, info.seats[0].rank) : 1);
                    done?.Invoke(info);
                });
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

        public void Leave()
        {
            Session?.Leave();
            Current = null;
            Close();
        }

        public void Finish()
        {
            Current = null;
            Close();
        }

        /// <summary>Rời scene ván mà ván còn chạy (mất phiên…): đóng kết nối, máy chủ vẫn giữ ván để vào lại.</summary>
        public void Suspend()
        {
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
