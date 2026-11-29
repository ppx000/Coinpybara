using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using Coinpybara.Mail;
using Coinpybara.Tutorial;

namespace Coinpybara.Account
{
    /// <summary>
    /// Tài khoản giả trên máy (HANDOFF Đăng nhập mục 3.4). Không có máy chủ: mọi tình huống thử bằng
    /// <see cref="FakeAuthConfig"/> (Inspector) + dữ liệu thử cố định:
    /// <list type="bullet">
    /// <item>capy@gmail.com + capy1234: tài khoản đã có, tên "Capy Cam".</item>
    /// <item>moi@gmail.com + capy1234: chưa xác minh email. Đăng ký bằng hai email này: EmailTaken.</item>
    /// <item>Mã đúng 123456; 000000 báo hết hạn; mã khác báo sai (5 lần thì khoá).</item>
    /// <item>Tên "Capy" (không phân biệt hoa thường): NameTaken.</item>
    /// <item>Liên kết Email bằng minhanh@gmail.com: email đã thuộc tài khoản khác.</item>
    /// </list>
    /// Phiên lưu ở PlayerPrefs <see cref="KSession"/> (JSON). Bản giả chỉ có MỘT bộ dữ liệu chơi trên máy
    /// (<see cref="PlayerProfile"/>): "đăng nhập vào tài khoản đã có" hay "chuyển tài khoản" chỉ đổi phiên và tên.
    /// </summary>
    public class LocalAccountService : IAccountService
    {
        public const string KSession = "coinpybara.auth.session";
        private const string KName = "coinpybara.account.name";
        private const string KId = "coinpybara.account.id";
        public const string DefaultName = "Người chơi";

        private const string ExistingName = "Capy Cam";
        private const string ExistingEmail = "capy@gmail.com";
        private const string UnverifiedEmail = "moi@gmail.com";
        private const string TestPassword = "capy1234";
        private const string TakenLinkEmail = "minhanh@gmail.com";
        private const string GoodCode = "123456";
        private const string ExpiredCode = "000000";
        private const string TakenName = "capy";
        private const int MaxTries = 5;
        private const int LockSeconds = 300;

        [Serializable]
        private class Session
        {
            public string accountId;
            public bool guest;
            public List<LinkedLogin> links = new List<LinkedLogin>();
            public bool needsProfile;
        }

        private enum CodePurpose { None, Register, LoginUnverified, Reset, LinkEmail }

        private readonly LocalMailService mail;
        private Session session;

        // Trạng thái chờ mã (máy chủ thật giữ ở phía nó).
        private CodePurpose purpose;
        private string pendingEmail;
        private int codeTries;
        // Đăng nhập Email sai liên tiếp → khoá 5 phút (máy chủ thật đếm).
        private int loginFails;
        private float lockedUntil;
        // Lần Link gần nhất bị AccountTakenByOther — khách chọn CHUYỂN thì vào tài khoản đó.
        private AuthProvider takenProvider;

        public LocalAccountService(LocalMailService mail)
        {
            this.mail = mail;
            session = Load();
        }

        // ============================================================
        //  THUỘC TÍNH
        // ============================================================

        public event Action NameChanged;
        public event Action LinksChanged;
        public event Action<AuthStatus> SessionLost;

        public string DisplayName => PlayerPrefs.GetString(KName, DefaultName);

        /// <summary>Tài khoản giả không có vé Firebase — chỉ dùng được với máy chủ trên máy (vé "dev:", ServerConfig).</summary>
        public void GetIdToken(Action<string> done) => done?.Invoke(null);

        public string AuthUid => HasSession ? PlayerId : null;

        public string PlayerId
        {
            get
            {
                string id = PlayerPrefs.GetString(KId, string.Empty);
                if (!string.IsNullOrEmpty(id)) return id;
                id = $"{UnityEngine.Random.Range(1000, 10000)}-{UnityEngine.Random.Range(1000, 10000)}";
                PlayerPrefs.SetString(KId, id);
                PlayerPrefs.Save();
                return id;
            }
        }

