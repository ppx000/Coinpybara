#if UNITY_EDITOR || UNITY_STANDALONE
using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using FacebookSettings = Facebook.Unity.Settings.FacebookSettings;

namespace Coinpybara.Account
{
    /// <summary>
    /// Đăng nhập Google / Facebook trên máy tính (Editor + bản Windows): mở trình duyệt tới trang đăng nhập, trình duyệt
    /// trả kết quả về một cổng trên máy (HttpListener), game lấy vé rồi đưa cho Firebase.
    /// <list type="bullet">
    /// <item>Google: OAuth client loại Desktop app (file <c>Assets/Config/GoogleDesktopOAuth.json</c> tải từ Google Cloud),
    /// mã + PKCE, cổng 127.0.0.1 ngẫu nhiên. File nằm NGOÀI Resources (Đợt 4, 30/11/2026) nên không bị đóng vào APK: Editor đọc
    /// thẳng file trong Assets/Config; bản Windows đọc bản chép trong thư mục dữ liệu &lt;tên&gt;_Data (script build
    /// DesktopOAuthBuildCopy chép lúc build). Bản Mac / Linux chưa có bước chép — bấm Google sẽ báo thiếu file.</item>
    /// <item>Facebook: App ID lấy từ Facebook ▸ Edit Settings (Facebook SDK), vé trả trong phần # của địa chỉ
    /// <c>http://localhost:53682/</c> → trang nhỏ chuyển nó thành query để game đọc được.</item>
    /// </list>
    /// Huỷ: người chơi quay lại game mà trình duyệt chưa trả kết quả thì sau <see cref="ReturnGraceSeconds"/> giây coi là huỷ;
    /// không quay lại thì hết <see cref="TimeoutSeconds"/> giây.
    /// </summary>
    public static class DesktopOAuth
    {
        /// <summary>Tên file JSON tải về từ Google Cloud ▸ Credentials ▸ OAuth client Desktop.</summary>
        public const string GoogleClientFile = "GoogleDesktopOAuth.json";
        /// <summary>Thư mục chứa file trong project (dưới Assets/, ngoài Resources — không vào bản build nào).</summary>
        public const string GoogleClientEditorFolder = "Config";

        /// <summary>
        /// Chỗ đọc file: Editor → Assets/Config/…; bản máy tính → thư mục dữ liệu của bản build (Application.dataPath, bản
        /// Windows là &lt;tên&gt;_Data cạnh file exe — DesktopOAuthBuildCopy chép vào lúc build).
        /// </summary>
        public static string GoogleClientPath
        {
            get
            {
#if UNITY_EDITOR
                return Path.Combine(Application.dataPath, GoogleClientEditorFolder, GoogleClientFile);
#else
                return Path.Combine(Application.dataPath, GoogleClientFile);
#endif
            }
        }
        /// <summary>Cổng cố định cho Facebook: <c>http://localhost:53682/</c> phải có trong Valid OAuth Redirect URIs của app Meta.</summary>
        public const int FacebookPort = 53682;
        private const string GraphVersion = "v21.0";
        private const int TimeoutSeconds = 180;
        private const int ReturnGraceSeconds = 3;

        private static readonly HttpClient Http = new HttpClient();

        // ============================================================
        //  GOOGLE
        // ============================================================

        [Serializable] private class GoogleClientJson { public GoogleClient installed; }
        [Serializable] private class GoogleClient { public string client_id; public string client_secret; }
        [Serializable] private class GoogleTokens { public string id_token; public string access_token; }
        [Serializable] private class IdClaims { public string email; public string name; }

