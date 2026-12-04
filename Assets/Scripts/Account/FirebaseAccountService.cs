using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Firebase;
using Firebase.Extensions;
using Newtonsoft.Json.Linq;
using UnityEngine;
using Coinpybara.Mail;
using Coinpybara.Net;
using Coinpybara.Tutorial;
using FB = Firebase.Auth;

namespace Coinpybara.Account
{
    /// <summary>
    /// Tài khoản thật qua Firebase Authentication. Đợt 1: khách ẩn danh + Email/mật khẩu. Đợt 2: Google + Facebook
    /// (vé lấy qua <see cref="ProviderLogin"/>, tuỳ nền tảng). Project Firebase coinpybara-a7d66, cấu hình ở
    /// Assets/google-services.json (Editor dùng StreamingAssets/google-services-desktop.json).
    ///
    /// Firebase xác minh email và đặt lại mật khẩu bằng LINK trong thư (không phải mã 6 số): đăng ký xong gửi thư,
    /// người chơi bấm link rồi về game bấm TÔI ĐÃ XÁC MINH (<see cref="CheckEmailVerified"/>).
    ///
    /// Xoá tài khoản (khách lẫn đã liên kết): máy chủ Coinpybara xoá hộ bằng quyền quản trị Firebase (POST /v1/account/delete,
    /// Đợt 4 — Firebase phía máy đòi "vừa đăng nhập gần đây" nên khách cũ không xoá / đăng xuất được).
    ///
    /// Thêm email (Cài đặt): máy chủ gửi thư xác minh trước, chỉ gắn email khi đã xác minh (lỗi 4.10 — <see cref="LinkEmail"/>).
    ///
    /// Bảo trì / bắt buộc cập nhật: máy chủ báo qua GET /v1/health (<see cref="ServerStatus"/>, 02/12/2026 — bản giả
    /// LocalAccountService + FakeAuthConfig đã bỏ). Tên người chơi DUY NHẤT (K19, 03/12/2026): máy chủ giữ danh bạ tên, đặt / đổi tên
    /// phải giữ chỗ được trước (<see cref="CheckName"/>, <see cref="ClaimNameOnServer"/>). Hộp thư + quà do MÁY CHỦ tạo
    /// (Đợt 6: quà chào mừng ở POST /v1/account/init, quà liên kết ở POST /v1/account/linked — <see cref="NotifyLinked"/>). Apple: trả NotSupported.
    /// </summary>
    public class FirebaseAccountService : IAccountService
    {
        private const string KName = "coinpybara.account.name";
        /// <summary>
        /// Cờ cũ dùng chung cả máy (trước 30/11/2026) — chỉ còn để dọn: Đăng xuất tài khoản A rồi đăng nhập B (Google, email đã
        /// xác minh) thì B nhận quà liên kết của A (lỗi soát #5). Khoá này chỉ còn để dọn.
        /// </summary>
        public const string KPendingLinkGift = "coinpybara.link.pendingGift";
        /// <summary>
        /// + uid: khách đã gắn email nhưng chưa xác minh — xác minh xong mới gửi quà liên kết (lỗi soát #5: cờ theo tài khoản,
        /// không theo máy). Xoá khi gửi quà hoặc xoá tài khoản. Chỉ còn cho tài khoản gắn email theo cách cũ (trước 02/12/2026,
        /// lỗi 4.10): nay email chỉ gắn khi đã xác minh nên quà gửi ngay lúc gắn (<see cref="FinishLinkEmail"/>).
        /// </summary>
        private const string KPendingLinkGiftFor = "coinpybara.link.pendingGift.";
        /// <summary>
        /// + uid: tài khoản này chưa xong màn Đặt tên (Đợt 4, 30/11/2026). Ghi ngay khi tạo tài khoản mới (khách, Email, Google /
        /// Facebook — trước khi xoá tên tự chép), xoá khi Đặt tên xong hoặc xoá tài khoản. Còn cờ thì luôn vào màn Đặt tên, kể
        /// cả khi Firebase vẫn giữ tên Google (xoá tên lỗi). Chỉ nhớ trên máy này: thoát dở ở máy A rồi đặt tên ở máy B thì
        /// máy A bị hỏi tên lại một lần.
        /// </summary>
        private const string KProfilePending = "coinpybara.account.profilePending.";
        /// <summary>
        /// Email đang gắn (Thêm email bước 2): ghi TRƯỚC khi máy chủ gắn, xoá khi đăng nhập lại bằng email xong. Máy chủ gắn xong
        /// thì thu hồi vé khách; app chưa kịp đăng nhập lại mà mở lại game → ResumeSession báo hết phiên kèm email này (rà lỗi
        /// 02/12 #7) thay vì giữ phiên khách đã hỏng.
        /// </summary>
        private const string KLinkingEmail = "coinpybara.link.emailInProgress";
        /// <summary>Lệnh máy chủ xoá tài khoản Firebase của người gửi vé (Server/worker — Đợt 4).</summary>
        private const string DeletePath = "/v1/account/delete";
        /// <summary>Lệnh máy chủ gắn email sau khi xác minh (lỗi 4.10 — Server/worker/src/game/emailLink.ts).</summary>
        private const string EmailStartPath = "/v1/account/email/start";
        private const string EmailFinishPath = "/v1/account/email/finish";
        /// <summary>Tên duy nhất (K19 — Server/worker/src/game/names.ts): hỏi tên đã có người khác dùng chưa / giữ chỗ tên.</summary>
        private const string NameCheckPath = "/v1/name/check";
        private const string NameClaimPath = "/v1/name/claim";
        private const int MaxTries = 5;
        private const int LockSeconds = 300;

        private Task<bool> init;
        private FB.FirebaseAuth auth;
        private int loginFails;

        public event Action NameChanged;
        public event Action LinksChanged;

        // ============================================================
        //  THUỘC TÍNH (đọc từ người dùng Firebase đang đăng nhập; trước khi khởi tạo xong thì như chưa có phiên)
        // ============================================================

        private FB.FirebaseUser User => auth?.CurrentUser;

        public bool HasSession => User != null;
        /// <summary>Khách = chưa có cách đăng nhập nào đã xác minh (email gắn mà chưa bấm link vẫn tính là khách).</summary>
        public bool IsGuest => User != null && Links.Count == 0;
        public bool NeedsProfile => ProfilePending(User);

        public string SuggestedName
        {
            get
            {
                var u = User;
                if (u?.ProviderData == null) return null;
                foreach (var p in u.ProviderData)
                {
                    if (p == null || string.IsNullOrWhiteSpace(p.DisplayName)) continue;
                    if (p.ProviderId == "google.com" || p.ProviderId == "facebook.com") return p.DisplayName.Trim();
                }
                return null;
            }
        }
        public bool IsLinked => User != null && Links.Count > 0;

        public string DisplayName
        {
            get
            {
                var u = User;
                if (u != null && !string.IsNullOrEmpty(u.DisplayName)) return u.DisplayName;
                return PlayerPrefs.GetString(KName, AuthText.DefaultName);
            }
        }

        public string AuthUid => User?.UserId;

        public void GetIdToken(Action<string> done)
        {
            var u = User;
            if (u == null) { done?.Invoke(null); return; }
            // false: dùng vé đang có nếu còn hạn, sắp hết thì Firebase tự đổi vé mới.
            u.TokenAsync(false).ContinueWithOnMainThread(t =>
            {
                if (t.IsFaulted || t.IsCanceled)
                {
                    Debug.LogWarning($"[Firebase] Không lấy được vé đăng nhập: {t.Exception?.GetBaseException().Message}");
                    done?.Invoke(null);
                    return;
                }
                done?.Invoke(t.Result);
            });
        }

