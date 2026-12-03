using System.Text.RegularExpressions;

namespace Coinpybara.Account
{
    /// <summary>Cách đăng nhập (HANDOFF Đăng nhập mục 3.2). Guest = tài khoản khách, chưa gắn cách nào.</summary>
    public enum AuthProvider { Google, Facebook, Apple, Email, Guest }

    /// <summary>Kết quả mọi lệnh tài khoản (mục 3.2, bảng lỗi → giao diện ở mục 3.3).</summary>
    public enum AuthStatus
    {
        Ok, Cancelled, Offline, Maintenance, UpdateRequired, Banned, SessionExpired, Kicked,
        WrongCredentials, TooManyAttempts, EmailUnverified, EmailTaken,
        /// <summary>Email của Google/Facebook/Apple trùng một tài khoản Email đã có.</summary>
        EmailUsedByOtherMethod,
        CodeWrong, CodeExpired, CodeLocked,
        /// <summary>Lúc liên kết: tài khoản Google/… đó đã thuộc một tài khoản Coinpybara khác.</summary>
        AccountTakenByOther,
        NameTaken,
        /// <summary>Không có phiên lưu trên máy (ResumeSession).</summary>
        NoSession,
        /// <summary>Cách đăng nhập này chưa có (Apple; hoặc nền tảng không hỗ trợ — Google / Facebook có từ đợt 2).</summary>
        NotSupported,
        /// <summary>Lỗi khác từ máy chủ (đã log).</summary>
        Failed,
        /// <summary>
        /// Không khởi động được Firebase trên máy (Google Play services cũ / thiếu, cấu hình hỏng — đã log). THỬ LẠI khởi động lại
        /// Firebase, không cần tắt game (Đợt 4, 30/11/2026). Đặt CUỐI enum để không đổi số của các trạng thái cũ.
        /// </summary>
        ServiceUnavailable
    }

    public struct AuthResult
    {
        public AuthStatus status;
        /// <summary>CodeWrong, WrongCredentials: số lần thử còn lại.</summary>
        public int triesLeft;
        /// <summary>TooManyAttempts: số giây bị khoá.</summary>
        public int lockSeconds;
        /// <summary>Banned, Maintenance: giờ / ngày hiển thị (máy chủ trả về).</summary>
        public string until;
        /// <summary>Tài khoản mới, chưa đặt tên.</summary>
        public bool needsProfile;
        /// <summary>EmailUsedByOtherMethod: email bị trùng. SignIn bằng nhà cung cấp: tên nhà cung cấp trả về (điền sẵn ô tên).</summary>
        public string email;
        public string suggestedName;
        /// <summary>
        /// LinkEmail: email đã xác minh từ trước (bấm link rồi mới mở lại hộp Thêm email) nên đã gắn xong luôn — không cần bước
        /// XÁC MINH (lỗi 4.10, 02/12/2026).
        /// </summary>
        public bool linked;
        /// <summary>
        /// Banned: tài khoản bị khoá là tài khoản nào, để hộp TÀI KHOẢN BỊ KHOÁ ghi đúng (rà lỗi 02/12 #8): "ID 1234-5678" (đã
        /// đăng nhập — đọc trước khi đăng xuất), hoặc cách đăng nhập + email khi đăng nhập hỏng ("Google an@gmail.com").
        /// </summary>
        public string bannedWho;

        public bool Ok => status == AuthStatus.Ok;

        public static AuthResult Of(AuthStatus s) => new AuthResult { status = s };
    }

    /// <summary>Một cách đăng nhập đã gắn với tài khoản. label: "ca•••@gmail.com", tên Facebook, "email ẩn".</summary>
    [System.Serializable]
    public struct LinkedLogin
    {
        public AuthProvider provider;
        public string label;
    }

    /// <summary>Chữ dùng chung của luồng đăng nhập.</summary>
    public static class AuthText
    {
        private static readonly Regex EmailPattern = new Regex(@"^[^\s@]+@[^\s@]+\.[^\s@]{2,}$");

