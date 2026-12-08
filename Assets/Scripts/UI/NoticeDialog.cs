using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Coinpybara.Account;

namespace Coinpybara.UI
{
    /// <summary>
    /// Hộp báo có vòng icon, 1–2 nút (HANDOFF Đăng nhập mục 4.4 + 6), dùng ở màn Đăng nhập, màn hình chính và trong ván.
    /// Prefab Assets/Resources/UI/NoticeDialog.prefab (Canvas riêng, sort <see cref="SortOrder"/> — trên mọi thứ),
    /// dựng bằng Coinpybara ▸ Dựng hộp báo. Mỗi scene tạo một bản khi cần (<see cref="Instance"/>).
    /// </summary>
    public class NoticeDialog : MonoBehaviour
    {
        public const string ResourcePath = "UI/NoticeDialog";
        public const int SortOrder = 900;

        public enum Icon { WifiOff, Wrench, Download, Lock, Devices, User, Cloud }
        public enum Style { Blue, Green, Gray, Red }

        public struct ButtonSpec
        {
            public string label;
            public Style style;
            public Action action;
            /// <summary>false = bấm xong hộp vẫn mở (CẬP NHẬT).</summary>
            public bool keepOpen;
        }

        [Header("Tham chieu")]
        public GameObject root;
        public RectTransform panel;
        public Image iconCircle;
        public Image iconGlyph;
        public TextMeshProUGUI title;
        public TextMeshProUGUI body;
        public Button[] buttons = new Button[2];
        public Image[] buttonBackgrounds = new Image[2];
        public TextMeshProUGUI[] buttonLabels = new TextMeshProUGUI[2];

        [Header("Hinh — theo thu tu enum Icon / Style")]
        public Sprite[] icons = new Sprite[7];
        public Sprite[] buttonSprites = new Sprite[4];

        [Header("Thong bao nhanh (Vẫn chưa có mạng…)")]
        public GameObject toastPill;
        public TextMeshProUGUI toastText;

        private readonly ButtonSpec[] specs = new ButtonSpec[2];
        private Coroutine toastRoutine;

        private static NoticeDialog instance;

        /// <summary>Bản của scene hiện tại (tạo từ Resources lần đầu). Null nếu chưa dựng prefab (đã báo lỗi).</summary>
        public static NoticeDialog Instance
        {
            get
            {
                if (instance != null) return instance;
                var prefab = Resources.Load<NoticeDialog>(ResourcePath);
                if (prefab == null)
                {
                    Debug.LogError($"[NoticeDialog] Chưa có Assets/Resources/{ResourcePath}.prefab — chạy Coinpybara ▸ Dựng hộp báo.");
                    return null;
                }
                instance = Instantiate(prefab);
                instance.name = "NoticeDialog";
                instance.root.SetActive(false);
                if (instance.toastPill != null) instance.toastPill.SetActive(false);
                return instance;
            }
        }

        public bool IsOpen => root.activeSelf;

        private void Awake()
        {
            for (int i = 0; i < buttons.Length; i++)
            {
                int k = i;
                buttons[i].onClick.AddListener(() => Press(k));
            }
        }

        private void OnDestroy()
        {
            if (instance == this) instance = null;
        }

        public void Show(Icon icon, Color circle, string titleText, string bodyText, params ButtonSpec[] btns)
        {
            iconCircle.color = circle;
            iconGlyph.sprite = icons[(int)icon];
            title.text = titleText;
            body.text = bodyText;
            for (int i = 0; i < buttons.Length; i++)
            {
                bool on = i < btns.Length;
                buttons[i].gameObject.SetActive(on);
                if (!on) continue;
                specs[i] = btns[i];
                buttonLabels[i].text = btns[i].label;
                buttonBackgrounds[i].sprite = buttonSprites[(int)btns[i].style];
            }
            root.SetActive(true);
            LayoutRebuilder.ForceRebuildLayoutImmediate(panel);
        }

        public void Hide() => root.SetActive(false);

        public void Toast(string message)
        {
            if (toastPill == null) return;
            if (toastRoutine != null) StopCoroutine(toastRoutine);
            toastText.text = message;
            toastPill.SetActive(true);
            toastRoutine = StartCoroutine(HideToast());
        }

        private IEnumerator HideToast()
        {
            yield return new WaitForSecondsRealtime(2f);
            toastPill.SetActive(false);
            toastRoutine = null;
        }

        private void Press(int i)
        {
            var s = specs[i];
            if (!s.keepOpen) Hide();
            s.action?.Invoke();
        }

        // ============================================================
        //  CÁC HỘP CỦA MỤC 6
        // ============================================================

        public static ButtonSpec B(string label, Style style, Action action, bool keepOpen = false)
            => new ButtonSpec { label = label, style = style, action = action, keepOpen = keepOpen };

        private static Color C(uint rgb) => new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);

        /// <summary>MẤT KẾT NỐI. THỬ LẠI chạy lại đúng lệnh vừa bấm (<paramref name="retry"/>).</summary>
        public void ShowOffline(Action retry)
            => Show(Icon.WifiOff, C(0x8FA4BC), "MẤT KẾT NỐI",
                    "Vui lòng kiểm tra kết nối mạng rồi thử lại.",
                    B("THỬ LẠI", Style.Blue, retry));

