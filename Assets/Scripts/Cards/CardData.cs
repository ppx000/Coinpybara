using UnityEngine;
using Coinpybara.Enums;

namespace Coinpybara.Cards
{
    [CreateAssetMenu(fileName = "NewCardData", menuName = "Coinpybara/Card Data")]
    public class CardData : ScriptableObject
    {
        [Header("Basic Info")]
        public string cardId;
        public string cardName;
        [TextArea(2, 4)]
        public string description;
        public CardType cardType;

        [Header("Auction Settings")]
        public int basePrice = 1; // 1 for Mystery, 0 for Minigame

        [Header("Artifact / Dice Properties")]
        public int diceRollCount = 0; // Number of dice rolls granted

        [Header("Action Effect Details")]
        public CardActionType actionType = CardActionType.RollDiceForRelic;
        public EffectTargetType targetType = EffectTargetType.Self;
        public MinigameType minigameType = MinigameType.None;

        [Header("Parameters for Specific Effects")]
        public int paramInt1 = 0; // e.g., coin amount, buff rounds
        public int paramInt2 = 0; // e.g., second parameter

        [Header("Visuals")]
        [Tooltip("Anh MAT TRUOC cua la bai (Assets/Sprites/Cards/<cardId>.png). De trong = quay ve kieu cu: ve chu bang TextMeshPro.")]
        public Sprite cardFace;

        public Sprite cardIcon;
        public Color themeColor = Color.white;

        public bool IsBlindAuction => cardType == CardType.Mystery;
        public bool IsAuctionable => cardType != CardType.Minigame;
    }
}
