using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Coinpybara.Net;
using Coinpybara.Shop;
using Coinpybara.Tutorial;
using Coinpybara.UI;

namespace Coinpybara.Achievements
{
    /// <summary>
    /// Màn Thành tựu (Docs/HANDOFF_Coinpybara_ThanhTuu.md, 24/11/2026): Tổng quan 3 khu vực → Chi tiết một khu
    /// (thanh chọn khu, băng đầu khu, lưới 9 thẻ), Ngọc bay khi nhận thưởng.
    /// Scene dựng bằng Coinpybara ▸ Dựng màn Thành tựu — đừng chỉnh tay.
    /// </summary>
    public class AchievementScreen : MonoBehaviour
    {
        [SerializeField] private AchievementCatalog catalog;
        [SerializeField] private string menuScene = "MainMenu";

        [Header("Thanh tren")]
        [SerializeField] private Button backButton;
        [SerializeField] private TextMeshProUGUI pageTitle;
        [Tooltip("\"7/27\" — so thanh tuu da nhan it nhat 1 bac")]
        [SerializeField] private TextMeshProUGUI doneText;
        [SerializeField] private RectTransform doneFill;
        [SerializeField] private TextMeshProUGUI ngocText;
        [SerializeField] private GemFlyView gems;

        [Header("Tong quan")]
        [SerializeField] private GameObject overviewRoot;
        [SerializeField] private AreaCard[] areaCards = new AreaCard[3];

        [Header("Chi tiet: thanh chon khu + bang dau khu")]
        [SerializeField] private GameObject detailRoot;
        [SerializeField] private AreaTab[] areaTabs = new AreaTab[3];
        [SerializeField] private Image bannerBackground;
        [Tooltip("Nen bang dau khu, cung thu tu khu vuc")]
        [SerializeField] private Sprite[] bannerSprites = new Sprite[3];
        [SerializeField] private Image bannerEmblem;
        [Tooltip("Bong dac 6 cua huy hieu (anh bong theo khu, cung thu tu khu vuc)")]
        [SerializeField] private Image bannerEmblemShadow;
        [SerializeField] private Sprite[] bannerShadowSprites = new Sprite[3];
        [SerializeField] private TextMeshProUGUI bannerName;
        [SerializeField] private TextMeshProUGUI bannerSub;
        [SerializeField] private RectTransform bannerFill;
        [SerializeField] private TextMeshProUGUI bannerSummary;
        [SerializeField] private Button claimAllButton;

        [Header("Thang hang (Vinh Quang)")]
        [SerializeField] private GameObject ladderRoot;
        [SerializeField] private Image[] rankImages = new Image[6];
        [Tooltip("Bong dac 4 navy 25% — chi khi da dat")]
        [SerializeField] private Image[] rankShadows = new Image[6];
        [Tooltip("Quang sang vang — hang cao nhat da dat")]
        [SerializeField] private GameObject[] rankGlows = new GameObject[6];
        [SerializeField] private TextMeshProUGUI[] rankNames = new TextMeshProUGUI[6];
        [Tooltip("Ten khu dung thang hang")]
        [SerializeField] private string ladderAreaId = "glory";

        [Header("Luoi thanh tuu")]
        [SerializeField] private ScrollRect gridScroll;
        [SerializeField] private RectTransform grid;
        [SerializeField] private AchievementCard cardTemplate;
        [SerializeField] private float claimAllStagger = 0.12f;

        [Header("Thong bao")]
        [SerializeField] private GameObject toast;
        [SerializeField] private TextMeshProUGUI toastText;
        [SerializeField] private float toastSeconds = 2f;

        private readonly List<AchievementCard> cards = new List<AchievementCard>();
        private int area = -1;   // −1 = Tổng quan
        private int shownNgoc;
        private Coroutine toastRoutine;

        private AchievementAreaDef Area => area >= 0 && area < catalog.areas.Count ? catalog.areas[area] : null;

