using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Coinpybara.Cards;
using Coinpybara.Shop;
using Coinpybara.Tutorial;

namespace Coinpybara.Inventory
{
    /// <summary>
    /// Màn Kho đồ (Docs/HANDOFF_Coinpybara_KhoDo.md, 24/11/2026): xem, mua, trang bị Xúc xắc · Lưng thẻ · Mặt thẻ.
    /// Đi theo khuôn màn Nhân vật. Dữ liệu: các món Dice / CardBack / CardFace trong ShopCatalog (thứ tự danh mục),
    /// trạng thái qua ShopService / PlayerProfile. Món đã trang bị hiện trong ván (EquippedCosmetics).
    /// Scene dựng bằng Coinpybara ▸ Dựng màn Kho đồ — đừng chỉnh tay.
    /// </summary>
    public class InventoryScreen : MonoBehaviour
    {
        /// <summary>Thứ tự ảnh nền nút chính trong <see cref="actionSprites"/>.</summary>
        public enum ButtonStyle { Orange, Green, Gray, Blue, Navy }

        private static readonly ShopCategory[] Tabs = { ShopCategory.Dice, ShopCategory.CardBack, ShopCategory.CardFace };

        [SerializeField] private ShopCatalog catalog;
        [SerializeField] private TutorialCatalog tutorialCatalog;
        [SerializeField] private string menuScene = "MainMenu";

        [Header("Thanh tren")]
        [SerializeField] private Button backButton;
        [SerializeField] private TextMeshProUGUI quytText;
        [Tooltip("\"x/y\" theo tab dang mo")]
        [SerializeField] private TextMeshProUGUI collectionText;
        [SerializeField] private RectTransform collectionFill;

        [Header("Tab loai: Xuc xac / Lung the / Mat the")]
        [SerializeField] private Button[] tabButtons = new Button[3];
        [SerializeField] private Image[] tabBackgrounds = new Image[3];
        [SerializeField] private TextMeshProUGUI[] tabLabels = new TextMeshProUGUI[3];
        [SerializeField] private GameObject[] tabNewDots = new GameObject[3];
        [SerializeField] private Sprite tabOnSprite;
        [SerializeField] private Sprite tabOffSprite;
        [SerializeField] private Material tabOnMaterial;
        [SerializeField] private Material tabOffMaterial;
        [SerializeField] private Color tabOnColor = Color.white;
        [SerializeField] private Color tabOffColor = new Color32(0x1E, 0x3A, 0x5F, 0xFF);

        [Header("Luoi")]
        [SerializeField] private ScrollRect gridScroll;
        [SerializeField] private RectTransform grid;
        [SerializeField] private InventoryCard cardTemplate;

        [Header("Xem truoc")]
        [SerializeField] private Image glow;
        [SerializeField] private Color[] glowByRarity =
        {
            new Color(126 / 255f, 224 / 255f, 181 / 255f, 0.55f),
            new Color(110 / 255f, 198 / 255f, 255 / 255f, 0.55f),
            new Color(181 / 255f, 140 / 255f, 255 / 255f, 0.55f),
            new Color(255 / 255f, 213 / 255f,  74 / 255f, 0.65f),
        };
        [Tooltip("Anh 520x520: xuc xac, anh dai dien bo the (CardSet_*)")]
        [SerializeField] private Image singleImage;
        [Tooltip("Hai la lung: thuong + Huyen Bi")]
        [SerializeField] private GameObject backPair;
        [SerializeField] private Image backNormalImage;
        [SerializeField] private Image backMysteryImage;
        [Tooltip("Xoe 3 la mau cua bo the (bam = Xem ca bo)")]
        [SerializeField] private Button fanButton;
        [Tooltip("Trai, phai, giua")]
        [SerializeField] private Image[] fanImages = new Image[3];
        [Tooltip("3 la mau trong xoe, cung thu tu fanImages")]
        [SerializeField] private string[] fanCardIds = { "ART_01", "MYS_02", "OPP_03" };
        [SerializeField] private TextMeshProUGUI plateText;

