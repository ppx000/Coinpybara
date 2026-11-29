using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Coinpybara.Net;
using Coinpybara.Online;

namespace Coinpybara.Menu
{
    /// <summary>
    /// Chat Thế giới ở màn hình chính: thanh giữa trên hiện tin MỚI NHẤT ("Tên: nội dung"), hộp trái dưới hiện các tin
    /// gần nhất + ô gõ. Tin đi qua máy chủ (<see cref="NetWorldChat"/>, user chốt 29/11/2026): ai đang mở màn hình chính
    /// đều thấy, người đang trong ván thì không (rời màn hình chính là ngắt kênh). 1 tin / 3 giây, tối đa 100 ký tự —
    /// gõ nhanh quá thì ô gõ giữ nguyên chữ và hộp báo "Gửi chậm lại chút nhé." (máy chủ cũng chặn y vậy).
    /// </summary>
    public class MenuChatView : MonoBehaviour
    {
        [SerializeField] private TMP_InputField input;
        [SerializeField] private Button sendButton;
        [SerializeField] private TextMeshProUGUI logText;
        [SerializeField] private TextMeshProUGUI worldText;

        [SerializeField] private string nameColor = "#FF7861";

        /// <summary>Số tin giữ trong hộp — bằng số tin máy chủ gửi lúc vào (20).</summary>
        private const int KeepLines = 20;
        private const string WorldEmpty = "Thế giới: chưa có tin nhắn";
        private const string NoticeColor = "#9E978A";

        private readonly List<string> lines = new List<string>();
        private NetWorldChat chat;
        private float nextSendAt;

        private void Start()
        {
            if (worldText != null) worldText.text = WorldEmpty;
            if (input != null) input.characterLimit = NetWorldChat.MaxChars;
            if (sendButton != null) sendButton.onClick.AddListener(Send);
            if (input != null) input.onSubmit.AddListener(_ => Send());

            chat = new NetWorldChat();
            chat.History += OnHistory;
            chat.Line += OnLine;
            chat.TooFast += _ => Notice("Gửi chậm lại chút nhé.");
        }

        private void OnDestroy()
        {
            chat?.Dispose();
            chat = null;
        }

        private void OnHistory(List<ChatLine> history)
        {
            lines.Clear();
            foreach (var l in history) AddLine(l.who, l.text, refresh: false);
            Refresh();
            ShowLatest(history.Count > 0 ? history[history.Count - 1] : null);
        }

        private void OnLine(ChatLine l)
        {
            AddLine(l.who, l.text);
            ShowLatest(l);
        }

        /// <summary>Thanh Thế giới: tin mới nhất (thanh tự cắt "…" khi dài).</summary>
        private void ShowLatest(ChatLine l)
        {
            if (worldText == null) return;
            worldText.text = l == null ? WorldEmpty : $"{l.who}: {l.text}";
        }

        private void Send()
        {
            if (input == null || chat == null) return;
            string text = input.text.Trim();
            if (text.Length == 0) return;
            // Chặn sớm ở máy mình để còn giữ chữ trong ô gõ (máy chủ chặn thì tin đã mất).
            if (Time.unscaledTime < nextSendAt) { Notice("Gửi chậm lại chút nhé."); return; }
            if (!chat.Send(text)) { Notice("Chưa kết nối được kênh Thế giới — thử lại sau nhé."); return; }
            nextSendAt = Time.unscaledTime + NetWorldChat.MinGapSeconds;
            input.text = string.Empty;
            // PC: gửi xong vẫn gõ tiếp được, khỏi bấm lại vào ô.
            // Điện thoại: bàn phím ảo tự đóng khi gửi, kích hoạt lại thì nó bật lên lần nữa → để đóng hẳn.
            if (!TouchScreenKeyboard.isSupported) input.ActivateInputField();
        }

        /// <summary>Thêm một tin vào hộp. Nội dung người gõ không được hiểu là thẻ rich text.</summary>
        public void AddLine(string who, string text, bool refresh = true)
        {
            who = (who ?? string.Empty).Replace("<", string.Empty).Replace(">", string.Empty);
            text = (text ?? string.Empty).Replace("</noparse>", string.Empty);
            AddRaw($"<color={nameColor}><b>{who}:</b></color> <noparse>{text}</noparse>", refresh);
        }

        /// <summary>Dòng nhắc chỉ hiện trên máy mình (xám nghiêng).</summary>
        private void Notice(string text) => AddRaw($"<color={NoticeColor}><i>{text}</i></color>");

        private void AddRaw(string line, bool refresh = true)
        {
            lines.Add(line);
            while (lines.Count > KeepLines) lines.RemoveAt(0);
            if (refresh) Refresh();
        }

        private void Refresh()
        {
            if (logText != null) logText.text = string.Join("\n", lines);
        }
    }
}
