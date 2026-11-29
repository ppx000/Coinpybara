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

        /// <summary>Có dòng mới — ChatLogDrawer đếm tin chưa đọc lúc nhật ký đang thu.</summary>
        public event System.Action LineAdded;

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
        [Tooltip("Mau phan chu sau nhan. Mau cua nhan [ ... ] lay tu EventTagColors, giong bang tin.")]
        [SerializeField] private Color bodyColor = Color.white;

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

        /// <summary>
        /// Thêm một dòng vào cuối lịch sử. <paramref name="atTop"/> = chèn lên ĐẦU thay vì cuối — cho dòng không phải sự
        /// kiện của ván (vd dòng chào mừng mẫu của Hướng dẫn màn 1), để nó không nằm lẫn giữa các sự kiện thật.
        /// </summary>
        public static void Log(string message, bool atTop = false)
        {
            if (Instance != null) Instance.Append(message, atTop);
        }

        public void Append(string message, bool atTop = false)
        {
            if (string.IsNullOrEmpty(message) || logText == null) return;

            // Kiểm tra TRƯỚC khi đổi nội dung: sau khi thêm dòng thì chiều cao content đổi và
            // verticalNormalizedPosition không còn nói lên người chơi đang đứng ở đâu nữa.
            bool wasAtBottom = IsAtBottom();

            if (atTop) lines.Insert(0, Decorate(message));
            else lines.Add(Decorate(message));
            while (lines.Count > Mathf.Max(1, maxLines)) lines.RemoveAt(0);

            sb.Clear();
            for (int i = 0; i < lines.Count; i++)
            {
                if (i > 0) sb.Append('\n');
                sb.Append(lines[i]);
            }
            logText.text = sb.ToString();

            if (wasAtBottom) scrollToBottomNextFrame = true;
            LineAdded?.Invoke();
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

        /// <summary>Tô màu riêng cho phần nhãn [ ... ] ở đầu dòng để mắt lướt cho nhanh — cùng màu với bảng tin.</summary>
        private string Decorate(string message) => EventTagColors.Decorate(message, ColorUtility.ToHtmlStringRGB(bodyColor));
    }
}
