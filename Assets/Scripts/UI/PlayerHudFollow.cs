using UnityEngine;

namespace Coinpybara.UI
{
    /// <summary>
    /// Giữ thanh HUD 2D luôn bám đúng nhân vật 3D của người chơi, ở mọi tỉ lệ màn hình.
    ///
    /// Lý do cần script này: 4 trạm người chơi nằm ở toạ độ world cố định, còn HUD thì neo vào mép màn hình.
    /// Khi đổi từ 16:9 sang 21:9 (hoặc thu nhỏ cửa sổ), nhân vật dịch đi mà HUD đứng yên -> thanh tên/xu
    /// không còn chỉ đúng con capybara nào. Script này chiếu vị trí 3D lên màn hình mỗi frame để khắc phục.
    ///
    /// Yêu cầu: RectTransform của HUD phải có Anchor = Middle/Center và Pivot = (0.5, 0.5).
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public class PlayerHudFollow : MonoBehaviour
    {
        [Header("Muc tieu 3D")]
        [Tooltip("Keo Station (hoac PlayerModel) 3D cua nguoi choi nay vao day")]
        [SerializeField] private Transform target3D;

        [Tooltip("Nang diem bam len cao bao nhieu met trong khong gian 3D (de HUD khong de len dau nhan vat)")]
        [SerializeField] private float worldHeightOffset = 1.6f;

        [Header("Bu tru tren man hinh")]
        [Tooltip("Dich chuyen them theo pixel sau khi chieu (theo do phan giai tham chieu cua Canvas)")]
        [SerializeField] private Vector2 screenOffset = Vector2.zero;

        [Header("Gioi han trong man hinh")]
        [SerializeField] private bool clampInsideScreen = true;

        [Tooltip("Khoang cach toi thieu toi mep man hinh (pixel)")]
        [SerializeField] private float edgePadding = 12f;

        [Header("Muot")]
        [Tooltip("0 = bam cung tuc thi. Lon hon 0 = truot muot (giay)")]
        [SerializeField] private float smoothTime = 0f;

        private RectTransform rect;
        private RectTransform canvasRect;
        private Canvas parentCanvas;
        private Camera targetCamera;
        private Vector2 velocity;

        private void Awake()
        {
            rect = GetComponent<RectTransform>();
            parentCanvas = GetComponentInParent<Canvas>();
            if (parentCanvas != null)
            {
                parentCanvas = parentCanvas.rootCanvas;
                canvasRect = parentCanvas.GetComponent<RectTransform>();
            }
        }

        private void LateUpdate()
        {
            if (target3D == null || canvasRect == null) return;

            if (targetCamera == null)
            {
                targetCamera = Camera.main;
                if (targetCamera == null) return;
            }

            Vector3 worldPoint = target3D.position + Vector3.up * worldHeightOffset;
            Vector3 screenPoint = targetCamera.WorldToScreenPoint(worldPoint);

            // Muc tieu nam sau lung camera -> an HUD di
            if (screenPoint.z < 0f)
            {
                SetChildrenVisible(false);
                return;
            }
            SetChildrenVisible(true);

            // Canvas Screen Space - Overlay thi truyen camera = null, cac che do khac thi truyen worldCamera
            Camera uiCamera = (parentCanvas != null && parentCanvas.renderMode == RenderMode.ScreenSpaceOverlay)
                ? null
                : (parentCanvas != null ? parentCanvas.worldCamera : null);

            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screenPoint, uiCamera, out Vector2 localPoint))
            {
                return;
            }

            localPoint += screenOffset;

            if (clampInsideScreen)
            {
                Vector2 canvasHalf = canvasRect.rect.size * 0.5f;
                Vector2 selfHalf = rect.rect.size * 0.5f;
                float maxX = canvasHalf.x - selfHalf.x - edgePadding;
                float maxY = canvasHalf.y - selfHalf.y - edgePadding;
                localPoint.x = Mathf.Clamp(localPoint.x, -maxX, maxX);
                localPoint.y = Mathf.Clamp(localPoint.y, -maxY, maxY);
            }

            rect.anchoredPosition = (smoothTime > 0f)
                ? Vector2.SmoothDamp(rect.anchoredPosition, localPoint, ref velocity, smoothTime)
                : localPoint;
        }

        private void SetChildrenVisible(bool visible)
        {
            if (rect.localScale.x > 0f == visible) return;
            rect.localScale = visible ? Vector3.one : Vector3.zero;
        }
    }
}
