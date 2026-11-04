using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Coinpybara.Enums;
using Coinpybara.Player;

namespace Coinpybara.Dice
{
    public class CoinFlipManager : MonoBehaviour
    {
        public static CoinFlipManager Instance { get; private set; }

        /// <summary>
        /// Đồng xu BẮT ĐẦU bay. Chỉ dành cho hoạt ảnh (CoinFlip3DView) — view nào nghe sự kiện này
        /// cũng không được nói ra kết quả, đồng xu còn đang lật.
        /// </summary>
        public event Action<PlayerController, CoinSide> OnCoinFlipStarted;

        /// <summary>Đồng xu đã rơi xuống nằm yên — giờ mới được lộ SẤP / NGỬA.</summary>
        public event Action<PlayerController, CoinSide> OnCoinFlipResult;

        [Tooltip("Cho dong xu nam phang TOI DA bay nhieu giay (ThrowSync). Binh thuong CoinFlip3DView bao som hon " +
                 "— SAP/NGUA lo ngay luc dong xu dung. Truoc 28/10/2026 day la moc co dinh.")]
        [SerializeField] private float coinRevealSeconds = 2.2f;

        [Tooltip("Dong xu vua nam phang thi doi them bay nhieu giay roi moi lo ket qua")]
        [SerializeField] private float coinRevealBeat = 0.15f;

        [Tooltip("Lo ket qua xong, cho bay nhieu giay cho nguoi choi doc SAP/NGUA roi hieu ung cua the moi chay")]
        [SerializeField] private float coinReadSeconds = 0.35f;

        [Tooltip("Cho toi da khi phai mo phong tai cho (khong co cu bake hop)")]
        [SerializeField] private float coinMaxWaitSeconds = 4f;

        // Số lần tung đã bắt đầu mà chưa lộ kết quả — WaitForCoinShown chờ nó về 0.
        private int unrevealed;

        /// <summary>Thời gian chờ tối đa của một lần tung (giây kể từ lúc tung).</summary>
        public float RevealDelay => Mathf.Max(coinRevealSeconds, coinMaxWaitSeconds);

        /// <summary>
        /// Chờ đồng xu vừa tung lộ kết quả (nằm phẳng + một nhịp), rồi thêm coinReadSeconds cho người chơi đọc.
        /// PromptFlip của CardResolver / MinigameManager chờ bằng hàm này trước khi áp hiệu ứng của thẻ.
        /// </summary>
        public IEnumerator WaitForCoinShown()
        {
            float t = 0f, max = RevealDelay + 1f;
            while (unrevealed > 0 && t < max)
            {
                t += Time.deltaTime;
                yield return null;
            }
            if (coinReadSeconds > 0f) yield return new WaitForSeconds(coinReadSeconds);
        }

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
        private readonly Queue<CoinSide> scriptedFlips = new Queue<CoinSide>();

        public void QueueScriptedFlips(IEnumerable<CoinSide> values)
        {
            scriptedFlips.Clear();
            if (values == null) return;
            foreach (var v in values) scriptedFlips.Enqueue(v);
        }

        public CoinSide FlipCoin()
        {
            if (scriptedFlips.Count > 0)
            {
                var v = scriptedFlips.Dequeue();
                Debug.Log($"[CoinFlip] Dong xu kich ban -> {v} (con {scriptedFlips.Count} ket qua dinh san)");
                return v;
            }
            return (UnityEngine.Random.value < 0.5f) ? CoinSide.Heads : CoinSide.Tails;
        }

        /// <summary>
        /// Tung xu cho một hiệu ứng và bắn event để UI hiển thị.
        /// Luôn dùng hàm này thay vì FlipCoin() trực tiếp, nếu không người chơi sẽ không thấy kết quả.
        ///
        /// Kết quả trả về NGAY để bên gọi cất đi, nhưng chỉ được áp dụng sau WaitForCoinShown()
        /// (CardResolver/MinigameManager.PromptFlip đang làm vậy). Bảng kết quả nhận OnCoinFlipResult đúng lúc
        /// đồng xu 3D nằm phẳng (CoinFlip3DView báo qua ThrowSync).
        /// </summary>
        public CoinSide FlipCoinFor(PlayerController player, string context)
        {
            CoinSide result = FlipCoin();
            Debug.Log($"[CoinFlip] {player?.playerName} tung xu ({context}) -> {(result == CoinSide.Heads ? "Sap" : "Ngua")}");
            unrevealed++;
            OnCoinFlipStarted?.Invoke(player, result);   // CoinFlip3DView nhận ném ngay trong lời gọi này
            StartCoroutine(RevealWhenSettled(player, result));
            return result;
        }

        private IEnumerator RevealWhenSettled(PlayerController player, CoinSide result)
        {
            yield return Core.ThrowSync.WaitSettled(Core.ThrowSync.Kind.Coin, RevealDelay);
            if (coinRevealBeat > 0f) yield return new WaitForSeconds(coinRevealBeat);
            unrevealed = Mathf.Max(0, unrevealed - 1);
            OnCoinFlipResult?.Invoke(player, result);
        }

        public IEnumerator FlipCoinRoutine(PlayerController player, Action<CoinSide> onComplete = null)
        {
            CoinSide result = FlipCoin();
            Debug.Log($"[CoinFlip] {player?.playerName} tung xu -> {result} ({(result == CoinSide.Heads ? "Sap" : "Ngua")})");
            unrevealed++;
            OnCoinFlipStarted?.Invoke(player, result);
            yield return RevealWhenSettled(player, result);
            onComplete?.Invoke(result);
        }
    }
}
