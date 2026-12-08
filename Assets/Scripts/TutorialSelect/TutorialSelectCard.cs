using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Coinpybara.Tutorial;
using Coinpybara.UI;

namespace Coinpybara.TutorialSelect
{
    /// <summary>Trạng thái hiển thị của một thẻ màn (bàn giao Màn chọn màn mục 3.3).</summary>
    public enum CardStatus
    {
        /// <summary>Đã xong — thẻ bình thường, chạm ở tâm thì chơi lại.</summary>
        Done,
        /// <summary>Đang tới (duy nhất) — vành + quầng sáng, ánh lấp lánh, nghiêng, huy hiệu thưởng, nút BẮT ĐẦU.</summary>
        Current,
        /// <summary>Mở khoá nhưng không phải màn đang tới (chỉ xảy ra khi bật cờ Editor mở khoá mọi màn).</summary>
        Open,
        /// <summary>Khoá — phủ tối lên trên mọi thứ trong thẻ.</summary>
        Locked,
    }

    /// <summary>
    /// Một thẻ màn trong băng thẻ. Thẻ đổi cỡ liên tục (148×176 ↔ 188×224 ↔ 244×290) theo khoảng cách tới tâm: nền là ảnh 9-slice
    /// giãn theo rect của thẻ; ruột gồm ba nhóm (nhỏ / vừa / lớn), mỗi nhóm thiết kế ở cỡ của nó, đặt scale = cỡ hiện tại / cỡ thiết kế
    /// và hiện / ẩn dần theo khoảng cách — nên không có chỗ nào nhảy. Mọi ruột nằm trong vùng cắt bo góc (Mask) của thẻ.
    /// Dựng bằng Coinpybara ▸ Dựng màn Chọn màn.
    /// </summary>
    public class TutorialSelectCard : MonoBehaviour, IPointerClickHandler
    {
        public const float LargeW = 244f, LargeH = 290f;
        public const float MidW = 188f, MidH = 224f;
        public const float SmallW = 148f, SmallH = 176f;

        /// <summary>Chu kỳ nghiêng (giây) — CSS cpTilt 6s ease-in-out.</summary>
        private const float TiltPeriod = 6f;

        [SerializeField] private TutorialLevelData level;

        [Header("Lớp nền (con của Nghieng, theo thứ tự vẽ)")]
        [Tooltip("Con xoay 3D của thẻ: pivot (0,5; 0,38) = tâm xoay 50% 62% của mockup.")]
        [SerializeField] private RectTransform tilt;
        [Tooltip("Bóng mờ 0 10 18 — mất dần khi thẻ đang tới vào tâm.")]
        [SerializeField] private Image softShadow;
        [Tooltip("Vành trắng 5 + quầng sáng 28 — chỉ thẻ đang tới, hiện dần khi vào tâm.")]
        [SerializeField] private Image ring;
        [Tooltip("Nền thẻ (9-slice, màu theo loại màn) — cũng là mặt chạm của thẻ.")]
        [SerializeField] private Image body;

        [Header("Ruột (trong vùng cắt bo góc)")]
        [SerializeField] private CanvasGroup smallGroup;
        [SerializeField] private CanvasGroup midGroup;
        [SerializeField] private CanvasGroup largeGroup;
        [Tooltip("Ánh lấp lánh (CardFoil) — nằm giữa nền và ruột.")]
        [SerializeField] private Image foil;
        [Tooltip("Vệt sáng quét (CardSheen) — nằm trên ruột.")]
        [SerializeField] private Image sheen;
        [Tooltip("Lớp phủ tối của thẻ khoá — trên mọi thứ trong thẻ.")]
        [SerializeField] private GameObject lockOverlay;
        [Tooltip("Huy hiệu thưởng + nút BẮT ĐẦU (nhóm lớn) — chỉ thẻ đang tới.")]
        [SerializeField] private CanvasGroup extras;
        [SerializeField] private Button startButton;
        [SerializeField] private TextMeshProUGUI rewardText;

        private CanvasGroup rootGroup;
        private RectTransform rect;

        /// <summary>Chạm thân thẻ (không phải cú vuốt).</summary>
        public event Action<TutorialSelectCard> Tapped;
        /// <summary>Bấm nút BẮT ĐẦU trên thẻ đang tới.</summary>
        public event Action<TutorialSelectCard> StartPressed;

        public TutorialLevelData Level => level;
        public int LevelIndex => level != null ? level.levelIndex : 0;
        public CardStatus Status { get; private set; } = CardStatus.Locked;
        /// <summary>Nền thẻ — màn hình chuyển cảnh nhân bản ảnh này.</summary>
        public Image Body => body;
        public RectTransform Rect => rect != null ? rect : (rect = (RectTransform)transform);

        private void Awake()
        {
            rootGroup = GetComponent<CanvasGroup>();
            rect = (RectTransform)transform;
            if (startButton != null) startButton.onClick.AddListener(() => StartPressed?.Invoke(this));
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (eventData.dragging) return;
            Tapped?.Invoke(this);
        }

