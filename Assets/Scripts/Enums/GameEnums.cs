namespace Coinpybara.Enums
{
    public enum CardType
    {
        Artifact,    // Thẻ Bảo Vật
        Opportunity, // Thẻ Cơ Hội
        Mystery,     // Thẻ Huyền Bí (Mặt trước ẩn, đấu giá mù)
        Minigame     // Thẻ Minigame (Không đấu giá, cả bàn cùng chơi)
    }

    public enum EffectTargetType
    {
        Self,
        SingleOpponent,
        AllOpponents,
        AllPlayers
    }

    public enum CardActionType
    {
        // Artifact / Dice
        RollDiceForRelic,            // Đổ xúc xắc N lần tìm bảo vật (1-6)
        ChooseAnyRelic,              // Tự chọn 1 bảo vật bất kỳ (Máy gắp bảo vật)
        DestroyTargetRelicByDice,    // Phá két: đổ xúc xắc X -> hủy bảo vật X của đối thủ
        StealTargetRelicByDice,      // Cướp kho bạc: đổ xúc xắc X -> cướp bảo vật X của đối thủ
        DestroyTargetRelicAny,       // Hủy giao dịch: tự chọn hủy 1 bảo vật bất kỳ của đối thủ
        DestroyAllOpponentsRelic,    // Thao túng thị trường: hủy 1 bảo vật của mọi đối thủ
        SelfDestroyRelicByDice,      // Công tắc tự hủy: đổ xúc xắc X -> tự hủy bảo vật X của mình

        // Economy
        GainCoinsFromBank,           // Nhận X xu từ ngân hàng (VD: Mưa tiền +10)
        GainCoinsEqualDiceRoll,      // Liều ăn nhiều: đổ xúc xắc -> nhận bấy nhiêu xu
        StealCoinsFromTarget,        // Trừ xu đối thủ
        PenaltyCoinsPaidPlusExtra,   // Mãi là bạn tốt: trừ đối thủ (giá mua thẻ + 1)
        StealCoinsFromAll,           // Ủng hộ (+2 xu từ mỗi người)
        CapitalRaise,                // Gọi vốn (+1 xu từ mỗi người, +2 xu từ ngân hàng)
        DistributeCoinsToAll,        // Nhà từ thiện (chia đều xu cho mọi người)
        TransferAuctionCostToTarget, // Gán nợ (bắt đối thủ trả tiền thay)
        InvestCard,                  // Đầu tư: số xu mua = số lần đổ xúc xắc

        // Status & Buffs
        SendTargetToJail,            // Cảnh sát đây: bỏ tù 1 đối thủ vòng sau
        SendSelfToJail,              // "Nghỉ dưỡng": tự bỏ tù mình vòng sau
        AddIncomeBuff,               // Thưởng tăng ca / Kho báu vô biên: +X xu mỗi vòng trong Y vòng
        FreezeIncomeNextRound,       // Đóng băng tài khoản / Bùng lương: chặn phát tiền đầu vòng sau

        // Special
        DrawExtraCardExclusive,      // Chợ đen: bốc thêm 1 thẻ chỉ mình được mua
        CoinFlipFortune,             // Vận mệnh: Sấp (lấy 3 xu tất cả), Ngửa (đi tù)
        ExecuteMinigame              // Minigame
    }

    public enum MinigameType
    {
        None,
        SoGiDay,           // Số gì đây
        SoBeThuongTo,      // Số bé thưởng to
        TaiPhuVoBien,      // Tài phú vô biên
        SapHayNgua,        // Sấp hay ngửa
        SaoKe,             // Sao kê
        ConSoMayMan,       // Con số may mắn
        RanhGioiDinhMenh   // Ranh giới định mệnh
    }

    public enum CoinSide
    {
        Heads, // Sấp
        Tails  // Ngửa
    }

    public enum GamePhase
    {
        Setup,
        RoundStart,
        TurnStart,
        CardDrawn,
        Auction,
        CardResolution,
        DiceRolling,
        MinigameRunning,
        TargetSelection,
        TurnEnd,
        GameOver
    }
}
