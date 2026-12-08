using UnityEngine;
using UnityEngine.UI;

namespace Coinpybara.UI
{
    /// <summary>
    /// Hoạ tiết nền lặp trôi chéo (nền động số 5 của bàn giao Màn chọn màn mục 2.1 / 10.1): ô <see cref="tileSize"/> đơn vị khung,
    /// trôi <see cref="tileSize"/> theo cả x lẫn y mỗi <see cref="period"/> giây (CSS background-position 0 0 → 120px 120px).
    /// Chỉ trôi khi <see cref="MotionLevel.BackgroundMoves"/> (Chất lượng Cao); mức khác đứng yên ở vị trí gốc.
    /// Texture phải để Wrap Repeat (TutorialArt.Pattern).
    /// </summary>
    [RequireComponent(typeof(RawImage))]
    public class PatternDrift : MonoBehaviour
    {
        public float tileSize = 120f;
        public float period = 7f;

        private RawImage img;
        private RectTransform rt;
        private float t;

        private void Awake()
        {
            img = GetComponent<RawImage>();
            rt = (RectTransform)transform;
        }

        private void LateUpdate()
        {
            if (MotionLevel.BackgroundMoves) t = (t + Time.unscaledDeltaTime / period) % 1f;
            else t = 0f;
            var size = rt.rect.size;
            if (tileSize <= 0f || size.x <= 0f || size.y <= 0f) return;
            float w = size.x / tileSize, h = size.y / tileSize;
            // Nền trôi sang phải-xuống = toạ độ UV lùi trái-lên (UV y của Unity hướng lên).
            img.uvRect = new Rect(-t, t, w, h);
        }
    }
}