        /// <summary>ID hiển thị 1234-5678, suy ra cố định từ UID Firebase.</summary>
        public string PlayerId
        {
            get
            {
                var u = User;
                if (u == null) return "0000-0000";
                uint h = 2166136261;
                foreach (char c in u.UserId) h = (h ^ c) * 16777619;
                uint n = h % 100000000u;
                return (n / 10000).ToString("0000") + "-" + (n % 10000).ToString("0000");
            }
        }

        public IReadOnlyList<LinkedLogin> Links
        {
            get
            {
                var list = new List<LinkedLogin>();
                var u = User;
                if (u == null || u.IsAnonymous) return list;
                foreach (var info in u.ProviderData)
                {
                    switch (info.ProviderId)
                    {
                        case "password":
                            // Email chưa xác minh (có thể gõ sai) không tính là đã liên kết.
                            if (u.IsEmailVerified) list.Add(new LinkedLogin { provider = AuthProvider.Email, label = AuthText.Mask(info.Email) });
                            break;
                        case "google.com": list.Add(new LinkedLogin { provider = AuthProvider.Google, label = AuthText.Mask(info.Email) }); break;
                        case "facebook.com": list.Add(new LinkedLogin { provider = AuthProvider.Facebook, label = info.DisplayName }); break;
                        case "apple.com": list.Add(new LinkedLogin { provider = AuthProvider.Apple, label = "email ẩn" }); break;
                    }
                }
                return list;
            }
        }

        /// <summary>
        /// Tài khoản Email vừa đăng ký, chưa bấm link xác minh (chỉ có "password", chưa đặt tên). Khách đã chơi rồi gắn email
        /// (đã có tên) thì không chặn ở màn Xác minh — quà liên kết chờ tới khi xác minh.
        /// </summary>
        private static bool Unverified(FB.FirebaseUser u)
        {
            if (u == null || u.IsAnonymous || u.IsEmailVerified || !string.IsNullOrEmpty(u.DisplayName)) return false;
            foreach (var info in u.ProviderData) if (info.ProviderId != "password") return false;
            return true;
        }


        /// <summary>Chưa xong màn Đặt tên: chưa có tên, hoặc còn cờ <see cref="KProfilePending"/> của tài khoản này.</summary>
        private static bool ProfilePending(FB.FirebaseUser u)
            => u != null && (string.IsNullOrEmpty(u.DisplayName) || PlayerPrefs.GetInt(KProfilePending + u.UserId, 0) == 1);

        private static void MarkProfilePending(FB.FirebaseUser u)
        {
            PlayerPrefs.SetInt(KProfilePending + u.UserId, 1);
            PlayerPrefs.Save();
        }

        // ============================================================
        //  TÊN
        // ============================================================

        /// <summary>
        /// Hỏi máy chủ tên đã có NGƯỜI KHÁC dùng chưa (K19: so chính xác — hoa / thường và dấu là tên khác nhau; tên của chính
        /// mình thì không tính). Chỉ để báo sớm cho người chơi: không giữ chỗ. Không hỏi được (mất mạng, máy chủ lỗi — đã log) thì
        /// trả "chưa ai dùng"; bước LƯU / TẠO NHÂN VẬT giữ chỗ lại một lần nữa (<see cref="ClaimNameOnServer"/>) và báo lỗi thật.
        /// </summary>
        public void CheckName(string name, Action<bool> done)
        {
            ServerHttp.Post(NameCheckPath, new JObject { ["name"] = name }.ToString(Newtonsoft.Json.Formatting.None), (code, text) =>
            {
                JObject o = null;
                try { if (!string.IsNullOrEmpty(text)) o = JObject.Parse(text); }
                catch (Exception) { o = null; }
                var taken = o?["taken"];
                if (code == 200 && taken != null && taken.Type == JTokenType.Boolean)
                {
                    done?.Invoke((bool)taken);
                    return;
                }
                if (code == 0) Debug.LogWarning($"[Tên] Không kiểm được tên trùng: không kết nối được {ServerConfig.Label}.");
                else Debug.LogError($"[Tên] Máy chủ trả HTTP {code} khi kiểm tên trùng — {text}");
                done?.Invoke(false);
            });
        }

        /// <summary>
        /// Giữ chỗ tên ở máy chủ (K19): trống hoặc của chính tài khoản này thì Ok (tên cũ của tài khoản được trả lại), của người
        /// khác thì NameTaken. Làm TRƯỚC khi lưu tên vào Firebase: tên bị lấy mất thì không đổi gì. Lỡ giữ chỗ xong mà Firebase
        /// lưu hỏng thì lần nhận phiên sau máy chủ tự kéo danh bạ về đúng tên Firebase (syncName).
        /// </summary>
        private Task<AuthResult> ClaimNameOnServer(string name)
        {
            var reply = new TaskCompletionSource<AuthResult>();
            ServerHttp.Post(NameClaimPath, new JObject { ["name"] = name }.ToString(Newtonsoft.Json.Formatting.None),
                            (code, text) => reply.TrySetResult(NameClaimReply(code, text)));
            return reply.Task;
        }

        /// <summary>Trả lời của POST /v1/name/claim → trạng thái.</summary>
        private static AuthResult NameClaimReply(long code, string text)
        {
            if (code == 0)
            {
                Debug.LogWarning($"[Tên] Giữ chỗ tên: không kết nối được {ServerConfig.Label}.");
                return AuthResult.Of(AuthStatus.Offline);
            }
            if (code == ServerHttp.NoToken) return AuthResult.Of(AuthStatus.SessionExpired);
            JObject o = null;
            try { if (!string.IsNullOrEmpty(text)) o = JObject.Parse(text); }
            catch (Exception) { o = null; }
            var okToken = o?["ok"];
            if (code == 200 && okToken != null && okToken.Type == JTokenType.Boolean && (bool)okToken) return AuthResult.Of(AuthStatus.Ok);
            string why = (string)o?["code"] ?? (string)o?["error"];
            switch (why)
            {
                case "taken": return AuthResult.Of(AuthStatus.NameTaken);
                case "unauthorized": return AuthResult.Of(AuthStatus.SessionExpired);
                case "kicked": return AuthResult.Of(AuthStatus.Kicked);   // ServerHttp đã đưa về màn Loading (ServerRefusal)
            }
            if (code == 404) Debug.LogError($"[Tên] Máy chủ chưa có lệnh POST {NameClaimPath} (404) — chưa deploy? {ServerConfig.Label}.");
            else Debug.LogError($"[Tên] Giữ chỗ tên: máy chủ trả HTTP {code} {why} — {text}");
            return AuthResult.Of(AuthStatus.Failed);
        }

