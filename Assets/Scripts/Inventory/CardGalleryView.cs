using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Coinpybara.Cards;
using Coinpybara.Enums;
using Coinpybara.Shop;

namespace Coinpybara.Inventory
{
    /// <summary>
    /// Lớp phủ "Xem cả bộ thẻ" của Kho đồ (HANDOFF Kho đồ mục 4): mọi lá của một bộ mặt thẻ, lọc theo loại thẻ,
    /// chạm một lá để phóng to. Số mẫu / số lá đếm từ CardDatabase (AddCopies), ảnh lấy từ CardFaceSet.
    /// Thẻ Minigame nằm ngang như lúc phóng to trong ván: ảnh dọc xoay −90° quanh Z (cùng chiều CardZoomView).
    /// Mọi ô, tiêu đề nhóm, nút lọc nhân bản từ mẫu do InventoryBuilder dựng.
    /// </summary>
    public class CardGalleryView : MonoBehaviour
    {
        [SerializeField] private GameObject root;
        [SerializeField] private Button closeButton;
        [SerializeField] private TextMeshProUGUI titleText;
        [SerializeField] private TextMeshProUGUI countText;

        [Header("Nut loc")]
        [SerializeField] private RectTransform chipRow;
        [SerializeField] private Button chipTemplate;
        [SerializeField] private Sprite chipOnSprite;
        [SerializeField] private Sprite chipOffSprite;
        [SerializeField] private Material chipOnMaterial;
        [SerializeField] private Material chipOffMaterial;
        [SerializeField] private Color chipOnColor = Color.white;
        [SerializeField] private Color chipOffColor = new Color32(0x1E, 0x3A, 0x5F, 0xFF);

        [Header("Vung cuon")]
        [SerializeField] private ScrollRect scroll;
        [SerializeField] private RectTransform content;
        [Tooltip("Tieu de nhom: con 'Ten' + 'So'")]
        [SerializeField] private RectTransform headerTemplate;
        [SerializeField] private GridLayoutGroup gridTemplate;
        [Tooltip("O mot la: Button, con 'Anh' (Image) + 'SoBan/Chu' (TMP)")]
        [SerializeField] private Button cellTemplate;
        [SerializeField] private int portraitColumns = 8;
        [SerializeField] private int landscapeColumns = 4;
        [Tooltip("Cao o the Minigame nam ngang")]
        [SerializeField] private float landscapeHeight = 233f;
        [Tooltip("Ti le rong / cao cua the doc")]
        [SerializeField] private float portraitAspect = 0.6f;

        [Header("Phong to")]
        [SerializeField] private Button zoomLayer;
        [SerializeField] private Image zoomImage;
        [SerializeField] private Vector2 zoomPortraitSize = new Vector2(456f, 760f);
        [SerializeField] private TextMeshProUGUI zoomCopiesText;

        private readonly List<GameObject> spawned = new List<GameObject>();
        private readonly List<Button> chips = new List<Button>();
        private List<CardDatabase.CardKind> kinds = new List<CardDatabase.CardKind>();
        private readonly List<CardType> groups = new List<CardType>();
        private string setId;
        private int filter = -1;   // -1 = Tất cả, còn lại = chỉ số trong groups

        private void Awake()
        {
            if (closeButton != null) closeButton.onClick.AddListener(Hide);
            if (zoomLayer != null) zoomLayer.onClick.AddListener(() => zoomLayer.gameObject.SetActive(false));   // chạm đâu cũng đóng
            if (chipTemplate != null) chipTemplate.gameObject.SetActive(false);
            if (headerTemplate != null) headerTemplate.gameObject.SetActive(false);
            if (gridTemplate != null) gridTemplate.gameObject.SetActive(false);
            if (cellTemplate != null) cellTemplate.gameObject.SetActive(false);
        }

        public bool IsOpen => root != null && root.activeSelf;

        public void Hide()
        {
            if (zoomLayer != null) zoomLayer.gameObject.SetActive(false);
            if (root != null) root.SetActive(false);
        }

        /// <summary>Mở bộ <paramref name="item"/> (mở được cả khi chưa sở hữu). Gọi khi bộ đã đủ ảnh.</summary>
        public void Show(ShopItem item, List<CardDatabase.CardKind> cardKinds)
        {
            // Bật trước: lần mở đầu Awake mới chạy (gắn nút đóng, tắt các mẫu).
            if (root != null) root.SetActive(true);
            setId = item.id;
            kinds = cardKinds;
            groups.Clear();
            foreach (var k in kinds) if (!groups.Contains(k.type)) groups.Add(k.type);

            if (titleText != null) titleText.text = item.displayName;
            if (countText != null) countText.text = CountLine(kinds);

            BuildChips();
            filter = -1;
            if (zoomLayer != null) zoomLayer.gameObject.SetActive(false);
            Rebuild();
        }