        public bool HasSession => session != null;
        public bool IsGuest => session != null && session.links.Count == 0;
        public bool NeedsProfile => session != null && session.needsProfile;
        public IReadOnlyList<LinkedLogin> Links => session != null ? session.links : (IReadOnlyList<LinkedLogin>)Array.Empty<LinkedLogin>();
        public bool IsLinked => session != null && session.links.Count > 0;

        private static FakeAuthConfig Cfg => FakeAuthConfigLink.Config;
        private static float Delay => Cfg != null ? Cfg.delaySeconds : 0f;

        // ============================================================
        //  TÊN
        // ============================================================

        public void CheckName(string name, Action<bool> done)
        {
            bool taken = string.Equals((name ?? string.Empty).Trim(), TakenName, StringComparison.OrdinalIgnoreCase);
            ServiceRunner.After(Delay, () => done?.Invoke(taken));
        }

        public void Rename(string name)
        {
            SetName(name);
        }

        private void SetName(string name)
        {
            PlayerPrefs.SetString(KName, name);
            PlayerPrefs.Save();
            NameChanged?.Invoke();
        }

        // ============================================================
        //  PHIÊN
        // ============================================================

        public void ResumeSession(Action<AuthResult> done)
        {
            Reply(done, () =>
            {
                var gate = ServerGate();
                if (!gate.Ok) return gate;
                if (session == null) return AuthResult.Of(AuthStatus.NoSession);
                // Vé khách không bao giờ tự hết hạn (mục 7).
                if (Cfg != null && Cfg.sessionExpired && !IsGuest)
                {
                    session = null;
                    Save();
                    return AuthResult.Of(AuthStatus.SessionExpired);
                }
                return new AuthResult { status = AuthStatus.Ok, needsProfile = session.needsProfile };
            });
        }

        public void SignIn(AuthProvider p, Action<AuthResult> done)
        {
            Reply(done, () =>
            {
                var gate = ServerGate();
                if (!gate.Ok) return gate;
                if (p == AuthProvider.Guest)
                {
                    StartSession(guest: true, null, needsProfile: true);
                    return new AuthResult { status = AuthStatus.Ok, needsProfile = true };
                }
                if (p == AuthProvider.Apple && !AppleAvailable)
                {
                    Debug.LogError("[FakeAuth] Apple chỉ có trên iOS — bật pretendIOS trong FakeAuthConfig để thử.");
                    return AuthResult.Of(AuthStatus.Cancelled);
                }

                var outcome = Cfg != null ? Cfg.providerOutcome : FakeAuthConfig.ProviderOutcome.NewAccount;
                switch (outcome)
                {
                    case FakeAuthConfig.ProviderOutcome.Cancel:
                        return AuthResult.Of(AuthStatus.Cancelled);
                    case FakeAuthConfig.ProviderOutcome.EmailUsedByOtherMethod:
                        return new AuthResult { status = AuthStatus.EmailUsedByOtherMethod, email = Cfg != null ? Cfg.googleEmail : string.Empty };
                    case FakeAuthConfig.ProviderOutcome.NewAccount:
                        StartSession(guest: false, ProviderLink(p), needsProfile: true);
                        return new AuthResult { status = AuthStatus.Ok, needsProfile = true, suggestedName = ProviderName(p), email = ProviderEmail(p) };
                    default:   // ExistingAccount, TakenByOther: đăng nhập vào tài khoản đã gắn cách này
                        StartSession(guest: false, ProviderLink(p), needsProfile: false);
                        SetName(ExistingName);
                        return AuthResult.Of(AuthStatus.Ok);
                }
            });
        }

