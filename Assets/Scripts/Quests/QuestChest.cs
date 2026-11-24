using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Coinpybara.Quests
{
    /// <summary>
    /// Một hộp quà trên thanh điểm Hằng ngày (HANDOFF Nhiệm vụ 3.2). Ba trạng thái:
    /// chưa đủ điểm (ảnh xám, mờ 0,5, không bấm được) · đủ điểm chưa mở (ảnh màu, quầng sáng, nhún 1,1 giây —
    /// chạm là nhận) · đã mở (mờ 0,45, hơi xám, huy hiệu ✓).
    /// </summary>
    public class QuestChest : MonoBehaviour
    {
        public Button button;
        [Tooltip("Phan nhun / nay (anh + quang sang)")]
        public RectTransform body;
        public Image picture;
        public Sprite colorSprite;
        [Tooltip("Xam han (chua du diem)")]
        public Sprite graySprite;
        [Tooltip("Xam nhe (da mo)")]
        public Sprite dimSprite;
        public GameObject glow;
        public GameObject openedBadge;
        [Tooltip("Nhan duoi hop: so diem moc + so Ngoc")]
        public TextMeshProUGUI pointsText;
        public TextMeshProUGUI ngocText;
        public RectTransform label;

        public float bobHeight = 8f;
        public float bobPeriod = 1.1f;
        public float popSeconds = 0.25f;

        private bool ready;
        private float popT = -1f;

        public void Bind(bool isReady, bool opened)
        {
            ready = isReady;
            if (picture != null)
            {
                picture.sprite = ready ? colorSprite : opened ? dimSprite : graySprite;
                picture.color = new Color(1f, 1f, 1f, ready ? 1f : opened ? 0.45f : 0.5f);
            }
            if (glow != null) glow.SetActive(ready);
            if (openedBadge != null) openedBadge.SetActive(opened);
            if (button != null) button.interactable = ready;
            if (!ready && popT < 0f) ResetBody();
        }

        /// <summary>Vừa mở: nảy lên 1,2 rồi về 1.</summary>
        public void Pop() => popT = 0f;

        private void ResetBody()
        {
            if (body == null) return;
            body.anchoredPosition = Vector2.zero;
            body.localScale = Vector3.one;
        }

        private void Update()
        {
            if (body == null) return;
            if (popT >= 0f)
            {
                popT += Time.unscaledDeltaTime;
                float k = Mathf.Clamp01(popT / popSeconds);
                body.anchoredPosition = Vector2.zero;
                body.localScale = Vector3.one * (1f + 0.2f * Mathf.Sin(Mathf.PI * k));
                if (k >= 1f) { popT = -1f; ResetBody(); }
                return;
            }
            if (!ready) return;
            // ease-in-out: 0 → 1 → 0 trong một chu kỳ; nhích lên 8px, phóng 1,06 ↔ 1,1.
            float t = (1f - Mathf.Cos(2f * Mathf.PI * Time.unscaledTime / bobPeriod)) * 0.5f;
            body.anchoredPosition = new Vector2(0f, bobHeight * t);
            body.localScale = Vector3.one * Mathf.Lerp(1.06f, 1.1f, t);
        }
    }
}
