using System;
using UnityEngine;
using UnityEngine.UI;

namespace Coinpybara.Menu
{
    /// <summary>
    /// Nút MENU nằm ở mép trái giữa màn hình trong lúc chơi — cả ván thường lẫn màn hướng dẫn.
    /// Bấm vào thì hỏi lại "Về màn hình chính?", trong lúc hỏi thì ván đấu đứng yên (timeScale = 0).
    ///
    /// Canvas riêng, sort order 600 — trên cả lớp phủ hướng dẫn, để lúc nào cũng thoát được.
    /// TutorialManager sinh ra prefab này khi scene màn hình chính có trong Build Settings.
    /// </summary>
    public class InGameMenu : MonoBehaviour
    {
        [SerializeField] private Button menuButton;
        [SerializeField] private GameObject confirmPanel;
        [SerializeField] private Button stayButton;
        [SerializeField] private Button leaveButton;

        private Action onLeave;
        private float savedTimeScale = 1f;

        public void Init(Action leave)
        {
            onLeave = leave;
        }

        private void Awake()
        {
            if (confirmPanel != null) confirmPanel.SetActive(false);
            if (menuButton != null) menuButton.onClick.AddListener(Open);
            if (stayButton != null) stayButton.onClick.AddListener(Close);
            if (leaveButton != null) leaveButton.onClick.AddListener(Leave);
        }

        private void Open()
        {
            if (confirmPanel == null || confirmPanel.activeSelf) return;
            savedTimeScale = Time.timeScale;
            Time.timeScale = 0f;
            confirmPanel.SetActive(true);
        }

        private void Close()
        {
            if (confirmPanel != null) confirmPanel.SetActive(false);
            Time.timeScale = savedTimeScale;
        }

        private void Leave()
        {
            Time.timeScale = 1f;   // scene mới không được thừa hưởng trạng thái đóng băng
            onLeave?.Invoke();
        }

        private void OnDestroy()
        {
            // Bị huỷ giữa lúc đang hỏi (đổi scene) → trả lại nhịp thời gian.
            if (confirmPanel != null && confirmPanel.activeSelf) Time.timeScale = 1f;
        }
    }
}