        /// <summary>
        /// Đổi tên (Đợt 4): giữ chỗ tên ở máy chủ trước (K19 — tên của người khác → NameTaken), rồi chờ Firebase lưu xong mới ghi
        /// tên trên máy, báo <see cref="NameChanged"/> và trả Ok — lúc đó DisplayName đã là tên mới. Lỗi thì không đụng gì (mất mạng → Offline).
        /// </summary>
        public void Rename(string name, Action<AuthResult> done)
        {
            Run(done, false, () =>
            {
                var u = User;
                if (u == null) return Task.FromResult(AuthResult.Of(AuthStatus.SessionExpired));
                string n = name.Trim();
                return ClaimNameOnServer(n).ContinueWithOnMainThread(c =>
                {
                    if (!c.Result.Ok) return Task.FromResult(c.Result);
                    return u.UpdateUserProfileAsync(new FB.UserProfile { DisplayName = n }).ContinueWithOnMainThread(t =>
                    {
                        if (t.IsFaulted) return Map(t.Exception);
                        if (t.IsCanceled)
                        {
                            Debug.LogError("[Firebase] Đổi tên bị huỷ giữa chừng.");
                            return AuthResult.Of(AuthStatus.Failed);
                        }
                        PlayerPrefs.SetString(KName, n);
                        PlayerPrefs.Save();
                        NameChanged?.Invoke();
                        return AuthResult.Of(AuthStatus.Ok);
                    });
                }).Unwrap();
            });
        }

        // ============================================================
        //  PHIÊN
        // ============================================================

        public void ResumeSession(Action<AuthResult> done)
        {
            Run(done, true, () =>
            {
                var u = User;
                if (u == null) return Task.FromResult(AuthResult.Of(AuthStatus.NoSession));
                // Hỏi lại máy chủ: tài khoản còn không, có bị vô hiệu hoá không, đã xác minh email chưa.
                return u.ReloadAsync().ContinueWithOnMainThread(t =>
                {
                    if (t.IsFaulted)
                    {
                        var fe = t.Exception?.GetBaseException() as FirebaseException;
                        var code = fe != null ? (FB.AuthError)fe.ErrorCode : FB.AuthError.None;
                        Debug.LogWarning($"[Firebase] ResumeSession: hỏi lại tài khoản lỗi {code} — {t.Exception?.GetBaseException().Message}");
                        var r = Map(t.Exception);
                        if (r.status == AuthStatus.Offline) return r;
                        if (r.status == AuthStatus.Banned)
                        {
                            r.bannedWho = "ID " + PlayerId;   // đọc TRƯỚC khi đăng xuất (rà lỗi 02/12 #8 — trước đây ra 0000-0000)
                            SignOutHere();
                            return r;
                        }
                        bool revoked = code == FB.AuthError.UserTokenExpired || code == FB.AuthError.InvalidUserToken;
                        // Khách đang gắn email (máy chủ gắn xong → thu hồi vé) mà app chưa kịp đăng nhập lại bằng email (mất mạng,
                        // tắt app — rà lỗi 02/12 #7): tài khoản giờ là tài khoản email, báo đăng nhập bằng email đó.
                        string linking = PlayerPrefs.GetString(KLinkingEmail, string.Empty);
                        if (u.IsAnonymous && revoked && linking.Length > 0)
                        {
                            SignOutHere();
                            return new AuthResult { status = AuthStatus.SessionExpired, email = linking };
                        }
                        // Chỉ kết thúc phiên khi chắc chắn tài khoản không còn dùng được: đã bị xoá, hoặc phiên bị thu hồi
                        // (đổi mật khẩu) với tài khoản không phải khách. Vé khách không bao giờ tự hết hạn (mục 7).
                        bool gone = code == FB.AuthError.UserNotFound || (!u.IsAnonymous && revoked);
                        if (gone)
                        {
                            SignOutHere();
                            return AuthResult.Of(AuthStatus.SessionExpired);
                        }
                        // Lỗi khác: giữ phiên đã lưu, vào game như bình thường.
                        var cached = User;
                        if (cached == null) return AuthResult.Of(AuthStatus.NoSession);
                        return new AuthResult { status = AuthStatus.Ok, needsProfile = ProfilePending(cached) };
                    }
                    var user = User;
                    if (user == null) return AuthResult.Of(AuthStatus.NoSession);
                    PlayerPrefs.DeleteKey(KLinkingEmail);   // phiên còn dùng được: không có lượt gắn email nào bỏ dở
                    if (Unverified(user)) return new AuthResult { status = AuthStatus.EmailUnverified, email = user.Email };
                    CacheName(user);
                    GrantPendingLinkGift(user);
                    return new AuthResult { status = AuthStatus.Ok, needsProfile = ProfilePending(user) };
                });
            });
        }

        public void SignIn(AuthProvider p, Action<AuthResult> done)
        {
            if (p == AuthProvider.Guest)
            {
                Run(done, true, () => auth.SignInAnonymouslyAsync().ContinueWithOnMainThread(t =>
                {
                    if (t.IsFaulted) return Map(t.Exception);
                    var user = t.Result?.User;
                    if (user == null)
                    {
                        Debug.LogError("[Firebase] Đăng nhập khách xong mà không có người dùng.");
                        return AuthResult.Of(AuthStatus.Failed);
                    }
                    // Đang có khách lưu trên máy thì Firebase trả lại ĐÚNG khách đó (Đợt 4: phiên lưu về chậm hơn 3 s nên bị đưa
                    // ra màn Đăng nhập). Khách đã xong Đặt tên → vào lại, không qua Đặt tên, không xoá tiến độ.
                    // Khách chưa có tên (mới tạo, hoặc chưa xong Đặt tên) → cờ "chưa xong hồ sơ" → màn Đặt tên.
                    if (string.IsNullOrEmpty(user.DisplayName)) MarkProfilePending(user);
                    else if (!ProfilePending(user))
                    {
                        Debug.LogWarning($"[Firebase] CHƠI NGAY trả lại khách cũ \"{user.DisplayName}\" (phiên lưu về muộn) — vào lại khách này.");
                        CacheName(user);
                    }
                    LinksChanged?.Invoke();
                    return new AuthResult { status = AuthStatus.Ok, needsProfile = ProfilePending(user) };
                }));
                return;
            }
            if (!IsSocial(p))
            {
                done?.Invoke(AuthResult.Of(AuthStatus.NotSupported));   // Apple: chưa làm
                return;
            }
            Run(done, true, () => ProviderLogin.Get(p).ContinueWithOnMainThread(tt =>
            {
                var tok = tt.Result;
                return tok.status == AuthStatus.Ok ? SignInWithToken(tok) : Task.FromResult(AuthResult.Of(tok.status));
            }).Unwrap());
        }

