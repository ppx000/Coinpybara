using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Coinpybara.Account;
using Coinpybara.Online;
using Coinpybara.Profile;
using Coinpybara.UI;

namespace Coinpybara.Lobby
{
    /// <summary>
    /// Phòng chờ (HANDOFF Chơi online bản 2 mục 5.4, mockup PhongCho). Scene "Lobby" dựng bằng Coinpybara ▸ Dựng Phòng chờ.
    ///   • Thanh trên: RỜI PHÒNG → màn hình chính · MÃ PHÒNG + SAO CHÉP · NHẬP MÃ PHÒNG → pop-up 5.3.
    ///   • 4 vị trí: chủ phòng, người khác theo thứ tự vào, ghế trống, ghế đóng. Chủ phòng mở / đóng ghế ngay tại vòng nét đứt
    ///     (−: đóng ghế đó, còn 2 ghế thì không đóng được; +: mở tới ghế đó), Mời ra (có hộp hỏi), Bỏ bot (không hỏi), + THÊM BOT.
    ///   • Chạm capy / bảng tên → Hồ sơ. Khung chat 4 dòng.
    ///   • Nút chính: chủ phòng BẮT ĐẦU (khoá khi còn người chưa sẵn sàng); người vào phòng SẴN SÀNG ↔ HUỶ SẴN SÀNG.
    ///   • Người rớt mạng (Đợt 3, 30/11/2026): máy chủ giữ ghế, ghế hiện "Mất kết nối", chủ phòng vẫn Mời ra được; vương miện
    ///     theo đúng chủ phòng máy chủ báo (chủ phòng vắng lâu thì máy chủ chuyển).
    ///   • Vừa mở mà có thông báo chờ (OnlineSession.LobbyNotice — người cùng phòng huỷ ghép bàn) → thông báo nhỏ tự mờ.
    /// Phòng hết giờ / đóng / BẮT ĐẦU / vào trận → đóng scene, báo màn hình chính qua <see cref="LobbyExit"/>.
    /// </summary>
    public class LobbyController : MonoBehaviour
    {
        [Header("Thanh tren")]
        public Button leaveButton;
        public TextMeshProUGUI codeText;
        public Button copyButton;
        public TextMeshProUGUI copyLabel;
        public Button joinCodeButton;

        [Header("Vi tri")]
        public LobbySeatView[] seats = new LobbySeatView[4];

        [Header("Chat + nut chinh")]
        public LobbyChatView chat;
        public Button mainButton;
        public Image mainBackground;
        public TextMeshProUGUI mainLabel;
        public Sprite mainOrange, mainGreen, mainGray, mainOff;

        [Header("Hop")]
        public NavyDialog kickDialog;
        public JoinCodePopup joinPopup;
        [Tooltip("Thong bao nho tu mo (vd. \"<ten> da huy ghep ban.\")")]
        public FadeToast toast;

        public string menuScene = "MainMenu";
        public string loadingScene = "Loading";

        private IRoomService rooms;
        private bool closing, inInventory;
        private LobbyExit pendingExit;
        private readonly List<GameObject> hidden = new List<GameObject>();

        private void Awake()
        {
            leaveButton.onClick.AddListener(Leave);
            copyButton.onClick.AddListener(CopyCode);
            joinCodeButton.onClick.AddListener(() => joinPopup.Open());
            joinPopup.Joined += () => { chat.Clear(); copyLabel.text = "SAO CHÉP"; Refresh(); };
            mainButton.onClick.AddListener(MainPressed);
            chat.SendRequested += t => rooms.SendChat(t);
            for (int i = 0; i < seats.Length; i++)
            {
                int index = i;
                seats[i].ProfileRequested += OpenProfile;
                seats[i].KickRequested += AskKick;
                seats[i].RingPressed += () => RingPressed(index);
                seats[i].AddBotRequested += () => rooms.AddBot();
            }
            joinPopup.root.SetActive(false);
            kickDialog.Hide();
        }

        private void OnEnable()
        {
            rooms = GameServices.Rooms;
            rooms.Changed += OnChanged;
            rooms.Chat += OnChat;
            rooms.Closed += OnClosed;
            rooms.GoToMatchmaking += OnMatchmaking;
            rooms.GoToMatch += OnMatch;
            rooms.Notice += OnNotice;
            GameServices.Account.NameChanged += OnNameChanged;
        }

        /// <summary>Máy chủ từ chối một lệnh (vd BẮT ĐẦU khi có người đang bị khoá ghép — rà lỗi 02/12 #18).</summary>
        private void OnNotice(string text)
        {
            if (toast != null) toast.Show(text);
            else Debug.LogError($"[Phòng chờ] Thiếu thông báo nhỏ (toast) — không hiện được: {text}");
        }

