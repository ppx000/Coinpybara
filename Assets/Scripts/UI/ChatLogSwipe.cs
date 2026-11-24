using UnityEngine;
using UnityEngine.EventSystems;

namespace Coinpybara.UI
{
    /// <summary>
    /// Gắn trên bảng nhật ký (cùng object với ScrollRect): chuyển cú kéo cho ChatLogDrawer để vuốt sang phải thì thu.
    /// Unity gọi mọi handler trên cùng object, nên ScrollRect vẫn nhận kéo dọc như cũ.
    /// </summary>
    public class ChatLogSwipe : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        [SerializeField] private ChatLogDrawer drawer;

        public void OnBeginDrag(PointerEventData e) { if (drawer != null) drawer.BeginSwipe(e); }

        // Cần có để Unity coi object này nhận kéo (OnBeginDrag / OnEndDrag chỉ tới khi có IDragHandler).
        public void OnDrag(PointerEventData e) { }

        public void OnEndDrag(PointerEventData e) { if (drawer != null) drawer.EndSwipe(e); }
    }
}
