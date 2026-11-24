using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Coinpybara.Shop;

namespace Coinpybara.Inventory
{
    /// <summary>
    /// Một thẻ trong lưới Kho đồ (HANDOFF Kho đồ mục 3.2): nền theo độ hiếm, ảnh, nhãn độ hiếm, MỚI, ✓ ĐANG DÙNG,
    /// dải tên + ổ khoá. Không hiện giá. Thẻ đang chọn: nền viền cam + vòng trắng, nhô lên 4px.
    /// Ảnh trong vùng cao 150 trên cùng: ảnh vuông (xúc xắc, ảnh bộ thẻ CardSet_*) 150×150, ảnh dạng lá 92×144.
    /// </summary>
    public class InventoryCard : MonoBehaviour
    {
        public Button button;
        [Tooltip("Phan nhô len khi chon (moi thu tru vung bam)")]
        public RectTransform body;
        public Image background;
        public Image selectedBackground;
        [Tooltip("Nen the theo do hiem: Thuong, Hiem, Su thi, Huyen thoai")]
        public Sprite[] backgroundByRarity = new Sprite[4];
        public Sprite[] selectedByRarity = new Sprite[4];

        public Image picture;
        [Tooltip("Co anh vuong (xuc xac, anh bo the)")]
        public Vector2 squareSize = new Vector2(150f, 150f);
        [Tooltip("Co anh dang la (lung the, mat the)")]
        public Vector2 cardSize = new Vector2(92f, 144f);

        public Image rarityTag;
        public Sprite[] rarityTagByRarity = new Sprite[4];
        public TextMeshProUGUI rarityText;
        public GameObject newTag;
        public GameObject equippedTag;
        public TextMeshProUGUI nameText;
        public GameObject lockIcon;

        [Tooltip("Nhô len bao nhieu khi chon")]
        public float lift = 4f;

        public ShopItem Item { get; private set; }

        public void Init(Action<InventoryCard> picked)
        {
            if (button != null) button.onClick.AddListener(() => picked(this));
        }

        public void Bind(ShopItem item, ShopItemState state, bool selected, bool isNew)
        {
            Item = item;
            int r = Mathf.Clamp((int)item.rarity, 0, 3);

            if (background != null)
            {
                background.sprite = backgroundByRarity[r];
                background.enabled = !selected;
            }
            if (selectedBackground != null)
            {
                selectedBackground.sprite = selectedByRarity[r];
                selectedBackground.enabled = selected;
            }
            if (body != null) body.anchoredPosition = new Vector2(0f, selected ? lift : 0f);

            if (picture != null)
            {
                picture.sprite = item.image;
                picture.rectTransform.sizeDelta = IsSquare(item.image) ? squareSize : cardSize;
            }
            if (rarityTag != null) rarityTag.sprite = rarityTagByRarity[r];
            if (rarityText != null) rarityText.text = ShopText.Rarity(item.rarity);
            if (newTag != null) newTag.SetActive(isNew);
            if (equippedTag != null) equippedTag.SetActive(state == ShopItemState.Equipped);
            if (nameText != null) nameText.text = item.displayName;
            if (lockIcon != null) lockIcon.SetActive(state == ShopItemState.Locked);
        }

        /// <summary>Ảnh gần vuông (xúc xắc, ảnh đại diện bộ thẻ) hay dạng lá dọc (lưng / mặt thẻ).</summary>
        public static bool IsSquare(Sprite s)
        {
            if (s == null) return true;
            var r = s.rect;
            return r.height <= 0f || r.width / r.height > 0.85f;
        }
    }
}
