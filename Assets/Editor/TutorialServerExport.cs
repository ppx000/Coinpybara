using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using Coinpybara.Tutorial;

namespace Coinpybara.EditorTools
{
    /// <summary>
    /// Xuất phần LUẬT của 10 màn Hướng dẫn (Assets/Tutorial/Levels/Level_xx.asset) ra
    /// Server/worker/src/game/tutorialLevels.json cho máy chủ (Docs/HANDOFF_Coinpybara_LuatChayMayChu.md mục 4.2, cách A).
    /// Không có lời thoại / bước dắt tay — chỉ thứ lõi luật và bot theo kịch bản cần.
    ///
    /// Asset là nguồn duy nhất: lưu một Level_xx.asset là tự xuất lại (user chốt 29/11/2026), menu để xuất tay.
    /// Sửa màn xong vẫn phải deploy máy chủ thì ván thật mới đổi theo.
    /// Quy tắc lấy y như TutorialManager.Begin: xúc xắc / đồng xu kịch bản và bot bỏ lượt chỉ ở màn Guided;
    /// bộ bài kịch bản ở mọi loại màn có khai báo; mức thắng kẹp 1–6.
    /// </summary>
    internal static class TutorialServerExport
    {
        private const string Who = "TutorialServerExport";
        internal const string LevelDir = "Assets/Tutorial/Levels";
        private static string OutPath => Path.GetFullPath(Path.Combine(Application.dataPath, "../Server/worker/src/game/tutorialLevels.json"));

        [MenuItem("Coinpybara/Công cụ lẻ/Xuất kịch bản Hướng dẫn cho máy chủ", false, 118)]
        private static void Menu() => Export(true);

