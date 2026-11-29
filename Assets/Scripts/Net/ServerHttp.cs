using System;
using System.Text;
using UnityEngine.Networking;

namespace Coinpybara.Net
{
    /// <summary>Gọi HTTP máy chủ kèm vé đăng nhập (POST /v1/solo, /v1/rooms, GET /v1/me, /resume…).</summary>
    public static class ServerHttp
    {
        /// <summary>Mã trả về khi chưa đăng nhập (không có vé để gửi).</summary>
        public const long NoToken = -1;

        /// <summary>done(mã HTTP — 0 = không kết nối được, <see cref="NoToken"/> = chưa đăng nhập, nội dung trả về).</summary>
        public static void Send(string method, string path, string jsonBody, Action<long, string> done)
        {
            ServerConfig.Token(token =>
            {
                if (string.IsNullOrEmpty(token)) { done?.Invoke(NoToken, null); return; }
                string url = $"{ServerConfig.BaseUrl}{path}{(path.Contains("?") ? "&" : "?")}{ServerConfig.IdentityQuery(token)}";
                var req = new UnityWebRequest(url, method) { downloadHandler = new DownloadHandlerBuffer(), timeout = 15 };
                if (jsonBody != null)
                {
                    req.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(jsonBody));
                    req.SetRequestHeader("Content-Type", "application/json");
                }
                var op = req.SendWebRequest();
                op.completed += _ =>
                {
                    long code = req.result == UnityWebRequest.Result.ConnectionError ? 0 : req.responseCode;
                    string text = req.downloadHandler?.text;
                    req.Dispose();
                    done?.Invoke(code, text);
                };
            });
        }

        public static void Get(string path, Action<long, string> done) => Send("GET", path, null, done);

        /// <summary>
        /// "Làm ấm": gọi nhẹ GET /v1/health lúc vào màn hình chính (user chốt 29/11/2026) — lấy sẵn vé đăng nhập, phân giải
        /// tên miền, bắt tay mã hoá và đánh thức máy chủ, để lần bấm Lập đội / Ghép bàn đầu tiên khỏi chờ thêm ~1 giây.
        /// Không báo gì cho người chơi; hỏng thì thôi (lần gọi thật sẽ tự báo lỗi như cũ).
        /// </summary>
        public static void WarmUp() => Get("/v1/health", (code, _) =>
            UnityEngine.Debug.Log($"[Máy chủ] Làm ấm: {(code == 200 ? "ok" : $"mã {code}")}"));
        public static void Post(string path, string jsonBody, Action<long, string> done) => Send("POST", path, jsonBody ?? "{}", done);
    }
}
