using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Coinpybara.Account;

namespace Coinpybara.Login
{
    /// <summary>
    /// Đăng ký (HANDOFF Đăng nhập mục 5.3): Email, Mật khẩu + điều kiện, dòng báo (kèm link "Đăng nhập bằng email này"
    /// khi email đã có tài khoản), TẠO TÀI KHOẢN, link Đăng nhập. Không có ô nhập lại mật khẩu (đã có nút mắt).
    /// </summary>
    public class RegisterView : LoginView
    {
        public InputBox emailBox;
        public PasswordField password;
        public PasswordChecks checks;
        public TextMeshProUGUI message;
        public Button useEmailLink;
        public ActionButton createButton;
        public Button loginLink;

        protected override void Wire()
        {
            emailBox.input.onValueChanged.AddListener(v => { screen.SharedEmail = v; ClearErrors(); Refresh(); });
            password.box.input.onValueChanged.AddListener(_ => { ClearErrors(); Refresh(); });
            useEmailLink.onClick.AddListener(() => { if (!screen.Busy) screen.ToEmail(emailBox.Text.Trim(), true); });
            loginLink.onClick.AddListener(() => { if (!screen.Busy) screen.ToEmail(emailBox.Text, true); });
            createButton.button.onClick.AddListener(Submit);
        }

        public void Prefill(string emailAddress)
        {
            emailBox.Set(emailAddress);
            ClearErrors();
        }

        public override void OnShow() => Refresh();

        public override void Back() => screen.ToHub();

        private void ClearErrors()
        {
            message.text = string.Empty;
            useEmailLink.gameObject.SetActive(false);
            emailBox.SetError(false);
            password.box.SetError(false);
        }

        private void Refresh()
        {
            checks.Show(password.box.Text);
            createButton.SetDim(emailBox.Text.Trim().Length == 0 || !PasswordRules.Ok(password.box.Text));
        }

        private void Submit()
        {
            if (screen.Busy) return;
            string e = emailBox.Text.Trim();
            string pw = password.box.Text;
            if (!AuthText.IsEmail(e)) { Error(AuthText.BadEmailText); emailBox.SetError(true); return; }
            if (!PasswordRules.Ok(pw)) { Error(PasswordRules.NotOkMessage); password.box.SetError(true); return; }

            screen.Run(createButton.label, "ĐANG TẠO…", cb => GameServices.Account.RegisterEmail(e, pw, cb), r =>
            {
                switch (r.status)
                {
                    case AuthStatus.Ok:
                        screen.ToVerify(e, this);
                        screen.Toast("Đã gửi thư xác minh tới " + AuthText.Mask(e));
                        break;
                    case AuthStatus.EmailTaken:
                        Error("Email này đã có tài khoản.");
                        emailBox.SetError(true);
                        useEmailLink.gameObject.SetActive(true);
                        break;
                    case AuthStatus.TooManyAttempts:   // Firebase giới hạn số tài khoản tạo từ một địa chỉ mạng
                        Error(AuthText.TooManyText);
                        break;
                    case AuthStatus.WrongCredentials:   // Firebase từ chối email (InvalidEmail)
                        Error(AuthText.BadEmailText);
                        emailBox.SetError(true);
                        break;
                    default:
                        screen.UnexpectedError("RegisterEmail", r.status);
                        break;
                }
            });
        }

        private void Error(string text)
        {
            message.text = text;
            message.color = MessageColors.Error;
            useEmailLink.gameObject.SetActive(false);
        }
    }
}
