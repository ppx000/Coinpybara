using UnityEngine;
using UnityEngine.SceneManagement;
using Coinpybara.Account;
using Coinpybara.Lobby;
using Coinpybara.Menu;
using Coinpybara.UI;

namespace Coinpybara.Online
{
    /// <summary>Màn hình chính làm những việc mà luồng online cần (MainMenuController).</summary>
    public interface IOnlineMenuHost
    {
        /// <summary>Chơi với máy <paramref name="players"/> người (offline).</summary>
        void PlayBots(int players);
        /// <summary>Mở scene Phòng chờ chồng lên màn hình chính.</summary>
        void OpenLobby();
    }

    /// <summary>
    /// Luồng online ở màn hình chính (HANDOFF Chơi online bản 2 mục 3.3): pop-up CHẾ ĐỘ, overlay GHÉP BÀN, thông báo nhỏ tự mờ,
    /// hộp "Phòng đã đóng". Prefab Resources/Online/OnlineMenu (Canvas riêng), dựng bằng Coinpybara ▸ Dựng giao diện online;
    /// MainMenuController tạo một bản lúc vào màn hình chính.
    ///   • TÌM VÁN / thẻ Lập đội khi đang bị khoá → thông báo nhỏ, ở lại pop-up. Chơi với máy luôn chơi được.
    ///   • MỞ PHÒNG (Đợt 3, 30/11/2026): trong lúc chờ nút thành "ĐANG MỞ…" xám, không bấm được. Không mở được → ở lại pop-up,
    ///     thông báo nhỏ <see cref="RoomFailedText"/>, không mở Phòng chờ. Đã rời pop-up (đóng / TÌM VÁN / CHƠI NGAY) trước
    ///     khi xong → tự rời phòng vừa tạo.
    ///   • Hết giờ xác nhận mà mình chưa bấm → về thẳng màn hình chính, không hiện gì. Người cùng phòng chưa bấm → cả phòng về,
    ///     thông báo "Bạn cùng phòng từ chối ghép trận.".
    ///   • HUỶ GHÉP / vé không còn: Ghép nhanh → màn hình chính; từ phòng → về lại Phòng chờ.
    ///   • Người cùng phòng bấm HUỶ GHÉP (Đợt 3) → về lại Phòng chờ, ở đó thông báo nhỏ "&lt;tên&gt; đã huỷ ghép bàn."; người đó
    ///     mất kết nối quá 10 phút lúc đang tìm (lỗi soát #6) → "&lt;tên&gt; mất kết nối quá lâu nên ghép bàn đã huỷ.".
    ///   • Máy chủ vừa cập nhật (Đợt 3) → màn hình chính, thông báo "Máy chủ vừa cập nhật, hãy tìm lại." (phòng cũng đã đóng).
    ///   • Định về Phòng chờ mà phòng đã đóng trong lúc ghép (rớt mạng rồi vào lại không được…) → hộp "Phòng đã đóng".
    ///   • Vào trận → màn Loading đã có → Gameplay.
    /// "Về màn hình chính" luôn là màn hình chính (không phải pop-up CHẾ ĐỘ).
    /// </summary>
    public class OnlineMenu : MonoBehaviour
    {
        public const string ResourcePath = "Online/OnlineMenu";
        public const string BanText = "Bạn tạm thời bị khóa ghép trận do từ chối ghép trận";
        public const string MateDeclinedText = "Bạn cùng phòng từ chối ghép trận.";
        public const string KickedText = "Bạn đã bị mời ra khỏi phòng này.";
        public const string RoomFailedText = "Không mở được phòng. Kiểm tra mạng rồi thử lại.";
        public const string MateCancelledText = "Bạn cùng phòng đã huỷ ghép bàn.";
        /// <summary>Người cùng phòng mất kết nối quá 10 phút lúc đang tìm, máy chủ huỷ vé (lỗi soát #6) — không rõ tên.</summary>
        public const string MateOfflineText = "Bạn cùng phòng mất kết nối quá lâu nên ghép bàn đã huỷ.";
        public const string ServerUpdateText = "Máy chủ vừa cập nhật, hãy tìm lại.";
        /// <summary>Câu trong hộp "Phòng đã đóng" khi máy chủ vừa cập nhật (tin 'closed' reason 'Update').</summary>
        public const string RoomUpdateText = "Máy chủ vừa cập nhật, phòng đã đóng.";
        /// <summary>Câu trong hộp "Phòng đã đóng" khi rớt mạng rồi vào lại phòng không được (RoomClosedReason.Lost).</summary>
        public const string RoomLostText = "Mất kết nối nên không vào lại được phòng.";

