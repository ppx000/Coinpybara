using UnityEngine;

namespace Coinpybara.UI
{
    /// <summary>
    /// Thu nhỏ khối thiết kế cho khung 2145 (màn 20:9) khi màn hẹp hơn (16:9 → 1920): scale = min(1, rộng cha / <see cref="designWidth"/>).
    /// Dùng cho dải 4 vị trí của Phòng chờ (rộng 2000), để không tràn ra ngoài vùng an toàn.
    /// </summary>
    [ExecuteAlways]
    public class FitToWidth : MonoBehaviour
    {
        public float designWidth = 2145f;

        private void LateUpdate()
        {
            var parent = transform.parent as RectTransform;
            if (parent == null || designWidth <= 0f) return;
            float s = Mathf.Min(1f, parent.rect.width / designWidth);
            if (!Mathf.Approximately(transform.localScale.x, s)) transform.localScale = new Vector3(s, s, 1f);
        }
    }
}
