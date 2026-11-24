using System.Collections.Generic;
using UnityEngine;
using Coinpybara.Cards;
using Coinpybara.UI;

namespace Coinpybara.Shop
{
    /// <summary>
    /// Xúc xắc · lưng thẻ · mặt thẻ đang trang bị (màn Kho đồ) dùng trong ván — HANDOFF Kho đồ mục 6.
    /// Chỉ trên máy người chơi: xúc xắc chỉ đổi khi ghế 0 tung; lưng và mặt thẻ dùng chung cho cả bàn.
    /// Đang dùng món mặc định thì trả null / false — chỗ gọi giữ thứ dựng sẵn trong scene.
    /// Thiếu tài nguyên thì cũng rơi về món mặc định, chỉ ghi Debug.LogWarning (một lần), không chặn ván.
    /// </summary>
    public static class EquippedCosmetics
    {
        private static readonly HashSet<string> warned = new HashSet<string>();

        private static void WarnOnce(string key, string message)
        {
            if (warned.Add(key)) Debug.LogWarning("[EquippedCosmetics] " + message);
        }

        /// <summary>ID món đang dùng nếu KHÁC món mặc định của loại; null = mặc định (hoặc không đọc được danh mục).</summary>
        private static string NonDefault(ShopCategory c)
        {
            var catalog = ShopCatalogLink.Catalog;
            if (catalog == null)
            {
                if (!string.IsNullOrEmpty(Tutorial.PlayerProfile.GetEquipped(ShopService.Slot(c))))
                    WarnOnce("link", $"Thiếu Resources/{ShopCatalogLink.ResourcePath}.asset — chạy Coinpybara ▸ Dựng màn Kho đồ. Ván dùng đồ mặc định.");
                return null;
            }
            string id = ShopService.EquippedId(catalog, c);
            var def = catalog.DefaultFor(c);
            return def != null && def.id == id ? null : id;
        }

        /// <summary>Material xúc xắc ghế 0 đang dùng; null = Capy Cam (khuôn dựng sẵn).</summary>
        public static Material DiceMaterial()
        {
            string id = NonDefault(ShopCategory.Dice);
            if (id == null) return null;
            var lib = DiceSkinLibrary.Load();
            var mat = lib != null ? lib.Get(id) : null;
            if (mat == null)
                WarnOnce("dice:" + id, $"Xúc xắc \"{id}\" chưa có atlas 3D (Resources/{DiceSkinLibrary.ResourcePath}.asset) — dùng Capy Cam.");
            return mat;
        }

        /// <summary>Lưng thường + lưng Huyền Bí của bộ lưng đang dùng. false = bộ mặc định (giữ ảnh trong scene).</summary>
        public static bool TryCardBacks(out Sprite normal, out Sprite mystery)
        {
            normal = mystery = null;
            string id = NonDefault(ShopCategory.CardBack);
            if (id == null) return false;
            var item = ShopCatalogLink.Catalog.Find(id);
            if (item == null || item.image == null || item.imageAlt == null)
            {
                WarnOnce("back:" + id, $"Bộ lưng \"{id}\" thiếu ảnh lưng thường / Huyền Bí trong ShopCatalog — dùng lưng mặc định.");
                return false;
            }
            normal = item.image;
            mystery = item.imageAlt;
            return true;
        }

        /// <summary>Mặt lá <paramref name="cardId"/> của bộ mặt thẻ đang dùng; null = dùng ảnh bộ gốc.</summary>
        public static Sprite CardFace(string cardId)
        {
            string id = NonDefault(ShopCategory.CardFace);
            if (id == null) return null;
            var sets = CardFaceSet.Load();
            var face = sets != null ? sets.Get(id, cardId) : null;
            if (face == null)
                WarnOnce("face:" + id, $"Bộ mặt thẻ \"{id}\" chưa có đủ ảnh từng lá (Resources/{CardFaceSet.ResourcePath}.asset) — lá thiếu dùng ảnh bộ gốc.");
            return face;
        }
    }
}
