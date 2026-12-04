using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Coinpybara.Net;
using Coinpybara.Shop;
using Coinpybara.Tutorial;
using Coinpybara.UI;

namespace Coinpybara.Quests
{
    /// <summary>
    /// Pop-up Nhiệm vụ ở màn hình chính (Docs/HANDOFF_Coinpybara_NhiemVu.md, 24/11/2026): tab Hằng ngày (thanh điểm
    /// + 3 hộp quà) và Hành trình (nhận Ngọc), danh sách nhiệm vụ, hiệu ứng Ngọc bay khi nhận.
    /// Dựng bằng Coinpybara ▸ Dựng màn hình chính (QuestPopupBuilder) — đừng chỉnh tay.
    /// Nút ĐI đóng pop-up rồi báo <see cref="GoRequested"/> cho MainMenuController.
    /// </summary>
    public class QuestPopup : MonoBehaviour
    {
        [SerializeField] private QuestCatalog catalog;
        [SerializeField] private GameObject root;
        [SerializeField] private Button closeButton;
        [Tooltip("Lop toi ngoai pop-up — cham la dong")]
        [SerializeField] private Button outsideButton;

        [Header("Ngoc")]
        [SerializeField] private TextMeshProUGUI ngocText;
        [SerializeField] private GemFlyView gems;

        [Header("Tab: Hang ngay / Hanh trinh")]
        [SerializeField] private Button[] tabButtons = new Button[2];
        [SerializeField] private Image[] tabBackgrounds = new Image[2];
        [SerializeField] private TextMeshProUGUI[] tabLabels = new TextMeshProUGUI[2];
        [SerializeField] private GameObject[] tabBadges = new GameObject[2];
        [SerializeField] private TextMeshProUGUI[] tabBadgeTexts = new TextMeshProUGUI[2];
        [SerializeField] private Sprite tabOnSprite;
        [SerializeField] private Sprite tabOffSprite;
        [SerializeField] private Material tabOnMaterial;
        [SerializeField] private Material tabOffMaterial;
        [SerializeField] private Color tabOnColor = Color.white;
        [SerializeField] private Color tabOffColor = new Color32(0x1E, 0x3A, 0x5F, 0xFF);

        [Header("O ben phai + NHAN TAT CA")]
        [SerializeField] private GameObject clockIcon;
        [SerializeField] private TextMeshProUGUI pillText;
        [SerializeField] private Button claimAllButton;

        [Header("Hang ngay: diem + hop qua")]
        [SerializeField] private GameObject dailyHeader;
        [SerializeField] private TextMeshProUGUI pointsText;
        [SerializeField] private TextMeshProUGUI pointsMaxText;
        [SerializeField] private RectTransform pointsFill;
        [SerializeField] private Image pointsFillImage;
        [SerializeField] private Sprite barYellow;
        [SerializeField] private Sprite barGreen;
        [Tooltip("Thanh diem chay bao nhieu diem moi giay")]
        [SerializeField] private float barSpeed = 120f;
        [Tooltip("Thanh diem: x trai + be ngang trong khung diem (dat tam hop qua dung moc)")]
        [SerializeField] private float barX = 260f;
        [SerializeField] private float barWidth = 960f;
        [Tooltip("Nhan hop cuoi khong vuot qua mep phai nay")]
        [SerializeField] private float labelRightLimit = 1260f;
        [SerializeField] private QuestChest[] chests = new QuestChest[3];

        [Header("Danh sach")]
        [SerializeField] private ScrollRect listScroll;
        [SerializeField] private RectTransform listContent;
        [SerializeField] private QuestRow rowTemplate;
        [Tooltip("Vi tri y + chieu cao danh sach: Hang ngay / Hanh trinh")]
        [SerializeField] private Vector2 dailyListYH = new Vector2(370f, 458f);
        [SerializeField] private Vector2 journeyListYH = new Vector2(200f, 628f);

        /// <summary>Nút ĐI (pop-up đã đóng).</summary>
        public event Action<QuestGo> GoRequested;
        public event Action Closed;

        public QuestCatalog Catalog => catalog;

