using System;
using Coinpybara.Online;

namespace Coinpybara.Net
{
    /// <summary>
    /// Mở ván một người trên máy chủ (POST /v1/solo) — Chơi với máy 2–4 người, hoặc một màn Hướng dẫn (máy chủ có kịch bản
    /// màn, máy khách chỉ gửi số màn). Mình ngồi ghế 0 bên máy chủ, bot các ghế còn lại.
    /// Không mở được thì trả câu báo rõ lý do (máy chủ trên máy chưa chạy, mất mạng, máy chủ chưa có màn…).
    /// </summary>
    public static class SoloMatch
    {
        /// <param name="players">Số người cả bàn (gồm mình).</param>
        /// <param name="tutorialLevel">Số màn Hướng dẫn (1–10); 0 = Chơi với máy.</param>
        /// <param name="done">(phiên ván — null nếu không mở được, câu báo lỗi).</param>
        public static void Open(int players, int tutorialLevel, Action<MatchSession, string> done)
        {
            string body = tutorialLevel > 0
                ? $"{{\"mode\":\"tutorial\",\"level\":{tutorialLevel}}}"
                : $"{{\"mode\":\"bots\",\"players\":{players}}}";
            ServerHttp.Post("/v1/solo", body, (code, text) =>
            {
                string id = code == 200 ? (string)NetJson.Parse(text)?["matchId"] : null;
                if (string.IsNullOrEmpty(id))
                {
                    string why = Reason(code, tutorialLevel, text);
                    UnityEngine.Debug.LogError($"[Ván một người] Không mở được ván ({code} {text}) — {ServerConfig.Label}");
                    done?.Invoke(null, why);
                    return;
                }
                // Tên bot: GameManager tự đặt như ván offline (máy chủ cũng dùng đúng bảng tên đó).
                // Màn Hướng dẫn: số người do kịch bản màn bên máy chủ quyết — danh sách lấy từ tin 'state' đầu tiên.
                var info = new MatchInfo { matchId = id, serverYou = 0 };
                if (tutorialLevel <= 0)
                    for (int k = 0; k < players; k++)
                        info.players.Add(new OnlinePlayer { id = k == 0 ? ServerConfig.MyUid : $"bot_{k}", isBot = k > 0, ready = true });
                done?.Invoke(new MatchSession(info), null);
            });
        }

        // ---------- Mở sẵn ván Hướng dẫn ở màn Loading (user chốt 29/11/2026) ----------

        private sealed class Prepared
        {
            public int level;
            public MatchSession session;
            public string error;
            public bool done, dropped;
            public Action<MatchSession, string> waiter;
        }

        private static Prepared prepared;

        /// <summary>
        /// Màn Loading: mở sẵn ván màn Hướng dẫn <paramref name="level"/> (POST + WebSocket) trong lúc nạp scene ván đấu, để vào
        /// sân là có ván ngay — không lộ bàn trống lúc chờ máy chủ. GameManager nhận ván này qua <see cref="OpenOrTake"/>.
        /// </summary>
        public static void PrepareTutorial(int level)
        {
            Drop();
            var p = new Prepared { level = level };
            prepared = p;
            Open(0, level, (session, error) =>
            {
                if (p.dropped)
                {
                    if (session != null) { session.Leave(); session.Dispose(); }
                    return;
                }
                p.session = session;
                p.error = error;
                p.done = true;
                var w = p.waiter;
                p.waiter = null;
                w?.Invoke(session, error);
            });
        }

        /// <summary>Ván mở sẵn đã có tin 'state' đầu tiên, hoặc mở hỏng / ván không còn — màn Loading thôi chờ.</summary>
        public static bool PreparedReady
        {
            get
            {
                var p = prepared;
                if (p == null) return true;
                if (!p.done) return false;
                return p.session == null || p.session.HasState || p.session.GoneCode != null;
            }
        }

        /// <summary>Bỏ ván mở sẵn chưa ai nhận (báo Rời ván để máy chủ xoá ngay).</summary>
        public static void Drop()
        {
            var p = prepared;
            prepared = null;
            if (p == null) return;
            p.dropped = true;
            p.waiter = null;
            if (p.session != null) { p.session.Leave(); p.session.Dispose(); }
        }

        /// <summary>
        /// GameManager mở ván một người: có ván Hướng dẫn mở sẵn đúng màn này thì nhận nó (chưa mở xong thì chờ), không thì mở mới.
        /// </summary>
        public static void OpenOrTake(int players, int tutorialLevel, Action<MatchSession, string> done)
        {
            var p = prepared;
            if (p != null && tutorialLevel > 0 && p.level == tutorialLevel)
            {
                prepared = null;
                if (p.done) done?.Invoke(p.session, p.error);
                else p.waiter = done;
                return;
            }
            Drop();
            Open(players, tutorialLevel, done);
        }

        /// <summary>Mất mạng / máy chủ lỗi: một câu chung, không ghi mã HTTP (user chốt 06/12/2026, gợi ý chữ T01).</summary>
        public const string ServerDownText = "Không vào được ván. Kiểm tra mạng rồi thử lại.";

        private static string Reason(long code, int tutorialLevel, string body)
        {
            if (code == ServerHttp.NoToken) return "Chưa đăng nhập nên chưa vào ván được. Về màn hình chính rồi đăng nhập lại.";
            // Mở quá 10 ván một người trong 10 phút (lỗi 6.1 — máy chủ trả 429 kèm retryAfterMs).
            if (code == 429) return TooManyText(string.IsNullOrEmpty(body) ? 0 : NetJson.Int(NetJson.Parse(body)?["retryAfterMs"]));
            if (code == 0)
                return ServerConfig.UseLocal
                    ? "Máy chủ trên máy chưa chạy. Mở terminal ở thư mục Server/worker, chạy npm run dev rồi bấm THỬ LẠI."
                    : ServerDownText;
            if (code == 400 && tutorialLevel > 0)
                return ServerConfig.UseLocal
                    ? $"Máy chủ trên máy chưa có màn {tutorialLevel}. Chạy menu Coinpybara ▸ Công cụ lẻ ▸ Xuất kịch bản Hướng dẫn cho máy chủ, chạy lại npm run dev rồi bấm THỬ LẠI."
                    : $"Máy chủ chưa có màn {tutorialLevel}. Thử lại sau nhé!";
            return ServerDownText;   // mã lỗi chỉ ghi vào log (dòng LogError ở trên)
        }

        /// <summary>"Bạn vừa mở nhiều ván quá. Chờ 45 giây / 3 phút rồi thử lại nhé!" — thời gian làm tròn lên.</summary>
        private static string TooManyText(int retryAfterMs)
        {
            int s = Math.Max(1, (retryAfterMs + 999) / 1000);
            string wait = s < 60 ? $"{s} giây" : $"{(s + 59) / 60} phút";
            return $"Bạn vừa mở nhiều ván quá. Chờ {wait} rồi thử lại nhé!";
        }
    }
}
