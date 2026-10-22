using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Coinpybara.UI
{
    /// <summary>
    /// Ô thoại bên phải màn hình: lưu lại toàn bộ lịch sử thông báo của ván đấu.
    ///
    /// Bảng tin trên đầu màn hình chỉ giữ 3 dòng gần nhất rồi cho rụng — đọc nhanh thì tiện,
    /// nhưng quay đi một lúc là mất hẳn thông tin. Ô này giữ tất, dòng mới nhất nằm dưới cùng,
    /// kéo lên để xem lại chuyện cũ.
    ///
    /// Tự bám đáy khi có dòng mới, TRỪ KHI người chơi đang kéo lên đọc — lúc đó không được
    /// giật màn hình xuống dưới chân họ.
    ///
    /// Script đặt trên [Canvas_TabletopUI], KHÔNG đặt trên panel.
    /// </summary>
    public class ChatLogView : MonoBehaviour
    {
        public static ChatLogView Instance { get; private set; }

        [Header("Panel")]
        [SerializeField] private GameObject panel;

        /// <summary>Khung nhật ký — cho màn hướng dẫn khoanh sáng.</summary>
        public GameObject Panel => panel;
        [SerializeField] private ScrollRect scroll;

        [Tooltip("O chu nam trong Content cua ScrollRect")]
        [SerializeField] private TextMeshProUGUI logText;

        [Header("Gioi han")]
        [Tooltip("Giu toi da bao nhieu dong. Vuot thi bo dong cu nhat — TMP co gioi han dinh, " +
                 "de chay tu do thi cuoi van dai la tut khung hinh.")]
        [SerializeField] private int maxLines = 150;

        [Header("Mau")]
        [Tooltip("Mau cua phan nhan trong ngoac vuong, vi du [DAU GIA]")]
        [SerializeField] private Color tagColor = new Color(0.91f, 0.77f, 0.35f);
        [SerializeField] private Color bodyColor = new Color(0.88f, 0.86f, 0.80f);

        [Tooltip("Coi la 'dang o day' khi con cach day duoi nguong nay (0..1)")]
        [SerializeField] private float stickThreshold = 0.03f;

        private readonly List<string> lines = new List<string>();
        private readonly StringBuilder sb = new StringBuilder();
        private bool scrollToBottomNextFrame;

        private void Awake()
        {
            if (Instance == null) Instance = this;
            else { Destroy(this); return; }

            if (logText != null) logText.text = string.Empty;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        /// <summary>Thêm một dòng vào cuối lịch sử.</summary>
        public static void Log(string message)
        {
            if (Instance != null) Instance.Append(message);
        }

        public void Append(string message)
        {
            if (string.IsNullOrEmpty(message) || logText == null) return;

            // Kiểm tra TRƯỚC khi đổi nội dung: sau khi thêm dòng thì chiều cao content đổi và
            // verticalNormalizedPosition không còn nói lên người chơi đang đứng ở đâu nữa.
            bool wasAtBottom = IsAtBottom();

            lines.Add(Decorate(message));
            while (lines.Count > Mathf.Max(1, maxLines)) lines.RemoveAt(0);

            sb.Clear();
            for (int i = 0; i < lines.Count; i++)
            {
                if (i > 0) sb.Append('\n');
                sb.Append(lines[i]);
            }
            logText.text = sb.ToString();

            if (wasAtBottom) scrollToBottomNextFrame = true;
        }

        public void Clear()
        {
            lines.Clear();
            if (logText != null) logText.text = string.Empty;
        }

        private bool IsAtBottom()
        {
            if (scroll == null) return true;
            // Content chưa cao hơn khung thì chưa kéo được — vẫn tính là đang ở đáy.
            if (scroll.content == null || scroll.viewport == null) return true;
            if (scroll.content.rect.height <= scroll.viewport.rect.height) return true;

            return scroll.verticalNormalizedPosition <= stickThreshold;
        }

        private void LateUpdate()
        {
            if (!scrollToBottomNextFrame) return;

            // Phải đợi layout tính lại chiều cao content rồi mới nhảy được xuống đáy,
            // nếu không thì nhảy theo chiều cao CŨ và hụt mất đúng dòng vừa thêm.
            Canvas.ForceUpdateCanvases();
            if (scroll != null) scroll.verticalNormalizedPosition = 0f;
            scrollToBottomNextFrame = false;
        }

        /// <summary>Tô màu riêng cho phần nhãn [ ... ] ở đầu dòng để mắt lướt cho nhanh.</summary>
        private string Decorate(string message)
        {
            string body = ColorTag(bodyColor);

            if (message.Length > 2 && message[0] == '[')
            {
                int close = message.IndexOf(']');
                if (close > 0)
                {
                    string tag = message.Substring(0, close + 1);
                    string rest = message.Substring(close + 1);
                    return $"<color=#{ColorTag(tagColor)}>{tag}</color><color=#{body}>{rest}</color>";
                }
            }

            return $"<color=#{body}>{message}</color>";
        }

        private static string ColorTag(Color c) => ColorUtility.ToHtmlStringRGB(c);
    }
}
