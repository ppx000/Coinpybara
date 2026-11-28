using System;

namespace Coinpybara.Online
{
    /// <summary>
    /// Phòng chờ của Lập đội (HANDOFF Chơi online bản 2 mục 3.1, 5.4). Bản đang dùng: <see cref="LocalRoomService"/>
    /// (giả lập hoàn toàn trên máy). Có máy chủ thì thay bản thật trong <see cref="Account.GameServices"/>.
    /// </summary>
    public interface IRoomService
    {
        /// <summary>Null khi không ở phòng nào.</summary>
        Room Current { get; }
        /// <summary>Mình là chủ phòng hiện tại.</summary>
        bool IsHost { get; }

        /// <summary>Phòng mới 2 ghế, mình là chủ.</summary>
        void Create(Action<Room> done);
        /// <summary>Vào phòng bằng mã 6 số. Ok thì rời phòng đang ở (mình là chủ thì vương miện chuyển) và sang phòng mới.</summary>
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

        /// <summary>Chủ phòng bấm XUẤT PHÁT: còn ghế trống → <see cref="GoToMatchmaking"/>, đủ ghế → <see cref="GoToMatch"/>.</summary>
        void Start();
        /// <summary>Huỷ ghép bàn (đi từ phòng): cả phòng về lại Phòng chờ.</summary>
        void BackFromMatchmaking();

        /// <summary>Ghế, người, sẵn sàng, chủ phòng đổi.</summary>
        event Action<Room> Changed;
        /// <summary>Gồm dòng hệ thống (chủ phòng đổi…).</summary>
        event Action<ChatLine> Chat;
        event Action<RoomClosedReason> Closed;
        event Action<MatchTicket> GoToMatchmaking;
        event Action<MatchInfo> GoToMatch;
    }

    /// <summary>
    /// Hàng chờ ghép bàn (HANDOFF mục 3.1, 5.2) + khoá ghép trận. Mức khoá (5/10/20/30 phút, reset sau 6 tiếng) là việc
    /// của máy chủ; bản giả <see cref="LocalMatchmakingService"/> tự tính bằng <see cref="MatchBanRules"/>.
    /// </summary>
    public interface IMatchmakingService
    {
        /// <summary>Null hoặc đang bị khoá tới lúc nào.</summary>
        MatchBan Ban { get; }
        /// <summary>Đang tìm người hoặc đang đếm ngược xác nhận.</summary>
        bool Active { get; }
        MatchTicket Ticket { get; }
        MatchSeats Seats { get; }
        /// <summary>Đang đếm ngược 15 giây xác nhận.</summary>
        bool Confirming { get; }
        /// <summary>Lần ghép thứ mấy (≥ 2 = đang ghép lại vì người lạ chưa sẵn sàng).</summary>
        int Round { get; }
        /// <summary>Đã chờ bao nhiêu giây (giai đoạn tìm).</summary>
        float SearchSeconds { get; }
        /// <summary>Còn bao nhiêu giây để bấm Sẵn sàng.</summary>
        float ConfirmSecondsLeft { get; }
        bool MeReady { get; }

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
    }

    /// <summary>
    /// Ván online đang chơi / dở dang (HANDOFF mục 5.7, 5.8): vào trận, rời hẳn, kết thúc, mạng của mình và người khác.
    /// Bản đang dùng: <see cref="LocalMatchService"/>.
    /// </summary>
    public interface IMatchService
    {
        /// <summary>Ván online đang chơi trong scene Gameplay; null = ván offline / không có ván.</summary>
        MatchInfo Current { get; }
        /// <summary>Có ván dở dang (rớt mạng / tắt game giữa ván, không phải bấm Rời ván).</summary>
        bool HasUnfinished { get; }
        /// <summary>Hỏi máy chủ ván dở dang còn chạy hay đã xong. Ván đã xong thì mình bị tính về chót.</summary>
        void CheckUnfinished(Action<ResumeInfo> done);

        /// <summary>
        /// Máy này đã load xong scene ván đấu (thanh Loading dừng ở 80% chờ). <paramref name="allLoaded"/> chạy khi mọi người
        /// thật trong ván đã load xong — hoặc máy chủ chờ quá 60 s thì vào luôn, kệ người chưa xong (tin 'loaded' / 'draw'
        /// trong Server/worker/src/game/protocol.ts).
        /// </summary>
        void ReportLoaded(MatchInfo match, Action allLoaded);

        void Enter(MatchInfo match);
        /// <summary>Bấm Rời ván: rời hẳn, không vào lại được, bị tính về chót.</summary>
        void Leave();
        /// <summary>Ván kết thúc bình thường.</summary>
        void Finish();

        bool Connected { get; }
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
