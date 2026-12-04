using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Coinpybara.Tutorial;

namespace Coinpybara.Menu
{
    /// <summary>
    /// Màn hình chính: Chế độ Thường · Hướng dẫn, khung người chơi (tiến độ Hướng dẫn hoặc danh hiệu),
    /// thẻ "Màn tiếp theo", và xong màn 3 Hướng dẫn thì thêm Cửa hàng, xong màn 10 thì thêm Xếp hạng. Nút Nhân vật và Kho đồ
    /// mở màn riêng (tải chồng như Cửa hàng), có số đỏ đếm món MỚI. Nút Thành tựu mở màn Thành tựu (số đỏ = bậc chờ
    /// nhận), nút Nhiệm vụ mở pop-up, nút Cài đặt mở pop-up Cài đặt (tên người chơi trái trên đọc từ IAccountService).
    /// Nút Hộp thư mở pop-up Hộp thư (số đỏ = thư chưa đọc + quà chưa nhận); vào màn hình chính thì hiện pop-up quà hoặc
    /// hộp nhắc khách liên kết (tối đa một hộp — HANDOFF Đăng nhập mục 7, 9). Capy trên mây giữa màn đổi theo nhân vật đang dùng (CapyStage).
    /// Nút Hướng dẫn mở bảng chọn 10 màn.
    ///
    /// Scene dựng bằng menu Coinpybara ▸ Dựng dữ liệu Hướng dẫn — đừng kéo thả tay.
    /// </summary>
    public class MainMenuController : MonoBehaviour, Coinpybara.Online.IOnlineMenuHost
    {
        [System.Serializable]
        private struct ComingSoonButton
        {
            public Button button;
            public string label;
        }

        [SerializeField] private TutorialCatalog catalog;

        [Header("Man hinh chinh")]
        [SerializeField] private GameObject mainPanel;
        [SerializeField] private Button normalButton;
        [SerializeField] private Button tutorialButton;
        [SerializeField] private Button rankingButton;
        [SerializeField] private Button shopButton;
        [Tooltip("Nut Nhan vat o thanh duoi - mo man Nhan vat")]
        [SerializeField] private Button charactersButton;
        [Tooltip("Capy tren may giua man - doi theo nhan vat dang dung")]
        [SerializeField] private Coinpybara.Characters.CapyStage capyStage;
        [SerializeField] private TextMeshProUGUI quytText;
        [Tooltip("Anh avatar trai tren — mat capy dang dien (doi theo man Nhan vat)")]
        [SerializeField] private Image avatarImage;
        [Tooltip("So Ngoc o vien Ngoc (phai vien Quyt)")]
        [SerializeField] private TextMeshProUGUI ngocText;
        [Tooltip("Nut + o vien Ngoc — mo Cua hang trang Nap Ngoc")]
        [SerializeField] private Button ngocPlusButton;
        [SerializeField] private TextMeshProUGUI toastText;

        [Header("Nut Huong dan")]
        [Tooltip("So man da xong / tong so man, goc tren nut Huong dan")]
        [SerializeField] private TextMeshProUGUI tutorialBadgeText;
        [Tooltip("Nut Huong dan gian het hang khi Xep hang con khoa")]
        [SerializeField] private float tutorialHalfWidth = 257f;
        [SerializeField] private float tutorialFullWidth = 532f;
        [Tooltip("Anh nut Huong dan khi Xep hang da mo (rong tutorialHalfWidth)")]
        [SerializeField] private Sprite tutorialSprite;
        [Tooltip("Anh nut Huong dan khi Xep hang con khoa (rong tutorialFullWidth)")]
        [SerializeField] private Sprite tutorialWideSprite;

        [Header("Khung nguoi choi")]
        [SerializeField] private GameObject titleBadge;
        [SerializeField] private GameObject progressGroup;
        [Tooltip("Thanh vang trong thanh tien do - script keo anchorMax.x theo ti le man da xong")]
        [SerializeField] private RectTransform progressFill;
        [SerializeField] private TextMeshProUGUI progressText;
        [Tooltip("{0} = so man da xong / tong so man")]
        [SerializeField] private string progressFormat = "Hướng dẫn {0}";

        [Header("The man tiep theo")]
        [SerializeField] private GameObject nextLevelCard;
        [SerializeField] private TextMeshProUGUI nextLevelLabel;
        [SerializeField] private TextMeshProUGUI nextLevelTitle;
        [SerializeField] private TextMeshProUGUI nextLevelReward;
        [SerializeField] private Button nextLevelButton;