        [Header("Panel thong tin")]
        [SerializeField] private Image infoRarityTag;
        [SerializeField] private Sprite[] infoRarityTagByRarity = new Sprite[4];
        [SerializeField] private TextMeshProUGUI infoRarityText;
        [SerializeField] private GameObject equippedChip;
        [SerializeField] private TextMeshProUGUI infoName;
        [SerializeField] private TextMeshProUGUI infoType;
        [SerializeField] private TextMeshProUGUI infoDescription;

        [Header("Nut XEM BO THE (tab Mat the)")]
        [SerializeField] private Button galleryButton;
        [SerializeField] private CardGalleryView gallery;

        [Header("Nut chinh")]
        [SerializeField] private Button actionButton;
        [SerializeField] private Image actionBackground;
        [Tooltip("Theo thu tu ButtonStyle: Orange, Green, Gray, Blue, Navy")]
        [SerializeField] private Sprite[] actionSprites = new Sprite[5];
        [SerializeField] private TextMeshProUGUI actionLabel;
        [SerializeField] private GameObject actionQuytIcon;
        [SerializeField] private GameObject actionLockIcon;
        [SerializeField] private TextMeshProUGUI actionSub;

        [Header("Popup + thong bao")]
        [SerializeField] private ShopConfirmPopup confirmPopup;
        [SerializeField] private GameObject toast;
        [SerializeField] private TextMeshProUGUI toastText;
        [SerializeField] private float toastSeconds = 2.2f;

        private readonly List<InventoryCard> cards = new List<InventoryCard>();
        private readonly ShopItem[] selectedByTab = new ShopItem[3];
        private List<CardDatabase.CardKind> cardKinds = new List<CardDatabase.CardKind>();
        private int tab;
        private System.Action actionClick;
        private Coroutine toastRoutine;

        private ShopCategory Category => Tabs[tab];
        private ShopItem Selected => selectedByTab[tab];

        private void Start()
        {
            if (catalog == null)
            {
                Debug.LogError("[InventoryScreen] Chưa gắn ShopCatalog — chạy lại Coinpybara ▸ Dựng màn Kho đồ.");
                return;
            }

            Coinpybara.Analytics.GameAnalytics.Screen("inventory");
            cardKinds = CardDatabase.Kinds();
            if (backButton != null) backButton.onClick.AddListener(() => InventoryScene.Close(menuScene));
            for (int i = 0; i < tabButtons.Length; i++)
            {
                int t = i;
                if (tabButtons[i] != null) tabButtons[i].onClick.AddListener(() => SetTab(t));
            }
            if (actionButton != null) actionButton.onClick.AddListener(() => actionClick?.Invoke());
            if (galleryButton != null) galleryButton.onClick.AddListener(OpenGallery);
            if (fanButton != null) fanButton.onClick.AddListener(OpenGallery);
            if (confirmPopup != null) confirmPopup.Hide();
            if (gallery != null) gallery.Hide();
            if (toast != null) toast.SetActive(false);
            if (cardTemplate != null) cardTemplate.gameObject.SetActive(false);

            // Mở màn: tab Xúc xắc, mỗi tab chọn sẵn món đang dùng.
            for (int i = 0; i < Tabs.Length; i++)
            {
                var list = catalog.InCategory(Tabs[i]).FindAll(ShopConfig.Shown);
                selectedByTab[i] = catalog.Find(ShopService.EquippedId(catalog, Tabs[i])) ?? (list.Count > 0 ? list[0] : null);
            }
            SetTab(0);
        }

        // ============================================================
        //  TAB + LƯỚI
        // ============================================================

