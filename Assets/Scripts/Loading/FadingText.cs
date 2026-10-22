using TMPro;
using UnityEngine;

namespace Coinpybara.Loading
{
    /// <summary>
    /// Đổi chữ của một TMP bằng cách mờ đi rồi hiện lại (nửa thời gian mỗi chiều).
    /// Gọi <see cref="Swap"/> lúc đang đổi dở thì mờ tiếp từ độ mờ hiện tại, không giật.
    /// </summary>
    [RequireComponent(typeof(TextMeshProUGUI))]
    public class FadingText : MonoBehaviour
    {
        [Tooltip("Tổng thời gian mờ đi + hiện lại (giây).")]
        [SerializeField] private float fadeSeconds = 0.15f;

        private TextMeshProUGUI text;
        private string pending;

        private TextMeshProUGUI Text => text != null ? text : (text = GetComponent<TextMeshProUGUI>());

        /// <summary>Đặt chữ ngay, không hiệu ứng.</summary>
        public void Set(string value)
        {
            pending = null;
            Text.text = value;
            Text.alpha = 1f;
        }

        public void Swap(string value)
        {
            if (fadeSeconds <= 0f) Set(value);
            else pending = value;
        }

        private void Update()
        {
            float step = Time.unscaledDeltaTime / (fadeSeconds * 0.5f);
            if (pending != null)
            {
                Text.alpha = Mathf.Max(0f, Text.alpha - step);
                if (Text.alpha > 0f) return;
                Text.text = pending;
                pending = null;
            }
            else if (Text.alpha < 1f)
            {
                Text.alpha = Mathf.Min(1f, Text.alpha + step);
            }
        }
    }
}
