using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace Coinpybara.UI
{
    /// <summary>
    /// Bảng cho người chơi thật tự chọn mục tiêu của thẻ bài:
    /// chọn đối thủ (Cảnh sát đây, Phá két, Cướp kho bạc, Gán nợ...) hoặc chọn số bảo vật (Máy gắp bảo vật).
    ///
    /// CardResolver gọi RequestChoice() và dừng coroutine lại cho tới khi người chơi bấm.
    /// Nếu KHÔNG gắn script này vào scene, CardResolver tự động chọn mục tiêu như trước - game vẫn chạy được.
    /// </summary>
    public class TargetSelectionUI : MonoBehaviour
    {
        public static TargetSelectionUI Instance { get; private set; }

        [Header("Panel")]
        [Tooltip("GameObject cha cua bang chon muc tieu - se duoc bat/tat tu dong")]
        [SerializeField] private GameObject panel;

        [Tooltip("Dong tieu de mo ta dang chon gi")]
        [SerializeField] private TextMeshProUGUI promptText;

        [Header("Nut lua chon (toi da 6 - du cho 3 doi thu hoac 6 bao vat)")]
        [SerializeField] private List<Button> optionButtons = new List<Button>();

        [Tooltip("Text ben trong tung nut, cung thu tu voi Option Buttons")]
        [SerializeField] private List<TextMeshProUGUI> optionLabels = new List<TextMeshProUGUI>();

        [Header("Settings")]
        [Tooltip("0 = cho nguoi choi bam vo han. Lon hon 0 = tu dong chon lua chon dau tien sau tung nay giay.")]
        [SerializeField] private float timeoutSeconds = 0f;

        private int selectedIndex = -1;
        private bool isWaiting = false;

        public bool IsWaiting => isWaiting;

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
            }
            else
            {
                Destroy(this);
                return;
            }

            if (panel != null) panel.SetActive(false);
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        /// <summary>
        /// Hiện bảng chọn và dừng lại cho tới khi người chơi bấm 1 nút.
        /// Trả kết quả qua onChosen: index của lựa chọn, hoặc -1 nếu không chọn được.
        /// </summary>
        public IEnumerator RequestChoice(string prompt, List<string> options, Action<int> onChosen)
        {
            if (panel == null || options == null || options.Count == 0)
            {
                // Chua setup panel -> tra -1 de ben goi tu quyet dinh
                onChosen?.Invoke(-1);
                yield break;
            }

            selectedIndex = -1;
            isWaiting = true;

            if (promptText != null) promptText.text = prompt;

            int shown = Mathf.Min(options.Count, optionButtons.Count);
            if (shown < options.Count)
            {
                Debug.LogWarning($"[TargetSelectionUI] Chi co {optionButtons.Count} nut nhung can {options.Count} lua chon! Hay them nut vao Option Buttons.");
            }

            for (int i = 0; i < optionButtons.Count; i++)
            {
                var btn = optionButtons[i];
                if (btn == null) continue;

                bool active = (i < shown);
                btn.gameObject.SetActive(active);
                btn.onClick.RemoveAllListeners();
                if (!active) continue;

                int captured = i; // tranh closure bat nham bien vong lap
                btn.onClick.AddListener(() => Select(captured));
                btn.interactable = true;

                if (i < optionLabels.Count && optionLabels[i] != null)
                {
                    optionLabels[i].text = options[i];
                }
            }

            panel.SetActive(true);

            float elapsed = 0f;
            while (isWaiting)
            {
                if (timeoutSeconds > 0f)
                {
                    elapsed += Time.deltaTime;
                    if (elapsed >= timeoutSeconds)
                    {
                        Debug.Log("[TargetSelectionUI] Het gio cho -> tu dong chon lua chon dau tien.");
                        Select(0);
                    }
                }
                yield return null;
            }

            panel.SetActive(false);
            onChosen?.Invoke(selectedIndex);
        }

        private void Select(int index)
        {
            if (!isWaiting) return;
            selectedIndex = index;
            isWaiting = false;
        }
    }
}