        /// <summary>Mọi món của loại: đã có lên trước, chưa có xuống sau; trong mỗi nhóm giữ thứ tự danh mục.</summary>
        private List<ShopItem> Ordered(ShopCategory c)
        {
            var all = catalog.InCategory(c).FindAll(ShopConfig.Shown);   // món ẩn chưa có: giấu hẳn
            var list = all.FindAll(ShopService.Owns);
            list.AddRange(all.FindAll(i => !ShopService.Owns(i)));
            return list;
        }

        private static bool IsNew(ShopItem item) => ShopService.Owns(item) && PlayerProfile.IsUnseen(item.id);

        private void SetTab(int t)
        {
            tab = t;
            if (gridScroll != null) gridScroll.verticalNormalizedPosition = 1f;
            Refresh();
        }

        /// <summary>Tạo lại đủ số thẻ cho tab đang mở (thứ tự đổi khi vừa mua nên gán lại món mỗi lần làm mới).</summary>
        private void SyncCards(List<ShopItem> items)
        {
            if (cardTemplate == null || grid == null) return;
            while (cards.Count < items.Count)
            {
                var card = Instantiate(cardTemplate, grid);
                card.gameObject.SetActive(true);
                card.Init(Pick);
                cards.Add(card);
            }
            for (int i = 0; i < cards.Count; i++)
            {
                bool used = i < items.Count;
                cards[i].gameObject.SetActive(used);
                if (!used) continue;
                var item = items[i];
                cards[i].name = "The_" + item.id;
                cards[i].Bind(item, ShopService.State(catalog, item), item == Selected, IsNew(item));
            }
        }

        private void Pick(InventoryCard card)
        {
            if (card.Item == null) return;
            selectedByTab[tab] = card.Item;
            PlayerProfile.MarkSeen(card.Item.id);   // chữ MỚI tắt, chấm trên tab cập nhật ngay
            Refresh();
        }

        // ============================================================
        //  LÀM MỚI
        // ============================================================

        private void Refresh()
        {
            if (quytText != null) quytText.text = ShopText.Money(PlayerProfile.Quyt);

            var items = Ordered(Category);
            int owned = items.FindAll(ShopService.Owns).Count;
            if (collectionText != null) collectionText.text = $"{owned}/{items.Count}";
            if (collectionFill != null)
            {
                collectionFill.gameObject.SetActive(owned > 0);
                collectionFill.anchorMax = new Vector2(items.Count > 0 ? (float)owned / items.Count : 0f, collectionFill.anchorMax.y);
            }

            for (int i = 0; i < Tabs.Length; i++)
            {
                bool on = i == tab;
                if (i < tabBackgrounds.Length && tabBackgrounds[i] != null) tabBackgrounds[i].sprite = on ? tabOnSprite : tabOffSprite;
                if (i < tabLabels.Length && tabLabels[i] != null)
                {
                    tabLabels[i].fontSharedMaterial = on ? tabOnMaterial : tabOffMaterial;
                    tabLabels[i].color = on ? tabOnColor : tabOffColor;
                }
                if (i < tabNewDots.Length && tabNewDots[i] != null)
                    tabNewDots[i].SetActive(catalog.InCategory(Tabs[i]).Exists(IsNew));
            }

            SyncCards(items);

            var sel = Selected;
            if (sel == null) return;
            int r = Mathf.Clamp((int)sel.rarity, 0, 3);
            var state = ShopService.State(catalog, sel);

            ShowPreview(sel);
            if (glow != null && r < glowByRarity.Length) glow.color = glowByRarity[r];
            if (plateText != null) plateText.text = sel.displayName;

            if (infoRarityTag != null) infoRarityTag.sprite = infoRarityTagByRarity[r];
            if (infoRarityText != null) infoRarityText.text = ShopText.Rarity(sel.rarity);
            if (equippedChip != null) equippedChip.SetActive(state == ShopItemState.Equipped);
            if (infoName != null) infoName.text = sel.displayName;
            if (infoType != null) infoType.text = TypeLine(sel);
            if (infoDescription != null) infoDescription.text = sel.description;

            if (galleryButton != null) galleryButton.gameObject.SetActive(Category == ShopCategory.CardFace && HasFullSet(sel));
            ApplyAction(sel, state);
        }