        /// <summary>Tên khi tài khoản chưa có tên (chuyển từ bản giả LocalAccountService, 02/12/2026).</summary>
        public const string DefaultName = "Người chơi";

        /// <summary>Đăng nhập Apple chỉ có trên iOS: hiện nút Apple (màn Đăng nhập) và ô Apple (Cài đặt ▸ Liên kết).</summary>
        public static bool AppleAvailable => UnityEngine.Application.platform == UnityEngine.RuntimePlatform.IPhonePlayer;

        // ---------- Câu báo lỗi dùng chung (Đợt 4, 30/11/2026: màn hình không bao giờ im lặng khi lệnh lỗi) ----------

        /// <summary>Lỗi lạ / chưa lường trước (đã ghi log).</summary>
        public const string FailedText = "Có lỗi xảy ra, thử lại sau nhé";
        /// <summary>Firebase chặn vì thao tác quá nhiều (TooManyRequests).</summary>
        public const string TooManyText = "Bạn thao tác nhanh quá. Thử lại sau ít phút nhé";
        /// <summary>Email sai dạng (gõ sai, hoặc Firebase từ chối email).</summary>
        public const string BadEmailText = "Email chưa đúng dạng, ví dụ: ten@gmail.com";
        public const string OfflineText = "Không có mạng. Kiểm tra Wi-Fi hoặc dữ liệu di động.";
        /// <summary>Phiên hết hạn khi đang ở màn hình chính (Cài đặt) — không có màn Đăng nhập để quay về.</summary>
        public const string SessionExpiredText = "Phiên đăng nhập đã hết hạn. Hãy đăng xuất rồi đăng nhập lại nhé";
        /// <summary>Khởi động Firebase hỏng (<see cref="AuthStatus.ServiceUnavailable"/>).</summary>
        public const string ServiceUnavailableText = "Không khởi động được dịch vụ đăng nhập. Hãy cập nhật Google Play services rồi thử lại.";

        public static string Name(AuthProvider p)
        {
            switch (p)
            {
                case AuthProvider.Google: return "Google";
                case AuthProvider.Facebook: return "Facebook";
                case AuthProvider.Apple: return "Apple";
                case AuthProvider.Email: return "Email";
                default: return "Khách";
            }
        }

        public static bool IsEmail(string e) => !string.IsNullOrEmpty(e) && EmailPattern.IsMatch(e.Trim());

        /// <summary>Email che (mục 5.3): 2 ký tự đầu + "•••@" + tên miền, ví dụ ba•••@gmail.com.</summary>
        public static string Mask(string email)
        {
            if (string.IsNullOrEmpty(email)) return string.Empty;
            int at = email.IndexOf('@');
            if (at < 0) return email;
            string user = email.Substring(0, at);
            return (user.Length > 2 ? user.Substring(0, 2) : user) + "•••@" + email.Substring(at + 1);
        }

        /// <summary>m:ss, làm tròn lên.</summary>
        public static string MinSec(float seconds)
        {
            int s = UnityEngine.Mathf.CeilToInt(UnityEngine.Mathf.Max(0f, seconds));
            return (s / 60) + ":" + (s % 60).ToString("00");
        }
    }

    /// <summary>Điều kiện mật khẩu (mục 4.2): 8 ký tự trở lên, có cả chữ và số.</summary>
    public static class PasswordRules
    {
        public static bool LongEnough(string p) => p != null && p.Length >= 8;

        public static bool LettersAndDigits(string p)
        {
            if (string.IsNullOrEmpty(p)) return false;
            bool letter = false, digit = false;
            foreach (char c in p)
            {
                if (char.IsLetter(c)) letter = true;
                else if (char.IsDigit(c)) digit = true;
            }
            return letter && digit;
        }

        public static bool Ok(string p) => LongEnough(p) && LettersAndDigits(p);

        public const string NotOkMessage = "Mật khẩu cần 8 ký tự trở lên, có cả chữ và số";
    }
}
