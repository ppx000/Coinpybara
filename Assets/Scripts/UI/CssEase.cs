using UnityEngine;

namespace Coinpybara.UI
{
    /// <summary>Đường cong thời gian kiểu CSS cubic-bezier(x1, y1, x2, y2) — để hoạt ảnh khớp nhịp mockup .dc.html.</summary>
    public static class CssEase
    {
        /// <summary>CSS "ease".</summary>
        public static float Ease(float t) => Bezier(0.25f, 0.1f, 0.25f, 1f, t);
        public static float EaseIn(float t) => Bezier(0.42f, 0f, 1f, 1f, t);
        public static float EaseOut(float t) => Bezier(0f, 0f, 0.58f, 1f, t);

        /// <summary>Giá trị y của đường cong tại thời điểm x = <paramref name="t"/> (0..1). y có thể vượt 1 (đường nảy).</summary>
        public static float Bezier(float x1, float y1, float x2, float y2, float t)
        {
            t = Mathf.Clamp01(t);
            if (t <= 0f) return 0f;
            if (t >= 1f) return 1f;
            // Tìm tham số u có x(u) = t (Newton, lùi về chia đôi nếu đạo hàm quá nhỏ).
            float u = t;
            for (int i = 0; i < 8; i++)
            {
                float x = Coord(x1, x2, u) - t;
                if (Mathf.Abs(x) < 1e-5f) return Coord(y1, y2, u);
                float d = Slope(x1, x2, u);
                if (Mathf.Abs(d) < 1e-6f) break;
                u -= x / d;
            }
            float lo = 0f, hi = 1f;
            u = t;
            for (int i = 0; i < 30; i++)
            {
                float x = Coord(x1, x2, u);
                if (Mathf.Abs(x - t) < 1e-5f) break;
                if (x < t) lo = u; else hi = u;
                u = (lo + hi) * 0.5f;
            }
            return Coord(y1, y2, u);
        }

        private static float Coord(float p1, float p2, float u)
        {
            float v = 1f - u;
            return 3f * v * v * u * p1 + 3f * v * u * u * p2 + u * u * u;
        }

        private static float Slope(float p1, float p2, float u)
        {
            float v = 1f - u;
            return 3f * v * v * p1 + 6f * v * u * (p2 - p1) + 3f * u * u * (1f - p2);
        }
    }
}
