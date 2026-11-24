using System.Collections.Generic;
using UnityEngine;
using Coinpybara.Enums;

namespace Coinpybara.Cards
{
    public static class CardDatabase
    {
        /// <summary>Một mẫu thẻ trong bộ: id, loại, số bản (AddCopies). Dùng cho màn Kho đồ (Xem cả bộ thẻ).</summary>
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

        private static bool skipFaces;

        /// <summary>
        /// Các mẫu thẻ theo đúng thứ tự trong bộ, kèm số bản — đếm thẳng từ các lệnh AddCopies bên dưới,
        /// không viết cứng (35 mẫu, 88 lá ở bộ hiện tại).
        /// </summary>
        public static List<CardKind> Kinds()
        {
            var deck = new List<CardData>();
            skipFaces = true;
            try { Fill(deck); }
            finally { skipFaces = false; }

            var kinds = new List<CardKind>();
            CardData last = null;
            foreach (var c in deck)
            {
                if (c == last) { var k = kinds[kinds.Count - 1]; k.copies++; kinds[kinds.Count - 1] = k; continue; }
                last = c;
                kinds.Add(new CardKind { cardId = c.cardId, type = c.cardType, copies = 1 });
            }
            var distinct = new HashSet<CardData>(deck);
            foreach (var c in distinct)
            {
                if (Application.isPlaying) Object.Destroy(c);
                else Object.DestroyImmediate(c);
            }
            return kinds;
        }

        public static List<CardData> CreateStandard88Deck()
        {
            var deck = new List<CardData>();
            Fill(deck);
            return deck;
        }

