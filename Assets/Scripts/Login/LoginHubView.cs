using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Coinpybara.Account;
using Coinpybara.UI;

namespace Coinpybara.Login
{
    /// <summary>
    /// Màn chọn cách đăng nhập (HANDOFF Đăng nhập mục 5.1): dải vàng phiên hết hạn, [iOS] Apple · Google · Facebook,
    /// "hoặc", ĐĂNG NHẬP BẰNG EMAIL, link Đăng ký, CHƠI NGAY (hộp TÀI KHOẢN KHÁCH trước).
    /// </summary>
    public class LoginHubView : LoginView
    {
        public GameObject banner;
        public TextMeshProUGUI bannerText;
        public GameObject appleRow;
        public Button appleButton;
        public TextMeshProUGUI appleLabel;
        public Button googleButton;
        public TextMeshProUGUI googleLabel;
        public Button facebookButton;
        public TextMeshProUGUI facebookLabel;
        public Button emailButton;
        public Button registerLink;
        public Button guestButton;
        public TextMeshProUGUI guestLabel;

        protected override void Wire()
        {
            appleButton.onClick.AddListener(() => Provider(AuthProvider.Apple, appleLabel));
            googleButton.onClick.AddListener(() => Provider(AuthProvider.Google, googleLabel));
            facebookButton.onClick.AddListener(() => Provider(AuthProvider.Facebook, facebookLabel));
            emailButton.onClick.AddListener(() => { if (!screen.Busy) screen.ToEmail(screen.SharedEmail, true); });
            registerLink.onClick.AddListener(() => { if (!screen.Busy) screen.ToRegister(screen.SharedEmail); });
            guestButton.onClick.AddListener(Guest);
        }

        public override void OnShow()
        {
            appleRow.SetActive(LocalAccountService.AppleAvailable);
        }

        public void SetBanner(string text)
        {
            banner.SetActive(!string.IsNullOrEmpty(text));
            bannerText.text = text ?? string.Empty;
        }

        private void Provider(AuthProvider p, TextMeshProUGUI label)
        {
            string name = AuthText.Name(p);
            screen.Run(label, "Đang mở " + name + "…", cb => GameServices.Account.SignIn(p, cb), r =>
            {
                switch (r.status)
                {
                    case AuthStatus.Ok:
                        if (r.needsProfile) screen.ToProfile(r.suggestedName);
                        else screen.EnterMainWelcome();
                        break;
                    case AuthStatus.NotSupported:
                        screen.Toast("Đăng nhập bằng " + name + " sẽ có ở bản sau");
                        break;
                    case AuthStatus.Cancelled:
                        screen.Toast("Đã huỷ đăng nhập bằng " + name);
                        break;
                    case AuthStatus.EmailUsedByOtherMethod:
                        var box = NoticeDialog.Instance;
                        if (box != null) box.ShowEmailCollision(r.email, name, () => screen.ToEmail(r.email, true));
                        break;
                    case AuthStatus.TooManyAttempts:
                        screen.Toast(AuthText.TooManyText);
                        break;
                    default:
                        screen.UnexpectedError($"SignIn({p})", r.status);
                        break;
                }
            });
        }

        private void Guest()
        {
            if (screen.Busy) return;
            var box = NoticeDialog.Instance;
            if (box == null) return;
            box.ShowGuestInfo(() => screen.Run(guestLabel, "ĐANG VÀO…", cb => GameServices.Account.SignIn(AuthProvider.Guest, cb), r =>
            {
                switch (r.status)
                {
                    case AuthStatus.Ok:
                        // Máy đã có khách cũ đặt tên rồi (phiên lưu về chậm — Đợt 4): vào lại đúng khách đó, không qua Đặt tên.
                        if (r.needsProfile) screen.ToProfile(null);
                        else screen.EnterMainWelcome();
                        break;
                    case AuthStatus.TooManyAttempts:   // Firebase giới hạn số tài khoản khách tạo từ một địa chỉ mạng
                        screen.Toast(AuthText.TooManyText);
                        break;
                    default:
                        screen.UnexpectedError("SignIn(Guest)", r.status);
                        break;
                }
            }));
        }
    }
}