        public void SignInEmail(string email, string password, Action<AuthResult> done)
        {
            Reply(done, () =>
            {
                var gate = ServerGate();
                if (!gate.Ok) return gate;
                float left = lockedUntil - Time.realtimeSinceStartup;
                if (left > 0f) return new AuthResult { status = AuthStatus.TooManyAttempts, lockSeconds = Mathf.CeilToInt(left) };

                string e = Norm(email);
                if (e == ExistingEmail && password == TestPassword)
                {
                    loginFails = 0;
                    StartSession(guest: false, EmailLink(e), needsProfile: false);
                    SetName(ExistingName);
                    return AuthResult.Of(AuthStatus.Ok);
                }
                if (e == UnverifiedEmail && password == TestPassword)
                {
                    loginFails = 0;
                    BeginCode(CodePurpose.LoginUnverified, e);
                    return new AuthResult { status = AuthStatus.EmailUnverified, email = e };
                }

                loginFails++;
                if (loginFails >= MaxTries)
                {
                    loginFails = 0;
                    lockedUntil = Time.realtimeSinceStartup + LockSeconds;
                    return new AuthResult { status = AuthStatus.TooManyAttempts, lockSeconds = LockSeconds };
                }
                return new AuthResult { status = AuthStatus.WrongCredentials, triesLeft = MaxTries - loginFails };
            });
        }

        public void RegisterEmail(string email, string password, Action<AuthResult> done)
        {
            Reply(done, () =>
            {
                string e = Norm(email);
                if (e == ExistingEmail || e == UnverifiedEmail) return AuthResult.Of(AuthStatus.EmailTaken);
                BeginCode(CodePurpose.Register, e);
                return AuthResult.Of(AuthStatus.Ok);
            });
        }

        /// <summary>Bản giả: coi như người chơi đã bấm link trong thư.</summary>
        public void CheckEmailVerified(Action<AuthResult> done)
        {
            Reply(done, () =>
            {
                if (purpose == CodePurpose.None) return AuthResult.Of(AuthStatus.SessionExpired);
                // Tài khoản Email vừa xác minh (đăng ký mới, hoặc moi@gmail.com chưa từng xác minh) → chưa có tên.
                StartSession(guest: false, EmailLink(pendingEmail), needsProfile: true);
                EndCode();
                return new AuthResult { status = AuthStatus.Ok, needsProfile = true };
            });
        }

        public void ResendVerification(Action<AuthResult> done)
        {
            Reply(done, () =>
            {
                if (purpose == CodePurpose.None) Debug.LogError("[FakeAuth] Gửi lại thư khi không có bước nào chờ xác minh.");
                return AuthResult.Of(AuthStatus.Ok);
            });
        }

        public void RequestPasswordReset(string email, Action<AuthResult> done)
        {
            // Luôn Ok: không lộ email nào có tài khoản (mục 5.5).
            Reply(done, () =>
            {
                BeginCode(CodePurpose.Reset, Norm(email));
                return AuthResult.Of(AuthStatus.Ok);
            });
        }

        public void CreateProfile(string name, Action<AuthResult> done)
        {
            Reply(done, () =>
            {
                if (session == null)
                {
                    Debug.LogError("[FakeAuth] CreateProfile khi chưa có phiên.");
                    return AuthResult.Of(AuthStatus.SessionExpired);
                }
                if (string.Equals(name.Trim(), TakenName, StringComparison.OrdinalIgnoreCase)) return AuthResult.Of(AuthStatus.NameTaken);
                session.needsProfile = false;
                Save();
                PlayerProfile.ResetAll();   // tài khoản mới bắt đầu từ đầu
                SetName(name.Trim());
                // Tạo tài khoản bằng cách thật ngay từ đầu cũng được quà (mục 2). Khách thì chưa.
                if (!IsGuest) mail.AddGift(MailKinds.WelcomeGift, session.links[0].provider);
                return AuthResult.Of(AuthStatus.Ok);
            });
        }

        public void Link(AuthProvider p, Action<AuthResult> done)
        {
            Reply(done, () =>
            {
                if (session == null) return AuthResult.Of(AuthStatus.SessionExpired);
                var outcome = Cfg != null ? Cfg.providerOutcome : FakeAuthConfig.ProviderOutcome.NewAccount;
                if (outcome == FakeAuthConfig.ProviderOutcome.Cancel) return AuthResult.Of(AuthStatus.Cancelled);
                if (outcome == FakeAuthConfig.ProviderOutcome.TakenByOther)
                {
                    takenProvider = p;
                    return AuthResult.Of(AuthStatus.AccountTakenByOther);
                }
                AddLink(ProviderLink(p));
                return AuthResult.Of(AuthStatus.Ok);
            });
        }

