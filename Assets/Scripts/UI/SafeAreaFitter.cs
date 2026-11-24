using UnityEngine;

namespace Coinpybara.UI
{
    /// <summary>
    /// Co RectTransform (đang phủ kín cha) vào vùng an toàn của màn hình — tránh tai thỏ, nốt ruồi, bo góc.
    /// Lề trái/phải chừa ĐỀU hai bên theo bên lớn hơn (user chốt 17/11/2026): bố cục vẫn cân giữa,
    /// xoay máy 180° không nhảy. Trên/dưới theo đúng vùng an toàn hệ điều hành báo.
    /// Cập nhật lại khi xoay máy hoặc đổi độ phân giải.
    ///
    /// Chạy cả lúc chưa Play (23/11/2026): Device Simulator vẽ tai thỏ ngay trong Editor, nên khung cũng phải co
    /// theo thì nhìn mới đúng. Neo do script "lái" (DrivenRectTransformTracker, như LayoutGroup) — không ghi vào
    /// scene, mở scene không bị đánh dấu đã sửa.
    ///
    /// Nền và lớp phủ tối KHÔNG đặt trong khung này (chúng phải phủ kín cả màn hình).
    /// </summary>
    [ExecuteAlways]
    [RequireComponent(typeof(RectTransform))]
    public class SafeAreaFitter : MonoBehaviour
    {
        private Rect applied;
        private Vector2Int screen;
        private DrivenRectTransformTracker tracker;

        /// <summary>Vùng an toàn (pixel màn hình) với lề trái/phải bằng nhau.</summary>
        public static Rect SymmetricSafeArea()
        {
            Rect s = Screen.safeArea;
            float w = Screen.width;
            float side = Mathf.Max(s.xMin, w - s.xMax);
            return Rect.MinMaxRect(side, s.yMin, w - side, s.yMax);
        }

        private void OnEnable() => Apply();

        private void OnDisable() => tracker.Clear();

        private void Update()
        {
            if (Screen.safeArea != applied || Screen.width != screen.x || Screen.height != screen.y) Apply();
        }

        private void Apply()
        {
            applied = Screen.safeArea;
            screen = new Vector2Int(Screen.width, Screen.height);
            if (screen.x <= 0 || screen.y <= 0) return;

            var rt = (RectTransform)transform;
            tracker.Clear();
            tracker.Add(this, rt, DrivenTransformProperties.Anchors | DrivenTransformProperties.SizeDelta |
                                  DrivenTransformProperties.AnchoredPosition);

            Rect safe = SymmetricSafeArea();
            rt.anchorMin = new Vector2(safe.xMin / screen.x, safe.yMin / screen.y);
            rt.anchorMax = new Vector2(safe.xMax / screen.x, safe.yMax / screen.y);
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }
    }
}