        /// <summary>"35 mẫu · 88 lá".</summary>
        public static string CountLine(List<CardDatabase.CardKind> list)
        {
            int copies = 0;
            foreach (var k in list) copies += k.copies;
            return $"{list.Count} mẫu · {copies} lá";
        }

        private void BuildChips()
        {
            foreach (var c in chips) if (c != null) Destroy(c.gameObject);
            chips.Clear();
            if (chipTemplate == null || chipRow == null) return;

            AddChip($"Tất cả · {kinds.Count}", -1);
            for (int g = 0; g < groups.Count; g++)
                AddChip($"{CardDatabase.TypeName(groups[g])} · {Of(groups[g]).Count}", g);
        }

        private void AddChip(string label, int index)
        {
            var chip = Instantiate(chipTemplate, chipRow);
            chip.name = "Loc_" + (index + 1);
            chip.gameObject.SetActive(true);
            var t = chip.GetComponentInChildren<TextMeshProUGUI>(true);
            if (t != null) t.text = label;
            chip.onClick.AddListener(() => { filter = index; Rebuild(); });
            chips.Add(chip);
        }

        private List<CardDatabase.CardKind> Of(CardType type) => kinds.FindAll(k => k.type == type);

        private void Rebuild()
        {
            for (int i = 0; i < chips.Count; i++)
            {
                bool on = (i - 1) == filter;
                var bg = chips[i].targetGraphic as Image;
                if (bg != null) bg.sprite = on ? chipOnSprite : chipOffSprite;
                var t = chips[i].GetComponentInChildren<TextMeshProUGUI>(true);
                if (t != null)
                {
                    t.fontSharedMaterial = on ? chipOnMaterial : chipOffMaterial;
                    t.color = on ? chipOnColor : chipOffColor;
                }
            }

            foreach (var go in spawned) if (go != null) Destroy(go);
            spawned.Clear();
            if (content == null || headerTemplate == null || gridTemplate == null || cellTemplate == null) return;

            var sets = CardFaceSet.Load();
            float width = content.rect.width;
            for (int g = 0; g < groups.Count; g++)
            {
                if (filter >= 0 && filter != g) continue;
                var list = Of(groups[g]);
                bool wide = groups[g] == CardType.Minigame;

                var header = Instantiate(headerTemplate, content);
                header.name = "Nhom_" + groups[g];
                header.gameObject.SetActive(true);
                SetText(header, "Ten", CardDatabase.TypeName(groups[g]));
                SetText(header, "So", CountLine(list));
                spawned.Add(header.gameObject);

                var grid = Instantiate(gridTemplate, content);
                grid.name = "Luoi_" + groups[g];
                grid.gameObject.SetActive(true);
                int cols = wide ? landscapeColumns : portraitColumns;
                float inner = width - grid.padding.left - grid.padding.right;
                float cellW = (inner - grid.spacing.x * (cols - 1)) / cols;
                grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
                grid.constraintCount = cols;
                grid.cellSize = new Vector2(cellW, wide ? landscapeHeight : cellW / portraitAspect);
                spawned.Add(grid.gameObject);

                foreach (var k in list)
                {
                    var cell = Instantiate(cellTemplate, grid.transform);
                    cell.name = "La_" + k.cardId;
                    cell.gameObject.SetActive(true);
                    var face = sets != null ? sets.Get(setId, k.cardId) : null;
                    var img = cell.transform.Find("Anh")?.GetComponent<Image>();
                    if (img != null)
                    {
                        img.sprite = face;
                        var rt = img.rectTransform;
                        // Ảnh dọc; Minigame xoay −90° cho nằm ngang (khung ảnh = cao × rộng của ô).
                        rt.sizeDelta = wide ? new Vector2(grid.cellSize.y, grid.cellSize.x) : grid.cellSize;
                        rt.localRotation = wide ? Quaternion.Euler(0f, 0f, -90f) : Quaternion.identity;
                    }
                    var copies = cell.GetComponentInChildren<TextMeshProUGUI>(true);
                    if (copies != null) copies.text = "×" + k.copies;
                    var kind = k;
                    cell.onClick.AddListener(() => Zoom(face, kind, wide));
                }
            }

            if (scroll != null) scroll.verticalNormalizedPosition = 1f;
        }

        private static void SetText(Transform parent, string child, string text)
        {
            var t = parent.Find(child)?.GetComponent<TextMeshProUGUI>();
            if (t != null) t.text = text;
        }

        private void Zoom(Sprite face, CardDatabase.CardKind kind, bool wide)
        {
            if (zoomLayer == null) return;
            if (zoomImage != null)
            {
                zoomImage.sprite = face;
                zoomImage.rectTransform.sizeDelta = zoomPortraitSize;
                zoomImage.rectTransform.localRotation = wide ? Quaternion.Euler(0f, 0f, -90f) : Quaternion.identity;
            }
            if (zoomCopiesText != null) zoomCopiesText.text = $"{kind.copies} lá như thế này trong bộ";
            zoomLayer.gameObject.SetActive(true);
        }
    }
}
