using System;
using System.Collections.Generic;
using UnityEngine;

namespace Coinpybara.Shop
{
    /// <summary>Một món trong Cửa hàng. Giá tính bằng Quýt.</summary>
    [Serializable]
    public class ShopItem
    {
        public string id;
        public string displayName;
        public ShopCategory category;
        public ShopRarity rarity;
        [Tooltip("Gia bang Quyt — GIA GOC xuat cho may chu (Xuat cau hinh); app doc gia tu cau hinh may chu, khong tu o nay")]
        public int price;
        [Tooltip("Ẩn — cài sẵn trong app, chưa bán; bật trên trang quản trị")]
        public bool hidden;

        [Tooltip("Anh chinh. Lung the: mat Thuong")]
        public Sprite image;
        [Tooltip("Lung the: mat Huyen Bi. Loai khac de trong")]
        public Sprite imageAlt;

        [Tooltip("Dong phu duoi ten (o uu dai, bo lung). Trong = ten loai")]
        public string subtitle;
        [TextArea(2, 4)]
        public string description;

        [Tooltip("Dieu kien mo khoa, vd \"Hang Vang\". Trong = mua duoc binh thuong")]
        public string lockLabel;
        [Tooltip("Nhan MOI goc phai tren the")]
        public bool isNew;
        [Tooltip("Nhan giam gia, vd \"−20%\" — chi de hien, gia o tren la gia ban that")]
        public string discountLabel;

        [Tooltip("Ai cung co san; mon dau tien co danh dau nay trong loai la mon dang dung mac dinh")]
        public bool ownedByDefault;

        [Tooltip("Nhan tu dau (man Nhan vat: dong Cach nhan + nut chinh)")]
        public UnlockSource unlockSource;

        public bool IsLocked => !string.IsNullOrEmpty(lockLabel);

        /// <summary>Giá Quýt đang bán, theo cấu hình máy chủ (<see cref="ShopConfig.Price"/>) — KHÔNG đọc <see cref="price"/> (giá gốc để xuất cho máy chủ).</summary>
        public int Price => ShopConfig.Price(this);

        public string Subtitle => string.IsNullOrEmpty(subtitle) ? ShopText.Category(category) : subtitle;
    }

    /// <summary>Một mức Quýt trong gacha Rung Cây (+300 / +100 / +50).</summary>
    [Serializable]
    public class GachaQuytTier
    {
        public int amount;
        [Tooltip("Trong so (cung don vi voi cac trong so khac, vd 22 = 22%)")]
        public float weight;
        [Tooltip("Nhan tren o ket qua: QUYT / NHIEU")]
        public string label;
        [Tooltip("Co icon Quyt o o ket qua (Figma 92 / 110 / 130)")]
        public float iconSize;
    }

    public enum TopUpTag { None, Pink, Gold, Green }

    /// <summary>Một gói Nạp Ngọc. Chưa có IAP: bấm gói là cộng Ngọc thẳng (TopUpService).</summary>
    [Serializable]
    public class TopUpPack
    {
        public int ngoc;
        [Tooltip("Chu tren nut gia, vd \"10.000đ\"")]
        public string priceLabel;
        [Tooltip("Nhan goc trai tren, vd \"PHỔ BIẾN\". Trong = khong co nhan")]
        public string tag;
        public TopUpTag tagStyle;
        [Tooltip("Lan mua dau duoc gap doi Ngoc; mua roi thi an nhan")]
        public bool firstTimeDouble;
        public Sprite image;

        /// <summary>Khoá của gói (lưu "đã mua lần đầu" trong PlayerProfile, gửi máy chủ ở lệnh topup, khớp gói trong cấu hình): theo số Ngọc GỐC trong asset, không đổi dù cấu hình đổi số Ngọc.</summary>
        public string Id => "ngoc_" + ngoc;

        /// <summary>Số Ngọc theo cấu hình máy chủ (<see cref="ngoc"/> chỉ là số gốc làm khoá + xuất cấu hình).</summary>
        public int Ngoc => ShopConfig.TopUpNgoc(this);

        /// <summary>Lần đầu được gấp đôi, theo cấu hình máy chủ.</summary>
        public bool FirstTimeDouble => ShopConfig.TopUpFirstDouble(this);
    }

