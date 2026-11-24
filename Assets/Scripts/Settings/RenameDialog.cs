using System;
using System.Text;
using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Coinpybara.Account;

namespace Coinpybara.Settings
{
    /// <summary>
    /// Hộp ĐỔI TÊN 760×440 (HANDOFF Cài đặt mục 3.6 a): ô nhập tối đa 12 ký tự, đếm "8/12", dòng báo cập nhật theo
    /// từng ký tự gõ, LƯU chỉ mở khi tên hợp lệ. Kiểm tra trùng tên là việc của máy chủ (IAccountService.CheckName).
    /// </summary>
    public class RenameDialog : MonoBehaviour
    {
        public const int MaxLength = NameRules.MaxLength;
        public const int MinLength = NameRules.MinLength;

        public GameObject root;
        public TMP_InputField input;
        public Image inputBackground;
        public Sprite inputNormal;
        public Sprite inputError;
        public TextMeshProUGUI counter;
        public TextMeshProUGUI hint;
        [Tooltip("Dau tich xanh truoc \"Dung duoc ten nay\" - font Baloo 2 khong co ky tu ✓ (hien o vuong)")]
        public GameObject hintCheck;
        public Button cancelButton;
        public Button saveButton;
        public Image saveBackground;
        public Sprite saveOn;
        public Sprite saveOff;
        public CanvasGroup saveGroup;

        public Color neutralColor = new Color32(0x5A, 0x73, 0x91, 0xFF);
        public Color errorColor = new Color32(0xD9, 0x3B, 0x3B, 0xFF);
        public Color okColor = new Color32(0x2F, 0x9C, 0x6C, 0xFF);

        /// <summary>Tên mới đã lưu (đã bỏ khoảng trắng đầu / cuối).</summary>
        public event Action<string> Saved;


        private string current;
        private string candidate;
        private int checkToken;

        private void Awake()
        {
            input.characterLimit = MaxLength;
            input.onValueChanged.AddListener(_ => Validate());
            cancelButton.onClick.AddListener(Hide);
            saveButton.onClick.AddListener(Save);
        }

        public void Show(string currentName)
        {
            current = currentName;
            root.SetActive(true);
            input.SetTextWithoutNotify(currentName);
            Validate();
        }

        public void Hide()
        {
            checkToken++;
            root.SetActive(false);
        }

        /// <summary>Xét theo thứ tự của bảng ở mục 3.6 a, trên tên đã bỏ khoảng trắng đầu / cuối.</summary>
        private void Validate()
        {
            string raw = input.text ?? string.Empty;
            counter.text = raw.Length + "/" + MaxLength;
            string name = NameRules.Normalize(raw);
            candidate = null;
            checkToken++;

            var verdict = NameRules.Check(name, out string error);
            if (verdict == NameRules.Verdict.Empty) Show(NameRules.HintEmpty, neutralColor, false, false);
            else if (verdict == NameRules.Verdict.Invalid) Show(error, errorColor, true, false);
            else if (name == current) Show("Đây là tên hiện tại của bạn", neutralColor, false, false);
            else
            {
                // Máy chủ trả lời có thể trễ: chờ thì LƯU còn khoá, trả lời cũ (đã gõ tiếp) thì bỏ qua.
                Show(string.Empty, neutralColor, false, false);
                int token = checkToken;
                GameServices.Account.CheckName(name, taken =>
                {
                    if (token != checkToken || !root.activeSelf) return;
                    if (taken) Show(NameRules.HintTaken, errorColor, true, false);
                    else
                    {
                        candidate = name;
                        Show(NameRules.HintOk, okColor, false, true);
                    }
                });
            }
        }

        private void Show(string message, Color color, bool error, bool canSave)
        {
            hint.text = message;
            hint.color = color;
            hintCheck.SetActive(canSave);
            inputBackground.sprite = error ? inputError : inputNormal;
            saveButton.interactable = canSave;
            saveBackground.sprite = canSave ? saveOn : saveOff;
            saveGroup.alpha = canSave ? 1f : 0.5f;
        }

        private void Save()
        {
            if (string.IsNullOrEmpty(candidate)) return;
            string name = candidate;
            Hide();
            Saved?.Invoke(name);
        }
    }
}
