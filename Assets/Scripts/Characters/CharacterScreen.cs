using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Coinpybara.Shop;
using Coinpybara.Tutorial;

namespace Coinpybara.Characters
{
    /// <summary>
    /// Màn Nhân vật (Docs/HANDOFF_Coinpybara_Characters.md, 23/11/2026): xem 6 capy, xoay mô hình 3D, trang bị,
    /// biết cách nhận con chưa có và bấm một nút là tới đúng chỗ lấy. Chỉ trang trí, không chỉ số.
    /// Dữ liệu: các món Character trong ShopCatalog, trạng thái qua ShopService / PlayerProfile.
    /// Scene dựng bằng Coinpybara ▸ Dựng màn Nhân vật — đừng chỉnh tay.
    /// </summary>
    public class CharacterScreen : MonoBehaviour
    {
        private enum Filter { All, Owned, NotOwned }

        /// <summary>Thứ tự ảnh nền nút chính trong <see cref="actionSprites"/>.</summary>
        public enum ButtonStyle { Orange, Green, Gray, Blue, Navy, Purple }

        [SerializeField] private ShopCatalog catalog;
        [SerializeField] private TutorialCatalog tutorialCatalog;
        [SerializeField] private string menuScene = "MainMenu";

        [Header("Thanh tren")]
        [SerializeField] private Button backButton;
        [SerializeField] private TextMeshProUGUI quytText;
        [SerializeField] private TextMeshProUGUI collectionText;
        [Tooltip("Thanh tien do Bo suu tap - script keo anchorMax.x")]
        [SerializeField] private RectTransform collectionFill;

        [Header("Tab loc: Tat ca / Da co / Chua co")]
        [SerializeField] private Button[] filterButtons = new Button[3];
        [SerializeField] private Image[] filterBackgrounds = new Image[3];
        [SerializeField] private TextMeshProUGUI[] filterLabels = new TextMeshProUGUI[3];
        [SerializeField] private Sprite filterOnSprite;
        [SerializeField] private Sprite filterOffSprite;
        [SerializeField] private Material filterOnMaterial;
        [SerializeField] private Material filterOffMaterial;
        [SerializeField] private Color filterOnColor = Color.white;
        [SerializeField] private Color filterOffColor = new Color32(0x1E, 0x3A, 0x5F, 0xFF);

        [Header("Luoi")]
        [SerializeField] private RectTransform grid;
        [SerializeField] private CharacterCard cardTemplate;

        [Header("San khau")]
        [SerializeField] private CapyStage stage;
        [Tooltip("Quang sang sau capy (Canvas nen) - doi mau theo do hiem")]
        [SerializeField] private Image glow;
        [SerializeField] private Color[] glowByRarity =
        {
            new Color(126 / 255f, 224 / 255f, 181 / 255f, 0.55f),
            new Color(110 / 255f, 198 / 255f, 255 / 255f, 0.55f),
            new Color(181 / 255f, 140 / 255f, 255 / 255f, 0.55f),
            new Color(255 / 255f, 213 / 255f,  74 / 255f, 0.65f),
        };
        [SerializeField] private Button prevButton;
        [SerializeField] private Button nextButton;
        [SerializeField] private TextMeshProUGUI plateText;

        [Header("Panel thong tin")]
        [SerializeField] private Image infoRarityTag;
        [SerializeField] private Sprite[] infoRarityTagByRarity = new Sprite[4];
        [SerializeField] private TextMeshProUGUI infoRarityText;
        [SerializeField] private GameObject equippedChip;
        [SerializeField] private TextMeshProUGUI infoName;
        [SerializeField] private TextMeshProUGUI infoDescription;
        [SerializeField] private Image sourceDot;
        [Tooltip("Cham tron cach nhan theo do hiem")]
        [SerializeField] private Sprite[] sourceDotByRarity = new Sprite[4];
        [SerializeField] private TextMeshProUGUI sourceText;

        [Header("Nut chinh")]
        [SerializeField] private Button actionButton;
        [SerializeField] private Image actionBackground;
        [Tooltip("Theo thu tu ButtonStyle: Orange, Green, Gray, Blue, Navy, Purple")]
        [SerializeField] private Sprite[] actionSprites = new Sprite[6];
        [SerializeField] private TextMeshProUGUI actionLabel;
        [SerializeField] private GameObject actionQuytIcon;
        [SerializeField] private GameObject actionLockIcon;
        [SerializeField] private TextMeshProUGUI actionSub;

