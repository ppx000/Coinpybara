using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Coinpybara.Shop
{
    /// <summary>
    /// Ô hiện một vật phẩm: thẻ trong lưới (Nhân vật, Xúc xắc), ô bộ lưng thẻ, ô ưu đãi ở Nổi bật.
    /// Chân thẻ đổi theo 5 trạng thái (Figma "Shop/Thẻ vật phẩm"): ĐANG DÙNG · ĐÃ CÓ · giá cam · giá xám · khoá.
    /// Ô nào không có phần nào thì để trống trường đó.
    /// </summary>
    public class ShopItemSlot : MonoBehaviour
    {
        [Tooltip("Bam vao o: the trong luoi = chon; o uu dai = vien gia (mo Xac nhan mua)")]
        public Button button;

        [Header("Nen anh theo do hiem")]
        public Image pictureArea;
        [Tooltip("Thuong, Hiem, Su thi, Huyen thoai")]
        public Sprite[] pictureAreaByRarity = new Sprite[4];

        [Header("Anh")]
        public Image picture;
        [Tooltip("Lung the: mat Huyen Bi")]
        public Image pictureAlt;
        [Tooltip("Khoa: anh mo di (Figma opacity 45%)")]
        [Range(0f, 1f)] public float lockedPictureAlpha = 0.45f;

        [Header("O uu dai: cap la lung the thay anh don (de trong o cho khac)")]
        public GameObject backPair;
        public Image backThuong;
        public Image backHuyenBi;

        [Header("Chu")]
        public TextMeshProUGUI rarityText;
        public TextMeshProUGUI nameText;
        public TextMeshProUGUI subtitleText;

        [Header("Chan the theo trang thai")]
        public GameObject equippedPill;
        public GameObject ownedPill;
        public GameObject buyPill;
        public TextMeshProUGUI buyPriceText;
        public GameObject shortPill;
        public TextMeshProUGUI shortPriceText;
        public GameObject lockPill;
        public TextMeshProUGUI lockText;
        [Tooltip("O khoa to giua anh")]
        public GameObject lockOverlay;

        [Header("Trang tri")]
        public GameObject selection;
        public GameObject newTag;
        public GameObject discountTag;
        public TextMeshProUGUI discountText;

        public ShopItem Item { get; private set; }
        public ShopItemState State { get; private set; }

        public event Action<ShopItemSlot> Clicked;

        private void Awake()
        {
            if (button != null) button.onClick.AddListener(() => Clicked?.Invoke(this));
        }

        public void Bind(ShopItem item, ShopItemState state, bool selected)
        {
            Item = item;
            State = state;
            gameObject.SetActive(item != null);
            if (item == null) return;

            int r = (int)item.rarity;
            if (pictureArea != null && r < pictureAreaByRarity.Length && pictureAreaByRarity[r] != null)
                pictureArea.sprite = pictureAreaByRarity[r];

            float alpha = state == ShopItemState.Locked ? lockedPictureAlpha : 1f;
            bool pair = backPair != null && item.category == ShopCategory.CardBack;
            if (backPair != null) backPair.SetActive(pair);
            SetPicture(picture, pair ? null : item.image, alpha);
            SetPicture(pictureAlt, pair ? null : item.imageAlt, alpha);
            if (pair)
            {
                SetPicture(backThuong, item.image, alpha);
                SetPicture(backHuyenBi, item.imageAlt, alpha);
            }

            if (rarityText != null) rarityText.text = ShopText.Rarity(item.rarity);
            if (nameText != null) nameText.text = item.displayName;
            if (subtitleText != null) subtitleText.text = item.Subtitle;

            Show(equippedPill, state == ShopItemState.Equipped);
            Show(ownedPill, state == ShopItemState.Owned);
            Show(buyPill, state == ShopItemState.Buy);
            Show(shortPill, state == ShopItemState.Short);
            Show(lockPill, state == ShopItemState.Locked);
            Show(lockOverlay, state == ShopItemState.Locked);
            string price = ShopText.Money(item.Price);
            if (buyPriceText != null) buyPriceText.text = price;
            if (shortPriceText != null) shortPriceText.text = price;
            if (lockText != null) lockText.text = item.lockLabel;

            Show(selection, selected);
            Show(newTag, item.isNew && state != ShopItemState.Equipped && state != ShopItemState.Owned);
            bool discount = !string.IsNullOrEmpty(item.discountLabel) && (state == ShopItemState.Buy || state == ShopItemState.Short);
            Show(discountTag, discount);
            if (discount && discountText != null) discountText.text = item.discountLabel;

            // Ô ưu đãi: viền giá là nút — chỉ bấm được khi đủ tiền mua.
            if (button != null && buyPill != null && button.gameObject == buyPill) button.interactable = state == ShopItemState.Buy;
        }

        private static void SetPicture(Image img, Sprite sprite, float alpha)
        {
            if (img == null) return;
            img.sprite = sprite;
            img.enabled = sprite != null;
            var c = img.color;
            c.a = alpha;
            img.color = c;
        }

        private static void Show(GameObject go, bool on)
        {
            if (go != null && go.activeSelf != on) go.SetActive(on);
        }
    }
}
