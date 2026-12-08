using System;

namespace Coinpybara.Online
{
    /// <summary>
    /// Phòng chờ của Lập đội (HANDOFF Chơi online bản 2 mục 3.1, 5.4). Bản đang dùng: <see cref="Coinpybara.Net.NetRoomService"/>
    /// (máy chủ thật, gắn trong <see cref="Account.GameServices"/>).
    /// </summary>
    public interface IRoomService
    {
        /// <summary>Null khi không ở phòng nào.</summary>
        Room Current { get; }
        /// <summary>Mình là chủ phòng hiện tại.</summary>
        bool IsHost { get; }

        /// <summary>Phòng mới 2 ghế, mình là chủ. Không mở được (mất mạng, máy chủ lỗi) thì <paramref name="done"/>(null).</summary>
        void Create(Action<Room> done);
        /// <summary>
        /// Vào phòng bằng mã 6 số. Thử trên một kết nối riêng, phòng đang ở giữ nguyên trong lúc thử (Đợt 3, 30/11/2026). Ok thì
        /// mới rời phòng đang ở (mình là chủ thì vương miện chuyển) và sang phòng mới. Không được (sai mã, hết ghế, mất mạng —
        /// <see cref="JoinResult.NoConnection"/>, trùng mã phòng đang ở — <see cref="JoinResult.SameRoom"/>) thì vẫn ở phòng cũ,
        /// mọi nút vẫn chạy. Phòng cũ đóng / vào trận / sang ghép bàn / bấm RỜI PHÒNG giữa lúc thử thì bỏ lượt thử, không gọi
        /// <paramref name="done"/>.
        /// </summary>
        void JoinByCode(string code, Action<JoinResult> done);
        void Leave();

        /// <summary>2..4, chỉ chủ phòng; không bớt được ghế đang có người.</summary>
        void SetSeatCount(int count);
        void AddBot();
        void RemoveBot(string botId);
        /// <summary>Chủ phòng mời ra; người đó vào danh sách cấm của phòng.</summary>
        void Kick(string playerId);
        /// <summary>Người vào phòng (không phải chủ) bấm Sẵn sàng / Huỷ sẵn sàng.</summary>
        void SetReady(bool ready);
        void SendChat(string text);

        /// <summary>Chủ phòng bấm BẮT ĐẦU: còn ghế trống → <see cref="GoToMatchmaking"/>, đủ ghế → <see cref="GoToMatch"/>.</summary>
        void Start();
        /// <summary>Huỷ ghép bàn (đi từ phòng): cả phòng về lại Phòng chờ.</summary>
        void BackFromMatchmaking();

        /// <summary>Ghế, người, sẵn sàng, chủ phòng đổi.</summary>
        event Action<Room> Changed;
        /// <summary>Gồm dòng hệ thống (chủ phòng đổi…).</summary>
        event Action<ChatLine> Chat;
        /// <summary>
        /// Phòng đóng (<see cref="Current"/> đã là null): hết giờ, bị mời ra, máy chủ cập nhật, hoặc rớt mạng rồi vào lại không
        /// được (<see cref="RoomClosedReason.Lost"/>).
        /// </summary>
        event Action<RoomClosedReason> Closed;
        event Action<MatchTicket> GoToMatchmaking;
        event Action<MatchInfo> GoToMatch;
        /// <summary>
        /// Câu báo nhỏ cho Phòng chờ khi máy chủ từ chối một lệnh (vd BẮT ĐẦU khi có người đang bị khoá ghép — rà lỗi 02/12
        /// #18; trước đây chỉ ghi log, nút bấm mãi không đi đâu).
        /// </summary>
        event Action<string> Notice;
    }

    /// <summary>
    /// Hàng chờ ghép bàn (HANDOFF mục 3.1, 5.2) + khoá ghép trận. Mức khoá (5/10/20/30 phút, reset sau 6 tiếng) là việc
    /// của máy chủ. Bản đang dùng: <see cref="Coinpybara.Net.NetMatchmakingService"/>.
    /// </summary>
    public interface IMatchmakingService
    {
        /// <summary>Null hoặc đang bị khoá tới lúc nào — chỉ khoá của tài khoản đang đăng nhập (Đợt 4).</summary>
        MatchBan Ban { get; }
        /// <summary>
        /// Hỏi lại máy chủ khoá ghép trận của tài khoản đang đăng nhập. OnlineMenu gọi mỗi lần vào màn hình chính, nên đăng nhập
        /// / đổi tài khoản không mang khoá của tài khoản trước sang (Đợt 4, 30/11/2026).
        /// </summary>
        void RefreshBan();
        /// <summary>Đang tìm người hoặc đang đếm ngược xác nhận.</summary>
        bool Active { get; }
        MatchTicket Ticket { get; }
        MatchSeats Seats { get; }
        /// <summary>Đang đếm ngược 15 giây xác nhận.</summary>
        bool Confirming { get; }
        /// <summary>Lần ghép thứ mấy (≥ 2 = đang ghép lại vì người lạ chưa sẵn sàng).</summary>
        int Round { get; }
        /// <summary>
        /// Đã chờ bao nhiêu giây (giai đoạn tìm), tính từ lúc mở màn ghép trên máy này — đếm liền cả khi nối lại và ghép lại
        /// (user chốt 05/12/2026); 0 lúc đang xác nhận.
        /// </summary>
        float SearchSeconds { get; }
        /// <summary>Còn bao nhiêu giây để bấm Sẵn sàng.</summary>
        float ConfirmSecondsLeft { get; }
        bool MeReady { get; }
        /// <summary>
        /// Đang nối lại máy chủ (mất kết nối lúc đang tìm hoặc lúc đếm 15 giây — Đợt 1 + Đợt 3, 30/11/2026): giữ màn ghép, vé
        /// vẫn nằm trên máy chủ, chờ máy chủ quyết. Đổi trạng thái thì bắn <see cref="SeatsChanged"/> để màn ghép vẽ lại.
        /// </summary>
        bool Reconnecting { get; }
        /// <summary>
        /// Nút HUỶ GHÉP có tác dụng: đang tìm, và nếu đang nối lại thì máy chủ chưa có vé của mình (lệnh huỷ gửi lúc mất kết
        /// nối không tới máy chủ, vé vẫn tìm tiếp và có thể bị khoá ghép vì không xác nhận).
        /// </summary>
        bool CanCancel { get; }