        /// <summary>Đổi tên ở Hồ sơ: sửa ngay tên ở ghế của mình, không chờ máy chủ báo lại.</summary>
        private void OnNameChanged()
        {
            var room = rooms != null ? rooms.Current : null;
            var mine = room != null ? room.Find(Coinpybara.Net.ServerConfig.MyUid) : null;
            if (mine == null) return;
            mine.name = GameServices.Account.DisplayName;
            Refresh();
        }

        private void OnDisable()
        {
            if (rooms == null) return;
            rooms.Changed -= OnChanged;
            rooms.Chat -= OnChat;
            rooms.Closed -= OnClosed;
            rooms.GoToMatchmaking -= OnMatchmaking;
            rooms.GoToMatch -= OnMatch;
            rooms.Notice -= OnNotice;
            GameServices.Account.NameChanged -= OnNameChanged;
        }

        private void Start()
        {
            Coinpybara.Analytics.GameAnalytics.Screen("online_room");
            if (rooms.Current == null)
            {
                // Mở thẳng scene trong Editor: tự mở một phòng để xem. Mở chồng lên màn hình chính thì luôn đã có phòng
                // (OnlineMenu chỉ mở Phòng chờ khi có) — không lặng lẽ tạo phòng mới (Đợt 3, 30/11/2026).
                if (!LobbyScene.IsOpenAdditive) rooms.Create(_ => Refresh());
                else Debug.LogError("[Phòng chờ] Mở Phòng chờ mà chưa có phòng.");
                return;
            }
            Refresh();
            string notice = OnlineSession.TakeLobbyNotice();
            if (!string.IsNullOrEmpty(notice))
            {
                if (toast != null) toast.Show(notice);
                else Debug.LogError($"[Phòng chờ] Thiếu thông báo nhỏ (toast) — chạy Coinpybara ▸ Dựng Phòng chờ. Không hiện được: {notice}");
            }
        }

        // ============================================================
        //  VẼ LẠI
        // ============================================================

        private void OnChanged(Room r) => Refresh();

        private void Refresh()
        {
            var room = rooms.Current;
            if (room == null) return;
            string me = Coinpybara.Net.ServerConfig.MyUid;
            bool host = rooms.IsHost;

            codeText.text = room.code.Length == 6 ? room.code.Substring(0, 3) + " " + room.code.Substring(3) : room.code;

            for (int i = 0; i < seats.Length; i++)
            {
                var v = seats[i];
                if (i < room.players.Count)
                {
                    var p = room.players[i];
                    bool isMe = p.id == me;
                    bool isHost = p.id == room.hostId;
                    // Rớt mạng (máy chủ giữ ghế): "Mất kết nối", kể cả chủ phòng.
                    var bubble = !p.online ? LobbySeatView.Bubble.Offline
                               : isHost ? LobbySeatView.Bubble.None : p.ready ? LobbySeatView.Bubble.Ready : LobbySeatView.Bubble.Wait;
                    v.ShowPlayer(p, isMe, isHost, host && !isMe, bubble);
                }
                else if (i < room.seatCount)
                {
                    var ring = host && room.seatCount > Room.MinSeats ? LobbySeatView.Ring.Minus : LobbySeatView.Ring.MinusOff;
                    v.ShowEmpty(false, ring, host);
                }
                else v.ShowEmpty(true, host ? LobbySeatView.Ring.Plus : LobbySeatView.Ring.None, false);
            }

            if (host)
            {
                bool can = room.GuestsReady;
                mainLabel.text = "BẮT ĐẦU";
                mainBackground.sprite = can ? mainOrange : mainOff;
                mainButton.interactable = can;
            }
            else
            {
                var mine = room.Find(me);
                bool ready = mine != null && mine.ready;
                mainLabel.text = ready ? "HUỶ SẴN SÀNG" : "SẴN SÀNG";
                mainBackground.sprite = ready ? mainGray : mainGreen;
                mainButton.interactable = true;
            }
        }

        private void OnChat(ChatLine line)
        {
            bool mine = line.whoId == Coinpybara.Net.ServerConfig.MyUid;
            chat.Add(line, mine);
            if (line.system) return;
            var room = rooms.Current;
            if (room == null) return;
            int i = room.players.FindIndex(p => p.id == line.whoId);
            if (i >= 0 && i < seats.Length) seats[i].Say(line.text);
        }

        // ============================================================
        //  NÚT
        // ============================================================

        private void RingPressed(int index)
        {
            var room = rooms.Current;
            if (room == null || !rooms.IsHost) return;
            if (index < room.seatCount) rooms.SetSeatCount(room.seatCount - 1);   // −: đóng ghế trống
            else rooms.SetSeatCount(index + 1);                                   // +: mở tới ghế này
        }

        private void AskKick(OnlinePlayer p)
        {
            if (p.isBot) { rooms.RemoveBot(p.id); return; }
            string id = p.id;
            kickDialog.Show($"Mời {p.name} rời phòng?", () => rooms.Kick(id), null);   // MỜI RA bên trái, HUỶ bên phải
        }

