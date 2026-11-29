using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Coinpybara.Shop
{
    /// <summary>
    /// Mở / đóng Cửa hàng: scene "Shop" tải CHỒNG lên màn hình chính (Additive) để màn hình chính không phải
    /// dựng lại; đóng thì gỡ scene và dọn ảnh của Cửa hàng khỏi bộ nhớ.
    /// Mở scene Shop trực tiếp (chơi thử trong Editor) thì nút quay lại chuyển hẳn sang màn hình chính.
    /// </summary>
    public static class ShopScene
    {
        public const string SceneName = "Shop";

        private static Action onClosed;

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
            onClosed = closed;
            RequestedTab = tab;
            RequestedTopUp = topUp;
            SceneManager.LoadSceneAsync(SceneName, LoadSceneMode.Additive);
        }

        /// <summary>Đóng Cửa hàng. Không mở chồng thì nạp hẳn <paramref name="menuScene"/>.</summary>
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
                Resources.UnloadUnusedAssets();   // ảnh lớn của Cửa hàng (nền, nhân vật) ra khỏi RAM
                callback?.Invoke();
            };
        }
    }
}
