using UnityEditor;
using UnityEngine;
using Coinpybara.Account;

namespace Coinpybara.EditorTools
{
    /// <summary>
    /// Menu Coinpybara ▸ Giả lập (HANDOFF Đăng nhập mục 3.4): thử các tình huống không bấm ra được trong game.
    /// </summary>
    internal static class AuthSimulationMenu
    {
        private const string KickMenu = "Coinpybara/Giả lập/Đăng nhập ở máy khác";

        /// <summary>Đang chơi (màn hình chính hay giữa ván): máy chủ đẩy phiên này ra → hộp ĐĂNG NHẬP Ở MÁY KHÁC.</summary>
        [MenuItem(KickMenu, false, 130)]
        private static void Kick()
        {
            if (GameServices.Account is FirebaseAccountService fb) fb.SimulateSessionLost(AuthStatus.Kicked);
            else if (GameServices.Account is LocalAccountService local) local.SimulateSessionLost(AuthStatus.Kicked);
            else Debug.LogError("[Giả lập] Dịch vụ tài khoản không có chức năng giả lập.");
        }

        [MenuItem(KickMenu, true)]
        private static bool KickValid() => Application.isPlaying;

        /// <summary>Về trạng thái chưa đăng nhập: lần mở game sau rơi vào màn Đăng nhập. Không xoá dữ liệu chơi. Với Firebase: chỉ có tác dụng khi đang chạy game (đăng xuất).</summary>
        [MenuItem("Coinpybara/Giả lập/Xoá phiên đăng nhập", false, 131)]
        private static void ClearSession()
        {
            GameServices.Account.Logout();
            PlayerPrefs.DeleteKey(LocalAccountService.KSession);
            PlayerPrefs.Save();
            Debug.Log("[Giả lập] Đã xoá phiên đăng nhập — bấm Play ở scene Loading để vào màn Đăng nhập.");
        }
    }
}
