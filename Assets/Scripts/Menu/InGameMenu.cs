using System;
using UnityEngine;
using UnityEngine.UI;
using Coinpybara.Settings;

namespace Coinpybara.Menu
{
    /// <summary>
    /// Nút cài đặt trong ván — cả ván thường lẫn màn hướng dẫn.
    ///   • Nút vuông bo 72×72 bánh răng trắng, cố định ngay trên dải NHẬT KÝ bên phải (23/11/2026, thay nút tròn
    ///     kéo thả). ChatLogDrawer đẩy vị trí nút theo cột điều khiển khi nhật ký mở / thu.
    ///   • Bấm: mở pop-up Cài đặt dùng chung (prefab SettingsPopup lồng trong prefab này, bản trong ván: không có tab
    ///     Tài khoản, chân cột trái là RỜI TRẬN). RỜI TRẬN → hộp hỏi "Về màn hình chính?" (Ở LẠI / VỀ MENU) của pop-up.
    /// Mở pop-up hay hộp hỏi KHÔNG dừng ván (user chốt 24/11/2026): chơi trực tuyến thì một người mở Cài đặt
    /// không được làm đứng ván của người khác. Đồng hồ lượt, đấu giá, AI vẫn chạy phía sau.
    ///
    /// Canvas riêng, sort order 600 — trên lớp phủ hướng dẫn (500) nên lúc nào cũng thoát được; còn các màn
    /// kết quả (thắng, hoàn thành, chơi lại) có Canvas sort cao hơn nên nút nằm DƯỚI lớp phủ, không bấm được.
    /// TutorialManager sinh ra prefab này khi scene màn hình chính có trong Build Settings.
    /// </summary>
    public class InGameMenu : MonoBehaviour
    {
        [SerializeField] private Button menuButton;
        [Tooltip("Pop-up Cai dat dung chung (ban trong van)")]
        [SerializeField] private SettingsPopup settingsPopup;

        private Action onLeave;

        public static InGameMenu Instance { get; private set; }

        /// <summary>Pop-up Cài đặt trong ván đang mở — lớp Hướng dẫn ẩn đi và tạm dừng (user chốt 30/11/2026).</summary>
        public static bool IsSettingsOpen => Instance != null && Instance.settingsPopup != null && Instance.settingsPopup.IsOpen;

        /// <summary>Ô của nút cài đặt (neo phải-giữa trong vùng an toàn) — ChatLogDrawer dời theo cột điều khiển.</summary>
        public RectTransform ButtonRect => menuButton != null ? (RectTransform)menuButton.transform : null;

        public void Init(Action leave)
        {
            onLeave = leave;
        }

        private void Awake()
        {
            Instance = this;
            if (settingsPopup != null)
            {
                settingsPopup.gameObject.SetActive(false);
                settingsPopup.LeaveRequested += Leave;
                // Ván online: hộp "Rời bàn giữa chừng?" (HANDOFF Chơi online bản 2 mục 5.7).
                settingsPopup.LeaveIntercept = () => Coinpybara.Online.OnlineMatchHud.Instance != null
                                                     && Coinpybara.Online.OnlineMatchHud.Instance.AskLeave();
            }
            if (menuButton != null) menuButton.onClick.AddListener(OpenSettings);
        }

        private void OpenSettings()
        {
            if (settingsPopup != null) settingsPopup.Open();
        }

        private void Leave()
        {
            onLeave?.Invoke();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }
    }
}
