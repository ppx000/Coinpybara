using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Coinpybara.Menu;

namespace Coinpybara.UI
{
    /// <summary>
    /// Nhật ký ván đấu thu gọn (Docs/HANDOFF_Coinpybara_NhatKyThuGon.md, bản B — 23/11/2026).
    ///   • Bảng nhật ký (neo phải-giữa) trượt ra khỏi màn hình khi thu, mờ dần, không nhận chạm.
    ///   • Cột điều khiển bên trái bảng: nút cài đặt 72×72 (prefab InGameMenu, Canvas khác) + dải NHẬT KÝ 72×264,
    ///     luôn đi cùng nhau: bảng mở thì đứng cách bảng 12, bảng thu thì sát mép phải như bảng góc.
    ///   • Bấm dải: mở / thu. Vuốt sang phải trên bảng: thu (vuốt dọc vẫn là cuộn).
    ///   • Chấm đỏ đếm dòng mới trong lúc thu (quá 9 ghi "9+").
    ///   • Nhớ trạng thái giữa các ván (PlayerPrefs coinpybara.logOpen, lần đầu = mở); vào ván đặt ngay, không hoạt ảnh.
    /// Nội dung nhật ký (ChatLogView) giữ nguyên. Script đặt trên [Canvas_TabletopUI]; CanvasBuilder nối sẵn.
    /// </summary>
    public class ChatLogDrawer : MonoBehaviour
    {
        private const string PrefKey = "coinpybara.logOpen";

        public static ChatLogDrawer Instance { get; private set; }

        [Header("Bang nhat ky")]
        [SerializeField] private RectTransform panel;
        [SerializeField] private CanvasGroup panelGroup;
        [SerializeField] private ScrollRect scroll;
        [Tooltip("x neo cua bang khi mo / khi thu (thu: ra han ngoai man hinh, qua ca vung tai tho)")]
        [SerializeField] private float panelOpenX = -26f;
        [SerializeField] private float panelClosedX = 464f;

        [Header("Cot dieu khien")]
        [SerializeField] private RectTransform strip;
        [SerializeField] private Button stripButton;
        [SerializeField] private RectTransform chevron;
        [Tooltip("x neo (mep phai) cua cot khi bang mo / thu: R − 394 / R − 26")]
        [SerializeField] private float columnOpenX = -394f;
        [SerializeField] private float columnClosedX = -26f;
        [Tooltip("y tam cua dai NHAT KY va nut cai dat so voi tam doc man hinh")]
        [SerializeField] private float stripY = -42f;
        [SerializeField] private float gearY = 138f;

        [Header("Cham dem chua doc")]
        [SerializeField] private GameObject badge;
        [SerializeField] private TextMeshProUGUI badgeText;

        [Header("Nhip")]
        [SerializeField] private float slideSeconds = 0.28f;
        [SerializeField] private float fadeSeconds = 0.2f;
        [Tooltip("Vuot sang phai qua bao nhieu don vi Canvas thi dong")]
        [SerializeField] private float swipeDistance = 80f;
        [Tooltip("Hat nhanh hon bao nhieu don vi/giay thi dong du chua du quang")]
        [SerializeField] private float swipeVelocity = 900f;

        private bool open = true;
        private float t = 1f;              // 1 = mở hẳn, 0 = thu hẳn (vị trí đang hiện)
        private float fromT = 1f, alpha = 1f, fromAlpha = 1f, elapsed;
        private bool animating;
        private int unread;
        private float holdOpenUntil = -1f;
        private ChatLogView log;

        // Vuốt đóng: quyết định hướng ở đầu cú kéo.
        private bool swiping, swipeDecided;
        private Vector2 dragStart;
        private float dragStartTime;

        public bool IsOpen => open;

        private void Awake()
        {
            if (Instance == null) Instance = this;
            else { Destroy(this); return; }
            if (stripButton != null) stripButton.onClick.AddListener(Toggle);
        }

        private void Start()
        {
            log = ChatLogView.Instance;
            if (log != null) log.LineAdded += OnLineAdded;
            SetImmediate(PlayerPrefs.GetInt(PrefKey, 1) == 1);
        }

        private void OnDestroy()
        {
            if (log != null) log.LineAdded -= OnLineAdded;
            if (Instance == this) Instance = null;
        }

        // ============================================================
        //  MỞ / THU
        // ============================================================

        public void Toggle() => SetOpen(!open);

        public void SetOpen(bool value)
        {
            if (!value && Time.unscaledTime < holdOpenUntil) return;   // bước Hướng dẫn đang khoanh nhật ký
            if (value == open && !animating) return;
            open = value;
            PlayerPrefs.SetInt(PrefKey, open ? 1 : 0);
            if (open) SetUnread(0);
            // Đảo chiều giữa chừng: chạy tiếp từ vị trí đang có, không nhảy về đầu.
            fromT = t;
            fromAlpha = alpha;
            elapsed = 0f;
            animating = true;
            if (panelGroup != null) panelGroup.blocksRaycasts = open;
        }

