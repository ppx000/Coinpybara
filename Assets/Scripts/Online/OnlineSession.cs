namespace Coinpybara.Online
{
    /// <summary>
    /// Trạng thái chuyển cảnh của luồng online (static để sống qua SceneManager.LoadScene) — HANDOFF mục 3.3:
    /// màn hình chính / Phòng chờ → Loading → Gameplay, và Gameplay / Loading → màn hình chính kèm thông báo.
    /// </summary>
    public static class OnlineSession
    {
        /// <summary>Ván online chờ mở ở scene Gameplay (đặt trước khi nạp Loading). GameManager lấy ra bằng <see cref="TakePendingMatch"/>.</summary>
        public static MatchInfo PendingMatch;

        /// <summary>Thông báo nhỏ tự mờ hiện khi vào màn hình chính (vd. "Bạn cùng phòng đã từ chối vào ván.").</summary>
        public static string MenuNotice;

        /// <summary>
        /// Vào màn hình chính thì báo phòng đã đóng vì lý do này (Phòng chờ mở thẳng trong Editor, không chồng): hộp "Phòng đã
        /// đóng" với câu theo lý do, hoặc thông báo nhỏ khi bị mời ra. null = không có.
        /// </summary>
        public static RoomClosedReason? MenuRoomClosed;

        /// <summary>
        /// Thông báo nhỏ hiện khi Phòng chờ vừa mở (Đợt 3, 30/11/2026): người cùng phòng huỷ ghép bàn → "&lt;tên&gt; đã huỷ ghép
        /// bàn.". Phòng chờ lấy ra bằng <see cref="TakeLobbyNotice"/>.
        /// </summary>
        public static string LobbyNotice;

        /// <summary>Vào màn hình chính thì mở ngay màn ghép bàn với vé này (Phòng chờ mở thẳng trong Editor, không chồng).</summary>
        public static MatchTicket MenuMatchmaking;

        /// <summary>
        /// Vào màn hình chính thì hiện hộp "Ván đã kết thúc" (user chốt 30/11/2026): ván online đã có kết quả lúc máy vào bàn
        /// theo ảnh chụp (dựng lại bàn / vào lại ván), hoặc lúc mở lại game (Loading). Không hiện kết quả, không hiện hạng.
        /// </summary>
        public static bool MenuMatchEnded;

        public static MatchInfo TakePendingMatch()
        {
            var m = PendingMatch;
            PendingMatch = null;
            return m;
        }

        public static string TakeMenuNotice()
        {
            var s = MenuNotice;
            MenuNotice = null;
            return s;
        }

        public static string TakeLobbyNotice()
        {
            var s = LobbyNotice;
            LobbyNotice = null;
            return s;
        }

        public static bool TakeMenuMatchEnded()
        {
            bool v = MenuMatchEnded;
            MenuMatchEnded = false;
            return v;
        }
    }
}