        /// <summary>
        /// Đăng nhập Firebase bằng vé Google/Facebook. Tài khoản vừa tạo: Firebase tự chép tên Google/Facebook vào DisplayName
        /// → xoá đi để vẫn qua màn Đặt tên (đồng ý Điều khoản; thoát giữa chừng thì lần sau vẫn vào Đặt tên), tên đó chỉ điền sẵn.
        /// Cờ "chưa xong hồ sơ" (<see cref="KProfilePending"/>) ghi TRƯỚC khi xoá tên: xoá tên lỗi thì vẫn vào màn Đặt tên.
        /// </summary>
        private Task<AuthResult> SignInWithToken(ProviderToken tok)
        {
            return auth.SignInAndRetrieveDataWithCredentialAsync(tok.ToCredential()).ContinueWithOnMainThread(t =>
            {
                if (t.IsFaulted)
                {
                    // Email Facebook trùng một tài khoản đã có (Email/Google) — Firebase "một tài khoản mỗi email".
                    if (ErrorCode(t.Exception) == FB.AuthError.AccountExistsWithDifferentCredentials)
                        return Task.FromResult(new AuthResult { status = AuthStatus.EmailUsedByOtherMethod, email = tok.email });
                    var r = ProviderFailure(tok.provider, "SignIn", t.Exception);
                    // Chưa có ID (đăng nhập hỏng): hộp TÀI KHOẢN BỊ KHOÁ ghi cách đăng nhập + email (rà lỗi 02/12 #8).
                    if (r.status == AuthStatus.Banned) r.bannedWho = $"{AuthText.Name(tok.provider)} {tok.email}".Trim();
                    return Task.FromResult(r);
                }
                loginFails = 0;
                var user = t.Result.User;
                if (!JustCreated(user))
                {
                    CacheName(user);
                    LinksChanged?.Invoke();
                    // Tài khoản cũ còn cờ "chưa xong hồ sơ" (thoát dở màn Đặt tên) → Đặt tên, điền sẵn tên Google/Facebook.
                    return Task.FromResult(new AuthResult { status = AuthStatus.Ok, needsProfile = ProfilePending(user), suggestedName = tok.name, email = tok.email });
                }
                string suggested = !string.IsNullOrEmpty(tok.name) ? tok.name : user.DisplayName;
                MarkProfilePending(user);
                return user.UpdateUserProfileAsync(new FB.UserProfile { DisplayName = string.Empty }).ContinueWithOnMainThread(u =>
                {
                    // Cờ đã giữ trạng thái "chưa đặt tên" nên vẫn vào màn Đặt tên — nhưng Firebase còn mang tên Google/Facebook: báo lỗi.
                    if (u.IsFaulted) Debug.LogError($"[Firebase] Xoá tên tự chép từ {tok.provider} lỗi: {u.Exception?.GetBaseException().Message}");
                    else if (!string.IsNullOrEmpty(User?.DisplayName)) Debug.LogError($"[Firebase] Đã xoá tên nhưng DisplayName vẫn là \"{User.DisplayName}\".");
                    LinksChanged?.Invoke();
                    return new AuthResult { status = AuthStatus.Ok, needsProfile = true, suggestedName = suggested, email = tok.email };
                });
            }).Unwrap();
        }

        /// <summary>
        /// Tài khoản vừa được tạo trong lần đăng nhập này (bản Unity của Firebase không có IsNewUser): giờ tạo = giờ đăng nhập.
        /// Thiếu thời điểm thì báo lỗi và coi là tài khoản cũ — không bao giờ xoá tên của tài khoản đã có.
        /// </summary>
        private static bool JustCreated(FB.FirebaseUser u)
        {
            var m = u?.Metadata;
            if (m == null || m.CreationTimestamp.Year < 2000 || m.LastSignInTimestamp.Year < 2000)
            {
                Debug.LogError($"[Firebase] Không đọc được thời điểm tạo / đăng nhập của tài khoản ({m?.CreationTimestamp} / {m?.LastSignInTimestamp}) — coi là tài khoản cũ.");
                return false;
            }
            return Math.Abs((m.LastSignInTimestamp - m.CreationTimestamp).TotalSeconds) < NewUserSeconds;
        }

        private const double NewUserSeconds = 10;

        private static bool IsSocial(AuthProvider p) => p == AuthProvider.Google || p == AuthProvider.Facebook;

        public void SignInEmail(string email, string password, Action<AuthResult> done)
        {
            Run(done, true, () => auth.SignInWithEmailAndPasswordAsync(email.Trim(), password).ContinueWithOnMainThread(t =>
            {
                if (t.IsFaulted)
                {
                    var r = Map(t.Exception);
                    if (r.status == AuthStatus.Banned) r.bannedWho = "Email " + email.Trim();   // chưa có ID (rà lỗi 02/12 #8)
                    // Firebase bật chống dò email (Editor): sai email hoặc sai mật khẩu đều trả
                    // AuthError.Failure + "An internal error has occurred" thay vì WrongPassword.
                    if (r.status == AuthStatus.Failed)
                    {
                        var fe = t.Exception?.GetBaseException() as FirebaseException;
                        if (fe != null && (FB.AuthError)fe.ErrorCode == FB.AuthError.Failure)
                            r = AuthResult.Of(AuthStatus.WrongCredentials);
                    }
                    if (r.status != AuthStatus.WrongCredentials) return r;
                    // Firebase không nói còn mấy lần — đếm trên máy để hiện "còn N lần thử" và khoá 5 phút như thiết kế.
                    loginFails++;
                    if (loginFails >= MaxTries)
                    {
                        loginFails = 0;
                        return new AuthResult { status = AuthStatus.TooManyAttempts, lockSeconds = LockSeconds };
                    }
                    r.triesLeft = MaxTries - loginFails;
                    return r;
                }
                loginFails = 0;
                var user = t.Result.User;
                if (Unverified(user))
                {
                    user.SendEmailVerificationAsync();   // gửi lại thư, người chơi sang màn Xác minh
                    return new AuthResult { status = AuthStatus.EmailUnverified, email = user.Email };
                }
                CacheName(user);
                LinksChanged?.Invoke();
                return new AuthResult { status = AuthStatus.Ok, needsProfile = ProfilePending(user) };
            }));
        }

        public void RegisterEmail(string email, string password, Action<AuthResult> done)
        {
            // serverGate (rà lỗi 02/12 #32): Đăng ký, TÔI ĐÃ XÁC MINH, BẮT ĐẦU cũng xét bảo trì / bắt cập nhật như các nút đăng nhập.
            Run(done, true, () => auth.CreateUserWithEmailAndPasswordAsync(email.Trim(), password).ContinueWithOnMainThread(t =>
            {
                if (t.IsFaulted) return Map(t.Exception);
                var user = t.Result.User;
                MarkProfilePending(user);   // tài khoản mới: chưa xong màn Đặt tên
                user.SendEmailVerificationAsync();
                return AuthResult.Of(AuthStatus.Ok);
            }));
        }

        public void CheckEmailVerified(Action<AuthResult> done)
        {
            Run(done, true, () =>
            {
                var u = User;
                if (u == null) return Task.FromResult(AuthResult.Of(AuthStatus.SessionExpired));
                return u.ReloadAsync().ContinueWithOnMainThread(t =>
                {
                    if (t.IsFaulted) return Map(t.Exception);
                    var user = User;
                    if (user == null || !user.IsEmailVerified) return new AuthResult { status = AuthStatus.EmailUnverified, email = user?.Email };
                    GrantPendingLinkGift(user);
                    LinksChanged?.Invoke();
                    return new AuthResult { status = AuthStatus.Ok, needsProfile = ProfilePending(user) };
                });
            });
        }

        public void ResendVerification(Action<AuthResult> done)
        {
            Run(done, false, () =>
            {
                var u = User;
                if (u == null) return Task.FromResult(AuthResult.Of(AuthStatus.SessionExpired));
                return u.SendEmailVerificationAsync().ContinueWithOnMainThread(t => t.IsFaulted ? Map(t.Exception) : AuthResult.Of(AuthStatus.Ok));
            });
        }

        public void RequestPasswordReset(string email, Action<AuthResult> done)
        {
            Run(done, false, () => auth.SendPasswordResetEmailAsync(email.Trim()).ContinueWithOnMainThread(t =>
            {
                if (!t.IsFaulted) return AuthResult.Of(AuthStatus.Ok);
                var r = Map(t.Exception);
                // Không lộ email có tài khoản hay không (mục 5.5): "không có người dùng" vẫn báo Ok.
                return r.status == AuthStatus.WrongCredentials ? AuthResult.Of(AuthStatus.Ok) : r;
            }));
        }

