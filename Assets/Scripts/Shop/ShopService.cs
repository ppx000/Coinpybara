using System;
using Newtonsoft.Json.Linq;
using Coinpybara.Net;
using Coinpybara.Tutorial;

namespace Coinpybara.Shop
{
    /// <summary>
    /// Mua / trang bị / quà mỗi ngày / ưu đãi của Cửa hàng. Máy chủ giữ dữ liệu (Đợt 5): đọc trạng thái từ bản chụp
    /// (<see cref="PlayerProfile"/>), còn mua / trang bị / nhận quà là LỆNH gửi máy chủ (<see cref="CommandRunner"/>: vòng chờ, không
    /// cập nhật trước) — xong mới gọi <c>done</c>, lúc đó bản chụp đã là state mới. Giá, quà ngày, ưu đãi đọc từ cấu hình
    /// máy chủ (<see cref="ShopConfig"/>); món mặc định + hình + tên đọc từ ShopCatalog. Lệnh mua gửi kèm giá app đang hiện (<c>expect</c>),
    /// máy chủ từ chối (priceChanged) nếu giá vừa đổi — CommandRunner tải lại cấu hình rồi màn vẽ lại.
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
            // Cấu hình không có món này (app mới hơn máy chủ) hoặc món đang ẩn (chưa bán): không mua được.
            if (!ShopConfig.Listed(item)) return ShopItemState.Locked;
            return PlayerProfile.Quyt >= item.Price ? ShopItemState.Buy : ShopItemState.Short;
        }

        /// <summary>
        /// Mua món (lệnh <c>buy</c>): máy chủ trừ Quýt, thêm vào kho + nhãn MỚI, tính nhiệm vụ "Mua món đầu tiên". done(true) = đã mua;
        /// done(false) = không mua được (lỗi đã báo: không đủ Quýt, đã có, giá đổi…). Trạng thái không cho mua thì không gửi gì.
        /// </summary>
        public static void Buy(ShopCatalog catalog, ShopItem item, Action<bool> done)
        {
            if (State(catalog, item) != ShopItemState.Buy) { done?.Invoke(false); return; }
            var args = new JObject
            {
                ["itemId"] = item.id,
                ["expect"] = new JObject { ["currency"] = "quyt", ["price"] = item.Price },
            };
            CommandRunner.Run("buy", args, r => done?.Invoke(r.Ok));
        }

        /// <summary>Dùng một món đang có (lệnh <c>equip</c>). Máy chủ lo luôn thành tựu "Diện Từ Đầu Tới Chân" và nhiệm vụ "dùng nhân vật khác".</summary>
        public static void Equip(ShopItem item, Action<bool> done)
        {
            if (!Owns(item)) { done?.Invoke(false); return; }
            CommandRunner.Run("equip", new JObject { ["itemId"] = item.id }, r => done?.Invoke(r.Ok));
        }

        // ============================================================
        //  QUÀ MỖI NGÀY — chuỗi 7 ngày; lỡ một ngày thì về ngày 1; xong ngày 7 thì quay về ngày 1.
        //  Ngày theo giờ máy chủ, sang ngày lúc 0 giờ giờ Việt Nam (ShopClock). Máy chủ quyết khi nhận (lệnh daily).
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

            if (last >= today) return new DailyState { dayIndex = count % 7, canClaim = false };   // đã nhận hôm nay
            if (last == today.AddDays(-1)) return new DailyState { dayIndex = count % 7, canClaim = true };
            return new DailyState { dayIndex = 0, canClaim = true };   // chưa nhận bao giờ hoặc lỡ ngày
        }

        /// <summary>Nhận quà hôm nay (lệnh <c>daily</c>). done(số Quýt đã cộng) — 0 nếu không nhận được (đã nhận rồi, lỗi…).</summary>
        public static void ClaimDaily(Action<int> done)
        {
            if (!Daily().canClaim) { done?.Invoke(0); return; }
            CommandRunner.Run("daily", new JObject(), r =>
            {
                int amount = 0;
                if (r.Ok && r.Result != null && (bool?)r.Result["claimed"] == true) amount = (int)r.Result["amount"];
                done?.Invoke(amount);
            });
        }

        public static int DailyAmount(int dayIndex) => ShopConfig.DailyQuyt(dayIndex);

        // ============================================================
        //  ƯU ĐÃI — đếm ngược theo chu kỳ periodDays từ MỘT mốc chung của cả game (offers.start trong cấu hình máy chủ — câu 5, 03/12/2026).
        // ============================================================

        /// <summary>Số ngày còn lại tới lần đổi ưu đãi kế tiếp (1..periodDays).</summary>
        public static int OfferDaysLeft()
        {
            int period = Math.Max(1, ShopConfig.OfferPeriodDays);
            if (!ShopClock.TryToday(out var today)) return period;   // chưa có giờ máy chủ (ShopClock đã log)
            if (!ShopClock.TryParseDay(ShopConfig.OfferStart, out var start))
            {
                UnityEngine.Debug.LogError($"[Shop] Ngày bắt đầu ưu đãi \"{ShopConfig.OfferStart}\" của cấu hình máy chủ sai dạng yyyy-MM-dd.");
                return period;
            }
            int passed = Math.Max(0, (int)(today - start).TotalDays);
            return period - passed % period;
        }

        private static DateTime ParseDay(string s) => ShopClock.TryParseDay(s, out var d) ? d : DateTime.MinValue;
    }
}
