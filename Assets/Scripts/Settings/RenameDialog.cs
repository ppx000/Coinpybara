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
    /// từng ký tự gõ, LƯU chỉ mở khi tên hợp lệ. Kiểm tra trùng tên là việc của máy chủ (IAccountService.CheckName — hỏi sau khi
    /// ngừng gõ <see cref="CheckDelay"/> giây, đỡ mỗi ký tự một lượt hỏi; K19, tên duy nhất). LƯU giữ chỗ tên lần nữa: có người vừa lấy
    /// mất (NameTaken) thì dòng đỏ "Tên này đã có người dùng".
    /// Bấm LƯU (Đợt 4, 30/11/2026): khoá LƯU + ô nhập, dòng báo "Đang lưu…", chờ máy chủ. Lưu xong → hộp đóng, phát
    /// <see cref="Saved"/>. Lỗi → hộp vẫn mở, giữ tên đã gõ, dòng đỏ báo lỗi, bấm LƯU lại được. HUỶ lúc đang lưu thì bỏ qua kết
    /// quả (tên vẫn có thể đổi nếu máy chủ lưu xong — nơi hiện tên nghe IAccountService.NameChanged).
    /// </summary>
    public class RenameDialog : MonoBehaviour
    {
        public const int MaxLength = NameRules.MaxLength;
        public const int MinLength = NameRules.MinLength;
        public const string SavingText = "Đang lưu…";
        public const string OfflineText = "Không đổi được tên. Kiểm tra mạng rồi thử lại.";
        private const float CheckDelay = 0.45f;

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
        /// <summary>Tên chờ hỏi máy chủ lúc <see cref="checkAt"/> (-1 = không có).</summary>
        private string pendingName;
        private float checkAt = -1f;
        /// <summary>Đang chờ máy chủ lưu tên (LƯU + ô nhập khoá). Show / Hide đặt lại — kết quả tới sau đó thì bỏ qua.</summary>
        private bool saving;
        /// <summary>Tăng mỗi lần bấm LƯU / Show / Hide — kết quả của lần lưu cũ thì bỏ qua.</summary>
        private int saveToken;

        private void Awake()
        {
            input.characterLimit = MaxLength;
            input.onValueChanged.AddListener(_ => Validate());
            cancelButton.onClick.AddListener(Hide);
            saveButton.onClick.AddListener(Save);
        }

        public void Show(string currentName)
        {
            EndSaving();
            current = currentName;
            root.SetActive(true);
            input.SetTextWithoutNotify(currentName);
            Validate();
        }

        public void Hide()
        {
            EndSaving();
            checkToken++;
            checkAt = -1f;
            root.SetActive(false);
        }

        private void EndSaving()
        {
            saving = false;
            saveToken++;
            input.interactable = true;
        }

        /// <summary>Xét theo thứ tự của bảng ở mục 3.6 a, trên tên đã bỏ khoảng trắng đầu / cuối.</summary>
        private void Validate()
        {
            string raw = input.text ?? string.Empty;
            counter.text = raw.Length + "/" + MaxLength;
            string name = NameRules.Normalize(raw);
            candidate = null;
            checkToken++;
            checkAt = -1f;

            var verdict = NameRules.Check(name, out string error);
            if (verdict == NameRules.Verdict.Empty) Show(NameRules.HintEmpty, neutralColor, false, false);
            else if (verdict == NameRules.Verdict.Invalid) Show(error, errorColor, true, false);
            else if (name == current) Show("Đây là tên hiện tại của bạn", neutralColor, false, false);
            else
            {
                // Hỏi máy chủ sau khi ngừng gõ (Update). Chờ thì LƯU còn khoá, trả lời cũ (đã gõ tiếp) thì bỏ qua.
                Show("Đang kiểm tra tên…", neutralColor, false, false);
                pendingName = name;
                checkAt = Time.realtimeSinceStartup + CheckDelay;
            }
        }

        private void Update()
        {
            if (checkAt < 0f || Time.realtimeSinceStartup < checkAt) return;
            checkAt = -1f;
            string name = pendingName;
            int token = checkToken;
            GameServices.Account.CheckName(name, taken =>
            {
                if (this == null || token != checkToken || !root.activeSelf) return;
                if (taken) Show(NameRules.HintTaken, errorColor, true, false);
                else
                {
                    candidate = name;
                    Show(NameRules.HintOk, okColor, false, true);
                }
            });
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
            if (saving || string.IsNullOrEmpty(candidate)) return;
            string name = candidate;
            saving = true;
            int token = ++saveToken;
            input.interactable = false;   // gõ tiếp sẽ chạy lại kiểm tra tên và mở LƯU giữa lúc chờ
            Show(SavingText, neutralColor, false, false);
            GameServices.Account.Rename(name, r =>
            {
                if (this == null || !saving || token != saveToken) return;   // đã HUỶ / đóng / mở lại
                saving = false;
                input.interactable = true;
                if (r.Ok)
                {
                    Hide();
                    Saved?.Invoke(name);
                    return;
                }
                if (r.status == AuthStatus.NameTaken)
                {
                    // Có người vừa lấy mất tên này (K19). Giữ tên đã gõ, dòng đỏ báo; gõ khác đi thì kiểm lại như thường.
                    candidate = null;
                    Show(NameRules.HintTaken, errorColor, true, false);
                    return;
                }
                if (r.status != AuthStatus.Offline) Debug.LogError($"[RenameDialog] Rename trả {r.status} — báo câu chung.");
                // Giữ tên đã gõ, LƯU mở lại để thử tiếp (không có dấu tích "dùng được").
                Show(r.status == AuthStatus.Offline ? OfflineText : AuthText.FailedText, errorColor, false, true);
                hintCheck.SetActive(false);
            });
        }
    }
}
