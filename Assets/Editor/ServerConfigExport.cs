using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using Coinpybara.Achievements;
using Coinpybara.Quests;
using Coinpybara.Shop;

namespace Coinpybara.EditorTools
{
    /// <summary>
    /// Xuất danh mục Cửa hàng (đồ, giá, quà ngày, ưu đãi, Rung Cây, gói Nạp), Nhiệm vụ và Thành tựu ra
    /// Server/worker/src/game/config/{shop,quests,achievements}.json cho máy chủ (Docs/KeHoach_MayChuGiuDuLieu.md Đợt 0,
    /// user chốt 03/12/2026: Unity là bản gốc, máy chủ giữ tiền / đồ / tiến trình và tự tính luật).
    /// Màn Hướng dẫn xuất ở <see cref="TutorialServerExport"/> (thêm winCondition, reward, unlocksOnWin,
    /// unlockFeaturesAfterLosses).
    ///
    /// Lưu một trong ba asset là tự xuất lại; menu Công cụ lẻ ▸ Xuất cấu hình cho máy chủ chạy cả bốn bộ (tay).
    /// Enum xuất bằng TÊN (QuestStat, AchievementCounter...) — asset lưu số thứ tự nhưng máy chủ không được lệ thuộc thứ tự.
    /// Cấu hình trên máy chủ (Docs/KeHoach_CauHinhMayChu.md Đợt 3): mỗi món thêm "hidden" (ô Ẩn của ShopCatalog — cài sẵn món chưa bán, bật trên
    /// trang quản trị) và "name" (tên hiển thị, cho trang quản trị); nhiệm vụ + thành tựu thêm "name" (số mục tiêu {0} trong tiêu đề → "N").
    /// Đây là số GỐC: mục nào đã chỉnh trên trang quản trị thì số trên web thắng.
    /// Đổi cấu hình xong phải deploy máy chủ thì mới có hiệu lực; Server/worker/test/config.test.ts kiểm chéo (npm test).
    /// Bố cục JSON do code này quyết định — các file đã có trong repo được sinh tay theo đúng bố cục này, chạy menu thấy
    /// "đã đúng, không đổi" là khớp.
    /// </summary>
    internal static class ServerConfigExport
    {
        private const string Who = "ServerConfigExport";
        internal const string ShopCatalogPath = "Assets/Data/ShopCatalog.asset";
        internal const string QuestCatalogPath = "Assets/Data/QuestCatalog.asset";
        internal const string AchievementCatalogPath = "Assets/Data/AchievementCatalog.asset";
        private const string Menu_ = "Coinpybara ▸ Công cụ lẻ ▸ Xuất cấu hình cho máy chủ";

        private static string OutDir => Path.GetFullPath(Path.Combine(Application.dataPath, "../Server/worker/src/game/config"));

        [MenuItem("Coinpybara/Công cụ lẻ/Xuất cấu hình cho máy chủ", false, 120)]
        private static void MenuAll()
        {
            bool ok = ExportAll(true);
            ok &= TutorialServerExport.Export(true);
            if (ok) Debug.Log($"<color=#FFB347>[{Who}]</color> Xong cả bốn bộ (Cửa hàng, Nhiệm vụ, Thành tựu, Hướng dẫn). Xem git diff rồi deploy máy chủ.");
        }

        /// <summary>Xuất Cửa hàng + Nhiệm vụ + Thành tựu. Trả false nếu có lỗi dữ liệu (không ghi gì của bộ lỗi).</summary>
        internal static bool ExportAll(bool verbose)
        {
            if (!Directory.Exists(OutDir))
            {
                Debug.LogError($"[{Who}] Không thấy thư mục cấu hình máy chủ {OutDir}.");
                return false;
            }
            bool ok = true;
            ok &= ExportShop(verbose);
            ok &= ExportQuests(verbose);
            ok &= ExportAchievements(verbose);
            return ok;
        }