        private void Start()
        {
            if (catalog == null)
            {
                Debug.LogError("[AchievementScreen] Chưa gắn AchievementCatalog — chạy lại Coinpybara ▸ Dựng màn Thành tựu.");
                return;
            }

            Coinpybara.Analytics.GameAnalytics.Screen("achievements");
            if (backButton != null) backButton.onClick.AddListener(Back);
            if (claimAllButton != null) claimAllButton.onClick.AddListener(ClaimAll);
            for (int i = 0; i < areaCards.Length; i++)
            {
                int k = i;
                if (areaCards[i] != null) areaCards[i].Init(() => ShowArea(k));
            }
            for (int i = 0; i < areaTabs.Length; i++)
            {
                int k = i;
                if (areaTabs[i] != null) areaTabs[i].Init(() => ShowArea(k));
            }
            if (cardTemplate != null) cardTemplate.gameObject.SetActive(false);
            if (toast != null) toast.SetActive(false);

            shownNgoc = PlayerProfile.Ngoc;
            // Cấu hình máy chủ (mốc, thưởng): màn hiện ngay bản đang giữ, hỏi ngầm bản mới — có thì vẽ lại (không chặn).
            AchievementConfig.Audit(catalog);
            GameConfig.Changed += OnConfigChanged;
            GameConfig.Refresh();
            ShowArea(-1);
        }

        private void OnDestroy() => GameConfig.Changed -= OnConfigChanged;

        private void OnConfigChanged()
        {
            AchievementConfig.Audit(catalog);
            Refresh();
        }

        private void Back()
        {
            if (area >= 0)
            {
                ShowArea(-1);
                return;
            }
            if (gems != null) gems.StopAll();   // Ngọc đã cộng từ lúc bấm — chỉ dừng hiệu ứng
            AchievementScene.Close(menuScene);
        }

        // ============================================================
        //  HIỂN THỊ
        // ============================================================

        private void ShowArea(int index)
        {
            area = index;
            if (gridScroll != null) gridScroll.verticalNormalizedPosition = 1f;
            Refresh();
        }

        private void Refresh()
        {
            bool overview = Area == null;
            if (overviewRoot != null) overviewRoot.SetActive(overview);
            if (detailRoot != null) detailRoot.SetActive(!overview);
            if (pageTitle != null) pageTitle.text = overview ? "Thành tựu" : Area.name;
            RefreshHeader();

            if (overview)
            {
                for (int i = 0; i < areaCards.Length; i++)
                    if (areaCards[i] != null && i < catalog.areas.Count) areaCards[i].Bind(catalog.areas[i]);
                return;
            }

            for (int i = 0; i < areaTabs.Length; i++)
                if (areaTabs[i] != null && i < catalog.areas.Count) areaTabs[i].Bind(catalog.areas[i], i == area);
            RefreshBanner();
            RebuildCards();
        }

        private void RefreshHeader()
        {
            int done = 0, all = 0;
            foreach (var a in catalog.areas)
            {
                if (a == null) continue;
                done += AchievementService.Done(a);
                all += AchievementService.Count(a);
            }
            if (doneText != null) doneText.text = done + "/" + all;
            if (doneFill != null)
            {
                float k = all > 0 ? (float)done / all : 0f;
                doneFill.gameObject.SetActive(k > 0f);
                doneFill.anchorMax = new Vector2(k, doneFill.anchorMax.y);
            }
            if (ngocText != null) ngocText.text = ShopText.Money(shownNgoc);
        }