        /// <summary>
        /// Không khởi động được dịch vụ đăng nhập (Firebase — <see cref="AuthStatus.ServiceUnavailable"/>, Đợt 4, 30/11/2026).
        /// THỬ LẠI khởi động lại Firebase rồi chạy lại lệnh. Cùng prefab, không cần dựng lại hộp báo.
        /// </summary>
        public void ShowServiceUnavailable(Action retry)
            => Show(Icon.Download, C(0xFFB12E), "ĐĂNG NHẬP THẤT BẠI", AuthText.ServiceUnavailableText,
                    B("THỬ LẠI", Style.Blue, retry));

        public void ShowMaintenance(string until, Action retry)
            => Show(Icon.Wrench, C(0xFFB12E), "MÁY CHỦ ĐANG BẢO TRÌ",
                    "Dự kiến hoàn tất lúc " + until + ".",
                    B("THỬ LẠI", Style.Blue, retry));

        /// <summary>CÓ BẢN MỚI — hộp không đóng, CẬP NHẬT mở trang game trên cửa hàng.</summary>
        public void ShowUpdate()
            => Show(Icon.Download, C(0x4FC896), "CÓ BẢN MỚI",
                    "Vui lòng cập nhật trò chơi lên phiên bản mới nhất.",
                    B("CẬP NHẬT", Style.Green, () => LegalLinks.Open(LegalLinks.StoreUrl, "trang game trên cửa hàng"), keepOpen: true));

        /// <summary>
        /// TÀI KHOẢN BỊ KHOÁ. <paramref name="who"/>: "ID 1234-5678", hoặc cách đăng nhập + email khi chưa có ID ("Google
        /// an@gmail.com" — rà lỗi 02/12 #8); rỗng = "của bạn". <paramref name="until"/> rỗng = không ghi "tới …" (tài khoản bị khoá
        /// trên Firebase không có ngày); <paramref name="supportEmail"/> không còn dùng (user chốt 06/12/2026: bỏ câu "Cần hỗ trợ, gửi email tới …").
        /// </summary>
        public void ShowBanned(string who, string until, string supportEmail, Action ok)
        {
            bool known = !string.IsNullOrEmpty(who);
            Show(Icon.Lock, C(0xF25C5C), "TÀI KHOẢN BỊ KHOÁ",
                 "Tài khoản " + (known ? who : "của bạn") + (string.IsNullOrEmpty(until) ? " đã bị khoá" : " bị khoá tới " + until) + ".",
                 B("ĐÃ HIỂU", Style.Gray, ok));
        }

        /// <summary>Ván trên máy chủ không còn (máy chủ vừa cập nhật / ván đã xoá) — về màn hình chính.</summary>
        public void ShowMatchGone(string bodyText, Action home)
            => Show(Icon.Cloud, C(0x5BBAF7), "VÁN ĐÃ KẾT THÚC", bodyText,
                    B("VỀ MÀN HÌNH CHÍNH", Style.Blue, home));

        /// <summary>
        /// Ván online đã kết thúc lúc mình vắng / chưa kịp vào bàn (dựng lại bàn, vào lại ván, mở lại game) — hiện ở màn hình
        /// chính, không kết quả, không hạng (user chốt 30/11/2026). Cùng prefab, không cần dựng lại hộp báo.
        /// </summary>
        public void ShowMatchEnded(Action ok)
            => Show(Icon.Cloud, C(0x5BBAF7), "VÁN ĐÃ KẾT THÚC", "Ván bạn đang chơi đã kết thúc.",
                    B("ĐÃ HIỂU", Style.Blue, ok));

        /// <summary>Không mở được ván trên máy chủ (Chơi với máy / Hướng dẫn) — câu báo nói rõ lý do.</summary>
        public void ShowServerDown(string bodyText, Action retry, Action home)
            => Show(Icon.Cloud, C(0x8FA4BC), "CHƯA VÀO ĐƯỢC VÁN", bodyText,
                    B("ĐÓNG", Style.Gray, home), B("THỬ LẠI", Style.Blue, retry));   // lựa chọn tiêu cực bên trái (user chốt 06/12/2026)

        public void ShowKicked(Action relogin)
            => Show(Icon.Devices, C(0x5BBAF7), "ĐĂNG NHẬP Ở MÁY KHÁC",
                    "Tài khoản vừa đăng nhập trên thiết bị khác.",
                    B("ĐĂNG NHẬP LẠI", Style.Blue, relogin));

        /// <summary>Hộp xác nhận xoá thư (K32, user chốt 04/12/2026): XOÁ / HUỶ.</summary>
        public void ShowConfirmDeleteMail(Action delete)
            => Show(Icon.Cloud, C(0xF25C5C), "XOÁ THƯ", "Xoá thư này?",
                    B("XOÁ", Style.Red, delete), B("HUỶ", Style.Gray, null));   // XOÁ (tiêu cực) bên trái

        public void ShowGuestInfo(Action play)
            => Show(Icon.User, C(0xFFB12E), "TÀI KHOẢN KHÁCH",
                    "Dữ liệu chỉ lưu trên máy này, xoá game hoặc đổi máy sẽ mất hết. Có thể liên kết tài khoản bất cứ lúc nào trong Cài đặt.",
                    B("QUAY LẠI", Style.Gray, null), B("CHƠI NGAY", Style.Green, play));

        public void ShowLinkReminder(Action later, Action linkNow)
            => Show(Icon.Cloud, C(0x5BBAF7), "GIỮ TIẾN ĐỘ CỦA BẠN",
                    "Tài khoản khách sẽ mất dữ liệu khi xoá game hoặc đổi máy. Liên kết ngay và nhận 300 Ngọc!",
                    B("ĐỂ SAU", Style.Gray, later), B("LIÊN KẾT NGAY", Style.Green, linkNow));
    }
}