        public void CreateProfile(string name, Action<AuthResult> done)
        {
            Run(done, true, () =>
            {
                var u = User;
                if (u == null) return Task.FromResult(AuthResult.Of(AuthStatus.SessionExpired));
                // Giữ chỗ tên ở máy chủ trước (K19): tên có người lấy mất rồi thì NameTaken, màn Đặt tên báo "đã có người dùng".
                return ClaimNameOnServer(name.Trim()).ContinueWithOnMainThread(c =>
                {
                    if (!c.Result.Ok) return Task.FromResult(c.Result);
                    return u.UpdateUserProfileAsync(new FB.UserProfile { DisplayName = name.Trim() }).ContinueWithOnMainThread(t =>
                    {
                        if (t.IsFaulted) return Map(t.Exception);
                        // Tài khoản mới bắt đầu từ đầu: bỏ state của tài khoản trước (máy chủ giữ dữ liệu — state mới tạo ở màn Loading,
                        // POST /v1/account/init, kèm quà chào mừng nếu đăng ký bằng cách đăng nhập thật).
                        ServerState.Clear();
                        PlayerPrefs.SetString(KName, name.Trim());
                        PlayerPrefs.DeleteKey(KProfilePending + u.UserId);   // xong màn Đặt tên
                        PlayerPrefs.Save();
                        NameChanged?.Invoke();
                        return AuthResult.Of(AuthStatus.Ok);
                    });
                }).Unwrap();
            });
        }

        public void Link(AuthProvider p, Action<AuthResult> done)
        {
            if (!IsSocial(p))
            {
                done?.Invoke(AuthResult.Of(AuthStatus.NotSupported));   // Apple: chưa làm
                return;
            }
            Run(done, false, () =>
            {
                if (User == null) return Task.FromResult(AuthResult.Of(AuthStatus.SessionExpired));
                return ProviderLogin.Get(p).ContinueWithOnMainThread(tt =>
                {
                    var tok = tt.Result;
                    if (tok.status != AuthStatus.Ok) return Task.FromResult(AuthResult.Of(tok.status));
                    var user = User;
                    if (user == null) return Task.FromResult(AuthResult.Of(AuthStatus.SessionExpired));
                    bool wasGuest = IsGuest;
                    return user.LinkWithCredentialAsync(tok.ToCredential()).ContinueWithOnMainThread(t =>
                    {
                        if (t.IsFaulted)
                        {
                            var code = ErrorCode(t.Exception);
                            // Google/Facebook này đã là một tài khoản Coinpybara khác (hoặc email của nó thuộc tài khoản khác).
                            // Không chuyển sang tài khoản đó nữa (Đợt 4, user chốt 30/11/2026: bỏ nút CHUYỂN) — chỉ báo.
                            if (code == FB.AuthError.CredentialAlreadyInUse || code == FB.AuthError.EmailAlreadyInUse
                                || code == FB.AuthError.AccountExistsWithDifferentCredentials)
                                return Task.FromResult(AuthResult.Of(AuthStatus.AccountTakenByOther));
                            return Task.FromResult(ProviderFailure(p, "Link", t.Exception));
                        }
                        LinksChanged?.Invoke();
                        // Khách liên kết LẦN ĐẦU → máy chủ tặng quà (làm mới vé cho có cách đăng nhập mới rồi POST /v1/account/linked).
                        // Lỗi mạng ở đây chỉ ghi log, không chặn việc liên kết.
                        if (!wasGuest) return Task.FromResult(AuthResult.Of(AuthStatus.Ok));
                        return NotifyLinked(user).ContinueWithOnMainThread(_ => AuthResult.Of(AuthStatus.Ok));
                    }).Unwrap();
                }).Unwrap();
            });
        }

        /// <summary>
        /// Thêm email, bước 1 (lỗi 4.10, user chốt 02/12/2026). Trước đây gắn email + mật khẩu vào tài khoản NGAY rồi mới gửi thư
        /// xác minh: trong lúc chờ, chủ thật của email (khách gõ nhầm email người khác) bấm Quên mật khẩu / Đăng nhập Google là
        /// vào được tài khoản này. Nay máy chủ Coinpybara nhờ Firebase gửi thư xác minh qua một tài khoản tạm (POST
        /// /v1/account/email/start) — tài khoản đang chơi chưa đổi gì; xác minh xong mới gắn (<see cref="ConfirmLinkEmail"/>).
        /// Máy chủ báo email đã xác minh từ trước → gắn luôn bằng mật khẩu vừa gõ.
        /// </summary>
        public void LinkEmail(string email, string password, Action<AuthResult> done)
        {
            Run(done, false, () =>
            {
                var u = User;
                if (u == null) return Task.FromResult(AuthResult.Of(AuthStatus.SessionExpired));
                bool wasGuest = IsGuest;
                return CallEmailServer(u, EmailStartPath, new JObject { ["email"] = email.Trim() }).ContinueWithOnMainThread(t =>
                {
                    var r = t.Result;
                    if (!r.result.Ok) return Task.FromResult(r.result);
                    var verified = r.body?["verified"];
                    if (verified == null || verified.Type != JTokenType.Boolean || !(bool)verified) return Task.FromResult(r.result);
                    return FinishLinkEmail(email, password, wasGuest).ContinueWithOnMainThread(f =>
                    {
                        var x = f.Result;
                        if (x.Ok) x.linked = true;
                        return x;
                    });
                }).Unwrap();
            });
        }

        /// <summary>Thêm email, bước 2: máy chủ gắn email (đã xác minh) + mật khẩu (POST /v1/account/email/finish), rồi đăng nhập lại.</summary>
        public void ConfirmLinkEmail(string email, string password, Action<AuthResult> done)
        {
            Run(done, false, () => User == null
                ? Task.FromResult(AuthResult.Of(AuthStatus.SessionExpired))
                : FinishLinkEmail(email, password, IsGuest));
        }

        /// <summary>
        /// Máy chủ gắn email + đặt mật khẩu bằng quyền quản trị → Firebase thu hồi phiên cũ. Đăng nhập lại ngay bằng chính email +
        /// mật khẩu đó (cùng tài khoản) để có phiên mới. Mất mạng lúc đăng nhập lại → Offline; THỬ LẠI gọi lại bước này, máy chủ
        /// thấy đã gắn xong thì vẫn trả ok. Khách liên kết LẦN ĐẦU → quà (cờ giftSent của Hộp thư chặn lần hai).
        /// </summary>
        private Task<AuthResult> FinishLinkEmail(string email, string password, bool wasGuest)
        {
            var u = User;
            if (u == null) return Task.FromResult(AuthResult.Of(AuthStatus.SessionExpired));
            string uid = u.UserId, e = email.Trim();
            var body = new JObject { ["email"] = e, ["password"] = password };
            if (u.IsAnonymous)
            {
                PlayerPrefs.SetString(KLinkingEmail, e);   // rà lỗi 02/12 #7 — xem KLinkingEmail
                PlayerPrefs.Save();
            }
            return CallEmailServer(u, EmailFinishPath, body).ContinueWithOnMainThread(t =>
            {
                if (!t.Result.result.Ok) return Task.FromResult(t.Result.result);
                // Bị máy khác đẩy ra trong lúc máy chủ đang gắn (rà lỗi 02/12 #25): không tự đăng nhập lại — bị đẩy ra là phải
                // đăng nhập lại từ đầu (user chốt 01/12). Email đã gắn trên máy chủ, đăng nhập bằng email đó là vào.
                if (SessionLostWatcher.KickedPending || !SessionLink.ReadyFor(uid))
                    return Task.FromResult(AuthResult.Of(AuthStatus.Kicked));
                return auth.SignInWithEmailAndPasswordAsync(e, password).ContinueWithOnMainThread(s =>
                {
                    if (s.IsFaulted)
                    {
                        var m = Map(s.Exception);
                        if (m.status == AuthStatus.Offline) return Task.FromResult(m);
                        Debug.LogError($"[Firebase] Máy chủ đã gắn email cho {uid} nhưng đăng nhập lại lỗi {ErrorCode(s.Exception)}: {s.Exception?.GetBaseException().Message}");
                        return Task.FromResult(AuthResult.Of(AuthStatus.Failed));
                    }
                    var user = s.Result.User;
                    if (user.UserId != uid) Debug.LogError($"[Firebase] Gắn email xong, đăng nhập lại ra tài khoản khác ({user.UserId}, chờ {uid}).");
                    PlayerPrefs.DeleteKey(KLinkingEmail);
                    loginFails = 0;
                    CacheName(user);
                    LinksChanged?.Invoke();
                    Debug.Log($"[Firebase] Đã gắn email (đã xác minh) vào tài khoản {uid}.");
                    // Máy chủ đã tự tặng quà lúc gắn email; gọi /linked dự phòng (lần đầu thì có quà, gọi lại thì không đổi gì).
                    if (!wasGuest) return Task.FromResult(AuthResult.Of(AuthStatus.Ok));
                    return NotifyLinked(user).ContinueWithOnMainThread(_ => AuthResult.Of(AuthStatus.Ok));
                }).Unwrap();
            }).Unwrap();
        }

