using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Coinpybara.Shop
{
    /// <summary>Một dòng bảng Lịch sử quay: #N · ảnh + tên / số Quýt · loại kết quả · giờ.</summary>
    public class GachaHistoryRow : MonoBehaviour
    {
        public Image background;
        public TextMeshProUGUI numberText;
        public Image picture;
        public TextMeshProUGUI receivedText;
        public TextMeshProUGUI resultText;
        public TextMeshProUGUI timeText;
        public Sprite quytIcon;

        public void Bind(ShopCatalog catalog, GachaResult r, Color rowColor)
        {
            if (background != null) background.color = rowColor;
            if (numberText != null) numberText.text = "#" + r.number;

            var item = catalog.Find(r.itemId);
            string received, result;
            Sprite sprite;
            switch (r.kind)
            {
                case GachaKind.LimitedNew:
                    received = item != null ? item.displayName : r.itemId; sprite = item?.image; result = "Nhân vật giới hạn";
                    break;
                case GachaKind.CharacterNew:
                    received = item != null ? item.displayName : r.itemId; sprite = item?.image; result = "Nhân vật";
                    break;
                case GachaKind.LimitedConverted:
                case GachaKind.CharacterConverted:
                    received = item != null ? item.displayName : r.itemId; sprite = item?.image;
                    result = $"Quy đổi {ShopText.Money(r.quyt)} Quýt";
                    break;
                default:
                    received = "+" + ShopText.Money(r.quyt); sprite = quytIcon; result = "Quýt";
                    break;
            }

            if (picture != null) { picture.sprite = sprite; picture.enabled = sprite != null; }
            if (receivedText != null) receivedText.text = received;
            if (resultText != null) resultText.text = result;
            if (timeText != null) timeText.text = r.time.ToString("HH:mm", CultureInfo.InvariantCulture);
        }
    }
}
