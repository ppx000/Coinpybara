using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using Coinpybara.Tutorial;

namespace Coinpybara.EditorTools
{
    /// <summary>
    /// Xếp Build Settings theo thứ tự Loading (0) → màn hình chính → ván đấu, rồi tới các scene khác giữ nguyên.
    /// Không có menu riêng: builder nào dựng scene xong thì gọi <see cref="Apply"/>, scene chưa có thì bỏ qua.
    /// Tên scene màn hình chính và ván đấu đọc từ catalog Hướng dẫn (chưa có catalog thì dùng tên mặc định).
    /// </summary>
    internal static class SceneOrder
    {
        internal static string MenuSceneName => Catalog() is { } c && !string.IsNullOrEmpty(c.menuScene) ? c.menuScene : "MainMenu";
        internal static string GameplaySceneName => Catalog() is { } c && !string.IsNullOrEmpty(c.gameplayScene) ? c.gameplayScene : "Gameplay";

        internal static TutorialCatalog Catalog() => AssetDatabase.LoadAssetAtPath<TutorialCatalog>(TutorialBuilder.CatalogPath);

        internal static void Apply()
        {
            var ordered = new[]
            {
                AssetDatabase.LoadAssetAtPath<SceneAsset>(LoadingBuilder.ScenePath) != null ? LoadingBuilder.ScenePath : null,
                TutorialBuilder.FindScenePath(MenuSceneName),
                TutorialBuilder.FindScenePath(GameplaySceneName),
            }.Where(p => p != null).ToList();

            var list = new List<EditorBuildSettingsScene>(ordered.Select(p => new EditorBuildSettingsScene(p, true)));
            list.AddRange(EditorBuildSettings.scenes.Where(s => !ordered.Contains(s.path)));
            EditorBuildSettings.scenes = list.ToArray();
        }
    }
}