        private static void Fill(List<CardData> deck)
        {

            // ==========================================
            // 1. THẺ BẢO VẬT (28 Thẻ)
            // ==========================================
            AddCopies(deck, CreateCard("ART_01", "Bảo vật Mầm non", "Nhận 1 lượt tung xúc xắc tìm bảo vật.", 
                CardType.Artifact, 1, diceRolls: 1, action: CardActionType.RollDiceForRelic), 6);

            AddCopies(deck, CreateCard("ART_02", "Bảo vật Tiểu học", "Nhận 2 lượt tung xúc xắc tìm bảo vật.", 
                CardType.Artifact, 2, diceRolls: 2, action: CardActionType.RollDiceForRelic), 10);

            AddCopies(deck, CreateCard("ART_03", "Bảo vật Trung học", "Nhận 3 lượt tung xúc xắc tìm bảo vật.", 
                CardType.Artifact, 3, diceRolls: 3, action: CardActionType.RollDiceForRelic), 8);

            AddCopies(deck, CreateCard("ART_04", "Bảo vật Đại học", "Nhận 4 lượt tung xúc xắc tìm bảo vật.", 
                CardType.Artifact, 4, diceRolls: 4, action: CardActionType.RollDiceForRelic), 3);

            AddCopies(deck, CreateCard("ART_05", "Bảo vật Đi làm", "Nhận 5 lượt tung xúc xắc tìm bảo vật.", 
                CardType.Artifact, 5, diceRolls: 5, action: CardActionType.RollDiceForRelic), 1);

            // ==========================================
            // 2. THẺ CƠ HỘI (24 Thẻ = 12 loại x 2)
            // ==========================================
            AddCopies(deck, CreateCard("OPP_01", "Cảnh sát đây", "Bỏ tù 1 đối thủ vào vòng sau.", 
                CardType.Opportunity, 2, action: CardActionType.SendTargetToJail, target: EffectTargetType.SingleOpponent), 2);

            AddCopies(deck, CreateCard("OPP_02", "Mãi là bạn \"tốt\"", "Trừ xu đối thủ bằng số xu bạn bỏ ra để mua thẻ này + 1 xu.", 
                CardType.Opportunity, 1, action: CardActionType.PenaltyCoinsPaidPlusExtra, target: EffectTargetType.SingleOpponent), 2);

            AddCopies(deck, CreateCard("OPP_03", "Liều ăn nhiều", "Tung xúc xắc 1d6: Nhận số xu bằng đúng số điểm tung được.", 
                CardType.Opportunity, 3, action: CardActionType.GainCoinsEqualDiceRoll, target: EffectTargetType.Self), 2);

            AddCopies(deck, CreateCard("OPP_04", "Thưởng tăng ca", "Nhận +1 xu mỗi vòng trong 3 vòng tiếp theo.", 
                CardType.Opportunity, 1, action: CardActionType.AddIncomeBuff, target: EffectTargetType.Self, param1: 1, param2: 3), 2);

            AddCopies(deck, CreateCard("OPP_05", "Chợ đen", "Bốc thêm 1 thẻ, chỉ bạn được quyền mua thẻ đó theo giá sàn.", 
                CardType.Opportunity, 1, action: CardActionType.DrawExtraCardExclusive, target: EffectTargetType.Self), 2);

            AddCopies(deck, CreateCard("OPP_06", "Phá két", "Đổ xúc xắc X: Loại bỏ 1 bảo vật số X của đối thủ chỉ định.", 
                CardType.Opportunity, 3, action: CardActionType.DestroyTargetRelicByDice, target: EffectTargetType.SingleOpponent), 2);

            AddCopies(deck, CreateCard("OPP_07", "Cướp kho bạc", "Đổ xúc xắc X: Lấy bảo vật số X của đối phương thành của mình.", 
                CardType.Opportunity, 3, action: CardActionType.StealTargetRelicByDice, target: EffectTargetType.SingleOpponent), 2);

            AddCopies(deck, CreateCard("OPP_08", "Gọi vốn", "Lấy 1 xu của mỗi người chơi và lấy thêm 2 xu từ ngân hàng.", 
                CardType.Opportunity, 1, action: CardActionType.CapitalRaise, target: EffectTargetType.AllPlayers), 2);

            AddCopies(deck, CreateCard("OPP_09", "Hủy giao dịch", "Loại bỏ 1 bảo vật bất kỳ của 1 người chơi khác.", 
                CardType.Opportunity, 3, action: CardActionType.DestroyTargetRelicAny, target: EffectTargetType.SingleOpponent), 2);

            AddCopies(deck, CreateCard("OPP_10", "Đóng băng tài khoản", "Chỉ định 1 người chơi sẽ không được ngân hàng phát tiền vào vòng sau.", 
                CardType.Opportunity, 1, action: CardActionType.FreezeIncomeNextRound, target: EffectTargetType.SingleOpponent), 2);

            AddCopies(deck, CreateCard("OPP_11", "Vận mệnh", "Tung xu: Sấp (Lấy 3 xu của tất cả người khác), Ngửa (Đi tù mọt gông vòng sau).", 
                CardType.Opportunity, 2, action: CardActionType.CoinFlipFortune, target: EffectTargetType.Self), 2);

            AddCopies(deck, CreateCard("OPP_12", "Đầu tư", "Số tiền dùng để mua thẻ này sẽ bằng với số lần tung xúc xắc bạn được nhận.", 
                CardType.Opportunity, 2, action: CardActionType.InvestCard, target: EffectTargetType.Self), 2);

            // ==========================================
            // 3. THẺ HUYỀN BÍ (22 Thẻ = 11 loại x 2)
            // ==========================================
            AddCopies(deck, CreateCard("MYS_01", "\"Nghỉ dưỡng\"", "Tự bỏ tù mình vào vòng sau.", 
                CardType.Mystery, 1, action: CardActionType.SendSelfToJail, target: EffectTargetType.Self), 2);

            AddCopies(deck, CreateCard("MYS_02", "Nhà từ thiện", "Lập tức chia toàn bộ số xu của mình cho các người chơi khác.", 
                CardType.Mystery, 1, action: CardActionType.DistributeCoinsToAll, target: EffectTargetType.Self), 2);

            AddCopies(deck, CreateCard("MYS_03", "Ủng hộ", "Lấy 2 xu của mỗi người chơi khác.", 
                CardType.Mystery, 1, action: CardActionType.StealCoinsFromAll, target: EffectTargetType.Self, param1: 2), 2);

            AddCopies(deck, CreateCard("MYS_04", "Công tắc tự hủy", "Đổ xúc xắc X: Tự hủy đi 1 bảo vật số X của mình.", 
                CardType.Mystery, 1, action: CardActionType.SelfDestroyRelicByDice, target: EffectTargetType.Self), 2);

            AddCopies(deck, CreateCard("MYS_05", "Kho báu vô biên", "Được cộng thêm 3 xu mỗi vòng trong 2 vòng tiếp theo.", 
                CardType.Mystery, 1, action: CardActionType.AddIncomeBuff, target: EffectTargetType.Self, param1: 3, param2: 2), 2);

            AddCopies(deck, CreateCard("MYS_06", "Máy gắp bảo vật", "Được chọn tùy ý 1 bảo vật bất kỳ (1-6).", 
                CardType.Mystery, 1, action: CardActionType.ChooseAnyRelic, target: EffectTargetType.Self), 2);

            AddCopies(deck, CreateCard("MYS_07", "Gán nợ", "Ép 1 người chơi khác trả tiền cho thẻ này.", 
                CardType.Mystery, 1, action: CardActionType.TransferAuctionCostToTarget, target: EffectTargetType.SingleOpponent), 2);

            AddCopies(deck, CreateCard("MYS_08", "Mưa tiền", "Nhận ngay 10 xu từ ngân hàng.", 
                CardType.Mystery, 1, action: CardActionType.GainCoinsFromBank, target: EffectTargetType.Self, param1: 10), 2);

            AddCopies(deck, CreateCard("MYS_09", "Thao túng thị trường", "Hủy 1 bảo vật của mỗi người chơi khác.", 
                CardType.Mystery, 1, action: CardActionType.DestroyAllOpponentsRelic, target: EffectTargetType.AllOpponents), 2);

            AddCopies(deck, CreateCard("MYS_10", "Bùng lương", "Tất cả các người chơi khác đều không được phát tiền vào vòng sau.", 
                CardType.Mystery, 1, action: CardActionType.FreezeIncomeNextRound, target: EffectTargetType.AllOpponents), 2);

            AddCopies(deck, CreateCard("MYS_11", "Bảo vật thất nghiệp", "Nhận 6 lần đổ xúc xắc tìm bảo vật.", 
                CardType.Mystery, 1, diceRolls: 6, action: CardActionType.RollDiceForRelic, target: EffectTargetType.Self), 2);

            // ==========================================
            // 4. THẺ MINIGAME (14 Thẻ = 7 loại x 2)
            // ==========================================
            AddCopies(deck, CreateCard("MINI_01", "Số gì đây", "Tất cả cùng đổ xúc xắc: Điểm < Xu thì trừ xu về điểm; Điểm > Xu thì cộng thêm xu bằng điểm.", 
                CardType.Minigame, 0, action: CardActionType.ExecuteMinigame, target: EffectTargetType.AllPlayers, minigame: MinigameType.SoGiDay), 2);

            AddCopies(deck, CreateCard("MINI_02", "Số bé thưởng to", "Tất cả cùng đổ xúc xắc: Người tung số nhỏ nhất nhận số xu bằng điểm đó từ mỗi người khác.", 
                CardType.Minigame, 0, action: CardActionType.ExecuteMinigame, target: EffectTargetType.AllPlayers, minigame: MinigameType.SoBeThuongTo), 2);

            AddCopies(deck, CreateCard("MINI_03", "Tài phú vô biên", "Tất cả cùng đổ xúc xắc: Mỗi người nhận số xu bằng đúng điểm xúc xắc tung được.", 
                CardType.Minigame, 0, action: CardActionType.ExecuteMinigame, target: EffectTargetType.AllPlayers, minigame: MinigameType.TaiPhuVoBien), 2);

            AddCopies(deck, CreateCard("MINI_04", "Sấp hay ngửa", "Tất cả cùng tung xu: Sấp (Nhận 3 xu từ ngân hàng), Ngửa (Nhận 1 lượt đổ xúc xắc bảo vật).", 
                CardType.Minigame, 0, action: CardActionType.ExecuteMinigame, target: EffectTargetType.AllPlayers, minigame: MinigameType.SapHayNgua), 2);

            AddCopies(deck, CreateCard("MINI_05", "Sao kê", "Tất cả cùng tung xu: Sấp (Đi tù vào vòng sau), Ngửa (Mất toàn bộ số xu hiện có).", 
                CardType.Minigame, 0, action: CardActionType.ExecuteMinigame, target: EffectTargetType.AllPlayers, minigame: MinigameType.SaoKe), 2);

            AddCopies(deck, CreateCard("MINI_06", "Con số may mắn", "Tất cả cùng đổ xúc xắc: Điểm 1 hoặc 6 (Nhận 3 lượt đổ xúc xắc), Điểm 2,3,4,5 (Mất hết số xu hiện có).", 
                CardType.Minigame, 0, action: CardActionType.ExecuteMinigame, target: EffectTargetType.AllPlayers, minigame: MinigameType.ConSoMayMan), 2);

            AddCopies(deck, CreateCard("MINI_07", "Ranh giới định mệnh", "Tất cả cùng đổ xúc xắc: Điểm <= 3 (Nhận bấy nhiêu lượt đổ xúc xắc), Điểm > 3 (Đi tù vào vòng sau).", 
                CardType.Minigame, 0, action: CardActionType.ExecuteMinigame, target: EffectTargetType.AllPlayers, minigame: MinigameType.RanhGioiDinhMenh), 2);
        }

