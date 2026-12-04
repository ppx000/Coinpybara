using UnityEngine;
using Coinpybara.Net;
using Coinpybara.Shop;

namespace Coinpybara.Achievements
{
    /// <summary>
    /// Mốc + thưởng Thành tựu đọc từ cấu hình máy chủ (<see cref="GameConfig"/>, Docs/KeHoach_CauHinhMayChu.md Đợt 3). AchievementCatalog chỉ còn
    /// hình, tên, mô tả ("{t}" = mốc của bậc), bộ đếm, thứ tự. Thành tựu app có mà cấu hình không có → không hiện + LogWarning; cấu hình có mà
    /// app không có → bỏ qua + LogWarning (<see cref="Audit"/>). Số bậc của cấu hình phải bằng số bậc trong asset (máy chủ kiểm lúc lưu).
    /// </summary>
    public static class AchievementConfig
    {
        private static GameConfigData D => GameConfig.Data;

        private static bool TryGet(AchievementDef a, out AchievementCfg cfg)
        {
            cfg = null;
            return a != null && !string.IsNullOrEmpty(a.id) && D.achievements.TryGetValue(a.id, out cfg);
        }

        /// <summary>Thành tựu có trong cấu hình máy chủ. Không có thì ghi cảnh báo (một lần mỗi bản cấu hình).</summary>
        public static bool Has(AchievementDef a)
        {
            if (TryGet(a, out _)) return true;
            if (a != null) ShopConfig.WarnOnce("ach:" + a.id, $"[Cấu hình] Thành tựu \"{a.id}\" có trong app nhưng máy chủ không có — không hiện.");
            return false;
        }

        public static int Tiers(AchievementDef a) => Has(a) && TryGet(a, out var c) ? c.targets.Length : 0;

        public static int Target(AchievementDef a, int tier)
        {
            if (!Has(a) || !TryGet(a, out var c) || c.targets.Length == 0) return 0;
            return c.targets[Mathf.Clamp(tier, 0, c.targets.Length - 1)];
        }

        public static int Reward(AchievementDef a, int tier)
        {
            if (!Has(a) || !TryGet(a, out var c) || c.rewards.Length == 0) return 0;
            return c.rewards[Mathf.Clamp(tier, 0, c.rewards.Length - 1)];
        }

        /// <summary>Id cấu hình nhắc tới mà app không có → bỏ qua + LogWarning; số bậc lệch asset → báo lỗi. Gọi khi mở Thành tựu / có bản mới.</summary>
        public static void Audit(AchievementCatalog catalog)
        {
            if (catalog == null || !GameConfig.Loaded) return;
            foreach (var kv in D.achievements)
            {
                var def = catalog.Find(kv.Key);
                if (def == null) { ShopConfig.WarnOnce("cfgach:" + kv.Key, $"[Cấu hình] Thành tựu \"{kv.Key}\" có trong cấu hình nhưng app này chưa có — bỏ qua."); continue; }
                if (def.targets != null && def.targets.Length != kv.Value.targets.Length)
                    ShopConfig.WarnOnce("cfgachtiers:" + kv.Key, $"[Cấu hình] Thành tựu \"{kv.Key}\": cấu hình có {kv.Value.targets.Length} bậc, app có {def.targets.Length} — vẽ theo cấu hình.");
            }
        }
    }
}