        [Header("Kho do + Nhan vat")]
        [Tooltip("Nut Kho do o thanh duoi - mo man Kho do")]
        [SerializeField] private Button inventoryButton;
        [Tooltip("Dem mon MOI (vua nhan, chua bam xem) cho hai so do")]
        [SerializeField] private Coinpybara.Shop.ShopCatalog shopCatalog;
        [Tooltip("So do nut Kho do: mon MOI thuoc Xuc xac + Lung the + Mat the")]
        [SerializeField] private GameObject inventoryBadge;
        [SerializeField] private TextMeshProUGUI inventoryBadgeText;
        [Tooltip("So do nut Nhan vat: nhan vat MOI")]
        [SerializeField] private GameObject charactersBadge;
        [SerializeField] private TextMeshProUGUI charactersBadgeText;

        [Header("Nhiem vu")]
        [SerializeField] private Button questButton;
        [SerializeField] private Coinpybara.Quests.QuestPopup questPopup;
        [Tooltip("So do nut Nhiem vu: hop qua du diem chua mo + dong Hanh trinh nhan duoc")]
        [SerializeField] private GameObject questBadge;
        [SerializeField] private TextMeshProUGUI questBadgeText;

        [Header("Thanh tuu")]
        [SerializeField] private Button achievementButton;
        [SerializeField] private Coinpybara.Achievements.AchievementCatalog achievementCatalog;
        [Tooltip("So do nut Thanh tuu: tong so bac dang cho nhan")]
        [SerializeField] private GameObject achievementBadge;
        [SerializeField] private TextMeshProUGUI achievementBadgeText;

        [Header("Cai dat + ten nguoi choi")]
        [SerializeField] private Button settingsButton;
        [SerializeField] private Coinpybara.Settings.SettingsPopup settingsPopup;
        [Tooltip("Ten o khung nguoi choi trai tren - doc tu IAccountService.DisplayName")]
        [SerializeField] private TextMeshProUGUI playerNameText;

        [Header("Hop thu + lien ket (HANDOFF Dang nhap)")]
        [SerializeField] private Button mailButton;
        [SerializeField] private Coinpybara.Mail.MailPopup mailPopup;
        [SerializeField] private Coinpybara.Mail.GiftPopup giftPopup;
        [Tooltip("So do nut Hop thu: thu chua doc + thu co qua chua nhan")]
        [SerializeField] private GameObject mailBadge;
        [SerializeField] private TextMeshProUGUI mailBadgeText;
        [Tooltip("Cham do nut Cai dat khi la khach")]
        [SerializeField] private GameObject settingsDot;

        [Header("Ho so (HANDOFF Choi online ban 2 muc 5.6)")]
        [Tooltip("Avatar + bang ten trai tren — mo Ho so cua minh")]
        [SerializeField] private Button profileButton;
        [SerializeField] private Button namePillButton;

        [Header("Nut chua co tinh nang")]
        [SerializeField] private ComingSoonButton[] comingSoonButtons;

        [Header("Bang chon man")]
        [SerializeField] private GameObject levelPanel;
        [SerializeField] private RectTransform levelGrid;
        [SerializeField] private TutorialLevelCard cardTemplate;
        [SerializeField] private Button backButton;
        [SerializeField] private TextMeshProUGUI levelQuytText;

        [SerializeField] private float toastSeconds = 2f;

        private readonly List<TutorialLevelCard> cards = new List<TutorialLevelCard>();
        private Coroutine toastRoutine;
        private TutorialLevelData nextLevel;

        private void Awake()
        {
            Time.timeScale = 1f;
        }

        private Coinpybara.Online.OnlineMenu onlineMenu;
        [Tooltip("Chơi với máy đi qua màn Loading này trước khi vào ván.")]
        [SerializeField] private string loadingScene = "Loading";