    /// <summary>
    /// Danh mục Cửa hàng: mọi vật phẩm, quà mỗi ngày, ưu đãi, chữ trên banner Nổi bật, luật gacha Rung Cây,
    /// các gói Nạp Ngọc.
    /// Asset ở Assets/Data/ShopCatalog.asset — menu Coinpybara ▸ Dựng màn Cửa hàng tạo lần đầu bằng
    /// số mẫu của bản thiết kế, chạy lại KHÔNG ghi đè. Sửa giá, tỉ lệ, chữ… thẳng trong Inspector.
    /// Từ Docs/KeHoach_CauHinhMayChu.md Đợt 3: mọi SỐ ở đây (giá, quà ngày, ưu đãi, Rung Cây, gói Nạp, ẩn/hiện) chỉ là bản GỐC xuất cho máy chủ
    /// (Xuất cấu hình cho máy chủ) — app lúc chạy đọc số từ cấu hình máy chủ (<see cref="Coinpybara.Net.GameConfig"/>, lớp <see cref="ShopConfig"/>);
    /// asset này giữ hình, tên, mô tả, thứ tự hiển thị, nhãn, nhân vật banner.
    /// </summary>
    [CreateAssetMenu(menuName = "Coinpybara/Shop Catalog", fileName = "ShopCatalog")]
    public class ShopCatalog : ScriptableObject
    {
        public List<ShopItem> items = new List<ShopItem>();

        [Header("Qua moi ngay (Quyt) — ngay 1..7")]
        public int[] dailyQuyt = { 10, 15, 20, 25, 30, 40, 100 };

        [Header("Uu dai — 4 o o tab Noi bat")]
        public string[] offerIds = new string[4];
        [Tooltip("Uu dai doi moi sau bao nhieu ngay")]
        public int offerPeriodDays = 14;
        [Tooltip("Ngay bat dau chu ky uu dai CHUNG cho moi nguoi, dang yyyy-MM-dd (0 gio gio Viet Nam). Chu ky k: start + k * offerPeriodDays. May chu dung de dem nguoc (Dot 0 may chu giu du lieu, 03/12/2026)")]
        public string offerStart = "2026-12-03";

        [Header("Banner Noi bat")]
        public string bannerItemId = ShopIds.Bumblebara;
        [Tooltip("Khi su kien Rung Cay dang mo, code noi them \" · CÒN N NGÀY\"")]
        public string bannerTag = "SỰ KIỆN GIỚI HẠN";
        public string[] bannerLines = new string[3];

        [Header("Rung Cay — su kien gioi han")]
        [Tooltip("Ngay bat dau, dang yyyy-MM-dd — mo luc 0 gio gio Viet Nam (UTC+7), so voi gio may chu (xem ShopClock)")]
        public string gachaStart = "2026-11-12";
        [Tooltip("So ngay mo su kien, tinh tu ngay bat dau — dong luc 0 gio gio Viet Nam cua ngay bat dau + so ngay")]
        public int gachaDays = 12;
        public int gachaCostOne = 100;
        public int gachaCostTen = 900;

        [Tooltip("Nhan vat gioi han")]
        public string gachaLimitedId = ShopIds.Bumblebara;
        public float gachaLimitedWeight = 2f;
        [Tooltip("Nhom nhan vat thuong, chia deu trong so gachaCommonWeight")]
        // Không đưa nhân vật mặc định (Capy Cá) và quà Hướng dẫn (Capy Gà) vào: quay ra gần như luôn trùng (user chốt 03/12/2026).
        public string[] gachaCommonIds = { ShopIds.CapyCaSau };
        public float gachaCommonWeight = 13f;
        [Tooltip("Cac muc Quyt, tu nhieu toi it")]
        public GachaQuytTier[] gachaQuyt =
        {
            new GachaQuytTier { amount = 300, weight = 8f,  label = "NHIỀU", iconSize = 130f },
            new GachaQuytTier { amount = 100, weight = 22f, label = "QUÝT",  iconSize = 110f },
            new GachaQuytTier { amount = 50,  weight = 55f, label = "QUÝT",  iconSize = 92f },
        };

        [Tooltip("Luot thu N chac chan ra nhan vat gioi han; ra roi thi bo dem ve 0")]
        public int gachaPity = 50;
        [Tooltip("Ra nhan vat thuong da co → doi thanh so Quyt nay")]
        public int gachaDuplicateQuyt = 300;
        [Tooltip("Da co nhan vat gioi han → luot gioi han doi thanh so Quyt nay")]
        public int gachaLimitedOwnedQuyt = 1000;
        [Tooltip("Lich su quay giu bao nhieu luot gan nhat")]
        public int gachaHistoryMax = 100;

        [Header("Nap Ngoc — 6 goi, trai sang phai, tren xuong")]
        public TopUpPack[] topUpPacks = new TopUpPack[0];

        public ShopItem Find(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            foreach (var it in items) if (it != null && it.id == id) return it;
            return null;
        }

        /// <summary>Món đang dùng mặc định của loại: món đầu tiên ai cũng có sẵn. Không có thì null.</summary>
        public ShopItem DefaultFor(ShopCategory c)
        {
            foreach (var it in items) if (it != null && it.category == c && it.ownedByDefault) return it;
            return null;
        }

        public List<ShopItem> InCategory(ShopCategory c)
        {
            var list = new List<ShopItem>();
            foreach (var it in items) if (it != null && it.category == c) list.Add(it);
            return list;
        }
    }
}
