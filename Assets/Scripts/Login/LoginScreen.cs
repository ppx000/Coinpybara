using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Coinpybara.Account;
using Coinpybara.Settings;
using Coinpybara.UI;

namespace Coinpybara.Login
{
    /// <summary>Đăng nhập xong thì vào đâu (HANDOFF Đăng nhập mục 3.1).</summary>
    public enum LoginDestination { MainMenu, Tutorial }

    /// <summary>
    /// Panel Đăng nhập trong scene Loading (HANDOFF Đăng nhập mục 3.1, 4, 5, 10): 6 màn (chọn cách, Email, Đăng ký,
    /// Xác minh, Quên mật khẩu 2 bước, Đặt tên), nút Quay lại + Back của Android, dải mất mạng, thông báo nhanh,
    /// logo trượt lên, né bàn phím ảo (cách A). Mọi lệnh máy chủ đi qua <see cref="Run"/>: khoá nút gửi khác,
    /// mất mạng thì hộp MẤT KẾT NỐI (THỬ LẠI chạy lại đúng lệnh), bảo trì / cập nhật / khoá thì hộp tương ứng.
    /// Dựng bằng Coinpybara ▸ Dựng màn Loading + Đăng nhập (LoginBuilder) — đừng chỉnh tay.
    /// </summary>
    public class LoginScreen : MonoBehaviour
    {
        /// <summary>Thông báo nhanh mang qua scene (Đăng xuất / Xoá tài khoản ở Cài đặt → về Loading).</summary>
        public static string PendingToast;

        [Header("Khung")]
        public CanvasGroup group;
        [Tooltip("Lop toi rgba(10,20,46,0.30) phu nen khi khong o Loading")]
        public CanvasGroup scrim;
        public RectTransform logo;
        [Tooltip("Vung panel: tren 196, duoi 13; ban phim mo thi tren 12, day cach ban phim")]
        public RectTransform zone;
        public RectTransform panel;
        public VerticalLayoutGroup panelLayout;
        public GameObject backButtonGo;
        public Button backButton;
        public GameObject helpLink;
        public Button helpButton;
        public GameObject offlineStrip;
        public SettingsToast toast;

        [Header("Man")]
        public LoginHubView hub;
        public EmailLoginView email;
        public RegisterView register;
        public VerifyView verify;
        public ForgotView forgot;
        public ProfileView profile;

        [Header("Logo")]
        public float logoTop = 14f;
        public float logoWidth = 420f;
        public float logoSeconds = 0.5f;

        [Header("Ban phim")]
        public float zoneTop = 196f;
        public float zoneBottom = 13f;
        public float keyboardZoneTop = 12f;
        [Tooltip("Do duoc 0 khi ban phim dang hien (mot so may Android) thi coi nhu chiem ngan nay chieu cao man hinh")]
        public float keyboardFallback = 0.47f;

        /// <summary>Đăng nhập xong — LoadingScreenController nạp scene đích.</summary>
        public event Action<LoginDestination> Finished;

        public bool Busy { get; private set; }
        public LoginView Current { get; private set; }

        private LoginView[] views;
        private bool keyboardOpen;
        private Canvas canvas;
        private Coroutine popRoutine;

        private static IAccountService Account => GameServices.Account;

        private void Awake()
        {
            canvas = GetComponentInParent<Canvas>().rootCanvas;
            views = new LoginView[] { hub, email, register, verify, forgot, profile };
            foreach (var v in views)
            {
                v.Bind(this);
                v.gameObject.SetActive(false);
            }
            backButton.onClick.AddListener(() => { if (Current != null && !Busy) Current.Back(); });
            helpButton.onClick.AddListener(() => LegalLinks.Open(LegalLinks.SupportUrl, "trang Hỗ trợ"));
        }

        // ============================================================
        //  MỞ / VÀO GAME
        // ============================================================

        /// <summary>
        /// Hiện màn Đăng nhập: logo trượt từ <paramref name="loadingLogo"/> (logo của màn Loading, ẩn đi) lên vị trí
        /// đăng nhập trong <see cref="logoSeconds"/>, rồi panel hiện ra ở màn chọn cách (hoặc Đặt tên nếu phiên
        /// còn mà chưa có tên).
        /// </summary>
        public void Open(RectTransform loadingLogo, AuthResult resume)
        {
            gameObject.SetActive(true);
            PasswordField.ResetVisibility();
            StartCoroutine(OpenRoutine(loadingLogo, resume));
        }

