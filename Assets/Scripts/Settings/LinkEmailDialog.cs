using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Coinpybara.Account;
using Coinpybara.Login;
using Coinpybara.UI;

namespace Coinpybara.Settings
{
    /// <summary>
    /// Hộp THÊM EMAIL 760 rộng (HANDOFF Đăng nhập mục 8.4). Bước 1: email + mật khẩu + điều kiện → TIẾP TỤC (gắn email vào
    /// tài khoản, Firebase gửi thư xác minh). Bước 2: XÁC MINH EMAIL — "mở thư và bấm link" (Firebase dùng link, không
    /// dùng mã 6 số), Gửi lại thư → XÁC MINH. Email đã gắn từ bước 1: đóng hộp ở bước 2 vẫn tính là đã liên kết.
    /// Bàn phím ảo mở thì panel dính mép trên, ẩn câu mô tả (cách A, mục 4.5).
    /// </summary>
    public class LinkEmailDialog : MonoBehaviour
    {
        public GameObject root;
        public RectTransform panel;
        public TextMeshProUGUI title;

        [Header("Buoc 1")]
        public GameObject step1;
        public GameObject step1Description;
        public InputBox emailBox;
        public PasswordField password;
        public PasswordChecks checks;

        [Header("Buoc 2")]
        public GameObject step2;
        public TextMeshProUGUI description;
        public ResendRow resend;

        [Header("Chung")]
        public TextMeshProUGUI message;
        public Button cancelButton;
        public ActionButton submitButton;

        public SettingsToast toast;

        /// <summary>Đã gắn và xác minh email (bấm XÁC MINH ở bước 2 thành công).</summary>
        public event Action Linked;
        /// <summary>Đã gắn email nhưng đóng hộp khi chưa xác minh.</summary>
        public event Action Attached;

        private bool busy;
        private string address;

        public bool IsOpen => root.activeSelf;

        private void Awake()
        {
            cancelButton.onClick.AddListener(Close);
            submitButton.button.onClick.AddListener(Submit);
            resend.link.onClick.AddListener(Resend);
            emailBox.input.onValueChanged.AddListener(_ => { ClearErrors(); Refresh(); });
            password.box.input.onValueChanged.AddListener(_ => { ClearErrors(); Refresh(); });
        }

        public void Show()
        {
            busy = false;
            PasswordField.ResetVisibility();
            emailBox.Set(string.Empty);
            password.box.Set(string.Empty);
            root.SetActive(true);
            ShowStep(1);
        }

        public void Hide() => root.SetActive(false);

        /// <summary>Đóng như nút Huỷ: đang ở bước 2 thì email đã gắn → báo <see cref="Attached"/>.</summary>
        private void Close()
        {
            bool attached = step2.activeSelf;
            Hide();
            // Email đã gắn nhưng chưa xác minh: chưa tính là liên kết xong, chưa có quà (gửi khi xác minh).
            if (attached) Attached?.Invoke();
        }

        private void ShowStep(int s)
        {
            step1.SetActive(s == 1);
            step2.SetActive(s == 2);
            title.text = s == 1 ? "THÊM EMAIL" : "XÁC MINH EMAIL";
            submitButton.label.text = s == 1 ? "TIẾP TỤC" : "XÁC MINH";
            ClearErrors();
            Refresh();
            LayoutRebuilder.ForceRebuildLayoutImmediate(panel);
        }

        private void ClearErrors()
        {
            message.text = string.Empty;
            emailBox.SetError(false);
            password.box.SetError(false);
        }

        private void Refresh()
        {
            checks.Show(password.box.Text);
            bool dim = step1.activeSelf && (emailBox.Text.Trim().Length == 0 || !PasswordRules.Ok(password.box.Text));
            submitButton.SetDim(dim);
        }

        private void Update()
        {
            if (!root.activeSelf) return;
            if (step2.activeSelf) resend.Tick();
            bool kb = TouchScreenKeyboard.isSupported && TouchScreenKeyboard.visible;
            var pivot = kb ? new Vector2(0.5f, 1f) : new Vector2(0.5f, 0.5f);
            if (panel.pivot != pivot)
            {
                panel.anchorMin = panel.anchorMax = panel.pivot = pivot;
                panel.anchoredPosition = kb ? new Vector2(0f, -12f) : Vector2.zero;
                step1Description.SetActive(!kb);
            }
        }