        public void LinkEmail(string email, string password, Action<AuthResult> done)
        {
            Reply(done, () =>
            {
                string e = Norm(email);
                if (e == TakenLinkEmail || e == ExistingEmail || e == UnverifiedEmail) return AuthResult.Of(AuthStatus.EmailTaken);
                AddLink(EmailLink(e));
                return AuthResult.Of(AuthStatus.Ok);
            });
        }

        public void SwitchToTakenAccount(Action<AuthResult> done)
        {
            Reply(done, () =>
            {
                // Không có quà: tài khoản đó đã có sẵn. Bản giả chỉ đổi phiên + tên (một bộ dữ liệu trên máy).
                StartSession(guest: false, ProviderLink(takenProvider), needsProfile: false);
                SetName(ExistingName);
                return AuthResult.Of(AuthStatus.Ok);
            });
        }

        public void Logout()
        {
            session = null;
            Save();
        }

        public void DeleteAccount(Action<AuthResult> done)
        {
            PlayerProfile.ResetAll();
            PlayerPrefs.DeleteKey(KName);
            PlayerPrefs.DeleteKey(KId);
            session = null;
            Save();
            mail.ClearAll();
            NameChanged?.Invoke();
            done?.Invoke(AuthResult.Of(AuthStatus.Ok));
        }

        /// <summary>Menu Editor Coinpybara ▸ Giả lập ▸ Đăng nhập ở máy khác: máy chủ đẩy phiên này ra.</summary>
        public void SimulateSessionLost(AuthStatus why)
        {
            session = null;
            Save();
            SessionLost?.Invoke(why);
        }

        /// <summary>Có hiện cách đăng nhập Apple (iOS, hoặc giả iOS trong FakeAuthConfig).</summary>
        public static bool AppleAvailable =>
            Application.platform == RuntimePlatform.IPhonePlayer || (Cfg != null && Cfg.pretendIOS);

        // ============================================================
        //  NỘI BỘ
        // ============================================================

        /// <summary>Giả độ trễ máy chủ; mất mạng thì mọi lệnh trả Offline.</summary>
        private static void Reply(Action<AuthResult> done, Func<AuthResult> work)
        {
            ServiceRunner.After(Delay, () =>
            {
                var r = Cfg != null && Cfg.offline ? AuthResult.Of(AuthStatus.Offline) : work();
                done?.Invoke(r);
            });
        }

        /// <summary>Bảo trì / bắt buộc cập nhật / bị khoá — áp dụng ở ResumeSession và lúc đăng nhập.</summary>
        private static AuthResult ServerGate()
        {
            if (Cfg == null) return AuthResult.Of(AuthStatus.Ok);
            switch (Cfg.server)
            {
                case FakeAuthConfig.ServerState.Maintenance:
                    return new AuthResult { status = AuthStatus.Maintenance, until = Cfg.maintenanceUntil };
                case FakeAuthConfig.ServerState.UpdateRequired:
                    return AuthResult.Of(AuthStatus.UpdateRequired);
                case FakeAuthConfig.ServerState.Banned:
                    return new AuthResult { status = AuthStatus.Banned, until = Cfg.bannedUntil };
                default:
                    return AuthResult.Of(AuthStatus.Ok);
            }
        }

        private void BeginCode(CodePurpose p, string email)
        {
            purpose = p;
            pendingEmail = email;
            codeTries = 0;
        }

        private void EndCode()
        {
            purpose = CodePurpose.None;
            pendingEmail = null;
            codeTries = 0;
        }

        private AuthResult CheckCode(string code)
        {
            if (purpose == CodePurpose.None)
            {
                Debug.LogError("[FakeAuth] Nhập mã khi không có bước nào chờ mã.");
                return AuthResult.Of(AuthStatus.CodeExpired);
            }
            if (codeTries >= MaxTries) return AuthResult.Of(AuthStatus.CodeLocked);
            if (code == ExpiredCode) return AuthResult.Of(AuthStatus.CodeExpired);
            if (code == GoodCode) return AuthResult.Of(AuthStatus.Ok);
            codeTries++;
            if (codeTries >= MaxTries) return AuthResult.Of(AuthStatus.CodeLocked);
            return new AuthResult { status = AuthStatus.CodeWrong, triesLeft = MaxTries - codeTries };
        }

