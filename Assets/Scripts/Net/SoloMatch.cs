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
                    string why = Reason(code, tutorialLevel);
                    UnityEngine.Debug.LogError($"[Ván một người] Không mở được ván ({code} {text}) — {ServerConfig.Label}");
                    done?.Invoke(null, why);
                    return;
                }
                // Tên bot: GameManager tự đặt như ván offline (máy chủ cũng dùng đúng bảng tên đó).
                var info = new MatchInfo { matchId = id, serverYou = 0 };
                for (int k = 0; k < players; k++)
                    info.players.Add(new OnlinePlayer { id = k == 0 ? ServerConfig.MyUid : $"bot_{k}", isBot = k > 0, ready = true });
                done?.Invoke(new MatchSession(info), null);
            });
        }

        private static string Reason(long code, int tutorialLevel)
        {
            if (code == ServerHttp.NoToken) return "Chưa đăng nhập nên chưa vào ván được. Về màn hình chính rồi đăng nhập lại.";
            if (code == 0)
                return ServerConfig.UseLocal
                    ? "Máy chủ trên máy chưa chạy. Mở terminal ở thư mục Server/worker, chạy npm run dev rồi bấm THỬ LẠI."
                    : "Không kết nối được máy chủ Coinpybara. Kiểm tra Wi-Fi hoặc dữ liệu di động rồi thử lại.";
            if (code == 400 && tutorialLevel > 0)
                return ServerConfig.UseLocal
                    ? $"Máy chủ trên máy chưa có màn {tutorialLevel}. Chạy menu Coinpybara ▸ Công cụ lẻ ▸ Xuất kịch bản Hướng dẫn cho máy chủ, chạy lại npm run dev rồi bấm THỬ LẠI."
                    : $"Máy chủ chưa có màn {tutorialLevel}. Thử lại sau nhé!";
            return $"Máy chủ đang gặp lỗi (mã {code}). Thử lại sau nhé!";
        }
    }
}