        public static Task<ProviderToken> Google()
        {
            string path = GoogleClientPath;
            if (!File.Exists(path))
            {
                Debug.LogError($"[Google] Thiếu {path} (OAuth client loại Desktop app tải từ Google Cloud, đặt ở Assets/{GoogleClientEditorFolder}/{GoogleClientFile}; " +
                               "bản Windows chép lúc build). Xem walkthrough Phụ lục 41.");
                return Task.FromResult(ProviderToken.Of(AuthStatus.Failed));
            }
            GoogleClient client;
            try { client = JsonUtility.FromJson<GoogleClientJson>(File.ReadAllText(path))?.installed; }
            catch (Exception e)
            {
                Debug.LogError($"[Google] Không đọc được {path}: {e.Message}");
                return Task.FromResult(ProviderToken.Of(AuthStatus.Failed));
            }
            if (client == null || string.IsNullOrEmpty(client.client_id) || string.IsNullOrEmpty(client.client_secret))
            {
                Debug.LogError($"[Google] {GoogleClientFile} không có installed.client_id / client_secret — phải là client loại Desktop app.");
                return Task.FromResult(ProviderToken.Of(AuthStatus.Failed));
            }

            string redirect = $"http://127.0.0.1:{FreePort()}/";
            string verifier = RandomUrlSafe(32);
            string challenge = Base64Url(SHA256.Create().ComputeHash(Encoding.ASCII.GetBytes(verifier)));
            string state = RandomUrlSafe(16);
            string url = "https://accounts.google.com/o/oauth2/v2/auth?" + Query(
                ("client_id", client.client_id),
                ("redirect_uri", redirect),
                ("response_type", "code"),
                ("scope", "openid email profile"),
                ("code_challenge", challenge),
                ("code_challenge_method", "S256"),
                ("state", state),
                ("prompt", "select_account"));

            return Browse(AuthProvider.Google, redirect, url, state, false, async q =>
            {
                var form = new FormUrlEncodedContent(new Dictionary<string, string>
                {
                    { "client_id", client.client_id },
                    { "client_secret", client.client_secret },
                    { "code", q["code"] },
                    { "code_verifier", verifier },
                    { "grant_type", "authorization_code" },
                    { "redirect_uri", redirect },
                });
                var resp = await Http.PostAsync("https://oauth2.googleapis.com/token", form).ConfigureAwait(false);
                string body = await resp.Content.ReadAsStringAsync().ConfigureAwait(false);
                if (!resp.IsSuccessStatusCode)
                {
                    Debug.LogError($"[Google] Đổi mã lấy vé lỗi {(int)resp.StatusCode}: {body}");
                    return ProviderToken.Of(AuthStatus.Failed);
                }
                var tokens = JsonUtility.FromJson<GoogleTokens>(body);
                if (tokens == null || string.IsNullOrEmpty(tokens.id_token))
                {
                    Debug.LogError($"[Google] Phản hồi không có id_token: {body}");
                    return ProviderToken.Of(AuthStatus.Failed);
                }
                var claims = JsonUtility.FromJson<IdClaims>(JwtPayload(tokens.id_token)) ?? new IdClaims();
                return new ProviderToken
                {
                    status = AuthStatus.Ok, provider = AuthProvider.Google,
                    idToken = tokens.id_token, accessToken = tokens.access_token,
                    email = claims.email, name = claims.name,
                };
            });
        }

        // ============================================================
        //  FACEBOOK
        // ============================================================

        [Serializable] private class FacebookMe { public string name; public string email; }

        public static Task<ProviderToken> Facebook()
        {
            string appId = FacebookSettings.AppId;
            if (string.IsNullOrEmpty(appId) || appId == "0")
            {
                Debug.LogError("[Facebook] Chưa có App ID — điền ở menu Facebook ▸ Edit Settings. Xem walkthrough Phụ lục 41.");
                return Task.FromResult(ProviderToken.Of(AuthStatus.Failed));
            }

            string redirect = $"http://localhost:{FacebookPort}/";
            string state = RandomUrlSafe(16);
            string url = $"https://www.facebook.com/{GraphVersion}/dialog/oauth?" + Query(
                ("client_id", appId),
                ("redirect_uri", redirect),
                ("response_type", "token"),
                ("scope", "public_profile,email"),
                ("state", state));

            return Browse(AuthProvider.Facebook, redirect, url, state, true, async q =>
            {
                string token = q["access_token"];
                string me = $"https://graph.facebook.com/{GraphVersion}/me?fields=name,email&access_token={Uri.EscapeDataString(token)}";
                var resp = await Http.GetAsync(me).ConfigureAwait(false);
                string body = await resp.Content.ReadAsStringAsync().ConfigureAwait(false);
                FacebookMe info = null;
                if (resp.IsSuccessStatusCode) info = JsonUtility.FromJson<FacebookMe>(body);
                else Debug.LogWarning($"[Facebook] Không đọc được tên / email ({(int)resp.StatusCode}): {body}");
                return new ProviderToken
                {
                    status = AuthStatus.Ok, provider = AuthProvider.Facebook,
                    accessToken = token, name = info?.name, email = info?.email,
                };
            });
        }

        // ============================================================
        //  TRÌNH DUYỆT + CỔNG TRÊN MÁY
        // ============================================================

