using System;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Coinpybara.Account;

namespace Coinpybara.Settings
{
    /// <summary>
    /// Pop-up Cài đặt dùng chung cho màn hình chính và trong ván (Docs/HANDOFF_Coinpybara_CaiDat.md + mockup
    /// Docs/settings-popup-mockup.dc.html, 24/11/2026). 4 tab: Âm thanh · Đồ họa · Chung · Tài khoản.
    /// <see cref="inGame"/> = true (prefab lồng trong InGameMenu): ẩn tab Tài khoản, ẩn dòng Hướng dẫn chơi và
    /// Hỗ trợ và góp ý, chân cột trái là nút RỜI TRẬN thay cho phiên bản + Điều khoản · Bảo mật.
    /// Mở trong ván KHÔNG dừng ván (Phụ lục 31 — chơi trực tuyến).
    /// Prefab dựng bằng Coinpybara ▸ Dựng pop-up Cài đặt (SettingsPopupBuilder) — đừng chỉnh tay.
    /// </summary>
    public class SettingsPopup : MonoBehaviour
    {
        private enum Tab { Sound, Graphics, General, Account }

        private static readonly string[] QualitySubs =
        {
            "Thấp: nhẹ máy, ít bóng đổ, hình hơi mờ",
            "Vừa: cân bằng giữa đẹp và mượt (khuyên dùng)",
            "Cao: bóng đổ mềm, viền mịn, hình nét nhất",
        };
        private static readonly int[] FrameRates = { 30, 60 };

        [Tooltip("Ban trong van: an tab Tai khoan + 2 dong cua tab Chung, hien nut ROI TRAN")]
        public bool inGame;
        [Tooltip("Xoa tai khoan xong thi ve scene nay")]
        public string loadingScene = "Loading";

        public Button closeButton;
        [Tooltip("Lop toi ngoai pop-up — cham la dong")]
        public Button outsideButton;

        [Header("Tab: Am thanh / Do hoa / Chung / Tai khoan")]
        public Button[] tabButtons = new Button[4];
        public RectTransform[] tabRects = new RectTransform[4];
        public Image[] tabOn = new Image[4];
        public Image[] tabOff = new Image[4];
        public Image[] tabIcons = new Image[4];
        public TextMeshProUGUI[] tabLabels = new TextMeshProUGUI[4];
        public GameObject[] pages = new GameObject[4];
        public Material tabOnMaterial;
        public Material tabOffMaterial;
        public Color tabOnInk = Color.white;
        public Color tabOffInk = new Color32(0x1E, 0x3A, 0x5F, 0xFF);
        [Tooltip("Tab dang chon dich sang phai")]
        public float tabShift = 8f;

        [Header("Chan cot trai")]
        public GameObject menuFooter;
        public TextMeshProUGUI versionText;
        public Button termsButton;
        public Button privacyButton;
        public Button leaveButton;

        [Header("Am thanh")]
        public SettingsRow musicRow;
        public SettingsSlider musicSlider;
        public SettingsRow sfxRow;
        public SettingsSlider sfxSlider;
        public SettingsRow vibrateRow;
        public SettingsSwitch vibrateSwitch;

        [Header("Do hoa")]
        public SettingsSegment qualitySegment;
        public TextMeshProUGUI qualitySub;
        public SettingsSegment fpsSegment;

        [Header("Chung")]
        public Button languageButton;
        public TextMeshProUGUI languageText;
        public SettingsRow notifyRow;
        public SettingsSwitch notifySwitch;
        public GameObject tutorialRow;
        public Button tutorialButton;
        public GameObject feedbackRow;
        public Button feedbackButton;

        [Header("Tai khoan")]
        public TextMeshProUGUI nameText;
        public TextMeshProUGUI idText;
        public Button copyIdButton;
        public Button renameButton;
        [Tooltip("Nhan \"Tai khoan khach\" sau nut sao chep ID")]
        public GameObject guestTag;
        [Tooltip("The Lien ket tai khoan (HANDOFF Dang nhap muc 8.3)")]
        public LinkCard linkCard;
        public TextMeshProUGUI logoutSub;
        public Button logoutButton;
        public Button deleteButton;
        [Tooltip("Cham do tren tab Tai khoan khi la khach")]
        public GameObject accountDot;

