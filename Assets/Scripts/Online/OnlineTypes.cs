using System;
using System.Collections.Generic;

namespace Coinpybara.Online
{
    /// <summary>
    /// Một người trong phòng / bàn ghép / ván online (Docs/HANDOFF_Coinpybara_ChoiOnline_v2.md mục 3.1).
    /// Bot giấu kín máy chủ cho vào Ghép nhanh: tên người, không nhãn, <see cref="isBot"/> = false.
    /// <see cref="isBot"/> = true chỉ cho bot chủ phòng thêm ở Phòng chờ (tên kiểu "Bé Ong (máy)").
    /// </summary>
    [Serializable]
    public class OnlinePlayer
    {
        public string id;
        public string name;
        /// <summary>Nhân vật đang diện (ShopIds.*).</summary>
        public string characterId;
        public bool isBot;
        public bool ready;
        /// <summary>
        /// Phòng chờ: người này còn kết nối với phòng không (Đợt 3, 30/11/2026 — máy chủ giữ ghế người rớt mạng tới khi phòng
        /// tự đóng, ghế hiện "Mất kết nối"). Máy chủ bản cũ không gửi trường này → mặc định true.
        /// </summary>
        public bool online = true;

        public OnlinePlayer Copy() => (OnlinePlayer)MemberwiseClone();
    }

    /// <summary>Phòng chờ (Lập đội). Thứ tự <see cref="players"/> = thứ tự ghế: chủ phòng, rồi theo thứ tự vào.</summary>
    public class Room
    {
        /// <summary>6 chữ số, không dấu cách.</summary>
        public string code;
        public string hostId;
        /// <summary>Số ghế đang mở, 2..4.</summary>
        public int seatCount = 2;
        public readonly List<OnlinePlayer> players = new List<OnlinePlayer>();

        public const int MinSeats = 2, MaxSeats = 4;

        public int EmptySeats => Math.Max(0, seatCount - players.Count);
        public OnlinePlayer Host => players.Find(p => p.id == hostId);
        public OnlinePlayer Find(string id) => players.Find(p => p.id == id);

        /// <summary>Mọi người (trừ chủ phòng) đã bấm Sẵn sàng.</summary>
        public bool GuestsReady
        {
            get
            {
                foreach (var p in players)
                    if (p.id != hostId && !p.ready) return false;
                return true;
            }
        }
    }

    /// <summary>Một dòng chat Phòng chờ. Dòng hệ thống (chủ phòng đổi…) không có tên.</summary>
    public class ChatLine
    {
        public string whoId;
        public string who;
        public string text;
        public bool system;
    }

    /// <summary>Phòng chờ đóng vì sao. Thứ tự / tên khớp Server/worker/src/game/types.ts, trừ giá trị ghi "chỉ máy khách".</summary>
    public enum RoomClosedReason
    {
        /// <summary>Quá 10 phút chưa xuất phát.</summary>
        Timeout,
        /// <summary>Chủ phòng mời mình ra.</summary>
        Kicked,
        /// <summary>Máy chủ vừa cập nhật (deploy): mọi phòng bị đóng (user chốt 30/11/2026, Đợt 3).</summary>
        Update,
        /// <summary>
        /// CHỈ MÁY KHÁCH (máy chủ không gửi): rớt mạng rồi nối lại vào phòng thì bị từ chối (phòng không còn / hết ghế / đã vào
        /// trận) — NetRoomService tự đóng phòng (Đợt 3).
        /// </summary>
        Lost,
    }

    /// <summary>
    /// Kết quả nhập mã phòng (HANDOFF mục 5.3). Ok … Kicked khớp Server/worker/src/game/types.ts; các giá trị sau là CHỈ MÁY
    /// KHÁCH (máy chủ không bao giờ gửi, nên máy chủ và app cũ không bị ảnh hưởng — Đợt 3, 30/11/2026).
    /// </summary>
    public enum JoinResult
    {
        Ok, NotFound, Full, Started, Kicked,
        /// <summary>Chỉ máy khách: không nối được máy chủ (mất mạng…) lúc thử mã.</summary>
        NoConnection,
        /// <summary>Chỉ máy khách: mã vừa nhập là mã phòng mình đang ở.</summary>
        SameRoom,
    }

    /// <summary>Vì sao màn ghép bàn đóng mà mình không bấm HUỶ GHÉP (IMatchmakingService.Cancelled).</summary>
    public enum MatchCancelKind
    {
        /// <summary>Vé không còn trên máy chủ và mình không có ván nào (Đợt 1, 30/11/2026).</summary>
        TicketGone,
        /// <summary>Người cùng phòng bấm HUỶ GHÉP (tin 'cancelled' kèm by = uid người đó; máy chủ cũ không gửi by).</summary>
        Mate,
        /// <summary>
        /// Người cùng phòng (by) mất kết nối quá 10 phút lúc đang tìm, máy chủ huỷ vé nhóm (tin 'cancelled' reason 'offline' —
        /// lỗi soát #6, 30/11/2026: trước đây báo nhầm "… đã huỷ ghép bàn").
        /// </summary>
        MateOffline,
        /// <summary>Máy chủ vừa cập nhật (tin 'cancelled' reason 'update'): phòng cũng đã đóng, về màn hình chính.</summary>
        ServerUpdate,
    }

