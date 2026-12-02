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
                var req = new UnityWebRequest(ServerConfig.Url(ServerConfig.BaseUrl, path), method) { downloadHandler = new DownloadHandlerBuffer(), timeout = 15 };
                // Vé ở header, không ở địa chỉ (lỗi 6.6).
                req.SetRequestHeader("Authorization", ServerConfig.AuthHeader(token));
                string sid = ServerConfig.SessionId;
                if (!string.IsNullOrEmpty(sid)) req.SetRequestHeader(ServerConfig.SessionHeader, sid);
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
        /// GET không kèm vé (GET /v1/health — giờ máy chủ, hỏi được cả khi chưa đăng nhập: màn Loading, Đợt 5).
        /// done(mã HTTP — 0 = không kết nối được, nội dung trả về).
        /// </summary>
        public static void GetPublic(string path, Action<long, string> done) => Raw("GET", path, null, null, done);

        /// <summary>
        /// POST kèm vé ở header <c>Authorization: Bearer</c> (POST /v1/account/delete — Đợt 4). Vé do người gọi đưa: Firebase ID
        /// token thật (máy chủ xoá đúng uid trong vé), kể cả khi đang dùng máy chủ trên máy.
        /// </summary>
        public static void PostBearer(string path, string idToken, string jsonBody, Action<long, string> done)
            => Raw("POST", path, idToken, jsonBody ?? "{}", done);

        private static void Raw(string method, string path, string bearer, string jsonBody, Action<long, string> done)
        {
            var req = new UnityWebRequest($"{ServerConfig.BaseUrl}{path}", method) { downloadHandler = new DownloadHandlerBuffer(), timeout = 15 };
            if (!string.IsNullOrEmpty(bearer)) req.SetRequestHeader("Authorization", "Bearer " + bearer);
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
        }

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
