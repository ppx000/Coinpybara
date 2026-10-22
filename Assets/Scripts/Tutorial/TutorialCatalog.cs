using System.Collections.Generic;
using UnityEngine;

namespace Coinpybara.Tutorial
{
    /// <summary>
    /// Danh sách 10 màn theo thứ tự + những thứ dùng chung. TutorialManager, màn hình chính và
    /// bảng chọn màn cùng đọc từ đây, nên thêm/bớt màn chỉ cần sửa một chỗ.
    /// </summary>
    [CreateAssetMenu(fileName = "TutorialCatalog", menuName = "Coinpybara/Tutorial Catalog")]
    public class TutorialCatalog : ScriptableObject
    {
        public List<TutorialLevelData> levels = new List<TutorialLevelData>();

        [Tooltip("Prefab TutorialOverlay — tu sinh ra khi vao man")]
        public TutorialOverlay overlayPrefab;

        [Tooltip("Prefab nut MENU trong van dau (ca van thuong lan man huong dan) — ve man hinh chinh")]
        public Menu.InGameMenu inGameMenuPrefab;

        [Tooltip("Scene van dau (phai co trong Build Settings)")]
        public string gameplayScene = "Gameplay";

        [Tooltip("Scene man hinh chinh. Chua co thi nut Ve danh sach quay ve van thuong")]
        public string menuScene = "MainMenu";

        public TutorialLevelData GetLevel(int levelIndex)
            => levels.Find(l => l != null && l.levelIndex == levelIndex);
    }
}
