using System;
using System.Collections.Generic;
using Coinpybara.Shop;
using Coinpybara.Tutorial;

namespace Coinpybara.Quests
{
    /// <summary>
    /// Luật nhiệm vụ (HANDOFF Nhiệm vụ mục 2, 5): cộng dồn bộ đếm, làm mới Hằng ngày lúc 0 giờ giờ Việt Nam theo giờ máy chủ
    /// (ShopClock — Đợt 5), điểm + hộp quà, nhận thưởng Hành trình. Lưu qua PlayerProfile (khoá coinpybara.quest.*). Thưởng là
    /// Ngọc, cộng NGAY lúc bấm (hiệu ứng Ngọc bay chỉ để nhìn).
    ///
    /// Sang ngày mới: bộ đếm Hằng ngày và hộp đã mở về 0; hộp đủ điểm mà chưa mở thì MẤT (user chốt 24/11).
    /// Ngày đã lưu nằm SAU hôm nay (lưu theo giờ điện thoại chạy sai, trước Đợt 5): giữ tiến độ, chỉ ghi lại ngày là hôm nay.
    /// Chưa có giờ máy chủ (mở thẳng scene trong Editor): phần Hằng ngày đứng yên, bộ đếm tích luỹ vẫn cộng.
    /// </summary>
    public static class QuestService
    {
        private const string FDay = "day", FDaily = "daily", FTotal = "total", FChests = "chests",
                             FDailyCounted = "dailyCounted", FClaimed = "claimed", FMigrated = "migrated";

        // ============================================================
        //  ĐẾM
        // ============================================================

        /// <summary>QuestEvents.Report gọi vào đây.</summary>
        internal static void Add(QuestStat stat, int amount)
        {
            bool dayKnown = Prepare();
            if (dayKnown)
            {
                var daily = ReadCounts(FDaily);
                daily[stat] = Get(daily, stat) + amount;
                WriteCounts(FDaily, daily);
            }
            var total = ReadCounts(FTotal);
            total[stat] = Get(total, stat) + amount;
            WriteCounts(FTotal, total);
            if (dayKnown) CountDailyCompletions(QuestCatalogLink.Catalog);
        }

        /// <summary>Gọi trước khi đọc trạng thái để hiện (pop-up, số đỏ): làm mới ngày, cập nhật các bộ đếm tự tính.</summary>
        public static void Sync(QuestCatalog catalog)
        {
            if (Prepare()) CountDailyCompletions(catalog);
            // "Trang bị nhân vật khác Capy Cá" tính cả trạng thái hiện tại; đã đạt thì giữ (đổi lại Capy Cá không mất).
            string ch = PlayerProfile.GetEquipped(ShopService.Slot(ShopCategory.Character));
            if (!string.IsNullOrEmpty(ch) && ch != ShopIds.CapyCa)
            {
                var total = ReadCounts(FTotal);
                if (Get(total, QuestStat.EquippedOtherCharacter) < 1)
                {
                    total[QuestStat.EquippedOtherCharacter] = 1;
                    WriteCounts(FTotal, total);
                }
            }
        }

        /// <summary>Chuyển đổi lần đầu + làm mới ngày. false = chưa có giờ máy chủ (ShopClock đã log) — không đụng phần Hằng ngày.</summary>
        private static bool Prepare()
        {
            // Lần đầu có hệ thống nhiệm vụ: đã sở hữu món không phải mặc định thì "Mua món đầu tiên" coi như xong.
            if (PlayerProfile.QuestGet(FMigrated) != "1")
            {
                PlayerProfile.QuestSet(FMigrated, "1");
                if (PlayerProfile.HasCollectibleItem())
                {
                    var total = ReadCounts(FTotal);
                    total[QuestStat.ShopPurchase] = Math.Max(1, Get(total, QuestStat.ShopPurchase));
                    WriteCounts(FTotal, total);
                }
            }

            if (!ShopClock.TryToday(out var todayDay)) return false;
            string today = ShopClock.FormatDay(todayDay);
            string saved = PlayerProfile.QuestGet(FDay);
            if (saved == today) return true;
            if (ShopClock.TryParseDay(saved, out var savedDay) && savedDay > todayDay)
            {
                // Ngày đã lưu sau hôm nay (giờ điện thoại cũ chạy sai): giữ điểm + hộp, coi như chưa sang ngày mới.
                PlayerProfile.QuestSet(FDay, today);
                return true;
            }
            PlayerProfile.QuestSet(FDay, today);
            PlayerProfile.QuestSet(FDaily, string.Empty);
            PlayerProfile.QuestSet(FChests, string.Empty);
            PlayerProfile.QuestSet(FDailyCounted, string.Empty);
            return true;
        }

        /// <summary>Nhiệm vụ Hằng ngày nào vừa đạt mục tiêu thì +1 cho "Hoàn thành 20 nhiệm vụ hằng ngày" (mỗi ngày một lần).</summary>
        private static void CountDailyCompletions(QuestCatalog catalog)
        {
            if (catalog == null) return;
            var counted = ReadSet(FDailyCounted);
            var daily = ReadCounts(FDaily);
            int added = 0;
            foreach (var q in catalog.daily)
                if (q != null && !counted.Contains(q.id) && Get(daily, q.stat) >= q.target)
                {
                    counted.Add(q.id);
                    added++;
                }
            if (added == 0) return;
            WriteSet(FDailyCounted, counted);
            var total = ReadCounts(FTotal);
            total[QuestStat.DailyQuestsDone] = Get(total, QuestStat.DailyQuestsDone) + added;
            WriteCounts(FTotal, total);
        }

        // ============================================================
        //  ĐỌC TRẠNG THÁI
        // ============================================================

