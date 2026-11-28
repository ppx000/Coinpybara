using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Coinpybara.Online;

namespace Coinpybara.Lobby
{
    /// <summary>
    /// Khung chat Phòng chờ (HANDOFF mục 5.4): tối đa 4 dòng gần nhất, tên vàng (mình — tên thật) / xanh nhạt (người khác)
    /// + nội dung; dòng hệ thống chữ nghiêng vàng, không tên. Ô "Nhập tin nhắn…" + nút gửi (ảnh Icon_Send), Enter để gửi.
    /// </summary>
    public class LobbyChatView : MonoBehaviour
    {
        public TextMeshProUGUI logText;
        public TMP_InputField input;
        public Button sendButton;
        public int maxLines = 4;
        public string meColor = "#FFD54A";
        public string otherColor = "#A9DEFF";
        public string systemColor = "#FFD54A";

        /// <summary>Người bấm gửi (chữ đã cắt khoảng trắng, không rỗng).</summary>
        public event Action<string> SendRequested;

        private readonly List<string> lines = new List<string>();

        private void Awake()
        {
            sendButton.onClick.AddListener(Send);
            input.onSubmit.AddListener(_ => Send());
            Render();
        }

        private void Send()
        {
            string t = input.text.Trim();
            if (t.Length == 0) return;
            input.text = string.Empty;
            SendRequested?.Invoke(t);
            if (!TouchScreenKeyboard.isSupported) input.ActivateInputField();
        }

        public void Add(ChatLine line, bool mine)
        {
            string text = (line.text ?? string.Empty).Replace("</noparse>", string.Empty);
            if (line.system) lines.Add($"<color={systemColor}><i><noparse>{text}</noparse></i></color>");
            else
            {
                string who = (line.who ?? string.Empty).Replace("</noparse>", string.Empty);
                lines.Add($"<color={(mine ? meColor : otherColor)}><b><noparse>{who}</noparse>:</b></color> <noparse>{text}</noparse>");
            }
            while (lines.Count > maxLines) lines.RemoveAt(0);
            Render();
        }

        public void Clear()
        {
            lines.Clear();
            Render();
        }

        private void Render()
        {
            if (logText != null) logText.text = string.Join("\n", lines);
        }
    }
}