        [Header("Popup + thong bao")]
        [SerializeField] private ShopConfirmPopup confirmPopup;
        [SerializeField] private GameObject toast;
        [SerializeField] private TextMeshProUGUI toastText;
        [SerializeField] private float toastSeconds = 2.2f;

        private readonly List<CharacterCard> cards = new List<CharacterCard>();
        private List<ShopItem> all = new List<ShopItem>();
        private Filter filter = Filter.All;
        private ShopItem selected;
        private System.Action actionClick;
        private Coroutine toastRoutine;

        private void Start()
        {
            if (catalog == null)
            {
                Debug.LogError("[CharacterScreen] Chưa gắn ShopCatalog — chạy lại Coinpybara ▸ Dựng màn Nhân vật.");
                return;
            }

            Coinpybara.Analytics.GameAnalytics.Screen("characters");
            all = catalog.InCategory(ShopCategory.Character).FindAll(ShopConfig.Shown);   // món ẩn chưa có: giấu hẳn
            if (backButton != null) backButton.onClick.AddListener(() => CharacterScene.Close(menuScene));
            for (int i = 0; i < filterButtons.Length; i++)
            {
                var f = (Filter)i;
                if (filterButtons[i] != null) filterButtons[i].onClick.AddListener(() => SetFilter(f));
            }
            if (prevButton != null) prevButton.onClick.AddListener(() => Step(-1));
            if (nextButton != null) nextButton.onClick.AddListener(() => Step(1));
            if (actionButton != null) actionButton.onClick.AddListener(() => actionClick?.Invoke());
            if (confirmPopup != null) confirmPopup.Hide();
            if (toast != null) toast.SetActive(false);
            if (cardTemplate != null) cardTemplate.gameObject.SetActive(false);

            // Mở màn: chọn sẵn nhân vật đang dùng, tab Tất cả.
            selected = catalog.Find(ShopService.EquippedId(catalog, ShopCategory.Character)) ?? (all.Count > 0 ? all[0] : null);
            RebuildGrid();
            Refresh();
        }

        // ============================================================
        //  LỌC + LƯỚI
        // ============================================================

        private List<ShopItem> Visible()
        {
            if (filter == Filter.All) return new List<ShopItem>(all);
            var list = new List<ShopItem>();
            foreach (var it in all)
                if (ShopService.Owns(it) == (filter == Filter.Owned)) list.Add(it);
            return list;
        }

        private void SetFilter(Filter f)
        {
            filter = f;
            var list = Visible();
            // Nhân vật đang chọn không còn trong tab mới → chọn con đầu tiên của tab.
            if (!list.Contains(selected) && list.Count > 0) selected = list[0];
            RebuildGrid();
            Refresh();
        }

        private void RebuildGrid()
        {
            foreach (var c in cards) if (c != null) Destroy(c.gameObject);
            cards.Clear();
            if (cardTemplate == null || grid == null) return;
            foreach (var item in Visible())
            {
                var card = Instantiate(cardTemplate, grid);
                card.name = "The_" + item.id;
                card.gameObject.SetActive(true);
                card.Init(Pick);
                cards.Add(card);
            }
        }

        private void Pick(CharacterCard card)
        {
            if (card.Item == null) return;
            selected = card.Item;
            PlayerProfile.MarkSeen(selected.id);   // chữ MỚI tắt khi bấm xem
            Refresh();
        }

        /// <summary>Mũi tên: chạy trong danh sách của tab đang chọn, hết thì quay vòng.</summary>
        private void Step(int dir)
        {
            var list = Visible();
            if (list.Count == 0) return;
            int i = Mathf.Max(0, list.IndexOf(selected));
            selected = list[(i + dir + list.Count) % list.Count];
            Refresh();
        }

        // ============================================================
        //  LÀM MỚI
        // ============================================================

