using System;
using Coinpybara.Tutorial;

namespace Coinpybara.Shop
{
    /// <summary>
    /// Luật mua / trang bị / quà mỗi ngày / ưu đãi của Cửa hàng. Đọc ghi tiến trình qua PlayerProfile,
    /// giá và món mặc định đọc từ ShopCatalog.
    /// </summary>
    public static class ShopService
    {
        public static string Slot(ShopCategory c) => c.ToString();

        public static bool Owns(ShopItem item) => item != null && (item.ownedByDefault || PlayerProfile.HasItem(item.id));

        /// <summary>ID món đang dùng của loại. Chưa chọn (hoặc món đã chọn không còn) → món mặc định; không có mặc định → null.</summary>
        public static string EquippedId(ShopCatalog catalog, ShopCategory c)
        {
            string id = PlayerProfile.GetEquipped(Slot(c));
            var item = catalog.Find(id);
            if (item != null && Owns(item)) return id;
            return catalog.DefaultFor(c)?.id;
        }

        public static ShopItemState State(ShopCatalog catalog, ShopItem item)
        {
            if (Owns(item)) return EquippedId(catalog, item.category) == item.id ? ShopItemState.Equipped : ShopItemState.Owned;
            if (item.IsLocked) return ShopItemState.Locked;
            return PlayerProfile.Quyt >= item.price ? ShopItemState.Buy : ShopItemState.Short;
        }

        /// <summary>Trừ Quýt và thêm món vào kho. false = không mua được (đã có, khoá, thiếu Quýt).</summary>
        public static bool Buy(ShopCatalog catalog, ShopItem item)
        {
            if (State(catalog, item) != ShopItemState.Buy) return false;
            if (!PlayerProfile.TrySpendQuyt(item.price)) return false;
            PlayerProfile.UnlockItem(item.id);
            Coinpybara.Quests.QuestEvents.Report(Coinpybara.Quests.QuestStat.ShopPurchase);   // Hành trình "Mua món đầu tiên"
            return true;
        }

        public static void Equip(ShopItem item)
        {
            if (!Owns(item)) return;
            PlayerProfile.SetEquipped(Slot(item.category), item.id);
            Coinpybara.Achievements.AchievementService.CheckFullSet();   // Thành tựu "Diện Từ Đầu Tới Chân"
        }

        // ============================================================
        //  QUÀ MỖI NGÀY — chuỗi 7 ngày; lỡ một ngày thì về ngày 1; xong ngày 7 thì quay về ngày 1.
        //  Ngày theo giờ máy chủ, sang ngày lúc 0 giờ giờ Việt Nam (ShopClock — Đợt 5).
        // ============================================================

        public struct DailyState
        {
            /// <summary>Ngày đang hiện (0..6). Đã nhận hôm nay thì là ngày mai.</summary>
            public int dayIndex;
            /// <summary>Hôm nay còn nhận được không.</summary>
            public bool canClaim;
        }

        public static DailyState Daily()
        {
            int count = PlayerProfile.DailyCount;
            // Chưa có giờ máy chủ (mở thẳng scene trong Editor — ShopClock đã log): không cho nhận.
            if (!ShopClock.TryToday(out var today)) return new DailyState { dayIndex = count % 7, canClaim = false };
            var last = ParseDay(PlayerProfile.DailyLastClaim);
            if (last > today)
            {
                // Ngày nhận đã lưu nằm SAU hôm nay (lưu theo giờ điện thoại chạy sai, trước Đợt 5): giữ chuỗi, coi như chưa sang
                // ngày mới — hôm nay đã nhận; ghi lại ngày nhận là hôm nay để mai nhận tiếp ngày kế.
                PlayerProfile.SetDailyClaim(count, FormatDay(today));
                last = today;
            }

            if (last == today) return new DailyState { dayIndex = count % 7, canClaim = false };
            if (last == today.AddDays(-1)) return new DailyState { dayIndex = count % 7, canClaim = true };
            return new DailyState { dayIndex = 0, canClaim = true };   // chưa nhận bao giờ hoặc lỡ ngày
        }

        /// <summary>Nhận quà hôm nay. Trả số Quýt đã cộng, 0 nếu hôm nay đã nhận (hoặc chưa có giờ máy chủ).</summary>
        public static int ClaimDaily(ShopCatalog catalog)
        {
            var st = Daily();
            if (!st.canClaim || !ShopClock.TryToday(out var today)) return 0;
            int amount = DailyAmount(catalog, st.dayIndex);
            PlayerProfile.AddQuyt(amount);
            PlayerProfile.SetDailyClaim(st.dayIndex + 1, FormatDay(today));
            return amount;
        }

        public static int DailyAmount(ShopCatalog catalog, int dayIndex)
            => catalog.dailyQuyt != null && dayIndex < catalog.dailyQuyt.Length ? catalog.dailyQuyt[dayIndex] : 0;

        // ============================================================
        //  ƯU ĐÃI — đếm ngược theo chu kỳ offerPeriodDays, tính từ lần đầu mở Cửa hàng.
        // ============================================================

        /// <summary>Số ngày còn lại tới lần đổi ưu đãi kế tiếp (1..offerPeriodDays).</summary>
        public static int OfferDaysLeft(ShopCatalog catalog)
        {
            int period = Math.Max(1, catalog.offerPeriodDays);
            if (!ShopClock.TryToday(out var today)) return period;   // chưa có giờ máy chủ (ShopClock đã log): không ghi gì
            var start = ParseDay(PlayerProfile.OfferStart);
            if (start == DateTime.MinValue || start > today)
            {
                PlayerProfile.SetOfferStart(FormatDay(today));
                start = today;
            }
            int passed = (int)(today - start).TotalDays;
            return period - passed % period;
        }

        private static DateTime ParseDay(string s) => ShopClock.TryParseDay(s, out var d) ? d : DateTime.MinValue;

        private static string FormatDay(DateTime d) => ShopClock.FormatDay(d);
    }
}
