using System.Collections.Generic;
using UnityEngine;
using Coinpybara.Enums;
using Coinpybara.Rules;

namespace Coinpybara.Cards
{
    /// <summary>
    /// Phần HIỂN THỊ của bộ thẻ: ảnh mặt thẻ, màu theo loại. Luật của từng thẻ (giá, hiệu ứng, số bản)
    /// nằm ở lõi luật — <see cref="CardCatalog"/> — và chỉ ở đó.
    /// </summary>
    public static class CardDatabase
    {
        /// <summary>Một mẫu thẻ trong bộ: id, loại, số bản. Dùng cho màn Kho đồ (Xem cả bộ thẻ).</summary>
        public struct CardKind
        {
            public string cardId;
            public CardType type;
            public int copies;
        }

        /// <summary>Tên nhóm theo loại thẻ (Kho đồ, Xem cả bộ thẻ).</summary>
        public static string TypeName(CardType t)
        {
            switch (t)
            {
                case CardType.Artifact:    return "Bảo vật";
                case CardType.Opportunity: return "Cơ hội";
                case CardType.Mystery:     return "Huyền Bí";
                default:                   return "Minigame";
            }
        }

        /// <summary>Các mẫu thẻ theo đúng thứ tự trong bộ, kèm số bản (35 mẫu, 88 lá ở bộ hiện tại).</summary>
        public static List<CardKind> Kinds()
        {
            var kinds = new List<CardKind>();
            foreach (var d in CardCatalog.All)
                kinds.Add(new CardKind { cardId = d.id, type = d.type, copies = d.copies });
            return kinds;
        }

        /// <summary>
        /// Mỗi mẫu thẻ một CardData (mọi bản sao trong ván dùng chung) — GameManager dựng một lần mỗi ván,
        /// theo bộ mặt thẻ người chơi đang trang bị.
        /// </summary>
        public static Dictionary<string, CardData> CreateMatchCards()
        {
            var map = new Dictionary<string, CardData>();
            foreach (var d in CardCatalog.All) map[d.id] = Create(d);
            return map;
        }

        private static CardData Create(CardDef d)
        {
            var card = ScriptableObject.CreateInstance<CardData>();
            card.cardId = d.id;

            // Mặt thẻ của bộ người chơi đang trang bị (màn Kho đồ). Bộ gốc / bộ thiếu lá này → null → ảnh bộ gốc.
            card.cardFace = Coinpybara.Shop.EquippedCosmetics.CardFace(d.id);
            // Ảnh bộ gốc nạp theo đúng cardId, bản bo góc: Assets/Resources/CardsRounded/<id>.png
            // (menu Coinpybara ▸ Công cụ lẻ ▸ Bo góc ảnh thẻ tạo từ Resources/Cards).
            // Thẻ nào chưa có ảnh thì cardFace = null và Card3DView tự quay về vẽ bằng TextMeshPro, không crash.
            if (card.cardFace == null) card.cardFace = Resources.Load<Sprite>("CardsRounded/" + d.id);
            if (card.cardFace == null && Resources.Load<Sprite>("Cards/" + d.id) != null)
                Debug.LogError($"[CardDatabase] {d.id} có ảnh trong Resources/Cards nhưng chưa có bản bo góc — " +
                               "chạy Coinpybara ▸ Công cụ lẻ ▸ Bo góc ảnh thẻ.");
            card.cardName = d.name;
            card.description = d.description;
            card.cardType = d.type;
            card.basePrice = d.basePrice;
            card.diceRollCount = d.diceRolls;
            card.actionType = d.action;
            card.targetType = d.target;
            card.minigameType = d.minigame;
            card.paramInt1 = d.param1;
            card.paramInt2 = d.param2;

            switch (d.type)
            {
                case CardType.Artifact:    card.themeColor = new Color(0.96f, 0.65f, 0.14f); break; // Gold/Orange
                case CardType.Opportunity: card.themeColor = new Color(0.18f, 0.8f, 0.44f); break;  // Emerald Green
                case CardType.Mystery:     card.themeColor = new Color(0.6f, 0.35f, 0.9f); break;   // Mystic Purple
                case CardType.Minigame:    card.themeColor = new Color(0.2f, 0.6f, 1.0f); break;    // Electric Blue
            }
            return card;
        }
    }
}