        [Header("Hop phu")]
        public RenameDialog renameDialog;
        public FeedbackDialog feedbackDialog;
        public LanguageDialog languageDialog;
        public ConfirmDialog confirmDialog;
        public LinkEmailDialog linkEmailDialog;
        public SettingsToast toast;

        public event Action Closed;
        /// <summary>Trong ván: đồng ý "Về màn hình chính?".</summary>
        public event Action LeaveRequested;
        /// <summary>Trong ván: bấm RỜI TRẬN. Trả true = nơi khác đã lo hộp hỏi (ván online), pop-up tự đóng.</summary>
        public Func<bool> LeaveIntercept;
        /// <summary>Màn hình chính: XEM LẠI (pop-up đã đóng) — mở bảng chọn màn Hướng dẫn.</summary>
        public event Action TutorialLevelsRequested;
        /// <summary>Khách vừa liên kết lần đầu — màn hình chính hiện pop-up QUÀ LIÊN KẾT (đè lên Cài đặt).</summary>
        public event Action LinkGiftReady;
        /// <summary>Liên kết thêm xong (chấm đỏ nút Cài đặt ở màn hình chính).</summary>
        public event Action LinksChanged;

        private Tab tab = Tab.Sound;
        private Vector2[] tabHome;
        private bool wired;

        public bool IsOpen => gameObject.activeSelf;

        public void Open()
        {
            if (IsOpen) return;
            gameObject.SetActive(true);   // lần đầu: Awake nối nút
            CloseDialogs();
            ApplyContext();
            ShowTab(inGame && tab == Tab.Account ? Tab.Sound : tab);
        }

        /// <summary>Mở thẳng tab Tài khoản (LIÊN KẾT NGAY của hộp nhắc liên kết).</summary>
        public void OpenAccount()
        {
            if (inGame) return;
            tab = Tab.Account;
            if (IsOpen) ShowTab(Tab.Account);
            else Open();
        }

        public void Close()
        {
            if (!IsOpen) return;
            CloseDialogs();
            gameObject.SetActive(false);
            Closed?.Invoke();
        }

        private void Awake() => Wire();

        private void OnDestroy()
        {
            if (wired) GameServices.Account.NameChanged -= OnNameChanged;
        }

        private void OnNameChanged()
        {
            if (this != null && IsOpen && tab == Tab.Account) RefreshAccount();
        }