        /// <summary>Dòng loại: "Xúc xắc", "Lưng thẻ · 2 mặt", "Mặt thẻ · 35 mẫu, 88 lá" (đếm từ CardDatabase).</summary>
        private string TypeLine(ShopItem item)
        {
            switch (item.category)
            {
                case ShopCategory.CardBack: return "Lưng thẻ · 2 mặt";
                case ShopCategory.CardFace:
                    int copies = 0;
                    foreach (var k in cardKinds) copies += k.copies;
                    return $"Mặt thẻ · {cardKinds.Count} mẫu, {copies} lá";
                default: return ShopText.Category(item.category);
            }
        }

        private bool HasFullSet(ShopItem item)
        {
            var sets = CardFaceSet.Load();
            return sets != null && sets.IsComplete(item.id, cardKinds);
        }

        /// <summary>
        /// Xem trước theo loại: xúc xắc / ảnh bộ thẻ vuông → một ảnh 520; lưng → hai lá Thường + Huyền Bí;
        /// bộ mặt thẻ có đủ ảnh từng lá mà không có ảnh đại diện vuông → xoè 3 lá mẫu (bấm = Xem cả bộ).
        /// </summary>
        private void ShowPreview(ShopItem item)
        {
            bool back = item.category == ShopCategory.CardBack;
            bool fan = item.category == ShopCategory.CardFace && !InventoryCard.IsSquare(item.image) && HasFullSet(item);

            if (singleImage != null)
            {
                singleImage.gameObject.SetActive(!back && !fan);
                singleImage.sprite = item.image;
            }
            if (backPair != null) backPair.SetActive(back);
            if (back)
            {
                if (backNormalImage != null) backNormalImage.sprite = item.image;
                if (backMysteryImage != null) backMysteryImage.sprite = item.imageAlt != null ? item.imageAlt : item.image;
            }
            if (fanButton != null) fanButton.gameObject.SetActive(fan);
            if (fan)
            {
                var sets = CardFaceSet.Load();
                for (int i = 0; i < fanImages.Length && i < fanCardIds.Length; i++)
                    if (fanImages[i] != null) fanImages[i].sprite = sets.Get(item.id, fanCardIds[i]);
            }
        }

        private void OpenGallery()
        {
            var sel = Selected;
            if (gallery == null || sel == null || sel.category != ShopCategory.CardFace || !HasFullSet(sel)) return;
            gallery.Show(sel, cardKinds);
        }

        // ============================================================
        //  NÚT CHÍNH (HANDOFF mục 3.5 — cùng bộ trạng thái với màn Nhân vật)
        // ============================================================