        /// <summary>Ghép nhanh.</summary>
        void Queue(int tableSize, Action<MatchTicket> started);
        /// <summary>Từ Phòng chờ (nhóm người cùng phòng).</summary>
        void Resume(MatchTicket ticket);
        /// <summary>Huỷ chủ động — không tính vi phạm.</summary>
        void Cancel();
        /// <summary>
        /// Bị đẩy khỏi màn ghép bàn ngoài ý muốn (đăng nhập ở máy khác, bị khoá tài khoản…): rời hàng chờ VÀ tính một lần
        /// từ chối ghép trận, lúc nào cũng vậy (user chốt 27/11/2026).
        /// </summary>
        void Abandon();
        void SetReady();

        /// <summary>Ghế có người / còn trống, ai đã sẵn sàng.</summary>
        event Action<MatchSeats> SeatsChanged;
        /// <summary>Đủ người, hạn (giây).</summary>
        event Action<float> ConfirmStarted;
        /// <summary>Mình đã sẵn sàng nhưng người lạ chưa → ghép lại.</summary>
        event Action Requeued;
        event Action<ExpelReason> Expelled;
        /// <summary>Cả bàn sẵn sàng.</summary>
        event Action<MatchInfo> MatchReady;
        /// <summary>
        /// Màn ghép đóng mà mình không bấm HUỶ GHÉP — (lý do, uid người huỷ nếu có):
        ///   • <see cref="MatchCancelKind.TicketGone"/>: vé không còn trên máy chủ, mình không có ván (Đợt 1, 30/11/2026);
        ///   • <see cref="MatchCancelKind.Mate"/>: người cùng phòng bấm HUỶ GHÉP (tin 'cancelled' kèm by) — về Phòng chờ;
        ///   • <see cref="MatchCancelKind.ServerUpdate"/>: máy chủ vừa cập nhật (tin 'cancelled' reason 'update') — về màn hình
        ///     chính, phòng cũng đã đóng (Đợt 3).
        /// </summary>
        event Action<MatchCancelKind, string> Cancelled;
    }

    /// <summary>
    /// Ván online đang chơi / dở dang (HANDOFF mục 5.7, 5.8): vào trận, rời hẳn, kết thúc, mạng của mình và người khác.
    /// Bản đang dùng: <see cref="Coinpybara.Net.NetMatchService"/>.
    /// </summary>
    public interface IMatchService
    {
        /// <summary>Ván online đang chơi trong scene Gameplay; null = ván offline / không có ván.</summary>
        MatchInfo Current { get; }
        /// <summary>Có ván dở dang (rớt mạng / tắt game giữa ván, không phải bấm Rời ván).</summary>
        bool HasUnfinished { get; }
        /// <summary>Hỏi máy chủ ván dở dang còn chạy hay đã xong. Hạng theo đúng kết quả ván (máy chơi thay người vắng / đã rời).</summary>
        void CheckUnfinished(Action<ResumeInfo> done);

        /// <summary>
        /// Máy này đã load xong scene ván đấu (thanh Loading dừng ở 80% chờ). <paramref name="allLoaded"/> chạy khi mọi người
        /// thật trong ván đã load xong — hoặc máy chủ chờ quá 60 s thì vào luôn, kệ người chưa xong (tin 'loaded' / 'draw'
        /// trong Server/worker/src/game/protocol.ts).
        /// </summary>
        void ReportLoaded(MatchInfo match, Action allLoaded);

        void Enter(MatchInfo match);
        /// <summary>
        /// Bấm Rời ván: rời hẳn, không vào lại được, máy chơi thay tới hết ván (hạng vẫn theo kết quả thật — 30/11/2026). <paramref name="done"/> chạy khi máy chủ đã xác nhận
        /// (mất mạng thì chờ tới khi nối lại được — user chốt 30/11/2026), hoặc ngay nếu ván đã xong / không còn.
        /// </summary>
        void Leave(Action done);
        /// <summary>Ván kết thúc bình thường.</summary>
        void Finish();

        bool Connected { get; }
        /// <summary>Phiên ván đang mất kết nối (kể cả chưa nối được lần nào). Bên đăng ký ConnectionChanged muộn đọc ngay.</summary>
        bool Lost { get; }
        int PingMs { get; }
        event Action<bool> ConnectionChanged;
        event Action<int> PingChanged;
        /// <summary>Tên người khác + còn kết nối hay không.</summary>
        event Action<string, bool> PlayerConnectionChanged;
    }

    /// <summary>Hồ sơ người khác (HANDOFF mục 5.6) — lấy từ máy chủ. Hồ sơ của mình đọc thẳng dữ liệu trên máy (<see cref="SelfCard"/>).</summary>
    public interface IProfileService
    {
        void Get(OnlinePlayer player, Action<PlayerCard> done);
    }
}
