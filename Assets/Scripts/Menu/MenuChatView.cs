using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Coinpybara.Menu
{
    /// <summary>
    /// Thanh chat thế giới (giữa trên) và hộp nhắn tin (trái dưới) ở màn hình chính.
    ///
    /// TẠM: game chưa có máy chủ nên chưa gửi tin cho ai. Tin gõ vào chỉ hiện trong hộp trên chính máy
    /// này, để xem giao diện chạy ra sao. Khi có máy chủ chat (Photon Chat, Vivox…), thay phần
    /// <see cref="Send"/> bằng lời gọi gửi tin, và gọi <see cref="AddLine"/> khi nhận tin về.
    /// </summary>
    public class MenuChatView : MonoBehaviour
    {
        [SerializeField] private TMP_InputField input;
        [SerializeField] private Button sendButton;
        [SerializeField] private TextMeshProUGUI logText;
        [SerializeField] private TextMeshProUGUI worldText;

        [SerializeField] private string playerName = "Bạn";
        [SerializeField] private string nameColor = "#FF7861";
        [SerializeField] private string worldPlaceholder = "Thế giới: sắp ra mắt";
        [SerializeField] private string offlineNotice = "Chat đang chạy thử: tin nhắn chỉ hiện trên máy này.";
        [SerializeField] private int maxLines = 6;

        private readonly List<string> lines = new List<string>();

        private void Start()
        {
            if (worldText != null) worldText.text = worldPlaceholder;
            if (sendButton != null) sendButton.onClick.AddListener(Send);
            if (input != null) input.onSubmit.AddListener(_ => Send());
            if (!string.IsNullOrEmpty(offlineNotice)) AddRaw($"<color=#9E978A><i>{offlineNotice}</i></color>");
        }

        private void Send()
        {
            if (input == null) return;
            string text = input.text.Trim();
            if (text.Length == 0) return;
            AddLine(playerName, text);
            input.text = string.Empty;
            // PC: gửi xong vẫn gõ tiếp được, khỏi bấm lại vào ô.
            // Điện thoại: bàn phím ảo tự đóng khi gửi, kích hoạt lại thì nó bật lên lần nữa → để đóng hẳn.
            if (!TouchScreenKeyboard.isSupported) input.ActivateInputField();
        }

        /// <summary>Thêm một tin vào hộp. Nội dung người gõ không được hiểu là thẻ rich text.</summary>
        public void AddLine(string who, string text)
        {
            text = text.Replace("</noparse>", string.Empty);
            AddRaw($"<color={nameColor}><b>{who}:</b></color> <noparse>{text}</noparse>");
        }

        private void AddRaw(string line)
        {
            lines.Add(line);
            while (lines.Count > maxLines) lines.RemoveAt(0);
            if (logText != null) logText.text = string.Join("\n", lines);
        }
    }
}