        /// <summary>Gọi lệnh gắn email của máy chủ với vé Firebase thật ở header (như Xoá tài khoản). Không bao giờ lỗi task.</summary>
        private Task<(AuthResult result, JObject body)> CallEmailServer(FB.FirebaseUser u, string path, JObject body)
        {
            return u.TokenAsync(false).ContinueWithOnMainThread(t =>
            {
                if (t.IsFaulted || t.IsCanceled)
                {
                    Debug.LogWarning($"[Firebase] Gắn email: không lấy được vé đăng nhập — {t.Exception?.GetBaseException().Message ?? "bị huỷ"}");
                    return Task.FromResult((t.IsFaulted ? Map(t.Exception) : AuthResult.Of(AuthStatus.Failed), (JObject)null));
                }
                var reply = new TaskCompletionSource<(AuthResult, JObject)>();
                ServerHttp.PostBearer(path, t.Result, body.ToString(Newtonsoft.Json.Formatting.None),
                                      (code, text) => reply.TrySetResult(EmailServerReply(path, code, text)));
                return reply.Task;
            }).Unwrap();
        }

        /// <summary>Trả lời của POST /v1/account/email/* → trạng thái (Server/worker/src/game/emailLink.ts). Không log mật khẩu.</summary>
        private static (AuthResult, JObject) EmailServerReply(string path, long code, string text)
        {
            if (code == 0)
            {
                Debug.LogWarning($"[Firebase] Gắn email: không kết nối được {ServerConfig.Label}.");
                return (AuthResult.Of(AuthStatus.Offline), null);
            }
            JObject o = null;
            try { if (!string.IsNullOrEmpty(text)) o = JObject.Parse(text); }
            catch (Exception) { o = null; }
            var okToken = o?["ok"];
            if (code == 200 && okToken != null && okToken.Type == JTokenType.Boolean && (bool)okToken) return (AuthResult.Of(AuthStatus.Ok), o);
            string why = (string)o?["code"] ?? (string)o?["error"];
            switch (why)
            {
                case "taken": return (AuthResult.Of(AuthStatus.EmailTaken), o);
                case "unverified": return (AuthResult.Of(AuthStatus.EmailUnverified), o);
                case "expired": return (AuthResult.Of(AuthStatus.CodeExpired), o);
                case "invalid_email": return (AuthResult.Of(AuthStatus.WrongCredentials), o);
                case "too_many": return (new AuthResult { status = AuthStatus.TooManyAttempts, lockSeconds = LockSeconds }, o);
                case "unauthorized": return (AuthResult.Of(AuthStatus.SessionExpired), o);
                case "kicked":
                    // Máy khác đã nhận phiên tài khoản (SessionLink) mà máy này lỡ chưa nhận tin đẩy ra.
                    SessionLink.KickedByServer();
                    return (AuthResult.Of(AuthStatus.Kicked), o);
            }
            if (code == 503 && why == "not_configured")
                Debug.LogError("[Firebase] Gắn email: máy chủ chưa có khoá quản trị Firebase hoặc FIREBASE_WEB_API_KEY (503 not_configured).");
            else if (code == 404)
                Debug.LogError($"[Firebase] Máy chủ chưa có lệnh POST {path} (404) — chưa deploy? {ServerConfig.Label}.");
            else
                Debug.LogError($"[Firebase] Gắn email: máy chủ trả HTTP {code} {why} — {text}");
            return (AuthResult.Of(AuthStatus.Failed), o);
        }

        /// <summary>
        /// Tự đăng xuất trong ResumeSession (hết phiên, bị khoá…) — đầy đủ như nút Đăng xuất: ngắt phiên máy, thôi lưu hộ (rà lỗi
        /// 02/12 #26: trước đây chỉ SignOut, đăng nhập lại đúng tài khoản thì không nhận lại phiên → bị máy kia đẩy ra).
        /// </summary>
        private void SignOutHere()
        {
            SessionLink.Stop();
            ServerState.Clear();
            auth.SignOut();
        }

        public void Logout()
        {
            ServerState.Clear();
            PlayerPrefs.DeleteKey(KLinkingEmail);
            auth?.SignOut();
            ProviderLogin.SignOut();
            loginFails = 0;
        }

        /// <summary>
        /// Xoá tài khoản — khách lẫn tài khoản đã liên kết; Đăng xuất của khách cũng là lệnh này (Đợt 4, user chốt 30/11/2026).
        /// Máy chủ Coinpybara xoá hộ: POST /v1/account/delete, vé Firebase ở header Authorization, máy chủ kiểm vé rồi xoá đúng
        /// uid đó bằng quyền quản trị Firebase → 200 {ok:true}. Lỗi: {ok:false, code} kèm HTTP 4xx/5xx (503 'not_configured' = máy
        /// chủ chưa có khoá quản trị). Chỉ khi máy chủ xoá xong mới xoá dữ liệu trên máy + đăng xuất; lỗi thì không xoá gì.
        /// </summary>
        public void DeleteAccount(Action<AuthResult> done)
        {
            Run(done, false, () =>
            {
                var u = User;
                if (u == null) return Task.FromResult(AuthResult.Of(AuthStatus.SessionExpired));
                string uid = u.UserId;
                return u.TokenAsync(false).ContinueWithOnMainThread(t =>
                {
                    if (t.IsFaulted || t.IsCanceled)
                    {
                        Debug.LogWarning($"[Firebase] Xoá tài khoản: không lấy được vé đăng nhập — {t.Exception?.GetBaseException().Message ?? "bị huỷ"}");
                        return Task.FromResult(t.IsFaulted ? Map(t.Exception) : AuthResult.Of(AuthStatus.Failed));
                    }
                    var reply = new TaskCompletionSource<AuthResult>();
                    ServerHttp.PostBearer(DeletePath, t.Result, "{}", (code, text) => reply.TrySetResult(AfterServerDelete(uid, code, text)));
                    return reply.Task;
                }).Unwrap();
            });
        }

