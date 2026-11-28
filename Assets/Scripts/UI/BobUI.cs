using UnityEngine;

namespace Coinpybara.UI
{
    /// <summary>
    /// Bồng bềnh lên xuống (mockup: keyframes bob 0 → −<see cref="height"/> → 0, chu kỳ <see cref="period"/> giây, ease-in-out).
    /// <see cref="delay"/> lệch pha giữa các ghế (Phòng chờ: 0,7 giây mỗi ghế).
    /// </summary>
    public class BobUI : MonoBehaviour
    {
        public float height = 14f;
        public float period = 2.6f;
        public float delay;

        private RectTransform rt;
        private Vector2 home;

        private void Awake()
        {
            rt = (RectTransform)transform;
            home = rt.anchoredPosition;
        }

        private void OnDisable()
        {
            if (rt != null) rt.anchoredPosition = home;
        }

        private void Update()
        {
            if (period <= 0f) return;
            float p = Mathf.Repeat((Time.unscaledTime + delay) / period, 1f);
            float y = (1f - Mathf.Cos(p * 2f * Mathf.PI)) * 0.5f * height;
            rt.anchoredPosition = home + new Vector2(0f, y);
        }
    }
}
