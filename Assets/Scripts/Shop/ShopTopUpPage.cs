using UnityEngine;

namespace Coinpybara.Shop
{
    /// <summary>
    /// Màn Nạp Ngọc (Figma Shop_NapNgoc): lưới 3×2 gói, không có thanh tab, header chỉ còn ô Ngọc.
    /// Bấm nút giá → TopUpService (chưa IAP: cộng thẳng). Hai nút "Lịch sử nạp" / "Đặt giới hạn nạp" chưa có
    /// thiết kế màn nên không dựng (user chốt 12/11/2026).
    /// </summary>
    public class ShopTopUpPage : MonoBehaviour
    {
        public ShopTopUpPack[] packs = new ShopTopUpPack[6];

        private ShopController controller;

        public void Init(ShopController owner)
        {
            controller = owner;
            foreach (var p in packs)
                if (p != null) p.Clicked += Buy;
        }

        /// <summary>
        /// Khách chưa nạp lần nào → hộp nhắc liên kết trước khi mua (HANDOFF Đăng nhập mục 7.3; chưa chốt — đang làm
        /// "ĐỂ SAU vẫn cho mua"). LIÊN KẾT NGAY: đóng Cửa hàng, màn hình chính mở Cài đặt ▸ Tài khoản.
        /// </summary>
        private void Buy(TopUpPack pack)
        {
            var box = Coinpybara.Menu.LinkReminder.BeforeFirstTopUp ? Coinpybara.UI.NoticeDialog.Instance : null;
            if (box == null)
            {
                TopUpService.Purchase(pack, _ => controller.RefreshAll());
                return;
            }
            box.ShowLinkReminder(() => TopUpService.Purchase(pack, _ => controller.RefreshAll()), () =>
            {
                Coinpybara.Menu.LinkReminder.SettingsRequested = true;
                controller.CloseShop();
            });
        }

        public void Refresh()
        {
            // Gói app có mà cấu hình máy chủ không có thì không hiện (ShopConfig.TopUp đã cảnh báo).
            var list = ShopConfig.TopUpPacks(controller.Catalog);
            int n = list.Count;
            if (n > packs.Length)
                Debug.LogError($"[Shop] Danh mục có {n} gói Nạp Ngọc nhưng màn chỉ có {packs.Length} ô — chạy lại Coinpybara ▸ Dựng màn Cửa hàng.");
            for (int i = 0; i < packs.Length; i++)
                if (packs[i] != null) packs[i].Bind(i < n ? list[i] : null);
        }
    }
}