        private void Start()
        {
            Coinpybara.Analytics.GameAnalytics.Screen("main_menu");
            // Pop-up CHẾ ĐỘ, ghép bàn, thông báo online (HANDOFF Chơi online bản 2 mục 3.3).
            onlineMenu = Coinpybara.Online.OnlineMenu.Create(this);
            // Làm ấm kết nối máy chủ để lần bấm Lập đội đầu tiên khỏi chờ bắt tay (user chốt 29/11/2026).
            Coinpybara.Net.ServerHttp.WarmUp();
            if (normalButton != null) normalButton.onClick.AddListener(PlayNormal);
            if (profileButton != null) profileButton.onClick.AddListener(OpenOwnProfile);
            if (namePillButton != null) namePillButton.onClick.AddListener(OpenOwnProfile);
            if (tutorialButton != null) tutorialButton.onClick.AddListener(() => ShowLevels(true));
            if (backButton != null) backButton.onClick.AddListener(() => ShowLevels(false));
            if (rankingButton != null) rankingButton.onClick.AddListener(() => Toast("Xếp hạng — sắp ra mắt!"));
            if (shopButton != null) shopButton.onClick.AddListener(() => OpenShop(null));
            if (ngocPlusButton != null) ngocPlusButton.onClick.AddListener(OpenTopUp);
            if (charactersButton != null) charactersButton.onClick.AddListener(OpenCharacters);
            if (inventoryButton != null) inventoryButton.onClick.AddListener(OpenInventory);
            if (achievementButton != null) achievementButton.onClick.AddListener(OpenAchievements);
            // Chuỗi ngày ghé "Chăm Ghé Hồ" do MÁY CHỦ ghi ở lần tải state đầu mỗi ngày (màn Loading) — app không ghi gì.
            // Số dư, số đỏ, thư đổi (từ lệnh, tải lại state) thì vẽ lại khi màn hình chính đang hiện (K16).
            Coinpybara.Account.ServerState.ProfileChanged += MarkDirty;
            Coinpybara.Account.GameServices.Mail.Changed += MarkDirty;
            if (questButton != null && questPopup != null) questButton.onClick.AddListener(questPopup.Open);
            if (questPopup != null)
            {
                questPopup.Closed += Refresh;
                questPopup.GoRequested += QuestGo;
            }
            questDay = Coinpybara.Quests.QuestService.Today;
            // Nhạc menu fade in 1 s (từ ván về thì crossfade). Màn chồng (Cửa hàng, Nhân vật…) không đụng tới nhạc.
            Coinpybara.Audio.AudioService.PlayMusic("mus_menu", 1f);
            if (settingsButton != null && settingsPopup != null) settingsButton.onClick.AddListener(settingsPopup.Open);
            if (settingsPopup != null)
            {
                settingsPopup.TutorialLevelsRequested += () => ShowLevels(true);
                settingsPopup.Closed += Refresh;
                settingsPopup.LinksChanged += Refresh;
                settingsPopup.LinkGiftReady += ShowPendingGift;
            }
            if (mailButton != null && mailPopup != null) mailButton.onClick.AddListener(() => mailPopup.Open());
            if (mailPopup != null) mailPopup.Closed += Refresh;
            if (giftPopup != null)
            {
                giftPopup.Later += () => Toast("Quà vẫn nằm trong Hộp thư");
                giftPopup.OpenMail += id =>
                {
                    if (settingsPopup != null) settingsPopup.Close();
                    if (mailPopup != null) mailPopup.Open(id);
                };
            }
            Coinpybara.Account.GameServices.Account.NameChanged += ShowPlayerName;
            ShowPlayerName();
            if (capyStage != null) capyStage.ShowEquipped();
            if (nextLevelButton != null) nextLevelButton.onClick.AddListener(() => { if (nextLevel != null) PlayTutorial(nextLevel); });

            if (comingSoonButtons != null)
                foreach (var c in comingSoonButtons)
                {
                    if (c.button == null) continue;
                    string msg = $"{c.label} — sắp ra mắt!";
                    c.button.onClick.AddListener(() => Toast(msg));
                }

            if (cardTemplate != null) cardTemplate.gameObject.SetActive(false);
            if (toastText != null) toastText.gameObject.SetActive(false);

            // Vừa thoát từ một màn hướng dẫn → mở luôn bảng chọn màn, đỡ phải bấm lại.
            bool backFromTutorial = TutorialManager.ReturnToLevelSelect;
            TutorialManager.ReturnToLevelSelect = false;

            Refresh();
            ShowLevels(backFromTutorial);
            ShowArrivalPopup();
        }

        // ============================================================
        //  QUÀ + NHẮC LIÊN KẾT (HANDOFF Đăng nhập mục 7, 9.1) — mỗi lần vào tối đa một hộp
        // ============================================================

