using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using Coinpybara.Tutorial;

namespace Coinpybara.EditorTools
{
    /// <summary>
    /// Xếp Build Settings theo thứ tự Loading (0) → màn hình chính → ván đấu → Cửa hàng → Nhân vật → Kho đồ → Thành tựu → Phòng chờ → Chọn màn Hướng dẫn,
    /// rồi tới các scene khác giữ nguyên (trừ scene mẫu trong Assets/FacebookSDK — bỏ ra).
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
                AssetDatabase.LoadAssetAtPath<SceneAsset>(ShopBuilder.ScenePath) != null ? ShopBuilder.ScenePath : null,
                AssetDatabase.LoadAssetAtPath<SceneAsset>(CharacterBuilder.ScenePath) != null ? CharacterBuilder.ScenePath : null,
                AssetDatabase.LoadAssetAtPath<SceneAsset>(InventoryBuilder.ScenePath) != null ? InventoryBuilder.ScenePath : null,
                AssetDatabase.LoadAssetAtPath<SceneAsset>(AchievementBuilder.ScenePath) != null ? AchievementBuilder.ScenePath : null,
                AssetDatabase.LoadAssetAtPath<SceneAsset>(LobbyBuilder.ScenePath) != null ? LobbyBuilder.ScenePath : null,
                AssetDatabase.LoadAssetAtPath<SceneAsset>(TutorialSelectBuilder.ScenePath) != null ? TutorialSelectBuilder.ScenePath : null,
            }.Where(p => p != null).ToList();

            var list = new List<EditorBuildSettingsScene>(ordered.Select(p => new EditorBuildSettingsScene(p, true)));
            // Bỏ scene mẫu của SDK (Facebook có scene "MainMenu" trùng tên màn hình chính): không lọt vào bản build,
            // và SceneManager.LoadScene("MainMenu") không nạp nhầm.
            list.AddRange(EditorBuildSettings.scenes.Where(s => !ordered.Contains(s.path)
                                                                && !s.path.StartsWith("Assets/FacebookSDK/")));
            EditorBuildSettings.scenes = list.ToArray();
        }
    }
}
