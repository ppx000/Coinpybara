using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using Coinpybara.Shop;
using Coinpybara.Tutorial;

namespace Coinpybara.EditorTools
{
    /// <summary>
    /// Xuất danh sách đồ / tính năng / số màn Hướng dẫn / gói Nạp Ngọc ra Server/worker/src/game/profileCatalog.json — máy chủ
    /// dùng để kiểm hồ sơ người chơi gửi lên (mức 1, user chốt 01/12/2026: đồ không có trong game, trang bị đồ chưa có, màn
    /// không tồn tại thì từ chối). Đồ = mọi món ở Assets/Data/ShopCatalog.asset + món thưởng của các màn Hướng dẫn
    /// (title_graduate không có trong Cửa hàng).
    ///
    /// Lưu ShopCatalog.asset hoặc một Level_xx.asset là tự xuất lại; menu để xuất tay. Thêm đồ mới thì phải deploy máy chủ,
    /// không thì máy chủ từ chối hồ sơ có món đó (hồ sơ người đó không lưu lên được tới khi deploy).
    /// </summary>
    internal static class ProfileServerExport
    {
        private const string Who = "ProfileServerExport";
        internal const string ShopCatalogPath = "Assets/Data/ShopCatalog.asset";
        private static string OutPath => Path.GetFullPath(Path.Combine(Application.dataPath, "../Server/worker/src/game/profileCatalog.json"));

        [MenuItem("Coinpybara/Công cụ lẻ/Xuất danh sách đồ cho máy chủ", false, 119)]
        private static void Menu() => Export(true);

        /// <summary>Ghi JSON (chỉ khi nội dung đổi). Trả false nếu có lỗi dữ liệu.</summary>
        internal static bool Export(bool verbose)
        {
            var shop = AssetDatabase.LoadAssetAtPath<ShopCatalog>(ShopCatalogPath);
            if (shop == null)
            {
                Debug.LogError($"[{Who}] Không thấy {ShopCatalogPath}.");
                return false;
            }
            var levels = AssetDatabase.FindAssets("t:TutorialLevelData", new[] { TutorialServerExport.LevelDir })
                .Select(g => AssetDatabase.LoadAssetAtPath<TutorialLevelData>(AssetDatabase.GUIDToAssetPath(g)))
                .Where(l => l != null)
                .OrderBy(l => l.levelIndex)
                .ToList();
            if (levels.Count == 0)
            {
                Debug.LogError($"[{Who}] Không thấy màn nào trong {TutorialServerExport.LevelDir}.");
                return false;
            }
            if (!Directory.Exists(Path.GetDirectoryName(OutPath)))
            {
                Debug.LogError($"[{Who}] Không thấy thư mục máy chủ {Path.GetDirectoryName(OutPath)}.");
                return false;
            }

            bool ok = true;
            var seen = new HashSet<string>();
            var rows = new List<string>();
            foreach (var item in shop.items)
            {
                string id = item?.id?.Trim();
                if (string.IsNullOrEmpty(id)) { Debug.LogError($"[{Who}] Có món trong {ShopCatalogPath} không có id."); ok = false; continue; }
                if (!seen.Add(id)) { Debug.LogError($"[{Who}] Trùng id '{id}' trong {ShopCatalogPath}."); ok = false; continue; }
                rows.Add($"{{ \"id\": {Str(id)}, \"slot\": {Str(item.category.ToString())}, \"default\": {(item.ownedByDefault ? "true" : "false")} }}");
            }
            foreach (var l in levels)
            {
                string id = l.reward?.unlockItemId?.Trim();
                if (string.IsNullOrEmpty(id) || !seen.Add(id)) continue;
                // Món thưởng không có trong Cửa hàng (danh hiệu): không trang bị được.
                rows.Add($"{{ \"id\": {Str(id)}, \"slot\": null, \"default\": false }}");
            }

            var features = new List<string>();
            foreach (var l in levels)
                if (l.unlocksOnWin != null)
                    foreach (var f in l.unlocksOnWin)
                        if (!string.IsNullOrWhiteSpace(f) && !features.Contains(f.Trim())) features.Add(f.Trim());

            var packs = new List<string>();
            foreach (var p in shop.topUpPacks ?? new TopUpPack[0])
                if (p != null && !packs.Contains(p.Id)) packs.Add(p.Id);

            int maxLevel = levels.Max(l => l.levelIndex);
            if (!ok) return false;

            var sb = new StringBuilder();
            sb.Append("{\n  \"note\": \"Tự sinh từ Assets/Data/ShopCatalog.asset + Assets/Tutorial/Levels bằng Coinpybara ▸ Công cụ lẻ ▸ Xuất danh sách đồ cho máy chủ — đừng sửa tay.\",\n");
            sb.Append("  \"items\": [\n");
            for (int i = 0; i < rows.Count; i++) sb.Append("    ").Append(rows[i]).Append(i < rows.Count - 1 ? ",\n" : "\n");
            sb.Append("  ],\n");
            sb.Append("  \"features\": [").Append(string.Join(", ", features.Select(Str))).Append("],\n");
            sb.Append("  \"levels\": ").Append(maxLevel).Append(",\n");
            sb.Append("  \"topUps\": [").Append(string.Join(", ", packs.Select(Str))).Append("]\n");
            sb.Append("}\n");

            string json = sb.ToString();
            string old = File.Exists(OutPath) ? File.ReadAllText(OutPath) : null;
            if (old == json)
            {
                if (verbose) Debug.Log($"[{Who}] {rows.Count} món — JSON đã đúng, không đổi.");
                return true;
            }
            File.WriteAllText(OutPath, json, new UTF8Encoding(false));
            Debug.Log($"<color=#FFB347>[{Who}]</color> Đã xuất {rows.Count} món, {features.Count} tính năng, {maxLevel} màn, {packs.Count} gói Nạp → {OutPath}. Nhớ deploy máy chủ.");
            return true;
        }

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

    /// <summary>Lưu ShopCatalog.asset hoặc một Level_xx.asset (thêm / xoá màn) thì tự xuất lại danh sách đồ cho máy chủ.</summary>
    internal sealed class ProfileServerExportOnSave : AssetPostprocessor
    {
        private static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] movedFrom)
        {
            bool Hit(string[] paths) => paths.Any(p => p == ProfileServerExport.ShopCatalogPath
                || (p.StartsWith(TutorialServerExport.LevelDir + "/") && p.EndsWith(".asset")));
            if (!Hit(imported) && !Hit(deleted) && !Hit(moved) && !Hit(movedFrom)) return;
            EditorApplication.delayCall += () => ProfileServerExport.Export(false);
        }
    }
}