    /// <summary>Vé vào hàng chờ ghép bàn: cỡ bàn + nhóm đi cùng (Ghép nhanh: chỉ mình; từ phòng: cả phòng, gồm bot).</summary>
    public class MatchTicket
    {
        /// <summary>Vé ghép bàn của máy chủ (nhóm từ Phòng chờ: tin goMatchmaking).</summary>
        public string ticketId;
        public int tableSize;
        public bool fromRoom;
        /// <summary>Mình đứng đầu.</summary>
        public readonly List<OnlinePlayer> group = new List<OnlinePlayer>();
    }

    /// <summary>Ghế ở màn ghép bàn. <see cref="seats"/>[i] = null là ghế còn trống.</summary>
    public class MatchSeats
    {
        public int tableSize;
        public readonly List<OnlinePlayer> seats = new List<OnlinePlayer>();

        public int Filled
        {
            get
            {
                int n = 0;
                foreach (var s in seats) if (s != null) n++;
                return n;
            }
        }

        public int Ready
        {
            get
            {
                int n = 0;
                foreach (var s in seats) if (s != null && s.ready) n++;
                return n;
            }
        }
    }

    /// <summary>Hết 15 giây xác nhận mà có người chưa bấm Sẵn sàng.</summary>
    public enum ExpelReason
    {
        /// <summary>Mình chưa bấm → về màn hình chính, bị khoá ghép trận.</summary>
        SelfNotReady,
        /// <summary>Người cùng phòng chưa bấm → cả phòng về màn hình chính, mình không bị khoá.</summary>
        MateNotReady,
    }

    /// <summary>Đang bị khoá ghép trận tới <see cref="until"/>, mức <see cref="level"/> (1 = 5 phút … 4 = 30 phút).</summary>
    public class MatchBan
    {
        public DateTime until;
        /// <summary>Hạn khoá theo giờ máy chủ (ms từ epoch). 0 = không có (máy chủ không gửi hạn).</summary>
        public long untilMs;
        public int level;
        /// <summary>
        /// Còn bao lâu — so với giờ MÁY CHỦ (rà lỗi 02/12 #48: trước đây so với giờ điện thoại, máy chỉnh giờ tay bị chặn lâu hơn
        /// hoặc TÌM VÁN chớp tắt). Chưa có giờ máy chủ thì đành dùng giờ máy.
        /// </summary>
        public TimeSpan Left => untilMs > 0 && Coinpybara.Shop.ShopClock.TryNowMs(out long now)
            ? TimeSpan.FromMilliseconds(untilMs - now)
            : until - DateTime.Now;
    }

    /// <summary>Ván online. <see cref="players"/>[0] là mình, rồi tới những người còn lại theo thứ tự ghế.</summary>
    [Serializable]
    public class MatchInfo
    {
        public string matchId;
        /// <summary>Người trong ván, MÌNH ĐỨNG ĐẦU rồi theo vòng bàn (người thứ i ngồi ghế MatchLayout.Seats(n)[i]).</summary>
        public List<OnlinePlayer> players = new List<OnlinePlayer>();
        /// <summary>Ghế của mình bên máy chủ (để đổi số ghế, xem Net.SeatMap). Ván một người (SoloMatch) hoặc chưa có máy chủ: 0.</summary>
        public int serverYou;
    }

    /// <summary>Một người ở màn Vào lại (HANDOFF mục 5.8): bảo vật, xu, hạng (khi ván đã xong).</summary>
    public class ResumeSeat
    {
        public OnlinePlayer player;
        public int relics;
        public int coins;
        public int rank;
    }

    /// <summary>Kết quả kiểm tra ván dở dang lúc mở game.</summary>
    public class ResumeInfo
    {
        public MatchInfo match;
        /// <summary>true = ván đã kết thúc trước khi kịp vào lại (máy đã chơi thay tới hết ván).</summary>
        public bool ended;
        /// <summary>
        /// true = máy chủ không còn ván này (/resume trả 404 — máy chủ vừa cập nhật nên ván dở bị xoá, không ghi nhận: Đợt 3,
        /// 30/11/2026). Khi đó <see cref="match"/> = null, <see cref="seats"/> rỗng.
        /// </summary>
        public bool gone;
        public readonly List<ResumeSeat> seats = new List<ResumeSeat>();
    }

    /// <summary>Thông tin ở pop-up Hồ sơ người chơi (HANDOFF mục 5.6).</summary>
    public class PlayerCard
    {
        public bool self;
        /// <summary>Máy chủ chưa có số liệu người này: ô số liệu, hạng, phong độ, thành tựu để trống.</summary>
        public bool unknown;
        public string name;
        /// <summary>Chữ trong viên ID, chưa có tiền tố "ID ".</summary>
        public string idText;
        public string characterId;
        public string diceId;
        public string backId;
        public int played, wins, relics, auctions, streak;
        /// <summary>Hạng 5 ván gần đây, ván cũ trước.</summary>
        public readonly List<int> recent = new List<int>();
        /// <summary>Số thành tựu đã xong / tổng theo 3 khu: Sưu Tầm, Dấu Chân, Vinh Quang.</summary>
        public readonly int[] areaDone = new int[3];
        public readonly int[] areaTotal = { 9, 9, 9 };

        // Chỗ giữ cho Xếp hạng (chưa có chế độ này). rankName trống = chưa xếp hạng — Hồ sơ ghi "Chưa xếp hạng", ẩn thanh
        // tiến độ (user chốt 30/11/2026; trước để giá trị giả "Vàng II" nên ai cũng thấy Vàng II).
        public string rankName;
        public string rankNext;
        public int rankPoints, rankMax;

        public int WinRate => played > 0 ? (int)Math.Round(wins * 100.0 / played) : 0;
    }
}