        public ModeSelectPopup modeSelect;
        public MatchmakingOverlay matchmaking;
        public FadeToast toast;
        public NavyDialog roomClosed;
        [Tooltip("Scene Loading — vao tran di qua man Loading da co")]
        public string loadingScene = "Loading";

        private IOnlineMenuHost host;
        /// <summary>Đang chờ máy chủ mở phòng (MỞ PHÒNG) — bấm thêm thì bỏ qua.</summary>
        private bool creatingRoom;
        /// <summary>Câu builder đặt trong hộp "Phòng đã đóng" (hết 10 phút).</summary>
        private string roomClosedBody;
        /// <summary>Phòng vừa đóng lúc Phòng chờ không mở (đang ở màn ghép bàn) — để báo đúng lý do khi định về Phòng chờ.</summary>
        private RoomClosedReason? roomGone;

        public static OnlineMenu Create(IOnlineMenuHost host)
        {
            var prefab = Resources.Load<OnlineMenu>(ResourcePath);
            if (prefab == null)
            {
                Debug.LogError($"[OnlineMenu] Thiếu Resources/{ResourcePath}.prefab — chạy Coinpybara ▸ Dựng giao diện online.");
                return null;
            }
            var menu = Instantiate(prefab);
            menu.name = prefab.name;
            menu.host = host;
            return menu;
        }

        private void Awake()
        {
            modeSelect.root.SetActive(false);
            matchmaking.root.SetActive(false);
            toast.gameObject.SetActive(false);
            roomClosedBody = roomClosed.body != null ? roomClosed.body.text : null;
            roomClosed.Hide();
            modeSelect.FindRequested += Find;
            modeSelect.RoomRequested += CreateRoom;
            modeSelect.PlayBotsRequested += n => host?.PlayBots(n);
            matchmaking.Finished += OnMatchmakingDone;
            GameServices.Rooms.Closed += OnRoomClosed;
        }

        private void OnDestroy()
        {
            GameServices.Rooms.Closed -= OnRoomClosed;
        }

        private void Start()
        {
            // Khoá ghép trận của tài khoản đang đăng nhập (Đợt 4): vào màn hình chính sau đăng nhập / đổi tài khoản thì hỏi lại,
            // không mang khoá của tài khoản trước.
            GameServices.Matchmaking.RefreshBan();
            // Từ ván / Loading về: thông báo đang chờ.
            string notice = OnlineSession.TakeMenuNotice();
            if (!string.IsNullOrEmpty(notice)) toast.Show(notice);
            if (OnlineSession.MenuRoomClosed is RoomClosedReason closed)
            {
                OnlineSession.MenuRoomClosed = null;
                ShowRoomClosed(closed);
            }
            if (OnlineSession.MenuMatchmaking != null)
            {
                var t = OnlineSession.MenuMatchmaking;
                OnlineSession.MenuMatchmaking = null;
                roomGone = null;
                matchmaking.StartFromRoom(t);
            }
        }

        public void OpenModeSelect() => modeSelect.Open();

        // ============================================================
        //  POP-UP CHẾ ĐỘ
        // ============================================================

        private bool Banned()
        {
            if (GameServices.Matchmaking.Ban == null) return false;
            toast.Show(BanText, () => "Mở lại sau: " + MatchBanRules.FormatLeft(GameServices.Matchmaking.Ban));
            return true;
        }

