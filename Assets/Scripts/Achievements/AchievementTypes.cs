namespace Coinpybara.Achievements
{
    /// <summary>
    /// Một thành tựu đếm bằng gì (HANDOFF Thành tựu mục 6). Sưu Tầm đọc thẳng đồ đang có (tính cả đồ cũ);
    /// Dấu Chân đọc bộ đếm tích luỹ của Nhiệm vụ (QuestService.Total) hoặc bộ đếm riêng của AchievementService.
    /// None = chưa đếm (dòng bị khoá: Kết bạn, cả khu Vinh Quang).
    /// </summary>
    public enum AchievementCounter
    {
        None,
        CharactersOwned,     // số nhân vật đã có, gồm mặc định
        DiceOwned,           // số xúc xắc đã có
        CardBacksOwned,      // số lưng thẻ đã có
        NonDefaultFaceOwned, // có mặt thẻ không phải bộ gốc → 1
        ItemsOwned,          // tổng món đã có ở mọi loại, gồm mặc định
        FullSetEquipped,     // từng cùng lúc dùng nhân vật, xúc xắc, lưng, mặt thẻ không mặc định → 1 (giữ mãi)
        BumblebaraOwned,     // có Bumblebara → 1
        LegendaryOwned,      // số món Huyền Thoại đã có
        GachaSpins,          // PlayerProfile.GachaSpins
        TutorialLevelsDone,  // số màn Hướng dẫn 1..10 đã xong
        NormalGamePlayed,    // tích luỹ Nhiệm vụ
        AuctionWon,          // tích luỹ Nhiệm vụ
        RelicGained,         // tích luỹ Nhiệm vụ
        NormalGameWon,       // tích luỹ Nhiệm vụ
        CoinsHeldMax,        // số xu lớn nhất từng giữ cùng lúc trong một ván (không cộng dồn)
        DayStreakBest,       // chuỗi ngày vào game liên tiếp dài nhất từng có
        JailWinner,          // tích luỹ Nhiệm vụ: về nhất một ván mà từng đi tù
    }
}
