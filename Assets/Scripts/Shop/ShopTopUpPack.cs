using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Coinpybara.Shop
{
    /// <summary>Một ô gói Nạp Ngọc 594×392: ảnh gói, nhãn (LẦN ĐẦU ×2 / PHỔ BIẾN / LỢI NHẤT), số Ngọc, nút giá.</summary>
    public class ShopTopUpPack : MonoBehaviour
    {
        public Image picture;
        public GameObject tagRoot;
        public Image tagBackground;
        [Tooltip("Theo TopUpTag: None (bo qua), Hong, Vang, Xanh la")]
        public Sprite[] tagSprites = new Sprite[4];
        public TextMeshProUGUI tagText;
        public TextMeshProUGUI ngocText;
        public TextMeshProUGUI priceText;
        public Button buyButton;

        public TopUpPack Pack { get; private set; }

        public event Action<TopUpPack> Clicked;

        private void Awake()
        {
            if (buyButton != null) buyButton.onClick.AddListener(() => { if (Pack != null) Clicked?.Invoke(Pack); });
        }

        public void Bind(TopUpPack pack)
        {
            Pack = pack;
            gameObject.SetActive(pack != null);
            if (pack == null) return;

            if (picture != null) { picture.sprite = pack.image; picture.enabled = pack.image != null; }
            if (ngocText != null) ngocText.text = ShopText.Money(pack.ngoc);
            if (priceText != null) priceText.text = pack.priceLabel;

            // Nhãn ưu đãi lần đầu ẩn sau khi đã mua gói đó.
            bool show = pack.tagStyle != TopUpTag.None && !string.IsNullOrEmpty(pack.tag)
                        && (!pack.firstTimeDouble || TopUpService.FirstBonusAvailable(pack));
            if (tagRoot != null) tagRoot.SetActive(show);
            if (!show) return;
            int s = (int)pack.tagStyle;
            if (tagBackground != null && s < tagSprites.Length && tagSprites[s] != null) tagBackground.sprite = tagSprites[s];
            if (tagText != null) tagText.text = pack.tag;
        }
    }
}
