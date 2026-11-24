using System;
using UnityEngine;

namespace Coinpybara.UI
{
    /// <summary>
    /// Bảng tra xúc xắc (món Dice của Cửa hàng) → material dán lên khối xúc xắc 3D (atlas 3×2 ô 512 + height,
    /// cùng bố cục với Textures/Dice/Dice_Atlas.png của Capy Cam). Nằm ở Assets/Resources/DiceSkins.asset,
    /// do Coinpybara ▸ Dựng màn Kho đồ tạo lại mỗi lần chạy — đừng sửa tay.
    /// Xúc xắc chưa có atlas thì không có dòng nào ở đây: trong ván rơi về Capy Cam.
    /// </summary>
    public class DiceSkinLibrary : ScriptableObject
    {
        public const string ResourcePath = "DiceSkins";

        [Serializable]
        public struct Entry
        {
            public string itemId;
            public Material material;
        }

        public Entry[] entries = new Entry[0];

        public Material Get(string itemId)
        {
            foreach (var e in entries) if (e.itemId == itemId) return e.material;
            return null;
        }

        private static DiceSkinLibrary cached;

        public static DiceSkinLibrary Load()
        {
            if (cached == null) cached = Resources.Load<DiceSkinLibrary>(ResourcePath);
            return cached;
        }
    }
}
