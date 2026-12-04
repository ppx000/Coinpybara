using System.Collections.Generic;
using UnityEngine;
using Coinpybara.Net;

namespace Coinpybara.Shop
{
    /// <summary>
    /// Số liệu Cửa hàng + Rung Cây + gói Nạp đọc từ cấu hình máy chủ (<see cref="GameConfig"/>), không từ ShopCatalog
    /// (Docs/KeHoach_CauHinhMayChu.md Đợt 3). ShopCatalog chỉ còn hình, tên, mô tả, thứ tự hiển thị, nhãn.
    /// Món có trong app mà cấu hình không có → không hiện + LogWarning (một lần mỗi bản cấu hình); có trong cấu hình mà app không có →
    /// bỏ qua + LogWarning (<see cref="Audit"/>). Món <c>hidden</c> không hiện trong Cửa hàng / Nổi bật / ưu đãi.
    /// </summary>
    public static class ShopConfig
    {
        private static GameConfigData D => GameConfig.Data;

        // ============================================================
        //  MÓN
        // ============================================================

        public static bool Known(ShopItem item) => item != null && D.items.ContainsKey(item.id ?? string.Empty);

        /// <summary>Món được bán / hiện trong Cửa hàng: có trong cấu hình và không ẩn. Không có trong cấu hình thì ghi cảnh báo.</summary>
        public static bool Listed(ShopItem item)
        {
            if (item == null) return false;
            if (!D.items.TryGetValue(item.id ?? string.Empty, out var cfg))
            {
                WarnOnce("item:" + item.id, $"[Cấu hình] Món \"{item.id}\" có trong app nhưng máy chủ không có — không hiện trong Cửa hàng.");
                return false;
            }
            return !cfg.hidden;
        }

        /// <summary>
        /// Hiện ở màn Nhân vật / Kho đồ: đã có, hoặc máy chủ biết món và không ẩn. Món ẩn (cài sẵn, chưa bán) mà chưa có thì giấu hẳn —
        /// tới sự kiện bật trên trang quản trị là bất ngờ (user chốt 04/12/2026).
        /// </summary>
        public static bool Shown(ShopItem item) => item != null && (ShopService.Owns(item) || Listed(item));

        /// <summary>Giá Quýt theo cấu hình. Món không có trong cấu hình: ghi cảnh báo, trả 0 (màn không được cho mua món đó — <see cref="ShopService.State"/> chặn).</summary>
        public static int Price(ShopItem item)
        {
            if (item == null) return 0;
            if (D.items.TryGetValue(item.id ?? string.Empty, out var cfg)) return cfg.price;
            WarnOnce("item:" + item.id, $"[Cấu hình] Món \"{item.id}\" có trong app nhưng máy chủ không có — không có giá.");
            return 0;
        }

        // ============================================================
        //  QUÀ NGÀY + ƯU ĐÃI
        // ============================================================

        public static int DailyQuyt(int dayIndex)
        {
            var list = D.dailyQuyt;
            if (dayIndex >= 0 && dayIndex < list.Length) return list[dayIndex];
            Debug.LogError($"[Cấu hình] Quà ngày {dayIndex + 1}: cấu hình chỉ có {list.Length} ngày.");
            return 0;
        }

        public static string[] OfferIds => D.offerIds;
        public static string OfferStart => D.offerStart;
        public static int OfferPeriodDays => D.offerPeriodDays;

        // ============================================================
        //  RUNG CÂY
        // ============================================================

        public static string GachaStart => D.gachaStart;
        public static int GachaDays => D.gachaDays;
        public static int GachaCostOne => D.gachaCostOne;
        public static int GachaCostTen => D.gachaCostTen;
        public static string LimitedId => D.limitedId;
        public static float LimitedWeight => D.limitedWeight;
        public static string[] CommonIds => D.commonIds;
        public static float CommonWeight => D.commonWeight;
        public static GachaTierCfg[] Tiers => D.quyt;
        public static int Pity => D.pity;
        public static int DuplicateQuyt => D.duplicateQuyt;
        public static int LimitedOwnedQuyt => D.limitedOwnedQuyt;

        // ============================================================
        //  GÓI NẠP NGỌC
        // ============================================================

        /// <summary>Số liệu gói trong cấu hình (khớp theo <see cref="TopUpPack.Id"/>); null = cấu hình không có gói này.</summary>
        public static TopUpCfg TopUp(TopUpPack pack)
        {
            if (pack == null) return null;
            foreach (var t in D.topUps) if (t.id == pack.Id) return t;
            WarnOnce("topup:" + pack.Id, $"[Cấu hình] Gói Nạp \"{pack.Id}\" có trong app nhưng máy chủ không có — không hiện.");
            return null;
        }

        /// <summary>Số Ngọc của gói theo cấu hình (0 nếu cấu hình không có gói).</summary>
        public static int TopUpNgoc(TopUpPack pack) => TopUp(pack)?.ngoc ?? 0;

        public static bool TopUpFirstDouble(TopUpPack pack) => TopUp(pack)?.firstTimeDouble ?? false;

        /// <summary>Các gói Nạp của app mà cấu hình có, theo thứ tự trong asset.</summary>
        public static List<TopUpPack> TopUpPacks(ShopCatalog catalog)
        {
            var list = new List<TopUpPack>();
            if (catalog.topUpPacks == null) return list;
            foreach (var p in catalog.topUpPacks) if (p != null && TopUp(p) != null) list.Add(p);
            return list;
        }

        // ============================================================
        //  ĐỐI CHIẾU CẤU HÌNH ↔ APP
        // ============================================================

        /// <summary>
        /// Món / gói / id cấu hình nhắc tới mà app không có → bỏ qua + LogWarning (một lần mỗi bản). Gọi khi mở Cửa hàng và khi có bản mới.
        /// </summary>
        public static void Audit(ShopCatalog catalog)
        {
            if (catalog == null || !GameConfig.Loaded) return;
            foreach (var id in D.items.Keys)
                if (catalog.Find(id) == null) WarnOnce("cfgitem:" + id, $"[Cấu hình] Món \"{id}\" có trong cấu hình nhưng app này chưa có — bỏ qua.");
            foreach (var t in D.topUps)
            {
                bool has = false;
                if (catalog.topUpPacks != null) foreach (var p in catalog.topUpPacks) if (p != null && p.Id == t.id) has = true;
                if (!has) WarnOnce("cfgtopup:" + t.id, $"[Cấu hình] Gói Nạp \"{t.id}\" có trong cấu hình nhưng app này chưa có — bỏ qua.");
            }
            foreach (var id in D.offerIds)
                if (catalog.Find(id) == null) WarnOnce("cfgoffer:" + id, $"[Cấu hình] Ưu đãi \"{id}\" chưa có trong app này — bỏ ô đó.");
            if (catalog.Find(D.limitedId) == null) WarnOnce("cfglimited:" + D.limitedId, $"[Cấu hình] Nhân vật giới hạn Rung Cây \"{D.limitedId}\" chưa có trong app này.");
            foreach (var id in D.commonIds)
                if (catalog.Find(id) == null) WarnOnce("cfgcommon:" + id, $"[Cấu hình] Nhân vật thường Rung Cây \"{id}\" chưa có trong app này — bỏ qua.");
        }

        // ---------- Mỗi cảnh báo một lần cho mỗi bản cấu hình ----------

        private static readonly HashSet<string> warned = new HashSet<string>();

        internal static void WarnOnce(string key, string message)
        {
            if (warned.Add(GameConfig.Version + "|" + key)) Debug.LogWarning(message);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => warned.Clear();
    }
}