        private void RefreshBanner()
        {
            var a = Area;
            if (bannerBackground != null && area < bannerSprites.Length) bannerBackground.sprite = bannerSprites[area];
            if (bannerEmblem != null) bannerEmblem.sprite = a.emblem;
            if (bannerEmblemShadow != null && area < bannerShadowSprites.Length) bannerEmblemShadow.sprite = bannerShadowSprites[area];
            if (bannerName != null) bannerName.text = a.name;
            if (bannerSub != null) bannerSub.text = a.subtitle;
            int done = AchievementService.Done(a), total = AchievementService.Count(a);
            if (bannerFill != null)
            {
                float k = total > 0 ? (float)done / total : 0f;
                bannerFill.gameObject.SetActive(k > 0f);
                bannerFill.anchorMax = new Vector2(k, bannerFill.anchorMax.y);
            }
            if (bannerSummary != null)
                bannerSummary.text = done + "/" + total + " đã đạt · " + AchievementService.ClaimedTiers(a) + "/" + AchievementService.TotalTiers(a) + " bậc";

            bool ladder = a.id == ladderAreaId;
            if (ladderRoot != null) ladderRoot.SetActive(ladder);
            if (ladder) RefreshLadder();
            if (claimAllButton != null) claimAllButton.gameObject.SetActive(!ladder && AchievementService.ReadyAchievements(a) >= 2);
        }

        /// <summary>Chưa đạt: ảnh viền, alpha 0,85; đã đạt: ảnh đầy đủ + bóng; cao nhất: phóng 1,12 + quầng vàng.</summary>
        private void RefreshLadder()
        {
            int top = AchievementService.HighestRank;
            for (int i = 0; i < rankImages.Length; i++)
            {
                var r = i < catalog.ranks.Count ? catalog.ranks[i] : null;
                bool has = i <= top, isTop = i == top;
                if (rankImages[i] != null)
                {
                    rankImages[i].gameObject.SetActive(r != null);
                    if (r != null) rankImages[i].sprite = has ? r.full : r.ghost;
                    rankImages[i].color = new Color(1f, 1f, 1f, has ? 1f : 0.85f);
                    rankImages[i].rectTransform.localScale = Vector3.one * (isTop ? 1.12f : 1f);
                }
                if (i < rankShadows.Length && rankShadows[i] != null)
                {
                    rankShadows[i].gameObject.SetActive(r != null && has);
                    if (r != null) rankShadows[i].sprite = r.full;
                    rankShadows[i].rectTransform.localScale = Vector3.one * (isTop ? 1.12f : 1f);
                }
                if (i < rankGlows.Length && rankGlows[i] != null) rankGlows[i].SetActive(isTop);
                if (i < rankNames.Length && rankNames[i] != null)
                {
                    rankNames[i].text = r != null ? r.name : string.Empty;
                    rankNames[i].alpha = has ? 1f : 0.55f;
                }
            }
        }

        /// <summary>Giữ đúng thứ tự danh mục, không sắp lại theo trạng thái.</summary>
        private void RebuildCards()
        {
            if (cardTemplate == null || grid == null) return;
            var list = Area.Listed();
            while (cards.Count < list.Count)
            {
                var card = Instantiate(cardTemplate, grid);
                card.Init(Claim);
                cards.Add(card);
            }
            for (int i = 0; i < cards.Count; i++)
            {
                bool used = i < list.Count && list[i] != null;
                cards[i].gameObject.SetActive(used);
                if (!used) continue;
                cards[i].name = "The_" + list[i].id;
                cards[i].transform.SetSiblingIndex(i + 1);   // sau mẫu
                cards[i].Bind(list[i], catalog.secretIcon);
            }
        }

        // ============================================================
        //  NHẬN THƯỞNG + NGỌC BAY
        // ============================================================

        /// <summary>
        /// Tiếng "keng" nhận huy chương (medal, user chọn 30/11/2026): đồng / bạc / vàng (1 / 2 / 3) cùng file, cao độ
        /// 0,9 / 1,0 / 1,12 như trang Âm thanh.
        /// </summary>
        private static void PlayMedal(int level)
        {
            float pitch = level >= 3 ? 1.12f : level == 2 ? 1f : 0.9f;
            Coinpybara.Audio.AudioService.Play("medal", 0f, 0d, pitch);
        }

