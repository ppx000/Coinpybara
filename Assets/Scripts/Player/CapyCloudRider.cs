using UnityEngine;

namespace Coinpybara.Player
{
    /// <summary>
    /// Capybara cưỡi mây: cả cụm mây + capy bồng bềnh lên xuống, chúi về trước khi bay, nghiêng
    /// người khi rẽ; mây phồng xẹp nhè nhẹ; con capy ngồi trên có quán tính riêng (tăng tốc thì
    /// ngửa ra sau, phanh thì chúi tới). Không cần xương hay animation — chỉ xoay/dời transform.
    ///
    /// Cấu trúc prefab (Coinpybara ▸ Dựng sân đấu tự dựng, qua CloudBuilder):
    ///   Player_Capy (CapyMover, script này…)   ← CapyMover dời object này, giữ nguyên độ cao
    ///     └ Visual                             ← bồng bềnh + nghiêng
    ///         ├ Cloud                          ← phồng xẹp; con Sparkles là hạt lấp lánh
    ///         └ Rider                          ← con capy; pivot ở chỗ ngồi
    ///
    /// Tốc độ và hướng rẽ đo từ chính chuyển động của object gốc, nên ai di chuyển nó cũng được
    /// (TapToMove, CapyWander…). Đừng gắn chung với CapyHopAnimator — hai script cùng điều khiển Visual.
    /// </summary>
    public class CapyCloudRider : MonoBehaviour
    {
        [Tooltip("Object con chua ca may va capy - phan nay bong benh va nghieng")]
        public Transform visual;

        [Tooltip("Dam may - phong xep nhe cho trong mem. De trong thi bo qua.")]
        public Transform cloud;

        [Tooltip("Object chua con capy ngoi tren may - co them chut quan tinh rieng. De trong thi bo qua.")]
        public Transform rider;

        [Header("Bong benh")]
        [Tooltip("Bien do troi len xuong (don vi world)")]
        public float bobHeight = 0.07f;

        [Tooltip("So nhip troi len xuong moi giay")]
        public float bobsPerSecond = 0.45f;

        [Tooltip("Lac nhe sang hai ben khi dung yen (do)")]
        public float idleSwayAngle = 2.5f;

        [Tooltip("May phong ra / xep lai bao nhieu (0 = khong)")]
        [Range(0f, 0.1f)] public float cloudBreathe = 0.035f;

        [Header("Khi bay")]
        [Tooltip("Toc do ung voi muc chui toi da - nen bang Move Speed cua CapyMover")]
        public float referenceSpeed = 2.5f;

        [Tooltip("Goc chui ve phia truoc khi bay het toc (do)")]
        public float leanAngle = 10f;

        [Tooltip("Nghieng khi re: so do nghieng tren moi (do/giay) toc do xoay")]
        public float bankPerTurnRate = 0.04f;

        [Tooltip("Goc nghieng toi da khi re (do)")]
        public float maxBankAngle = 15f;

        [Tooltip("Capy ngua ra sau khi tang toc, chui toi khi phanh: so do tren moi (don vi/giay^2)")]
        public float riderInertia = 0.8f;

        [Tooltip("Goc ngua/chui toi da cua capy tren may (do)")]
        public float maxRiderTilt = 8f;

        [Tooltip("Do muot khi chuyen trang thai - lon thi phan ung gat hon")]
        public float smoothing = 8f;

        private Vector3 visualBasePos;
        private Quaternion visualBaseRot;
        private Quaternion riderBaseRot;
        private Vector3 cloudBaseScale = Vector3.one;
        private Vector3 lastPos;
        private float lastYaw;
        private float speed, accel, lean, bank, riderTilt;
        private float phase;

        private void Awake()
        {
            if (visual != null)
            {
                visualBasePos = visual.localPosition;
                visualBaseRot = visual.localRotation;
            }
            if (rider != null) riderBaseRot = rider.localRotation;
            if (cloud != null) cloudBaseScale = cloud.localScale;

            // Mỗi con trôi lệch nhịp nhau — 4 đám mây nhấp nhô đồng loạt trông như máy.
            phase = Random.value * 10f;
        }

        private void OnEnable()
        {
            lastPos = transform.position;
            lastYaw = transform.eulerAngles.y;
        }

        private void OnDisable()
        {
            if (visual != null)
            {
                visual.localPosition = visualBasePos;
                visual.localRotation = visualBaseRot;
            }
            if (rider != null) rider.localRotation = riderBaseRot;
            if (cloud != null) cloud.localScale = cloudBaseScale;
        }

        // LateUpdate: đo sau khi CapyMover đã dời và xoay object trong Update của frame này.
        private void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f || visual == null) return;

            Vector3 delta = transform.position - lastPos;
            delta.y = 0f;
            lastPos = transform.position;
            float dist = delta.magnitude;
            if (dist > 2f) dist = 0f;   // bị đặt lại vị trí tức thời thì không tính là bay

            float yaw = transform.eulerAngles.y;
            float yawRate = Mathf.DeltaAngle(lastYaw, yaw) / dt;
            lastYaw = yaw;

            float k = 1f - Mathf.Exp(-smoothing * dt);
            float newSpeed = Mathf.Lerp(speed, dist / dt, k);
            accel = Mathf.Lerp(accel, (newSpeed - speed) / dt, k);
            speed = newSpeed;

            float speed01 = Mathf.Clamp01(speed / Mathf.Max(0.01f, referenceSpeed));
            lean = Mathf.Lerp(lean, leanAngle * speed01, k);
            bank = Mathf.Lerp(bank, Mathf.Clamp(yawRate * bankPerTurnRate, -maxBankAngle, maxBankAngle), k);
            riderTilt = Mathf.Lerp(riderTilt, Mathf.Clamp(-accel * riderInertia, -maxRiderTilt, maxRiderTilt), k);

            float t = (Time.time + phase) * bobsPerSecond * 2f * Mathf.PI;
            float bob = Mathf.Sin(t) * bobHeight;
            float sway = Mathf.Sin(t * 0.5f) * idleSwayAngle * (1f - speed01);

            visual.localPosition = visualBasePos + Vector3.up * bob / Mathf.Max(0.0001f, transform.lossyScale.y);
            // Nhân bên trái = xoay theo trục của object gốc (trục "trước" là hướng đang bay).
            // Rẽ phải (yaw tăng) thì nghiêng sang phải: quay âm quanh trục Z.
            visual.localRotation = Quaternion.Euler(lean, 0f, -bank + sway) * visualBaseRot;

            if (rider != null) rider.localRotation = Quaternion.Euler(riderTilt, 0f, 0f) * riderBaseRot;

            if (cloud != null && cloudBreathe > 0f)
            {
                // Lệch pha với nhịp trôi: mây phồng ra khi đang hạ xuống, như đệm bông bị nén.
                float b = Mathf.Sin(t + 1.2f) * cloudBreathe;
                cloud.localScale = Vector3.Scale(cloudBaseScale, new Vector3(1f + b, 1f - b * 0.6f, 1f + b));
            }
        }
    }
}
