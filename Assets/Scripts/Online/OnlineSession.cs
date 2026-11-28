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

        /// <summary>Thông báo nhỏ tự mờ hiện khi vào màn hình chính (vd. "Bạn cùng phòng từ chối ghép trận.").</summary>
        public static string MenuNotice;

        /// <summary>Vào màn hình chính thì hiện hộp "Phòng đã đóng".</summary>
        public static bool MenuRoomClosed;

        /// <summary>Vào màn hình chính thì mở ngay màn ghép bàn với vé này (Phòng chờ mở thẳng trong Editor, không chồng).</summary>
        public static MatchTicket MenuMatchmaking;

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
    }
}
