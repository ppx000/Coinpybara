using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Coinpybara.Shop
{
    /// <summary>
    /// Panel xem trước bên phải (Figma "Xem trước"): nhãn độ hiếm + loại, sân khấu có ảnh lớn, tên, mô tả,
    /// nút dưới đáy. Nút đổi theo trạng thái món (user chốt 11/11/2026):
    /// Mua được → cam "MUA (giá)" · Thiếu Quýt → xám "MUA (giá)", không bấm được · Đã có → xanh lá "TRANG BỊ" ·
    /// Đang dùng → xám "ĐANG DÙNG" · Khoá → navy ổ khoá + điều kiện.
    /// </summary>
    public class ShopPreview : MonoBehaviour
    {
        [Header("Nhan do hiem + loai")]
        public Image rarityTag;
        [Tooltip("Thuong, Hiem, Su thi, Huyen thoai")]
        public Sprite[] rarityTagByRarity = new Sprite[4];
        public TextMeshProUGUI rarityText;
        public TextMeshProUGUI categoryText;

        [Header("San khau")]
        public Image stage;
        public Sprite[] stageByRarity = new Sprite[4];
        public Image picture;
        [Tooltip("Lung the: mat Huyen Bi")]
        public Image pictureAlt;

        [Header("Noi dung")]
        public TextMeshProUGUI nameText;
        public TextMeshProUGUI descriptionText;

        [Header("Nut")]
        public Button actionButton;
        public Image actionBackground;
        public Sprite buySprite, equipSprite, disabledSprite, lockedSprite;
        public TextMeshProUGUI actionLabel;
        [Tooltip("Icon Quyt + gia, canh chu MUA")]
        public GameObject priceGroup;
        public TextMeshProUGUI priceText;
        [Tooltip("O khoa nho truoc dieu kien")]
        public GameObject lockIcon;

        [Header("Tung thu (xuc xac)")]
        public Button tryButton;
        public float tryDuration = 0.8f;
        public float tryHeight = 70f;
        public int trySpins = 2;

        public ShopItem Item { get; private set; }
        public ShopItemState State { get; private set; }

        /// <summary>Bấm nút đáy khi bấm được (Mua hoặc Trang bị).</summary>
        public event Action<ShopItem, ShopItemState> ActionClicked;

        private Coroutine tryRoutine;
        private Vector2 pictureHome;
        private bool homeSaved;

        private void Awake()
        {
            if (actionButton != null) actionButton.onClick.AddListener(() => { if (Item != null) ActionClicked?.Invoke(Item, State); });
            if (tryButton != null) tryButton.onClick.AddListener(TryThrow);
        }

        public void Show(ShopItem item, ShopItemState state)
        {
            Item = item;
            State = state;
            gameObject.SetActive(item != null);
            if (item == null) return;

            int r = (int)item.rarity;
            if (rarityTag != null && r < rarityTagByRarity.Length && rarityTagByRarity[r] != null) rarityTag.sprite = rarityTagByRarity[r];
            if (stage != null && r < stageByRarity.Length && stageByRarity[r] != null) stage.sprite = stageByRarity[r];
            if (rarityText != null) rarityText.text = ShopText.Rarity(item.rarity);
            if (categoryText != null) categoryText.text = ShopText.Category(item.category);

            StopTry();
            SetPicture(picture, item.image);
            SetPicture(pictureAlt, item.imageAlt);
            if (nameText != null) nameText.text = item.displayName;
            if (descriptionText != null) descriptionText.text = item.description;

            bool showPrice = state == ShopItemState.Buy || state == ShopItemState.Short;
            if (priceGroup != null) priceGroup.SetActive(showPrice);
            if (priceText != null) priceText.text = ShopText.Money(item.Price);
            if (lockIcon != null) lockIcon.SetActive(state == ShopItemState.Locked);

            string label;
            Sprite bg;
            switch (state)
            {
                case ShopItemState.Buy:      label = "MUA";       bg = buySprite;      break;
                case ShopItemState.Short:    label = "MUA";       bg = disabledSprite; break;
                case ShopItemState.Owned:    label = "TRANG BỊ";  bg = equipSprite;    break;
                case ShopItemState.Equipped: label = "ĐÃ TRANG BỊ"; bg = disabledSprite; break;
                default:                     label = item.lockLabel; bg = lockedSprite; break;
            }
            if (actionLabel != null) actionLabel.text = label;
            if (actionBackground != null && bg != null) actionBackground.sprite = bg;
            if (actionButton != null) actionButton.interactable = state == ShopItemState.Buy || state == ShopItemState.Owned;

            if (tryButton != null) tryButton.gameObject.SetActive(item.category == ShopCategory.Dice);
        }

        private static void SetPicture(Image img, Sprite sprite)
        {
            if (img == null) return;
            img.sprite = sprite;
            img.enabled = sprite != null;
        }

        // ---------- Tung thử: ảnh xúc xắc nảy lên, xoay vài vòng rồi rơi về chỗ ----------

        private void TryThrow()
        {
            if (picture == null) return;
            StopTry();
            tryRoutine = StartCoroutine(TryRoutine());
        }

        private void StopTry()
        {
            if (tryRoutine != null) StopCoroutine(tryRoutine);
            tryRoutine = null;
            if (picture == null) return;
            var rt = picture.rectTransform;
            if (!homeSaved) { pictureHome = rt.anchoredPosition; homeSaved = true; }
            rt.anchoredPosition = pictureHome;
            rt.localRotation = Quaternion.identity;
            rt.localScale = Vector3.one;
        }

        private IEnumerator TryRoutine()
        {
            var rt = picture.rectTransform;
            for (float t = 0f; t < tryDuration; t += Time.unscaledDeltaTime)
            {
                float k = t / tryDuration;
                float hop = 4f * k * (1f - k);                       // parabol 0 → 1 → 0
                rt.anchoredPosition = pictureHome + Vector2.up * (tryHeight * hop);
                rt.localRotation = Quaternion.Euler(0f, 0f, -360f * trySpins * (1f - (1f - k) * (1f - k)));
                float squash = k > 0.9f ? 1f - (k - 0.9f) * 1.5f : 1f;  // chạm đất hơi bẹp
                rt.localScale = new Vector3(2f - squash, squash, 1f);
                yield return null;
            }
            StopTry();
        }
    }
}
