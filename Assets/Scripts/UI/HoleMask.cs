using UnityEngine;
using UnityEngine.UI;

namespace Coinpybara.UI
{
    /// <summary>
    /// Nền tối khoét sáng một ô chữ nhật BO GÓC (Figma "Nền tối khoét sáng"), kèm khung sáng quanh ô.
    ///
    /// uGUI không khoét lỗ được nếu không viết shader, nên nền tối là 4 tấm bao quanh ô cộng 4 mảnh góc
    /// (vuông, khuyết một phần tư hình tròn) lấp chỗ bo. Cả 8 mảnh đều chặn chạm, nên chỉ ô sáng là bấm xuyên
    /// xuống được — kể cả khi chỗ đó là vật 3D (lá bài, khay), vì không có UI nào đè lên.
    ///
    /// Mọi mảnh neo giữa canvasRect, pivot góc dưới-trái, đặt bằng toạ độ local của canvasRect.
    /// Mảnh góc vẽ cho góc trên-trái; ba góc kia xoay 90° / 180° / 270°.
    /// </summary>
    public class HoleMask : MonoBehaviour
    {
        [SerializeField] private RectTransform canvasRect;

        [Tooltip("Tren, duoi, trai, phai")]
        [SerializeField] private RectTransform[] dims = new RectTransform[4];

        [Tooltip("Goc tren-trai, tren-phai, duoi-phai, duoi-trai")]
        [SerializeField] private RectTransform[] corners = new RectTransform[4];

        [Tooltip("Khung sang quanh o (anh 9-slice). De trong cung duoc.")]
        [SerializeField] private Image frame;

        [Tooltip("Ban kinh bo goc cua o sang")]
        [SerializeField] private float radius = 24f;

        [Tooltip("Net khung nam ngoai o bay nhieu (= do day net thi mep trong cua net trung mep o sang)")]
        [SerializeField] private float frameOutset = 5f;

        [Tooltip("Le quang sang nuong san quanh anh khung: trai, duoi, phai, tren (Baked.pad)")]
        [SerializeField] private Vector4 framePad;

        [Tooltip("Khung nhap nhay")]
        [SerializeField] private bool pulseFrame = true;

        public RectTransform CanvasRect => canvasRect;

        /// <summary>Khoét ô <paramref name="hole"/> (toạ độ local của canvasRect).</summary>
        public void Show(Rect hole)
        {
            Rect c = canvasRect.rect;
            hole.xMin = Mathf.Max(c.xMin, hole.xMin);
            hole.yMin = Mathf.Max(c.yMin, hole.yMin);
            hole.xMax = Mathf.Min(c.xMax, hole.xMax);
            hole.yMax = Mathf.Min(c.yMax, hole.yMax);

            Place(dims[0], c.xMin, hole.yMax, c.xMax, c.yMax);
            Place(dims[1], c.xMin, c.yMin, c.xMax, hole.yMin);
            Place(dims[2], c.xMin, hole.yMin, hole.xMin, hole.yMax);
            Place(dims[3], hole.xMax, hole.yMin, c.xMax, hole.yMax);

            float r = Mathf.Min(radius, Mathf.Min(hole.width, hole.height) * 0.5f);
            PlaceCorner(corners[0], hole.xMin, hole.yMax - r, r, 0f);
            PlaceCorner(corners[1], hole.xMax - r, hole.yMax - r, r, -90f);
            PlaceCorner(corners[2], hole.xMax - r, hole.yMin, r, 180f);
            PlaceCorner(corners[3], hole.xMin, hole.yMin, r, 90f);

            if (frame != null)
            {
                frame.gameObject.SetActive(true);
                // Ảnh khung có lề quầng sáng bao quanh nét — nới thêm lề đó, không thì nét lọt vào trong ô.
                Place(frame.rectTransform, hole.xMin - frameOutset - framePad.x, hole.yMin - frameOutset - framePad.y,
                      hole.xMax + frameOutset + framePad.z, hole.yMax + frameOutset + framePad.w);
                if (pulseFrame)
                {
                    var col = frame.color;
                    col.a = 0.65f + 0.35f * Mathf.Sin(Time.unscaledTime * 4f);
                    frame.color = col;
                }
            }
        }

        /// <summary>Phủ tối cả màn hình, không khoét.</summary>
        public void Cover()
        {
            Rect c = canvasRect.rect;
            Place(dims[0], c.xMin, c.yMin, c.xMax, c.yMax);
            for (int i = 1; i < dims.Length; i++) Place(dims[i], 0f, 0f, 0f, 0f);
            HideCornersAndFrame();
        }

        /// <summary>Không phủ gì (vẫn bật, nhưng mọi mảnh co về 0).</summary>
        public void Clear()
        {
            for (int i = 0; i < dims.Length; i++) Place(dims[i], 0f, 0f, 0f, 0f);
            HideCornersAndFrame();
        }

        private void HideCornersAndFrame()
        {
            foreach (var k in corners) if (k != null) k.gameObject.SetActive(false);
            if (frame != null) frame.gameObject.SetActive(false);
        }

        /// <summary>Đổi màn hình sang toạ độ local của canvasRect (Canvas Screen Space Overlay).</summary>
        public Rect ScreenToCanvas(Rect screen)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screen.min, null, out Vector2 a);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screen.max, null, out Vector2 b);
            return Rect.MinMaxRect(a.x, a.y, b.x, b.y);
        }

        private static void PlaceCorner(RectTransform rt, float x, float y, float r, float rot)
        {
            if (rt == null) return;
            rt.gameObject.SetActive(r > 0.5f);
            // Pivot giữa để xoay tại chỗ: đặt theo tâm mảnh.
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(x + r * 0.5f, y + r * 0.5f);
            rt.sizeDelta = new Vector2(r, r);
            rt.localRotation = Quaternion.Euler(0f, 0f, rot);
        }

        private static void Place(RectTransform rt, float x0, float y0, float x1, float y1)
        {
            if (rt == null) return;
            rt.pivot = Vector2.zero;
            rt.anchoredPosition = new Vector2(x0, y0);
            rt.sizeDelta = new Vector2(Mathf.Max(0f, x1 - x0), Mathf.Max(0f, y1 - y0));
        }
    }
}
