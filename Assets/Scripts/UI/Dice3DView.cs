using System.Collections;
using UnityEngine;
using Coinpybara.Dice;
using Coinpybara.Player;

namespace Coinpybara.UI
{
    /// <summary>
    /// Cục xúc xắc 6 mặt 3D. Bất kỳ ai tung ra số nào thì cục xúc xắc cũng hiện to giữa màn hình,
    /// lăn một lúc rồi dừng đúng ở mặt vừa tung được — để cả bàn cùng nhìn thấy kết quả.
    ///
    /// Cục xúc xắc là con của Main Camera nên luôn nằm giữa khung hình với cùng một kích thước,
    /// bất kể camera đang ngắm đâu và sân to nhỏ ra sao.
    ///
    /// Script đặt trên [Canvas_TabletopUI], KHÔNG đặt trên chính cục xúc xắc.
    /// </summary>
    public class Dice3DView : MonoBehaviour
    {
        [Header("Cuc xuc xac")]
        [Tooltip("GameObject cuc xuc xac 3D — con cua Main Camera. Se duoc bat/tat tu dong.")]
        [SerializeField] private GameObject diceCube;

        [Header("Nhip")]
        // Tong mot luot ~2.1s (pop 0.18 + lan 0.6 + dung 0.35 + giu 0.8 + thu 0.18).
        // Cong 0.4s nghi = 2.5s, xap xi perRollDelay ben DiceManager — hai ben chay song song
        // thi tuong bao vat moi hien len dung luc cuc xuc xac dung lai.
        [Tooltip("Lan bao lau truoc khi dung lai")]
        [SerializeField] private float tumbleDuration = 0.6f;

        [Tooltip("Thoi gian xoay ve dung mat ket qua")]
        [SerializeField] private float settleDuration = 0.35f;

        [Tooltip("Giu nguyen bao lau sau khi dung de nguoi choi kip nhin")]
        [SerializeField] private float holdSeconds = 0.8f;

        [Tooltip("Nghi bao lau giua hai lan tung lien tiep — de khong lan thanh mot mach kho doc")]
        [SerializeField] private float restBetweenRolls = 0.4f;

        [Tooltip("Toc do lan, vong/giay")]
        [SerializeField] private float tumbleSpeed = 520f;

        [Header("Hieu ung")]
        [Tooltip("Cuc xuc xac phong to tu 0 len cho nay khi hien ra")]
        [SerializeField] private float popScale = 1f;
        [SerializeField] private float popDuration = 0.18f;

        private Transform cube;
        private Coroutine routine;

        // Thẻ có thể cho nhiều lượt tung liên tiếp. Xếp hàng chứ không cắt ngang nhau —
        // cắt ngang thì cục xúc xắc lăn thành một mạch và không đọc được kết quả nào.
        private readonly System.Collections.Generic.Queue<int> pending =
            new System.Collections.Generic.Queue<int>();

        /// <summary>
        /// Pháp tuyến của từng mặt trong toạ độ cục xúc xắc. Xúc xắc chuẩn có hai mặt đối
        /// nhau cộng lại bằng 7: 1↔6, 2↔5, 3↔4.
        /// </summary>
        private static Vector3 FaceNormal(int value)
        {
            switch (value)
            {
                case 1:  return Vector3.up;
                case 2:  return Vector3.forward;
                case 3:  return Vector3.right;
                case 4:  return Vector3.left;
                case 5:  return Vector3.back;
                default: return Vector3.down;   // 6
            }
        }

        private void Awake()
        {
            if (diceCube != null)
            {
                cube = diceCube.transform;
                diceCube.SetActive(false);
            }
        }

        private void Start() => Subscribe();
        private void OnDestroy() => Unsubscribe();