        private void ApplyAction(ShopItem item, ShopItemState state)
        {
            string label, sub = string.Empty;
            ButtonStyle style;
            bool interactable = true, quytIcon = false, lockIcon = false;
            actionClick = null;

            if (state == ShopItemState.Equipped)
            {
                style = ButtonStyle.Gray; label = "ĐANG DÙNG"; interactable = false;
                sub = "Món này đang dùng trong ván";
            }
            else if (state == ShopItemState.Owned)
            {
                style = ButtonStyle.Green; label = "TRANG BỊ";
                actionClick = () =>
                {
                    ShopService.Equip(item, ok =>
                    {
                        if (this == null) return;
                        Refresh();
                        if (ok) Toast($"Đã trang bị {item.displayName}!");
                    });
                };
            }
            else if (item.unlockSource == UnlockSource.Tutorial)
            {
                style = ButtonStyle.Blue; label = "ĐẾN HƯỚNG DẪN";
                sub = $"Còn {LevelsLeft(item.id)} màn nữa";
                actionClick = () => InventoryScene.Close(menuScene, InventoryExit.TutorialLevels);
            }
            else if (item.unlockSource == UnlockSource.Ranked)
            {
                style = ButtonStyle.Navy; label = $"Đạt {item.lockLabel}"; lockIcon = true;
                sub = "Bấm để xem Xếp hạng";
                actionClick = () => Toast("Xếp hạng — sắp ra mắt!");   // Xếp hạng chưa có, như màn Nhân vật
            }
            else if (state == ShopItemState.Buy)
            {
                style = ButtonStyle.Orange; label = "MUA " + ShopText.Money(item.Price); quytIcon = true;
                actionClick = () =>
                {
                    if (confirmPopup == null) return;
                    confirmPopup.Show(item, () =>
                    {
                        ShopService.Buy(catalog, item, ok =>
                        {
                            if (this == null) return;
                            if (!ok)
                            {
                                Refresh();   // lỗi đã được báo nhanh, state đã tải lại cho khớp
                                return;
                            }
                        // Vừa mua thì đang xem rồi — không gắn MỚI cho chính món này (đã ở trên màn hình).
                            PlayerProfile.MarkSeen(item.id);
                            Refresh();
                            Toast($"Đã nhận {item.displayName}! Bấm TRANG BỊ để dùng.");
                        });
                    });
                };
            }
            else if (state == ShopItemState.Locked)
            {
                // Món vừa bị ẩn trên máy chủ trong lúc màn đang mở (mở lại màn thì món ẩn chưa có bị giấu hẳn — ShopConfig.Shown).
                style = ButtonStyle.Gray; label = "CHƯA BÁN"; interactable = false;
            }
            else
            {
                style = ButtonStyle.Gray; label = "MUA " + ShopText.Money(item.Price); quytIcon = true; interactable = false;
                sub = $"Thiếu {ShopText.Money(item.Price - PlayerProfile.Quyt)} Quýt";
            }

            if (actionBackground != null && (int)style < actionSprites.Length) actionBackground.sprite = actionSprites[(int)style];
            if (actionButton != null) actionButton.interactable = interactable;
            if (actionLabel != null) actionLabel.text = label;
            if (actionQuytIcon != null) actionQuytIcon.SetActive(quytIcon);
            if (actionLockIcon != null) actionLockIcon.SetActive(lockIcon);
            if (actionSub != null) actionSub.text = sub;
        }

        /// <summary>Màn Hướng dẫn thưởng món này (reward.unlockItemId) — không viết cứng số màn.</summary>
        private TutorialLevelData RewardLevel(string itemId)
        {
            if (tutorialCatalog == null) return null;
            foreach (var l in tutorialCatalog.levels)
                if (l != null && l.reward != null && l.reward.unlockItemId == itemId) return l;
            return null;
        }

        /// <summary>"Còn N màn": số thứ tự màn thưởng trừ số màn đã xong (ít nhất 1 — chính màn đó).</summary>
        private int LevelsLeft(string itemId)
        {
            var level = RewardLevel(itemId);
            if (level == null) return 1;
            int done = 0;
            foreach (var l in tutorialCatalog.levels)
                if (l != null && PlayerProfile.IsLevelCompleted(l.levelIndex)) done++;
            return Mathf.Max(1, level.levelIndex - done);
        }

        // ============================================================
        //  THÔNG BÁO
        // ============================================================

        private void Toast(string message)
        {
            if (toast == null || toastText == null) return;
            if (toastRoutine != null) StopCoroutine(toastRoutine);
            toastRoutine = StartCoroutine(ToastRoutine(message));
        }

        private IEnumerator ToastRoutine(string message)
        {
            toastText.text = message;
            toast.SetActive(true);
            yield return new WaitForSecondsRealtime(toastSeconds);
            toast.SetActive(false);
            toastRoutine = null;
        }
    }
}
