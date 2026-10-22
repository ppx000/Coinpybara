using UnityEngine;

namespace Coinpybara.Loading
{
    /// <summary>
    /// Co RectTransform (đang phủ kín Canvas) vào vùng an toàn của màn hình — tránh tai thỏ, bo góc.
    /// Cập nhật lại khi xoay máy hoặc đổi độ phân giải.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public class SafeAreaFitter : MonoBehaviour
    {
        private Rect applied;
        private Vector2Int screen;

        private void Awake() => Apply();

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
            rt.anchorMin = new Vector2(applied.xMin / screen.x, applied.yMin / screen.y);
            rt.anchorMax = new Vector2(applied.xMax / screen.x, applied.yMax / screen.y);
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }
    }
}
