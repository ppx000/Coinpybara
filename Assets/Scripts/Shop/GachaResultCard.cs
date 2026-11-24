using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Coinpybara.Shop
{
    /// <summary>
    /// Một ô kết quả 224×300: nhãn trên (GIỚI HẠN · MỚI / MỚI / TRÙNG / QUÝT / NHIỀU), ảnh, tên, dòng phụ.
    /// Bốn kiểu nền: Quýt (kem), Trùng (xám xanh), Mới (xanh), Giới hạn (vàng, viền sáng, quầng).
    /// </summary>
    public class GachaResultCard : MonoBehaviour
    {
        public enum Style { Quyt, Duplicate, New, Limited }

        [Tooltip("Theo thu tu Style: Quyt, Trung, Moi, Gioi han")]
        public GameObject[] backgrounds = new GameObject[4];
        public TextMeshProUGUI tagText;
        public Image picture;
        public LayoutElement pictureSize;
        public TextMeshProUGUI nameText;
        public TextMeshProUGUI subText;

        [Tooltip("Co anh nhan vat (Figma 160)")]
        public float characterSize = 160f;

        public void Bind(ShopCatalog catalog, GachaResult r, Sprite quytIcon)
        {
            var item = catalog.Find(r.itemId);
            string itemName = item != null ? item.displayName : r.itemId;
            Style style;
            string tag, sub;
            Sprite sprite;
            float size = characterSize;
            switch (r.kind)
            {
                case GachaKind.LimitedNew:
                    style = Style.Limited; tag = "GIỚI HẠN · MỚI"; sub = string.Empty; sprite = item?.image;
                    break;
                case GachaKind.LimitedConverted:
                    style = Style.Limited; tag = "TRÙNG"; sub = $"+{ShopText.Money(r.quyt)} Quýt"; sprite = item?.image;
                    break;
                case GachaKind.CharacterNew:
                    style = Style.New; tag = "MỚI"; sub = "Nhân vật mới"; sprite = item?.image;
                    break;
                case GachaKind.CharacterConverted:
                    style = Style.Duplicate; tag = "TRÙNG"; sub = $"+{ShopText.Money(r.quyt)} Quýt"; sprite = item?.image;
                    break;
                default:
                    var tier = r.tier >= 0 && catalog.gachaQuyt != null && r.tier < catalog.gachaQuyt.Length ? catalog.gachaQuyt[r.tier] : null;
                    style = Style.Quyt; tag = tier != null ? tier.label : "QUÝT"; sub = "Quýt"; sprite = quytIcon;
                    itemName = $"+{ShopText.Money(r.quyt)}";
                    size = tier != null ? tier.iconSize : 92f;
                    break;
            }

            for (int i = 0; i < backgrounds.Length; i++) if (backgrounds[i] != null) backgrounds[i].SetActive(i == (int)style);
            if (tagText != null) tagText.text = tag;
            if (picture != null) { picture.sprite = sprite; picture.enabled = sprite != null; }
            if (pictureSize != null) pictureSize.preferredWidth = pictureSize.preferredHeight = pictureSize.minWidth = pictureSize.minHeight = size;
            if (nameText != null) nameText.text = itemName;
            if (subText != null)
            {
                subText.text = sub;
                subText.gameObject.SetActive(!string.IsNullOrEmpty(sub));
            }
        }
    }
}
