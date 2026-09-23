using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Coinpybara.Cards;
using Coinpybara.Auction;
using Coinpybara.Dice;
using Coinpybara.Minigames;
using Coinpybara.UI;

namespace Coinpybara.Core
{
    /// <summary>
    /// Tự động khởi tạo và cấu hình bàn cờ, Canvas UI và tất cả các Game Managers
    /// khi vào Scene mà không yêu cầu người dùng phải kéo thả thủ công!
    /// </summary>
    public class SceneSetup : MonoBehaviour
    {
        private void Awake()
        {
            EnsureManagersExist();
        }

        private void EnsureManagersExist()
        {
            // 1. Core Managers GameObject
            var coreObj = GameObject.Find("[GameCore]");
            if (coreObj == null)
            {
                coreObj = new GameObject("[GameCore]");
            }

            if (coreObj.GetComponent<DeckManager>() == null) coreObj.AddComponent<DeckManager>();
            if (coreObj.GetComponent<DiceManager>() == null) coreObj.AddComponent<DiceManager>();
            if (coreObj.GetComponent<CoinFlipManager>() == null) coreObj.AddComponent<CoinFlipManager>();
            if (coreObj.GetComponent<AuctionManager>() == null) coreObj.AddComponent<AuctionManager>();
            if (coreObj.GetComponent<CardResolver>() == null) coreObj.AddComponent<CardResolver>();
            if (coreObj.GetComponent<MinigameManager>() == null) coreObj.AddComponent<MinigameManager>();
            if (coreObj.GetComponent<TurnManager>() == null) coreObj.AddComponent<TurnManager>();
            if (coreObj.GetComponent<GameManager>() == null) coreObj.AddComponent<GameManager>();

            Debug.Log("<color=green>✅ [SceneSetup] All Core Managers verified and initialized successfully!</color>");
        }
    }
}
