using System;
using System.Collections.Generic;
using Coinpybara.Mail;

namespace Coinpybara.Account
{
    /// <summary>
    /// Tài khoản người chơi (HANDOFF Cài đặt mục 7 + HANDOFF Đăng nhập mục 3.2). Bản duy nhất:
    /// <see cref="FirebaseAccountService"/> (Firebase Authentication + máy chủ Coinpybara). Bản giả trên máy
    /// (LocalAccountService + FakeAuthConfig) đã bỏ 02/12/2026.
    /// Mọi lệnh gửi máy chủ đều bất đồng bộ: kết quả trả qua callback, có thể trễ.
    /// </summary>
    public interface IAccountService
    {
        string DisplayName { get; }
        /// <summary>Dạng 1234-5678.</summary>
        string PlayerId { get; }
        /// <summary>Mã tài khoản đăng nhập (Firebase uid) — máy chủ nhận diện người chơi bằng mã này. null = chưa đăng nhập.</summary>
        string AuthUid { get; }

        /// <summary>Đang có phiên đăng nhập.</summary>
        bool HasSession { get; }
        /// <summary>Tài khoản khách: chưa liên kết cách đăng nhập nào.</summary>
        bool IsGuest { get; }
        /// <summary>Đã có tài khoản nhưng chưa đặt tên (lần đầu).</summary>
        bool NeedsProfile { get; }
        /// <summary>
        /// Tên gợi ý cho màn Đặt tên: tên tài khoản Google / Facebook đang gắn; null = không có. Mở lại game giữa màn Đặt tên vẫn
        /// điền sẵn (rà lỗi 02/12 K7 — trước đây chỉ lần đăng nhập đầu mới có).
        /// </summary>
        string SuggestedName { get; }
        /// <summary>Các cách đăng nhập đã gắn. Rỗng = khách.</summary>
        IReadOnlyList<LinkedLogin> Links { get; }
        bool IsLinked { get; }

        /// <summary>Tên đổi xong (màn hình chính cập nhật khung người chơi).</summary>
        event Action NameChanged;

        /// <summary>
        /// Vé đăng nhập (Firebase ID token) gửi máy chủ Coinpybara. null = chưa đăng nhập / không lấy được (mất mạng…).
        /// Vé tự làm mới khi sắp hết hạn.
        /// </summary>
        void GetIdToken(Action<string> done);
        /// <summary>Liên kết thêm xong (Cài đặt, chấm đỏ, nhắc liên kết).</summary>
        event Action LinksChanged;

        /// <summary>Hỏi máy chủ tên đã có người dùng chưa. Trả lời qua <paramref name="done"/>(taken), có thể trễ.</summary>
        void CheckName(string name, Action<bool> done);
        /// <summary>
        /// Đổi tên (tên đã qua kiểm tra). Chỉ khi máy chủ lưu xong mới ghi tên, báo <see cref="NameChanged"/> (DisplayName lúc đó
        /// đã là tên mới) rồi trả Ok. Lỗi (Offline, SessionExpired, Failed…) thì không đổi gì.
        /// </summary>
        void Rename(string name, Action<AuthResult> done);
        /// <summary>
        /// Xoá vĩnh viễn tài khoản và dữ liệu chơi của nó (khách: cũng là Đăng xuất). Ok thì người gọi tự về scene Loading.
        /// Bản thật: máy chủ Coinpybara xoá hộ (Đợt 4); lỗi thì không xoá gì trên máy — Offline = mất mạng, còn lại Failed (đã log).
        /// </summary>
        void DeleteAccount(Action<AuthResult> done);

