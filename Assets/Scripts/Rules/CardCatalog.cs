using System.Collections.Generic;
using Coinpybara.Enums;

namespace Coinpybara.Rules
{
    /// <summary>Một mẫu thẻ — chỉ có luật, không có ảnh/màu (CardDatabase gắn phần hiển thị).</summary>
    public sealed class CardDef
    {
        public string id;
        public string name;
        public string description;
        public CardType type;
        public int basePrice;
        public int diceRolls;
        public CardActionType action;
        public EffectTargetType target;
        public MinigameType minigame;
        public int param1;
        public int param2;
        /// <summary>Số bản trong bộ chuẩn.</summary>
        public int copies;
    }

    /// <summary>
    /// 35 mẫu thẻ / 88 lá của bộ chuẩn, theo đúng thứ tự trong bộ.
    /// Mọi chỗ cần luật của thẻ (lõi, bot, Kho đồ) đọc từ đây — không viết lại ở nơi khác.
    /// </summary>
    public static class CardCatalog
    {
        private static List<CardDef> all;
        private static Dictionary<string, CardDef> byId;

        public static IReadOnlyList<CardDef> All { get { Build(); return all; } }

        public static CardDef Get(string id)
        {
            Build();
            return id != null && byId.TryGetValue(id, out var d) ? d : null;
        }

        /// <summary>88 mã thẻ theo thứ tự trong bộ (chưa xáo).</summary>
        public static List<string> StandardDeckIds()
        {
            Build();
            var ids = new List<string>();
            foreach (var d in all)
                for (int i = 0; i < d.copies; i++) ids.Add(d.id);
            return ids;
        }

