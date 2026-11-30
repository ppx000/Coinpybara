using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Coinpybara.Achievements
{
    /// <summary>
    /// Mở / đóng màn Thành tựu — viết như InventoryScene: scene "Achievements" tải CHỒNG lên màn hình chính (Additive),
    /// đóng thì gỡ scene, dọn ảnh khỏi bộ nhớ rồi báo màn chính.
    /// Mở scene Achievements trực tiếp (chơi thử trong Editor) thì nút ← nạp hẳn màn hình chính.
    /// Đóng lần hai trong lúc đang gỡ thì bỏ qua (Đợt 5); scene bị gỡ ngoài ý muốn thì tự hạ cờ (Đợt 4) — như ShopScene.
    /// </summary>
    public static class AchievementScene
    {
        public const string SceneName = "Achievements";

        private static Action onClosed;
        /// <summary>Đã gọi gỡ scene, đang chờ xong — lần Close sau bỏ qua.</summary>
        private static bool closing;

        /// <summary>true khi màn Thành tựu đang nằm chồng lên một scene khác.</summary>
        public static bool IsOpenAdditive { get; private set; }

        public static void Open(Action closed)
        {
            if (IsOpenAdditive) return;
            IsOpenAdditive = true;
            closing = false;
            onClosed = closed;
            SceneManager.sceneUnloaded -= OnUnloaded;
            SceneManager.sceneUnloaded += OnUnloaded;
            SceneManager.LoadSceneAsync(SceneName, LoadSceneMode.Additive);
        }

        /// <summary>Đóng màn Thành tựu. Không mở chồng thì nạp hẳn <paramref name="menuScene"/>.</summary>
        public static void Close(string menuScene)
        {
            if (closing) return;   // lần chạm thứ hai trong lúc đang gỡ
            if (!IsOpenAdditive)
            {
                SceneManager.LoadScene(menuScene);
                return;
            }

            SceneManager.sceneUnloaded -= OnUnloaded;
            IsOpenAdditive = false;
            closing = true;
            var callback = onClosed;
            onClosed = null;
            var op = SceneManager.UnloadSceneAsync(SceneName);
            if (op == null)
            {
                closing = false;
                callback?.Invoke();
                return;
            }
            op.completed += _ =>
            {
                closing = false;
                Resources.UnloadUnusedAssets();   // huy hiệu, khiên hạng ra khỏi RAM
                callback?.Invoke();
            };
        }

        /// <summary>Scene bị gỡ mà không qua <see cref="Close"/>: hạ cờ, bỏ callback (trỏ tới màn hình chính đã huỷ).</summary>
        private static void OnUnloaded(Scene scene)
        {
            if (scene.name != SceneName) return;
            SceneManager.sceneUnloaded -= OnUnloaded;
            if (!IsOpenAdditive) return;
            Debug.Log("[AchievementScene] Màn Thành tựu bị gỡ cùng màn hình chính (không qua nút đóng) — hạ cờ mở chồng.");
            IsOpenAdditive = false;
            closing = false;
            onClosed = null;
        }
    }
}