        /// <summary>
        /// Có phiên: Ok (needsProfile nếu chưa đặt tên), hoặc EmailUnverified (tài khoản Email chưa bấm link xác minh,
        /// result.email = địa chỉ). Không có: NoSession. Hết hạn: SessionExpired.
        /// </summary>
        void ResumeSession(Action<AuthResult> done);
        /// <summary>
        /// Google / Facebook / Apple / Guest. Ok: needsProfile = chưa xong màn Đặt tên. Guest: máy đang lưu sẵn một khách đã
        /// đặt tên thì vào lại đúng khách đó (needsProfile = false — Đợt 4), không tạo khách mới.
        /// </summary>
        void SignIn(AuthProvider p, Action<AuthResult> done);
        /// <summary>Email chưa xác minh → EmailUnverified (đã gửi lại thư xác minh).</summary>
        void SignInEmail(string email, string password, Action<AuthResult> done);
        /// <summary>Tạo tài khoản + gửi thư có link xác minh. Ok → màn Xác minh.</summary>
        void RegisterEmail(string email, string password, Action<AuthResult> done);
        /// <summary>Hỏi lại máy chủ: người chơi đã bấm link xác minh chưa. Chưa → EmailUnverified.</summary>
        void CheckEmailVerified(Action<AuthResult> done);
        /// <summary>Gửi lại thư xác minh cho tài khoản đang chờ.</summary>
        void ResendVerification(Action<AuthResult> done);
        /// <summary>Gửi thư có link đặt mật khẩu mới. Luôn Ok nếu email đúng dạng (không lộ email có tài khoản hay không).</summary>
        void RequestPasswordReset(string email, Action<AuthResult> done);
        /// <summary>Tên + đã đồng ý Điều khoản / Bảo mật.</summary>
        void CreateProfile(string name, Action<AuthResult> done);
        /// <summary>
        /// Google / Facebook / Apple. AccountTakenByOther = cách đăng nhập đó đã thuộc tài khoản khác — chỉ báo, không chuyển
        /// (Đợt 4, 30/11/2026: bỏ nút CHUYỂN; muốn dùng tài khoản đó thì Đăng xuất rồi đăng nhập bằng nó).
        /// </summary>
        void Link(AuthProvider p, Action<AuthResult> done);
        /// <summary>
        /// Thêm email, bước 1 (lỗi 4.10, user chốt 02/12/2026): gửi thư có link xác minh tới email — tài khoản CHƯA đổi gì, email
        /// chỉ được gắn sau khi xác minh (<see cref="ConfirmLinkEmail"/>). Gọi lại cùng email = gửi lại thư. EmailTaken = email
        /// của tài khoản khác; WrongCredentials = email sai dạng. Email đã xác minh từ trước → gắn luôn, trả Ok + linked.
        /// </summary>
        void LinkEmail(string email, string password, Action<AuthResult> done);
        /// <summary>
        /// Thêm email, bước 2: email đã xác minh → gắn email + mật khẩu vào tài khoản đang chơi. EmailUnverified = chưa bấm link;
        /// CodeExpired = quá 24 giờ (gửi lại thư); EmailTaken = email vừa thành của người khác.
        /// </summary>
        void ConfirmLinkEmail(string email, string password, Action<AuthResult> done);
        /// <summary>Xoá phiên. Người gọi tự về scene Loading.</summary>
        void Logout();
    }

    public enum FeedbackType { Bug, Idea, Other }

    /// <summary>Kết quả gửi góp ý. Ok = máy chủ đã cất; Offline = không nối được máy chủ; TooMany = gửi quá nhiều (1 / 60 giây, 5 / ngày); Failed = lỗi khác (đã log).</summary>
    public enum FeedbackResult { Ok, Offline, TooMany, Failed }

    /// <summary>Gửi báo lỗi / góp ý (HANDOFF Cài đặt mục 7). Bản đang dùng: <see cref="ServerFeedbackService"/> (K20 — gửi lên máy chủ).</summary>
    public interface IFeedbackService
    {
        /// <summary>Kết quả trả qua <paramref name="done"/> trên luồng chính, có thể trễ.</summary>
        void Send(FeedbackType type, string text, bool attachDeviceInfo, Action<FeedbackResult> done);
    }

    /// <summary>Chỗ lấy dịch vụ tài khoản / góp ý / hộp thư.</summary>
    public static class GameServices
    {
        private static readonly LocalMailService LocalMail = new LocalMailService();

        public static IMailService Mail { get; set; } = LocalMail;
        /// <summary>Tài khoản thật qua Firebase Authentication (khách, Email, Google, Facebook).</summary>
        public static IAccountService Account { get; set; } = new FirebaseAccountService(LocalMail);
        public static IFeedbackService Feedback { get; set; } = new ServerFeedbackService();

        // ---------- Chơi online (HANDOFF Chơi online bản 2 mục 3) — máy chủ thật (đợt 2, 29/11/2026; bản giả trên máy đã bỏ) ----------

        private static Online.IRoomService rooms;
        private static Online.IMatchmakingService matchmaking;
        private static Online.IMatchService matches;
        private static Online.IProfileService profiles;

        /// <summary>Phòng chờ (Lập đội). Tạo lúc dùng lần đầu.</summary>
        public static Online.IRoomService Rooms
        {
            get => rooms ?? (rooms = new Net.NetRoomService());
            set => rooms = value;
        }

        public static Online.IMatchmakingService Matchmaking
        {
            get => matchmaking ?? (matchmaking = new Net.NetMatchmakingService());
            set => matchmaking = value;
        }

        /// <summary>Ván online đang chơi / dở dang, mạng.</summary>
        public static Online.IMatchService Matches
        {
            get => matches ?? (matches = new Net.NetMatchService());
            set => matches = value;
        }

        /// <summary>Hồ sơ người khác.</summary>
        public static Online.IProfileService Profiles
        {
            get => profiles ?? (profiles = new Net.NetProfileService());
            set => profiles = value;
        }
    }
}
