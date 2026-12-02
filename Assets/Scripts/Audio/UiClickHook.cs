using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Coinpybara.Audio
{
    /// <summary>
    /// Tiếng bấm của MỘT nút — thành phần riêng trên chính nút đó, nghe cú chạm (IPointerClickHandler) song song với Button
    /// (rà lỗi 02/12 #35, user chốt). Trước đây tiếng bấm là một listener trong onClick: code các bảng trong ván gọi
    /// onClick.RemoveAllListeners() lúc hiện bảng là xoá luôn tiếng bấm (đặt giá, bỏ qua, chọn thẻ, xúc xắc… mất tiếng).
    /// Nút bị khoá / đang ẩn thì không kêu (như onClick). <see cref="UiClickSound"/> tự gắn, không gắn tay.
    /// </summary>
    [DisallowMultipleComponent]
    public class UiClickHook : MonoBehaviour, IPointerClickHandler
    {
        /// <summary>Mã âm (ui_tap, ui_back, ui_tab, ui_toggle).</summary>
        public string soundId;
        private Button button;

        private void Awake() => button = GetComponent<Button>();

        public void OnPointerClick(PointerEventData eventData)
        {
            if (eventData.button != PointerEventData.InputButton.Left || string.IsNullOrEmpty(soundId)) return;
            if (button == null) button = GetComponent<Button>();
            if (button == null || !button.IsActive() || !button.IsInteractable()) return;
            AudioService.Play(soundId);
        }
    }
}