        private void ShowArrivalPopup()
        {
            // Ván online vừa kết thúc lúc vắng (dựng lại bàn / vào lại ván / mở lại game — user chốt 30/11/2026): báo trước,
            // bấm ĐÃ HIỂU rồi mới tới quà / nhắc liên kết như thường.
            if (Coinpybara.Online.OnlineSession.TakeMenuMatchEnded())
            {
                var ended = Coinpybara.UI.NoticeDialog.Instance;
                if (ended != null) { ended.ShowMatchEnded(ShowArrivalPopup); return; }
            }
            if (Coinpybara.Account.GameServices.Mail.PendingGiftPopup != null) { ShowPendingGift(); return; }
            if (!LinkReminder.ShouldRemindOnMenu()) return;
            var box = Coinpybara.UI.NoticeDialog.Instance;
            if (box == null) return;
            LinkReminder.MarkShown();
            box.ShowLinkReminder(() => Toast("Sẽ nhắc lại sau vài ngày"), OpenLinkSettings);
        }

        private void ShowPendingGift()
        {
            var m = Coinpybara.Account.GameServices.Mail.PendingGiftPopup;
            if (m == null || giftPopup == null) return;
            giftPopup.Show(m);
            Refresh();
        }

        private void OpenLinkSettings()
        {
            if (settingsPopup != null) settingsPopup.OpenAccount();
        }

        private void Refresh()
        {
            // Khung Quýt đã có icon quả quýt → chỉ ghi số, chấm ngăn hàng nghìn kiểu Việt (12.500).
            string amount = PlayerProfile.Quyt.ToString("#,0", System.Globalization.CultureInfo.InvariantCulture).Replace(',', '.');
            if (quytText != null) quytText.text = amount;
            // Avatar = mặt capy đang diện (user chốt 30/11/2026); mặc định (Capy Cá) là Avatar_0 như bảng góc trong ván.
            if (avatarImage != null)
            {
                var face = Coinpybara.Shop.EquippedCharacter.Avatar ?? Resources.Load<Sprite>("Avatars/Avatar_0");
                if (face != null) avatarImage.sprite = face;
                else Debug.LogError("[MainMenu] Không có ảnh mặt capy (Resources/Avatars/Avatar_0).");
            }
            if (ngocText != null) ngocText.text = PlayerProfile.Ngoc.ToString("#,0", System.Globalization.CultureInfo.InvariantCulture).Replace(',', '.');
            if (levelQuytText != null) levelQuytText.text = $"Quýt: <b>{amount}</b>";

            bool rankingOpen = PlayerProfile.IsFeatureUnlocked(PlayerProfile.FeatureRanking);
            bool shopOpen = PlayerProfile.IsFeatureUnlocked(PlayerProfile.FeatureShop);
            if (rankingButton != null) rankingButton.gameObject.SetActive(rankingOpen);
            if (shopButton != null) shopButton.gameObject.SetActive(shopOpen);

            // Xếp hạng còn khoá thì nút Hướng dẫn lấp chỗ trống: đổi sang ảnh rộng riêng, không kéo giãn ảnh hẹp.
            if (tutorialButton != null)
            {
                var rt = (RectTransform)tutorialButton.transform;
                rt.sizeDelta = new Vector2(rankingOpen ? tutorialHalfWidth : tutorialFullWidth, rt.sizeDelta.y);
                tutorialButton.image.sprite = rankingOpen ? tutorialSprite : tutorialWideSprite;
            }

            RefreshProgress(shopOpen);

            // Số đỏ = số món MỚI (vừa nhận, chưa bấm xem ở màn Kho đồ / Nhân vật); 0 thì ẩn.
            SetBadge(inventoryBadge, inventoryBadgeText,
                     UnseenCount(Coinpybara.Shop.ShopCategory.Dice) + UnseenCount(Coinpybara.Shop.ShopCategory.CardBack)
                     + UnseenCount(Coinpybara.Shop.ShopCategory.CardFace));
            SetBadge(charactersBadge, charactersBadgeText, UnseenCount(Coinpybara.Shop.ShopCategory.Character));
            SetBadge(questBadge, questBadgeText,
                     questPopup != null ? Coinpybara.Quests.QuestService.BadgeCount(questPopup.Catalog) : 0);
            SetBadge(achievementBadge, achievementBadgeText, Coinpybara.Achievements.AchievementService.BadgeCount(achievementCatalog));
            SetBadge(mailBadge, mailBadgeText, Coinpybara.Account.GameServices.Mail.BadgeCount);
            if (settingsDot != null) settingsDot.SetActive(Coinpybara.Account.GameServices.Account.IsGuest);

            BuildCards();
        }

