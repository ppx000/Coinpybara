using System;
using TMPro;
using UnityEngine;
using Coinpybara.Account;

namespace Coinpybara.Settings
{
    /// <summary>
    /// Thẻ "Liên kết tài khoản" trong tab Tài khoản (HANDOFF Đăng nhập mục 8.3): Google, Facebook, Apple (chỉ iOS), Email.
    /// Không có gỡ liên kết. Khách thì dòng phụ đậm cam.
    /// </summary>
    public class LinkCard : MonoBehaviour
    {
        public TextMeshProUGUI sub;
        public LinkTile[] tiles = new LinkTile[4];
        public Color memberColor = new Color32(0x5A, 0x73, 0x91, 0xFF);
        public Color guestColor = new Color32(0xA3, 0x4E, 0x00, 0xFF);

        /// <summary>Bấm một ô chưa liên kết.</summary>
        public event Action<AuthProvider> TilePressed;

        private void Awake()
        {
            foreach (var t in tiles)
            {
                var tile = t;
                tile.button.onClick.AddListener(() => TilePressed?.Invoke(tile.provider));
            }
        }

        public void Refresh()
        {
            var acc = GameServices.Account;
            bool guest = acc.IsGuest;
            sub.text = guest ? "Tài khoản khách chỉ lưu trên máy này. Liên kết để không mất dữ liệu."
                             : "Liên kết thêm để vào game bằng cách nào cũng được.";
            sub.color = guest ? guestColor : memberColor;
            sub.fontStyle = guest ? FontStyles.Bold : FontStyles.Normal;
            foreach (var t in tiles)
            {
                t.gameObject.SetActive(t.provider != AuthProvider.Apple || LocalAccountService.AppleAvailable);
                string label = null;
                foreach (var l in acc.Links) if (l.provider == t.provider) label = l.label;
                t.Show(label != null, label);
            }
        }
    }
}
