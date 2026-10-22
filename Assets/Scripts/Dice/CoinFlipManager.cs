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

        public event Action<PlayerController, CoinSide> OnCoinFlipResult;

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
        /// </summary>
        public CoinSide FlipCoinFor(PlayerController player, string context)
        {
            CoinSide result = FlipCoin();
            Debug.Log($"[CoinFlip] {player?.playerName} tung xu ({context}) -> {(result == CoinSide.Heads ? "Sap" : "Ngua")}");
            OnCoinFlipResult?.Invoke(player, result);
            return result;
        }

        public IEnumerator FlipCoinRoutine(PlayerController player, Action<CoinSide> onComplete = null)
        {
            yield return new WaitForSeconds(0.4f);
            CoinSide result = FlipCoin();
            Debug.Log($"[CoinFlip] {player?.playerName} tung xu -> {result} ({(result == CoinSide.Heads ? "Sap" : "Ngua")})");
            OnCoinFlipResult?.Invoke(player, result);
            onComplete?.Invoke(result);
        }
    }
}