        private void ShowPlayerName()
        {
            if (playerNameText != null) playerNameText.text = Coinpybara.Account.GameServices.Account.DisplayName;
        }

        private void OnDestroy()
        {
            Coinpybara.Account.ServerState.ProfileChanged -= MarkDirty;
            Coinpybara.Account.GameServices.Mail.Changed -= MarkDirty;
            Coinpybara.Account.GameServices.Account.NameChanged -= ShowPlayerName;
            SceneManager.sceneLoaded -= OnOverlayLoaded;
        }

        private int UnseenCount(Coinpybara.Shop.ShopCategory category)
        {
            if (shopCatalog == null) return 0;
            int n = 0;
            foreach (var item in shopCatalog.InCategory(category))
                if (Coinpybara.Shop.ShopService.Owns(item) && PlayerProfile.IsUnseen(item.id)) n++;
            return n;
        }

        private static void SetBadge(GameObject badge, TextMeshProUGUI text, int count)
        {
            if (badge != null) badge.SetActive(count > 0);
            if (text != null) text.text = count.ToString();
        }

        /// <summary>Tiến độ Hướng dẫn: thanh tiến độ, số trên nút Hướng dẫn, danh hiệu và thẻ màn kế.</summary>
        private void RefreshProgress(bool shopOpen)
        {
            int total = 0, done = 0;
            nextLevel = null;
            if (catalog != null)
                foreach (var level in catalog.levels)
                {
                    if (level == null) continue;
                    total++;
                    if (PlayerProfile.IsLevelCompleted(level.levelIndex)) done++;
                    else if (nextLevel == null) nextLevel = level;
                }

            string count = $"{done}/{total}";
            if (tutorialBadgeText != null) tutorialBadgeText.text = count;
            if (progressText != null) progressText.text = string.Format(progressFormat, count);
            if (progressFill != null)
            {
                // Thanh bo tròn hai đầu: 0 màn thì ẩn hẳn, đỡ hiện một mẩu méo.
                progressFill.gameObject.SetActive(done > 0);
                progressFill.anchorMax = new Vector2(total > 0 ? (float)done / total : 0f, progressFill.anchorMax.y);
            }

            bool graduated = PlayerProfile.HasItem(PlayerProfile.TitleGraduate);
            if (titleBadge != null) titleBadge.SetActive(graduated);
            if (progressGroup != null) progressGroup.SetActive(!graduated && total > 0);

            // Thẻ màn kế nằm cùng chỗ với nút Cửa hàng — Cửa hàng mở rồi thì nhường chỗ.
            bool showNext = nextLevel != null && !shopOpen;
            if (nextLevelCard != null) nextLevelCard.SetActive(showNext);
            if (!showNext) return;

            if (nextLevelLabel != null) nextLevelLabel.text = $"Màn tiếp theo · {nextLevel.levelIndex}";
            if (nextLevelTitle != null) nextLevelTitle.text = nextLevel.title;
            if (nextLevelReward != null) nextLevelReward.text = RewardText(nextLevel.levelIndex, nextLevel.reward);
        }

        private static string RewardText(int levelIndex, TutorialReward reward)
        {
            if (reward == null) return string.Empty;
            var parts = new List<string>();
            int quyt = TutorialQuyt(levelIndex);
            if (quyt > 0) parts.Add($"+{quyt} Quýt");
            if (!string.IsNullOrEmpty(reward.unlockItemId)) parts.Add(PlayerProfile.DisplayName(reward.unlockItemId));
            return string.Join(" · ", parts);
        }

        /// <summary>Quýt thưởng khi thắng màn Hướng dẫn <paramref name="levelIndex"/> — đọc từ cấu hình máy chủ (tutorialQuyt), không từ asset màn. Cấu hình không có màn này: LogWarning, coi như không thưởng Quýt.</summary>
        private static int TutorialQuyt(int levelIndex)
        {
            if (Coinpybara.Net.GameConfig.Data.tutorialQuyt.TryGetValue(levelIndex, out int quyt)) return quyt;
            Coinpybara.Shop.ShopConfig.WarnOnce("tutorialQuyt:" + levelIndex, $"[Cấu hình] Cấu hình máy chủ không có thưởng Quýt cho màn Hướng dẫn {levelIndex} — không hiện Quýt ở thẻ màn tiếp theo.");
            return 0;
        }

