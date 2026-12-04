using System;
using Newtonsoft.Json.Linq;
using Coinpybara.Account;
using Coinpybara.Net;
using Coinpybara.Shop;
using Coinpybara.Tutorial;

namespace Coinpybara.Quests
{
    /// <summary>
    /// Nhiệm vụ (HANDOFF Nhiệm vụ mục 2, 5) — máy chủ giữ dữ liệu (Đợt 6): bộ đếm, điểm, hộp đã mở, thưởng đã nhận nằm ở
    /// <c>state.quest</c>; máy chủ TỰ cộng lúc ván xong (Server/worker/src/game/economy/credit.ts, chống cộng lặp theo mã ván; Rời ván tính
    /// tới lúc rời, không tính thắng; Hướng dẫn không tính) và tự làm mới Hằng ngày lúc 0 giờ giờ Việt Nam (lần GET /v1/state đầu ngày).
    /// App chỉ ĐỌC bản chụp + gửi hai lệnh nhận thưởng: <c>questChest {index}</c> (hộp quà Hằng ngày) và <c>questClaim {id}</c> (Hành trình).
    /// Thưởng là Ngọc, máy chủ cộng ngay lúc lệnh ok; hiệu ứng Ngọc bay chạy sau đó.
    ///
    /// Qua 0 giờ khi app đang mở mà chưa tải lại state: phần Hằng ngày hiện như đã làm mới (đếm 0, hộp chưa mở) — đúng điều máy chủ
    /// sẽ làm ở lần đọc / lệnh kế tiếp (hộp đủ điểm mà chưa mở thì MẤT — user chốt 24/11). Chưa có giờ máy chủ (mở thẳng scene trong Editor):
    /// phần Hằng ngày đứng yên.
    /// </summary>
    public static class QuestService
    {
        private static PlayerState S => ServerState.Read;

        /// <summary>Bộ đếm Hằng ngày còn là của hôm nay (state.quest.day chưa cũ hơn hôm nay). Ngày cũ → coi như trống.</summary>
        private static bool DailyFresh
        {
            get
            {
                string today = Today;
                return string.IsNullOrEmpty(today) || string.CompareOrdinal(S.questDay, today) >= 0;
            }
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
                n = 0;   // màn 1..mục tiêu đã xong
                for (int i = 1; i <= q.Target; i++) if (PlayerProfile.IsLevelCompleted(i)) n++;
            }
            else if (daily) n = DailyFresh ? Get(S.questDaily, q.stat) : 0;
            else n = Get(S.questTotal, q.stat);
            return Math.Min(n, q.Target);
        }

        public static bool IsDone(QuestDef q, bool daily) => Progress(q, daily) >= q.Target;

        /// <summary>Bộ đếm tích luỹ (không làm mới mỗi ngày) — hồ sơ người chơi và thành tựu Dấu Chân đọc chung, không đếm lần hai.</summary>
        public static int Total(QuestStat stat) => Get(S.questTotal, stat);

        public static bool IsClaimed(QuestDef q) => S.questClaimed.Contains(q.id);

        public static bool CanClaim(QuestDef q) => IsDone(q, false) && !IsClaimed(q);

        /// <summary>Điểm hôm nay (tổng điểm nhiệm vụ đã xong, dừng ở dailyPointsMax).</summary>
        public static int Points(QuestCatalog catalog)
        {
            int p = 0;
            foreach (var q in QuestConfig.Daily(catalog)) if (IsDone(q, true)) p += q.Reward;
            return Math.Min(p, QuestConfig.DailyPointsMax);
        }

        public static bool ChestOpened(QuestChestDef c) => DailyFresh && S.questChests.Contains(c.points);

        public static bool ChestReady(QuestCatalog catalog, QuestChestDef c) => Points(catalog) >= c.points && !ChestOpened(c);

        public static int ReadyChests(QuestCatalog catalog)
        {
            int n = 0;
            foreach (var c in QuestConfig.Chests()) if (ChestReady(catalog, c)) n++;
            return n;
        }

        public static int ClaimableJourney(QuestCatalog catalog)
        {
            int n = 0;
            foreach (var q in QuestConfig.Journey(catalog)) if (CanClaim(q)) n++;
            return n;
        }

        public static int ClaimedJourney(QuestCatalog catalog)
        {
            int n = 0;
            foreach (var q in QuestConfig.Journey(catalog)) if (IsClaimed(q)) n++;
            return n;
        }

        /// <summary>Số đỏ nút Nhiệm vụ ở màn chính: hộp đủ điểm chưa mở + dòng Hành trình nhận được.</summary>
        public static int BadgeCount(QuestCatalog catalog)
        {
            if (catalog == null) return 0;
            return ReadyChests(catalog) + ClaimableJourney(catalog);
        }

        /// <summary>Còn bao lâu tới lần làm mới (0 giờ giờ Việt Nam theo giờ máy chủ). Chưa có giờ máy chủ → 0.</summary>
        public static TimeSpan UntilReset => ShopClock.TryNow(out var now) ? now.Date.AddDays(1) - now : TimeSpan.Zero;

        /// <summary>Hôm nay dạng yyyy-MM-dd (giờ máy chủ). Chưa có giờ máy chủ → rỗng.</summary>
        public static string Today => ShopClock.TryToday(out var d) ? ShopClock.FormatDay(d) : string.Empty;

        // ============================================================
        //  NHẬN THƯỞNG (lệnh gửi máy chủ, có vòng chờ; Ngọc do máy chủ cộng)
        // ============================================================

        /// <summary>Mở hộp quà (lệnh questChest). done(số Ngọc nhận được) — 0 = chưa đủ điểm / đã mở / lỗi (đã báo, state đã tải lại).</summary>
        public static void OpenChest(QuestCatalog catalog, QuestChestDef c, Action<int> done)
        {
            int index = QuestConfig.Chests().IndexOf(c);
            if (index < 0) { done?.Invoke(0); return; }
            CommandRunner.Run("questChest", new JObject { ["index"] = index }, r =>
                done?.Invoke(r.Ok && r.Result != null ? (int)r.Result["ngoc"] : 0));
        }

        /// <summary>Nhận thưởng một dòng Hành trình (lệnh questClaim). done(số Ngọc nhận được) — 0 = không nhận được.</summary>
        public static void Claim(QuestDef q, Action<int> done)
        {
            CommandRunner.Run("questClaim", new JObject { ["id"] = q.id }, r =>
                done?.Invoke(r.Ok && r.Result != null ? (int)r.Result["ngoc"] : 0));
        }

        private static int Get(System.Collections.Generic.Dictionary<string, int> d, QuestStat s) => d.TryGetValue(s.ToString(), out int n) ? n : 0;
    }
}
