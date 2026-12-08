using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Coinpybara.Mail
{
    /// <summary>
    /// Một thư trong cột trái Hộp thư (HANDOFF Đăng nhập mục 9.2): cao 112, ô ảnh túi Ngọc, tiêu đề (dài thì "…"),
    /// "Capy Cá · dd/MM", nhãn quà, chấm đỏ chưa đọc. Thư đang chọn viền cam có độ dày.
    /// </summary>
    public class MailRow : MonoBehaviour
    {
        public Button button;
        public Image normalBackground;
        public Image selectedBackground;
        public CanvasGroup iconGroup;
        public Image packIcon;
        public Sprite packNormal;
        public Sprite packGray;
        public TextMeshProUGUI subject;
        public TextMeshProUGUI meta;
        public TextMeshProUGUI tag;
        public GameObject unreadDot;
        public Color giftColor = new Color32(0xC2, 0x5E, 0x00, 0xFF);
        public Color doneColor = new Color32(0x5A, 0x73, 0x91, 0xFF);

        public MailItem Item { get; private set; }

        public void Bind(MailItem item, Action<MailRow> picked)
        {
            Item = item;
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(() => picked(this));
            Refresh(false);
        }

        public void Refresh(bool selected)
        {
            var m = Item;
            normalBackground.enabled = !selected;
            selectedBackground.enabled = selected;
            bool claimed = m.HasGift && m.claimed;
            packIcon.sprite = claimed ? packGray : packNormal;
            iconGroup.alpha = claimed ? 0.6f : 1f;
            subject.text = m.subject;
            meta.text = m.sender + " · " + MailText.ShortDate(m.date);
            tag.gameObject.SetActive(m.HasGift && m.claimed);   // user chốt 06/12/2026: bỏ dòng "Có quà: N Ngọc", chỉ còn "Đã nhận quà"
            tag.text = "Đã nhận quà";
            tag.color = m.claimed ? doneColor : giftColor;
            unreadDot.SetActive(!m.read);
        }
    }

    public static class MailText
    {
        private static bool TryParse(string iso, out DateTime d)
            => DateTime.TryParseExact(iso, "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture,
                                      System.Globalization.DateTimeStyles.None, out d);

        /// <summary>dd/MM.</summary>
        public static string ShortDate(string iso) => TryParse(iso, out var d) ? d.ToString("dd/MM") : iso;

        /// <summary>dd/MM/yyyy.</summary>
        public static string LongDate(string iso) => TryParse(iso, out var d) ? d.ToString("dd/MM/yyyy") : iso;
    }
}
