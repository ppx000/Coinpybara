using UnityEngine;

namespace Coinpybara.Player
{
    /// <summary>
    /// Dấu chạm mặc định: một vòng tròn phẳng trên mặt sân, nở ra rồi mờ dần.
    /// Vẽ bằng LineRenderer nên không cần texture. Thay bằng hiệu ứng khác: kéo prefab khác vào
    /// ô Marker Prefab của TapToMove — prefab đó không cần có script này.
    /// </summary>
    [RequireComponent(typeof(LineRenderer))]
    public class TapMarkerRing : MonoBehaviour
    {
        [Tooltip("Ban kinh luc bat dau / luc ket thuc")]
        public float startRadius = 0.15f;
        public float endRadius = 0.45f;

        [Tooltip("So doan cua vong tron - cang nhieu cang tron")]
        public int segments = 48;

        private LineRenderer line;
        private Color color = Color.white;
        private float duration = 0.8f;
        private float elapsed;

        private void Awake()
        {
            line = GetComponent<LineRenderer>();
            line.loop = true;
            line.useWorldSpace = false;
            line.positionCount = segments;
            SetRadius(startRadius);
            SetAlpha(1f);
        }

        public void Play(Color c, float seconds)
        {
            color = c;
            duration = (seconds > 0f) ? seconds : 0.8f;
            elapsed = 0f;
            SetAlpha(1f);
        }

        private void Update()
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float ease = 1f - (1f - t) * (1f - t);   // nở nhanh lúc đầu, chậm dần về cuối
            SetRadius(Mathf.Lerp(startRadius, endRadius, ease));
            SetAlpha(1f - t);
        }

        private void SetRadius(float r)
        {
            for (int i = 0; i < segments; i++)
            {
                float a = i * Mathf.PI * 2f / segments;
                line.SetPosition(i, new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r));
            }
        }

        private void SetAlpha(float a)
        {
            var c = new Color(color.r, color.g, color.b, a);
            line.startColor = c;
            line.endColor = c;
        }
    }
}
