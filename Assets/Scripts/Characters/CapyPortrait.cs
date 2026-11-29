using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Coinpybara.Characters
{
    /// <summary>
    /// Capy 3D cưỡi mây hiện trong một ô UI (Phòng chờ, pop-up Hồ sơ — HANDOFF Chơi online bản 2 mục 5.4, 5.6): lúc chạy tạo
    /// một cụm capy-trên-mây riêng (prefab Resources/Online/CapyRig, dựng bằng Coinpybara ▸ Dựng giao diện online) đặt thật xa
    /// sân khấu chính, một máy quay riêng chụp cụm đó vào RenderTexture nền trong suốt, rồi hiện lên <see cref="target"/>.
    /// Nhờ vậy capy luôn nằm đúng ô của bố cục ở mọi tỉ lệ màn hình. Ô tắt thì máy quay cũng tắt.
    /// Kéo ngang trên ô để xoay capy (user chốt 30/11/2026): buông ra trôi thêm chút rồi đứng yên. Tự xoay cụm capy — KHÔNG
    /// dùng MenuCapySpin (nó bắt buộc có collider, mà cụm CapyRig đã bỏ collider → gắn không được, capy không xoay).
    /// </summary>
    [RequireComponent(typeof(RawImage))]
    public class CapyPortrait : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        public const string RigResource = "Online/CapyRig";

        [Tooltip("Canh anh vuong (px) cua RenderTexture")]
        public int textureSize = 512;
        [Tooltip("Xoay cum capy (do). 160 = nhin cheo ve may quay nhu man hinh chinh")]
        public float yaw = 160f;
        public float fieldOfView = 30f;
        [Tooltip("Khoang cach may quay. Capy to qua thi tang")]
        public float distance = 4.6f;
        [Tooltip("Diem nhin (cao). Tang = capy tut xuong")]
        public float lookY = 0.75f;
        public float pitch = 10f;

        private static int nextSlot;

        private RawImage target;
        private RenderTexture texture;
        private Camera cam;
        private Transform holder;
        private CapyStage stage;
        private Transform rigT;
        private float yawNow, spinVelocity;
        private bool spinHeld;
        private const float DegreesPerPixel = 0.4f;
        private const float InertiaKeep = 0.05f;
        private string pending;

        private void Awake()
        {
            target = GetComponent<RawImage>();
            target.color = Color.white;
            target.raycastTarget = true;   // nhận cú kéo để xoay capy
        }

        /// <summary>Hiện nhân vật <paramref name="characterId"/> (ShopIds.*).</summary>
        public void Show(string characterId)
        {
            pending = characterId;
            if (!Ensure()) return;
            stage.Show(characterId);
        }

        private bool Ensure()
        {
            if (stage != null) return true;
            var prefab = Resources.Load<GameObject>(RigResource);
            if (prefab == null)
            {
                Debug.LogError($"[CapyPortrait] Thiếu Resources/{RigResource}.prefab — chạy Coinpybara ▸ Dựng giao diện online.");
                return false;
            }

            // Mỗi ô một chỗ riêng, cách xa nhau và xa sân khấu chính (máy quay chính chỉ nhìn 60 đơn vị).
            int slot = nextSlot++;
            holder = new GameObject("[CapyPortrait] " + name).transform;
            holder.position = new Vector3(1000f + slot * 50f, -1000f, 0f);

            var rig = Instantiate(prefab, holder);
            rig.transform.localPosition = Vector3.zero;
            rig.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            stage = rig.GetComponent<CapyStage>();
            rigT = rig.transform;
            yawNow = yaw;
            if (stage == null)
            {
                Debug.LogError($"[CapyPortrait] Resources/{RigResource}.prefab thiếu CapyStage — chạy lại Coinpybara ▸ Dựng giao diện online.");
                return false;
            }

            texture = new RenderTexture(textureSize, textureSize, 24, RenderTextureFormat.ARGB32) { name = "CapyPortrait", antiAliasing = 2 };
            var camGo = new GameObject("Camera", typeof(Camera));
            camGo.transform.SetParent(holder, false);
            cam = camGo.GetComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0f, 0f, 0f, 0f);
            cam.fieldOfView = fieldOfView;
            cam.nearClipPlane = 0.3f;
            cam.farClipPlane = 20f;
            cam.targetTexture = texture;
            var look = new Vector3(0f, lookY, 0f);
            camGo.transform.localPosition = look + Quaternion.Euler(pitch, 0f, 0f) * new Vector3(0f, 0f, -distance);
            camGo.transform.localRotation = Quaternion.LookRotation(look - camGo.transform.localPosition);
            target.texture = texture;
            return true;
        }

        public void OnBeginDrag(PointerEventData e) { spinHeld = true; spinVelocity = 0f; }

        public void OnDrag(PointerEventData e)
        {
            if (rigT == null) return;
            // Kéo sang phải thì mặt capy quay sang phải theo tay (như MenuCapySpin).
            float step = -e.delta.x * DegreesPerPixel;
            yawNow += step;
            rigT.localRotation = Quaternion.Euler(0f, yawNow, 0f);
            float dt = Time.unscaledDeltaTime;
            if (dt > 0f) spinVelocity = step / dt;
        }

        public void OnEndDrag(PointerEventData e) => spinHeld = false;

        private void Update()
        {
            if (rigT == null || spinHeld || Mathf.Abs(spinVelocity) <= 1f) { spinVelocity = spinHeld ? spinVelocity : 0f; return; }
            float dt = Time.unscaledDeltaTime;
            yawNow += spinVelocity * dt;
            spinVelocity *= Mathf.Pow(InertiaKeep, dt);
            rigT.localRotation = Quaternion.Euler(0f, yawNow, 0f);
        }

        private void OnEnable()
        {
            if (cam != null) cam.enabled = true;
            if (holder != null) holder.gameObject.SetActive(true);
            if (stage == null && !string.IsNullOrEmpty(pending)) Show(pending);
        }

        private void OnDisable()
        {
            if (cam != null) cam.enabled = false;
            if (holder != null) holder.gameObject.SetActive(false);
        }

        private void OnDestroy()
        {
            if (holder != null) Destroy(holder.gameObject);
            if (texture != null)
            {
                texture.Release();
                Destroy(texture);
            }
        }
    }
}
