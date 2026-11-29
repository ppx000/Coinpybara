using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Coinpybara.Player;

namespace Coinpybara.UI
{
    /// <summary>
    /// Bảng cho người chơi thật chọn ĐỐI THỦ làm mục tiêu của thẻ bài (Cảnh sát đây, Phá két, Cướp kho bạc,
    /// Gán nợ...) — Figma Gameplay_TargetOpponent: tên thẻ, câu yêu cầu, mỗi đối thủ một thẻ có avatar trên nền
    /// màu ghế, tên và dòng "2/6 bảo vật • 7 xu". Không giới hạn thời gian, không có nút huỷ: phải chọn một.
    ///
    /// Chọn SỐ bảo vật (Máy gắp, Huỷ giao dịch) không còn ở đây: người chơi bấm thẳng lên khay (TraySelectView).
    ///
    /// GameManager gọi RequestPlayer() và dừng coroutine lại cho tới khi người chơi bấm.
    /// Nếu KHÔNG gắn script này vào scene, GameManager tự chọn mục tiêu như bot (BotBrain.Target) - game vẫn chạy được.
    /// </summary>
    public class TargetSelectionUI : MonoBehaviour
    {
        public static TargetSelectionUI Instance { get; private set; }

        [Header("Panel")]
        [Tooltip("GameObject cha cua bang chon muc tieu - se duoc bat/tat tu dong")]
        [SerializeField] private GameObject panel;

        [Tooltip("Dong tren: ten the (vd. CANH SAT DAY!)")]
        [SerializeField] private TextMeshProUGUI titleText;

        [Tooltip("Dong duoi: yeu cau (vd. Chon 1 doi thu de bo tu o vong sau:)")]
        [SerializeField] private TextMeshProUGUI promptText;

        [Header("The doi thu (toi da 3)")]
        [SerializeField] private List<Button> optionButtons = new List<Button>();
        [Tooltip("Ten doi thu, cung thu tu voi Option Buttons")]
        [SerializeField] private List<TextMeshProUGUI> optionLabels = new List<TextMeshProUGUI>();
        [Tooltip("Dong phu: so bao vat va so xu")]
        [SerializeField] private List<TextMeshProUGUI> optionSubLabels = new List<TextMeshProUGUI>();
        [Tooltip("Nen avatar — nhuom mau ghe")]
        [SerializeField] private List<Image> optionAvatarBgs = new List<Image>();
        [SerializeField] private List<Image> optionAvatars = new List<Image>();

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
        /// Hiện bảng chọn đối thủ và dừng lại cho tới khi người chơi bấm một thẻ.
        /// Trả kết quả qua onChosen: index trong <paramref name="options"/>, hoặc -1 nếu không chọn được.
        /// </summary>
        public IEnumerator RequestPlayer(string title, string request, List<PlayerController> options, Action<int> onChosen, Func<bool> abort = null)
        {
            if (panel == null || options == null || options.Count == 0)
            {
                // Chua setup panel -> tra -1 de ben goi tu quyet dinh
                onChosen?.Invoke(-1);
                yield break;
            }

            selectedIndex = -1;
            isWaiting = true;

            if (titleText != null) titleText.text = title;
            if (promptText != null) promptText.text = request;

            int shown = Mathf.Min(options.Count, optionButtons.Count);
            if (shown < options.Count)
                Debug.LogError($"[TargetSelectionUI] Chi co {optionButtons.Count} the nhung can {options.Count} lua chon — chay lai Coinpybara ▸ Dung Canvas UI.");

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

                var p = options[i];
                SetText(optionLabels, i, p.playerName);
                SetText(optionSubLabels, i, $"{p.RelicCount}/6 bảo vật  •  {p.Coins} xu");
                if (i < optionAvatarBgs.Count && optionAvatarBgs[i] != null) optionAvatarBgs[i].color = p.playerColor;
                if (i < optionAvatars.Count && optionAvatars[i] != null)
                {
                    var face = PlayerPalette.GetAvatar(p.playerId);
                    optionAvatars[i].sprite = face;
                    optionAvatars[i].enabled = face != null;
                }
            }

            panel.SetActive(true);
            // abort (ván máy chủ): máy chủ đã chọn hộ lúc hết giờ → đóng bảng, trả -1.
            while (isWaiting && (abort == null || !abort())) yield return null;
            if (isWaiting) { isWaiting = false; selectedIndex = -1; }

            panel.SetActive(false);
            onChosen?.Invoke(selectedIndex);
        }

        private static void SetText(List<TextMeshProUGUI> list, int i, string s)
        {
            if (i < list.Count && list[i] != null) list[i].text = s;
        }

        private void Select(int index)
        {
            if (!isWaiting) return;
            selectedIndex = index;
            isWaiting = false;
        }
    }
}
