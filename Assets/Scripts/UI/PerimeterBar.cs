using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Coinpybara.UI
{
    /// <summary>
    /// Viền chạy theo chu vi một hình chữ nhật bo góc, vẽ thẳng bằng mesh nên nét luôn sắc ở mọi cỡ màn hình.
    /// Dùng cho ba kiểu viền của bảng góc (Figma PlayerPanel):
    ///   • Spotlight — vòng sáng kín (fill = 1) kèm quầng mờ;
    ///   • Timed / TimedUrgent — vạch thời gian GIẢM DẦN: bắt đầu ở giữa cạnh trên, chạy theo chiều kim đồng hồ,
    ///     dài bằng fill × chu vi (Figma "Viền thời gian");
    ///   • Warning — viền sọc hai màu (dashLength > 0).
    ///
    /// Đường viền nằm ở inset tính từ mép rect vào trong (âm = ra ngoài). Quầng (glowWidth) toả ra hai phía,
    /// mờ dần từ glowColor về trong suốt.
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public class PerimeterBar : MaskableGraphic
    {
        [Header("Hinh")]
        [Tooltip("Ban kinh bo goc cua duong vien (don vi Canvas)")]
        [SerializeField] private float radius = 32f;
        [Tooltip("Duong vien cach mep rect vao trong bao nhieu (am = ra ngoai)")]
        [SerializeField] private float inset = 3f;
        [SerializeField] private float lineWidth = 6f;

        [Header("Do dai")]
        [Tooltip("1 = kin vong. Nho hon thi chi ve tu giua canh tren, theo chieu kim dong ho")]
        [Range(0f, 1f)] [SerializeField] private float fill = 1f;

        [Header("Quang sang")]
        [SerializeField] private float glowWidth = 0f;
        [SerializeField] private Color glowColor = new Color(1f, 1f, 1f, 0f);

        [Header("Soc (Warning)")]
        [Tooltip("0 = net lien. Lon hon 0 thi xen ke color va dashColor moi doan dai bay nhieu")]
        [SerializeField] private float dashLength = 0f;
        [SerializeField] private Color dashColor = Color.black;

        private const int ArcSegments = 8;
        private readonly List<Vector2> path = new List<Vector2>();
        private readonly List<float> dist = new List<float>();

        public float Fill
        {
            get => fill;
            set { value = Mathf.Clamp01(value); if (Mathf.Approximately(value, fill)) return; fill = value; SetVerticesDirty(); }
        }

        public Color GlowColor
        {
            get => glowColor;
            set { if (glowColor == value) return; glowColor = value; SetVerticesDirty(); }
        }

        public void Configure(float radius, float inset, float lineWidth, float glowWidth)
        {
            this.radius = radius;
            this.inset = inset;
            this.lineWidth = lineWidth;
            this.glowWidth = glowWidth;
            SetVerticesDirty();
        }

        public void SetDash(float length, Color other)
        {
            dashLength = length;
            dashColor = other;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (fill <= 0.0001f) return;

            BuildPath();
            float total = dist[dist.Count - 1];
            float end = total * fill;

            if (glowWidth > 0f && glowColor.a > 0f)
            {
                var clear = glowColor; clear.a = 0f;
                // Hai dải mờ hai bên nét: trong suốt ở mép ngoài, đậm ở sát nét.
                Strip(vh, end, lineWidth * 0.5f, lineWidth * 0.5f + glowWidth, glowColor, clear, false);
                Strip(vh, end, -lineWidth * 0.5f, -lineWidth * 0.5f - glowWidth, glowColor, clear, false);
            }
            Strip(vh, end, -lineWidth * 0.5f, lineWidth * 0.5f, color, color, dashLength > 0f);
        }

        /// <summary>
        /// Một dải chạy dọc đường từ điểm đầu tới <paramref name="end"/>, lệch khỏi đường từ offA tới offB
        /// (dương = ra ngoài). Màu ca ở phía offA, cb ở phía offB.
        /// </summary>
        private void Strip(VertexHelper vh, float end, float offA, float offB, Color ca, Color cb, bool dashed)
        {
            int start = vh.currentVertCount;
            int n = 0;
            for (int i = 0; i < path.Count; i++)
            {
                float d = dist[i];
                Vector2 p, nrm;
                if (d > end)
                {
                    if (i == 0) break;
                    float k = Mathf.InverseLerp(dist[i - 1], d, end);
                    p = Vector2.Lerp(path[i - 1], path[i], k);
                    nrm = Normal(i - 1);
                    Emit(vh, p, nrm, offA, offB, ColorAt(ca, end, dashed), ColorAt(cb, end, dashed));
                    n++;
                    break;
                }
                p = path[i];
                nrm = Normal(i);
                Emit(vh, p, nrm, offA, offB, ColorAt(ca, d, dashed), ColorAt(cb, d, dashed));
                n++;

                // Sọc: chèn điểm ngay tại mép đổi màu để hai màu không loang vào nhau.
                if (dashed && i + 1 < path.Count)
                {
                    float next = Mathf.Min(dist[i + 1], end);
                    float edge = (Mathf.Floor(d / dashLength) + 1f) * dashLength;
                    while (edge < next)
                    {
                        float k = Mathf.InverseLerp(d, dist[i + 1], edge);
                        var q = Vector2.Lerp(path[i], path[i + 1], k);
                        Emit(vh, q, nrm, offA, offB, ColorAt(ca, edge - 0.01f, true), ColorAt(cb, edge - 0.01f, true));
                        Emit(vh, q, nrm, offA, offB, ColorAt(ca, edge + 0.01f, true), ColorAt(cb, edge + 0.01f, true));
                        n += 2;
                        edge += dashLength;
                    }
                }
            }
            for (int i = 0; i + 1 < n; i++)
            {
                int a = start + i * 2;
                vh.AddTriangle(a, a + 1, a + 3);
                vh.AddTriangle(a, a + 3, a + 2);
            }
        }

        private Color ColorAt(Color c, float d, bool dashed)
        {
            if (!dashed) return c;
            bool other = Mathf.FloorToInt(d / dashLength) % 2 == 1;
            if (!other) return c;
            var o = dashColor; o.a *= c.a / Mathf.Max(0.0001f, color.a);
            return o;
        }

        private static void Emit(VertexHelper vh, Vector2 p, Vector2 n, float offA, float offB, Color ca, Color cb)
        {
            vh.AddVert(p + n * offA, ca, Vector2.zero);
            vh.AddVert(p + n * offB, cb, Vector2.zero);
        }

        /// <summary>Pháp tuyến hướng ra ngoài tại điểm i (trung bình hai đoạn kề).</summary>
        private Vector2 Normal(int i)
        {
            Vector2 a = path[Mathf.Max(0, i - 1)], b = path[Mathf.Min(path.Count - 1, i + 1)];
            var t = (b - a).normalized;
            return new Vector2(-t.y, t.x);   // đi theo chiều kim đồng hồ → bên trái (xoay +90°) là ngoài
        }

        /// <summary>
        /// Chu vi bo góc, bắt đầu ở giữa cạnh trên, theo chiều kim đồng hồ, khép kín.
        /// </summary>
        private void BuildPath()
        {
            path.Clear();
            dist.Clear();
            var r = rectTransform.rect;
            float x0 = r.xMin + inset, x1 = r.xMax - inset, y0 = r.yMin + inset, y1 = r.yMax - inset;
            float rad = Mathf.Clamp(radius - inset, 0f, Mathf.Min(x1 - x0, y1 - y0) * 0.5f);

            path.Add(new Vector2((x0 + x1) * 0.5f, y1));
            Arc(new Vector2(x1 - rad, y1 - rad), rad, 90f, 0f);      // trên-phải
            Arc(new Vector2(x1 - rad, y0 + rad), rad, 0f, -90f);     // dưới-phải
            Arc(new Vector2(x0 + rad, y0 + rad), rad, -90f, -180f);  // dưới-trái
            Arc(new Vector2(x0 + rad, y1 - rad), rad, 180f, 90f);    // trên-trái
            path.Add(path[0]);

            float acc = 0f;
            dist.Add(0f);
            for (int i = 1; i < path.Count; i++)
            {
                acc += Vector2.Distance(path[i - 1], path[i]);
                dist.Add(acc);
            }
        }

        private void Arc(Vector2 c, float rad, float fromDeg, float toDeg)
        {
            for (int s = 0; s <= ArcSegments; s++)
            {
                float a = Mathf.Lerp(fromDeg, toDeg, s / (float)ArcSegments) * Mathf.Deg2Rad;
                path.Add(c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * rad);
            }
        }
    }
}