        private void Wire()
        {
            if (wired) return;
            wired = true;

            closeButton.onClick.AddListener(Close);
            outsideButton.onClick.AddListener(Close);

            tabHome = new Vector2[tabRects.Length];
            for (int i = 0; i < tabButtons.Length; i++)
            {
                var t = (Tab)i;
                tabHome[i] = tabRects[i].anchoredPosition;
                tabButtons[i].onClick.AddListener(() => ShowTab(t));
            }

            // ---------- Chân cột trái ----------
            versionText.text = "Phiên bản " + Application.version;
            termsButton.onClick.AddListener(() => LegalLinks.Open(LegalLinks.TermsUrl, "Điều khoản"));
            privacyButton.onClick.AddListener(() => LegalLinks.Open(LegalLinks.PrivacyUrl, "Bảo mật"));
            leaveButton.onClick.AddListener(() =>
            {
                // Ván online: hộp "Rời bàn giữa chừng?" của OnlineMatchHud thay cho hộp hỏi của pop-up.
                if (LeaveIntercept != null && LeaveIntercept())
                {
                    Close();
                    return;
                }
                confirmDialog.Show("Về màn hình chính?", "Ván đang chơi sẽ không được lưu.",
                                   "Ở LẠI", "VỀ MENU", () => LeaveRequested?.Invoke());
            });

            // ---------- Âm thanh ----------
            WireVolume(musicRow, musicSlider, () => SettingsService.MusicVolume, v => SettingsService.MusicVolume = v,
                       () => SettingsService.MusicMuted, m => SettingsService.MusicMuted = m);
            WireVolume(sfxRow, sfxSlider, () => SettingsService.SfxVolume, v => SettingsService.SfxVolume = v,
                       () => SettingsService.SfxMuted, m => SettingsService.SfxMuted = m);
            Action flipVibrate = () => { SettingsService.Vibrate = !SettingsService.Vibrate; RefreshSound(true); };
            vibrateRow.button.onClick.AddListener(() => flipVibrate());
            vibrateSwitch.Clicked += flipVibrate;

            // ---------- Đồ họa ----------
            qualitySegment.Picked += i => { SettingsService.Quality = i; RefreshGraphics(); };
            fpsSegment.Picked += i => { SettingsService.FrameRate = FrameRates[i]; RefreshGraphics(); };

            // ---------- Chung ----------
            languageButton.onClick.AddListener(languageDialog.Show);
            languageDialog.Changed += RefreshGeneral;
            Action flipNotify = () => { SettingsService.Notifications = !SettingsService.Notifications; RefreshGeneral(true); };
            notifyRow.button.onClick.AddListener(() => flipNotify());
            notifySwitch.Clicked += flipNotify;
            tutorialButton.onClick.AddListener(() =>
            {
                Close();
                TutorialLevelsRequested?.Invoke();
            });
            feedbackButton.onClick.AddListener(feedbackDialog.Show);

            // ---------- Tài khoản ----------
            copyIdButton.onClick.AddListener(() =>
            {
                string id = GameServices.Account.PlayerId;
                GUIUtility.systemCopyBuffer = id;
                toast.Show("Đã sao chép ID: " + id);
            });
            renameButton.onClick.AddListener(() => renameDialog.Show(GameServices.Account.DisplayName));
            // Hộp Đổi tên chỉ phát Saved khi máy chủ đã lưu xong (Đợt 4). Tên ở thẻ Tài khoản đổi theo NameChanged — kể cả khi
            // bấm HUỶ / đóng pop-up lúc đang lưu mà máy chủ vẫn lưu xong.
            renameDialog.Saved += name => toast.Show("Đã đổi tên thành " + name);
            GameServices.Account.NameChanged += OnNameChanged;
            logoutButton.onClick.AddListener(() =>
            {
                if (GameServices.Account.IsGuest)
                    // Đăng xuất khách = xoá tài khoản khách (mục 8.5).
                    confirmDialog.Show("Đăng xuất?",
                        "Tài khoản khách chưa liên kết: đăng xuất là mất hết Quýt, Ngọc và vật phẩm. Liên kết trước để giữ lại.",
                        "HUỶ", "VẪN THOÁT", () => LeaveToLoading(true, "Đã đăng xuất"));
                else
                    confirmDialog.Show("Đăng xuất?", "Lần sau bạn cần đăng nhập lại mới vào được game.", "HUỶ", "ĐĂNG XUẤT",
                                       () => LeaveToLoading(false, "Đã đăng xuất"));
            });
            deleteButton.onClick.AddListener(() => confirmDialog.Show("Xoá tài khoản?",
                "Tài khoản, Quýt, Ngọc, vật phẩm và bạn bè sẽ mất hết, không lấy lại được.", "HUỶ", "XOÁ",
                () => LeaveToLoading(true, "Đã xoá tài khoản. Hẹn gặp lại!")));

            // ---------- Liên kết tài khoản (HANDOFF Đăng nhập mục 8.4) ----------
            linkCard.TilePressed += p =>
            {
                if (linking) return;
                if (p != AuthProvider.Email) { LinkProvider(p); return; }
                wasGuestBeforeEmail = GameServices.Account.IsGuest;
                linkEmailDialog.Show();
            };
            linkEmailDialog.Linked += () => AfterLinked(AuthProvider.Email, wasGuestBeforeEmail);
            // Đóng hộp khi chưa xác minh: email CHƯA gắn (lỗi 4.10) — bấm link rồi mở lại Thêm email là gắn luôn.
            linkEmailDialog.LeftUnverified += () =>
                toast.Show("Bấm link trong thư, rồi mở lại THÊM EMAIL để hoàn tất liên kết và nhận quà");
        }

        // ============================================================
        //  LIÊN KẾT
        // ============================================================

        private bool linking;
        private bool wasGuestBeforeEmail;

