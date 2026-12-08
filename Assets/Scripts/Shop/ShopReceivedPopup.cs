using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Coinpybara.Shop
{
    /// <summary>
    /// Màn "NHẬN ĐƯỢC!" sau khi mua: tia sáng xoay chậm sau vật phẩm, quầng sáng, pháo giấy, nhãn
    /// "ĐỘ HIẾM · LOẠI", tên. TRANG BỊ NGAY → đặt thành Đang dùng; ĐỂ SAU → giữ Đã có. Cả hai quay về tab trước.
    /// </summary>
    public class ShopReceivedPopup : MonoBehaviour
    {
        public GameObject root;
        public RectTransform rays;
        [Tooltip("Do/giay, am = quay theo chieu kim dong ho")]
        public float raysSpeed = -12f;
        public Image picture;
        [Tooltip("Lung the: nhom hai la (thuong + Huyen Bi), thay cho picture")]
        public GameObject backPair;
        public Image backCommon, backMystery;
        public Image tagImage;
        public Sprite[] tagByRarity = new Sprite[4];
        public TextMeshProUGUI tagText;
        public TextMeshProUGUI nameText;
        public Button laterButton;
        public Button equipButton;

        private Action onEquip, onLater;

        private void Awake()
        {
            if (laterButton != null) laterButton.onClick.AddListener(() => Close(onLater));
            if (equipButton != null) equipButton.onClick.AddListener(() => Close(onEquip));
        }

        private void Update()
        {
            if (rays != null && root != null && root.activeInHierarchy)
                rays.Rotate(0f, 0f, raysSpeed * Time.unscaledDeltaTime);
        }

        public void Show(ShopItem item, Action equip, Action later)
        {
            onEquip = equip;
            onLater = later;
            int r = (int)item.rarity;
            if (tagImage != null && r < tagByRarity.Length && tagByRarity[r] != null) tagImage.sprite = tagByRarity[r];
            if (tagText != null) tagText.text = ShopText.Rarity(item.rarity);   // user chốt 06/12/2026: chỉ còn độ hiếm
            // user chốt 06/12/2026: món Lưng thẻ hiện đủ hai lá (thường + Huyền Bí).
            bool backs = item.category == ShopCategory.CardBack;
            if (picture != null) { picture.sprite = item.image; picture.enabled = !backs && item.image != null; }
            if (backPair != null) backPair.SetActive(backs);
            if (backs)
            {
                if (backCommon != null) backCommon.sprite = item.image;
                if (backMystery != null) { backMystery.sprite = item.imageAlt; backMystery.enabled = item.imageAlt != null; }
            }
            if (nameText != null) nameText.text = item.displayName;
            if (root != null) root.SetActive(true);
            Coinpybara.Audio.AudioService.Play("shop_buy");   // "ka-ching" mua thành công (user chọn 30/11/2026)
        }

        private void Close(Action then)
        {
            onEquip = onLater = null;
            if (root != null) root.SetActive(false);
            then?.Invoke();
        }
    }
}
