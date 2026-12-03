using UnityEngine;

namespace Coinpybara.Quests
{
    /// <summary>
    /// Đường dẫn tới QuestCatalog cho ván đấu (danh mục nhiệm vụ cho ván đấu).
    /// Assets/Resources/QuestCatalogLink.asset — Coinpybara ▸ Dựng màn hình chính tạo lại mỗi lần chạy.
    /// </summary>
    public class QuestCatalogLink : ScriptableObject
    {
        public const string ResourcePath = "QuestCatalogLink";

        public QuestCatalog catalog;

        private static QuestCatalogLink cached;

        public static QuestCatalog Catalog
        {
            get
            {
                if (cached == null) cached = Resources.Load<QuestCatalogLink>(ResourcePath);
                return cached != null ? cached.catalog : null;
            }
        }
    }
}
