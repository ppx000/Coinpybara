using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Coinpybara.TutorialSelect
{
    /// <summary>
    /// Mở / đóng màn chọn màn Hướng dẫn — viết như CharacterScene: scene "TutorialSelect" tải CHỒNG lên màn hình chính (Additive),
    /// đóng thì gỡ scene, dọn ảnh khỏi bộ nhớ rồi báo màn hình chính (hiện lại phần nó đã tắt).
    /// Mở scene TutorialSelect trực tiếp (chơi thử trong Editor) thì nút ← nạp hẳn màn hình chính.
    /// Đóng lần hai trong lúc đang gỡ thì bỏ qua; scene bị gỡ ngoài ý muốn thì tự hạ cờ — như CharacterScene.
    /// </summary>
    public static class TutorialSelectScene
    {
        public const string SceneName = "TutorialSelect";

        private static Action onClosed;
        /// <summary>Đã gọi gỡ scene, đang chờ xong — lần Close sau bỏ qua.</summary>
        private static bool closing;

        /// <summary>true khi màn chọn màn đang nằm chồng lên một scene khác.</summary>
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

        /// <summary>Đóng màn chọn màn. Không mở chồng thì nạp hẳn <paramref name="menuScene"/>.</summary>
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
                Resources.UnloadUnusedAssets();   // ảnh thẻ, nền ra khỏi RAM
                callback?.Invoke();
            };
        }

        /// <summary>Scene bị gỡ mà không qua <see cref="Close"/> (vd vào màn Loading): hạ cờ, bỏ callback (trỏ tới màn hình chính đã huỷ).</summary>
        private static void OnUnloaded(Scene scene)
        {
            if (scene.name != SceneName) return;
            SceneManager.sceneUnloaded -= OnUnloaded;
            if (!IsOpenAdditive) return;
            Debug.Log("[TutorialSelectScene] Màn chọn màn bị gỡ cùng màn hình chính (không qua nút ←) — hạ cờ mở chồng.");
            IsOpenAdditive = false;
            closing = false;
            onClosed = null;
        }
    }
}