        private void StartSession(bool guest, LinkedLogin? link, bool needsProfile)
        {
            session = new Session { accountId = PlayerId, guest = guest, needsProfile = needsProfile };
            if (link.HasValue) session.links.Add(link.Value);
            Save();
            LinksChanged?.Invoke();
        }

        private void AddLink(LinkedLogin link)
        {
            foreach (var l in session.links)
                if (l.provider == link.provider) return;
            bool wasGuest = IsGuest;
            session.links.Add(link);
            session.guest = false;
            Save();
            // Khách liên kết LẦN ĐẦU → quà (cờ giftSent chặn lần hai). Liên kết thêm cách thứ hai, thứ ba: không quà.
            if (wasGuest) mail.AddGift(MailKinds.LinkGift, link.provider);
            LinksChanged?.Invoke();
        }

        private static LinkedLogin ProviderLink(AuthProvider p)
        {
            string label;
            switch (p)
            {
                case AuthProvider.Google: label = AuthText.Mask(Cfg != null ? Cfg.googleEmail : string.Empty); break;
                case AuthProvider.Facebook: label = Cfg != null ? Cfg.facebookName : AuthText.Name(p); break;
                case AuthProvider.Apple: label = "email ẩn"; break;
                default: label = string.Empty; break;
            }
            return new LinkedLogin { provider = p, label = label };
        }

        private static LinkedLogin EmailLink(string email) => new LinkedLogin { provider = AuthProvider.Email, label = AuthText.Mask(email) };

        private static string ProviderName(AuthProvider p)
        {
            if (Cfg == null) return string.Empty;
            switch (p)
            {
                case AuthProvider.Google: return Cfg.googleName;
                case AuthProvider.Facebook: return Cfg.facebookName;
                default: return string.Empty;
            }
        }

        private static string ProviderEmail(AuthProvider p) => p == AuthProvider.Google && Cfg != null ? Cfg.googleEmail : string.Empty;

        private static string Norm(string email) => (email ?? string.Empty).Trim().ToLowerInvariant();

        private static Session Load()
        {
            string json = PlayerPrefs.GetString(KSession, string.Empty);
            if (string.IsNullOrEmpty(json)) return null;
            try
            {
                var s = JsonUtility.FromJson<Session>(json);
                if (s != null && s.links == null) s.links = new List<LinkedLogin>();
                return s;
            }
            catch (Exception e)
            {
                Debug.LogError($"[FakeAuth] Phiên lưu hỏng, bỏ qua: {e.Message}");
                return null;
            }
        }

        private void Save()
        {
            if (session == null) PlayerPrefs.DeleteKey(KSession);
            else PlayerPrefs.SetString(KSession, JsonUtility.ToJson(session));
            PlayerPrefs.Save();
        }
    }

    /// <summary>
    /// Góp ý giả (HANDOFF Cài đặt mục 7): ghi Debug.Log và nối vào file feedback.txt trong persistentDataPath.
    /// Thông tin máy: phiên bản game, loại máy, hệ điều hành.
    /// </summary>
    public class LocalFeedbackService : IFeedbackService
    {
        public void Send(FeedbackType type, string text, bool attachDeviceInfo)
        {
            var sb = new StringBuilder();
            sb.Append('[').Append(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")).Append("] ").Append(type).AppendLine();
            if (attachDeviceInfo)
                sb.Append("Phiên bản ").Append(Application.version)
                  .Append(" · ").Append(SystemInfo.deviceModel)
                  .Append(" · ").Append(SystemInfo.operatingSystem).AppendLine();
            sb.AppendLine(text).AppendLine();

            string path = Path.Combine(Application.persistentDataPath, "feedback.txt");
            Debug.Log($"[Feedback] {sb}(ghi vào {path})");
            try { File.AppendAllText(path, sb.ToString(), Encoding.UTF8); }
            catch (Exception e) { Debug.LogError($"[Feedback] Không ghi được {path}: {e.Message}"); }
        }
    }
}