        private IEnumerator OpenRoutine(RectTransform loadingLogo, AuthResult resume)
        {
            panel.gameObject.SetActive(false);
            helpLink.SetActive(false);
            backButtonGo.SetActive(false);

            // Logo: bắt đầu đúng chỗ logo Loading (khác Canvas → đổi qua toạ độ màn hình).
            var target = TargetLogoRect();
            var start = target;
            if (loadingLogo != null)
            {
                start = ScreenRectIn(loadingLogo, (RectTransform)logo.parent);
                loadingLogo.gameObject.SetActive(false);
            }
            logo.gameObject.SetActive(true);
            for (float t = 0f; t < logoSeconds; t += Time.unscaledDeltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / logoSeconds);
                SetRect(logo, new Rect(Vector2.Lerp(start.position, target.position, k), Vector2.Lerp(start.size, target.size, k)));
                scrim.alpha = k;
                yield return null;
            }
            SetRect(logo, target);
            scrim.alpha = 1f;

            panel.gameObject.SetActive(true);
            if (resume.status == AuthStatus.EmailUnverified) ToVerify(resume.email, register);
            else if (Account.HasSession && Account.NeedsProfile) ToProfile(Account.SuggestedName);   // K7: điền sẵn tên Google / Facebook
            else if (resume.status == AuthStatus.SessionExpired && !string.IsNullOrEmpty(resume.email))
                // Khách vừa gắn email mà chưa kịp đăng nhập lại (rà lỗi 02/12 #7): tài khoản giờ đăng nhập bằng email đó.
                ToHub("Tài khoản đã gắn email " + resume.email + ". Hãy đăng nhập bằng email này nhé.");
            else ToHub(resume.status == AuthStatus.SessionExpired ? "Phiên đăng nhập đã hết hạn. Hãy đăng nhập lại nhé." : null);

            if (!string.IsNullOrEmpty(PendingToast))
            {
                Toast(PendingToast);
                PendingToast = null;
            }
        }

        /// <summary>Đăng nhập xong: ẩn panel, báo LoadingScreenController.</summary>
        public void EnterGame(LoginDestination dest)
        {
            ShowView(null);
            panel.gameObject.SetActive(false);
            helpLink.SetActive(false);
            offlineStrip.SetActive(false);
            logo.gameObject.SetActive(false);
            scrim.alpha = 0f;
            Finished?.Invoke(dest);
        }

        public void EnterMainWelcome()
        {
            Toast("Chào mừng trở lại, " + Account.DisplayName + "!");
            EnterGame(LoginDestination.MainMenu);
        }

        // ============================================================
        //  CHUYỂN MÀN
        // ============================================================

        public void ToHub(string banner = null)
        {
            hub.SetBanner(banner);
            ShowView(hub);
        }

        public void ToEmail(string prefillEmail, bool clearPassword = true)
        {
            email.Prefill(prefillEmail, clearPassword);
            ShowView(email);
        }

        public void ToRegister(string prefillEmail)
        {
            register.Prefill(prefillEmail);
            ShowView(register);
        }

        public void ToVerify(string emailAddress, LoginView from)
        {
            verify.Begin(emailAddress, from);
            ShowView(verify);
        }

        public void ToForgot(string prefillEmail)
        {
            forgot.Begin(prefillEmail);
            ShowView(forgot);
        }

        /// <summary>Đặt tên lần đầu. <paramref name="suggested"/> = tên nhà cung cấp trả về (hợp lệ thì điền sẵn).</summary>
        public void ToProfile(string suggested)
        {
            profile.Begin(suggested);
            ShowView(profile);
        }

        /// <summary>Email đang gõ ở các màn Email / Đăng ký / Quên mật khẩu — giữ khi đi qua lại (mục 10).</summary>
        public string SharedEmail { get; set; } = string.Empty;

        private void ShowView(LoginView v)
        {
            foreach (var x in views) if (x != v && x.gameObject.activeSelf) x.gameObject.SetActive(false);
            Current = v;
            helpLink.SetActive(v == hub);
            backButtonGo.SetActive(v != null && v.hasBack && !keyboardOpen);
            if (v == null) return;
            v.gameObject.SetActive(true);
            v.SetKeyboard(keyboardOpen);
            v.OnShow();
            Coinpybara.Analytics.GameAnalytics.Screen(AnalyticsName(v));
            if (popRoutine != null) StopCoroutine(popRoutine);
            popRoutine = StartCoroutine(Pop(v));
        }

        /// <summary>Tên màn cho thống kê (screen_view): màn chọn cách đăng nhập là "login", màn Đặt tên là "name_entry".</summary>
        private string AnalyticsName(LoginView v)
        {
            if (v == hub) return "login";
            if (v == email) return "login_email";
            if (v == register) return "login_register";
            if (v == verify) return "login_verify";
            if (v == forgot) return "login_forgot";
            if (v == profile) return "name_entry";
            return "login_other";
        }

