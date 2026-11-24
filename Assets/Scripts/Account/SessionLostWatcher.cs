using UnityEngine;
using UnityEngine.SceneManagement;
using Coinpybara.UI;

namespace Coinpybara.Account
{
    /// <summary>
    /// Mất phiên giữa chừng (HANDOFF Đăng nhập mục 3.1): bị đẩy ra vì máy khác, bị khoá — ở màn hình chính hay giữa
    /// ván. Hiện hộp tương ứng trên mọi thứ khác (<see cref="NoticeDialog"/>); bấm nút của hộp thì về scene Loading.
    /// Tự đăng ký khi game chạy, không cần đặt vào scene.
    /// </summary>
    public static class SessionLostWatcher
    {
        public const string LoadingScene = "Loading";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Init()
        {
            GameServices.Account.SessionLost -= OnLost;
            GameServices.Account.SessionLost += OnLost;
        }

        private static void OnLost(AuthStatus why)
        {
            var box = NoticeDialog.Instance;
            if (box == null) return;
            void Back() => SceneManager.LoadScene(LoadingScene);
            if (why == AuthStatus.Banned)
            {
                // Bản thật: ngày và email hỗ trợ do máy chủ trả về. Bản giả lấy chuỗi cố định trong FakeAuthConfig.
                var cfg = FakeAuthConfigLink.Config;
                box.ShowBanned(GameServices.Account.PlayerId, cfg != null ? cfg.bannedUntil : string.Empty,
                               cfg != null ? cfg.supportEmail : string.Empty, Back);
            }
            else box.ShowKicked(Back);
        }
    }
}