        private void LinkProvider(AuthProvider p, bool isRetry = false)
        {
            linking = true;
            bool wasGuest = GameServices.Account.IsGuest;
            string name = AuthText.Name(p);
            GameServices.Account.Link(p, r =>
            {
                linking = false;
                if (this == null) return;
                switch (r.status)
                {
                    case AuthStatus.Ok:
                        AfterLinked(p, wasGuest);
                        break;
                    case AuthStatus.Cancelled:
                        toast.Show("Đã huỷ liên kết " + name);
                        break;
                    case AuthStatus.NotSupported:
                        toast.Show("Liên kết " + name + " sẽ có ở bản sau");
                        break;
                    case AuthStatus.Failed:
                        toast.Show(AuthText.FailedText);
                        break;
                    case AuthStatus.AccountTakenByOther:
                        // Không gộp, không chuyển (Đợt 4, user chốt 30/11/2026: bỏ nút CHUYỂN) — khách hay đã liên kết đều chỉ báo.
                        confirmDialog.ShowSingle("Không liên kết được",
                            "Tài khoản " + name + " này đã được liên kết với một tài khoản khác. Muốn dùng tài khoản đó, hãy Đăng xuất rồi đăng nhập bằng " + name + ".",
                            "ĐÃ HIỂU");
                        break;
                    case AuthStatus.Offline:
                        var box = Coinpybara.UI.NoticeDialog.Instance;
                        if (box == null) return;
                        box.ShowOffline(() => LinkProvider(p, true));
                        if (isRetry) box.Toast("Vẫn chưa có mạng");
                        break;
                    case AuthStatus.TooManyAttempts:
                        toast.Show(AuthText.TooManyText);
                        break;
                    case AuthStatus.SessionExpired:
                        toast.Show(AuthText.SessionExpiredText);
                        break;
                    case AuthStatus.Banned:
                        Close();
                        SessionLostWatcher.ShowBanned(r.until);
                        break;
                    default:
                        Debug.LogError($"[SettingsPopup] Link({p}) trả {r.status} — chưa có câu báo riêng, báo câu chung.");
                        toast.Show(AuthText.FailedText);
                        break;
                }
            });
        }

        private void AfterLinked(AuthProvider p, bool wasGuest)
        {
            RefreshAccount();
            LinksChanged?.Invoke();
            // Khách liên kết lần đầu → pop-up QUÀ LIÊN KẾT; còn lại báo nhanh.
            if (wasGuest && GameServices.Mail.PendingGiftPopup != null) LinkGiftReady?.Invoke();
            else toast.Show("Đã liên kết " + AuthText.Name(p));
        }

        /// <summary>Thanh trượt + vòng icon (mục 4.1): vòng bật/tắt tiếng, giữ con số; kéo thì tự bỏ tắt tiếng.</summary>
        private void WireVolume(SettingsRow row, SettingsSlider slider, Func<int> getVol, Action<int> setVol,
                                Func<bool> getMuted, Action<bool> setMuted)
        {
            slider.Dragged += v =>
            {
                setVol(v);                       // áp dụng liên tục lúc kéo, chưa ghi đĩa
                if (getMuted()) setMuted(false);
                RefreshSound(false);
            };
            slider.Released += SettingsService.Save;
            row.button.onClick.AddListener(() =>
            {
                bool muted = getMuted();
                if (muted && getVol() == 0) setVol(60);   // mở lại mà số cũ là 0 → 60
                setMuted(!muted);
                RefreshSound(false);
            });
        }

        private void ApplyContext()
        {
            tabButtons[(int)Tab.Account].gameObject.SetActive(!inGame);
            menuFooter.SetActive(!inGame);
            // Đang ở màn Hướng dẫn bắt buộc, chưa thắng hết: không có lối về màn hình chính.
            leaveButton.gameObject.SetActive(inGame && !Coinpybara.Tutorial.TutorialManager.LeaveLocked);
            tutorialRow.SetActive(!inGame);
            feedbackRow.SetActive(!inGame);
            accountDot.SetActive(!inGame && GameServices.Account.IsGuest);
        }

        private void CloseDialogs()
        {
            renameDialog.Hide();
            feedbackDialog.Hide();
            languageDialog.Hide();
            confirmDialog.Hide();
            linkEmailDialog.Hide();
            toast.Hide();
        }

        private void ShowTab(Tab t)
        {
            tab = t;
            for (int i = 0; i < pages.Length; i++)
            {
                bool on = i == (int)t;
                pages[i].SetActive(on);
                tabOn[i].enabled = on;
                tabOff[i].enabled = !on;
                tabIcons[i].color = on ? tabOnInk : tabOffInk;
                tabLabels[i].fontSharedMaterial = on ? tabOnMaterial : tabOffMaterial;
                tabLabels[i].color = on ? tabOnInk : tabOffInk;
                tabRects[i].anchoredPosition = tabHome[i] + (on ? new Vector2(tabShift, 0f) : Vector2.zero);
            }
            switch (t)
            {
                case Tab.Sound: RefreshSound(false); break;
                case Tab.Graphics: RefreshGraphics(); break;
                case Tab.General: RefreshGeneral(false); break;
                case Tab.Account: RefreshAccount(); break;
            }
        }

