using System.Globalization;

namespace Coinpybara.Shop
{
    /// <summary>Loại vật phẩm = tab của Cửa hàng. Tên enum cũng là khoá lưu món đang dùng (PlayerProfile.GetEquipped).</summary>
    public enum ShopCategory { Character, Dice, CardBack, CardFace, Outfit }

    public enum ShopRarity { Common, Rare, Epic, Legendary }

    /// <summary>5 trạng thái của thẻ vật phẩm (Figma component "Shop/Thẻ vật phẩm").</summary>
    public enum ShopItemState { Equipped, Owned, Buy, Short, Locked }

    /// <summary>
    /// Nhận vật phẩm từ đâu (màn Nhân vật: dòng "Cách nhận" + nút chính). Thay cho việc so chuỗi lockLabel.
    /// Default = có sẵn, Shop = mua bằng Quýt, Tutorial = thưởng Hướng dẫn, Ranked = Xếp hạng, Gacha = Rung Cây.
    /// </summary>
    public enum UnlockSource { Default, Shop, Tutorial, Ranked, Gacha }

    /// <summary>7 tab dọc, từ trên xuống.</summary>
    public enum ShopTab { Limited, Featured, Characters, Outfits, Dice, CardBacks, CardFaces }

    /// <summary>
    /// ID vật phẩm dùng chung giữa danh mục Cửa hàng, thưởng Hướng dẫn và bảng mô hình nhân vật.
    /// Ba món thưởng Hướng dẫn giữ nguyên ID cũ (dice_wood, capy_new_1, cardback_1) để tiến trình đã lưu vẫn khớp.
    /// </summary>
    public static class ShopIds
    {
        public const string CapyCa     = "char_capy_ca";      // mặc định
        public const string CapyGa     = "capy_new_1";        // thưởng Hướng dẫn màn 7
        public const string CapyCaSau  = "char_capy_ca_sau";
        public const string Vit        = "char_vit";
        public const string CapyVit    = "char_capy_vit";
        public const string Bumblebara = "char_bumblebara";

        public const string DiceCapyCam  = "dice_capy_cam";   // mặc định
        public const string DiceGoSoi    = "dice_wood";       // thưởng Hướng dẫn màn 3
        public const string DiceBacHa    = "dice_bac_ha";
        public const string DiceKeoDau   = "dice_keo_dau";
        public const string DiceDemSao   = "dice_dem_sao";
        public const string DiceHoangKim = "dice_hoang_kim";

        public const string BackCapycoin = "back_capycoin";   // mặc định (lưng gốc BACK_Normal / BACK_Mystery)
        public const string BackBacHa = "cardback_1";         // thưởng Hướng dẫn màn 5
        public const string BackToOng = "back_to_ong";

        public const string FaceNguyenBan = "face_nguyen_ban"; // mặc định (bộ thẻ gốc, Resources/CardsRounded)
        public const string FaceCapyQuyt = "face_capy_quyt";
    }

    public static class ShopText
    {
        public static string Rarity(ShopRarity r)
        {
            switch (r)
            {
                case ShopRarity.Common: return "THƯỜNG";
                case ShopRarity.Rare:   return "HIẾM";
                case ShopRarity.Epic:   return "SỬ THI";
                default:                return "HUYỀN THOẠI";
            }
        }

        public static string Category(ShopCategory c)
        {
            switch (c)
            {
                case ShopCategory.Character: return "Nhân vật";
                case ShopCategory.Dice:      return "Xúc xắc";
                case ShopCategory.CardBack:  return "Lưng thẻ";
                case ShopCategory.CardFace:  return "Mặt thẻ";
                default:                     return "Trang phục";
            }
        }

        /// <summary>Chấm ngăn hàng nghìn kiểu Việt: 12500 → "12.500".</summary>
        public static string Money(int n) => n.ToString("#,0", CultureInfo.InvariantCulture).Replace(',', '.');
    }
}