        private void Refresh()
        {
            if (quytText != null) quytText.text = ShopText.Money(PlayerProfile.Quyt);

            int owned = 0;
            foreach (var it in all) if (ShopService.Owns(it)) owned++;
            if (collectionText != null) collectionText.text = $"{owned}/{all.Count}";
            if (collectionFill != null)
            {
                collectionFill.gameObject.SetActive(owned > 0);
                collectionFill.anchorMax = new Vector2(all.Count > 0 ? (float)owned / all.Count : 0f, collectionFill.anchorMax.y);
            }

            for (int i = 0; i < filterButtons.Length; i++)
            {
                bool on = i == (int)filter;
                if (i < filterBackgrounds.Length && filterBackgrounds[i] != null) filterBackgrounds[i].sprite = on ? filterOnSprite : filterOffSprite;
                if (i < filterLabels.Length && filterLabels[i] != null)
                {
                    filterLabels[i].fontSharedMaterial = on ? filterOnMaterial : filterOffMaterial;
                    filterLabels[i].color = on ? filterOnColor : filterOffColor;
                }
            }

            foreach (var c in cards)
            {
                var item = catalog.Find(c.name.Substring("The_".Length));
                if (item != null) c.Bind(item, ShopService.State(catalog, item), item == selected);
            }

            if (selected == null) return;
            int r = Mathf.Clamp((int)selected.rarity, 0, 3);
            var state = ShopService.State(catalog, selected);

            if (stage != null) stage.Show(selected.id);
            if (glow != null && r < glowByRarity.Length) glow.color = glowByRarity[r];
            if (plateText != null) plateText.text = selected.displayName;

            if (infoRarityTag != null) infoRarityTag.sprite = infoRarityTagByRarity[r];
            if (infoRarityText != null) infoRarityText.text = ShopText.Rarity(selected.rarity);
            if (equippedChip != null) equippedChip.SetActive(state == ShopItemState.Equipped);
            if (infoName != null) infoName.text = selected.displayName;
            if (infoDescription != null) infoDescription.text = selected.description;
            if (sourceDot != null) sourceDot.sprite = sourceDotByRarity[r];
            if (sourceText != null) sourceText.text = SourceLine(selected);

            ApplyAction(selected, state);
        }

        // ============================================================
        //  CÁCH NHẬN + NÚT CHÍNH (HANDOFF mục 7)
        // ============================================================

        private string SourceLine(ShopItem item)
        {
            switch (item.unlockSource)
            {
                case UnlockSource.Default:
                    return "Có sẵn từ đầu";
                case UnlockSource.Tutorial:
                    var level = RewardLevel(item.id);
                    return level != null ? $"Thưởng khi hoàn thành Hướng dẫn màn {level.levelIndex}" : "Thưởng khi hoàn thành Hướng dẫn";
                case UnlockSource.Ranked:
                    return $"Phần thưởng khi đạt {item.lockLabel} ở Xếp hạng";
                case UnlockSource.Gacha:
                    return GachaService.IsActive()
                        ? $"Rung Cây (sự kiện giới hạn) · chắc chắn ra ở lượt thứ {ShopConfig.Pity}"
                        : "Rung Cây (sự kiện giới hạn) · đã kết thúc";
                default:
                    // Món ẩn / chưa có trong cấu hình máy chủ: chưa bán.
                    return ShopConfig.Listed(item) ? $"Cửa hàng · {ShopText.Money(item.Price)} Quýt" : "Cửa hàng · chưa bán";
            }
        }

        private void ApplyAction(ShopItem item, ShopItemState state)
        {
            string label, sub = string.Empty;
            ButtonStyle style;
            bool interactable = true, quytIcon = false, lockIcon = false;
            actionClick = null;

            if (state == ShopItemState.Equipped)
            {
                style = ButtonStyle.Gray; label = "ĐANG DÙNG"; interactable = false;
                sub = "Capy này sẽ cưỡi mây trong ván kế tiếp";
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
                actionClick = () => CharacterScene.Close(menuScene, CharacterExit.TutorialLevels);
            }
            else if (item.unlockSource == UnlockSource.Ranked)
            {
                style = ButtonStyle.Navy; label = $"Đạt {item.lockLabel}"; lockIcon = true;
                sub = "Bấm để xem Xếp hạng";
                actionClick = () => Toast("Xếp hạng — sắp ra mắt!");   // Xếp hạng chưa có, như nút ở màn chính
            }
            else if (item.unlockSource == UnlockSource.Gacha)
            {
                if (GachaService.IsActive())
                {
                    style = ButtonStyle.Purple; label = "ĐẾN RUNG CÂY";
                    sub = "Mở Cửa hàng ở tab Giới hạn";
                    actionClick = () => CharacterScene.Close(menuScene, CharacterExit.ShopLimited);
                }
                else
                {
                    style = ButtonStyle.Gray; label = "ĐÃ HẾT SỰ KIỆN"; interactable = false;   // user chốt 23/11
                }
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
                        // Mua ngay tại màn này thì đang xem rồi — không gắn MỚI (như mockup Kho đồ 24/11).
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
