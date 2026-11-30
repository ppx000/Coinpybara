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
    /// Đóng lần hai trong lúc đang gỡ thì bỏ qua (Đợt 5 — kể cả Kho đồ mở từ Phòng chờ); scene bị gỡ ngoài ý muốn thì tự hạ
    /// cờ (Đợt 4) — như ShopScene.
    /// </summary>
    public static class InventoryScene
    {
        public const string SceneName = "Inventory";

        private static Action<InventoryExit> onClosed;
        /// <summary>Đã gọi gỡ scene, đang chờ xong — lần Close sau bỏ qua.</summary>
        private static bool closing;

        /// <summary>true khi Kho đồ đang nằm chồng lên một scene khác.</summary>
        public static bool IsOpenAdditive { get; private set; }

        public static void Open(Action<InventoryExit> closed)
        {
            if (IsOpenAdditive) return;
            IsOpenAdditive = true;
            closing = false;
            onClosed = closed;
            SceneManager.sceneUnloaded -= OnUnloaded;
            SceneManager.sceneUnloaded += OnUnloaded;
            SceneManager.LoadSceneAsync(SceneName, LoadSceneMode.Additive);
        }

        /// <summary>Đóng Kho đồ. Không mở chồng thì nạp hẳn <paramref name="menuScene"/> (bỏ qua <paramref name="exit"/>).</summary>
        public static void Close(string menuScene, InventoryExit exit = InventoryExit.None)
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
                callback?.Invoke(exit);
                return;
            }
            op.completed += _ =>
            {
                closing = false;
                Resources.UnloadUnusedAssets();   // ảnh xúc xắc, lưng, mặt thẻ ra khỏi RAM
                callback?.Invoke(exit);
            };
        }

        /// <summary>Scene bị gỡ mà không qua <see cref="Close"/>: hạ cờ, bỏ callback (trỏ tới màn đã huỷ).</summary>
        private static void OnUnloaded(Scene scene)
        {
            if (scene.name != SceneName) return;
            SceneManager.sceneUnloaded -= OnUnloaded;
            if (!IsOpenAdditive) return;
            Debug.Log("[InventoryScene] Kho đồ bị gỡ cùng màn bên dưới (không qua nút đóng) — hạ cờ mở chồng.");
            IsOpenAdditive = false;
            closing = false;
            onClosed = null;
        }
    }
}
