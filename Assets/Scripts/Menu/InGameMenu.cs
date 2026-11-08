using System;
using UnityEngine;
using UnityEngine.UI;

namespace Coinpybara.Menu
{
    /// <summary>
    /// Nút cài đặt trong ván — cả ván thường lẫn màn hướng dẫn (Figma Gameplay_SettingsButton_Drag,
    /// Gameplay_Settings, Gameplay_MenuConfirm). Thay cho nút MENU cũ.
    ///   • Nút tròn bánh răng mờ, kéo thả được, thả ra tự lùi về cạnh gần nhất (DragToEdge).
    ///   • Bấm: mở popup CÀI ĐẶT lớn giữa màn hình (mục cài đặt bổ sung sau), có nút × và RỜI TRẬN.
    ///   • RỜI TRẬN: qua hộp hỏi "Về màn hình chính?" (Ở LẠI / VỀ MENU) — user chốt 04/11/2026.
    /// Trong lúc popup hay hộp hỏi mở, ván đấu đứng yên (timeScale = 0).
    ///
    /// Canvas riêng, sort order 600 — trên lớp phủ hướng dẫn (500) nên lúc nào cũng thoát được; còn các màn
    /// kết quả (thắng, hoàn thành, chơi lại) có Canvas sort cao hơn nên nút nằm DƯỚI lớp phủ, không bấm được.
    /// TutorialManager sinh ra prefab này khi scene màn hình chính có trong Build Settings.
    /// </summary>
    public class InGameMenu : MonoBehaviour
    {
        [SerializeField] private Button menuButton;

        [Header("Popup CAI DAT")]
        [SerializeField] private GameObject settingsPanel;
        [SerializeField] private Button closeButton;
        [SerializeField] private Button leaveMatchButton;

        [Header("Hoi thoat")]
        [SerializeField] private GameObject confirmPanel;
        [SerializeField] private Button stayButton;
        [SerializeField] private Button leaveButton;

        private Action onLeave;
        private float savedTimeScale = 1f;
        private bool paused;

        public void Init(Action leave)
        {
            onLeave = leave;
        }

        private void Awake()
        {
            if (settingsPanel != null) settingsPanel.SetActive(false);
            if (confirmPanel != null) confirmPanel.SetActive(false);
            if (menuButton != null) menuButton.onClick.AddListener(OpenSettings);
            if (closeButton != null) closeButton.onClick.AddListener(CloseAll);
            if (leaveMatchButton != null) leaveMatchButton.onClick.AddListener(AskLeave);
            if (stayButton != null) stayButton.onClick.AddListener(CloseAll);
            if (leaveButton != null) leaveButton.onClick.AddListener(Leave);
        }

        private void OpenSettings()
        {
            if (settingsPanel == null || settingsPanel.activeSelf) return;
            Pause();
            settingsPanel.SetActive(true);
        }

        private void AskLeave()
        {
            if (confirmPanel == null) { Leave(); return; }
            if (settingsPanel != null) settingsPanel.SetActive(false);
            Pause();
            confirmPanel.SetActive(true);
        }

        /// <summary>× trên popup và Ở LẠI trên hộp hỏi: đóng hết, chơi tiếp.</summary>
        private void CloseAll()
        {
            if (settingsPanel != null) settingsPanel.SetActive(false);
            if (confirmPanel != null) confirmPanel.SetActive(false);
            Resume();
        }

        private void Pause()
        {
            if (paused) return;
            paused = true;
            savedTimeScale = Time.timeScale;
            Time.timeScale = 0f;
        }

        private void Resume()
        {
            if (!paused) return;
            paused = false;
            Time.timeScale = savedTimeScale;
        }

        private void Leave()
        {
            paused = false;
            Time.timeScale = 1f;   // scene mới không được thừa hưởng trạng thái đóng băng
            onLeave?.Invoke();
        }

        private void OnDestroy()
        {
            // Bị huỷ giữa lúc đang mở (đổi scene) → trả lại nhịp thời gian.
            if (paused) Time.timeScale = 1f;
        }
    }
}
