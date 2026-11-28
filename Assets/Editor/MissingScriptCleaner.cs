using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Coinpybara.EditorTools
{
    /// <summary>
    /// Gỡ các component "Missing Script" khỏi scene ván đấu. 28/11/2026 đã xoá 7 manager luật cũ (TurnManager,
    /// AuctionManager, DeckManager, DiceManager, CoinFlipManager, MinigameManager, CardResolver) — scene vẫn giữ
    /// chỗ của chúng trên [GameCore] dưới dạng script mất, Unity báo cảnh báo mỗi lần mở scene.
    /// Chỉ gỡ component mất script; không đụng object hay component nào khác.
    /// </summary>
    internal static class MissingScriptCleaner
    {
        private const string Title = "Dọn script cũ ở scene ván đấu";

        [MenuItem("Coinpybara/Công cụ lẻ/Dọn script cũ ở scene ván đấu", false, 117)]
        private static void Clean()
        {
            string path = TutorialBuilder.FindScenePath(SceneOrder.GameplaySceneName);
            if (path == null)
            {
                EditorUtility.DisplayDialog(Title, $"Không tìm thấy scene '{SceneOrder.GameplaySceneName}'.", "OK");
                return;
            }

            var scene = SceneManager.GetSceneByPath(path);
            bool openedHere = !scene.isLoaded;
            if (openedHere) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);

            int removed = 0;
            var report = new System.Text.StringBuilder();
            foreach (var root in scene.GetRootGameObjects())
                foreach (var t in root.GetComponentsInChildren<Transform>(true))
                {
                    int n = GameObjectUtility.RemoveMonoBehavioursWithMissingScript(t.gameObject);
                    if (n <= 0) continue;
                    removed += n;
                    report.AppendLine($"• {GetPath(t)}: {n}");
                }

            if (removed > 0)
            {
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }
            if (openedHere) EditorSceneManager.CloseScene(scene, true);

            string msg = removed > 0
                ? $"Đã gỡ {removed} script mất khỏi {path} và lưu scene:\n{report}"
                : $"{path} không còn script mất nào.";
            Debug.Log($"[MissingScriptCleaner] {msg}");
            EditorUtility.DisplayDialog(Title, msg, "OK");
        }

        private static string GetPath(Transform t)
        {
            string p = t.name;
            for (var x = t.parent; x != null; x = x.parent) p = x.name + "/" + p;
            return p;
        }
    }
}
