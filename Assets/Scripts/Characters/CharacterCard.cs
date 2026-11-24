using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Coinpybara.Shop;

namespace Coinpybara.Characters
{
    /// <summary>
    /// Một thẻ trong lưới màn Nhân vật (HANDOFF mục 3.2): nền theo độ hiếm, ảnh, nhãn độ hiếm, MỚI, ✓ ĐANG DÙNG,
    /// dải tên + ổ khoá. Không hiện giá (user chốt). Thẻ đang chọn: nền viền cam + vòng trắng, nhô lên 4px.
    /// </summary>
    public class CharacterCard : MonoBehaviour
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

        public void Init(Action<CharacterCard> picked)
        {
            if (button != null) button.onClick.AddListener(() => picked(this));
        }

        public void Bind(ShopItem item, ShopItemState state, bool selected)
        {
            Item = item;
            int r = Mathf.Clamp((int)item.rarity, 0, 3);
            bool owned = state == ShopItemState.Equipped || state == ShopItemState.Owned;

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

            if (picture != null) picture.sprite = item.image;
            if (rarityTag != null) rarityTag.sprite = rarityTagByRarity[r];
            if (rarityText != null) rarityText.text = ShopText.Rarity(item.rarity);
            // MỚI = vừa nhận mà chưa bấm xem (HANDOFF Kho đồ mục 7). isNew của danh mục chỉ còn dùng ở Cửa hàng.
            if (newTag != null) newTag.SetActive(owned && Coinpybara.Tutorial.PlayerProfile.IsUnseen(item.id));
            if (equippedTag != null) equippedTag.SetActive(state == ShopItemState.Equipped);
            if (nameText != null) nameText.text = item.displayName;
            if (lockIcon != null) lockIcon.SetActive(state == ShopItemState.Locked);
        }
    }
}