        private void Subscribe()
        {
            if (DiceManager.Instance != null)
            {
                // Lăn theo sự kiện BẮT ĐẦU, không phải sự kiện kết quả — kết quả chỉ được
                // lộ ra sau khi cục xúc xắc này dừng lại.
                DiceManager.Instance.OnDiceRollStarted -= HandleRelicDice;
                DiceManager.Instance.OnDiceRollStarted += HandleRelicDice;

                DiceManager.Instance.OnUtilityDiceRolled -= HandleUtilityDice;
                DiceManager.Instance.OnUtilityDiceRolled += HandleUtilityDice;
            }
        }

        private void Unsubscribe()
        {
            if (DiceManager.Instance != null)
            {
                DiceManager.Instance.OnDiceRollStarted -= HandleRelicDice;
                DiceManager.Instance.OnUtilityDiceRolled -= HandleUtilityDice;
            }
        }

        private void HandleRelicDice(PlayerController player, int value) => Show(value);
        private void HandleUtilityDice(PlayerController player, int value, string context) => Show(value);

        /// <summary>Xếp thêm một lần tung vào hàng đợi. Lần trước chạy xong mới tới lần này.</summary>
        public void Show(int value)
        {
            if (cube == null || value < 1 || value > 6) return;
            pending.Enqueue(value);
            if (routine == null) routine = StartCoroutine(DrainQueueRoutine());
        }

        private IEnumerator DrainQueueRoutine()
        {
            // Giữ chốt suốt cả chuỗi tung: GameManager sẽ đợi xem xong rồi mới sang lượt,
            // thay vì rút thẻ mới trong lúc xúc xắc còn đang lăn.
            Coinpybara.Core.PresentationGate.Acquire();
            try
            {
                while (pending.Count > 0)
                {
                    yield return RollRoutine(pending.Dequeue());
                    // Nghỉ giữa hai lần tung để mắt kịp tách hai kết quả ra.
                    if (pending.Count > 0) yield return new WaitForSeconds(restBetweenRolls);
                }
            }
            finally
            {
                Coinpybara.Core.PresentationGate.Release();
                routine = null;
            }
        }

        private IEnumerator RollRoutine(int value)
        {
            diceCube.SetActive(true);

            // Xoay sao cho mặt cần xem quay về phía camera. Cục xúc xắc là con của camera,
            // camera nhìn theo +Z cục bộ, nên mặt hướng về ta là -Z cục bộ.
            // Dùng FromToRotation thay vì bảng góc gõ tay — khỏi sai chiều quay.
            Quaternion target = Quaternion.FromToRotation(FaceNormal(value), Vector3.back);

            // 1. Bung ra
            float t = 0f;
            Vector3 start = Vector3.zero, full = Vector3.one * popScale;
            while (t < popDuration)
            {
                t += Time.deltaTime;
                cube.localScale = Vector3.Lerp(start, full, t / popDuration);
                cube.localRotation *= Quaternion.Euler(Random.onUnitSphere * tumbleSpeed * Time.deltaTime);
                yield return null;
            }
            cube.localScale = full;

            // 2. Lăn
            Vector3 axis = Random.onUnitSphere;
            t = 0f;
            while (t < tumbleDuration)
            {
                t += Time.deltaTime;
                cube.localRotation *= Quaternion.AngleAxis(tumbleSpeed * Time.deltaTime, axis);
                yield return null;
            }

            // 3. Dừng đúng mặt
            Quaternion from = cube.localRotation;
            t = 0f;
            while (t < settleDuration)
            {
                t += Time.deltaTime;
                float k = Mathf.SmoothStep(0f, 1f, t / settleDuration);
                cube.localRotation = Quaternion.Slerp(from, target, k);
                yield return null;
            }
            cube.localRotation = target;

            // 4. Giữ rồi thu về
            yield return new WaitForSeconds(holdSeconds);

            t = 0f;
            while (t < popDuration)
            {
                t += Time.deltaTime;
                cube.localScale = Vector3.Lerp(full, Vector3.zero, t / popDuration);
                yield return null;
            }

            cube.localScale = full;
            diceCube.SetActive(false);
        }
    }
}
