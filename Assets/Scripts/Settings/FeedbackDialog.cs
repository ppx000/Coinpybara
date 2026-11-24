using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Coinpybara.Account;

namespace Coinpybara.Settings
{
    /// <summary>
    /// Hộp HỖ TRỢ VÀ GÓP Ý 1000×740 (HANDOFF Cài đặt mục 3.6 b): loại (Báo lỗi / Góp ý / Khác), nội dung tối đa
    /// 500 ký tự, ô tích gửi kèm thông tin máy. GỬI luôn bấm được (user yêu cầu): chưa đủ 10 ký tự thì nút xám mờ
    /// và chỉ báo nhắc.
    /// </summary>
    public class FeedbackDialog : MonoBehaviour
    {
        public const int MaxLength = 500;
        public const int MinLength = 10;

        private static readonly string[] Placeholders =
        {
            "Bạn gặp lỗi gì? Lỗi xảy ra lúc nào, ở màn nào?",
            "Bạn muốn game thêm hoặc sửa điều gì?",
            "Bạn muốn nói gì với nhóm làm game?",
        };

        public GameObject root;
        public SettingsSegment typeSegment;
        public TMP_InputField input;
        public TextMeshProUGUI placeholder;
        public TextMeshProUGUI counter;
        public Button attachButton;
        public Image attachBox;
        public Sprite attachOn;
        public Sprite attachOff;
        public GameObject attachCheck;
        public Button cancelButton;
        public Button sendButton;
        public Image sendBackground;
        public Sprite sendOn;
        public Sprite sendOff;
        public CanvasGroup sendGroup;
        public SettingsToast toast;

        public Color errorColor = new Color32(0xD9, 0x3B, 0x3B, 0xFF);
        public Color mutedColor = new Color32(0x8F, 0xA4, 0xBC, 0xFF);

        private FeedbackType type;
        private bool attach;

        private void Awake()
        {
            input.characterLimit = MaxLength;
            input.onValueChanged.AddListener(_ => Refresh());
            typeSegment.Picked += i => { type = (FeedbackType)i; Refresh(); };
            attachButton.onClick.AddListener(() => { attach = !attach; Refresh(); });
            cancelButton.onClick.AddListener(Hide);
            sendButton.onClick.AddListener(Send);
        }

        /// <summary>Mở mới: ô trống, Báo lỗi, có tích.</summary>
        public void Show()
        {
            type = FeedbackType.Bug;
            attach = true;
            root.SetActive(true);
            input.SetTextWithoutNotify(string.Empty);
            Refresh();
        }

        public void Hide() => root.SetActive(false);

        private int TrimmedLength => (input.text ?? string.Empty).Trim().Length;

        private void Refresh()
        {
            typeSegment.Set((int)type);
            placeholder.text = Placeholders[(int)type];

            int len = (input.text ?? string.Empty).Length, trimmed = TrimmedLength;
            bool bad = trimmed < MinLength;
            counter.text = bad ? "Viết ít nhất 10 ký tự · " + len + "/" + MaxLength : len + "/" + MaxLength;
            counter.color = bad && trimmed > 0 ? errorColor : mutedColor;

            attachBox.sprite = attach ? attachOn : attachOff;
            attachCheck.SetActive(attach);

            sendBackground.sprite = bad ? sendOff : sendOn;
            sendGroup.alpha = bad ? 0.5f : 1f;
        }

        private void Send()
        {
            if (TrimmedLength < MinLength)
            {
                toast.Show("Viết ít nhất 10 ký tự rồi gửi nhé");
                return;
            }
            GameServices.Feedback.Send(type, input.text.Trim(), attach);
            Hide();
            toast.Show("Đã gửi. Cảm ơn bạn đã góp ý!");
        }
    }
}