        /// <summary>Nội dung nảy nhẹ: mờ → rõ, trượt lên 18 px, 0,28 s (mục 4.1).</summary>
        private IEnumerator Pop(LoginView v)
        {
            var cg = v.GetComponent<CanvasGroup>();
            var rt = (RectTransform)v.transform;
            if (cg == null) yield break;
            LayoutRebuilder.ForceRebuildLayoutImmediate(panel);
            Vector2 home = rt.anchoredPosition;
            const float dur = 0.28f;
            for (float t = 0f; t < dur; t += Time.unscaledDeltaTime)
            {
                float k = 1f - (1f - t / dur) * (1f - t / dur);
                cg.alpha = k;
                rt.anchoredPosition = home + new Vector2(0f, -18f * (1f - k));
                yield return null;
            }
            cg.alpha = 1f;
            rt.anchoredPosition = home;
            popRoutine = null;
        }

        // ============================================================
        //  LỆNH MÁY CHỦ
        // ============================================================

        /// <summary>
        /// Gửi một lệnh: đang chờ thì <paramref name="label"/> đổi thành <paramref name="busyText"/>, mọi nút gửi khác
        /// không nhận bấm (ô nhập vẫn gõ được). Offline → hộp MẤT KẾT NỐI, THỬ LẠI chạy lại đúng lệnh này.
        /// Bảo trì / cập nhật / bị khoá / không khởi động được Firebase → hộp tương ứng. Còn lại → <paramref name="handle"/>.
        /// Mỗi màn tự báo lỗi biết trước của nó; lỗi lạ dùng <see cref="UnexpectedError"/> (Đợt 4: không bao giờ im lặng).
        /// </summary>
        public void Run(TextMeshProUGUI label, string busyText, Action<Action<AuthResult>> call, Action<AuthResult> handle,
                        bool isRetry = false)
        {
            if (Busy) return;
            Busy = true;
            string idle = label != null ? label.text : null;
            if (label != null) label.text = busyText;
            call(r =>
            {
                Busy = false;
                if (label != null && label.text == busyText) label.text = idle;
                if (this == null) return;
                var box = NoticeDialog.Instance;
                switch (r.status)
                {
                    case AuthStatus.Offline:
                        if (box == null) return;
                        box.ShowOffline(() => Run(label, busyText, call, handle, true));
                        if (isRetry) box.Toast("Vẫn chưa có mạng");
                        return;
                    case AuthStatus.Maintenance:
                        if (box != null) box.ShowMaintenance(r.until, () => Run(label, busyText, call, handle, true));
                        return;
                    case AuthStatus.UpdateRequired:
                        if (box != null) box.ShowUpdate();
                        return;
                    case AuthStatus.Banned:
                        // Đăng nhập hỏng → chưa có ID: ghi cách đăng nhập + email (rà lỗi 02/12 #8).
                        if (box != null) box.ShowBanned(r.bannedWho ?? (Account.HasSession ? "ID " + Account.PlayerId : null),
                                                        r.until, SupportEmail(), () => ToHub());
                        return;
                    case AuthStatus.ServiceUnavailable:
                        // Không khởi động được Firebase (Đợt 4): cùng hộp với màn Loading, THỬ LẠI khởi động lại rồi chạy lại lệnh.
                        if (box != null) box.ShowServiceUnavailable(() => Run(label, busyText, call, handle, true));
                        return;
                    case AuthStatus.Failed:
                        Toast(AuthText.FailedText);
                        return;
                }
                handle(r);
            });
        }

        public static string SupportEmail()
        {
            // Máy chủ báo qua GET /v1/health (biến SUPPORT_EMAIL — 02/12/2026). Rỗng = chưa đặt, hộp bỏ câu email.
            return Coinpybara.Net.ServerStatus.SupportEmail;
        }

        public void Toast(string message)
        {
            if (toast != null) toast.Show(message);
        }

        /// <summary>Kết quả màn <paramref name="where"/> chưa lường trước: ghi log VÀ báo câu chung (Đợt 4 — màn hình không im lặng).</summary>
        public void UnexpectedError(string where, AuthStatus status)
        {
            Debug.LogError($"[Login] {where} trả {status} — chưa có câu báo riêng, báo câu chung.");
            Toast(AuthText.FailedText);
        }

        // ============================================================
        //  MỖI KHUNG: Back Android, dải mất mạng, bàn phím ảo
        // ============================================================

