using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Coinpybara.Tutorial;

namespace Coinpybara.Shop
{
    /// <summary>Popup "XÁC NHẬN MUA": ảnh + độ hiếm, tên, loại, bảng Giá / Đang có / Còn lại, nút HUỶ · MUA.</summary>
    public class ShopConfirmPopup : MonoBehaviour
    {
        public GameObject root;
        public Image stage;
        public Sprite[] stageByRarity = new Sprite[4];
        public Image picture;
        public TextMeshProUGUI rarityText;
        public TextMeshProUGUI nameText;
        public TextMeshProUGUI categoryText;
        public TextMeshProUGUI priceText;
        public TextMeshProUGUI haveText;
        public TextMeshProUGUI remainText;
        public TextMeshProUGUI buyPriceText;
        public Button cancelButton;
        public Button closeButton;
        public Button buyButton;

        private Action onBuy;

        private void Awake()
        {
            if (cancelButton != null) cancelButton.onClick.AddListener(Hide);
            if (closeButton != null) closeButton.onClick.AddListener(Hide);
            if (buyButton != null) buyButton.onClick.AddListener(() =>
            {
                var cb = onBuy;
                Hide();
                cb?.Invoke();
            });
        }

        public void Show(ShopItem item, Action buy)
        {
            onBuy = buy;
            int r = (int)item.rarity;
            if (stage != null && r < stageByRarity.Length && stageByRarity[r] != null) stage.sprite = stageByRarity[r];
            if (picture != null) picture.sprite = item.image;
            if (rarityText != null) rarityText.text = ShopText.Rarity(item.rarity);
            if (nameText != null) nameText.text = item.displayName;
            if (categoryText != null) categoryText.text = ShopText.Category(item.category);

            int have = PlayerProfile.Quyt;
            if (priceText != null) priceText.text = ShopText.Money(item.price);
            if (haveText != null) haveText.text = ShopText.Money(have);
            if (remainText != null) remainText.text = ShopText.Money(have - item.price);
            if (buyPriceText != null) buyPriceText.text = ShopText.Money(item.price);
            if (root != null) root.SetActive(true);
        }

        public void Hide()
        {
            onBuy = null;
            if (root != null) root.SetActive(false);
        }
    }
}
