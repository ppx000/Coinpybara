using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Coinpybara.Shop
{
    /// <summary>
    /// Tab Nổi bật: banner nhân vật sự kiện (RUNG CÂY → tab Giới hạn), quà mỗi ngày 7 ngày, 4 ô ưu đãi
    /// (viền giá mở Xác nhận mua) và đồng hồ "Đổi mới sau N ngày".
    /// </summary>
    public class ShopFeaturedPage : MonoBehaviour
    {
        [Header("Banner")]
        public TextMeshProUGUI bannerTag;
        public TextMeshProUGUI bannerTitle;
        public TextMeshProUGUI[] bannerLines = new TextMeshProUGUI[3];
        public Image bannerPicture;
        public Button shakeButton;

        [Header("Qua moi ngay")]
        public TextMeshProUGUI dayText;
        public TextMeshProUGUI rewardText;
        public Button claimButton;
        public Image claimBackground;
        public TextMeshProUGUI claimLabel;
        public Sprite claimSprite, claimedSprite;
        [Tooltip("7 o ngay, trai sang phai")]
        public Image[] dayTiles = new Image[7];
        public Sprite tileClaimed, tileToday, tileFuture;

        [Header("Uu dai")]
        public ShopItemSlot[] offers = new ShopItemSlot[4];
        public TextMeshProUGUI offerTimer;

        private ShopController controller;

        public void Init(ShopController owner)
        {
            controller = owner;
            if (shakeButton != null) shakeButton.onClick.AddListener(() => controller.ShowTab(ShopTab.Limited));
            if (claimButton != null) claimButton.onClick.AddListener(Claim);
            foreach (var o in offers)
                if (o != null) o.Clicked += slot => { if (slot.Item != null) controller.RequestAction(slot.Item, slot.State); };
        }

        public void Refresh()
        {
            var catalog = controller.Catalog;

            // ---- Banner ----
            var hero = catalog.Find(catalog.bannerItemId);
            if (bannerTag != null)
                bannerTag.text = GachaService.IsActive(catalog)
                    ? $"{catalog.bannerTag} · CÒN {GachaService.DaysLeft(catalog)} NGÀY"
                    : catalog.bannerTag;
            if (bannerTitle != null) bannerTitle.text = hero != null ? hero.displayName : string.Empty;
            if (bannerPicture != null) { bannerPicture.sprite = hero?.image; bannerPicture.enabled = hero?.image != null; }
            for (int i = 0; i < bannerLines.Length; i++)
            {
                if (bannerLines[i] == null) continue;
                string line = catalog.bannerLines != null && i < catalog.bannerLines.Length ? catalog.bannerLines[i] : null;
                // Dòng trống thì ẩn cả hàng (dấu tích + chữ).
                bannerLines[i].transform.parent.gameObject.SetActive(!string.IsNullOrEmpty(line));
                bannerLines[i].text = line;
            }

            // ---- Quà mỗi ngày ----
            var daily = ShopService.Daily();
            if (dayText != null) dayText.text = $"Ngày {daily.dayIndex + 1}/7";
            if (rewardText != null) rewardText.text = $"+{ShopText.Money(ShopService.DailyAmount(catalog, daily.dayIndex))}";
            if (claimButton != null) claimButton.interactable = daily.canClaim;
            if (claimBackground != null) claimBackground.sprite = daily.canClaim ? claimSprite : claimedSprite;
            if (claimLabel != null) claimLabel.text = daily.canClaim ? "NHẬN" : "ĐÃ NHẬN";
            for (int i = 0; i < dayTiles.Length; i++)
            {
                if (dayTiles[i] == null) continue;
                dayTiles[i].sprite = i < daily.dayIndex ? tileClaimed : i == daily.dayIndex ? tileToday : tileFuture;
            }

            // ---- Ưu đãi ----
            for (int i = 0; i < offers.Length; i++)
            {
                if (offers[i] == null) continue;
                string id = catalog.offerIds != null && i < catalog.offerIds.Length ? catalog.offerIds[i] : null;
                var item = catalog.Find(id);
                if (!string.IsNullOrEmpty(id) && item == null)
                    Debug.LogError($"[Shop] Ưu đãi ô {i + 1}: không có món \"{id}\" trong danh mục.");
                offers[i].Bind(item, item != null ? ShopService.State(catalog, item) : ShopItemState.Locked, false);
            }
            if (offerTimer != null) offerTimer.text = $"Đổi mới sau {ShopService.OfferDaysLeft(catalog)} ngày";
        }

        private void Claim()
        {
            int amount = ShopService.ClaimDaily(controller.Catalog);
            if (amount <= 0) return;
            Coinpybara.Audio.AudioService.Play("quyt_gain");   // nhận Quà mỗi ngày (user chọn 30/11/2026)
            controller.RefreshAll();
        }
    }
}