        /// <summary>Tiến độ hiện tại (đã kẹp ở mục tiêu).</summary>
        public static int Progress(QuestDef q, bool daily)
        {
            int n;
            if (q.stat == QuestStat.TutorialLevelsDone)
            {
                n = 0;   // tính cả tiến độ cũ: màn 1..mục tiêu đã xong
                for (int i = 1; i <= q.target; i++) if (PlayerProfile.IsLevelCompleted(i)) n++;
            }
            else n = Get(ReadCounts(daily ? FDaily : FTotal), q.stat);
            return Math.Min(n, q.target);
        }

        public static bool IsDone(QuestDef q, bool daily) => Progress(q, daily) >= q.target;

        /// <summary>Bộ đếm tích luỹ (không làm mới mỗi ngày) — Thành tựu Dấu Chân đọc chung, không đếm lần hai.</summary>
        public static int Total(QuestStat stat)
        {
            Prepare();
            return Get(ReadCounts(FTotal), stat);
        }

        public static bool IsClaimed(QuestDef q) => ReadSet(FClaimed).Contains(q.id);

        public static bool CanClaim(QuestDef q) => IsDone(q, false) && !IsClaimed(q);

        /// <summary>Điểm hôm nay (tổng điểm nhiệm vụ đã xong, dừng ở dailyPointsMax).</summary>
        public static int Points(QuestCatalog catalog)
        {
            int p = 0;
            foreach (var q in catalog.daily) if (q != null && IsDone(q, true)) p += q.reward;
            return Math.Min(p, catalog.dailyPointsMax);
        }

        public static bool ChestOpened(QuestChestDef c) => ReadSet(FChests).Contains(c.points.ToString());

        public static bool ChestReady(QuestCatalog catalog, QuestChestDef c) => Points(catalog) >= c.points && !ChestOpened(c);

        public static int ReadyChests(QuestCatalog catalog)
        {
            int n = 0;
            foreach (var c in catalog.chests) if (c != null && ChestReady(catalog, c)) n++;
            return n;
        }

        public static int ClaimableJourney(QuestCatalog catalog)
        {
            int n = 0;
            foreach (var q in catalog.journey) if (q != null && CanClaim(q)) n++;
            return n;
        }

        public static int ClaimedJourney(QuestCatalog catalog)
        {
            int n = 0;
            foreach (var q in catalog.journey) if (q != null && IsClaimed(q)) n++;
            return n;
        }

        /// <summary>Số đỏ nút Nhiệm vụ ở màn chính: hộp đủ điểm chưa mở + dòng Hành trình nhận được.</summary>
        public static int BadgeCount(QuestCatalog catalog)
        {
            if (catalog == null) return 0;
            Sync(catalog);
            return ReadyChests(catalog) + ClaimableJourney(catalog);
        }

        /// <summary>Còn bao lâu tới lần làm mới (0 giờ giờ Việt Nam theo giờ máy chủ). Chưa có giờ máy chủ → 0.</summary>
        public static TimeSpan UntilReset => ShopClock.TryNow(out var now) ? now.Date.AddDays(1) - now : TimeSpan.Zero;

        /// <summary>Hôm nay dạng yyyy-MM-dd (giờ máy chủ). Chưa có giờ máy chủ → rỗng.</summary>
        public static string Today => ShopClock.TryToday(out var d) ? ShopClock.FormatDay(d) : string.Empty;

        // ============================================================
        //  NHẬN THƯỞNG (cộng Ngọc ngay)
        // ============================================================

        /// <summary>Mở hộp quà. Trả số Ngọc đã cộng (0 = chưa đủ điểm / đã mở).</summary>
        public static int OpenChest(QuestCatalog catalog, QuestChestDef c)
        {
            Sync(catalog);
            if (!ChestReady(catalog, c)) return 0;
            var set = ReadSet(FChests);
            set.Add(c.points.ToString());
            WriteSet(FChests, set);
            PlayerProfile.AddNgoc(c.ngoc);
            return c.ngoc;
        }

        /// <summary>Nhận thưởng một dòng Hành trình. Trả số Ngọc đã cộng.</summary>
        public static int Claim(QuestDef q)
        {
            if (!CanClaim(q)) return 0;
            var set = ReadSet(FClaimed);
            set.Add(q.id);
            WriteSet(FClaimed, set);
            PlayerProfile.AddNgoc(q.reward);
            return q.reward;
        }

        // ============================================================
        //  LƯU (chuỗi "stat:n,stat:n" / "a,b,c")
        // ============================================================

        private static int Get(Dictionary<QuestStat, int> d, QuestStat s) => d.TryGetValue(s, out int n) ? n : 0;

        private static Dictionary<QuestStat, int> ReadCounts(string field)
        {
            var d = new Dictionary<QuestStat, int>();
            foreach (var part in PlayerProfile.QuestGet(field).Split(','))
            {
                int colon = part.IndexOf(':');
                if (colon <= 0) continue;
                if (Enum.TryParse(part.Substring(0, colon), out QuestStat s) && int.TryParse(part.Substring(colon + 1), out int n))
                    d[s] = n;
            }
            return d;
        }

        private static void WriteCounts(string field, Dictionary<QuestStat, int> d)
        {
            var parts = new List<string>();
            foreach (var kv in d) parts.Add($"{kv.Key}:{kv.Value}");
            PlayerProfile.QuestSet(field, string.Join(",", parts));
        }

        private static HashSet<string> ReadSet(string field)
        {
            var set = new HashSet<string>();
            foreach (var s in PlayerProfile.QuestGet(field).Split(','))
                if (!string.IsNullOrWhiteSpace(s)) set.Add(s.Trim());
            return set;
        }

        private static void WriteSet(string field, HashSet<string> set) => PlayerProfile.QuestSet(field, string.Join(",", set));
    }
}