        /// <summary>Đặt ngay, không hoạt ảnh (vào ván, Hướng dẫn cần khoanh nhật ký).</summary>
        public void SetImmediate(bool value)
        {
            open = value;
            animating = false;
            t = alpha = value ? 1f : 0f;
            if (open) SetUnread(0);
            if (panelGroup != null) panelGroup.blocksRaycasts = open;
            Apply();
        }

        /// <summary>
        /// Hướng dẫn khoanh sáng nhật ký: mở ngay (nếu đang thu) và khoá nút thu trong lúc bước đó còn hỏi
        /// (TutorialTargetResolver gọi mỗi frame — thôi gọi thì hết khoá sau một chút).
        /// </summary>
        public void HoldOpen()
        {
            holdOpenUntil = Time.unscaledTime + 0.25f;
            if (!open || t < 1f) SetImmediate(true);
        }

        private void Update()
        {
            if (animating)
            {
                elapsed += Time.unscaledDeltaTime;   // giờ thật: không phụ thuộc timeScale
                float target = open ? 1f : 0f;
                float k = slideSeconds > 0f ? Mathf.Clamp01(elapsed / slideSeconds) : 1f;
                t = Mathf.Lerp(fromT, target, EaseOut(k));
                float ka = fadeSeconds > 0f ? Mathf.Clamp01(elapsed / fadeSeconds) : 1f;
                alpha = Mathf.Lerp(fromAlpha, target, ka);
                if (k >= 1f && ka >= 1f) animating = false;
            }
            Apply();
        }

        /// <summary>Gần cubic-bezier(0.2, 0.8, 0.2, 1) của mockup.</summary>
        private static float EaseOut(float x) => 1f - Mathf.Pow(1f - x, 3f);

        private void Apply()
        {
            if (panel != null) panel.anchoredPosition = new Vector2(Mathf.Lerp(panelClosedX, panelOpenX, t), panel.anchoredPosition.y);
            if (panelGroup != null) panelGroup.alpha = alpha;

            float colX = Mathf.Lerp(columnClosedX, columnOpenX, t);
            if (strip != null) strip.anchoredPosition = new Vector2(colX, stripY);
            // Nút cài đặt ở Canvas InGameMenu (cùng CanvasScaler, cùng neo phải-giữa vùng an toàn) → cùng toạ độ.
            var menu = InGameMenu.Instance;
            var gear = menu != null ? menu.ButtonRect : null;
            if (gear != null) gear.anchoredPosition = new Vector2(colX, gearY);

            // Mũi tên: mở = › (0°, bấm để thu), thu = ‹ (180°, bấm để mở).
            if (chevron != null) chevron.localRotation = Quaternion.Euler(0f, 0f, (1f - t) * 180f);
        }

        // ============================================================
        //  TIN CHƯA ĐỌC
        // ============================================================

        private void OnLineAdded()
        {
            if (!open) SetUnread(unread + 1);
        }

        private void SetUnread(int n)
        {
            unread = n;
            if (badge != null) badge.SetActive(!open && n > 0);
            if (badgeText != null) badgeText.text = n > 9 ? "9+" : n.ToString();
        }

        // ============================================================
        //  VUỐT SANG PHẢI ĐỂ THU — script trên bảng nhật ký (cùng ScrollRect cuộn dọc)
        //  Kéo ngang thì tắt ScrollRect trong cú kéo đó; kéo dọc thì để yên cho ScrollRect cuộn.
        // ============================================================

        /// <summary>ChatLogSwipe (trên bảng) gọi khi bắt đầu kéo.</summary>
        public void BeginSwipe(PointerEventData e)
        {
            swiping = false;
            swipeDecided = true;
            dragStart = e.position;
            dragStartTime = Time.unscaledTime;
            if (Mathf.Abs(e.delta.x) > Mathf.Abs(e.delta.y) && open)
            {
                swiping = true;
                if (scroll != null) scroll.enabled = false;   // ScrollRect bỏ qua phần còn lại của cú kéo ngang
            }
        }

        /// <summary>ChatLogSwipe (trên bảng) gọi khi thả tay.</summary>
        public void EndSwipe(PointerEventData e)
        {
            if (!swipeDecided) return;
            swipeDecided = false;
            if (!swiping) return;
            swiping = false;
            if (scroll != null) scroll.enabled = true;

            float scale = ScaleFactor();
            float dx = (e.position.x - dragStart.x) / scale;
            float dt = Mathf.Max(0.01f, Time.unscaledTime - dragStartTime);
            if (dx > swipeDistance || dx / dt > swipeVelocity) SetOpen(false);
        }

        private float ScaleFactor()
        {
            var canvas = panel != null ? panel.GetComponentInParent<Canvas>() : null;
            return canvas != null && canvas.scaleFactor > 0f ? canvas.scaleFactor : 1f;
        }
    }
}