        private void Update()
        {
            bool panelShown = Current != null;
            bool noNet = panelShown && Application.internetReachability == NetworkReachability.NotReachable;
            if (offlineStrip.activeSelf != noNet) offlineStrip.SetActive(noNet);

            // Back của Android làm như nút Quay lại; ở màn chọn cách và màn Đặt tên thì bỏ qua (mục 4.1).
            if (Input.GetKeyDown(KeyCode.Escape) && panelShown && !Busy)
            {
                var box = NoticeDialog.Instance;
                if (box == null || !box.IsOpen)
                    if (Current.hasBack) Current.Back();
            }

            UpdateKeyboard();
        }

        private void UpdateKeyboard()
        {
            bool open = Current != null && TouchScreenKeyboard.isSupported && TouchScreenKeyboard.visible && InputFocused();
            float px = 0f;
            if (open)
            {
                px = TouchScreenKeyboard.area.height;
                if (px <= 0f) px = Screen.height * keyboardFallback;
            }
            if (open != keyboardOpen)
            {
                keyboardOpen = open;
                foreach (var v in views) v.SetKeyboard(open);
                backButtonGo.SetActive(Current != null && Current.hasBack && !open);
                StopCoroutine(nameof(FadeLogo));
                StartCoroutine(nameof(FadeLogo), open ? 0f : 1f);
                panelLayout.padding.top = open ? 22 : 30;
                panelLayout.padding.bottom = open ? 26 : 36;
                panel.anchorMin = panel.anchorMax = panel.pivot = open ? new Vector2(0.5f, 1f) : new Vector2(0.5f, 0.5f);
                panel.anchoredPosition = Vector2.zero;
            }
            float scale = canvas != null ? canvas.scaleFactor : 1f;
            float bottom = open ? px / scale : zoneBottom;
            zone.offsetMin = new Vector2(zone.offsetMin.x, bottom);
            zone.offsetMax = new Vector2(zone.offsetMax.x, -(open ? keyboardZoneTop : zoneTop));
            if (open) LayoutRebuilder.MarkLayoutForRebuild(panel);
        }

        private IEnumerator FadeLogo(float to)
        {
            var cg = logo.GetComponent<CanvasGroup>();
            if (cg == null) yield break;
            float from = cg.alpha;
            for (float t = 0f; t < 0.2f; t += Time.unscaledDeltaTime)
            {
                cg.alpha = Mathf.Lerp(from, to, t / 0.2f);
                yield return null;
            }
            cg.alpha = to;
        }

        private static bool InputFocused()
        {
            var es = EventSystem.current;
            if (es == null || es.currentSelectedGameObject == null) return false;
            var f = es.currentSelectedGameObject.GetComponent<TMP_InputField>();
            return f != null && f.isFocused;
        }

        // ============================================================
        //  TOẠ ĐỘ LOGO
        // ============================================================

        /// <summary>Vị trí đăng nhập: giữa trên, cách mép trên <see cref="logoTop"/>, rộng <see cref="logoWidth"/>.</summary>
        private Rect TargetLogoRect()
        {
            var parent = (RectTransform)logo.parent;
            var img = logo.GetComponent<Image>();
            float aspect = img != null && img.sprite != null ? img.sprite.rect.height / img.sprite.rect.width : 0.43f;
            float h = logoWidth * aspect;
            Rect pr = parent.rect;
            return new Rect(-logoWidth * 0.5f, pr.yMax - logoTop - h, logoWidth, h);
        }

        /// <summary>Hình chữ nhật của <paramref name="src"/> (Canvas khác) trong toạ độ local của <paramref name="dst"/>.</summary>
        private static Rect ScreenRectIn(RectTransform src, RectTransform dst)
        {
            var corners = new Vector3[4];
            src.GetWorldCorners(corners);
            var srcCanvas = src.GetComponentInParent<Canvas>().rootCanvas;
            Camera srcCam = srcCanvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : srcCanvas.worldCamera;
            var dstCanvas = dst.GetComponentInParent<Canvas>().rootCanvas;
            Camera dstCam = dstCanvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : dstCanvas.worldCamera;
            Vector2 a = RectTransformUtility.WorldToScreenPoint(srcCam, corners[0]);
            Vector2 b = RectTransformUtility.WorldToScreenPoint(srcCam, corners[2]);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(dst, a, dstCam, out var la);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(dst, b, dstCam, out var lb);
            return Rect.MinMaxRect(la.x, la.y, lb.x, lb.y);
        }

        /// <summary>Đặt logo (neo giữa cha, pivot giữa) theo hình chữ nhật local của cha.</summary>
        private static void SetRect(RectTransform rt, Rect r)
        {
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = r.size;
            rt.anchoredPosition = r.center;
        }
    }
}
