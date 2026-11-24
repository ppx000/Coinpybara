using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Coinpybara.Achievements
{
    /// <summary>
    /// Mở / đóng màn Thành tựu — viết như InventoryScene: scene "Achievements" tải CHỒNG lên màn hình chính (Additive),
    /// đóng thì gỡ scene, dọn ảnh khỏi bộ nhớ rồi báo màn chính.
    /// Mở scene Achievements trực tiếp (chơi thử trong Editor) thì nút ← nạp hẳn màn hình chính.
    /// </summary>
    public static class AchievementScene
    {
        public const string SceneName = "Achievements";

        private static Action onClosed;

        /// <summary>true khi màn Thành tựu đang nằm chồng lên một scene khác.</summary>
        public static bool IsOpenAdditive { get; private set; }

        public static void Open(Action closed)
        {
            if (IsOpenAdditive) return;
            IsOpenAdditive = true;
            onClosed = closed;
            SceneManager.LoadSceneAsync(SceneName, LoadSceneMode.Additive);
        }

        /// <summary>Đóng màn Thành tựu. Không mở chồng thì nạp hẳn <paramref name="menuScene"/>.</summary>
        public static void Close(string menuScene)
        {
            if (!IsOpenAdditive)
            {
                SceneManager.LoadScene(menuScene);
                return;
            }

            IsOpenAdditive = false;
            var callback = onClosed;
            onClosed = null;
            var op = SceneManager.UnloadSceneAsync(SceneName);
            if (op == null)
            {
                callback?.Invoke();
                return;
            }
            op.completed += _ =>
            {
                Resources.UnloadUnusedAssets();   // huy hiệu, khiên hạng ra khỏi RAM
                callback?.Invoke();
            };
        }
    }
}
