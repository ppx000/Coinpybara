using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Coinpybara.Account;

namespace Coinpybara.Login
{
    /// <summary>
    /// Đăng nhập Email (HANDOFF Đăng nhập mục 5.2 + bảng 3.3): sai thì viền đỏ CẢ HAI ô, từ lần sai thứ 3 thêm
    /// "· còn N lần thử"; sai lần 5 khoá 5 phút, xoá ô mật khẩu, đếm ngược trên dòng báo và nút.
    /// </summary>
    public class EmailLoginView : LoginView
    {
        public InputBox emailBox;
        public PasswordField password;
        public Button forgotLink;
        public TextMeshProUGUI message;
        public ActionButton loginButton;
        public Button registerLink;

        private const string Idle = "ĐĂNG NHẬP";
        private float lockedUntil;

        private bool Locked => Time.realtimeSinceStartup < lockedUntil;

        protected override void Wire()
        {
            emailBox.input.onValueChanged.AddListener(v => { screen.SharedEmail = v; ClearErrors(); Refresh(); });
            password.box.input.onValueChanged.AddListener(_ => { ClearErrors(); Refresh(); });
            forgotLink.onClick.AddListener(() => { if (!screen.Busy) screen.ToForgot(emailBox.Text); });
            registerLink.onClick.AddListener(() => { if (!screen.Busy) screen.ToRegister(emailBox.Text); });
            loginButton.button.onClick.AddListener(Submit);
        }

        public void Prefill(string emailAddress, bool clearPassword)
        {
            emailBox.Set(emailAddress);
            if (clearPassword) password.box.Set(string.Empty);
            message.text = string.Empty;
        }

        public override void OnShow() => Refresh();

        public override void Back() => screen.ToHub();

        private void ClearErrors()
        {
            if (Locked) return;
            message.text = string.Empty;
            emailBox.SetError(false);
            password.box.SetError(false);
        }

        private void Update()
        {
            if (lockedUntil > 0f) Refresh();
        }

        private void Refresh()
        {
            bool locked = Locked;
            if (locked)
            {
                string left = AuthText.MinSec(lockedUntil - Time.realtimeSinceStartup);
                message.text = "Sai quá 5 lần. Thử lại sau " + left;
                message.color = MessageColors.Error;
                if (!screen.Busy) loginButton.label.text = "THỬ LẠI SAU " + left;
            }
            else if (lockedUntil > 0f)
            {
                lockedUntil = 0f;
                message.text = string.Empty;
                loginButton.label.text = Idle;
            }
            loginButton.SetDim(locked || emailBox.Text.Trim().Length == 0 || password.box.Text.Length == 0);
        }

        private void Submit()
        {
            if (screen.Busy) return;
            if (Locked) { screen.Toast("Đợi hết giờ khoá rồi thử lại nhé"); return; }
            string e = emailBox.Text.Trim();
            string pw = password.box.Text;
            if (e.Length == 0 || pw.Length == 0)
            {
                Error("Nhập email và mật khẩu");
                emailBox.SetError(e.Length == 0);
                password.box.SetError(pw.Length == 0);
                return;
            }
            if (!AuthText.IsEmail(e))
            {
                Error("Email chưa đúng dạng, ví dụ: ten@gmail.com");
                emailBox.SetError(true);
                return;
            }

            screen.Run(loginButton.label, "ĐANG ĐĂNG NHẬP…", cb => GameServices.Account.SignInEmail(e, pw, cb), r =>
            {
                switch (r.status)
                {
                    case AuthStatus.Ok:
                        if (r.needsProfile) screen.ToProfile(null);
                        else screen.EnterMainWelcome();
                        break;
                    case AuthStatus.EmailUnverified:
                        screen.ToVerify(e, this);
                        screen.Toast("Email chưa xác minh. Đã gửi mã mới tới " + AuthText.Mask(e));
                        break;
                    case AuthStatus.WrongCredentials:
                        // Lần sai thứ 3 trở đi (còn ≤ 2 lần) mới nói số lần còn lại.
                        Error("Email hoặc mật khẩu chưa đúng" + (r.triesLeft <= 2 ? " · còn " + r.triesLeft + " lần thử" : string.Empty));
                        emailBox.SetError(true);
                        password.box.SetError(true);
                        break;
                    case AuthStatus.TooManyAttempts:
                        lockedUntil = Time.realtimeSinceStartup + r.lockSeconds;
                        password.box.Set(string.Empty);
                        emailBox.SetError(true);
                        password.box.SetError(true);
                        Refresh();
                        break;
                    default:
                        Debug.LogError($"[Login] SignInEmail trả {r.status} — màn Email chưa xử lý.");
                        break;
                }
            });
        }

        private void Error(string text)
        {
            message.text = text;
            message.color = MessageColors.Error;
        }
    }
}