        private readonly List<QuestRow> rows = new List<QuestRow>();
        private int tab;
        private int shownNgoc;
        private float shownPoints;
        private static float lastSeenPoints;   // giữa hai lần mở: thanh chạy từ chỗ cũ tới chỗ mới
        private string day;
        private float clockTimer;

        private bool Daily => tab == 0;

        private void Awake()
        {
            if (closeButton != null) closeButton.onClick.AddListener(Close);
            if (outsideButton != null) outsideButton.onClick.AddListener(Close);
            for (int i = 0; i < tabButtons.Length; i++)
            {
                int t = i;
                if (tabButtons[i] != null) tabButtons[i].onClick.AddListener(() => SetTab(t));
            }
            if (claimAllButton != null) claimAllButton.onClick.AddListener(ClaimAll);
            for (int i = 0; i < chests.Length; i++)
            {
                int c = i;
                if (chests[i] != null && chests[i].button != null) chests[i].button.onClick.AddListener(() => OpenChest(c));
            }
            if (rowTemplate != null) rowTemplate.gameObject.SetActive(false);
        }

        public bool IsOpen => root != null && root.activeSelf;

        public void Open()
        {
            if (catalog == null)
            {
                Debug.LogError("[QuestPopup] Chưa gắn QuestCatalog — chạy lại Coinpybara ▸ Dựng màn hình chính.");
                return;
            }
            if (root != null) root.SetActive(true);
            Coinpybara.Analytics.GameAnalytics.Screen("quests");
            // Cấu hình máy chủ (mục tiêu, thưởng, hộp quà): màn hiện ngay bản đang giữ, hỏi ngầm bản mới — có thì vẽ lại (không chặn).
            QuestConfig.Audit(catalog);
            GameConfig.Changed -= OnConfigChanged;
            GameConfig.Changed += OnConfigChanged;
            GameConfig.Refresh();
            day = QuestService.Today;
            shownNgoc = PlayerProfile.Ngoc;
            shownPoints = Mathf.Min(lastSeenPoints, QuestService.Points(catalog));
            SetTab(0);   // luôn mở ở tab Hằng ngày
        }

        public void Close()
        {
            if (gems != null) gems.StopAll();   // số Ngọc đã cộng từ lúc bấm — chỉ dừng hiệu ứng
            GameConfig.Changed -= OnConfigChanged;
            lastSeenPoints = QuestService.Points(catalog);
            if (root != null) root.SetActive(false);
            Closed?.Invoke();
        }

        private void OnDestroy() => GameConfig.Changed -= OnConfigChanged;

        private void OnConfigChanged()
        {
            if (!IsOpen) return;
            QuestConfig.Audit(catalog);
            Refresh();
        }

        private void SetTab(int t)
        {
            tab = t;
            if (listScroll != null) listScroll.verticalNormalizedPosition = 1f;
            Refresh();
        }

        // ============================================================
        //  LÀM MỚI
        // ============================================================

        private void Refresh()
        {
            if (ngocText != null) ngocText.text = ShopText.Money(shownNgoc);

            int ready = QuestService.ReadyChests(catalog);
            int claimable = QuestService.ClaimableJourney(catalog);
            int[] badges = { ready, claimable };
            for (int i = 0; i < tabButtons.Length; i++)
            {
                bool on = i == tab;
                if (i < tabBackgrounds.Length && tabBackgrounds[i] != null) tabBackgrounds[i].sprite = on ? tabOnSprite : tabOffSprite;
                if (i < tabLabels.Length && tabLabels[i] != null)
                {
                    tabLabels[i].fontSharedMaterial = on ? tabOnMaterial : tabOffMaterial;
                    tabLabels[i].color = on ? tabOnColor : tabOffColor;
                }
                if (i < tabBadges.Length && tabBadges[i] != null) tabBadges[i].SetActive(badges[i] > 0);
                if (i < tabBadgeTexts.Length && tabBadgeTexts[i] != null) tabBadgeTexts[i].text = badges[i].ToString();
            }

            if (claimAllButton != null) claimAllButton.gameObject.SetActive(!Daily && claimable >= 2);
            if (clockIcon != null) clockIcon.SetActive(Daily);
            UpdatePill();

            if (dailyHeader != null) dailyHeader.SetActive(Daily);
            if (Daily) RefreshDaily();

            if (listScroll != null)
            {
                var rt = (RectTransform)listScroll.transform;
                var yh = Daily ? dailyListYH : journeyListYH;
                rt.anchoredPosition = new Vector2(rt.anchoredPosition.x, -yh.x);
                rt.sizeDelta = new Vector2(rt.sizeDelta.x, yh.y);
            }
            RebuildRows();
        }

