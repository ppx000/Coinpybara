using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Coinpybara.Shop
{
    /// <summary>
    /// Màn "KẾT QUẢ" sau khi rung (Figma Shop_GioiHan_KetQua): lưới 2×5 ô cho rung 10 lần, 1 ô giữa lưới cho rung
    /// 1 lần. Phần thưởng đã vào kho / ví từ lúc quay; OK chỉ đóng màn.
    /// </summary>
    public class GachaResultPopup : MonoBehaviour
    {
        public GameObject root;
        [Tooltip("10 o, trai sang phai, tren xuong")]
        public GachaResultCard[] cards = new GachaResultCard[10];
        [Tooltip("Vi tri o dau khi chi co 1 ket qua (giua luoi)")]
        public Vector2 singlePosition;
        public Button okButton;
        public Sprite quytIcon;

        private Action onClose;
        private Vector2 firstHome;
        private bool homeSaved;

        private void Awake()
        {
            if (okButton != null) okButton.onClick.AddListener(Close);
        }

        public void Show(ShopCatalog catalog, List<GachaResult> results, Action closed)
        {
            onClose = closed;
            var first = cards.Length > 0 && cards[0] != null ? (RectTransform)cards[0].transform : null;
            if (first != null && !homeSaved) { firstHome = first.anchoredPosition; homeSaved = true; }
            if (first != null) first.anchoredPosition = results.Count == 1 ? singlePosition : firstHome;

            for (int i = 0; i < cards.Length; i++)
            {
                if (cards[i] == null) continue;
                bool on = i < results.Count;
                cards[i].gameObject.SetActive(on);
                if (on) cards[i].Bind(catalog, results[i], quytIcon);
            }
            if (results.Count > cards.Length)
                Debug.LogError($"[Shop] {results.Count} kết quả nhưng màn Kết quả chỉ có {cards.Length} ô.");
            if (root != null) root.SetActive(true);
            Coinpybara.Audio.AudioService.Play(RevealSound(results));
        }

        /// <summary>
        /// Âm lúc lộ kết quả (user chọn 30/11/2026), theo món quý nhất: có nhân vật giới hạn → gacha_legend; có nhân vật thường →
        /// gacha_rare; chỉ ra Quýt → quyt_gain.
        /// </summary>
        private static string RevealSound(List<GachaResult> results)
        {
            bool character = false;
            foreach (var r in results)
            {
                if (r.IsLimited) return "gacha_legend";
                if (r.kind != GachaKind.Quyt) character = true;
            }
            return character ? "gacha_rare" : "quyt_gain";
        }

        private void Close()
        {
            var cb = onClose;
            onClose = null;
            if (root != null) root.SetActive(false);
            cb?.Invoke();
        }
    }
}
