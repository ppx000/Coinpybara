using System;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using UnityEngine;
using Coinpybara.Account;
using Coinpybara.Net;
using Coinpybara.Quests;
using Coinpybara.Shop;
using Coinpybara.Tutorial;

namespace Coinpybara.Achievements
{
    /// <summary>
    /// Luật Thành tựu (Docs/HANDOFF_Coinpybara_ThanhTuu.md mục 2, 4, 6, 7) — máy chủ giữ dữ liệu (Đợt 6): số bậc đã nhận, huy chương gần
    /// nhất, số xu lớn nhất, chuỗi ngày ghé, "Diện Từ Đầu Tới Chân" nằm ở <c>state.ach</c> (máy chủ tự ghi: lúc ván xong, lần GET
    /// /v1/state đầu mỗi ngày, lệnh equip). App chỉ ĐỌC bản chụp + gửi lệnh <c>achClaim {id, tier}</c> (đúng bậc kế tiếp); Ngọc do máy chủ
    /// cộng ngay lúc lệnh ok, hiệu ứng Ngọc bay chỉ để nhìn. Không có danh hiệu.
    ///
    /// Sưu Tầm đọc thẳng đồ đang có (ShopCatalogLink + PlayerProfile) nên tính cả đồ có từ trước;
    /// Dấu Chân dùng chung bộ đếm tích luỹ của Nhiệm vụ (QuestService.Total), không đếm lần hai.
    /// </summary>
    public static class AchievementService
    {
        private static PlayerState S => ServerState.Read;

        /// <summary>Hạng Xếp hạng cao nhất từng đạt (0 = Đồng). Chưa có chế độ Xếp hạng → −1: cả 6 khiên ở dạng viền.</summary>
        public static int HighestRank => -1;

        // ============================================================
        //  TIẾN ĐỘ
        // ============================================================

        /// <summary>Giá trị bộ đếm hiện tại (chưa kẹp mốc). Dòng bị khoá → 0.</summary>
        public static int Progress(AchievementDef a)
        {
            if (a == null || a.IsLocked) return 0;
            switch (a.counter)
            {
                case AchievementCounter.CharactersOwned:     return Owned(ShopCategory.Character);
                case AchievementCounter.DiceOwned:           return Owned(ShopCategory.Dice);
                case AchievementCounter.CardBacksOwned:      return Owned(ShopCategory.CardBack);
                case AchievementCounter.NonDefaultFaceOwned: return OwnsNonDefault(ShopCategory.CardFace) ? 1 : 0;
                case AchievementCounter.ItemsOwned:          return OwnedAll(null);
                case AchievementCounter.FullSetEquipped:     return S.achFullSet ? 1 : 0;
                case AchievementCounter.BumblebaraOwned:     return PlayerProfile.HasItem(ShopIds.Bumblebara) ? 1 : 0;
                case AchievementCounter.LegendaryOwned:      return OwnedAll(ShopRarity.Legendary);
                case AchievementCounter.GachaSpins:          return PlayerProfile.GachaSpins;
                case AchievementCounter.TutorialLevelsDone:
                {
                    int n = 0;   // màn 1..10 đã xong
                    for (int i = 1; i <= 10; i++) if (PlayerProfile.IsLevelCompleted(i)) n++;
                    return n;
                }
                case AchievementCounter.NormalGamePlayed: return QuestService.Total(QuestStat.NormalGamePlayed);
                case AchievementCounter.AuctionWon:       return QuestService.Total(QuestStat.AuctionWon);
                case AchievementCounter.RelicGained:      return QuestService.Total(QuestStat.RelicGained);
                case AchievementCounter.NormalGameWon:    return QuestService.Total(QuestStat.NormalGameWon);
                case AchievementCounter.JailWinner:       return QuestService.Total(QuestStat.JailWinner);
                case AchievementCounter.CoinsHeldMax:     return S.achCoinsMax;
                case AchievementCounter.DayStreakBest:    return S.achStreakBest;
                default: return 0;
            }
        }

        private static ShopCatalog Shop
        {
            get
            {
                var c = ShopCatalogLink.Catalog;
                if (c == null) Debug.LogError("[AchievementService] Thiếu Resources/ShopCatalogLink — chạy Coinpybara ▸ Dựng màn Kho đồ.");
                return c;
            }
        }

        private static int Owned(ShopCategory category)
        {
            var shop = Shop;
            if (shop == null) return 0;
            int n = 0;
            foreach (var it in shop.InCategory(category)) if (ShopService.Owns(it)) n++;
            return n;
        }

        private static int OwnedAll(ShopRarity? rarity)
        {
            var shop = Shop;
            if (shop == null) return 0;
            int n = 0;
            foreach (var it in shop.items)
                if (it != null && (rarity == null || it.rarity == rarity.Value) && ShopService.Owns(it)) n++;
            return n;
        }

        private static bool OwnsNonDefault(ShopCategory category)
        {
            var shop = Shop;
            if (shop == null) return false;
            foreach (var it in shop.InCategory(category))
                if (!it.ownedByDefault && ShopService.Owns(it)) return true;
            return false;
        }

        /// <summary>Chuỗi ngày vào game liên tiếp hiện tại (pop-up Hồ sơ: "Ngày ghé liên tiếp").</summary>
        public static int CurrentStreak => S.achStreak;

        // ============================================================
        //  TRẠNG THÁI MỘT THÀNH TỰU
        // ============================================================