        private void UpdatePill()
        {
            if (pillText == null) return;
            if (Daily)
            {
                var left = QuestService.UntilReset;
                if (left < TimeSpan.Zero) left = TimeSpan.Zero;
                pillText.text = $"Làm mới sau {(int)left.TotalHours:00}:{left.Minutes:00}:{left.Seconds:00}";
            }
            else pillText.text = $"Đã xong {QuestService.ClaimedJourney(catalog)}/{QuestConfig.Journey(catalog).Count}";
        }

        private void RefreshDaily()
        {
            int max = Mathf.Max(1, QuestConfig.DailyPointsMax);
            if (pointsText != null) pointsText.text = QuestService.Points(catalog).ToString();
            if (pointsMaxText != null) pointsMaxText.text = "/" + max;
            for (int i = 0; i < chests.Length; i++)
            {
                var view = chests[i];
                if (view == null) continue;
                var chestDefs = QuestConfig.Chests();
                bool has = i < chestDefs.Count && chestDefs[i] != null;
                view.gameObject.SetActive(has);
                if (view.label != null) view.label.gameObject.SetActive(has);
                if (!has) continue;
                var c = chestDefs[i];
                // Tâm hộp đúng mốc trên thanh; nhãn hộp cuối canh phải để không tràn khung.
                float x = barX + barWidth * Mathf.Clamp01((float)c.points / max);
                var rt = (RectTransform)view.transform;
                rt.anchoredPosition = new Vector2(x - rt.sizeDelta.x * 0.5f, rt.anchoredPosition.y);
                if (view.label != null)
                {
                    float w = view.label.sizeDelta.x;
                    bool right = x + w * 0.5f > labelRightLimit;
                    view.label.anchoredPosition = new Vector2(right ? labelRightLimit - w : x - w * 0.5f, view.label.anchoredPosition.y);
                    var hl = view.label.GetComponent<HorizontalLayoutGroup>();
                    if (hl != null) hl.childAlignment = right ? TextAnchor.MiddleRight : TextAnchor.MiddleCenter;
                }
                if (view.pointsText != null) view.pointsText.text = c.points.ToString();
                if (view.ngocText != null) view.ngocText.text = c.ngoc.ToString();
                view.Bind(QuestService.ChestReady(catalog, c), QuestService.ChestOpened(c));
            }
        }

        /// <summary>Hằng ngày: đang làm → đã xong. Hành trình: nhận được → đang làm → đã nhận.</summary>
        private int Rank(QuestDef q)
        {
            if (Daily) return QuestService.IsDone(q, true) ? 2 : 1;
            if (QuestService.CanClaim(q)) return 0;
            return QuestService.IsClaimed(q) ? 2 : 1;
        }

        private List<QuestDef> Ordered()
        {
            var src = Daily ? QuestConfig.Daily(catalog) : QuestConfig.Journey(catalog);
            var list = new List<QuestDef>();
            for (int rank = 0; rank <= 2; rank++)
                foreach (var q in src) if (q != null && Rank(q) == rank) list.Add(q);
            return list;
        }

        private void RebuildRows()
        {
            if (rowTemplate == null || listContent == null) return;
            var list = Ordered();
            while (rows.Count < list.Count)
            {
                var row = Instantiate(rowTemplate, listContent);
                row.Init(Go, Claim);
                rows.Add(row);
            }
            for (int i = 0; i < rows.Count; i++)
            {
                bool used = i < list.Count;
                rows[i].gameObject.SetActive(used);
                if (!used) continue;
                var q = list[i];
                int r = Rank(q);
                rows[i].name = "Dong_" + q.id;
                rows[i].transform.SetSiblingIndex(i + 1);   // sau mẫu
                rows[i].Bind(q, Daily, QuestService.Progress(q, Daily), !Daily && r == 0, r == 2);
            }
        }

