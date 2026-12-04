using System.Collections.Generic;
using UnityEngine;
using Coinpybara.Net;
using Coinpybara.Shop;

namespace Coinpybara.Quests
{
    /// <summary>
    /// Số liệu Nhiệm vụ đọc từ cấu hình máy chủ (<see cref="GameConfig"/>, Docs/KeHoach_CauHinhMayChu.md Đợt 3): mục tiêu + thưởng từng nhiệm vụ,
    /// điểm Hằng ngày tối đa, các hộp quà (mốc điểm + Ngọc). QuestCatalog chỉ còn hình, tên (có thể chứa {0} = mục tiêu), loại, thứ tự.
    /// Nhiệm vụ app có mà cấu hình không có → không hiện + LogWarning; cấu hình có mà app không có → bỏ qua + LogWarning (<see cref="Audit"/>).
    /// </summary>
    public static class QuestConfig
    {
        private static GameConfigData D => GameConfig.Data;

        private static bool TryGet(QuestDef q, out QuestCfg cfg)
        {
            cfg = null;
            if (q == null || string.IsNullOrEmpty(q.id)) return false;
            return D.daily.TryGetValue(q.id, out cfg) || D.journey.TryGetValue(q.id, out cfg);
        }

        /// <summary>Nhiệm vụ có trong cấu hình máy chủ. Không có thì ghi cảnh báo (một lần mỗi bản cấu hình).</summary>
        public static bool Has(QuestDef q)
        {
            if (TryGet(q, out _)) return true;
            if (q != null) ShopConfig.WarnOnce("quest:" + q.id, $"[Cấu hình] Nhiệm vụ \"{q.id}\" có trong app nhưng máy chủ không có — không hiện.");
            return false;
        }

        /// <summary>Mục tiêu theo cấu hình (0 nếu cấu hình không có nhiệm vụ này — màn không hiện nhiệm vụ đó).</summary>
        public static int Target(QuestDef q) => Has(q) && TryGet(q, out var c) ? c.target : 0;

        /// <summary>Thưởng theo cấu hình (0 nếu cấu hình không có nhiệm vụ này).</summary>
        public static int Reward(QuestDef q) => Has(q) && TryGet(q, out var c) ? c.reward : 0;

        public static int DailyPointsMax => D.dailyPointsMax;

        /// <summary>Nhiệm vụ Hằng ngày của app mà cấu hình có, theo thứ tự trong asset.</summary>
        public static List<QuestDef> Daily(QuestCatalog catalog) => Listed(catalog.daily);

        /// <summary>Nhiệm vụ Hành trình của app mà cấu hình có, theo thứ tự trong asset.</summary>
        public static List<QuestDef> Journey(QuestCatalog catalog) => Listed(catalog.journey);

        private static List<QuestDef> Listed(List<QuestDef> src)
        {
            var list = new List<QuestDef>();
            foreach (var q in src) if (q != null && Has(q)) list.Add(q);
            return list;
        }

        // ---------- Hộp quà: dựng từ cấu hình, giữ nguyên các đối tượng cho tới khi có bản mới (màn nhận diện hộp bằng IndexOf) ----------

        private static List<QuestChestDef> chests;
        private static string chestsVersion;

        /// <summary>Các hộp quà Hằng ngày theo cấu hình, theo thứ tự điểm tăng dần.</summary>
        public static List<QuestChestDef> Chests()
        {
            var d = D;
            if (chests == null || chestsVersion != d.version)
            {
                chests = new List<QuestChestDef>();
                foreach (var c in d.chests) chests.Add(new QuestChestDef { points = c.points, ngoc = c.ngoc });
                chestsVersion = d.version;
            }
            return chests;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() { chests = null; chestsVersion = null; }

        /// <summary>Id cấu hình nhắc tới mà app không có → bỏ qua + LogWarning; số hộp quà khác app → báo lỗi. Gọi khi mở Nhiệm vụ / có bản mới.</summary>
        public static void Audit(QuestCatalog catalog)
        {
            if (catalog == null || !GameConfig.Loaded) return;
            foreach (var id in D.daily.Keys)
                if (!catalog.daily.Exists(q => q != null && q.id == id)) ShopConfig.WarnOnce("cfgquest:" + id, $"[Cấu hình] Nhiệm vụ Hằng ngày \"{id}\" có trong cấu hình nhưng app này chưa có — bỏ qua.");
            foreach (var id in D.journey.Keys)
                if (!catalog.journey.Exists(q => q != null && q.id == id)) ShopConfig.WarnOnce("cfgquest:" + id, $"[Cấu hình] Nhiệm vụ Hành trình \"{id}\" có trong cấu hình nhưng app này chưa có — bỏ qua.");
            if (D.chests.Length != catalog.chests.Count)
                ShopConfig.WarnOnce("cfgchests", $"[Cấu hình] Cấu hình có {D.chests.Length} hộp quà nhưng app có {catalog.chests.Count} — màn chỉ vẽ phần chung.");
        }
    }
}
