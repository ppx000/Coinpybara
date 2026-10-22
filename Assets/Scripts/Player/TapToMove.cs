using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Coinpybara.Player
{
    /// <summary>
    /// Chạm (hoặc click) vào chỗ trống trên mặt sân thì con capy này đi tới đó.
    ///
    /// "Chỗ trống" = tia từ camera trúng MẶT SÂN trước tiên. Trúng lá bài, chồng bài, gờ, hay đang
    /// chạm lên nút UI thì bỏ qua — nên không giành click của CardZoomView. Capy không có collider
    /// nên tia đi xuyên qua chúng: chạm lên một con capy là chạm xuống sân bên dưới.
    ///
    /// Dấu tại điểm chạm là một prefab bất kỳ (ô Marker Prefab): mặc định là vòng tròn mờ dần,
    /// muốn hiệu ứng riêng (particle, decal...) thì kéo prefab khác vào, không cần sửa code.
    /// </summary>
    [RequireComponent(typeof(CapyMover))]
    public class TapToMove : MonoBehaviour
    {
        [Tooltip("ID nguoi choi dieu khien con capy nay - de lay mau cho dau cham")]
        public int playerId = 0;

        [Tooltip("Collider cua mat san. Chi cham trung collider nay moi tinh la cham vao cho trong.")]
        public Collider groundCollider;

        [Tooltip("De trong = Camera.main")]
        public Camera raycastCamera;

        [Tooltip("Tia dai toi da")]
        public float maxRayDistance = 200f;

        [Header("Dau tai diem cham")]
        [Tooltip("Prefab hien o diem cham. Bat ky prefab nao cung duoc; co TapMarkerRing thi duoc to mau nguoi choi.")]
        public GameObject markerPrefab;

        [Tooltip("Xoa dau sau bao nhieu giay. 0 = de prefab tu lo (vd. particle tu huy)")]
        public float markerLifetime = 0.8f;

        [Tooltip("Nang dau len khoi mat san mot chut de khong nhap nhay voi mat san")]
        public float markerLift = 0.02f;

        /// <summary>Bắn mỗi lần chạm hợp lệ, kèm điểm đích (đã kéo vào trong sân) — để gắn thêm hiệu ứng/âm thanh.</summary>
        public event Action<Vector3> OnTapMove;

        private CapyMover mover;
        private GameObject currentMarker;

        private void Awake()
        {
            mover = GetComponent<CapyMover>();
        }

        private void Update()
        {
            // Input cũ tự giả lập chuột từ cú chạm (Input.simulateMouseWithTouches) — một nhánh đủ cho cả hai.
            if (!Input.GetMouseButtonDown(0)) return;
            if (IsPointerOverUI()) return;

            var cam = (raycastCamera != null) ? raycastCamera : Camera.main;
            if (cam == null || groundCollider == null) return;

            // Raycast (không phải RaycastAll): chỉ lấy vật đầu tiên tia chạm — nó phải là mặt sân.
            if (!Physics.Raycast(cam.ScreenPointToRay(Input.mousePosition), out RaycastHit hit, maxRayDistance)) return;
            if (hit.collider != groundCollider) return;

            Vector3 dest = mover.ClampToField(hit.point);
            mover.MoveTo(dest);
            ShowMarker(new Vector3(dest.x, hit.point.y + markerLift, dest.z));
            OnTapMove?.Invoke(dest);
        }

        private void ShowMarker(Vector3 at)
        {
            if (markerPrefab == null) return;

            // Chạm liên tục thì chỉ giữ một dấu — dấu cũ biến ngay, không để rải đầy sân.
            if (currentMarker != null) Destroy(currentMarker);

            currentMarker = Instantiate(markerPrefab, at, Quaternion.identity);
            var ring = currentMarker.GetComponent<TapMarkerRing>();
            if (ring != null) ring.Play(PlayerPalette.Get(playerId), markerLifetime);

            if (markerLifetime > 0f) Destroy(currentMarker, markerLifetime);
        }

        private static bool IsPointerOverUI()
        {
            var es = EventSystem.current;
            if (es == null) return false;
            // Với cú chạm phải hỏi đúng ngón đó; không truyền id thì Unity chỉ kiểm tra con trỏ chuột.
            if (Input.touchCount > 0) return es.IsPointerOverGameObject(Input.GetTouch(0).fingerId);
            return es.IsPointerOverGameObject();
        }
    }
}
