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
    /// </summary>
    public static class CharacterScene
    {
        public const string SceneName = "Characters";

        private static Action<CharacterExit> onClosed;

        /// <summary>true khi màn Nhân vật đang nằm chồng lên một scene khác.</summary>
        public static bool IsOpenAdditive { get; private set; }

        public static void Open(Action<CharacterExit> closed)
        {
            if (IsOpenAdditive) return;
            IsOpenAdditive = true;
            onClosed = closed;
            SceneManager.LoadSceneAsync(SceneName, LoadSceneMode.Additive);
        }

        /// <summary>Đóng màn Nhân vật. Không mở chồng thì nạp hẳn <paramref name="menuScene"/> (bỏ qua <paramref name="exit"/>).</summary>
        public static void Close(string menuScene, CharacterExit exit = CharacterExit.None)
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
                Resources.UnloadUnusedAssets();   // ảnh nhân vật, nền ra khỏi RAM
                callback?.Invoke(exit);
            };
        }
    }
}