        /// <summary>
        /// Đặt trạng thái; ruột riêng của từng trạng thái bật / tắt ở đây, phần theo khoảng cách ở <see cref="Animate"/>.
        /// <paramref name="resolveReward"/> = false khi builder lưu scene: số Quýt nằm trong cấu hình máy chủ, Editor chưa tải —
        /// chữ huy hiệu giữ nguyên "{quyt}", lúc chạy <see cref="TutorialSelectController"/> điền lại.
        /// </summary>
        public void SetStatus(CardStatus status, bool resolveReward = true)
        {
            Status = status;
            bool current = status == CardStatus.Current;
            if (lockOverlay != null) lockOverlay.SetActive(status == CardStatus.Locked);
            if (extras != null) extras.gameObject.SetActive(current);
            if (!current)
            {
                if (ring != null) ring.enabled = false;
                if (foil != null) foil.enabled = false;
                if (sheen != null) sheen.enabled = false;
                if (softShadow != null) softShadow.color = Color.white;
                if (tilt != null) tilt.localRotation = Quaternion.identity;
            }
            if (current && resolveReward && rewardText != null && level != null && level.intro != null && level.intro.rewards.Count > 0)
                rewardText.text = LevelIntroInfo.Resolve(level.intro.rewards[0].text, level.levelIndex);
        }

        /// <summary>
        /// Đặt cỡ, độ mờ và ruột theo khoảng cách tới tâm. <paramref name="ad"/> = |vị trí thẻ − vị trí băng| (0 = đúng tâm),
        /// <paramref name="alpha"/> = độ hiện của cả thẻ (thẻ cách tâm 2–3 mờ dần rồi ẩn).
        /// </summary>
        public void Animate(float w, float h, float ad, float alpha, float time)
        {
            if (rootGroup == null) rootGroup = GetComponent<CanvasGroup>();
            Rect.sizeDelta = new Vector2(w, h);
            rootGroup.alpha = alpha;
            rootGroup.blocksRaycasts = alpha > 0.5f;

            // Ba nhóm ruột: cách tâm ≥2 chỉ nhóm nhỏ; 1–2 đổi nhỏ ↔ vừa; 0–1 đổi vừa ↔ lớn. Đổi kiểu "tắt hẳn nhóm cũ rồi mới
            // hiện nhóm mới" quanh điểm giữa (soát ảnh 08/12/2026: hoà tuyến tính làm hai lớp chữ chồng nhau ~50 % lúc đang vuốt).
            float large = 1f - Ramp(ad, 0.25f, 0.5f);
            float mid = ad <= 1f ? Ramp(ad, 0.5f, 0.75f) : 1f - Ramp(ad, 1.25f, 1.5f);
            float small = Ramp(ad, 1.5f, 1.75f);
            Fit(smallGroup, w / SmallW, small);
            Fit(midGroup, w / MidW, mid);
            Fit(largeGroup, w / LargeW, large);

            bool current = Status == CardStatus.Current;
            float centered = Mathf.Clamp01(1f - ad);
            float soft = centered * centered * (3f - 2f * centered);   // vành / quầng hiện mượt theo mức "ở tâm"

            if (extras != null) extras.blocksRaycasts = centered > 0.9f;
            if (softShadow != null && current) softShadow.color = new Color(1f, 1f, 1f, 1f - soft);
            if (ring != null)
            {
                ring.enabled = current && soft > 0.002f;
                ring.color = new Color(1f, 1f, 1f, soft);
            }
            if (foil != null)
            {
                foil.enabled = current && soft > 0.01f;
                foil.color = new Color(1f, 1f, 1f, soft);
            }
            if (sheen != null)
            {
                sheen.enabled = current && soft > 0.01f;
                sheen.color = new Color(1f, 1f, 1f, soft);
            }

            // Nghiêng: chỉ thẻ đang tới ở tâm, chỉ khi hiệu ứng thẻ chạy (Vừa + Cao); mức Thấp thì thẳng ngay.
            var euler = Vector3.zero;
            if (current && MotionLevel.CardsMove)
            {
                // CSS cpTilt: 0% / 100% rotateY(−9) rotateX(3); 50% rotateY(9) rotateX(−3); ease-in-out từng nửa chu kỳ.
                float p = (time / TiltPeriod) % 1f;
                float u = p < 0.5f
                    ? CssEase.Bezier(0.42f, 0f, 0.58f, 1f, p * 2f)
                    : 1f - CssEase.Bezier(0.42f, 0f, 0.58f, 1f, (p - 0.5f) * 2f);
                float cssY = Mathf.Lerp(-9f, 9f, u), cssX = Mathf.Lerp(3f, -3f, u);
                // CSS rotateY dương đẩy cạnh phải ra xa, Unity đẩy lại gần máy quay → đảo dấu Y. rotateX hai bên cùng chiều.
                euler = new Vector3(cssX, -cssY, 0f) * soft;
            }
            if (tilt != null) tilt.localEulerAngles = euler;
        }

        /// <summary>0 khi x ≤ a, 1 khi x ≥ b, mượt (smoothstep) ở giữa.</summary>
        private static float Ramp(float x, float a, float b)
        {
            float t = Mathf.Clamp01((x - a) / (b - a));
            return t * t * (3f - 2f * t);
        }

        private static void Fit(CanvasGroup g, float scale, float alpha)
        {
            if (g == null) return;
            g.alpha = alpha;
            g.transform.localScale = new Vector3(scale, scale, 1f);
        }
    }
}
