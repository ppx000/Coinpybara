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
            if (why == AuthStatus.Banned)
            {
                // Bản thật: ngày và email hỗ trợ do máy chủ trả về. Bản giả lấy chuỗi cố định trong FakeAuthConfig.
                var cfg = FakeAuthConfigLink.Config;
                ShowBanned(cfg != null ? cfg.bannedUntil : string.Empty);
                return;
            }
            ShowKicked();
        }

        /// <summary>
        /// Hộp ĐĂNG NHẬP Ở MÁY KHÁC (máy chủ đẩy máy này ra — SessionLink, 01/12/2026): ĐĂNG NHẬP LẠI thì về scene Loading.
        /// </summary>
        public static void ShowKicked()
        {
            var box = NoticeDialog.Instance;   // thiếu prefab thì NoticeDialog đã báo lỗi
            if (box != null) box.ShowKicked(Back);
        }

        private static void Back() => SceneManager.LoadScene(LoadingScene);

        /// <summary>
        /// Hộp TÀI KHOẢN BỊ KHOÁ khi đang ở màn hình chính (lệnh tài khoản trả Banned — Cài đặt ▸ liên kết, Thêm email; Đợt 4):
        /// ĐÃ HIỂU thì về scene Loading (ResumeSession báo khoá rồi đăng xuất).
        /// </summary>
        public static void ShowBanned(string until)
        {
            var box = NoticeDialog.Instance;
            if (box == null) return;
            var cfg = FakeAuthConfigLink.Config;
            box.ShowBanned(GameServices.Account.PlayerId, until, cfg != null ? cfg.supportEmail : string.Empty, Back);
        }
    }
}
