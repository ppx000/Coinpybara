using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Coinpybara.Player;
using Coinpybara.Enums;

namespace Coinpybara.Dice
{
    public class DiceManager : MonoBehaviour
    {
        public static DiceManager Instance { get; private set; }

        [Header("Nhip tung xuc xac")]
        [Tooltip("Cho xuc xac nam phang TOI DA bay nhieu giay (ThrowSync). Binh thuong Dice3DView bao som hon nhieu " +
                 "— ket qua lo ngay luc xuc xac dung. Truoc 28/10/2026 day la moc co dinh 2.3s.")]
        [SerializeField] private float diceShowSeconds = 2.3f;

        [Tooltip("Xuc xac vua nam phang thi doi them bay nhieu giay roi moi lo ket qua (mot nhip cho mat kip doc)")]
        [SerializeField] private float revealBeatSeconds = 0.15f;

        [Tooltip("Cho toi da khi phai mo phong tai cho (khong co cu bake hop) — lau hon diceShowSeconds")]
        [SerializeField] private float maxThrowWaitSeconds = 4f;

        [Tooltip("Sau khi lo ket qua (tuong hien len, o khay loe), giu bao lau roi moi moi luot tung tiep")]
        [SerializeField] private float afterRevealDelay = 0.9f;

        [Tooltip("Nghi them bao nhieu giay sau luot tung cuoi cung")]
        [SerializeField] private float afterLastRollDelay = 0.5f;

        /// <summary>Cho Minigame dùng chung một nhịp chờ hoạt ảnh.</summary>
        public float DiceShowSeconds => diceShowSeconds;

        /// <summary>
        /// Chờ cục xúc xắc vừa tung nằm phẳng trên bàn (Dice3DView báo qua ThrowSync), thêm một nhịp ngắn.
        /// Mọi chỗ tung xúc xắc (tìm bảo vật, thẻ Cơ hội, minigame) đều chờ bằng hàm này trước khi tính kết quả.
        /// Không có Dice3DView trong scene thì gần như không chờ.
        /// </summary>
        public IEnumerator WaitForDiceShown()
        {
            yield return Core.ThrowSync.WaitSettled(Core.ThrowSync.Kind.Dice, Mathf.Max(diceShowSeconds, maxThrowWaitSeconds));
            if (revealBeatSeconds > 0f) yield return new WaitForSeconds(revealBeatSeconds);
        }

        /// <summary>
        /// Cục xúc xắc BẮT ĐẦU lăn. Chỉ dành cho hoạt ảnh — lúc này kết quả chưa được
        /// đưa vào dữ liệu, nên không view nào được phép nói ra số này là trúng hay hụt.
        /// </summary>
        public event Action<PlayerController, int> OnDiceRollStarted;

        /// <summary>Xúc xắc đã DỪNG và bảo vật đã được cộng — giờ mới được lộ kết quả.</summary>
        public event Action<PlayerController, int, bool> OnSingleDiceResult;
        public event Action<PlayerController, List<int>> OnBatchDiceCompleted;

        /// <summary>Xúc xắc KHÔNG dùng để tìm bảo vật (thẻ Cơ hội, Minigame...). Tham số cuối là tên hiệu ứng để hiển thị.</summary>
        public event Action<PlayerController, int, string> OnUtilityDiceRolled;

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
            }
            else
            {
                Destroy(gameObject);
            }
        }

        // Kết quả định sẵn cho màn hướng dẫn. Rỗng (ván thường) thì tung ngẫu nhiên như cũ.
        private readonly Queue<int> scriptedRolls = new Queue<int>();

        /// <summary>Xếp hàng các kết quả xúc xắc định sẵn — lần tung kế tiếp lấy phần tử đầu.</summary>
        public void QueueScriptedRolls(IEnumerable<int> values)
        {
            scriptedRolls.Clear();
            if (values == null) return;
            foreach (int v in values) scriptedRolls.Enqueue(Mathf.Clamp(v, 1, 6));
        }

        public int RollD6()
        {
            if (scriptedRolls.Count > 0)
            {
                int v = scriptedRolls.Dequeue();
                Debug.Log($"[DiceManager] Xuc xac kich ban -> {v} (con {scriptedRolls.Count} ket qua dinh san)");
                return v;
            }
            return UnityEngine.Random.Range(1, 7);
        }

        /// <summary>
        /// Đổ 1d6 cho một hiệu ứng bất kỳ (không phải tìm bảo vật) và bắn event để UI hiển thị.
        /// Luôn dùng hàm này thay vì RollD6() trực tiếp, nếu không người chơi sẽ không thấy kết quả.
        /// </summary>
        public int RollD6For(PlayerController player, string context)
        {
            int value = RollD6();
            Debug.Log($"[DiceManager] {player?.playerName} do 1d6 ({context}) -> {value}");
            OnUtilityDiceRolled?.Invoke(player, value, context);
            return value;
        }

        public IEnumerator RollDiceForRelicRoutine(PlayerController player, int totalRolls, Action onComplete = null)
        {
            if (player == null || totalRolls <= 0)
            {
                onComplete?.Invoke();
                yield break;
            }

            Debug.Log($"[DiceManager] {player.playerName} bat dau {totalRolls} luot do xuc xac tim bao vat!");
            List<int> results = new List<int>();

            // Suốt cả chuỗi tung, đèn phải chiếu vào NGƯỜI ĐANG TUNG — không phải người
            // đang tới lượt rút bài. Hai người này thường khác nhau: A rút bài, B thắng đấu giá.
            Coinpybara.Core.TurnSpotlight.Push(player);
            try
            {
                for (int i = 0; i < totalRolls; i++)
                {
                    // Ngắt nhịp từng lượt: người chơi thật có 5 giây để bấm nút, hết giờ thì tự tung.
                    // Không có DiceRollPrompt trong scene thì bước này bỏ qua, game vẫn chạy.
                    yield return UI.DiceRollPrompt.WaitFor(player);

                    int rollValue = RollD6();
                    results.Add(rollValue);

                    // 1. Cục xúc xắc lăn. Chưa đụng vào dữ liệu: cộng bảo vật ở đây thì tượng
                    //    nhô lên và bảng kết quả hô "NHẬN BẢO VẬT" ngay lúc xúc xắc vừa bắt đầu
                    //    lăn — lộ kết quả trước cả khi người chơi kịp nhìn mặt xúc xắc.
                    OnDiceRollStarted?.Invoke(player, rollValue);
                    yield return WaitForDiceShown();

                    // 2. Xúc xắc đã dừng — giờ mới tính điểm và lộ kết quả.
                    bool isNew = player.AddRelic(rollValue);
                    Debug.Log($"[DiceManager] Luot {i + 1}/{totalRolls}: Do trung {rollValue} -> " +
                              (isNew ? $"NHAN DUOC BAO VAT #{rollValue}!" : "Da co roi (Hut bao vat)."));

                    OnSingleDiceResult?.Invoke(player, rollValue, isNew);
                    yield return new WaitForSeconds(afterRevealDelay);
                }
            }
            finally
            {
                Coinpybara.Core.TurnSpotlight.Pop();
            }

            yield return new WaitForSeconds(afterLastRollDelay);
            OnBatchDiceCompleted?.Invoke(player, results);
            onComplete?.Invoke();
        }
    }
}