        private static void Build()
        {
            if (all != null) return;
            all = new List<CardDef>();

            // 1. THẺ BẢO VẬT (28 lá)
            Add("ART_01", "Bảo vật Mầm non", "Nhận 1 lượt tung xúc xắc tìm bảo vật.", CardType.Artifact, 1, 6, diceRolls: 1);
            Add("ART_02", "Bảo vật Tiểu học", "Nhận 2 lượt tung xúc xắc tìm bảo vật.", CardType.Artifact, 2, 10, diceRolls: 2);
            Add("ART_03", "Bảo vật Trung học", "Nhận 3 lượt tung xúc xắc tìm bảo vật.", CardType.Artifact, 3, 8, diceRolls: 3);
            Add("ART_04", "Bảo vật Đại học", "Nhận 4 lượt tung xúc xắc tìm bảo vật.", CardType.Artifact, 4, 3, diceRolls: 4);
            Add("ART_05", "Bảo vật Đi làm", "Nhận 5 lượt tung xúc xắc tìm bảo vật.", CardType.Artifact, 5, 1, diceRolls: 5);

            // 2. THẺ CƠ HỘI (24 lá = 12 loại x 2)
            Add("OPP_01", "Cảnh sát đây", "Bỏ tù 1 đối thủ vào vòng sau.",
                CardType.Opportunity, 2, 2, action: CardActionType.SendTargetToJail, target: EffectTargetType.SingleOpponent);
            Add("OPP_02", "Mãi là bạn \"tốt\"", "Trừ xu đối thủ bằng số xu bạn bỏ ra để mua thẻ này + 1 xu.",
                CardType.Opportunity, 1, 2, action: CardActionType.PenaltyCoinsPaidPlusExtra, target: EffectTargetType.SingleOpponent);
            Add("OPP_03", "Liều ăn nhiều", "Tung xúc xắc 1d6: Nhận số xu bằng đúng số điểm tung được.",
                CardType.Opportunity, 3, 2, action: CardActionType.GainCoinsEqualDiceRoll);
            Add("OPP_04", "Thưởng tăng ca", "Nhận +1 xu mỗi vòng trong 3 vòng tiếp theo.",
                CardType.Opportunity, 1, 2, action: CardActionType.AddIncomeBuff, param1: 1, param2: 3);
            Add("OPP_05", "Chợ đen", "Bốc thêm 1 thẻ, chỉ bạn được quyền mua thẻ đó theo giá sàn.",
                CardType.Opportunity, 1, 2, action: CardActionType.DrawExtraCardExclusive);
            Add("OPP_06", "Phá két", "Đổ xúc xắc X: Loại bỏ 1 bảo vật số X của đối thủ chỉ định.",
                CardType.Opportunity, 3, 2, action: CardActionType.DestroyTargetRelicByDice, target: EffectTargetType.SingleOpponent);
            Add("OPP_07", "Cướp kho bạc", "Đổ xúc xắc X: Lấy bảo vật số X của đối phương thành của mình.",
                CardType.Opportunity, 3, 2, action: CardActionType.StealTargetRelicByDice, target: EffectTargetType.SingleOpponent);
            Add("OPP_08", "Gọi vốn", "Lấy 1 xu của mỗi người chơi và lấy thêm 2 xu từ ngân hàng.",
                CardType.Opportunity, 1, 2, action: CardActionType.CapitalRaise, target: EffectTargetType.AllPlayers);
            Add("OPP_09", "Hủy giao dịch", "Loại bỏ 1 bảo vật bất kỳ của 1 người chơi khác.",
                CardType.Opportunity, 3, 2, action: CardActionType.DestroyTargetRelicAny, target: EffectTargetType.SingleOpponent);
            Add("OPP_10", "Đóng băng tài khoản", "Chỉ định 1 người chơi sẽ không được ngân hàng phát tiền vào vòng sau.",
                CardType.Opportunity, 1, 2, action: CardActionType.FreezeIncomeNextRound, target: EffectTargetType.SingleOpponent);
            Add("OPP_11", "Vận mệnh", "Tung xu: Sấp (Lấy 3 xu của tất cả người khác), Ngửa (Đi tù mọt gông vòng sau).",
                CardType.Opportunity, 2, 2, action: CardActionType.CoinFlipFortune);
            Add("OPP_12", "Đầu tư", "Số tiền dùng để mua thẻ này sẽ bằng với số lần tung xúc xắc bạn được nhận.",
                CardType.Opportunity, 2, 2, action: CardActionType.InvestCard);

            // 3. THẺ HUYỀN BÍ (22 lá = 11 loại x 2)
            Add("MYS_01", "\"Nghỉ dưỡng\"", "Tự bỏ tù mình vào vòng sau.",
                CardType.Mystery, 1, 2, action: CardActionType.SendSelfToJail);
            Add("MYS_02", "Nhà từ thiện", "Lập tức chia toàn bộ số xu của mình cho các người chơi khác.",
                CardType.Mystery, 1, 2, action: CardActionType.DistributeCoinsToAll);
            Add("MYS_03", "Ủng hộ", "Lấy 2 xu của mỗi người chơi khác.",
                CardType.Mystery, 1, 2, action: CardActionType.StealCoinsFromAll, param1: 2);
            Add("MYS_04", "Công tắc tự hủy", "Đổ xúc xắc X: Tự hủy đi 1 bảo vật số X của mình.",
                CardType.Mystery, 1, 2, action: CardActionType.SelfDestroyRelicByDice);
            Add("MYS_05", "Kho báu vô biên", "Được cộng thêm 3 xu mỗi vòng trong 2 vòng tiếp theo.",
                CardType.Mystery, 1, 2, action: CardActionType.AddIncomeBuff, param1: 3, param2: 2);
            Add("MYS_06", "Máy gắp bảo vật", "Được chọn tùy ý 1 bảo vật bất kỳ (1-6).",
                CardType.Mystery, 1, 2, action: CardActionType.ChooseAnyRelic);
            Add("MYS_07", "Gán nợ", "Ép 1 người chơi khác trả tiền cho thẻ này.",
                CardType.Mystery, 1, 2, action: CardActionType.TransferAuctionCostToTarget, target: EffectTargetType.SingleOpponent);
            Add("MYS_08", "Mưa tiền", "Nhận ngay 10 xu từ ngân hàng.",
                CardType.Mystery, 1, 2, action: CardActionType.GainCoinsFromBank, param1: 10);
            Add("MYS_09", "Thao túng thị trường", "Hủy 1 bảo vật của mỗi người chơi khác.",
                CardType.Mystery, 1, 2, action: CardActionType.DestroyAllOpponentsRelic, target: EffectTargetType.AllOpponents);
            Add("MYS_10", "Bùng lương", "Tất cả các người chơi khác đều không được phát tiền vào vòng sau.",
                CardType.Mystery, 1, 2, action: CardActionType.FreezeIncomeNextRound, target: EffectTargetType.AllOpponents);
            Add("MYS_11", "Bảo vật thất nghiệp", "Nhận 6 lần đổ xúc xắc tìm bảo vật.",
                CardType.Mystery, 1, 2, diceRolls: 6);

            // 4. THẺ MINIGAME (14 lá = 7 loại x 2)
            AddMini("MINI_01", "Số gì đây", "Tất cả cùng đổ xúc xắc: Điểm < Xu thì trừ xu về điểm; Điểm > Xu thì cộng thêm xu bằng điểm.", MinigameType.SoGiDay);
            AddMini("MINI_02", "Số bé thưởng to", "Tất cả cùng đổ xúc xắc: Người tung số nhỏ nhất nhận số xu bằng điểm đó từ mỗi người khác.", MinigameType.SoBeThuongTo);
            AddMini("MINI_03", "Tài phú vô biên", "Tất cả cùng đổ xúc xắc: Mỗi người nhận số xu bằng đúng điểm xúc xắc tung được.", MinigameType.TaiPhuVoBien);
            AddMini("MINI_04", "Sấp hay ngửa", "Tất cả cùng tung xu: Sấp (Nhận 3 xu từ ngân hàng), Ngửa (Nhận 1 lượt đổ xúc xắc bảo vật).", MinigameType.SapHayNgua);
            AddMini("MINI_05", "Sao kê", "Tất cả cùng tung xu: Sấp (Đi tù vào vòng sau), Ngửa (Mất toàn bộ số xu hiện có).", MinigameType.SaoKe);
            AddMini("MINI_06", "Con số may mắn", "Tất cả cùng đổ xúc xắc: Điểm 1 hoặc 6 (Nhận 3 lượt đổ xúc xắc), Điểm 2,3,4,5 (Mất hết số xu hiện có).", MinigameType.ConSoMayMan);
            AddMini("MINI_07", "Ranh giới định mệnh", "Tất cả cùng đổ xúc xắc: Điểm <= 3 (Nhận bấy nhiêu lượt đổ xúc xắc), Điểm > 3 (Đi tù vào vòng sau).", MinigameType.RanhGioiDinhMenh);

            byId = new Dictionary<string, CardDef>();
            foreach (var d in all) byId[d.id] = d;
        }

        private static void Add(string id, string name, string desc, CardType type, int basePrice, int copies,
            int diceRolls = 0, CardActionType action = CardActionType.RollDiceForRelic,
            EffectTargetType target = EffectTargetType.Self, int param1 = 0, int param2 = 0)
        {
            all.Add(new CardDef
            {
                id = id, name = name, description = desc, type = type, basePrice = basePrice, copies = copies,
                diceRolls = diceRolls, action = action, target = target, minigame = MinigameType.None,
                param1 = param1, param2 = param2,
            });
        }

        private static void AddMini(string id, string name, string desc, MinigameType mini)
        {
            all.Add(new CardDef
            {
                id = id, name = name, description = desc, type = CardType.Minigame, basePrice = 0, copies = 2,
                action = CardActionType.ExecuteMinigame, target = EffectTargetType.AllPlayers, minigame = mini,
            });
        }
    }
}
