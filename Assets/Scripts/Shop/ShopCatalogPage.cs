using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace Coinpybara.Shop
{
    /// <summary>
    /// Trang một loại hàng: các ô vật phẩm + panel xem trước (tab Nhân vật, Xúc xắc, Lưng thẻ).
    /// Bấm ô → ô đó có viền chọn, panel hiện chi tiết. Nút ở panel → ShopController mua / trang bị.
    /// Ô lấy món theo thứ tự trong danh mục; thừa ô thì ẩn.
    /// </summary>
    public class ShopCatalogPage : MonoBehaviour
    {
        public ShopCategory category;
        public ShopItemSlot[] slots = new ShopItemSlot[0];
        public ShopPreview preview;

        [Header("Dau luoi: Bo suu tap (de trong neu khong co)")]
        [Tooltip("Phan xanh trong thanh tien do — keo anchorMax.x theo ti le da co")]
        public RectTransform progressFill;
        public TextMeshProUGUI progressText;

        private ShopController controller;
        private readonly List<ShopItem> items = new List<ShopItem>();
        private string selectedId;

        public void Init(ShopController owner)
        {
            controller = owner;
            foreach (var s in slots) if (s != null) s.Clicked += OnSlotClicked;
            if (preview != null) preview.ActionClicked += (item, state) => controller.RequestAction(item, state);
        }

        public void Refresh()
        {
            var catalog = controller.Catalog;
            items.Clear();
            items.AddRange(catalog.InCategory(category));
            // Món ẩn trên máy chủ (cài sẵn, chưa bán) hoặc cấu hình chưa có món → không hiện (ShopConfig.Listed đã cảnh báo).
            items.RemoveAll(i => !ShopConfig.Listed(i));
            // Lưng mặc định (Bộ lưng Capycoin) không bán, không hiện trong lưới Cửa hàng (user chốt 11/11, nhắc lại 24/11);
            // trang Lưng thẻ chỉ có 2 ô. Xem / trang bị lưng mặc định ở màn Kho đồ.
            if (category == ShopCategory.CardBack) items.RemoveAll(i => i.ownedByDefault);
            if (items.Count > slots.Length)
                Debug.LogError($"[Shop] Danh mục có {items.Count} món {category} nhưng trang chỉ có {slots.Length} ô — chạy lại Coinpybara ▸ Dựng màn Cửa hàng.");

            if (catalog.Find(selectedId) == null || !items.Exists(i => i.id == selectedId)) selectedId = DefaultSelection(catalog);

            int owned = 0;
            ShopItem selected = null;
            for (int i = 0; i < slots.Length; i++)
            {
                var item = i < items.Count ? items[i] : null;
                if (slots[i] == null) continue;
                var state = item != null ? ShopService.State(catalog, item) : ShopItemState.Locked;
                bool isSel = item != null && item.id == selectedId;
                slots[i].Bind(item, state, isSel);
                if (item != null && ShopService.Owns(item)) owned++;
                if (isSel) selected = item;
            }

            if (progressText != null) progressText.text = $"{owned}/{items.Count}";
            if (progressFill != null)
            {
                progressFill.gameObject.SetActive(owned > 0);
                progressFill.anchorMax = new Vector2(items.Count > 0 ? (float)owned / items.Count : 0f, progressFill.anchorMax.y);
            }

            if (preview != null) preview.Show(selected, selected != null ? ShopService.State(catalog, selected) : ShopItemState.Locked);
        }

        /// <summary>Mở trang lần đầu: chọn sẵn món đầu tiên mua được; không có thì món đang dùng; không nữa thì món đầu.</summary>
        private string DefaultSelection(ShopCatalog catalog)
        {
            foreach (var it in items) if (ShopService.State(catalog, it) == ShopItemState.Buy) return it.id;
            string eq = ShopService.EquippedId(catalog, category);
            if (!string.IsNullOrEmpty(eq) && items.Exists(i => i.id == eq)) return eq;
            return items.Count > 0 ? items[0].id : null;
        }

        private void OnSlotClicked(ShopItemSlot slot)
        {
            if (slot.Item == null) return;
            selectedId = slot.Item.id;
            Refresh();
        }
    }
}
