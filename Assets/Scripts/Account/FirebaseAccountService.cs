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
    /// Vẫn là bản giả (cần máy chủ / cơ sở dữ liệu, để đợt sau): kiểm tên trùng (luôn "còn trống"), Hộp thư + quà
    /// (<see cref="LocalMailService"/> trên máy), đẩy máy cũ ra, bảo trì / bắt buộc cập nhật (đọc <see cref="FakeAuthConfig"/>.server),
    /// dữ liệu chơi (PlayerProfile vẫn trên máy). Apple: trả NotSupported.
    /// </summary>
    public class FirebaseAccountService : IAccountService
    {
        private const string KName = "coinpybara.account.name";
        /// <summary>
        /// Cờ cũ dùng chung cả máy (trước 30/11/2026) — chỉ còn để dọn: Đăng xuất tài khoản A rồi đăng nhập B (Google, email đã
        /// xác minh) thì B nhận quà liên kết của A (lỗi soát #5). PlayerProfile.ResetAll cũng xoá khoá này.
        /// </summary>
        public const string KPendingLinkGift = "coinpybara.link.pendingGift";
        /// <summary>
        /// + uid: khách đã gắn email nhưng chưa xác minh — xác minh xong mới gửi quà liên kết (lỗi soát #5: cờ theo tài khoản,
        /// không theo máy). Xoá khi gửi quà hoặc xoá tài khoản.
        /// </summary>
        private const string KPendingLinkGiftFor = "coinpybara.link.pendingGift.";
        /// <summary>
        /// + uid: tài khoản này chưa xong màn Đặt tên (Đợt 4, 30/11/2026). Ghi ngay khi tạo tài khoản mới (khách, Email, Google /
        /// Facebook — trước khi xoá tên tự chép), xoá khi Đặt tên xong hoặc xoá tài khoản. Còn cờ thì luôn vào màn Đặt tên, kể
        /// cả khi Firebase vẫn giữ tên Google (xoá tên lỗi). Chỉ nhớ trên máy này: thoát dở ở máy A rồi đặt tên ở máy B thì
        /// máy A bị hỏi tên lại một lần.
        /// </summary>
        private const string KProfilePending = "coinpybara.account.profilePending.";
        /// <summary>Lệnh máy chủ xoá tài khoản Firebase của người gửi vé (Server/worker — Đợt 4).</summary>
        private const string DeletePath = "/v1/account/delete";
        private const int MaxTries = 5;
        private const int LockSeconds = 300;

        private readonly LocalMailService mail;
        private Task<bool> init;
        private FB.FirebaseAuth auth;
        private int loginFails;

        public FirebaseAccountService(LocalMailService mail) => this.mail = mail;

        public event Action NameChanged;
        public event Action LinksChanged;
        public event Action<AuthStatus> SessionLost;

        // ============================================================
        //  THUỘC TÍNH (đọc từ người dùng Firebase đang đăng nhập; trước khi khởi tạo xong thì như chưa có phiên)
        // ============================================================

        private FB.FirebaseUser User => auth?.CurrentUser;

        public bool HasSession => User != null;
        /// <summary>Khách = chưa có cách đăng nhập nào đã xác minh (email gắn mà chưa bấm link vẫn tính là khách).</summary>
        public bool IsGuest => User != null && Links.Count == 0;
        public bool NeedsProfile => ProfilePending(User);
        public bool IsLinked => User != null && Links.Count > 0;

        public string DisplayName
        {
            get
            {
                var u = User;
                if (u != null && !string.IsNullOrEmpty(u.DisplayName)) return u.DisplayName;
                return PlayerPrefs.GetString(KName, LocalAccountService.DefaultName);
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

        /// <summary>Có cách đăng nhập Email/mật khẩu nhưng email chưa xác minh.</summary>
        private static bool HasUnverifiedEmail(FB.FirebaseUser u)
        {
            if (u == null || u.IsEmailVerified) return false;
            foreach (var info in u.ProviderData) if (info.ProviderId == "password") return true;
            return false;
        }

        private static FakeAuthConfig Cfg => FakeAuthConfigLink.Config;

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

        /// <summary>Chưa có cơ sở dữ liệu tên → luôn "còn trống" (đợt sau dùng Firestore).</summary>
        public void CheckName(string name, Action<bool> done) => done?.Invoke(false);

        /// <summary>
        /// Đổi tên (Đợt 4): chờ Firebase lưu xong mới ghi tên trên máy, báo <see cref="NameChanged"/> và trả Ok — lúc đó
        /// DisplayName đã là tên mới. Lỗi thì không đụng gì (mất mạng → Offline).
        /// </summary>
        public void Rename(string name, Action<AuthResult> done)
        {
            Run(done, false, () =>
            {
                var u = User;
                if (u == null) return Task.FromResult(AuthResult.Of(AuthStatus.SessionExpired));
                string n = name.Trim();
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
                        if (r.status == AuthStatus.Offline || r.status == AuthStatus.Banned) { if (r.status == AuthStatus.Banned) auth.SignOut(); return r; }
                        // Chỉ kết thúc phiên khi chắc chắn tài khoản không còn dùng được: đã bị xoá, hoặc phiên bị thu hồi
                        // (đổi mật khẩu) với tài khoản không phải khách. Vé khách không bao giờ tự hết hạn (mục 7).
                        bool gone = code == FB.AuthError.UserNotFound
                                    || (!u.IsAnonymous && (code == FB.AuthError.UserTokenExpired || code == FB.AuthError.InvalidUserToken));
                        if (gone)
                        {
                            auth.SignOut();
                            return AuthResult.Of(AuthStatus.SessionExpired);
                        }
                        // Lỗi khác: giữ phiên đã lưu, vào game như bình thường.
                        var cached = User;
                        if (cached == null) return AuthResult.Of(AuthStatus.NoSession);
                        return new AuthResult { status = AuthStatus.Ok, needsProfile = ProfilePending(cached) };
                    }
                    var user = User;
                    if (user == null) return AuthResult.Of(AuthStatus.NoSession);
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
                    return Task.FromResult(ProviderFailure(tok.provider, "SignIn", t.Exception));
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
            Run(done, false, () => auth.CreateUserWithEmailAndPasswordAsync(email.Trim(), password).ContinueWithOnMainThread(t =>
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
            Run(done, false, () =>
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
            Run(done, false, () =>
            {
                var u = User;
                if (u == null) return Task.FromResult(AuthResult.Of(AuthStatus.SessionExpired));
                return u.UpdateUserProfileAsync(new FB.UserProfile { DisplayName = name.Trim() }).ContinueWithOnMainThread(t =>
                {
                    if (t.IsFaulted) return Map(t.Exception);
                    // Tài khoản mới bắt đầu từ đầu: dữ liệu chơi trên máy (của lần chơi / tài khoản trước) xoá đi.
                    // Từ giờ dữ liệu trên máy là của tài khoản này (lưu hộ trên máy chủ — CloudSave, 01/12/2026).
                    PlayerProfile.ResetAll();
                    CloudSave.Claim(PlayerId);
                    PlayerPrefs.SetString(KName, name.Trim());
                    PlayerPrefs.DeleteKey(KProfilePending + u.UserId);   // xong màn Đặt tên
                    PlayerPrefs.Save();
                    NameChanged?.Invoke();
                    // Tạo tài khoản bằng cách thật ngay từ đầu cũng được quà (Hộp thư giả trên máy). Khách thì chưa.
                    var links = Links;
                    if (links.Count > 0) mail.AddGift(MailKinds.WelcomeGift, links[0].provider);
                    return AuthResult.Of(AuthStatus.Ok);
                });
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
                                return AuthResult.Of(AuthStatus.AccountTakenByOther);
                            return ProviderFailure(p, "Link", t.Exception);
                        }
                        // Khách liên kết LẦN ĐẦU → quà (cờ giftSent của Hộp thư chặn lần hai).
                        if (wasGuest) mail.AddGift(MailKinds.LinkGift, p);
                        LinksChanged?.Invoke();
                        return AuthResult.Of(AuthStatus.Ok);
                    });
                }).Unwrap();
            });
        }

        public void LinkEmail(string email, string password, Action<AuthResult> done)
        {
            Run(done, false, () =>
            {
                var u = User;
                if (u == null) return Task.FromResult(AuthResult.Of(AuthStatus.SessionExpired));
                bool wasGuest = IsGuest;
                // Đã gắn một email mà chưa xác minh (vd. gõ sai, không nhận được thư) → gỡ ra trước, rồi gắn email mới.
                Task prep = HasUnverifiedEmail(u) ? (Task)u.UnlinkAsync("password") : Task.CompletedTask;
                return prep.ContinueWithOnMainThread(p =>
                {
                    if (p.IsFaulted) return Task.FromResult(Map(p.Exception));
                    var user = User;
                    if (user == null) return Task.FromResult(AuthResult.Of(AuthStatus.SessionExpired));
                    var cred = FB.EmailAuthProvider.GetCredential(email.Trim(), password);
                    return user.LinkWithCredentialAsync(cred).ContinueWithOnMainThread(t =>
                    {
                        if (t.IsFaulted) return Task.FromResult(Map(t.Exception));
                        var linked = t.Result.User;
                        linked.SendEmailVerificationAsync();
                        // Khách liên kết LẦN ĐẦU → quà, nhưng chỉ gửi khi email đã xác minh (GrantPendingLinkGift).
                        if (wasGuest) { PlayerPrefs.SetInt(KPendingLinkGiftFor + linked.UserId, 1); PlayerPrefs.Save(); }
                        LinksChanged?.Invoke();
                        // Đặt mật khẩu = máy chủ thu hồi vé cũ. Bắt làm mới vé ngay để vé MỚI được lưu xuống máy; không thì
                        // lần mở game sau đọc vé cũ → UserTokenExpired → "Phiên đăng nhập đã hết hạn" (log 25/11).
                        return linked.TokenAsync(true).ContinueWithOnMainThread(k =>
                        {
                            if (k.IsFaulted) Debug.LogWarning($"[Firebase] Làm mới vé sau khi gắn email lỗi: {k.Exception?.GetBaseException().Message}");
                            return AuthResult.Of(AuthStatus.Ok);
                        });
                    }).Unwrap();
                }).Unwrap();
            });
        }

        public void Logout()
        {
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
            CloudSave.Forget();   // máy chủ đã xoá cả hồ sơ lưu hộ
            PlayerProfile.ResetAll();
            PlayerPrefs.DeleteKey(KName);
            PlayerPrefs.DeleteKey(KProfilePending + uid);
            PlayerPrefs.DeleteKey(KPendingLinkGiftFor + uid);
            PlayerPrefs.Save();
            mail.ClearAll();
            auth.SignOut();
            ProviderLogin.SignOut();
            loginFails = 0;
            NameChanged?.Invoke();
            Debug.Log($"[Firebase] Máy chủ đã xoá tài khoản {uid}.");
            return AuthResult.Of(AuthStatus.Ok);
        }

        /// <summary>Menu Editor Coinpybara ▸ Giả lập ▸ Đăng nhập ở máy khác (Firebase chưa giới hạn một máy — đợt sau).</summary>
        public void SimulateSessionLost(AuthStatus why)
        {
            auth?.SignOut();
            SessionLost?.Invoke(why);
        }

        // ============================================================
        //  NỘI BỘ
        // ============================================================

        /// <summary>
        /// Khởi tạo Firebase (thành công thì giữ tới lúc tắt game), áp dụng giả lập mất mạng / máy chủ của FakeAuthConfig, chạy
        /// lệnh, trả kết quả trên luồng chính. <paramref name="serverGate"/>: lệnh đăng nhập — xét bảo trì / cập nhật / khoá giả lập.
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
                if (Cfg != null && Cfg.offline) { done?.Invoke(AuthResult.Of(AuthStatus.Offline)); return; }
                if (serverGate)
                {
                    var gate = ServerGate();
                    if (!gate.Ok) { done?.Invoke(gate); return; }
                }
                Task<AuthResult> job;
                try { job = work(); }
                catch (Exception e) { Debug.LogException(e); done?.Invoke(AuthResult.Of(AuthStatus.Failed)); return; }
                job.ContinueWithOnMainThread(t =>
                {
                    if (t.IsFaulted) { Debug.LogException(t.Exception); done?.Invoke(AuthResult.Of(AuthStatus.Failed)); return; }
                    if (t.IsCanceled) { Debug.LogError("[Firebase] Lệnh bị huỷ giữa chừng."); done?.Invoke(AuthResult.Of(AuthStatus.Failed)); return; }
                    done?.Invoke(t.Result);
                });
            });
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

        /// <summary>Bảo trì / bắt buộc cập nhật / bị khoá giả lập (đợt sau: Firebase Remote Config).</summary>
        private static AuthResult ServerGate()
        {
            if (Cfg == null) return AuthResult.Of(AuthStatus.Ok);
            switch (Cfg.server)
            {
                case FakeAuthConfig.ServerState.Maintenance: return new AuthResult { status = AuthStatus.Maintenance, until = Cfg.maintenanceUntil };
                case FakeAuthConfig.ServerState.UpdateRequired: return AuthResult.Of(AuthStatus.UpdateRequired);
                case FakeAuthConfig.ServerState.Banned: return new AuthResult { status = AuthStatus.Banned, until = Cfg.bannedUntil };
                default: return AuthResult.Of(AuthStatus.Ok);
            }
        }

        /// <summary>Quà liên kết (khách gắn Email): gửi khi email đã xác minh, một lần (cờ giftSent của Hộp thư chặn lần hai).</summary>
        private void GrantPendingLinkGift(FB.FirebaseUser u)
        {
            // Cờ cũ dùng chung cả máy: không biết của tài khoản nào → bỏ, không gửi (lỗi soát #5).
            if (PlayerPrefs.HasKey(KPendingLinkGift)) { PlayerPrefs.DeleteKey(KPendingLinkGift); PlayerPrefs.Save(); }
            if (u == null || !u.IsEmailVerified || PlayerPrefs.GetInt(KPendingLinkGiftFor + u.UserId, 0) != 1) return;
            PlayerPrefs.DeleteKey(KPendingLinkGiftFor + u.UserId);
            PlayerPrefs.Save();
            mail.AddGift(MailKinds.LinkGift, AuthProvider.Email);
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