        /// <summary>Ghi JSON (chỉ khi nội dung đổi). Trả false nếu có lỗi dữ liệu.</summary>
        internal static bool Export(bool verbose)
        {
            var levels = AssetDatabase.FindAssets("t:TutorialLevelData", new[] { LevelDir })
                .Select(g => AssetDatabase.LoadAssetAtPath<TutorialLevelData>(AssetDatabase.GUIDToAssetPath(g)))
                .Where(l => l != null)
                .OrderBy(l => l.levelIndex)
                .ToList();
            if (levels.Count == 0)
            {
                Debug.LogError($"[{Who}] Không thấy màn nào trong {LevelDir}.");
                return false;
            }
            if (!Directory.Exists(Path.GetDirectoryName(OutPath)))
            {
                Debug.LogError($"[{Who}] Không thấy thư mục máy chủ {Path.GetDirectoryName(OutPath)}.");
                return false;
            }

            bool ok = true;
            var seen = new HashSet<int>();
            var sb = new StringBuilder();
            sb.Append("{\n  \"note\": \"Tự sinh từ Assets/Tutorial/Levels bằng Coinpybara ▸ Công cụ lẻ ▸ Xuất kịch bản Hướng dẫn cho máy chủ — đừng sửa tay.\",\n");
            sb.Append("  \"levels\": [\n");
            for (int i = 0; i < levels.Count; i++)
            {
                var l = levels[i];
                if (!seen.Add(l.levelIndex)) { Debug.LogError($"[{Who}] Hai màn cùng số {l.levelIndex}."); ok = false; }
                var deck = new List<string>();
                if (l.HasScriptedDeck)
                    foreach (var id in l.scriptedDeck)
                    {
                        string key = id?.Trim() ?? string.Empty;
                        if (Coinpybara.Rules.CardCatalog.Get(key) != null) deck.Add(key);
                        else { Debug.LogError($"[{Who}] Màn {l.levelIndex}: mã thẻ không tồn tại '{id}'."); ok = false; }
                    }

                sb.Append("    {");
                Field(sb, "level", l.levelIndex.ToString(CultureInfo.InvariantCulture), true);
                Field(sb, "type", Str(l.levelType.ToString()));
                Field(sb, "bots", Mathf.Clamp(l.botCount, 1, 3).ToString(CultureInfo.InvariantCulture));
                Field(sb, "startCoins", l.startCoins.ToString(CultureInfo.InvariantCulture));
                Field(sb, "startRelics", Ints(l.startRelics));
                Field(sb, "deck", l.HasScriptedDeck ? "[" + string.Join(", ", deck.Select(Str)) + "]" : "null");
                Field(sb, "dice", l.IsGuided && l.scriptedDice != null && l.scriptedDice.Count > 0 ? Ints(l.scriptedDice) : "null");
                Field(sb, "coins", l.IsGuided && l.scriptedCoins != null && l.scriptedCoins.Count > 0
                    ? "[" + string.Join(", ", l.scriptedCoins.Select(c => Str(c.ToString()))) + "]" : "null");
                Field(sb, "skipBots", (l.IsGuided && l.skipBotTurns) ? "true" : "false");
                Field(sb, "winRelics", Mathf.Clamp(l.winRelicCount, 1, 6).ToString(CultureInfo.InvariantCulture));
                Field(sb, "botScript", "[" + string.Join(", ", (l.botScript ?? new List<BotScriptEntry>()).Where(e => e != null)
                    .Select(e => $"{{ \"cardId\": {Str(e.cardId)}, \"action\": {Str(e.action.ToString())}, \"upTo\": {e.upTo} }}")) + "]");
                Field(sb, "cardRoles", "[" + string.Join(", ", (l.cardRoles ?? new List<CardRoleEntry>()).Where(e => e != null)
                    .Select(e => $"{{ \"cardId\": {Str(e.cardId)}, \"role\": {Str(e.role.ToString())} }}")) + "]");
                // Đợt 0 máy chủ giữ dữ liệu (03/12/2026): máy chủ tự phát thưởng / mở tính năng khi xác nhận xong màn.
                Field(sb, "winCondition", Str(l.winCondition.ToString()));
                string rewardItem = l.reward?.unlockItemId?.Trim();
                Field(sb, "reward", $"{{ \"quyt\": {(l.reward?.quyt ?? 0).ToString(CultureInfo.InvariantCulture)}, \"unlockItemId\": {(string.IsNullOrEmpty(rewardItem) ? "null" : Str(rewardItem))} }}");
                Field(sb, "unlocksOnWin", "[" + string.Join(", ", (l.unlocksOnWin ?? new List<string>()).Where(f => !string.IsNullOrWhiteSpace(f)).Select(f => Str(f.Trim()))) + "]");
                Field(sb, "unlockFeaturesAfterLosses", l.unlockFeaturesAfterLosses.ToString(CultureInfo.InvariantCulture));
                sb.Append(" }").Append(i < levels.Count - 1 ? ",\n" : "\n");
            }
            sb.Append("  ]\n}\n");
            if (!ok) return false;

            string json = sb.ToString();
            string old = File.Exists(OutPath) ? File.ReadAllText(OutPath) : null;
            if (old == json)
            {
                if (verbose) Debug.Log($"[{Who}] {levels.Count} màn — JSON đã đúng, không đổi.");
                return true;
            }
            File.WriteAllText(OutPath, json, new UTF8Encoding(false));
            Debug.Log($"<color=#FFB347>[{Who}]</color> Đã xuất {levels.Count} màn → {OutPath}. Nhớ deploy máy chủ để ván thật đổi theo.");
            return true;
        }

        private static void Field(StringBuilder sb, string key, string value, bool first = false)
        {
            if (!first) sb.Append(',');
            sb.Append(" \"").Append(key).Append("\": ").Append(value);
        }

        private static string Ints(List<int> list) =>
            "[" + string.Join(", ", (list ?? new List<int>()).Select(v => v.ToString(CultureInfo.InvariantCulture))) + "]";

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

    /// <summary>Lưu một Level_xx.asset (hoặc thêm / xoá màn) thì tự xuất lại JSON cho máy chủ.</summary>
    internal sealed class TutorialServerExportOnSave : AssetPostprocessor
    {
        private static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] movedFrom)
        {
            bool Hit(string[] paths) => paths.Any(p => p.StartsWith(TutorialServerExport.LevelDir + "/") && p.EndsWith(".asset"));
            if (!Hit(imported) && !Hit(deleted) && !Hit(moved) && !Hit(movedFrom)) return;
            // Chờ AssetDatabase nhập xong hẳn rồi mới đọc lại các màn.
            EditorApplication.delayCall += () => TutorialServerExport.Export(false);
        }
    }
}
