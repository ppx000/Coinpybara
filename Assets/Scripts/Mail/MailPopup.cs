using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Coinpybara.Account;
using Coinpybara.Login;
using Coinpybara.Settings;
using Coinpybara.Tutorial;
using Coinpybara.UI;

namespace Coinpybara.Mail
{
    /// <summary>
    /// Pop-up HỘP THƯ 1500×800 ở màn hình chính (HANDOFF Đăng nhập mục 9.2 + Docs/mail-gift-mockup.dc.html):
    /// cột trái danh sách thư, cột phải nội dung + ô quà đính kèm dính đáy. Mở thư thì MarkRead; NHẬN QUÀ thì cộng
    /// Ngọc, Ngọc bay từ ô quà về ô Ngọc ở đầu pop-up, báo nhanh "+300 Ngọc". Thư có quà không hết hạn, chưa có xoá thư.
    /// Dựng bằng MailPopupBuilder (gọi từ Coinpybara ▸ Dựng màn hình chính).
    /// </summary>
    public class MailPopup : MonoBehaviour
    {
        public GameObject root;
        public Button closeButton;
        public TextMeshProUGUI ngocText;

        [Header("Danh sach")]
        public RectTransform list;
        public MailRow rowTemplate;
        public GameObject emptyText;

        [Header("Noi dung")]
        public GameObject detail;
        public TextMeshProUGUI dateText;
        public TextMeshProUGUI subjectText;
        public TextMeshProUGUI bodyText;
        public GameObject giftBox;
        public Image giftTile;
        public Sprite giftTilePending;
        public Sprite giftTileClaimed;
        public TextMeshProUGUI giftAmount;
        public GameObject claimedMark;
        public RectTransform giftIcon;
        public ActionButton claimButton;

        public GemFlyView gems;
        public SettingsToast toast;

        public event Action Closed;

        private readonly List<MailRow> rows = new List<MailRow>();
        private MailRow selected;

        public bool IsOpen => root.activeSelf;

        private void Awake()
        {
            closeButton.onClick.AddListener(Close);
            claimButton.button.onClick.AddListener(Claim);
            rowTemplate.gameObject.SetActive(false);
        }

        /// <summary>Mở, chọn sẵn thư <paramref name="mailId"/> (null = thư đầu).</summary>
        public void Open(string mailId = null)
        {
            root.SetActive(true);
            BuildRows();
            MailRow pick = rows.Count > 0 ? rows[0] : null;
            foreach (var r in rows) if (r.Item.id == mailId) pick = r;
            Select(pick);
            ngocText.text = Coinpybara.Shop.ShopText.Money(PlayerProfile.Ngoc);
        }

        public void Close()
        {
            if (!root.activeSelf) return;
            if (gems != null) gems.StopAll();
            if (toast != null) toast.Hide();
            root.SetActive(false);
            Closed?.Invoke();
        }

        private void BuildRows()
        {
            foreach (var r in rows) if (r != null) Destroy(r.gameObject);
            rows.Clear();
            foreach (var m in GameServices.Mail.Mails)
            {
                var row = Instantiate(rowTemplate, list);
                row.gameObject.SetActive(true);
                row.Bind(m, Select);
                rows.Add(row);
            }
            emptyText.SetActive(rows.Count == 0);
        }

        private void Select(MailRow row)
        {
            selected = row;
            detail.SetActive(row != null);
            if (row == null) return;
            GameServices.Mail.MarkRead(row.Item.id);
            foreach (var r in rows) r.Refresh(r == row);
            ShowDetail(row.Item);
        }

        private void ShowDetail(MailItem m)
        {
            dateText.text = MailText.LongDate(m.date) + (m.HasGift ? " · Quà không hết hạn" : string.Empty);
            subjectText.text = m.subject;
            var sb = new System.Text.StringBuilder();
            sb.Append("Chào <color=#1E3A5F><b>").Append(GameServices.Account.DisplayName).Append("</b></color>,");
            if (m.paragraphs != null) foreach (var p in m.paragraphs) sb.Append("\n").Append(p);
            sb.Append("\n<color=#1E3A5F><b>").Append(m.sender).Append("</b></color>");
            bodyText.text = sb.ToString();

            giftBox.SetActive(m.HasGift);
            if (!m.HasGift) return;
            giftAmount.text = m.ngoc + " Ngọc";
            giftTile.sprite = m.claimed ? giftTileClaimed : giftTilePending;
            claimedMark.SetActive(m.claimed);
            claimButton.label.text = m.claimed ? "ĐÃ NHẬN" : "NHẬN QUÀ";
            claimButton.SetDim(m.claimed);
            claimButton.button.interactable = !m.claimed;
        }

        private void Claim()
        {
            if (selected == null) return;
            var m = selected.Item;
            if (!m.HasGift || m.claimed) return;
            int before = PlayerProfile.Ngoc;
            int amount = m.ngoc;
            GameServices.Mail.Claim(m.id, ok =>
            {
                if (!ok || this == null) return;
                selected.Refresh(true);
                ShowDetail(m);
                toast.Show("+" + amount + " Ngọc");
                // Ngọc đã cộng — hiệu ứng chỉ để nhìn: số trên ô Ngọc tăng dần theo từng viên tới đích.
                int shown = before;
                if (gems == null) { ngocText.text = Coinpybara.Shop.ShopText.Money(PlayerProfile.Ngoc); return; }
                gems.Fly(giftIcon.position, amount, 0f, (part, last) =>
                {
                    shown += part;
                    ngocText.text = Coinpybara.Shop.ShopText.Money(last ? PlayerProfile.Ngoc : shown);
                });
            });
        }
    }
}
