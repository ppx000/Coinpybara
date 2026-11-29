using UnityEngine;
using UnityEngine.EventSystems;

namespace Coinpybara.Menu
{
    /// <summary>
    /// Kéo ngang để xoay capy cưỡi mây (màn hình chính, màn Nhân vật). Chỉ bắt đầu khi bấm TRÚNG capy (collider trên object
    /// này) và không đè lên nút UI. Thả tay thì capy quay tiếp chậm dần rồi ĐỨNG YÊN ở góc đó (user chốt 30/11/2026 —
    /// trước đây để yên 4 giây là tự quay về hướng ban đầu). Ô capy vẽ vào ảnh (Hồ sơ, Phòng chờ) tự xoay trong CapyPortrait.
    ///
    /// Gắn lên object gốc của cụm mây + capy (MenuCapy) — object này có collider bao quanh cả cụm.
    /// CapyCloudRider trên cùng object vẫn chạy bình thường (bồng bềnh, lắc nhẹ).
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class MenuCapySpin : MonoBehaviour
    {
        [Tooltip("Do xoay tren moi pixel keo")]
        [SerializeField] private float degreesPerPixel = 0.4f;
        [Tooltip("Quan tinh sau khi tha tay: van toc giam con bao nhieu phan moi giay (0 = dung ngay)")]
        [Range(0f, 1f)] [SerializeField] private float inertiaKeep = 0.05f;
        [SerializeField] private float maxRayDistance = 100f;

        private Collider hitBox;
        private float yaw, velocity;
        private bool dragging;
        private float lastX;

        private void Awake()
        {
            hitBox = GetComponent<Collider>();
            yaw = transform.localEulerAngles.y;
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;

            // Input cũ tự giả lập chuột từ cú chạm (Input.simulateMouseWithTouches) — một nhánh đủ cho cả hai.
            if (Input.GetMouseButtonDown(0) && !IsPointerOverUI() && PressedOnCapy())
            {
                dragging = true;
                lastX = Input.mousePosition.x;
                velocity = 0f;
            }

            if (dragging)
            {
                if (Input.GetMouseButton(0))
                {
                    float dx = Input.mousePosition.x - lastX;
                    lastX = Input.mousePosition.x;
                    // Kéo sang phải thì mặt capy quay sang phải theo tay.
                    float step = -dx * degreesPerPixel;
                    yaw += step;
                    if (dt > 0f) velocity = step / dt;
                }
                else dragging = false;
            }
            else if (Mathf.Abs(velocity) > 1f)
            {
                yaw += velocity * dt;
                velocity *= Mathf.Pow(inertiaKeep, dt);
            }
            else velocity = 0f;

            transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
        }

        private bool PressedOnCapy()
        {
            var cam = Camera.main;
            if (cam == null || hitBox == null) return false;
            return hitBox.Raycast(cam.ScreenPointToRay(Input.mousePosition), out _, maxRayDistance);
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