        // ============================================================
        //  CỬA HÀNG: đồ, quà ngày, ưu đãi, Rung Cây, gói Nạp
        // ============================================================

        private static bool ExportShop(bool verbose)
        {
            var shop = AssetDatabase.LoadAssetAtPath<ShopCatalog>(ShopCatalogPath);
            if (shop == null) { Debug.LogError($"[{Who}] Không thấy {ShopCatalogPath}."); return false; }

            bool ok = true;
            void Err(string m) { Debug.LogError($"[{Who}] ShopCatalog: {m}"); ok = false; }

            var ids = new HashSet<string>();
            var items = new List<ShopItem>();
            foreach (var it in shop.items)
            {
                string id = it?.id?.Trim();
                if (string.IsNullOrEmpty(id)) { Err("có món không có id."); continue; }
                if (!ids.Add(id)) { Err($"trùng id '{id}'."); continue; }
                if (it.price < 0) Err($"món '{id}' giá âm.");
                items.Add(it);
            }
            if (shop.dailyQuyt == null || shop.dailyQuyt.Length != 7) Err("dailyQuyt phải đủ 7 ngày.");
            else if (shop.dailyQuyt.Any(v => v < 0)) Err("dailyQuyt có số âm.");
            var offerIds = (shop.offerIds ?? new string[0]).Select(s => s?.Trim()).Where(s => !string.IsNullOrEmpty(s)).ToList();
            foreach (var id in offerIds) if (!ids.Contains(id)) Err($"offerIds: '{id}' không có trong danh mục.");
            if (shop.offerPeriodDays < 1) Err("offerPeriodDays phải ≥ 1.");
            if (!ShopClock.TryParseDay(shop.offerStart, out _)) Err($"offerStart \"{shop.offerStart}\" sai dạng yyyy-MM-dd.");
            if (!ShopClock.TryParseDay(shop.gachaStart, out _)) Err($"gachaStart \"{shop.gachaStart}\" sai dạng yyyy-MM-dd.");
            if (shop.gachaDays < 0) Err("gachaDays âm.");
            if (shop.gachaCostOne < 0 || shop.gachaCostTen < 0) Err("giá Rung Cây âm.");
            if (!ids.Contains(shop.gachaLimitedId ?? "")) Err($"gachaLimitedId '{shop.gachaLimitedId}' không có trong danh mục.");
            var common = (shop.gachaCommonIds ?? new string[0]).Select(s => s?.Trim()).ToList();
            if (common.Count == 0) Err("gachaCommonIds trống.");
            foreach (var id in common) if (string.IsNullOrEmpty(id) || !ids.Contains(id)) Err($"gachaCommonIds: '{id}' không có trong danh mục.");
            var tiers = shop.gachaQuyt ?? new GachaQuytTier[0];
            if (tiers.Length == 0) Err("gachaQuyt trống.");
            if (tiers.Any(t => t == null || t.amount <= 0 || t.weight < 0)) Err("gachaQuyt có mức hỏng (quýt ≤ 0 hoặc trọng số âm).");
            if (shop.gachaLimitedWeight < 0 || shop.gachaCommonWeight < 0) Err("trọng số gacha âm.");
            if (shop.gachaLimitedWeight + shop.gachaCommonWeight + tiers.Where(t => t != null).Sum(t => t.weight) <= 0f) Err("tổng trọng số gacha bằng 0.");
            if (shop.gachaPity < 1) Err("gachaPity phải ≥ 1.");
            if (shop.gachaDuplicateQuyt < 0 || shop.gachaLimitedOwnedQuyt < 0) Err("tiền quy đổi gacha âm.");
            if (shop.gachaHistoryMax < 1) Err("gachaHistoryMax phải ≥ 1.");
            var packs = (shop.topUpPacks ?? new TopUpPack[0]).Where(p => p != null).ToList();
            if (packs.Any(p => p.ngoc <= 0)) Err("có gói Nạp Ngọc với số Ngọc ≤ 0.");
            if (packs.Select(p => p.Id).Distinct().Count() != packs.Count) Err("trùng gói Nạp Ngọc (cùng số Ngọc).");
            if (!ok) return false;

            var sb = new StringBuilder("{\n");
            Note(sb, ShopCatalogPath);
            sb.Append("  \"items\": [\n");
            sb.Append(string.Join(",\n", items.Select(it =>
                $"    {{ \"id\": {Str(it.id.Trim())}, \"slot\": {Str(it.category.ToString())}, \"rarity\": {Str(it.rarity.ToString())}, " +
                $"\"price\": {I(it.price)}, \"ownedByDefault\": {B(it.ownedByDefault)}, \"locked\": {B(it.IsLocked)}, " +
                $"\"source\": {Str(it.unlockSource.ToString())}, \"hidden\": {B(it.hidden)}, \"name\": {Str((it.displayName ?? string.Empty).Trim())} }}")));
            sb.Append("\n  ],\n");
            sb.Append("  \"dailyQuyt\": ").Append(Ints(shop.dailyQuyt)).Append(",\n");
            sb.Append($"  \"offers\": {{ \"ids\": [{string.Join(", ", offerIds.Select(Str))}], \"start\": {Str(shop.offerStart.Trim())}, \"periodDays\": {I(shop.offerPeriodDays)} }},\n");
            sb.Append("  \"gacha\": {\n");
            sb.Append($"    \"start\": {Str(shop.gachaStart.Trim())}, \"days\": {I(shop.gachaDays)}, \"costOne\": {I(shop.gachaCostOne)}, \"costTen\": {I(shop.gachaCostTen)},\n");
            sb.Append($"    \"limited\": {{ \"id\": {Str(shop.gachaLimitedId.Trim())}, \"weight\": {F(shop.gachaLimitedWeight)} }},\n");
            sb.Append($"    \"common\": {{ \"ids\": [{string.Join(", ", common.Select(Str))}], \"weight\": {F(shop.gachaCommonWeight)} }},\n");
            sb.Append($"    \"quyt\": [{string.Join(", ", tiers.Select(t => $"{{ \"amount\": {I(t.amount)}, \"weight\": {F(t.weight)} }}"))}],\n");
            sb.Append($"    \"pity\": {I(shop.gachaPity)}, \"duplicateQuyt\": {I(shop.gachaDuplicateQuyt)}, \"limitedOwnedQuyt\": {I(shop.gachaLimitedOwnedQuyt)}, \"historyMax\": {I(shop.gachaHistoryMax)}\n");
            sb.Append("  },\n");
            sb.Append("  \"topUps\": [\n");
            sb.Append(string.Join(",\n", packs.Select(p => $"    {{ \"id\": {Str(p.Id)}, \"ngoc\": {I(p.ngoc)}, \"firstTimeDouble\": {B(p.firstTimeDouble)} }}")));
            sb.Append("\n  ]\n}\n");

