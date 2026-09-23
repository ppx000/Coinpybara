using System;
using System.Collections;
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

        public CoinSide FlipCoin()
        {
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
