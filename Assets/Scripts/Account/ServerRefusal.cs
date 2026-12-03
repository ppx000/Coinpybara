using Newtonsoft.Json.Linq;
using Coinpybara.Net;

namespace Coinpybara.Account
{
    /// <summary>
    /// Máy chủ từ chối yêu cầu vì một lý do chung cho cả app (rà lỗi 02/12/2026, user chốt — Server/worker/src/game/gate.ts):
    ///   • 'kicked' (HTTP 403 / đóng WebSocket 4409): máy khác đã nhận phiên tài khoản → <see cref="SessionLink.KickedByServer"/>
    ///     (về màn Loading, hộp ĐĂNG NHẬP Ở MÁY KHÁC — #4–#6, #24).
    ///   • 'maintenance' (503 / 4503), 'update' (426 / 4426): bảo trì, app cũ hơn bản thấp nhất → về màn Loading, GIỮ đăng nhập;
    ///     màn Loading hỏi lại /v1/health rồi hiện hộp BẢO TRÌ / CÓ BẢN MỚI (#34 — không đăng xuất: khách bị đăng xuất là mất
    ///     hẳn tài khoản).
    ///   • 'banned' (403 / 4423): tài khoản bị khoá trên Firebase (K22) → về màn Loading; ResumeSession thấy khoá thì hiện hộp
    ///     TÀI KHOẢN BỊ KHOÁ.
    ///   • 'tutorialRequired' (403 / đóng 4424): chơi online (ghép bàn, tạo / vào phòng) khi chưa xong Hướng dẫn 1–3 → chỉ báo nhanh, ở lại màn đang đứng.
    /// ServerHttp (mọi lệnh HTTP) và ServerSocket (mọi kết nối) gọi vào đây trước khi trả kết quả cho bên dùng — bên dùng vẫn
    /// nhận mã lỗi như thường (để không kẹt trạng thái), chỉ không cần tự xử lý mấy trường hợp này.
    /// </summary>
    public static class ServerRefusal
    {
        public const int CloseKicked = 4409;
        public const int CloseBanned = 4423;
        public const int CloseMaintenance = 4503;
        public const int CloseUpdate = 4426;
        public const int CloseTutorial = 4424;

        /// <summary>Trả lời HTTP: là lời từ chối chung thì xử lý và trả true.</summary>
        public static bool FromHttp(long code, string text)
        {
            if (code != 403 && code != 426 && code != 503) return false;
            string error = null;
            try
            {
                if (!string.IsNullOrEmpty(text) && text.TrimStart().StartsWith("{"))
                    error = (string)JObject.Parse(text)["error"];
            }
            catch (System.Exception) { error = null; }
            return Handle(error);
        }

        /// <summary>Kết nối WebSocket bị máy chủ đóng: mã đóng là lời từ chối chung thì xử lý và trả true.</summary>
        public static bool FromClose(int code)
        {
            switch (code)
            {
                case CloseKicked: return Handle("kicked");
                case CloseBanned: return Handle("banned");
                case CloseMaintenance: return Handle("maintenance");
                case CloseUpdate: return Handle("update");
                case CloseTutorial: return Handle("tutorialRequired");
                default: return false;
            }
        }

        private static bool Handle(string error)
        {
            switch (error)
            {
                case "kicked":
                    SessionLink.KickedByServer();
                    return true;
                case "maintenance":
                case "update":
                    UnityEngine.Debug.LogWarning($"[Máy chủ] Từ chối yêu cầu ({error}) — về màn Loading.");
                    ServerStatus.Invalidate();
                    SessionLostWatcher.BackToLoading();
                    return true;
                case "banned":
                    UnityEngine.Debug.LogWarning("[Máy chủ] Tài khoản bị khoá — về màn Loading.");
                    SessionLostWatcher.BackToLoading();
                    return true;
                case "tutorialRequired":
                    // Ghép bàn / Lập đội khi chưa xong Hướng dẫn 1–3 (quyết định 13). Không đổi scene: chỉ báo nhanh, người chơi ở lại chỗ đang đứng.
                    UnityEngine.Debug.LogWarning("[Máy chủ] Chưa xong Hướng dẫn 1–3 nên chưa chơi online được.");
                    Coinpybara.UI.NoticeDialog.Instance?.Toast(Coinpybara.Net.CommandRunner.TutorialRequiredText);
                    return true;
                default:
                    return false;
            }
        }
    }
}