        private void Find(int tableSize)
        {
            if (Banned()) return;
            modeSelect.Close();
            matchmaking.StartQuick(tableSize);
        }

        /// <summary>MỞ PHÒNG (Đợt 3, 30/11/2026 — xem đầu lớp).</summary>
        private void CreateRoom()
        {
            if (creatingRoom || Banned()) return;
            creatingRoom = true;
            modeSelect.SetRoomBusy(true);
            GameServices.Rooms.Create(room =>
            {
                // Màn hình chính đã đóng trong lúc chờ (CHƠI NGAY, vào ván…): rời phòng vừa tạo.
                if (this == null)
                {
                    if (room != null) GameServices.Rooms.Leave();
                    return;
                }
                creatingRoom = false;
                modeSelect.SetRoomBusy(false);
                // Đã rời pop-up (đóng, TÌM VÁN): không mở Phòng chờ, không báo lỗi lạc chỗ — rời phòng vừa tạo nếu có.
                if (!modeSelect.IsOpen)
                {
                    if (room != null) GameServices.Rooms.Leave();
                    return;
                }
                if (room == null)
                {
                    toast.Show(RoomFailedText);
                    return;
                }
                modeSelect.Close();
                host?.OpenLobby();
            });
        }

        // ============================================================
        //  GHÉP BÀN / PHÒNG CHỜ XONG
        // ============================================================

        private void OnMatchmakingDone(MatchmakingOverlay.Outcome outcome, MatchInfo info, MatchTicket ticket)
        {
            bool fromRoom = ticket != null && ticket.fromRoom;
            switch (outcome)
            {
                case MatchmakingOverlay.Outcome.Cancelled:
                    // Vé không còn mà ván cũ vừa được máy chủ báo đã kết thúc (A5): hộp "Ván đã kết thúc" trước, rồi mới đi tiếp.
                    AfterMatchEndedBox(() => { if (fromRoom) BackToLobby(null); });
                    return;
                case MatchmakingOverlay.Outcome.MateCancelled:
                    if (fromRoom) BackToLobby(MateCancelledNotice(matchmaking.CancelledBy, matchmaking.CancelledOffline, ticket));
                    return;
                case MatchmakingOverlay.Outcome.ServerUpdate:
                    // Phòng cũng đã đóng (tin 'closed' Update) — về màn hình chính, không về Phòng chờ.
                    if (fromRoom) GameServices.Rooms.Leave();
                    roomGone = null;
                    toast.Show(ServerUpdateText);
                    return;
                case MatchmakingOverlay.Outcome.SelfNotReady:
                    if (fromRoom) GameServices.Rooms.Leave();
                    // Bị khoá (không xác nhận kịp, hoặc máy chủ từ chối xếp vé vì đang bị khoá mà máy chưa biết — rà lỗi 02/12 #18):
                    // báo câu khoá kèm thời gian còn lại, không đóng màn ghép lặng lẽ.
                    Banned();
                    return;
                case MatchmakingOverlay.Outcome.MateNotReady:
                    GameServices.Rooms.Leave();
                    toast.Show(MateDeclinedText);
                    return;
                case MatchmakingOverlay.Outcome.Match:
                    if (fromRoom) GameServices.Rooms.Leave();
                    EnterMatch(info);
                    return;
            }
        }

        /// <summary>
        /// Về lại Phòng chờ sau màn ghép (đi từ phòng), kèm thông báo nhỏ <paramref name="notice"/> hiện ở Phòng chờ. Phòng đã
        /// đóng trong lúc ghép (Current = null) thì không mở Phòng chờ rỗng mà hiện hộp "Phòng đã đóng" theo lý do.
        /// </summary>
        private void BackToLobby(string notice)
        {
            var rooms = GameServices.Rooms;
            if (rooms.Current == null)
            {
                var r = roomGone ?? RoomClosedReason.Lost;
                roomGone = null;
                Debug.LogWarning($"[OnlineMenu] Định về Phòng chờ nhưng phòng đã đóng ({r}) — ở lại màn hình chính.");
                ShowRoomClosed(r);
                return;
            }
            rooms.BackFromMatchmaking();
            OnlineSession.LobbyNotice = notice;
            host?.OpenLobby();
        }

