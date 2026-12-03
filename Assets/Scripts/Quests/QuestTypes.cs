namespace Coinpybara.Quests
{
    /// <summary>
    /// Thứ được đếm cho nhiệm vụ. MÁY CHỦ đếm (cuối ván, mua đồ, trang bị — Server/worker/src/game/economy/); app chỉ đọc bộ đếm theo TÊN
    /// giá trị trong state.quest. TutorialLevelsDone tính từ các màn đã xong; EquippedOtherCharacter, DailyQuestsDone do máy chủ tự tính.
    /// </summary>
    public enum QuestStat
    {
        NormalGamePlayed,   // ván Thường kết thúc (kể cả thua)
        NormalGameWon,      // người chơi về nhất ván Thường
        AuctionWon,         // người chơi thắng một phiên đấu giá
        MysteryBought,      // người chơi thắng đấu giá một Thẻ Huyền Bí
        RelicDiceRolled,    // mỗi lần tung tìm bảo vật của người chơi
        RelicGained,        // mỗi bảo vật người chơi nhận được (cả Máy gắp, Cướp kho bạc)
        MinigamePlayed,     // một thẻ Minigame chạy mà người chơi có tham gia (không ở tù)
        ShopPurchase,       // ShopService.Buy thành công
        TutorialLevelsDone,      // tự tính: số màn Hướng dẫn đã xong
        EquippedOtherCharacter,  // tự tính: đang / đã từng dùng nhân vật khác Capy Cá
        DailyQuestsDone,         // tự tính: tổng số nhiệm vụ Hằng ngày đã đạt mục tiêu
        // Thêm cho Thành tựu (24/11) — để cuối vì QuestCatalog.asset lưu stat bằng số thứ tự.
        CoinsHeldMax,       // số xu hiện có của người chơi mỗi lần đổi — Thành tựu giữ GIÁ TRỊ LỚN NHẤT, không cộng dồn
        JailWinner,         // người chơi về nhất một ván mà từng vào tù trong ván đó (Thành tựu bí mật)
    }

    /// <summary>Nút ĐI dẫn tới đâu.</summary>
    public enum QuestGo { None, NormalGame, TutorialLevels, Shop, Characters }

    public static class QuestIds
    {
        public const string DailyPlay  = "d_play";
        public const string DailyBid   = "d_bid";
        public const string DailyDice  = "d_dice";
        public const string DailyRelic = "d_relic";
        public const string DailyMys   = "d_mys";
        public const string DailyMini  = "d_mini";

        public const string JourneyTutorial = "j_tut";
        public const string JourneyShop     = "j_shop";
        public const string JourneyPlay10   = "j_play10";
        public const string JourneyWin      = "j_win";
        public const string JourneyEquip    = "j_equip";
        public const string JourneyBid30    = "j_bid30";
        public const string JourneyRelic50  = "j_relic50";
        public const string JourneyDaily20  = "j_daily20";
    }
}
