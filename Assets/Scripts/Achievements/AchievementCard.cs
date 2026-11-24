using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Coinpybara.Achievements
{
    /// <summary>
    /// Một thẻ thành tựu 450×208 (HANDOFF Thành tựu 3.3): huy chương theo bậc đã nhận, hạt bậc, tên, mô tả, thanh
    /// tiến độ, thưởng bậc kế tiếp, và góc dưới-phải là NHẬN / ✓ HOÀN THÀNH / pill khoá.
    /// </summary>
    public class AchievementCard : MonoBehaviour
    {
        public Image background;
        [Tooltip("Dang lam / Cho nhan / Xong het")]
        public Sprite normalBackground;
        public Sprite claimBackground;
        public Sprite completeBackground;
        public CanvasGroup group;

        public Image medal;
        [Tooltip("Chua co, Dong, Bac, Vang (Vang co quang)")]
        public Sprite[] medalSprites = new Sprite[4];
        public Image icon;
        [Tooltip("Hat bac (o vuong xoay 45°), toi da 3")]
        public Image[] pips = new Image[3];
        [Tooltip("Chua nhan, Dong, Bac, Vang")]
        public Sprite[] pipSprites = new Sprite[4];

        public TextMeshProUGUI nameText;
        public TextMeshProUGUI descText;
        public RectTransform barFill;
        public Image barFillImage;
        public Sprite barYellow;
        public Sprite barGreen;
        public TextMeshProUGUI progressText;

        public GameObject rewardGroup;
        public TextMeshProUGUI rewardText;

        public Button claimButton;
        public GameObject completePill;
        public GameObject lockPill;
        public TextMeshProUGUI lockText;

        public AchievementDef Def { get; private set; }

        public void Init(Action<AchievementCard> claim)
        {
            if (claimButton != null) claimButton.onClick.AddListener(() => claim(this));
        }

        public void Bind(AchievementDef a, Sprite secretIcon)
        {
            Def = a;
            int got = AchievementService.Claimed(a);
            bool complete = AchievementService.IsComplete(a);
            bool hidden = AchievementService.IsHidden(a);
            bool canClaim = AchievementService.CanClaim(a);
            bool locked = a.IsLocked;
            int target = a.Target(got);
            int cur = AchievementService.Progress(a);

            if (background != null)
                background.sprite = canClaim ? claimBackground : complete ? completeBackground : normalBackground;
            if (group != null) group.alpha = locked ? 0.72f : 1f;

            int level = AchievementService.MedalLevel(a);
            if (medal != null && medalSprites.Length > level) medal.sprite = medalSprites[level];
            if (icon != null) icon.sprite = hidden && secretIcon != null ? secretIcon : a.icon;

            // Hạt bậc: chỉ thành tựu nhiều bậc; đã nhận thì tô màu của bậc đó.
            for (int i = 0; i < pips.Length; i++)
            {
                if (pips[i] == null) continue;
                bool used = a.Tiers > 1 && i < a.Tiers;
                pips[i].gameObject.SetActive(used);
                if (used) pips[i].sprite = pipSprites[i < got ? AchievementService.MedalForTier(a, i + 1) : 0];
            }

            if (nameText != null) nameText.text = hidden ? "Thành tựu bí mật" : a.name;
            if (descText != null) descText.text = hidden ? "Cứ chơi tiếp, biết đâu một ngày bạn sẽ mở được nó…" : a.Describe(got);

            float k = complete ? 1f : hidden || target <= 0 ? 0f : Mathf.Clamp01((float)cur / target);
            if (barFill != null)
            {
                barFill.gameObject.SetActive(k > 0f);
                barFill.anchorMax = new Vector2(k, barFill.anchorMax.y);
            }
            if (barFillImage != null) barFillImage.sprite = complete || k >= 1f ? barGreen : barYellow;
            if (progressText != null)
                progressText.text = complete ? "Xong" : hidden ? "?" : Mathf.Min(cur, target) + "/" + target;

            if (rewardGroup != null) rewardGroup.SetActive(!complete && !hidden);
            if (rewardText != null) rewardText.text = "+" + a.Reward(got);

            if (claimButton != null) claimButton.gameObject.SetActive(canClaim);
            if (completePill != null) completePill.SetActive(complete);
            if (lockPill != null) lockPill.SetActive(locked && !complete);
            if (lockText != null) lockText.text = a.lockLabel ?? string.Empty;
        }
    }
}