        // ============================================================
        //  HIỆN GIÁ TRỊ
        // ============================================================

        private void RefreshSound(bool animate)
        {
            ShowVolume(musicRow, musicSlider, SettingsService.MusicVolume, SettingsService.MusicMuted);
            ShowVolume(sfxRow, sfxSlider, SettingsService.SfxVolume, SettingsService.SfxMuted);
            bool vib = SettingsService.Vibrate;
            vibrateRow.SetOn(vib);
            vibrateSwitch.Set(vib, animate);
        }

        /// <summary>Đang tắt tiếng: thanh hiện như bằng 0 (ray rỗng, số "0", núm xám). Về 0 thì icon cũng gạch chéo.</summary>
        private static void ShowVolume(SettingsRow row, SettingsSlider slider, int volume, bool muted)
        {
            int shown = muted ? 0 : volume;
            slider.Show(shown);
            row.SetOn(shown > 0);
        }

        private void RefreshGraphics()
        {
            int q = SettingsService.Quality;
            qualitySegment.Set(q);
            qualitySub.text = QualitySubs[q];
            fpsSegment.Set(Array.IndexOf(FrameRates, SettingsService.FrameRate));
        }

        private void RefreshGeneral() => RefreshGeneral(false);

        private void RefreshGeneral(bool animate)
        {
            languageText.text = SettingsService.CurrentLanguage.name;
            bool on = SettingsService.Notifications;
            notifyRow.SetOn(on);
            notifySwitch.Set(on, animate);
        }

        private void RefreshAccount()
        {
            var acc = GameServices.Account;
            nameText.text = acc.DisplayName;
            idText.text = "ID: " + acc.PlayerId;
            bool guest = acc.IsGuest;
            guestTag.SetActive(guest);
            accountDot.SetActive(guest && !inGame);
            logoutSub.text = guest ? "Tài khoản khách: đăng xuất là mất toàn bộ dữ liệu" : "Lần sau cần đăng nhập lại mới vào được game";
            linkCard.Refresh();
        }

        // ============================================================

        /// <summary>
        /// Đăng xuất / Xoá tài khoản → về scene Loading (không còn phiên nên rơi vào màn Đăng nhập), mang theo
        /// thông báo nhanh qua <see cref="Coinpybara.Login.LoginScreen.PendingToast"/>.
        /// Xoá (kể cả Đăng xuất của khách): máy chủ xoá hộ (Đợt 4) — lỗi thì ở lại, không xoá gì, báo đúng lỗi.
        /// </summary>
        private void LeaveToLoading(bool deleteAccount, string message)
        {
            if (!deleteAccount)
            {
                // Gửi nốt thay đổi chưa lưu lên máy chủ (CloudSave) rồi mới đăng xuất — hết phiên thì không gửi được nữa.
                CloudSave.FlushThen(() =>
                {
                    GameServices.Account.Logout();
                    GoLoading(message);
                });
                return;
            }
            GameServices.Account.DeleteAccount(r =>
            {
                if (this == null) return;
                switch (r.status)
                {
                    case AuthStatus.Ok:
                        GoLoading(message);
                        break;
                    case AuthStatus.Offline:
                        toast.Show(AuthText.OfflineText);
                        break;
                    case AuthStatus.TooManyAttempts:
                        toast.Show(AuthText.TooManyText);
                        break;
                    case AuthStatus.Failed:
                        toast.Show(AuthText.FailedText);   // đã log ở FirebaseAccountService
                        break;
                    default:
                        Debug.LogError($"[SettingsPopup] DeleteAccount trả {r.status} — chưa có câu báo riêng, báo câu chung.");
                        toast.Show(AuthText.FailedText);
                        break;
                }
            });
        }

        private void GoLoading(string message)
        {
            SessionLink.Stop();   // đã đăng xuất / xoá tài khoản: thôi giữ phiên máy
            Coinpybara.Login.LoginScreen.PendingToast = message;
            SceneManager.LoadScene(loadingScene);
        }
    }
}
