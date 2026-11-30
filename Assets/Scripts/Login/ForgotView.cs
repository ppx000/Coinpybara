using TMPro;
using UnityEngine;
using Coinpybara.Account;

namespace Coinpybara.Login
{
    /// <summary>
    /// Quên mật khẩu, 1 bước (Firebase gửi LINK đặt mật khẩu mới — thay cho 2 bước mã 6 số của HANDOFF mục 5.5):
    /// nhập email → GỬI LINK → về Đăng nhập Email, điền sẵn email. Luôn báo đã gửi, không nói email có tài khoản hay không.
    /// </summary>
    public class ForgotView : LoginView
    {
        public InputBox emailBox;
        public TextMeshProUGUI message;
        public ActionButton sendButton;

        protected override void Wire()
        {
            emailBox.input.onValueChanged.AddListener(v =>
            {
                screen.SharedEmail = v;
                message.text = string.Empty;
                emailBox.SetError(false);
                Refresh();
            });
            sendButton.button.onClick.AddListener(Send);
        }

        public void Begin(string prefillEmail)
        {
            emailBox.Set(prefillEmail);
            message.text = string.Empty;
        }

        public override void OnShow() => Refresh();

        public override void Back() => screen.ToEmail(emailBox.Text, true);

        private void Refresh() => sendButton.SetDim(emailBox.Text.Trim().Length == 0);

        private void Send()
        {
            if (screen.Busy) return;
            string e = emailBox.Text.Trim();
            if (!AuthText.IsEmail(e))
            {
                message.text = AuthText.BadEmailText;
                message.color = MessageColors.Error;
                emailBox.SetError(true);
                return;
            }
            screen.Run(sendButton.label, "ĐANG GỬI…", cb => GameServices.Account.RequestPasswordReset(e, cb), r =>
            {
                if (r.status == AuthStatus.TooManyAttempts)
                {
                    message.text = AuthText.TooManyText;
                    message.color = MessageColors.Error;
                    return;
                }
                if (!r.Ok) { screen.UnexpectedError("RequestPasswordReset", r.status); return; }
                screen.ToEmail(e, true);
                screen.Toast("Đã gửi link đặt lại mật khẩu tới " + AuthText.Mask(e) + ". Đặt xong thì đăng nhập bằng mật khẩu mới nhé");
            });
        }
    }
}
