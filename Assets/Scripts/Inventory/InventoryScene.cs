using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Coinpybara.Inventory
{
    /// <summary>Màn chính làm gì tiếp sau khi Kho đồ đóng (nút chính "ĐẾN HƯỚNG DẪN").</summary>
    public enum InventoryExit { None, TutorialLevels }

    /// <summary>
    /// Mở / đóng màn Kho đồ — viết như CharacterScene: scene "Inventory" tải CHỒNG lên màn hình chính (Additive),
    /// đóng thì gỡ scene, dọn ảnh khỏi bộ nhớ rồi báo màn chính kèm việc cần làm tiếp.
    /// Mở scene Inventory trực tiếp (chơi thử trong Editor) thì nút ← nạp hẳn màn hình chính.
    /// </summary>
    public static class InventoryScene
    {
        public const string SceneName = "Inventory";

        private static Action<InventoryExit> onClosed;

        /// <summary>true khi Kho đồ đang nằm chồng lên một scene khác.</summary>
        public static bool IsOpenAdditive { get; private set; }

        public static void Open(Action<InventoryExit> closed)
        {
            if (IsOpenAdditive) return;
            IsOpenAdditive = true;
            onClosed = closed;
            SceneManager.LoadSceneAsync(SceneName, LoadSceneMode.Additive);
        }

        /// <summary>Đóng Kho đồ. Không mở chồng thì nạp hẳn <paramref name="menuScene"/> (bỏ qua <paramref name="exit"/>).</summary>
        public static void Close(string menuScene, InventoryExit exit = InventoryExit.None)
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
                callback?.Invoke(exit);
                return;
            }
            op.completed += _ =>
            {
                Resources.UnloadUnusedAssets();   // ảnh xúc xắc, lưng, mặt thẻ ra khỏi RAM
                callback?.Invoke(exit);
            };
        }
    }
}