        private void BuildCards()
        {
            if (catalog == null || cardTemplate == null || levelGrid == null) return;

            // Đã dựng rồi (mỗi ProfileChanged — Quýt, số đỏ, thư đổi cũng vào đây): chỉ gán lại dữ liệu cho thẻ có sẵn, KHÔNG xoá dựng lại —
            // dựng lại làm bảng chọn màn đang mở bị giật, mất vị trí cuộn / ô đang nhấn.
            int levelCount = 0;
            foreach (var level in catalog.levels) if (level != null) levelCount++;
            if (cards.Count == levelCount && cards.TrueForAll(c => c != null))
            {
                int i = 0;
                foreach (var level in catalog.levels)
                {
                    if (level == null) continue;
                    cards[i++].Bind(level, PlayTutorial);
                }
                return;
            }

            foreach (var c in cards) if (c != null) Destroy(c.gameObject);
            cards.Clear();

            foreach (var level in catalog.levels)
            {
                if (level == null) continue;
                var card = Instantiate(cardTemplate, levelGrid);
                card.name = $"Card_Level_{level.levelIndex:00}";
                card.gameObject.SetActive(true);
                card.Bind(level, PlayTutorial);
                cards.Add(card);
            }
        }

        private void ShowLevels(bool show)
        {
            if (mainPanel != null) mainPanel.SetActive(!show);
            if (levelPanel != null) levelPanel.SetActive(show);
        }

        /// <summary>Nút "Chế độ Thường" (và ĐI của nhiệm vụ ván Thường) → pop-up CHẾ ĐỘ.</summary>
        private void PlayNormal()
        {
            if (onlineMenu == null)
            {
                Debug.LogError("[MainMenu] Không có OnlineMenu — chạy Coinpybara ▸ Dựng giao diện online.");
                return;
            }
            onlineMenu.OpenModeSelect();
        }

        /// <summary>Chơi với máy N người (thẻ Chơi với máy của pop-up CHẾ ĐỘ) — ván offline như trước.</summary>
        public void PlayBots(int players)
        {
            Coinpybara.Core.MatchSetup.OfflinePlayers = players;
            Coinpybara.Core.MatchSetup.OfflinePending = true;
            TutorialManager.PendingLevelIndex = -1;
            SceneManager.LoadScene(loadingScene);
        }

        /// <summary>Phòng chờ (Lập đội) tải chồng như màn Nhân vật.</summary>
        public void OpenLobby()
        {
            if (Coinpybara.Lobby.LobbyScene.IsOpenAdditive) return;
            HideForOverlay(Coinpybara.Lobby.LobbyScene.SceneName);
            Coinpybara.Lobby.LobbyScene.Open(exit =>
            {
                RestoreAfterOverlay();
                if (onlineMenu != null) onlineMenu.HandleLobbyExit(exit);
            });
        }

        private void OpenOwnProfile() => Coinpybara.Profile.ProfilePopup.Open(null, OpenInventory);

        private void PlayTutorial(TutorialLevelData level)
        {
            if (!PlayerProfile.IsLevelUnlocked(level.levelIndex)) return;
            TutorialManager.PendingLevelIndex = level.levelIndex;
            // Qua màn Loading: ván mở sẵn trên máy chủ trong lúc nạp scene (như MÀN TIẾP).
            SceneManager.LoadScene(loadingScene);
        }

        // ============================================================
        //  CỬA HÀNG — scene Shop tải chồng lên; màn hình chính tắt hẳn phía dưới cho GPU khỏi vẽ thừa.
        // ============================================================

        private readonly List<GameObject> hiddenForShop = new List<GameObject>();

        private void OpenShop(Coinpybara.Shop.ShopTab? tab)
        {
            if (Coinpybara.Shop.ShopScene.IsOpenAdditive) return;
            HideForOverlay(Coinpybara.Shop.ShopScene.SceneName);
            Coinpybara.Shop.ShopScene.Open(OnShopClosed, tab);
        }

