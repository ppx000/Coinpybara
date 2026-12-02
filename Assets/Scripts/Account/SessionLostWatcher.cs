using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using Coinpybara.Net;
using Coinpybara.Online;
using Coinpybara.UI;

namespace Coinpybara.Account
{
    /// <summary>
    /// Mất phiên giữa chừng (HANDOFF Đăng nhập mục 3.1) — ở màn hình chính, giữa ván, Phòng chờ hay chính màn Loading.
    ///
    /// Bị đẩy ra / máy chủ từ chối (rà lỗi 02/12/2026 #4–#6, #24, #34, user chốt): KHÔNG hiện hộp đè lên màn đang ở (hộp nằm
    /// trong scene đó, đổi scene là mất — trước đây Dựng lại bàn / màn Loading làm mất hộp, máy đã đăng xuất vẫn vào màn chính).
    /// Thay vào đó VỀ THẲNG màn Loading (<see cref="BackToLoading"/>): gỡ scene đang ở (Phòng chờ / màn ghép gửi lệnh rời phòng /
    /// huỷ ghép lúc gỡ — khi đó máy vẫn còn đăng nhập nên lệnh đi được), thôi giữ ván online (không rời ván: máy mới vào lại đúng
    /// ghế). Màn Loading thấy <see cref="KickedPending"/> thì hiện hộp ĐĂNG NHẬP Ở MÁY KHÁC; bấm ĐĂNG NHẬP LẠI mới đăng xuất (user
    /// chốt 01/12: phải đăng nhập lại từ đầu) rồi ra màn Đăng nhập. Bảo trì / bắt cập nhật / bị khoá: màn Loading tự hỏi lại
    /// máy chủ và hiện hộp tương ứng (giữ đăng nhập).
    ///
    /// Đang ở chính màn Loading mà scene đích đã nạp dở (không huỷ được lần nạp đó): màn Loading tự xử lý
    /// (<see cref="InterruptLoading"/>) — cho scene đích hiện lên rồi bật về ngay (<see cref="OnSceneLoaded"/>).
    /// </summary>
    public static class SessionLostWatcher
    {
        public const string LoadingScene = "Loading";

        /// <summary>Bị máy khác đẩy ra, chưa bấm ĐĂNG NHẬP LẠI (vẫn còn đăng nhập — để lệnh rời phòng / huỷ ghép kịp gửi).</summary>
        public static bool KickedPending { get; private set; }

        /// <summary>Đang trên đường về màn Loading (chưa tới) — Dựng lại bàn và các lần về khác bỏ qua.</summary>
        public static bool Returning { get; private set; }

        /// <summary>Màn Loading đang chạy đăng ký: tự dừng luồng của nó và về lại chính nó. Trả false = không xử lý được.</summary>
        public static Func<bool> InterruptLoading;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            KickedPending = false;
            Returning = false;
            InterruptLoading = null;
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        /// <summary>Máy khác vừa nhận phiên tài khoản (SessionLink): về màn Loading, ở đó hiện hộp ĐĂNG NHẬP Ở MÁY KHÁC.</summary>
        public static void Kicked()
        {
            KickedPending = true;
            BackToLoading();
        }

        /// <summary>Về màn Loading, giữ đăng nhập (xem đầu lớp). Gọi nhiều lần cũng chỉ về một lần.</summary>
        public static void BackToLoading()
        {
            if (Returning) return;
            Returning = true;
            // Ván online: thôi giữ kết nối (không gửi Rời ván — ván còn đó cho lần vào lại / cho máy mới).
            if (GameServices.Matches is NetMatchService net) net.Suspend();
            OnlineSession.PendingMatch = null;
            if (MatchRebuild.InProgress) MatchRebuild.End();   // lớp mờ "bày lại bàn" sống qua lần nạp scene — gỡ
            if (SceneManager.GetActiveScene().name == LoadingScene && InterruptLoading != null && InterruptLoading()) return;
            SceneManager.LoadScene(LoadingScene);
        }

        /// <summary>Màn Loading đã vào (LoadingScreenController.Start) — lần về đã xong.</summary>
        public static void Arrived() => Returning = false;

        /// <summary>
        /// Hộp ĐĂNG NHẬP Ở MÁY KHÁC ở màn Loading: ĐĂNG NHẬP LẠI thì đăng xuất (chưa đăng xuất từ lúc bị đẩy — chờ lệnh rời phòng /
        /// huỷ ghép gửi xong) rồi nạp lại màn Loading → không còn phiên → màn Đăng nhập.
        /// </summary>
        public static void ShowKickedAtLoading()
        {
            void Relogin()
            {
                KickedPending = false;
                GameServices.Account.Logout();
                SceneManager.LoadScene(LoadingScene);
            }
            var box = NoticeDialog.Instance;   // thiếu prefab thì NoticeDialog đã báo lỗi
            if (box != null) box.ShowKicked(Relogin);
            else Relogin();
        }

        /// <summary>Đang về màn Loading mà một scene khác vừa nạp (scene đích nạp dở của màn Loading) → về tiếp.</summary>
        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (Returning && mode == LoadSceneMode.Single && scene.name != LoadingScene) SceneManager.LoadScene(LoadingScene);
        }

        private static void Back() => SceneManager.LoadScene(LoadingScene);

        /// <summary>
        /// Hộp TÀI KHOẢN BỊ KHOÁ khi đang ở màn hình chính (lệnh tài khoản trả Banned — Cài đặt ▸ liên kết, Thêm email; Đợt 4):
        /// ĐÃ HIỂU thì về scene Loading (ResumeSession báo khoá rồi đăng xuất). Email hỗ trợ do máy chủ báo
        /// (<see cref="ServerStatus.SupportEmail"/>, biến SUPPORT_EMAIL); chưa đặt thì hộp bỏ câu đó.
        /// </summary>
        public static void ShowBanned(string until)
        {
            var box = NoticeDialog.Instance;
            if (box == null) return;
            box.ShowBanned("ID " + GameServices.Account.PlayerId, until, ServerStatus.SupportEmail, Back);
        }
    }
}
