using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Coinpybara.Menu
{
    /// <summary>
    /// Kéo nút đi đâu cũng được; thả ra thì nút tự lùi về cạnh màn hình gần nhất (Figma
    /// Gameplay_SettingsButton_Drag). Không né bảng góc (user chốt 04/11/2026).
    ///
    /// Kéo xong thì nút neo vào đúng cạnh đó, nên đổi tỉ lệ màn hình nút vẫn bám mép.
    /// Bấm (không kéo) vẫn là bấm; đã kéo thì OnBeginDrag huỷ cú click (uGUI không tự huỷ khi
    /// Button và script này cùng một object).
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public class DragToEdge : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        [Tooltip("Cach mep man hinh bay nhieu (don vi Canvas)")]
        [SerializeField] private float edgeMargin = 26f;

        [Tooltip("Lui ve canh trong bao lau")]
        [SerializeField] private float snapSeconds = 0.18f;

        [Tooltip("Quang sang hien trong luc keo")]
        [SerializeField] private GameObject dragGlow;

        private RectTransform rt;
        private RectTransform area;
        private Vector2 grabOffset;
        private Coroutine snapRoutine;

        private void Awake()
        {
            rt = (RectTransform)transform;
            area = rt.parent as RectTransform;
            if (dragGlow != null) dragGlow.SetActive(false);
        }

        public void OnBeginDrag(PointerEventData e)
        {
            // Đã kéo thì thả tay ra không tính là bấm. Phải tự huỷ: Button nằm cùng object với script này,
            // uGUI chỉ tự huỷ click khi object nhận kéo khác object nhận bấm. Nút lại chạy theo ngón tay,
            // lúc thả vẫn nằm dưới ngón tay, nên không huỷ thì onClick chạy và mở bảng Cài đặt.
            e.eligibleForClick = false;
            if (area == null) return;
            if (snapRoutine != null) { StopCoroutine(snapRoutine); snapRoutine = null; }
            ToCenterAnchor();
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(area, e.position, e.pressEventCamera, out var p))
                grabOffset = rt.anchoredPosition - p;
            if (dragGlow != null) dragGlow.SetActive(true);
        }

        public void OnDrag(PointerEventData e)
        {
            if (area == null) return;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(area, e.position, e.pressEventCamera, out var p))
                rt.anchoredPosition = Clamp(p + grabOffset);
        }

        public void OnEndDrag(PointerEventData e)
        {
            if (dragGlow != null) dragGlow.SetActive(false);
            if (area == null) return;
            snapRoutine = StartCoroutine(SnapRoutine());
        }

        /// <summary>Neo giữa vùng, toạ độ tính từ tâm — để kéo theo con trỏ cho dễ.</summary>
        private void ToCenterAnchor()
        {
            Vector3 world = rt.position;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.position = world;
        }

        private Vector2 Clamp(Vector2 p)
        {
            Rect a = area.rect;
            Vector2 half = rt.rect.size * 0.5f;
            p.x = Mathf.Clamp(p.x, a.xMin + edgeMargin + half.x, a.xMax - edgeMargin - half.x);
            p.y = Mathf.Clamp(p.y, a.yMin + edgeMargin + half.y, a.yMax - edgeMargin - half.y);
            return p;
        }

        private IEnumerator SnapRoutine()
        {
            Rect a = area.rect;
            Vector2 half = rt.rect.size * 0.5f;
            Vector2 p = Clamp(rt.anchoredPosition);

            // Cạnh gần nhất: trái, phải, dưới, trên.
            float dl = p.x - a.xMin, dr = a.xMax - p.x, db = p.y - a.yMin, dt = a.yMax - p.y;
            float m = Mathf.Min(Mathf.Min(dl, dr), Mathf.Min(db, dt));
            Vector2 target = p;
            if (m == dl) target.x = a.xMin + edgeMargin + half.x;
            else if (m == dr) target.x = a.xMax - edgeMargin - half.x;
            else if (m == db) target.y = a.yMin + edgeMargin + half.y;
            else target.y = a.yMax - edgeMargin - half.y;

            Vector2 from = rt.anchoredPosition;
            float t = 0f;
            while (t < snapSeconds)
            {
                t += Time.unscaledDeltaTime;
                float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / snapSeconds));
                rt.anchoredPosition = Vector2.Lerp(from, target, k);
                yield return null;
            }
            rt.anchoredPosition = target;
            AnchorToEdge(m == dl ? 0 : m == dr ? 1 : m == db ? 2 : 3);
            snapRoutine = null;
        }

        /// <summary>Chuyển neo sang cạnh vừa bám (giữ nguyên chỗ trên màn hình).</summary>
        private void AnchorToEdge(int edge)
        {
            Rect a = area.rect;
            Vector3 world = rt.position;
            Vector2 c = rt.anchoredPosition;   // tính từ tâm vùng
            float nx = Mathf.InverseLerp(a.xMin, a.xMax, c.x), ny = Mathf.InverseLerp(a.yMin, a.yMax, c.y);
            Vector2 anchor = edge == 0 ? new Vector2(0f, ny) : edge == 1 ? new Vector2(1f, ny)
                           : edge == 2 ? new Vector2(nx, 0f) : new Vector2(nx, 1f);
            rt.anchorMin = rt.anchorMax = anchor;
            rt.position = world;
        }
    }
}