        private void MainPressed()
        {
            var room = rooms.Current;
            if (room == null) return;
            if (rooms.IsHost) rooms.Start();
            else
            {
                var mine = room.Find(Coinpybara.Net.ServerConfig.MyUid);
                rooms.SetReady(mine == null || !mine.ready);
            }
        }

        private void CopyCode()
        {
            var room = rooms.Current;
            if (room == null) return;
            GUIUtility.systemCopyBuffer = room.code;
            copyLabel.text = "ĐÃ SAO CHÉP";
        }

        private void OpenProfile(OnlinePlayer p)
        {
            bool self = p.id == Coinpybara.Net.ServerConfig.MyUid;
            ProfilePopup.Open(self ? null : p, self ? (System.Action)OpenInventory : null);
        }

        // ============================================================
        //  ĐÓNG
        // ============================================================

        private void Leave()
        {
            rooms.Leave();
            Close(new LobbyExit { kind = LobbyExitKind.Left });
        }

        private void OnClosed(RoomClosedReason r) => Close(new LobbyExit { kind = LobbyExitKind.Closed, reason = r });
        private void OnMatchmaking(MatchTicket t) => Close(new LobbyExit { kind = LobbyExitKind.Matchmaking, ticket = t });
        private void OnMatch(MatchInfo m) => Close(new LobbyExit { kind = LobbyExitKind.Match, match = m });

        private void Close(LobbyExit exit)
        {
            if (closing) return;
            // Đang mở Kho đồ chồng lên phòng: đợi Kho đồ đóng rồi mới đóng phòng (không thì phòng gỡ mất bên dưới Kho đồ).
            if (inInventory)
            {
                if (pendingExit == null) pendingExit = exit;
                // Vào ghép bàn / vào ván (chủ phòng BẮT ĐẦU): TỰ đóng Kho đồ ngay (đồ đã đổi vẫn giữ) — đợi người chơi tự đóng thì
                // hết giờ xác nhận, bị khoá ghép oan (rà lỗi 02/12 #17). Kho đồ đóng xong thì callback ở OpenInventory đi tiếp.
                if (exit.kind == LobbyExitKind.Matchmaking || exit.kind == LobbyExitKind.Match)
                    Coinpybara.Inventory.InventoryScene.Close(null);
                return;
            }
            if (exit.kind == LobbyExitKind.Matchmaking || exit.kind == LobbyExitKind.Match) Coinpybara.Profile.ProfilePopup.CloseIfOpen();
            closing = true;
            OnDisable();
            rooms = null;

            if (!LobbyScene.IsOpenAdditive)
            {
                // Mở thẳng scene Lobby (Editor): không có màn hình chính bên dưới để báo → để lại cho lần vào màn hình chính.
                switch (exit.kind)
                {
                    case LobbyExitKind.Match:
                        OnlineSession.PendingMatch = exit.match;
                        SceneManager.LoadScene(loadingScene);
                        return;
                    case LobbyExitKind.Matchmaking: OnlineSession.MenuMatchmaking = exit.ticket; break;
                    case LobbyExitKind.Closed: OnlineSession.MenuRoomClosed = exit.reason; break;
                }
            }
            LobbyScene.Close(menuScene, exit);
        }

        // ---------- ĐỔI ĐỒ ở Hồ sơ của mình → màn Kho đồ chồng lên, Phòng chờ tắt bên dưới ----------

        private void OpenInventory()
        {
            if (Coinpybara.Inventory.InventoryScene.IsOpenAdditive) return;
            hidden.Clear();
            foreach (var go in gameObject.scene.GetRootGameObjects())
            {
                if (!go.activeSelf) continue;
                if (go == gameObject) { SetOwnCanvas(false); continue; }
                go.SetActive(false);
                hidden.Add(go);
            }
            inInventory = true;
            Coinpybara.Inventory.InventoryScene.Open(_ =>
            {
                if (this == null) return;
                inInventory = false;
                foreach (var go in hidden) if (go != null) go.SetActive(true);
                hidden.Clear();
                SetOwnCanvas(true);
                if (pendingExit != null)
                {
                    var exit = pendingExit;
                    pendingExit = null;
                    Close(exit);
                    return;
                }
                // Nhân vật vừa đổi hiện ngay ở ghế của mình, không chờ máy chủ báo lại.
                var room = rooms != null ? rooms.Current : null;
                var mine = room != null ? room.Find(Coinpybara.Net.ServerConfig.MyUid) : null;
                if (mine != null) mine.characterId = (string.IsNullOrEmpty(Coinpybara.Shop.EquippedCharacter.CurrentId) ? Coinpybara.Shop.ShopIds.CapyCa : Coinpybara.Shop.EquippedCharacter.CurrentId);
                Refresh();
            });
        }

        private void SetOwnCanvas(bool on)
        {
            var canvas = GetComponent<Canvas>();
            if (canvas != null) canvas.enabled = on;
            var raycaster = GetComponent<GraphicRaycaster>();
            if (raycaster != null) raycaster.enabled = on;
        }
    }
}