            return Write("shop.json", sb.ToString(), $"{items.Count} món, {packs.Count} gói Nạp", verbose);
        }

        // ============================================================
        //  NHIỆM VỤ
        // ============================================================

        private static bool ExportQuests(bool verbose)
        {
            var q = AssetDatabase.LoadAssetAtPath<QuestCatalog>(QuestCatalogPath);
            if (q == null) { Debug.LogError($"[{Who}] Không thấy {QuestCatalogPath}."); return false; }

            bool ok = true;
            void Err(string m) { Debug.LogError($"[{Who}] QuestCatalog: {m}"); ok = false; }

            var ids = new HashSet<string>();
            List<QuestDef> Clean(List<QuestDef> list, string name)
            {
                var res = new List<QuestDef>();
                foreach (var d in list)
                {
                    string id = d?.id?.Trim();
                    if (string.IsNullOrEmpty(id)) { Err($"{name}: có nhiệm vụ không có id."); continue; }
                    if (!ids.Add(id)) { Err($"trùng id '{id}'."); continue; }
                    if (d.target < 1 || d.reward < 0) Err($"'{id}': mục tiêu < 1 hoặc thưởng âm.");
                    res.Add(d);
                }
                return res;
            }
            var daily = Clean(q.daily, "daily");
            var journey = Clean(q.journey, "journey");
            if (q.dailyPointsMax < 1) Err("dailyPointsMax phải ≥ 1.");
            var chests = q.chests.Where(c => c != null).ToList();
            if (chests.Any(c => c.points < 1 || c.ngoc < 0)) Err("hộp quà có mốc điểm < 1 hoặc Ngọc âm.");
            if (chests.Select(c => c.points).Distinct().Count() != chests.Count) Err("hai hộp quà cùng mốc điểm (máy chủ nhận diện hộp theo điểm).");
            if (!ok) return false;

            // "name": tên hiển thị cho trang quản trị; số mục tiêu trong tên ({0}) viết thành N để khỏi sai khi chỉnh mục tiêu trên web.
            string Row(QuestDef d) => $"    {{ \"id\": {Str(d.id.Trim())}, \"stat\": {Str(d.stat.ToString())}, \"target\": {I(d.target)}, \"reward\": {I(d.reward)}, \"name\": {Str(QuestName(d))} }}";
            var sb = new StringBuilder("{\n");
            Note(sb, QuestCatalogPath);
            sb.Append($"  \"dailyPointsMax\": {I(q.dailyPointsMax)},\n");
            sb.Append($"  \"chests\": [{string.Join(", ", chests.Select(c => $"{{ \"points\": {I(c.points)}, \"ngoc\": {I(c.ngoc)} }}"))}],\n");
            sb.Append("  \"daily\": [\n").Append(string.Join(",\n", daily.Select(Row))).Append("\n  ],\n");
            sb.Append("  \"journey\": [\n").Append(string.Join(",\n", journey.Select(Row))).Append("\n  ]\n}\n");
            return Write("quests.json", sb.ToString(), $"{daily.Count} hằng ngày, {journey.Count} hành trình, {chests.Count} hộp", verbose);
        }

        // ============================================================
        //  THÀNH TỰU
        // ============================================================

        private static bool ExportAchievements(bool verbose)
        {
            var a = AssetDatabase.LoadAssetAtPath<AchievementCatalog>(AchievementCatalogPath);
            if (a == null) { Debug.LogError($"[{Who}] Không thấy {AchievementCatalogPath}."); return false; }

            bool ok = true;
            void Err(string m) { Debug.LogError($"[{Who}] AchievementCatalog: {m}"); ok = false; }

            var areaIds = new HashSet<string>();
            var ids = new HashSet<string>();
            var areas = new List<AchievementAreaDef>();
            int count = 0;
            foreach (var area in a.areas)
            {
                string aid = area?.id?.Trim();
                if (string.IsNullOrEmpty(aid)) { Err("có khu vực không có id."); continue; }
                if (!areaIds.Add(aid)) { Err($"trùng khu vực '{aid}'."); continue; }
                areas.Add(area);
                foreach (var d in area.achievements)
                {
                    string id = d?.id?.Trim();
                    if (string.IsNullOrEmpty(id)) { Err($"khu '{aid}': có thành tựu không có id."); continue; }
                    if (!ids.Add(id)) { Err($"trùng id '{id}'."); continue; }
                    if (d.targets == null || d.targets.Length == 0) Err($"'{id}': không có mốc.");
                    else if (d.rewards == null || d.rewards.Length != d.targets.Length) Err($"'{id}': rewards phải cùng độ dài targets.");
                    else
                    {
                        for (int i = 0; i < d.targets.Length; i++)
                            if (d.targets[i] < 1 || d.rewards[i] < 0 || (i > 0 && d.targets[i] <= d.targets[i - 1]))
                                Err($"'{id}': mốc bậc {i + 1} không hợp lệ (mốc phải ≥ 1 và tăng dần, thưởng ≥ 0).");
                    }
                    count++;
                }
            }
            if (!ok) return false;

            var sb = new StringBuilder("{\n");
            Note(sb, AchievementCatalogPath);
            sb.Append("  \"areas\": [\n");
            sb.Append(string.Join(",\n", areas.Select(area =>
                $"    {{ \"id\": {Str(area.id.Trim())}, \"locked\": {B(area.IsLocked)}, \"achievements\": [\n" +
                string.Join(",\n", area.achievements.Where(d => d != null).Select(d =>
                    $"      {{ \"id\": {Str(d.id.Trim())}, \"counter\": {Str(d.counter.ToString())}, \"targets\": {Ints(d.targets)}, " +
                    $"\"rewards\": {Ints(d.rewards)}, \"secret\": {B(d.secret)}, \"locked\": {B(d.IsLocked)}, \"name\": {Str((d.name ?? string.Empty).Trim())} }}")) +
                "\n    ] }")));
            sb.Append("\n  ]\n}\n");
            return Write("achievements.json", sb.ToString(), $"{areas.Count} khu, {count} thành tựu", verbose);
        }

        // ============================================================
        //  GHI + ĐỊNH DẠNG
        // ============================================================

        private static void Note(StringBuilder sb, string source) =>
            sb.Append($"  \"note\": \"Tự sinh từ {source} bằng {Menu_} — đừng sửa tay.\",\n");

        private static bool Write(string file, string json, string summary, bool verbose)
        {
            string path = Path.Combine(OutDir, file);
            string old = File.Exists(path) ? File.ReadAllText(path) : null;
            if (old != null && old.Replace("\r\n", "\n") == json)
            {
                if (verbose) Debug.Log($"[{Who}] {file}: {summary} — JSON đã đúng, không đổi.");
                return true;
            }
            File.WriteAllText(path, json, new UTF8Encoding(false));
            Debug.Log($"<color=#FFB347>[{Who}]</color> Đã xuất {file}: {summary} → {path}. Nhớ chạy npm test rồi deploy máy chủ.");
            return true;
        }

        /// <summary>Tên nhiệm vụ cho trang quản trị: số mục tiêu viết {0} trong tiêu đề → "N".</summary>
        private static string QuestName(QuestDef d) => (d.title ?? string.Empty).Replace("{0}", "N").Trim();

        private static string I(int v) => v.ToString(CultureInfo.InvariantCulture);
        private static string F(float v) => v.ToString("R", CultureInfo.InvariantCulture);
        private static string B(bool v) => v ? "true" : "false";
        private static string Ints(IEnumerable<int> list) => "[" + string.Join(", ", (list ?? new int[0]).Select(I)) + "]";

        private static string Str(string s)
        {
            if (s == null) return "null";
            var b = new StringBuilder("\"");
            foreach (char c in s)
            {
                if (c == '"' || c == '\\') b.Append('\\').Append(c);
                else if (c < 0x20) b.Append("\\u").Append(((int)c).ToString("x4"));
                else b.Append(c);
            }
            return b.Append('"').ToString();
        }
    }

    /// <summary>Lưu ShopCatalog / QuestCatalog / AchievementCatalog thì tự xuất lại cấu hình cho máy chủ.</summary>
    internal sealed class ServerConfigExportOnSave : AssetPostprocessor
    {
        private static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] movedFrom)
        {
            bool Hit(string[] paths) => paths.Any(p => p == ServerConfigExport.ShopCatalogPath
                || p == ServerConfigExport.QuestCatalogPath || p == ServerConfigExport.AchievementCatalogPath);
            if (!Hit(imported) && !Hit(deleted) && !Hit(moved) && !Hit(movedFrom)) return;
            EditorApplication.delayCall += () => ServerConfigExport.ExportAll(false);
        }
    }
}