        // ============================================================
        //  NHẬN THƯỞNG + NGỌC BAY
        // ============================================================

        private void Go(QuestRow row)
        {
            var go = row.Quest != null ? row.Quest.go : QuestGo.None;
            if (go == QuestGo.None) return;
            Close();
            GoRequested?.Invoke(go);
        }

        private void Claim(QuestRow row)
        {
            if (row.Quest == null) return;
            Vector3 src = row.claimButton != null ? row.claimButton.transform.position : row.transform.position;
            QuestService.Claim(row.Quest, amount =>
            {
                if (this == null) return;
                Refresh();   // state đã là bản mới của máy chủ (kể cả khi lỗi: đã tải lại cho khớp)
                if (amount > 0) FlyGems(src, amount, 0f);
            });
        }

        private void ClaimAll()
        {
            // Lấy vị trí nút NHẬN của từng dòng trước khi sắp lại danh sách; mỗi dòng một chùm, cách nhau 0,12 s.
            var sources = new List<(QuestDef q, Vector3 pos)>();
            foreach (var row in rows)
                if (row.gameObject.activeSelf && row.Quest != null && QuestService.CanClaim(row.Quest))
                    sources.Add((row.Quest, row.claimButton != null ? row.claimButton.transform.position : row.transform.position));
            ClaimNext(sources, 0);
        }

        /// <summary>NHẬN TẤT CẢ: gửi từng lệnh questClaim LẦN LƯỢT (chờ cái trước xong), dừng ở lỗi đầu tiên; mỗi dòng một chùm Ngọc khi lệnh ok.</summary>
        private void ClaimNext(List<(QuestDef q, Vector3 pos)> list, int i)
        {
            if (i >= list.Count) { Refresh(); return; }
            QuestService.Claim(list[i].q, amount =>
            {
                if (this == null) return;
                if (amount <= 0) { Refresh(); return; }
                FlyGems(list[i].pos, amount, 0f);
                ClaimNext(list, i + 1);
            });
        }

        private void OpenChest(int index)
        {
            var chestDefs = QuestConfig.Chests();
            if (index >= chestDefs.Count) return;
            var view = chests[index];
            Vector3 src = view.body != null ? view.body.position : view.transform.position;
            QuestService.OpenChest(catalog, chestDefs[index], amount =>
            {
                if (this == null) return;
                if (amount <= 0) { Refresh(); return; }
                view.Pop();
            Coinpybara.Audio.AudioService.Play("chest_open");   // mở hộp quà, Ngọc bay ra kêu gem_fly (user chọn 30/11/2026)
                if (gems != null) gems.Sparkle(src);
                Refresh();
                FlyGems(src, amount, 0f);
            });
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

        private void Update()
        {
            if (!IsOpen) return;

            // Thanh điểm chạy dần tới chỗ mới.
            if (Daily && pointsFill != null)
            {
                float target = QuestServicePointsCached();
                shownPoints = Mathf.MoveTowards(shownPoints, target, barSpeed * Time.unscaledDeltaTime);
                float k = Mathf.Clamp01(shownPoints / Mathf.Max(1, QuestConfig.DailyPointsMax));
                pointsFill.gameObject.SetActive(k > 0f);
                pointsFill.anchorMax = new Vector2(k, pointsFill.anchorMax.y);
                if (pointsFillImage != null) pointsFillImage.sprite = k >= 1f ? barGreen : barYellow;
            }

            clockTimer -= Time.unscaledDeltaTime;
            if (clockTimer > 0f) return;
            clockTimer = 1f;
            if (QuestService.Today != day)
            {
                day = QuestService.Today;   // qua 0 giờ khi đang mở: làm mới hết
                shownPoints = 0f;
                Refresh();
            }
            else UpdatePill();
        }

        private float cachedPoints;
        private float cachedAt = -1f;

        /// <summary>Điểm hôm nay, đọc lại mỗi 0,5 s (đọc PlayerPrefs mỗi frame thì phí).</summary>
        private float QuestServicePointsCached()
        {
            if (Time.unscaledTime - cachedAt > 0.5f || cachedAt < 0f)
            {
                cachedPoints = QuestService.Points(catalog);
                cachedAt = Time.unscaledTime;
            }
            return cachedPoints;
        }
    }
}
