using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Coinpybara.Achievements
{
    /// <summary>Một ô trong thanh chọn khu vực bên trái màn Chi tiết (HANDOFF Thành tựu 3.3). Đang chọn: nền màu khu, dịch phải 10.</summary>
    public class AreaTab : MonoBehaviour
    {
        public Button button;
        public Image background;
        public Sprite activeSprite;
        public Sprite inactiveSprite;
        [Tooltip("Khoi dich phai 10 khi dang chon")]
        public RectTransform body;
        public float activeShift = 10f;
        public TextMeshProUGUI nameText;
        public Color activeNameColor = Color.black;
        public Color inactiveNameColor = new Color32(0x1E, 0x3A, 0x5F, 0xFF);
        public TextMeshProUGUI doneText;
        public GameObject badge;
        public TextMeshProUGUI badgeText;

        public void Init(Action open)
        {
            if (button != null) button.onClick.AddListener(() => open());
        }

        public void Bind(AchievementAreaDef area, bool active)
        {
            if (background != null) background.sprite = active ? activeSprite : inactiveSprite;
            if (body != null) body.anchoredPosition = new Vector2(active ? activeShift : 0f, body.anchoredPosition.y);
            if (nameText != null) nameText.color = active ? activeNameColor : inactiveNameColor;
            if (doneText != null) doneText.text = AchievementService.Done(area) + "/" + AchievementService.Count(area) + " đã đạt";
            int ready = AchievementService.ReadyTiers(area);
            if (badge != null) badge.SetActive(ready > 0);
            if (badgeText != null) badgeText.text = ready.ToString();
        }
    }
}
