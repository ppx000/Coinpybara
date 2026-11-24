using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Coinpybara.Shop
{
    /// <summary>Popup "Không đủ Ngọc" (Figma Shop_ThieuNgoc): "Cần thêm X · đang có Y", ĐÓNG / NẠP NGỌC.</summary>
    public class ShopNoGemsPopup : MonoBehaviour
    {
        public GameObject root;
        public TextMeshProUGUI needText;
        public TextMeshProUGUI haveText;
        public Button closeButton;
        public Button topUpButton;

        private Action onTopUp;

        private void Awake()
        {
            if (closeButton != null) closeButton.onClick.AddListener(Hide);
            if (topUpButton != null) topUpButton.onClick.AddListener(() =>
            {
                var cb = onTopUp;
                Hide();
                cb?.Invoke();
            });
        }

        public void Show(int need, int have, Action topUp)
        {
            onTopUp = topUp;
            if (needText != null) needText.text = ShopText.Money(Mathf.Max(0, need));
            if (haveText != null) haveText.text = ShopText.Money(have);
            if (root != null) root.SetActive(true);
        }

        public void Hide()
        {
            onTopUp = null;
            if (root != null) root.SetActive(false);
        }
    }
}