        /// <summary>
        /// Mở <paramref name="url"/> trong trình duyệt, chờ trình duyệt quay về <paramref name="redirect"/>.
        /// <paramref name="fragment"/>: kết quả nằm sau dấu # (Facebook) → trả một trang nhỏ đọc # rồi gọi lại /done?….
        /// Chạy trên luồng nền; kết quả trả qua Task (người gọi tự về luồng chính).
        /// </summary>
        private static Task<ProviderToken> Browse(AuthProvider p, string redirect, string url, string state, bool fragment,
                                                  Func<Dictionary<string, string>, Task<ProviderToken>> finish)
        {
            var listener = new HttpListener();
            listener.Prefixes.Add(redirect);
            try { listener.Start(); }
            catch (Exception e)
            {
                Debug.LogError($"[{p}] Không mở được cổng {redirect}: {e.Message}");
                return Task.FromResult(ProviderToken.Of(AuthStatus.Failed));
            }

            var result = new TaskCompletionSource<ProviderToken>();
            int answered = 0;   // trình duyệt đã quay về (đặt ở luồng nền, kể cả khi game đang dừng vì mất focus)
            bool left = false;

            Action<bool> onFocus = null;
            onFocus = focused =>
            {
                if (!focused) { left = true; return; }
                if (!left) return;
                // Quay lại game: chờ một chút, trình duyệt vẫn chưa trả thì coi như huỷ.
                Task.Delay(ReturnGraceSeconds * 1000).ContinueWith(_ =>
                {
                    if (Volatile.Read(ref answered) == 0) result.TrySetResult(ProviderToken.Of(AuthStatus.Cancelled));
                });
            };
            Application.focusChanged += onFocus;

            Task.Run(async () =>
            {
                try
                {
                    var r = await Listen(p, listener, state, fragment, () => Interlocked.Exchange(ref answered, 1), finish).ConfigureAwait(false);
                    result.TrySetResult(r);
                }
                catch (HttpRequestException e)
                {
                    Debug.LogWarning($"[{p}] Mất mạng khi lấy vé: {e.Message}");
                    result.TrySetResult(ProviderToken.Of(AuthStatus.Offline));
                }
                catch (Exception e)
                {
                    if (!result.Task.IsCompleted) Debug.LogError($"[{p}] Đăng nhập qua trình duyệt lỗi: {e}");
                    result.TrySetResult(ProviderToken.Of(AuthStatus.Failed));
                }
            });
            Task.Delay(TimeoutSeconds * 1000).ContinueWith(_ =>
            {
                if (result.TrySetResult(ProviderToken.Of(AuthStatus.Cancelled)))
                    Debug.LogWarning($"[{p}] Sau {TimeoutSeconds}s trình duyệt chưa trả kết quả — coi như huỷ.");
            });
            result.Task.ContinueWith(_ =>
            {
                Application.focusChanged -= onFocus;
                try { listener.Close(); } catch (ObjectDisposedException) { }
            });

            Application.OpenURL(url);
            return result.Task;
        }

        private static async Task<ProviderToken> Listen(AuthProvider p, HttpListener listener, string state, bool fragment, Action answered,
                                                        Func<Dictionary<string, string>, Task<ProviderToken>> finish)
        {
            while (true)
            {
                var ctx = await listener.GetContextAsync().ConfigureAwait(false);
                string path = ctx.Request.Url.AbsolutePath;
                var q = ParseQuery(ctx.Request.Url.Query);

                if (path != "/" && path != "/done") { Reply(ctx, 404, string.Empty); continue; }   // favicon…
                // Facebook: kết quả ở sau # (trình duyệt không gửi lên) → trang nhỏ chuyển # thành /done?…
                if (fragment && path == "/" && !q.ContainsKey("error"))
                {
                    Reply(ctx, 200, Page("Đang hoàn tất…",
                        "<script>var h=location.hash.substring(1);location.replace('/done?'+(h||'error=missing_token'));</script>"));
                    continue;
                }

                answered();
                if (q.TryGetValue("error", out string error))
                {
                    bool cancelled = error == "access_denied";
                    Reply(ctx, 200, Page(cancelled ? "Đã huỷ đăng nhập" : "Đăng nhập không thành công", "Quay lại Coinpybara nhé."));
                    if (cancelled) return ProviderToken.Of(AuthStatus.Cancelled);
                    q.TryGetValue("error_description", out string why);
                    Debug.LogError($"[{p}] Trình duyệt trả lỗi {error}: {why}");
                    return ProviderToken.Of(AuthStatus.Failed);
                }
                if (!q.TryGetValue("state", out string got) || got != state)
                {
                    Reply(ctx, 400, Page("Đăng nhập không thành công", "Quay lại Coinpybara và thử lại nhé."));
                    Debug.LogError($"[{p}] state trả về không khớp — bỏ qua kết quả.");
                    return ProviderToken.Of(AuthStatus.Failed);
                }
                string need = p == AuthProvider.Google ? "code" : "access_token";
                if (!q.ContainsKey(need))
                {
                    Reply(ctx, 400, Page("Đăng nhập không thành công", "Quay lại Coinpybara và thử lại nhé."));
                    Debug.LogError($"[{p}] Trình duyệt trả về thiếu {need}: {ctx.Request.Url.Query}");
                    return ProviderToken.Of(AuthStatus.Failed);
                }
                Reply(ctx, 200, Page("Đăng nhập xong!", "Quay lại Coinpybara để chơi tiếp nhé. Có thể đóng thẻ này."));
                return await finish(q).ConfigureAwait(false);
            }
        }

