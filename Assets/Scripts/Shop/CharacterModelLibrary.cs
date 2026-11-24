using System;
using UnityEngine;

namespace Coinpybara.Shop
{
    /// <summary>
    /// Bảng tra nhân vật → mô hình 3D cưỡi mây + ảnh mặt (avatar bảng góc). Nằm ở
    /// Assets/Resources/CharacterModels.asset, do Coinpybara ▸ Công cụ lẻ ▸ Gắn mô hình capy (và Dựng sân đấu)
    /// tạo lại mỗi lần chạy — đừng sửa tay.
    /// </summary>
    public class CharacterModelLibrary : ScriptableObject
    {
        public const string ResourcePath = "CharacterModels";

        [Serializable]
        public struct Entry
        {
            public string characterId;
            [Tooltip("Prefab CapyModel_<ten>: goc o chan, mat nhin +Z, da can co")]
            public GameObject model;
            public Sprite avatar;
        }

        public Entry[] entries = new Entry[0];

        public bool TryGet(string characterId, out Entry entry)
        {
            foreach (var e in entries)
                if (e.characterId == characterId) { entry = e; return true; }
            entry = default;
            return false;
        }

        private static CharacterModelLibrary cached;

        public static CharacterModelLibrary Load()
        {
            if (cached == null) cached = Resources.Load<CharacterModelLibrary>(ResourcePath);
            return cached;
        }
    }
}
