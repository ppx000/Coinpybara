using UnityEngine;

namespace Coinpybara.UI
{
    /// <summary>
    /// Khung thiết kế cỡ cố định (vd 1200×540 của mockup Màn chọn màn) co đều cho vừa khít cha (thường là SafeArea):
    /// scale = min(rộng cha / rộng khung, cao cha / cao khung), canh giữa. Cha rộng hơn tỉ lệ khung thì thừa hai bên,
    /// cao hơn thì thừa trên dưới — không cắt thẻ ngoài cùng hay dãy chấm ở 16:9 lẫn 20:9 (bàn giao mục 9).
    /// </summary>
    [ExecuteAlways]
    [RequireComponent(typeof(RectTransform))]
    public class FitFrame : MonoBehaviour
    {
        public Vector2 designSize = new Vector2(1200f, 540f);

        private void LateUpdate()
        {
            var parent = transform.parent as RectTransform;
            if (parent == null || designSize.x <= 0f || designSize.y <= 0f) return;
            var rt = (RectTransform)transform;
            if (rt.sizeDelta != designSize || rt.anchorMin != new Vector2(0.5f, 0.5f) || rt.anchorMax != new Vector2(0.5f, 0.5f))
            {
                rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
                rt.sizeDelta = designSize;
                rt.anchoredPosition = Vector2.zero;
            }
            var size = parent.rect.size;
            float s = Mathf.Min(size.x / designSize.x, size.y / designSize.y);
            if (s <= 0f) return;
            if (!Mathf.Approximately(rt.localScale.x, s)) rt.localScale = new Vector3(s, s, 1f);
        }
    }
}