        /// <summary>
        /// "&lt;tên&gt; đã huỷ ghép bàn." — tên lấy theo uid trong danh sách người của phòng, rồi trong nhóm của vé (người đó đã rời
        /// phòng — máy chủ gửi reason 'left'); không có uid / không thấy thì câu chung. Người đó mất kết nối quá lâu
        /// (<paramref name="offline"/>, lỗi soát #6) thì "&lt;tên&gt; mất kết nối quá lâu nên ghép bàn đã huỷ."
        /// </summary>
        private static string MateCancelledNotice(string by, bool offline, MatchTicket ticket)
        {
            string general = offline ? MateOfflineText : MateCancelledText;
            if (string.IsNullOrEmpty(by)) return general;
            var p = GameServices.Rooms.Current?.Find(by) ?? ticket?.group.Find(x => x != null && x.id == by);
            if (p == null || string.IsNullOrEmpty(p.name)) return general;
            return offline ? $"{p.name} mất kết nối quá lâu nên ghép bàn đã huỷ." : $"{p.name} đã huỷ ghép bàn.";
        }

        /// <summary>
        /// NetMatchmakingService vừa bật cờ "Ván đã kết thúc" (vé không còn, /resume báo ván cũ đã xong — máy chủ đã gỡ "ván đang
        /// chơi"): hiện hộp ngay ở màn hình chính, bấm ĐÃ HIỂU rồi mới <paramref name="next"/>. Không có cờ thì đi tiếp luôn.
        /// </summary>
        private static void AfterMatchEndedBox(System.Action next)
        {
            if (OnlineSession.TakeMenuMatchEnded())
            {
                var box = NoticeDialog.Instance;
                if (box != null) { box.ShowMatchEnded(next); return; }
            }
            next();
        }

        /// <summary>Phòng đóng (mọi lúc). Phòng chờ đang mở thì nó tự báo qua <see cref="HandleLobbyExit"/>; ở đây chỉ ghi nhớ lý do.</summary>
        private void OnRoomClosed(RoomClosedReason r) => roomGone = r;

        /// <summary>Hộp "Phòng đã đóng" với câu theo lý do; bị mời ra thì thông báo nhỏ.</summary>
        private void ShowRoomClosed(RoomClosedReason r)
        {
            if (r == RoomClosedReason.Kicked)
            {
                toast.Show(KickedText);
                return;
            }
            if (roomClosed.body != null)
                roomClosed.body.text = r == RoomClosedReason.Update ? RoomUpdateText
                                     : r == RoomClosedReason.Lost ? RoomLostText
                                     : roomClosedBody;
            else Debug.LogError("[OnlineMenu] Hộp \"Phòng đã đóng\" không có chữ nội dung — chạy Coinpybara ▸ Dựng giao diện online.");
            roomClosed.Show();
        }

        /// <summary>Phòng chờ vừa đóng (màn hình chính đã hiện lại).</summary>
        public void HandleLobbyExit(LobbyExit exit)
        {
            if (exit == null) return;
            switch (exit.kind)
            {
                case LobbyExitKind.Closed:
                    roomGone = null;
                    ShowRoomClosed(exit.reason);
                    break;
                case LobbyExitKind.Matchmaking:
                    roomGone = null;
                    matchmaking.StartFromRoom(exit.ticket);
                    break;
                case LobbyExitKind.Match:
                    EnterMatch(exit.match);
                    break;
            }
        }

        public void EnterMatch(MatchInfo info)
        {
            if (info == null) return;
            OnlineSession.PendingMatch = info;
            SceneManager.LoadScene(loadingScene);
        }
    }
}
