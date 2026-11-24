using UnityEngine;

namespace Coinpybara.Shop
{
    /// <summary>
    /// Đường dẫn tới ShopCatalog cho những chỗ không có ô kéo thả (ván đấu đọc món đang trang bị).
    /// Assets/Resources/ShopCatalogLink.asset — Coinpybara ▸ Dựng màn Kho đồ tạo lại mỗi lần chạy.
    /// </summary>
    public class ShopCatalogLink : ScriptableObject
    {
        public const string ResourcePath = "ShopCatalogLink";

        public ShopCatalog catalog;

        private static ShopCatalogLink cached;

        /// <summary>Danh mục Cửa hàng; null nếu chưa chạy Dựng màn Kho đồ.</summary>
        public static ShopCatalog Catalog
        {
            get
            {
                if (cached == null) cached = Resources.Load<ShopCatalogLink>(ResourcePath);
                return cached != null ? cached.catalog : null;
            }
        }
    }
}
