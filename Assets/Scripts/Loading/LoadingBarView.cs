using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Coinpybara.Loading
{
    /// <summary>
    /// Vẽ thanh loading: phần đã chạy (Fill), số %, và đặt capy ở đầu Fill.
    /// <c>target</c> do controller đẩy vào (chạy đều theo thời gian); <c>shown</c> đuổi theo với tốc độ tối đa
    /// <see cref="maxSpeed"/>, nên không bao giờ nhảy cóc. Không bao giờ giảm.
    /// Số liệu tính bằng px ở 1920×1080, trong hệ toạ độ của object Bar (gốc ở góc trên trái rãnh).
    /// </summary>
    public class LoadingBarView : MonoBehaviour
    {
        [SerializeField] private RectTransform fill;
        [SerializeField] private Image fillImage;
        [SerializeField] private TextMeshProUGUI percent;
        [SerializeField] private CapyRunner capy;

        [Header("Kích thước (px ở 1080p)")]
        [SerializeField] private float fillLeft = 6f;
        [SerializeField] private float fillMaxWidth = 1188f;
        [Tooltip("Fill không hẹp hơn 2 lần bo góc, để đầu tròn không méo.")]
        [SerializeField] private float fillMinWidth = 44f;
        [Tooltip("Tâm capy so với mép phải Fill.")]
        [SerializeField] private float capyOffsetX = -9f;
        [Tooltip("Chân capy cách mép trên thanh.")]
        [SerializeField] private float capyFootGap = 8f;

        [Header("Chuyển động")]
        [Tooltip("Tốc độ tối đa của thanh (phần thanh mỗi giây).")]
        [SerializeField] private float maxSpeed = 0.6f;
        [Tooltip("Dưới mức này thì ẩn Fill, giống bước 0% trong Figma.")]
        [SerializeField] private float hideBelow = 0.005f;
        [Tooltip("Độ làm mượt vận tốc gửi cho capy (càng lớn càng bám sát).")]
        [SerializeField] private float velocitySmoothing = 10f;

        private static readonly string[] Percents = BuildPercents();

        private float target, shown, velocity;
        private int shownPercent = -1;

        public float Shown => shown;

        /// <summary>Đặt tiến độ thật (0..1). Giá trị nhỏ hơn lần trước bị bỏ qua.</summary>
        public void SetTarget(float value) => target = Mathf.Max(target, Mathf.Clamp01(value));

        /// <summary>Đặt lại thanh về <paramref name="value"/> ngay (sau màn Đăng nhập: chạy lại từ 0 khi nạp scene đích).</summary>
        public void ResetTo(float value)
        {
            target = shown = Mathf.Clamp01(value);
            velocity = 0f;
            Layout();
        }

        private void Start() => Layout();

        private void Update()
        {
            float dt = LoadingClock.Delta;
            float previous = shown;
            shown = Mathf.MoveTowards(shown, target, maxSpeed * dt);
            float raw = dt > 0f ? (shown - previous) / dt : 0f;
            velocity = Mathf.Lerp(velocity, raw, 1f - Mathf.Exp(-velocitySmoothing * dt));
            Layout();
        }

        private void Layout()
        {
            float width = Mathf.Max(fillMinWidth, fillMaxWidth * shown);
            if (fill != null) fill.sizeDelta = new Vector2(width, fill.sizeDelta.y);
            if (fillImage != null) fillImage.enabled = shown >= hideBelow;

            int p = Mathf.Clamp(Mathf.FloorToInt(shown * 100f), 0, 100);
            if (p != shownPercent && percent != null)
            {
                shownPercent = p;
                percent.text = Percents[p];
            }

            if (capy != null)
            {
                capy.SetPosition(new Vector2(fillLeft + width + capyOffsetX, capyFootGap));
                capy.SetSpeedRatio(maxSpeed > 0f ? velocity / maxSpeed : 0f);
            }
        }

        // Cache "0%"…"100%" để không nối chuỗi mỗi frame.
        private static string[] BuildPercents()
        {
            var a = new string[101];
            for (int i = 0; i <= 100; i++) a[i] = i + "%";
            return a;
        }
    }
}