        private void Submit()
        {
            if (busy) return;
            if (step1.activeSelf)
            {
                string e = emailBox.Text.Trim();
                string pw = password.box.Text;
                if (!AuthText.IsEmail(e)) { Error(AuthText.BadEmailText); emailBox.SetError(true); return; }
                if (!PasswordRules.Ok(pw)) { Error(PasswordRules.NotOkMessage); password.box.SetError(true); return; }
                Run("ĐANG GỬI…", cb => GameServices.Account.LinkEmail(e, pw, cb), r =>
                {
                    if (r.status == AuthStatus.EmailTaken)
                    {
                        Error("Email này đã thuộc một tài khoản Coinpybara khác");
                        emailBox.SetError(true);
                        return;
                    }
                    if (r.status == AuthStatus.WrongCredentials)   // Firebase từ chối email (InvalidEmail)
                    {
                        Error(AuthText.BadEmailText);
                        emailBox.SetError(true);
                        return;
                    }
                    if (!r.Ok) { CommonError("LinkEmail", r.status); return; }
                    address = e;
                    description.text = "Mở thư gửi tới <color=#1E3A5F><b>" + AuthText.Mask(e) + "</b></color> và bấm link xác minh, rồi bấm XÁC MINH.";
                    resend.Restart();
                    ShowStep(2);
                    toast.Show("Đã gửi thư xác minh tới " + AuthText.Mask(e));
                });
                return;
            }

            Run("ĐANG KIỂM TRA…", cb => GameServices.Account.CheckEmailVerified(cb), r =>
            {
                if (r.Ok)
                {
                    Hide();
                    Linked?.Invoke();
                    return;
                }
                if (r.status == AuthStatus.EmailUnverified) Error("Email chưa được xác minh. Mở thư và bấm link trước nhé");
                else CommonError("CheckEmailVerified", r.status);
            });
        }

        private void Resend()
        {
            if (busy || !resend.Ready) return;
            Run(null, cb => GameServices.Account.ResendVerification(cb), r =>
            {
                if (!r.Ok) { CommonError("ResendVerification", r.status); return; }
                ClearErrors();
                resend.Restart();
                toast.Show("Đã gửi lại thư tới " + AuthText.Mask(address));
            });
        }

        /// <summary>Lỗi chung của các bước (Đợt 4: báo đúng từng lỗi, lỗi lạ vẫn có câu chung + log).</summary>
        private void CommonError(string what, AuthStatus status)
        {
            switch (status)
            {
                case AuthStatus.TooManyAttempts:
                    Error(AuthText.TooManyText);
                    break;
                case AuthStatus.SessionExpired:
                case AuthStatus.WrongCredentials:   // bước 2: tài khoản không còn (UserNotFound)
                    // Đóng như nút Huỷ (email đã gắn ở bước 1 thì thẻ liên kết vẫn làm mới), rồi báo.
                    Close();
                    toast.Show(AuthText.SessionExpiredText);
                    break;
                default:
                    Debug.LogError($"[LinkEmail] {what} trả {status} — chưa có câu báo riêng, báo câu chung.");
                    toast.Show(AuthText.FailedText);
                    break;
            }
        }

        /// <summary>
        /// Gửi lệnh: khoá nút, đổi chữ; mất mạng thì hộp MẤT KẾT NỐI (THỬ LẠI chạy lại lệnh này); tài khoản bị khoá thì hộp
        /// TÀI KHOẢN BỊ KHOÁ rồi về màn Loading (như SessionLostWatcher).
        /// </summary>
        private void Run(string busyText, Action<Action<AuthResult>> call, Action<AuthResult> handle, bool isRetry = false)
        {
            if (busy) return;
            busy = true;
            string idle = submitButton.label.text;
            if (busyText != null) submitButton.label.text = busyText;
            call(r =>
            {
                busy = false;
                if (this == null) return;
                if (busyText != null && submitButton.label.text == busyText) submitButton.label.text = idle;
                if (r.status == AuthStatus.Offline)
                {
                    var box = NoticeDialog.Instance;
                    if (box == null) return;
                    box.ShowOffline(() => Run(busyText, call, handle, true));
                    if (isRetry) box.Toast("Vẫn chưa có mạng");
                    return;
                }
                if (r.status == AuthStatus.Banned)
                {
                    Hide();
                    SessionLostWatcher.ShowBanned(r.until);
                    return;
                }
                if (r.status == AuthStatus.Failed) { toast.Show(AuthText.FailedText); return; }
                handle(r);
            });
        }

        private void Error(string text)
        {
            message.text = text;
            message.color = MessageColors.Error;
        }
    }
}
