using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Coinpybara.Characters
{
    /// <summary>Màn chính làm gì tiếp sau khi màn Nhân vật đóng (nút chính "ĐẾN HƯỚNG DẪN" / "ĐẾN RUNG CÂY").</summary>
    public enum CharacterExit { None, TutorialLevels, ShopLimited }

    /// <summary>
    /// Mở / đóng màn Nhân vật — viết như ShopScene: scene "Characters" tải CHỒNG lên màn hình chính (Additive),
    /// đóng thì gỡ scene, dọn ảnh khỏi bộ nhớ rồi báo màn chính kèm việc cần làm tiếp.
    /// Mở scene Characters trực tiếp (chơi thử trong Editor) thì nút ← nạp hẳn màn hình chính.
    /// Đóng lần hai trong lúc đang gỡ thì bỏ qua (Đợt 5); scene bị gỡ ngoài ý muốn thì tự hạ cờ (Đợt 4) — như ShopScene.
    /// </summary>
    public static class CharacterScene
    {
        public const string SceneName = "Characters";

        private static Action<CharacterExit> onClosed;
        /// <summary>Đã gọi gỡ scene, đang chờ xong — lần Close sau bỏ qua.</summary>
        private static bool closing;

        /// <summary>true khi màn Nhân vật đang nằm chồng lên một scene khác.</summary>
        public static bool IsOpenAdditive { get; private set; }

        public static void Open(Action<CharacterExit> closed)
        {
            if (IsOpenAdditive) return;
            IsOpenAdditive = true;
            closing = false;
            onClosed = closed;
            SceneManager.sceneUnloaded -= OnUnloaded;
            SceneManager.sceneUnloaded += OnUnloaded;
            SceneManager.LoadSceneAsync(SceneName, LoadSceneMode.Additive);
        }

        /// <summary>Đóng màn Nhân vật. Không mở chồng thì nạp hẳn <paramref name="menuScene"/> (bỏ qua <paramref name="exit"/>).</summary>
        public static void Close(string menuScene, CharacterExit exit = CharacterExit.None)
        {
            if (closing) return;   // lần chạm thứ hai (hoặc ← cùng ĐẾN RUNG CÂY) trong lúc đang gỡ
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
                Resources.UnloadUnusedAssets();   // ảnh nhân vật, nền ra khỏi RAM
                callback?.Invoke(exit);
            };
        }

        /// <summary>Scene bị gỡ mà không qua <see cref="Close"/>: hạ cờ, bỏ callback (trỏ tới màn hình chính đã huỷ).</summary>
        private static void OnUnloaded(Scene scene)
        {
            if (scene.name != SceneName) return;
            SceneManager.sceneUnloaded -= OnUnloaded;
            if (!IsOpenAdditive) return;
            Debug.Log("[CharacterScene] Màn Nhân vật bị gỡ cùng màn hình chính (không qua nút đóng) — hạ cờ mở chồng.");
            IsOpenAdditive = false;
            closing = false;
            onClosed = null;
        }
    }
}
