using UnityEngine;

namespace Coinpybara.UI
{
    /// <summary>
    /// Nhịp phóng to – thu nhỏ liên tục quanh pivot (CSS @keyframes pop: 1 → 1,06 → 1 trong 1,2 giây).
    /// Dùng cho nút NHẬN và pill "N chờ nhận" của màn Thành tựu. Đặt pivot ở giữa để phóng đều.
    /// </summary>
    public class PulseScale : MonoBehaviour
    {
        [SerializeField] private float period = 1.2f;
        [SerializeField] private float amount = 0.06f;

        private void OnDisable() => transform.localScale = Vector3.one;

        private void Update()
        {
            float k = 0.5f - 0.5f * Mathf.Cos(Time.unscaledTime / Mathf.Max(0.01f, period) * Mathf.PI * 2f);
            transform.localScale = Vector3.one * (1f + amount * k);
        }
    }
}
