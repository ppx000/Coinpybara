using UnityEngine;
using UnityEngine.EventSystems;

namespace Coinpybara.TutorialSelect
{
    /// <summary>
    /// Băng thẻ (1072×290 của khung mockup): hứng cú vuốt ngang rồi chuyển cho <see cref="TutorialSelectController"/>.
    /// Thẻ và nút con nằm trong băng nên cú vuốt bắt đầu trên thẻ vẫn nổi lên tới đây; cú chạm thì thẻ / nút tự nhận.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public class TutorialSelectBand : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        [SerializeField] private TutorialSelectController controller;

        public void OnBeginDrag(PointerEventData e) => controller.BandBeginDrag(e);
        public void OnDrag(PointerEventData e) => controller.BandDrag(e);
        public void OnEndDrag(PointerEventData e) => controller.BandEndDrag(e);
    }
}
