using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Coinpybara.Quests
{
    /// <summary>
    /// Một dòng nhiệm vụ (HANDOFF Nhiệm vụ 3.3): icon tròn, tên + thanh tiến độ, thưởng (điểm hoặc Ngọc), nút.
    /// Nút: chưa xong → ĐI (không có đích thì ẩn); Hành trình xong chưa nhận → NHẬN; Hằng ngày xong → "✓ Xong";
    /// Hành trình đã nhận → "✓ Đã nhận".
    /// </summary>
    public class QuestRow : MonoBehaviour
    {
        public Image background;
        public Sprite normalBackground;
        [Tooltip("Dong Hanh trinh nhan duoc: nen #F2FCF7 vien #4FC896")]
        public Sprite claimBackground;
        public CanvasGroup group;

        public Image iconCircle;
        public Image iconGlyph;
        public TextMeshProUGUI titleText;
        public RectTransform barFill;
        public Image barFillImage;
        public Sprite barYellow;
        public Sprite barGreen;
        public TextMeshProUGUI progressText;

        public GameObject pointsPill;
        public TextMeshProUGUI pointsText;
        public GameObject ngocGroup;
        public TextMeshProUGUI ngocText;

        public Button goButton;
        public Button claimButton;
        public GameObject doneGroup;
        public TextMeshProUGUI doneText;

        public QuestDef Quest { get; private set; }

        public void Init(Action<QuestRow> go, Action<QuestRow> claim)
        {
            if (goButton != null) goButton.onClick.AddListener(() => go(this));
            if (claimButton != null) claimButton.onClick.AddListener(() => claim(this));
        }

        public void Bind(QuestDef q, bool daily, int progress, bool claimable, bool finished)
        {
            Quest = q;
            if (background != null) background.sprite = claimable ? claimBackground : normalBackground;
            if (group != null) group.alpha = finished ? 0.6f : 1f;

            if (iconCircle != null) iconCircle.color = q.iconColor;
            if (iconGlyph != null) iconGlyph.sprite = q.icon;
            if (titleText != null) titleText.text = q.TitleText;

            float k = q.Target > 0 ? Mathf.Clamp01((float)progress / q.Target) : 0f;
            if (barFill != null)
            {
                barFill.gameObject.SetActive(k > 0f);
                barFill.anchorMax = new Vector2(k, barFill.anchorMax.y);
            }
            if (barFillImage != null) barFillImage.sprite = k >= 1f ? barGreen : barYellow;
            if (progressText != null) progressText.text = $"{progress}/{q.Target}";

            if (pointsPill != null) pointsPill.SetActive(daily);
            if (pointsText != null) pointsText.text = $"+{q.Reward} điểm";
            if (ngocGroup != null) ngocGroup.SetActive(!daily);
            if (ngocText != null) ngocText.text = "+" + q.Reward;

            bool done = progress >= q.Target;
            if (goButton != null) goButton.gameObject.SetActive(!done && q.go != QuestGo.None);
            if (claimButton != null) claimButton.gameObject.SetActive(claimable);
            if (doneGroup != null) doneGroup.SetActive(finished);
            if (doneText != null) doneText.text = daily ? "Xong" : "Đã nhận";
        }
    }
}