        private static CardData CreateCard(string id, string name, string desc, CardType type, int basePrice, 
            int diceRolls = 0, CardActionType action = CardActionType.RollDiceForRelic, 
            EffectTargetType target = EffectTargetType.Self, MinigameType minigame = MinigameType.None,
            int param1 = 0, int param2 = 0)
        {
            var card = ScriptableObject.CreateInstance<CardData>();
            card.cardId = id;
            if (skipFaces) { card.cardType = type; return card; }   // Kinds(): chỉ cần id + loại

            // Mặt thẻ của bộ người chơi đang trang bị (màn Kho đồ). Bộ gốc / bộ thiếu lá này → null → ảnh bộ gốc.
            card.cardFace = Coinpybara.Shop.EquippedCosmetics.CardFace(id);
            // Ảnh bộ gốc nạp theo đúng cardId, bản bo góc: Assets/Resources/CardsRounded/<id>.png
            // (menu Coinpybara ▸ Công cụ lẻ ▸ Bo góc ảnh thẻ tạo từ Resources/Cards).
            // Thẻ nào chưa có ảnh thì cardFace = null và Card3DView
            // tự quay về vẽ bằng TextMeshPro, không crash.
            if (card.cardFace == null) card.cardFace = Resources.Load<Sprite>("CardsRounded/" + id);
            if (card.cardFace == null && Resources.Load<Sprite>("Cards/" + id) != null)
                Debug.LogError($"[CardDatabase] {id} có ảnh trong Resources/Cards nhưng chưa có bản bo góc — " +
                               "chạy Coinpybara ▸ Công cụ lẻ ▸ Bo góc ảnh thẻ.");
            card.cardName = name;
            card.description = desc;
            card.cardType = type;
            card.basePrice = basePrice;
            card.diceRollCount = diceRolls;
            card.actionType = action;
            card.targetType = target;
            card.minigameType = minigame;
            card.paramInt1 = param1;
            card.paramInt2 = param2;

            switch (type)
            {
                case CardType.Artifact:
                    card.themeColor = new Color(0.96f, 0.65f, 0.14f); // Gold/Orange
                    break;
                case CardType.Opportunity:
                    card.themeColor = new Color(0.18f, 0.8f, 0.44f);  // Emerald Green
                    break;
                case CardType.Mystery:
                    card.themeColor = new Color(0.6f, 0.35f, 0.9f);   // Mystic Purple
                    break;
                case CardType.Minigame:
                    card.themeColor = new Color(0.2f, 0.6f, 1.0f);    // Electric Blue
                    break;
            }

            return card;
        }

        private static void AddCopies(List<CardData> list, CardData template, int count)
        {
            for (int i = 0; i < count; i++)
            {
                list.Add(template);
            }
        }
    }
}