        /// <summary>Số bậc đã NHẬN thưởng.</summary>
        public static int Claimed(AchievementDef a) => a != null && S.achTiers.TryGetValue(a.id, out int n) ? Mathf.Clamp(n, 0, a.Tiers) : 0;

        public static bool IsComplete(AchievementDef a) => a != null && a.Tiers > 0 && Claimed(a) >= a.Tiers;

        /// <summary>Nhận được bậc kế tiếp ngay bây giờ.</summary>
        public static bool CanClaim(AchievementDef a)
        {
            if (a == null || a.IsLocked) return false;
            int g = Claimed(a);
            return g < a.Tiers && Progress(a) >= a.targets[g];
        }

        /// <summary>Số bậc đã đạt mà chưa nhận (vượt nhiều mốc một lúc thì &gt; 1).</summary>
        public static int ReadyTiers(AchievementDef a)
        {
            if (a == null || a.IsLocked) return 0;
            int g = Claimed(a), p = Progress(a), n = 0;
            for (int i = g; i < a.Tiers; i++) if (p >= a.targets[i]) n++;
            return n;
        }

        /// <summary>
        /// Màu huy chương theo số bậc đã nhận: 0 chưa có, 1 Đồng, 2 Bạc, 3 Vàng.
        /// 3 bậc: Đồng → Bạc → Vàng; 2 bậc: Bạc → Vàng; 1 bậc: Vàng.
        /// </summary>
        public static int MedalLevel(AchievementDef a) => MedalForTier(a, Claimed(a));

        /// <summary>Màu của <paramref name="claimed"/> bậc đã nhận (hạt bậc thứ i dùng MedalForTier(a, i + 1)).</summary>
        public static int MedalForTier(AchievementDef a, int claimed)
        {
            if (a == null || claimed <= 0) return 0;
            if (claimed >= a.Tiers) return 3;
            return Mathf.Clamp(3 - (a.Tiers - claimed), 1, 3);
        }

        /// <summary>Thành tựu bí mật chưa nhận bậc nào → giấu tên, mô tả, tiến độ.</summary>
        public static bool IsHidden(AchievementDef a) => a != null && a.secret && Claimed(a) == 0;

        // ============================================================
        //  KHU VỰC + TỔNG
        // ============================================================

        /// <summary>Số thành tựu đã nhận ít nhất 1 bậc.</summary>
        public static int Done(AchievementAreaDef area)
        {
            int n = 0;
            foreach (var a in area.achievements) if (a != null && Claimed(a) > 0) n++;
            return n;
        }

        public static int Count(AchievementAreaDef area)
        {
            int n = 0;
            foreach (var a in area.achievements) if (a != null) n++;
            return n;
        }

        public static int ClaimedTiers(AchievementAreaDef area)
        {
            int n = 0;
            foreach (var a in area.achievements) if (a != null) n += Claimed(a);
            return n;
        }

        public static int TotalTiers(AchievementAreaDef area)
        {
            int n = 0;
            foreach (var a in area.achievements) if (a != null) n += a.Tiers;
            return n;
        }

        /// <summary>Số BẬC đang chờ nhận trong khu (số đỏ thanh chọn khu, pill "N chờ nhận").</summary>
        public static int ReadyTiers(AchievementAreaDef area)
        {
            int n = 0;
            foreach (var a in area.achievements) n += ReadyTiers(a);
            return n;
        }

        /// <summary>Số THÀNH TỰU đang chờ nhận trong khu (NHẬN TẤT CẢ hiện khi ≥ 2).</summary>
        public static int ReadyAchievements(AchievementAreaDef area)
        {
            int n = 0;
            foreach (var a in area.achievements) if (CanClaim(a)) n++;
            return n;
        }

        /// <summary>Số đỏ nút Thành tựu ở màn chính: tổng số bậc đang chờ nhận (dòng khoá không tính).</summary>
        public static int BadgeCount(AchievementCatalog catalog)
        {
            if (catalog == null) return 0;
            int n = 0;
            foreach (var area in catalog.areas) if (area != null) n += ReadyTiers(area);
            return n;
        }

        /// <summary>Huy chương nhận gần nhất của khu (mới nhất trước), tối đa <paramref name="max"/>.</summary>
        public static List<AchievementDef> Recent(AchievementAreaDef area, int max)
        {
            var list = new List<AchievementDef>();
            foreach (var id in S.achRecent)
            {
                if (list.Count >= max) break;
                var a = area.achievements.Find(x => x != null && x.id == id);
                if (a != null && Claimed(a) > 0) list.Add(a);
            }
            return list;
        }

        // ============================================================
        //  NHẬN THƯỞNG
        // ============================================================

        /// <summary>
        /// Nhận MỘT bậc (lệnh achClaim: đúng bậc kế tiếp). done(số Ngọc nhận được) — 0 = chưa nhận được (chưa đủ mốc, đã nhận, lỗi:
        /// đã báo, state đã tải lại cho khớp).
        /// </summary>
        public static void Claim(AchievementDef a, Action<int> done)
        {
            if (!CanClaim(a)) { done?.Invoke(0); return; }
            var args = new JObject { ["id"] = a.id, ["tier"] = Claimed(a) + 1 };
            CommandRunner.Run("achClaim", args, r => done?.Invoke(r.Ok && r.Result != null ? (int)r.Result["ngoc"] : 0));
        }
    }
}