        /// <summary>Máy chủ trả lời lệnh xoá: xoá xong thì dọn dữ liệu trên máy + đăng xuất; còn lại không đụng gì.</summary>
        private AuthResult AfterServerDelete(string uid, long code, string text)
        {
            if (code == 0)
            {
                Debug.LogWarning($"[Firebase] Xoá tài khoản: không kết nối được {ServerConfig.Label}.");
                return AuthResult.Of(AuthStatus.Offline);
            }
            JObject o = null;
            try { if (!string.IsNullOrEmpty(text)) o = JObject.Parse(text); }
            catch (Exception) { o = null; }
            var okToken = o?["ok"];
            bool ok = code == 200 && okToken != null && okToken.Type == JTokenType.Boolean && (bool)okToken;
            if (!ok)
            {
                string why = (string)o?["code"] ?? (string)o?["error"];
                if (code == 503 && why == "not_configured")
                    Debug.LogError("[Firebase] Máy chủ chưa có khoá quản trị Firebase (503 not_configured) — chưa xoá được tài khoản.");
                else if (code == 404)
                    Debug.LogError($"[Firebase] Máy chủ chưa có lệnh POST {DeletePath} (404) — {ServerConfig.Label}.");
                else
                    Debug.LogError($"[Firebase] Máy chủ không xoá được tài khoản {uid}: HTTP {code} {why} — {text}");
                return AuthResult.Of(AuthStatus.Failed);
            }
            ServerState.Clear();   // máy chủ đã xoá cả state + hộp thư
            PlayerPrefs.DeleteKey(KName);
            PlayerPrefs.DeleteKey(KProfilePending + uid);
            PlayerPrefs.DeleteKey(KPendingLinkGiftFor + uid);
            PlayerPrefs.Save();
            auth.SignOut();
            ProviderLogin.SignOut();
            loginFails = 0;
            NameChanged?.Invoke();
            Debug.Log($"[Firebase] Máy chủ đã xoá tài khoản {uid}.");
            return AuthResult.Of(AuthStatus.Ok);
        }

        // ============================================================
        //  NỘI BỘ
        // ============================================================

        /// <summary>
        /// Khởi tạo Firebase (thành công thì giữ tới lúc tắt game), chạy lệnh, trả kết quả trên luồng chính.
        /// <paramref name="serverGate"/>: lệnh đăng nhập — trước đó xét máy chủ có đang bảo trì / bắt cập nhật không
        /// (<see cref="ServerStatus"/>, GET /v1/health — 02/12/2026, thay cho cấu hình giả FakeAuthConfig).
        /// Khởi tạo hỏng (Google Play services cũ / thiếu, cấu hình hỏng, task lỗi hoặc bị huỷ — Đợt 4): log, trả
        /// <see cref="AuthStatus.ServiceUnavailable"/> và bỏ kết quả hỏng — lệnh sau (THỬ LẠI) khởi tạo lại từ đầu, không phải tắt game.
        /// </summary>
        private void Run(Action<AuthResult> done, bool serverGate, Func<Task<AuthResult>> work)
        {
            if (!Application.isPlaying) { Debug.LogError("[Firebase] Chỉ gọi được khi đang chạy game."); return; }
            if (init == null) init = Init();
            var mine = init;
            mine.ContinueWithOnMainThread(ready =>
            {
                if (ready.IsFaulted || ready.IsCanceled || !ready.Result)
                {
                    if (ready.IsFaulted) Debug.LogException(ready.Exception);
                    else if (ready.IsCanceled) Debug.LogError("[Firebase] Khởi tạo bị huỷ giữa chừng.");
                    // (trả false: Init đã log lý do.) Chỉ bỏ đúng lần khởi tạo này — lệnh khác có thể vừa bắt đầu lần mới.
                    if (init == mine) init = null;
                    done?.Invoke(AuthResult.Of(AuthStatus.ServiceUnavailable));
                    return;
                }
                if (!serverGate) { Start(done, work); return; }
                // Lệnh đăng nhập: hỏi máy chủ có đang bảo trì / bắt cập nhật không (GET /v1/health — dùng chung lượt hỏi giờ
                // của màn Loading nếu vừa hỏi). Không hỏi được → mất mạng (game không chơi được khi không có máy chủ).
                ServerStatus.Refresh(StatusMaxAgeSeconds, ok =>
                {
                    if (!ok) { done?.Invoke(AuthResult.Of(AuthStatus.Offline)); return; }
                    var gate = ServerGate();
                    if (!gate.Ok) { done?.Invoke(gate); return; }
                    Start(done, work);
                });
            });
        }

        /// <summary>
        /// Trạng thái máy chủ đọc chưa quá bấy lâu thì dùng lại, khỏi hỏi lần nữa — lúc mở game bước giờ máy chủ vừa hỏi xong.
        /// Bấm THỬ LẠI ở hộp bảo trì sau mức này thì hỏi mới.
        /// </summary>
        private const float StatusMaxAgeSeconds = 3f;

        /// <summary>Chạy lệnh, trả kết quả trên luồng chính; lệnh ném lỗi / task lỗi / bị huỷ → log + Failed.</summary>
        private static void Start(Action<AuthResult> done, Func<Task<AuthResult>> work)
        {
            Task<AuthResult> job;
            try { job = work(); }
            catch (Exception e) { Debug.LogException(e); done?.Invoke(AuthResult.Of(AuthStatus.Failed)); return; }
            job.ContinueWithOnMainThread(t =>
            {
                if (t.IsFaulted) { Debug.LogException(t.Exception); done?.Invoke(AuthResult.Of(AuthStatus.Failed)); return; }
                if (t.IsCanceled) { Debug.LogError("[Firebase] Lệnh bị huỷ giữa chừng."); done?.Invoke(AuthResult.Of(AuthStatus.Failed)); return; }
                done?.Invoke(t.Result);
            });
        }

        /// <summary>Báo cho GameAnalytics ai đang đăng nhập (không có ai thì bỏ gắn).</summary>
        private void SyncAnalyticsUser()
        {
            if (User == null) Coinpybara.Analytics.GameAnalytics.ClearUser();
            else Coinpybara.Analytics.GameAnalytics.SetUser(User.UserId, PlayerId);
        }

        private Task<bool> Init()
        {
            return FirebaseApp.CheckAndFixDependenciesAsync().ContinueWithOnMainThread(t =>
            {
                if (t.IsFaulted || t.IsCanceled || t.Result != DependencyStatus.Available)
                {
                    Debug.LogError($"[Firebase] Không khởi tạo được: {(t.IsFaulted ? t.Exception?.GetBaseException().Message : t.IsCanceled ? "bị huỷ" : t.Result.ToString())}");
                    return false;
                }
                auth = FB.FirebaseAuth.DefaultInstance;   // cấu hình hỏng thì ném lỗi → task lỗi, Run log + ServiceUnavailable
                // Thống kê (Docs/KeHoach_ThongKe.md, Đợt 5): bật Analytics + Crashlytics sau lần kiểm tra phụ thuộc này; gắn / bỏ gắn
                // người chơi mỗi khi trạng thái đăng nhập đổi (đăng nhập, đổi tài khoản, đăng xuất, xoá tài khoản).
                Coinpybara.Analytics.GameAnalytics.Start();
                auth.StateChanged += (s, e) => SyncAnalyticsUser();
                SyncAnalyticsUser();
                return true;
            }).ContinueWithOnMainThread(ok => ok.IsFaulted || ok.IsCanceled ? ok : ok.Result ? WaitForStoredUser() : Task.FromResult(false)).Unwrap();
        }

