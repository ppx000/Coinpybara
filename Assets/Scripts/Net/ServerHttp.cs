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
        public static void Send(string method, string path, string jsonBody, Action<long, string> done, int timeoutSeconds = 15)
        {
            ServerConfig.Token(token =>
            {
                if (string.IsNullOrEmpty(token)) { done?.Invoke(NoToken, null); return; }
                var req = new UnityWebRequest(ServerConfig.Url(ServerConfig.BaseUrl, path), method) { downloadHandler = new DownloadHandlerBuffer(), timeout = timeoutSeconds };
                // Vé ở header, không ở địa chỉ (lỗi 6.6).
                req.SetRequestHeader("Authorization", ServerConfig.AuthHeader(token));
                req.SetRequestHeader(ServerConfig.VersionHeader, UnityEngine.Application.version);
                req.SetRequestHeader(ServerConfig.PlatformHeader, ServerConfig.PlatformName);
                string sid = ServerConfig.SessionId;
                if (!string.IsNullOrEmpty(sid)) req.SetRequestHeader(ServerConfig.SessionHeader, sid);
                if (jsonBody != null)
                {
                    req.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(jsonBody));
                    req.SetRequestHeader("Content-Type", "application/json");
                }
                var op = req.SendWebRequest();
                op.completed += _ => Finish(req, done);
            });
        }

        public static void Get(string path, Action<long, string> done) => Send("GET", path, null, done);

        /// <summary>
        /// GET không kèm vé (GET /v1/health — giờ máy chủ, hỏi được cả khi chưa đăng nhập: màn Loading, Đợt 5).
        /// done(mã HTTP — 0 = không kết nối được, nội dung trả về).
        /// </summary>
        public static void GetPublic(string path, Action<long, string> done) => Raw("GET", path, null, null, done);

        /// <summary>
        /// GET không kèm vé, có <c>If-None-Match</c> (GET /v1/config — <see cref="GameConfig"/>): máy chủ trả 304 không thân khi bản đang
        /// giữ còn mới. <paramref name="etag"/> đã gồm dấu ngoặc kép (đúng như header ETag của máy chủ).
        /// </summary>
        public static void GetPublicIfNoneMatch(string path, string etag, Action<long, string> done) => Raw("GET", path, null, null, done, ifNoneMatch: etag);

        /// <summary>
        /// POST kèm vé ở header <c>Authorization: Bearer</c> (POST /v1/account/delete — Đợt 4; gắn email /v1/account/email/* —
        /// lỗi 4.10). Vé do người gọi đưa: Firebase ID token thật (máy chủ làm đúng uid trong vé), kể cả khi đang dùng máy chủ
        /// trên máy. Kèm mã phiên máy (máy đã bị máy khác đẩy ra thì máy chủ từ chối 403 'kicked' ở lệnh cần phiên).
        /// </summary>
        public static void PostBearer(string path, string idToken, string jsonBody, Action<long, string> done)
            => Raw("POST", path, idToken, jsonBody ?? "{}", done, withSession: true);

        private static void Raw(string method, string path, string bearer, string jsonBody, Action<long, string> done, bool withSession = false, string ifNoneMatch = null)
        {
            var req = new UnityWebRequest($"{ServerConfig.BaseUrl}{path}", method) { downloadHandler = new DownloadHandlerBuffer(), timeout = 15 };
            if (!string.IsNullOrEmpty(bearer)) req.SetRequestHeader("Authorization", "Bearer " + bearer);
            req.SetRequestHeader(ServerConfig.VersionHeader, UnityEngine.Application.version);
            req.SetRequestHeader(ServerConfig.PlatformHeader, ServerConfig.PlatformName);
            if (!string.IsNullOrEmpty(ifNoneMatch)) req.SetRequestHeader("If-None-Match", ifNoneMatch);
            string sid = withSession ? ServerConfig.SessionId : null;
            if (!string.IsNullOrEmpty(sid)) req.SetRequestHeader(ServerConfig.SessionHeader, sid);
            if (jsonBody != null)
            {
                req.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(jsonBody));
                req.SetRequestHeader("Content-Type", "application/json");
            }
            var op = req.SendWebRequest();
            op.completed += _ => Finish(req, done);
        }

        /// <summary>
        /// Trả kết quả cho bên gọi. Lời từ chối chung (bị đẩy ra, bảo trì, bắt cập nhật, bị khoá — rà lỗi 02/12) xử lý một chỗ
        /// (Coinpybara.Account.ServerRefusal: về màn Loading…) trước, rồi vẫn trả mã cho bên gọi để nó không kẹt trạng thái.
        /// </summary>
        private static void Finish(UnityWebRequest req, Action<long, string> done)
        {
            long code = req.result == UnityWebRequest.Result.ConnectionError ? 0 : req.responseCode;
            string text = req.downloadHandler?.text;
            req.Dispose();
            Coinpybara.Account.ServerRefusal.FromHttp(code, text);
            done?.Invoke(code, text);
        }

        /// <summary>
        /// "Làm ấm": gọi nhẹ GET /v1/health lúc vào màn hình chính (user chốt 29/11/2026) — lấy sẵn vé đăng nhập, phân giải
        /// tên miền, bắt tay mã hoá và đánh thức máy chủ, để lần bấm Lập đội / Ghép bàn đầu tiên khỏi chờ thêm ~1 giây.
        /// Không báo gì cho người chơi; hỏng thì thôi (lần gọi thật sẽ tự báo lỗi như cũ).
        /// </summary>
        public static void WarmUp() => Get("/v1/health", (code, _) =>
            UnityEngine.Debug.Log($"[Máy chủ] Làm ấm: {(code == 200 ? "ok" : $"mã {code}")}"));
        public static void Post(string path, string jsonBody, Action<long, string> done, int timeoutSeconds = 15) => Send("POST", path, jsonBody ?? "{}", done, timeoutSeconds);
    }
}
