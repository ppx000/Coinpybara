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
    ///   • Hết giờ xác nhận mà mình chưa bấm → về thẳng màn hình chính, không hiện gì. Người cùng phòng chưa bấm → cả phòng về,
    ///     thông báo "Bạn cùng phòng từ chối ghép trận.".
    ///   • HUỶ GHÉP: Ghép nhanh → màn hình chính; từ phòng → về lại Phòng chờ.
    ///   • Vào trận → màn Loading đã có → Gameplay.
    /// "Về màn hình chính" luôn là màn hình chính (không phải pop-up CHẾ ĐỘ).
    /// </summary>
    public class OnlineMenu : MonoBehaviour
    {
        public const string ResourcePath = "Online/OnlineMenu";
        public const string BanText = "Bạn tạm thời bị khóa ghép trận do từ chối ghép trận";
        public const string MateDeclinedText = "Bạn cùng phòng từ chối ghép trận.";
        public const string KickedText = "Bạn đã bị mời ra khỏi phòng này.";

        public ModeSelectPopup modeSelect;
        public MatchmakingOverlay matchmaking;
        public FadeToast toast;
        public NavyDialog roomClosed;
        [Tooltip("Scene Loading — vao tran di qua man Loading da co")]
        public string loadingScene = "Loading";

        private IOnlineMenuHost host;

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
            roomClosed.Hide();
            modeSelect.FindRequested += Find;
            modeSelect.RoomRequested += CreateRoom;
            modeSelect.PlayBotsRequested += n => host?.PlayBots(n);
            matchmaking.Finished += OnMatchmakingDone;
        }

        private void Start()
        {
            // Từ ván / Loading về: thông báo đang chờ.
            string notice = OnlineSession.TakeMenuNotice();
            if (!string.IsNullOrEmpty(notice)) toast.Show(notice);
            if (OnlineSession.MenuRoomClosed)
            {
                OnlineSession.MenuRoomClosed = false;
                roomClosed.Show();
            }
            if (OnlineSession.MenuMatchmaking != null)
            {
                var t = OnlineSession.MenuMatchmaking;
                OnlineSession.MenuMatchmaking = null;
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

        private void CreateRoom()
        {
            if (Banned()) return;
            GameServices.Rooms.Create(_ =>
            {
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
                    if (!fromRoom) return;
                    GameServices.Rooms.BackFromMatchmaking();
                    host?.OpenLobby();
                    return;
                case MatchmakingOverlay.Outcome.SelfNotReady:
                    if (fromRoom) GameServices.Rooms.Leave();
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

        /// <summary>Phòng chờ vừa đóng (màn hình chính đã hiện lại).</summary>
        public void HandleLobbyExit(LobbyExit exit)
        {
            if (exit == null) return;
            switch (exit.kind)
            {
                case LobbyExitKind.Closed:
                    if (exit.reason == RoomClosedReason.Timeout) roomClosed.Show();
                    else toast.Show(KickedText);
                    break;
                case LobbyExitKind.Matchmaking:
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
