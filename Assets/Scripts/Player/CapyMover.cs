using System;
using UnityEngine;

namespace Coinpybara.Player
{
    /// <summary>
    /// Cho con capybara đi từ từ tới một điểm trên sân: tăng tốc nhẹ lúc bắt đầu, đi đều, chậm lại
    /// khi gần tới, và xoay mặt theo hướng đi. Chỉ lo "đi" — ai ra lệnh là việc của TapToMove
    /// (người chơi chạm vào sân) hoặc CapyWander (bot đi dạo).
    ///
    /// Không dùng physics: capy đi xuyên qua capy khác và lá bài giữa sân.
    /// </summary>
    public class CapyMover : MonoBehaviour
    {
        [Header("Toc do")]
        [Tooltip("Toc do di deu (don vi/giay)")]
        public float moveSpeed = 2.5f;

        [Tooltip("Mat bao lau de tang tu dung yen len toc do deu (giay)")]
        public float accelerationTime = 0.25f;

        [Tooltip("Bat dau cham lai khi con cach dich bao xa")]
        public float brakeDistance = 0.8f;

        [Tooltip("Toc do xoay mat theo huong di (do/giay)")]
        public float turnSpeed = 540f;

        [Header("Gioi han san")]
        [Tooltip("Tam cua mat san (world)")]
        public Vector3 fieldCenter = Vector3.zero;

        [Tooltip("Capy chi di trong hinh vuong nay quanh tam san - nua canh san tru di ban kinh capy, " +
                 "de khong leo len go. Trinh dung san tu dien.")]
        public float fieldHalfSize = 4.3f;

        /// <summary>Bắn khi đã tới nơi — cho hiệu ứng hay bot biết để làm việc tiếp theo.</summary>
        public event Action OnArrived;

        public bool IsMoving { get; private set; }
        public Vector3 Destination { get; private set; }

        private float speed;

        /// <summary>
        /// Đang bị giam (JailCageView): mọi lệnh đi đều bị bỏ qua — ai gọi cũng vậy — để lồng không bao giờ chụp hụt.
        /// Bật thì dừng ngay bước đang đi.
        /// </summary>
        public bool Locked
        {
            get => locked;
            set { locked = value; if (value) Stop(); }
        }
        private bool locked;

        /// <summary>Đi tới <paramref name="worldPoint"/>. Điểm nằm ngoài sân thì bị kéo vào mép sân. Đang bị giam thì bỏ qua.</summary>
        public void MoveTo(Vector3 worldPoint)
        {
            if (locked) return;
            Destination = ClampToField(worldPoint);
            IsMoving = true;
        }

        public void Stop()
        {
            IsMoving = false;
            speed = 0f;
        }

        /// <summary>Kéo một điểm vào trong vùng được đi, giữ nguyên độ cao hiện tại của capy.</summary>
        public Vector3 ClampToField(Vector3 p)
        {
            p.x = Mathf.Clamp(p.x, fieldCenter.x - fieldHalfSize, fieldCenter.x + fieldHalfSize);
            p.z = Mathf.Clamp(p.z, fieldCenter.z - fieldHalfSize, fieldCenter.z + fieldHalfSize);
            p.y = transform.position.y;
            return p;
        }

        private void Update()
        {
            if (!IsMoving || locked) return;

            Vector3 pos = transform.position;
            Vector3 toTarget = Destination - pos;
            toTarget.y = 0f;
            float dist = toTarget.magnitude;

            if (dist < 0.01f)
            {
                transform.position = Destination;
                Stop();
                OnArrived?.Invoke();
                return;
            }

            // Tốc độ mong muốn giảm dần trong đoạn phanh, nhưng không xuống dưới 20% — không thì
            // càng gần càng chậm, mãi không tới nơi.
            float wanted = moveSpeed * Mathf.Max(0.2f, Mathf.Clamp01(dist / Mathf.Max(0.01f, brakeDistance)));
            float accel = moveSpeed / Mathf.Max(0.01f, accelerationTime);
            speed = Mathf.MoveTowards(speed, wanted, accel * Time.deltaTime);

            Vector3 dir = toTarget / dist;
            transform.position = pos + dir * Mathf.Min(speed * Time.deltaTime, dist);

            var look = Quaternion.LookRotation(dir, Vector3.up);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, look, turnSpeed * Time.deltaTime);
        }
    }
}