        /// <summary>
        /// Firebase nạp người dùng đã lưu trên máy BẤT ĐỒNG BỘ (rõ nhất trong Editor): ngay sau khi lấy DefaultInstance,
        /// CurrentUser có thể còn null dù phiên vẫn còn. Chờ lần báo StateChanged đầu tiên rồi mới đọc. Không có báo nào
        /// trong <see cref="StoredUserWaitSeconds"/> giây thì đọc luôn (log cảnh báo) để màn Loading không treo.
        /// </summary>
        private Task<bool> WaitForStoredUser()
        {
            if (auth.CurrentUser != null) return Task.FromResult(true);
            var tcs = new TaskCompletionSource<bool>();
            EventHandler handler = null;
            handler = (s, e) =>
            {
                auth.StateChanged -= handler;
                tcs.TrySetResult(true);
            };
            auth.StateChanged += handler;
            ServiceRunner.After(StoredUserWaitSeconds, () =>
            {
                if (tcs.Task.IsCompleted) return;
                auth.StateChanged -= handler;
                Debug.LogWarning($"[Firebase] Sau {StoredUserWaitSeconds}s chưa có báo trạng thái đăng nhập — coi như chưa có phiên.");
                tcs.TrySetResult(true);
            });
            return tcs.Task;
        }

        private const float StoredUserWaitSeconds = 3f;

        /// <summary>
        /// Máy chủ đang bảo trì / app cũ hơn bản thấp nhất (<see cref="ServerStatus"/> — biến MAINTENANCE_UNTIL, MIN_APP_VERSION
        /// trong Server/worker/wrangler.jsonc). Tài khoản bị khoá thì do Firebase báo (UserDisabled → Banned), không xét ở đây.
        /// </summary>
        private static AuthResult ServerGate()
        {
            if (ServerStatus.MaintenanceUntil != null) return new AuthResult { status = AuthStatus.Maintenance, until = ServerStatus.MaintenanceUntil };
            if (ServerStatus.UpdateRequired) return AuthResult.Of(AuthStatus.UpdateRequired);
            return AuthResult.Of(AuthStatus.Ok);
        }

        /// <summary>
        /// Cờ quà liên kết kiểu cũ (khách gắn email theo cách trước 02/12/2026, chưa xác minh): quà giờ do MÁY CHỦ tặng (gắn email xong /
        /// POST /v1/account/linked) nên chỉ còn dọn cờ.
        /// </summary>
        private void GrantPendingLinkGift(FB.FirebaseUser u)
        {
            // Cờ cũ dùng chung cả máy: không biết của tài khoản nào → bỏ, không gửi (lỗi soát #5).
            if (PlayerPrefs.HasKey(KPendingLinkGift)) { PlayerPrefs.DeleteKey(KPendingLinkGift); PlayerPrefs.Save(); }
            if (u == null || !u.IsEmailVerified || PlayerPrefs.GetInt(KPendingLinkGiftFor + u.UserId, 0) != 1) return;
            PlayerPrefs.DeleteKey(KPendingLinkGiftFor + u.UserId);
            PlayerPrefs.Save();
        }

        /// <summary>
        /// Khách vừa liên kết (Google / Facebook / gắn email): làm mới vé Firebase (để vé mang cách đăng nhập mới) rồi POST /v1/account/linked —
        /// máy chủ đọc cách đăng nhập trong vé và tặng thư Quà liên kết MỘT lần. Áp state + hộp thư trả về. Lỗi mạng chỉ ghi log, không
        /// chặn luồng liên kết (máy chủ tự tặng ở lần gọi sau / đã tặng lúc gắn email). Task luôn hoàn tất, không bao giờ lỗi.
        /// </summary>
        private Task NotifyLinked(FB.FirebaseUser user)
        {
            var tcs = new TaskCompletionSource<bool>();
            user.TokenAsync(true).ContinueWithOnMainThread(t =>
            {
                if (t.IsFaulted || t.IsCanceled)
                {
                    Debug.LogWarning($"[Firebase] Quà liên kết: không làm mới được vé — {t.Exception?.GetBaseException().Message ?? "bị huỷ"}");
                    tcs.TrySetResult(true);
                    return;
                }
                GameApi.Linked(r =>
                {
                    if (r.Ok && !r.Stale && r.State != null)
                    {
                        ServerState.ApplyCommand(r);
                        if (r.Mail != null) (GameServices.Mail as ServerMailService)?.Apply(r.Mail, (int)r.State["rev"]);
                    }
                    else if (!r.Stale && !r.Global)
                        Debug.LogWarning($"[Firebase] Quà liên kết: POST /v1/account/linked chưa được ({r.Http} {r.Code}) — {ServerConfig.Label}.");
                    tcs.TrySetResult(true);
                });
            });
            return tcs.Task;
        }

        private static void CacheName(FB.FirebaseUser u)
        {
            if (u == null || string.IsNullOrEmpty(u.DisplayName)) return;
            PlayerPrefs.SetString(KName, u.DisplayName);
            PlayerPrefs.Save();
        }

        private static FB.AuthError ErrorCode(AggregateException ex) =>
            ex?.GetBaseException() is FirebaseException fe ? (FB.AuthError)fe.ErrorCode : FB.AuthError.None;

        /// <summary>
        /// Lỗi khi đăng nhập / liên kết bằng Google/Facebook: mất mạng, bị khoá giữ nguyên; còn lại (vé bị Firebase từ chối,
        /// chưa bật cách đăng nhập trong console…) log rồi trả Failed → "Có lỗi xảy ra".
        /// </summary>
        private static AuthResult ProviderFailure(AuthProvider p, string what, AggregateException ex)
        {
            var r = Map(ex);
            if (r.status == AuthStatus.Offline || r.status == AuthStatus.Banned) return r;
            Debug.LogError($"[Firebase] {what}({p}) lỗi {ErrorCode(ex)}: {ex?.GetBaseException().Message}");
            return AuthResult.Of(AuthStatus.Failed);
        }

        /// <summary>Lỗi Firebase → trạng thái của game (bảng mục 3.3).</summary>
        private static AuthResult Map(AggregateException ex)
        {
            var fe = ex?.GetBaseException() as FirebaseException;
            if (fe == null)
            {
                Debug.LogError($"[Firebase] Lỗi không rõ: {ex?.GetBaseException().Message}");
                return AuthResult.Of(AuthStatus.Failed);
            }
            switch ((FB.AuthError)fe.ErrorCode)
            {
                case FB.AuthError.NetworkRequestFailed:
                    return AuthResult.Of(AuthStatus.Offline);
                case FB.AuthError.WrongPassword:
                case FB.AuthError.UserNotFound:
                case FB.AuthError.InvalidCredential:
                case FB.AuthError.InvalidEmail:
                    return AuthResult.Of(AuthStatus.WrongCredentials);
                case FB.AuthError.TooManyRequests:
                    return new AuthResult { status = AuthStatus.TooManyAttempts, lockSeconds = LockSeconds };
                case FB.AuthError.EmailAlreadyInUse:
                case FB.AuthError.CredentialAlreadyInUse:
                case FB.AuthError.ProviderAlreadyLinked:
                    return AuthResult.Of(AuthStatus.EmailTaken);
                case FB.AuthError.UserDisabled:
                    return AuthResult.Of(AuthStatus.Banned);
                case FB.AuthError.RequiresRecentLogin:
                case FB.AuthError.UserTokenExpired:
                case FB.AuthError.InvalidUserToken:
                    return AuthResult.Of(AuthStatus.SessionExpired);
                default:
                    Debug.LogError($"[Firebase] Lỗi {(FB.AuthError)fe.ErrorCode}: {fe.Message}");
                    return AuthResult.Of(AuthStatus.Failed);
            }
        }
    }
}
