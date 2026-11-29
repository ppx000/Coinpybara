using System;
using System.Text;
using UnityEngine.Networking;

namespace Coinpybara.Net
{
    /// <summary>Gọi HTTP máy chủ kèm vé đăng nhập (POST /v1/solo, /v1/rooms, GET /v1/me, /resume…).</summary>
    public static class ServerHttp
    {
        /// <summary>done(mã HTTP — 0 = không kết nối được / chưa đăng nhập, nội dung trả về).</summary>
        public static void Send(string method, string path, string jsonBody, Action<long, string> done)
        {
            ServerConfig.Token(token =>
            {
                if (string.IsNullOrEmpty(token)) { done?.Invoke(0, null); return; }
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
        public static void Post(string path, string jsonBody, Action<long, string> done) => Send("POST", path, jsonBody ?? "{}", done);
    }
}
