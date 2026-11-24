namespace Coinpybara.Quests
{
    /// <summary>
    /// Cửa duy nhất để báo tiến độ nhiệm vụ. Chỗ gọi chịu trách nhiệm lọc (chỉ ghế 0, chỉ chế độ Thường —
    /// xem QuestGameTracker); QuestService lo cộng dồn, lưu, làm mới mỗi ngày.
    /// </summary>
    public static class QuestEvents
    {
        public static void Report(QuestStat stat, int amount = 1)
        {
            if (amount <= 0) return;
            // Số xu đang giữ không phải bộ đếm cộng dồn: Thành tựu "Đại Gia Phố Hồ" chỉ giữ số lớn nhất.
            if (stat == QuestStat.CoinsHeldMax)
            {
                Coinpybara.Achievements.AchievementService.ReportCoinsHeld(amount);
                return;
            }
            QuestService.Add(stat, amount);
        }
    }
}
