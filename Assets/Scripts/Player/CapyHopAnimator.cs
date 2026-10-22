using UnityEngine;

namespace Coinpybara.Player
{
    /// <summary>
    /// Làm con capy trông như đang đi mà KHÔNG cần xương hay file animation: khi di chuyển thì
    /// nhún từng bước, lắc trái phải, chúi người về trước; đứng yên thì phập phồng như đang thở.
    /// Kiểu "quân cờ biết đi" — hợp với game bàn cờ và chạy với mọi model tĩnh (kể cả model Meshy
    /// chưa rig).
    ///
    /// Cách gắn: đặt script lên object GỐC (object có CapyMover), model capy là object CON kéo vào
    /// ô Visual. Chỉ object con bị nhún/xoay/co giãn; object gốc giữ nguyên độ cao để CapyMover
    /// không bị lệch. Nên để pivot của Visual ở CHÂN capy thì co giãn mới trông như dậm xuống đất.
    ///
    /// Tốc độ được đo từ chính chuyển động của object gốc, nên không phụ thuộc ai di chuyển nó
    /// (TapToMove, CapyWander hay code khác sau này).
    ///
    /// Sau này có model đã rig + animation (Idle/Walk) thì kéo Animator vào ô Animator: script sẽ
    /// gửi tốc độ vào tham số "Speed". Lúc đó tắt Procedural Hop nếu không muốn nhún chồng lên.
    /// </summary>
    public class CapyHopAnimator : MonoBehaviour
    {
        [Tooltip("Object con chua mo hinh capy. De trong = lay object con dau tien.")]
        public Transform visual;

        [Tooltip("Bat/tat nhun nhay bang code. Tat khi da co animation di that tu Animator.")]
        public bool proceduralHop = true;

        [Header("Khi di")]
        [Tooltip("So buoc nhun tren moi don vi quang duong - buoc gan voi quang duong nen di nhanh thi nhun nhanh, khong bi 'truot chan'")]
        public float hopsPerUnit = 2.2f;

        [Tooltip("Do cao moi buoc nhun (don vi world)")]
        public float hopHeight = 0.12f;

        [Tooltip("Goc lac trai phai moi buoc (do)")]
        public float waddleAngle = 7f;

        [Tooltip("Goc chui nguoi ve phia truoc khi dang di (do)")]
        public float leanAngle = 6f;

        [Tooltip("Muc co gian: cham dat thi bep xuong, tren khong thi vuon dai (0 = khong co gian)")]
        [Range(0f, 0.3f)] public float squash = 0.1f;

        [Tooltip("Toc do chuyen giua dang dung va dang di - lon thi doi trang thai gat hon")]
        public float blendSpeed = 6f;

        [Header("Khi dung yen")]
        [Tooltip("Muc phap phong khi tho (0 = dung im)")]
        [Range(0f, 0.1f)] public float breatheAmount = 0.025f;

        [Tooltip("So nhip tho moi giay")]
        public float breathesPerSecond = 0.6f;

        [Header("Animator (tuy chon - cho model da rig)")]
        public Animator animator;

        [Tooltip("Ten tham so float trong Animator Controller nhan toc do di")]
        public string speedParameter = "Speed";

        /// <summary>Tốc độ ngang hiện tại (đơn vị/giây), đã làm mượt.</summary>
        public float CurrentSpeed { get; private set; }

        private Vector3 baseLocalPos;
        private Quaternion baseLocalRot;
        private Vector3 baseLocalScale;
        private Vector3 lastPos;
        private float stepPhase;   // tăng theo quãng đường; mỗi π là một bước nhún
        private float moveBlend;   // 0 = đứng yên, 1 = đang đi
        private float breathOffset;
        private int speedHash;
        private bool hasSpeedParam;

        private void Awake()
        {
            if (visual == null && transform.childCount > 0) visual = transform.GetChild(0);
            if (visual != null)
            {
                baseLocalPos = visual.localPosition;
                baseLocalRot = visual.localRotation;
                baseLocalScale = visual.localScale;
            }

            // Mỗi con thở lệch nhịp nhau — 4 con phập phồng đồng loạt trông như robot.
            breathOffset = Random.value * 10f;

            if (animator != null && !string.IsNullOrEmpty(speedParameter))
            {
                speedHash = Animator.StringToHash(speedParameter);
                foreach (var p in animator.parameters)
                    if (p.nameHash == speedHash && p.type == AnimatorControllerParameterType.Float) hasSpeedParam = true;
            }
        }

        private void OnEnable()
        {
            lastPos = transform.position;
        }

        private void OnDisable()
        {
            if (visual == null) return;
            visual.localPosition = baseLocalPos;
            visual.localRotation = baseLocalRot;
            visual.localScale = baseLocalScale;
        }

        // LateUpdate: đo sau khi CapyMover đã dời object trong Update của frame này.
        private void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            Vector3 delta = transform.position - lastPos;
            delta.y = 0f;
            lastPos = transform.position;
            float dist = delta.magnitude;

            // Bị dịch chuyển tức thời (đặt lại vị trí, dựng lại sân) thì không tính là đi.
            if (dist > 2f) dist = 0f;

            CurrentSpeed = Mathf.Lerp(CurrentSpeed, dist / dt, 1f - Mathf.Exp(-12f * dt));
            bool moving = CurrentSpeed > 0.05f;
            moveBlend = Mathf.MoveTowards(moveBlend, moving ? 1f : 0f, blendSpeed * dt);
            stepPhase += dist * hopsPerUnit * Mathf.PI;

            if (hasSpeedParam) animator.SetFloat(speedHash, CurrentSpeed);

            if (visual == null || !proceduralHop) return;

            // |sin| cho từng bước nhún nảy lên rồi chạm đất; sin đổi dấu mỗi bước nên lắc trái rồi phải.
            float s = Mathf.Sin(stepPhase);
            float hop = Mathf.Abs(s);

            float lift = hop * hopHeight * moveBlend;
            float roll = s * waddleAngle * moveBlend;
            float pitch = leanAngle * moveBlend;

            // Chạm đất (hop≈0) thì bẹp, lên cao (hop≈1) thì vươn. Bẹp/vươn bao nhiêu thì bè/thon
            // ngang một nửa chừng đó, cho thể tích trông như không đổi.
            float stretch = squash * (hop * 2f - 1f) * moveBlend;
            float idle = 1f - moveBlend;
            stretch += Mathf.Sin((Time.time + breathOffset) * breathesPerSecond * 2f * Mathf.PI) * breatheAmount * idle;

            visual.localPosition = baseLocalPos + Vector3.up * lift / Mathf.Max(0.0001f, transform.lossyScale.y);
            // Nhân bên trái: xoay theo trục của object gốc (trục "trước" là hướng đang đi),
            // giữ nguyên phần xoay sửa hướng sẵn có của model.
            visual.localRotation = Quaternion.Euler(pitch, 0f, -roll) * baseLocalRot;
            visual.localScale = Vector3.Scale(baseLocalScale,
                new Vector3(1f - stretch * 0.5f, 1f + stretch, 1f - stretch * 0.5f));
        }
    }
}
