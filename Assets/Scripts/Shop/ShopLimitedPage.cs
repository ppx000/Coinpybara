using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Coinpybara.Tutorial;

namespace Coinpybara.Shop
{
    /// <summary>
    /// Tab Giới hạn: sự kiện "Rung Cây Quýt" (Figma Shop_GioiHan). RUNG 1 LẦN / RUNG 10 LẦN → thiếu Ngọc thì hiện
    /// popup Thiếu Ngọc; đủ thì trừ Ngọc, cây rung (quả vàng rụng nếu có nhân vật giới hạn) rồi hiện Kết quả.
    /// Nút (i) mở popup Thông tin chi tiết / Lịch sử quay.
    /// </summary>
    public class ShopLimitedPage : MonoBehaviour
    {
        public TextMeshProUGUI eventTag;
        public Image prizePicture;
        public TextMeshProUGUI prizeName;
        public Button oneButton;
        public TextMeshProUGUI onePrice;
        public Button tenButton;
        public TextMeshProUGUI tenPrice;
        public Button infoButton;
        public GachaTree tree;

        private ShopController controller;

        public void Init(ShopController owner)
        {
            controller = owner;
            if (oneButton != null) oneButton.onClick.AddListener(() => Spin(1));
            if (tenButton != null) tenButton.onClick.AddListener(() => Spin(10));
            if (infoButton != null) infoButton.onClick.AddListener(controller.ShowGachaInfo);
        }

        public void Refresh()
        {
            var catalog = controller.Catalog;
            if (eventTag != null) eventTag.text = $"SỰ KIỆN GIỚI HẠN · CÒN {GachaService.DaysLeft(catalog)} NGÀY";
            var prize = catalog.Find(catalog.gachaLimitedId);
            if (prizePicture != null) { prizePicture.sprite = prize?.image; prizePicture.enabled = prize?.image != null; }
            if (prizeName != null) prizeName.text = prize != null ? prize.displayName.ToUpperInvariant() : string.Empty;
            if (onePrice != null) onePrice.text = ShopText.Money(GachaService.Cost(catalog, 1));
            if (tenPrice != null) tenPrice.text = ShopText.Money(GachaService.Cost(catalog, 10));
        }

        private void Spin(int count)
        {
            var catalog = controller.Catalog;
            if (!GachaService.IsActive(catalog))
            {
                controller.ShowTab(ShopTab.Limited);   // hết hạn → báo "sắp ra mắt"
                return;
            }

            int cost = GachaService.Cost(catalog, count);
            if (PlayerProfile.Ngoc < cost)
            {
                controller.ShowNoGems(cost);
                return;
            }

            int quytBefore = PlayerProfile.Quyt;
            GachaService.Spin(catalog, count, (results, code) =>
            {
                if (results == null)
                {
                    // Máy chủ báo thiếu Ngọc (state máy lệch) / hết hạn: màn tự báo như trước; lỗi khác CommandRunner đã báo.
                    controller.RefreshAll();
                    if (code == "insufficient") controller.ShowNoGems(cost);
                    else if (code == "notActive") controller.ShowTab(ShopTab.Limited);   // hết hạn → báo "sắp ra mắt"
                    return;
                }

                // Ngọc đã trừ ở máy chủ, Quýt chỉ hiện số mới khi lật kết quả.
                controller.ShowBalances(quytBefore, PlayerProfile.Ngoc);
                controller.SetBusy(true);
                bool gold = results.Exists(r => r.IsLimited);
                if (tree == null) { Reveal(results); return; }
                tree.Shake(count, gold, () => Reveal(results));
            });
        }

        private void Reveal(System.Collections.Generic.List<GachaResult> results)
        {
            controller.SetBusy(false);
            controller.ShowGachaResults(results, () => { if (tree != null) tree.Regrow(); });
        }
    }
}