        private static void Reply(HttpListenerContext ctx, int code, string html)
        {
            try
            {
                byte[] bytes = Encoding.UTF8.GetBytes(html);
                ctx.Response.StatusCode = code;
                ctx.Response.ContentType = "text/html; charset=utf-8";
                ctx.Response.ContentLength64 = bytes.Length;
                ctx.Response.OutputStream.Write(bytes, 0, bytes.Length);
                ctx.Response.OutputStream.Close();
            }
            catch (Exception e) { Debug.LogWarning($"[OAuth] Không trả được trang cho trình duyệt: {e.Message}"); }
        }

        private static string Page(string title, string body) =>
            "<!doctype html><html><head><meta charset=\"utf-8\"><title>Coinpybara</title></head>" +
            "<body style=\"font-family:sans-serif;text-align:center;padding-top:80px;background:#FFF6E5;color:#5A3A1A\">" +
            $"<h2>{title}</h2><p>{body}</p></body></html>";

        // ============================================================
        //  TIỆN ÍCH
        // ============================================================

        private static int FreePort()
        {
            var l = new TcpListener(IPAddress.Loopback, 0);
            l.Start();
            int port = ((IPEndPoint)l.LocalEndpoint).Port;
            l.Stop();
            return port;
        }

        private static string Query(params (string key, string value)[] pairs)
        {
            var sb = new StringBuilder();
            foreach (var (k, v) in pairs)
            {
                if (sb.Length > 0) sb.Append('&');
                sb.Append(Uri.EscapeDataString(k)).Append('=').Append(Uri.EscapeDataString(v));
            }
            return sb.ToString();
        }

        private static Dictionary<string, string> ParseQuery(string query)
        {
            var d = new Dictionary<string, string>();
            if (string.IsNullOrEmpty(query)) return d;
            foreach (string part in query.TrimStart('?').Split('&'))
            {
                if (part.Length == 0) continue;
                int eq = part.IndexOf('=');
                string k = eq < 0 ? part : part.Substring(0, eq);
                string v = eq < 0 ? string.Empty : part.Substring(eq + 1);
                d[Uri.UnescapeDataString(k.Replace('+', ' '))] = Uri.UnescapeDataString(v.Replace('+', ' '));
            }
            return d;
        }

        private static string RandomUrlSafe(int bytes)
        {
            var buf = new byte[bytes];
            using (var rng = RandomNumberGenerator.Create()) rng.GetBytes(buf);
            return Base64Url(buf);
        }

        private static string Base64Url(byte[] data) => Convert.ToBase64String(data).TrimEnd('=').Replace('+', '-').Replace('/', '_');

        /// <summary>Phần giữa của JWT (đã giải base64url) — chỉ đọc tên / email, Firebase mới là bên kiểm chữ ký.</summary>
        private static string JwtPayload(string jwt)
        {
            string[] parts = jwt.Split('.');
            if (parts.Length < 2) return "{}";
            string s = parts[1].Replace('-', '+').Replace('_', '/');
            s = s.PadRight(s.Length + (4 - s.Length % 4) % 4, '=');
            return Encoding.UTF8.GetString(Convert.FromBase64String(s));
        }
    }
}
#endif
