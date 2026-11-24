using UnityEngine;
using UnityEngine.UI;

namespace Coinpybara.Settings
{
    /// <summary>
    /// Vòng icon Ø68 đầu một dòng cài đặt (HANDOFF Cài đặt mục 3.3). Màu vòng = Image.color trên ảnh tròn trắng.
    /// Dòng có bật/tắt: vòng là nút (<see cref="button"/>); tắt thì đổi sang icon gạch chéo, vòng xám (grayscale) và
    /// mờ 0,55. Dựng bằng SettingsPopupBuilder.
    /// </summary>
    public class SettingsRow : MonoBehaviour
    {
        public Image circle;
        public Image glyph;
        public CanvasGroup group;
        [Tooltip("Chi dong co bat/tat (am thanh, rung, thong bao)")]
        public Button button;
        public Color color = Color.white;
        public Sprite onSprite;
        public Sprite offSprite;

        public void SetOn(bool on)
        {
            if (glyph != null) glyph.sprite = on || offSprite == null ? onSprite : offSprite;
            if (circle != null) circle.color = on ? color : Grayscale(color);
            if (group != null) group.alpha = on ? 1f : 0.55f;
        }

        /// <summary>CSS grayscale(1): độ sáng theo hệ số Rec. 709.</summary>
        private static Color Grayscale(Color c)
        {
            float l = 0.2126f * c.r + 0.7152f * c.g + 0.0722f * c.b;
            return new Color(l, l, l, c.a);
        }
    }
}
