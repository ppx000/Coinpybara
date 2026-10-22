using UnityEngine;

namespace Coinpybara.Player
{
    /// <summary>
    /// Bot thỉnh thoảng tự đi dạo: đứng nghỉ một lúc, rồi đi tới một điểm ngẫu nhiên gần đó.
    /// Dùng chung CapyMover với người chơi thật, nên đi đứng y hệt nhau.
    /// </summary>
    [RequireComponent(typeof(CapyMover))]
    public class CapyWander : MonoBehaviour
    {
        [Tooltip("Dung nghi bao lau giua hai lan di dao (giay, min - max)")]
        public Vector2 idleSeconds = new Vector2(4f, 9f);

        [Tooltip("Moi lan di xa toi da bao nhieu tinh tu cho dang dung")]
        public float wanderRadius = 2.5f;

        [Tooltip("Di cham hon nguoi choi mot chut cho ra dang di dao (nhan voi Move Speed cua CapyMover)")]
        [Range(0.2f, 1f)] public float speedFactor = 0.6f;

        private CapyMover mover;
        private float baseSpeed;
        private float nextWalkAt;

        private void Awake()
        {
            mover = GetComponent<CapyMover>();
            baseSpeed = mover.moveSpeed;
        }

        private void OnEnable()
        {
            ScheduleNext();
        }

        private void OnDisable()
        {
            if (mover != null) mover.moveSpeed = baseSpeed;
        }

        private void Update()
        {
            if (mover.IsMoving || Time.time < nextWalkAt) return;

            Vector2 step = Random.insideUnitCircle * wanderRadius;
            // Bước quá ngắn nhìn như giật tại chỗ — đi ít nhất một nửa bán kính.
            if (step.magnitude < wanderRadius * 0.5f) step = step.normalized * wanderRadius * 0.5f;
            if (step == Vector2.zero) step = Vector2.right * wanderRadius * 0.5f;

            mover.moveSpeed = baseSpeed * speedFactor;
            mover.MoveTo(transform.position + new Vector3(step.x, 0f, step.y));
            ScheduleNext();
        }

        private void ScheduleNext()
        {
            // Mốc tính từ lúc bắt đầu đi, nên thời gian đi cũng nằm trong khoảng nghỉ này.
            nextWalkAt = Time.time + Random.Range(idleSeconds.x, idleSeconds.y);
        }
    }
}