        /// <summary>Nút + ở viên Ngọc: Cửa hàng mở thẳng trang Nạp Ngọc (user chốt 30/11/2026).</summary>
        private void OpenTopUp()
        {
            if (Coinpybara.Shop.ShopScene.IsOpenAdditive) return;
            HideForOverlay(Coinpybara.Shop.ShopScene.SceneName);
            Coinpybara.Shop.ShopScene.Open(OnShopClosed, null, topUp: true);
        }

        private void OnShopClosed()
        {
            RestoreAfterOverlay();
            // LIÊN KẾT NGAY của hộp nhắc trước lần nạp Ngọc đầu → Cài đặt ▸ Tài khoản.
            if (LinkReminder.SettingsRequested)
            {
                LinkReminder.SettingsRequested = false;
                OpenLinkSettings();
            }
        }

        // ---------- Màn Nhân vật — tải chồng như Cửa hàng ----------

        private void OpenCharacters()
        {
            if (Coinpybara.Characters.CharacterScene.IsOpenAdditive) return;
            HideForOverlay(Coinpybara.Characters.CharacterScene.SceneName);
            Coinpybara.Characters.CharacterScene.Open(OnCharactersClosed);
        }

        private void OnCharactersClosed(Coinpybara.Characters.CharacterExit exit)
        {
            RestoreAfterOverlay();
            switch (exit)
            {
                case Coinpybara.Characters.CharacterExit.TutorialLevels:
                    ShowLevels(true);
                    break;
                case Coinpybara.Characters.CharacterExit.ShopLimited:
                    OpenShop(Coinpybara.Shop.ShopTab.Limited);
                    break;
            }
        }

        // ---------- Nhiệm vụ ----------

        private string questDay;
        private float questDayTimer;

        private bool dirty;

        /// <summary>State / thư đổi: vẽ lại ở khung hình kế (một lần cho nhiều thay đổi) nếu màn hình chính đang hiện.</summary>
        private void MarkDirty() => dirty = true;

        private void Update()
        {
            if (dirty)
            {
                var own = GetComponent<Canvas>();
                if (own == null || own.enabled)
                {
                    dirty = false;
                    Refresh();
                }
            }
            // Qua 0 giờ khi đang ở màn chính: nhiệm vụ Hằng ngày làm mới → số đỏ đổi.
            questDayTimer -= Time.unscaledDeltaTime;
            if (questDayTimer > 0f) return;
            questDayTimer = 1f;
            string today = Coinpybara.Quests.QuestService.Today;
            if (today == questDay) return;
            questDay = today;
            Refresh();
        }

        /// <summary>Nút ĐI của pop-up Nhiệm vụ (pop-up đã tự đóng).</summary>
        private void QuestGo(Coinpybara.Quests.QuestGo go)
        {
            switch (go)
            {
                case Coinpybara.Quests.QuestGo.NormalGame:
                    PlayNormal();
                    break;
                case Coinpybara.Quests.QuestGo.TutorialLevels:
                    ShowLevels(true);
                    break;
                case Coinpybara.Quests.QuestGo.Shop:
                    // Cửa hàng còn khoá (chưa xong Hướng dẫn) thì không mở lén qua nhiệm vụ.
                    if (PlayerProfile.IsFeatureUnlocked(PlayerProfile.FeatureShop)) OpenShop(null);
                    else Toast("Hoàn thành Hướng dẫn để mở Cửa hàng!");
                    break;
                case Coinpybara.Quests.QuestGo.Characters:
                    OpenCharacters();
                    break;
            }
        }

        // ---------- Màn Kho đồ — tải chồng như màn Nhân vật ----------

        private void OpenInventory()
        {
            if (Coinpybara.Inventory.InventoryScene.IsOpenAdditive) return;
            HideForOverlay(Coinpybara.Inventory.InventoryScene.SceneName);
            Coinpybara.Inventory.InventoryScene.Open(OnInventoryClosed);
        }

        private void OnInventoryClosed(Coinpybara.Inventory.InventoryExit exit)
        {
            RestoreAfterOverlay();
            if (exit == Coinpybara.Inventory.InventoryExit.TutorialLevels) ShowLevels(true);
        }

        // ---------- Màn Thành tựu — tải chồng như màn Kho đồ ----------

