using UnityEngine;
using UnityEngine.EventSystems;

namespace Coinpybara.Menu
{
    /// <summary>
    /// Kéo ngang để xoay capy ở giữa màn hình chính. Chỉ bắt đầu khi bấm TRÚNG capy (collider trên object
    /// này) và không đè lên nút UI. Thả tay thì capy quay tiếp chậm dần; để yên một lúc thì tự quay về
    /// hướng ban đầu.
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
        [Tooltip("De yen bao nhieu giay thi quay ve huong ban dau (0 = khong quay ve)")]
        [SerializeField] private float returnDelay = 4f;
        [Tooltip("Toc do quay ve (lon = nhanh)")]
        [SerializeField] private float returnSpeed = 3f;
        [SerializeField] private float maxRayDistance = 100f;

        private Collider hitBox;
        private float baseYaw, yaw, velocity, idleTime;
        private bool dragging;
        private float lastX;

        private void Awake()
        {
            hitBox = GetComponent<Collider>();
            baseYaw = yaw = transform.localEulerAngles.y;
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
                    idleTime = 0f;
                }
                else dragging = false;
            }
            else if (Mathf.Abs(velocity) > 1f)
            {
                yaw += velocity * dt;
                velocity *= Mathf.Pow(inertiaKeep, dt);
                idleTime = 0f;
            }
            else
            {
                velocity = 0f;
                idleTime += dt;
                if (returnDelay > 0f && idleTime >= returnDelay)
                {
                    // Quay về theo đường ngắn nhất, không xoay ngược cả vòng.
                    float target = yaw + Mathf.DeltaAngle(yaw, baseYaw);
                    yaw = Mathf.Lerp(yaw, target, 1f - Mathf.Exp(-returnSpeed * dt));
                }
            }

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
