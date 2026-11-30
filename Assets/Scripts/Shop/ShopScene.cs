using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Coinpybara.Shop
{
    /// <summary>
    /// Mở / đóng Cửa hàng: scene "Shop" tải CHỒNG lên màn hình chính (Additive) để màn hình chính không phải
    /// dựng lại; đóng thì gỡ scene và dọn ảnh của Cửa hàng khỏi bộ nhớ.
    /// Mở scene Shop trực tiếp (chơi thử trong Editor) thì nút quay lại chuyển hẳn sang màn hình chính.
    /// Đóng lần hai trong lúc đang gỡ (chạm đúp / hai ngón vào ←) thì bỏ qua (Đợt 5). Scene bị gỡ ngoài ý muốn (cả màn hình bị
    /// thay — bị đẩy ra, bị khoá → scene Loading) thì tự hạ cờ, lần sau mở lại được (Đợt 4).
    /// </summary>
    public static class ShopScene
    {
        public const string SceneName = "Shop";

        private static Action onClosed;
        /// <summary>Đã gọi gỡ scene, đang chờ xong — lần Close sau bỏ qua.</summary>
        private static bool closing;

        /// <summary>true khi Cửa hàng đang nằm chồng lên một scene khác.</summary>
        public static bool IsOpenAdditive { get; private set; }

        /// <summary>Tab muốn mở lần tới (null = tab mặc định của ShopController). ShopController đọc một lần rồi xoá.</summary>
        public static ShopTab? RequestedTab { get; private set; }

        /// <summary>Mở thẳng trang Nạp Ngọc lần tới (nút + ở ô Ngọc màn hình chính). ShopController đọc một lần rồi xoá.</summary>
        public static bool RequestedTopUp { get; private set; }

        public static bool TakeRequestedTopUp()
        {
            bool v = RequestedTopUp;
            RequestedTopUp = false;
            return v;
        }

        public static ShopTab? TakeRequestedTab()
        {
            var t = RequestedTab;
            RequestedTab = null;
            return t;
        }

        /// <param name="tab">Mở thẳng vào tab này (vd. màn Nhân vật ▸ ĐẾN RUNG CÂY → tab Giới hạn).</param>
        /// <param name="topUp">Mở thẳng trang Nạp Ngọc (user chốt 30/11/2026: nút + ở ô Ngọc màn hình chính).</param>
        public static void Open(Action closed, ShopTab? tab = null, bool topUp = false)
        {
            if (IsOpenAdditive) return;
            IsOpenAdditive = true;
            closing = false;
            onClosed = closed;
            RequestedTab = tab;
            RequestedTopUp = topUp;
            SceneManager.sceneUnloaded -= OnUnloaded;
            SceneManager.sceneUnloaded += OnUnloaded;
            SceneManager.LoadSceneAsync(SceneName, LoadSceneMode.Additive);
        }

        /// <summary>Đóng Cửa hàng. Không mở chồng thì nạp hẳn <paramref name="menuScene"/>.</summary>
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
                Resources.UnloadUnusedAssets();   // ảnh lớn của Cửa hàng (nền, nhân vật) ra khỏi RAM
                callback?.Invoke();
            };
        }

        /// <summary>
        /// Scene Cửa hàng bị gỡ mà không qua <see cref="Close"/> (LoadScene thay cả màn hình): hạ cờ, bỏ callback — nó trỏ tới
        /// màn hình chính đã bị huỷ cùng lúc.
        /// </summary>
        private static void OnUnloaded(Scene scene)
        {
            if (scene.name != SceneName) return;
            SceneManager.sceneUnloaded -= OnUnloaded;
            if (!IsOpenAdditive) return;
            Debug.Log("[ShopScene] Cửa hàng bị gỡ cùng màn hình chính (không qua nút đóng) — hạ cờ mở chồng.");
            IsOpenAdditive = false;
            closing = false;
            onClosed = null;
        }
    }
}