        private void Claim(AchievementCard card)
        {
            if (card.Def == null) return;
            var def = card.Def;
            Vector3 src = card.claimButton != null ? card.claimButton.transform.position : card.transform.position;
            AchievementService.Claim(def, amount =>
            {
                if (this == null) return;
                Refresh();   // state đã là bản mới của máy chủ (kể cả khi lỗi: đã tải lại cho khớp)
                if (amount <= 0) return;
                PlayMedal(AchievementService.MedalLevel(def));
                FlyGems(src, amount, 0f);
                Toast("+" + amount + " Ngọc");
            });
        }

        /// <summary>
        /// Nhận mọi bậc đã đạt của mọi thành tựu trong khu đang xem — gửi nhiều lệnh achClaim LẦN LƯỢT (chờ cái trước xong), dừng ở lỗi đầu
        /// tiên. Mỗi thẻ một chùm Ngọc từ nút NHẬN của thẻ đó, nối nhau cách 0,12 s. Thẻ đang nằm ngoài vùng cuộn thì bay từ tâm nút NHẬN TẤT CẢ.
        /// </summary>
        private void ClaimAll()
        {
            var sources = new List<(AchievementDef def, Vector3 pos)>();
            foreach (var card in cards)
                if (card.gameObject.activeSelf && card.Def != null && AchievementService.CanClaim(card.Def))
                    sources.Add((card.Def, ClaimAllSource(card)));
            ClaimAllStep(sources, 0, 0, 0, 0, 0f);
        }

        private void ClaimAllStep(List<(AchievementDef def, Vector3 pos)> list, int i, int sum, int total, int medal, float delay)
        {
            if (this == null) return;
            if (i >= list.Count) { ClaimAllDone(total, medal); return; }
            var (def, pos) = list[i];
            if (!AchievementService.CanClaim(def))
            {
                // Xong thành tựu này (hết bậc nhận được): một chùm Ngọc cho cả số vừa nhận, rồi sang thành tựu kế.
                if (sum > 0)
                {
                    FlyGems(pos, sum, delay);
                    delay += claimAllStagger;
                    medal = Mathf.Max(medal, AchievementService.MedalLevel(def));
                }
                ClaimAllStep(list, i + 1, 0, total, medal, delay);
                return;
            }
            AchievementService.Claim(def, n =>
            {
                if (this == null) return;
                if (n <= 0)
                {
                    // Lỗi (đã báo): dừng cả lượt, vẫn cho bay phần đã nhận.
                    if (sum > 0)
                    {
                        FlyGems(pos, sum, delay);
                        medal = Mathf.Max(medal, AchievementService.MedalLevel(def));
                    }
                    ClaimAllDone(total, medal);
                    return;
                }
                ClaimAllStep(list, i, sum + n, total + n, medal, delay);
            });
        }

        private void ClaimAllDone(int total, int medal)
        {
            if (total > 0)
            {
                PlayMedal(medal);   // một tiếng cho cả lượt, theo huy chương cao nhất vừa nhận
                Toast("Nhận tất cả: +" + total + " Ngọc");
            }
            Refresh();
        }

        private Vector3 ClaimAllSource(AchievementCard card)
        {
            var btn = card.claimButton != null ? (RectTransform)card.claimButton.transform : (RectTransform)card.transform;
            Vector3 pos = btn.position;
            var viewport = gridScroll != null ? gridScroll.viewport : null;
            if (viewport == null) return pos;
            Vector2 local = viewport.InverseTransformPoint(pos);
            return viewport.rect.Contains(local) || claimAllButton == null ? pos : claimAllButton.transform.position;
        }

        private void FlyGems(Vector3 src, int amount, float delay)
        {
            if (gems == null)
            {
                shownNgoc += amount;
                if (ngocText != null) ngocText.text = ShopText.Money(shownNgoc);
                return;
            }
            gems.Fly(src, amount, delay, (part, last) =>
            {
                shownNgoc += part;   // đếm tăng dần theo từng viên
                if (ngocText != null) ngocText.text = ShopText.Money(shownNgoc);
            });
        }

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
