using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Coinpybara.Account;

namespace Coinpybara.Login
{
    /// <summary>
    /// Xác minh email bằng LINK trong thư (Firebase — thay cho ô mã 6 số của HANDOFF mục 5.4): "Mở thư gửi tới … và
    /// bấm link xác minh", nút TÔI ĐÃ XÁC MINH (hỏi lại máy chủ), "Gửi lại thư" sau 60 giây, "Không thấy thư? … · Đổi email".
    /// Đã xác minh → màn Đặt tên (hoặc vào game nếu tài khoản đã có tên).
    /// </summary>
    public class VerifyView : LoginView
    {
        public TextMeshProUGUI description;
        public TextMeshProUGUI message;
        public ActionButton verifyButton;
        public ResendRow resend;
        public Button changeEmailLink;

        private string address;
        private LoginView from;

        protected override void Wire()
        {
            verifyButton.button.onClick.AddListener(Submit);
            resend.link.onClick.AddListener(Resend);
            changeEmailLink.onClick.AddListener(() =>
            {
                if (screen.Busy) return;
                // Tài khoản chưa xác minh bỏ lại; đăng ký bằng email khác.
                GameServices.Account.Logout();
                screen.ToRegister(address);
            });
        }

        /// <summary><paramref name="previous"/> = màn trước (Đăng ký, hoặc Đăng nhập Email nếu đến từ "chưa xác minh").</summary>
        public void Begin(string emailAddress, LoginView previous)
        {
            address = emailAddress;
            from = previous;
            description.text = "Mở thư gửi tới <color=#1E3A5F><b>" + AuthText.Mask(emailAddress) + "</b></color>\nvà bấm link xác minh, rồi quay lại đây.";
            message.text = string.Empty;
            verifyButton.SetDim(false);
            resend.Restart();
        }

        public override void Back()
        {
            GameServices.Account.Logout();
            if (from is EmailLoginView) screen.ToEmail(address, false);
            else screen.ToRegister(address);
        }

        private void Update() => resend.Tick();

        private void Submit()
        {
            if (screen.Busy) return;
            screen.Run(verifyButton.label, "ĐANG KIỂM TRA…", cb => GameServices.Account.CheckEmailVerified(cb), r =>
            {
                switch (r.status)
                {
                    case AuthStatus.Ok:
                        screen.Toast("Đã xác minh email");
                        if (r.needsProfile) screen.ToProfile(null);
                        else screen.EnterMainWelcome();
                        break;
                    case AuthStatus.EmailUnverified:
                        message.text = "Email chưa được xác minh. Mở thư và bấm link trước nhé";
                        message.color = MessageColors.Error;
                        break;
                    case AuthStatus.SessionExpired:
                        screen.ToEmail(address, true);
                        screen.Toast("Đăng nhập lại bằng email này nhé");
                        break;
                    default:
                        Debug.LogError($"[Login] CheckEmailVerified trả {r.status} — màn Xác minh chưa xử lý.");
                        break;
                }
            });
        }

        private void Resend()
        {
            if (screen.Busy || !resend.Ready) return;
            screen.Run(null, null, cb => GameServices.Account.ResendVerification(cb), r =>
            {
                if (!r.Ok) { Debug.LogError($"[Login] ResendVerification trả {r.status}."); return; }
                message.text = string.Empty;
                resend.Restart();
                screen.Toast("Đã gửi lại thư tới " + AuthText.Mask(address));
            });
        }
    }
}