        private void OpenAchievements()
        {
            if (Coinpybara.Achievements.AchievementScene.IsOpenAdditive) return;
            HideForOverlay(Coinpybara.Achievements.AchievementScene.SceneName);
            Coinpybara.Achievements.AchievementScene.Open(RestoreAfterOverlay);
        }

        /// <summary>
        /// Tắt mọi gốc của scene này (máy quay, sân khấu 3D, nền, EventSystem) trừ Canvas đang giữ script này —
        /// Canvas chỉ tắt phần vẽ + nhận chạm để script vẫn chạy và nhận lại lời gọi khi đóng màn chồng lên.
        /// Scene chồng nạp không đồng bộ (vài khung): tắt ngay thì các khung chờ không còn máy quay nào vẽ. Nên chặn bấm
        /// ngay (tắt EventSystem của màn này), còn màn hình chính vẫn vẽ tới khi scene <paramref name="overlayScene"/> nạp
        /// xong — sceneLoaded chạy trước khung hình đầu của scene đó (30/11/2026).
        /// </summary>
        private void HideForOverlay(string overlayScene)
        {
            pausedEvents = UnityEngine.EventSystems.EventSystem.current;
            if (pausedEvents != null) pausedEvents.enabled = false;
            SceneManager.sceneLoaded -= OnOverlayLoaded;
            pendingOverlay = overlayScene;
            SceneManager.sceneLoaded += OnOverlayLoaded;
        }

        private string pendingOverlay;
        private UnityEngine.EventSystems.EventSystem pausedEvents;

        private void OnOverlayLoaded(Scene scene, LoadSceneMode mode)
        {
            if (scene.name != pendingOverlay) return;
            SceneManager.sceneLoaded -= OnOverlayLoaded;
            pendingOverlay = null;
            if (this == null) return;
            hiddenForShop.Clear();
            foreach (var go in gameObject.scene.GetRootGameObjects())
            {
                if (go == gameObject || !go.activeSelf) continue;
                // Hộp báo + vòng chờ dùng chung cho cả màn chồng (Cửa hàng, Nhân vật, Kho đồ…): tắt chúng thì lệnh ở màn chồng mất vòng
                // chờ, mất báo nhanh, mất hộp MẤT KẾT NỐI và kẹt khoá (rà 04/12 lỗi 1).
                if (go.GetComponent<Coinpybara.UI.NoticeDialog>() != null || go.GetComponent<Coinpybara.UI.WaitCover>() != null) continue;
                go.SetActive(false);
                hiddenForShop.Add(go);
            }
            SetOwnCanvas(false);
            ResumeEvents();
        }

        /// <summary>Bật lại EventSystem đã tắt lúc chờ nạp (gốc của nó đang tắt cùng màn hình chính, bật lại khi đóng màn chồng).</summary>
        private void ResumeEvents()
        {
            if (pausedEvents != null) pausedEvents.enabled = true;
            pausedEvents = null;
        }

        private void RestoreAfterOverlay()
        {
            SceneManager.sceneLoaded -= OnOverlayLoaded;
            pendingOverlay = null;
            ResumeEvents();
            foreach (var go in hiddenForShop) if (go != null) go.SetActive(true);
            hiddenForShop.Clear();
            SetOwnCanvas(true);
            Refresh();
            Coinpybara.Analytics.GameAnalytics.Screen("main_menu");   // về lại từ màn chồng (Cửa hàng, Nhân vật, Kho đồ, Thành tựu, Phòng chờ)
            // Vừa đổi nhân vật ở Cửa hàng / màn Nhân vật → capy trên mây đổi theo.
            if (capyStage != null) capyStage.ShowEquipped();
        }

        private void SetOwnCanvas(bool on)
        {
            var canvas = GetComponent<Canvas>();
            if (canvas != null) canvas.enabled = on;
            var raycaster = GetComponent<GraphicRaycaster>();
            if (raycaster != null) raycaster.enabled = on;
        }

        private void Toast(string message)
        {
            if (toastText == null) return;
            if (toastRoutine != null) StopCoroutine(toastRoutine);
            toastRoutine = StartCoroutine(ToastRoutine(message));
        }

        private IEnumerator ToastRoutine(string message)
        {
            toastText.text = message;
            toastText.gameObject.SetActive(true);
            yield return new WaitForSecondsRealtime(toastSeconds);
            toastText.gameObject.SetActive(false);
            toastRoutine = null;
        }
    }
}
