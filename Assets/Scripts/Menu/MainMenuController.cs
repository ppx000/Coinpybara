using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Coinpybara.Tutorial;

namespace Coinpybara.Menu
{
    /// <summary>
    /// Màn hình chính: Chế độ Thường · Hướng dẫn, khung người chơi (tiến độ Hướng dẫn hoặc danh hiệu),
    /// thẻ "Màn tiếp theo", và sau khi xong Hướng dẫn thì thêm Xếp hạng · Cửa hàng. Các nút chưa có
    /// tính năng (Cài đặt, Hộp thư, Thành tựu, Nhiệm vụ, Nhân vật, Kho đồ) chỉ báo "sắp ra mắt".
    /// Nút Hướng dẫn mở bảng chọn 10 màn.
    ///
    /// Scene dựng bằng menu Coinpybara ▸ Dựng dữ liệu Hướng dẫn — đừng kéo thả tay.
    /// </summary>
    public class MainMenuController : MonoBehaviour
    {
        [System.Serializable]
        private struct ComingSoonButton
        {
            public Button button;
            public string label;
        }

        [SerializeField] private TutorialCatalog catalog;

        [Header("Man hinh chinh")]
        [SerializeField] private GameObject mainPanel;
        [SerializeField] private Button normalButton;
        [SerializeField] private Button tutorialButton;
        [SerializeField] private Button rankingButton;
        [SerializeField] private Button shopButton;
        [SerializeField] private TextMeshProUGUI quytText;
        [SerializeField] private TextMeshProUGUI toastText;

        [Header("Nut Huong dan")]
        [Tooltip("So man da xong / tong so man, goc tren nut Huong dan")]
        [SerializeField] private TextMeshProUGUI tutorialBadgeText;
        [Tooltip("Nut Huong dan gian het hang khi Xep hang con khoa")]
        [SerializeField] private float tutorialHalfWidth = 257f;
        [SerializeField] private float tutorialFullWidth = 532f;
        [Tooltip("Anh nut Huong dan khi Xep hang da mo (rong tutorialHalfWidth)")]
        [SerializeField] private Sprite tutorialSprite;
        [Tooltip("Anh nut Huong dan khi Xep hang con khoa (rong tutorialFullWidth)")]
        [SerializeField] private Sprite tutorialWideSprite;

        [Header("Khung nguoi choi")]
        [SerializeField] private GameObject titleBadge;
        [SerializeField] private GameObject progressGroup;
        [Tooltip("Thanh vang trong thanh tien do - script keo anchorMax.x theo ti le man da xong")]
        [SerializeField] private RectTransform progressFill;
        [SerializeField] private TextMeshProUGUI progressText;
        [Tooltip("{0} = so man da xong / tong so man")]
        [SerializeField] private string progressFormat = "Hướng dẫn {0}";

        [Header("The man tiep theo")]
        [SerializeField] private GameObject nextLevelCard;
        [SerializeField] private TextMeshProUGUI nextLevelLabel;
        [SerializeField] private TextMeshProUGUI nextLevelTitle;
        [SerializeField] private TextMeshProUGUI nextLevelReward;
        [SerializeField] private Button nextLevelButton;

        [Header("Kho do")]
        [SerializeField] private GameObject inventoryBadge;
        [SerializeField] private TextMeshProUGUI inventoryBadgeText;

        [Header("Nut chua co tinh nang")]
        [SerializeField] private ComingSoonButton[] comingSoonButtons;

        [Header("Bang chon man")]
        [SerializeField] private GameObject levelPanel;
        [SerializeField] private RectTransform levelGrid;
        [SerializeField] private TutorialLevelCard cardTemplate;
        [SerializeField] private Button backButton;
        [SerializeField] private TextMeshProUGUI levelQuytText;

        [SerializeField] private float toastSeconds = 2f;

        private readonly List<TutorialLevelCard> cards = new List<TutorialLevelCard>();
        private Coroutine toastRoutine;
        private TutorialLevelData nextLevel;

        private void Awake()
        {
            Time.timeScale = 1f;
            // Đã qua màn hình chính thì "Test Level" trên TutorialManager không còn tác dụng —
            // bấm Chế độ Thường là phải ra ván thường.
            TutorialManager.LaunchedFromMenu = true;
        }

        private void Start()
        {
            if (normalButton != null) normalButton.onClick.AddListener(PlayNormal);
            if (tutorialButton != null) tutorialButton.onClick.AddListener(() => ShowLevels(true));
            if (backButton != null) backButton.onClick.AddListener(() => ShowLevels(false));
            if (rankingButton != null) rankingButton.onClick.AddListener(() => Toast("Xếp hạng — sắp ra mắt!"));
            if (shopButton != null) shopButton.onClick.AddListener(() => Toast("Cửa hàng — sắp ra mắt!"));
            if (nextLevelButton != null) nextLevelButton.onClick.AddListener(() => { if (nextLevel != null) PlayTutorial(nextLevel); });

            if (comingSoonButtons != null)
                foreach (var c in comingSoonButtons)
                {
                    if (c.button == null) continue;
                    string msg = $"{c.label} — sắp ra mắt!";
                    c.button.onClick.AddListener(() => Toast(msg));
                }

            if (cardTemplate != null) cardTemplate.gameObject.SetActive(false);
            if (toastText != null) toastText.gameObject.SetActive(false);

            // Vừa thoát từ một màn hướng dẫn → mở luôn bảng chọn màn, đỡ phải bấm lại.
            bool backFromTutorial = TutorialManager.ReturnToLevelSelect;
            TutorialManager.ReturnToLevelSelect = false;

            Refresh();
            ShowLevels(backFromTutorial);
        }

        private void Refresh()
        {
            // Khung Quýt đã có icon quả quýt → chỉ ghi số, chấm ngăn hàng nghìn kiểu Việt (12.500).
            string amount = PlayerProfile.Quyt.ToString("#,0", System.Globalization.CultureInfo.InvariantCulture).Replace(',', '.');
            if (quytText != null) quytText.text = amount;
            if (levelQuytText != null) levelQuytText.text = $"Quýt: <b>{amount}</b>";

            bool rankingOpen = PlayerProfile.IsFeatureUnlocked(PlayerProfile.FeatureRanking);
            bool shopOpen = PlayerProfile.IsFeatureUnlocked(PlayerProfile.FeatureShop);
            if (rankingButton != null) rankingButton.gameObject.SetActive(rankingOpen);
            if (shopButton != null) shopButton.gameObject.SetActive(shopOpen);

            // Xếp hạng còn khoá thì nút Hướng dẫn lấp chỗ trống: đổi sang ảnh rộng riêng, không kéo giãn ảnh hẹp.
            if (tutorialButton != null)
            {
                var rt = (RectTransform)tutorialButton.transform;
                rt.sizeDelta = new Vector2(rankingOpen ? tutorialHalfWidth : tutorialFullWidth, rt.sizeDelta.y);
                tutorialButton.image.sprite = rankingOpen ? tutorialSprite : tutorialWideSprite;
            }

            RefreshProgress(shopOpen);

            int items = PlayerProfile.CollectibleItemCount();
            if (inventoryBadge != null) inventoryBadge.SetActive(items > 0);
            if (inventoryBadgeText != null) inventoryBadgeText.text = items.ToString();

            BuildCards();
        }

        /// <summary>Tiến độ Hướng dẫn: thanh tiến độ, số trên nút Hướng dẫn, danh hiệu và thẻ màn kế.</summary>
        private void RefreshProgress(bool shopOpen)
        {
            int total = 0, done = 0;
            nextLevel = null;
            if (catalog != null)
                foreach (var level in catalog.levels)
                {
                    if (level == null) continue;
                    total++;
                    if (PlayerProfile.IsLevelCompleted(level.levelIndex)) done++;
                    else if (nextLevel == null) nextLevel = level;
                }

            string count = $"{done}/{total}";
            if (tutorialBadgeText != null) tutorialBadgeText.text = count;
            if (progressText != null) progressText.text = string.Format(progressFormat, count);
            if (progressFill != null)
            {
                // Thanh bo tròn hai đầu: 0 màn thì ẩn hẳn, đỡ hiện một mẩu méo.
                progressFill.gameObject.SetActive(done > 0);
                progressFill.anchorMax = new Vector2(total > 0 ? (float)done / total : 0f, progressFill.anchorMax.y);
            }

            bool graduated = PlayerProfile.HasItem(PlayerProfile.TitleGraduate);
            if (titleBadge != null) titleBadge.SetActive(graduated);
            if (progressGroup != null) progressGroup.SetActive(!graduated && total > 0);

            // Thẻ màn kế nằm cùng chỗ với nút Cửa hàng — Cửa hàng mở rồi thì nhường chỗ.
            bool showNext = nextLevel != null && !shopOpen;
            if (nextLevelCard != null) nextLevelCard.SetActive(showNext);
            if (!showNext) return;

            if (nextLevelLabel != null) nextLevelLabel.text = $"Màn tiếp theo · {nextLevel.levelIndex}";
            if (nextLevelTitle != null) nextLevelTitle.text = nextLevel.title;
            if (nextLevelReward != null) nextLevelReward.text = RewardText(nextLevel.reward);
        }

        private static string RewardText(TutorialReward reward)
        {
            if (reward == null) return string.Empty;
            var parts = new List<string>();
            if (reward.quyt > 0) parts.Add($"+{reward.quyt} Quýt");
            if (!string.IsNullOrEmpty(reward.unlockItemId)) parts.Add(PlayerProfile.DisplayName(reward.unlockItemId));
            return string.Join(" · ", parts);
        }

        private void BuildCards()
        {
            if (catalog == null || cardTemplate == null || levelGrid == null) return;

            foreach (var c in cards) if (c != null) Destroy(c.gameObject);
            cards.Clear();

            foreach (var level in catalog.levels)
            {
                if (level == null) continue;
                var card = Instantiate(cardTemplate, levelGrid);
                card.name = $"Card_Level_{level.levelIndex:00}";
                card.gameObject.SetActive(true);
                card.Bind(level, PlayTutorial);
                cards.Add(card);
            }
        }

        private void ShowLevels(bool show)
        {
            if (mainPanel != null) mainPanel.SetActive(!show);
            if (levelPanel != null) levelPanel.SetActive(show);
        }

        private void PlayNormal()
        {
            TutorialManager.PendingLevelIndex = -1;
            SceneManager.LoadScene(GameplayScene());
        }

        private void PlayTutorial(TutorialLevelData level)
        {
            if (!PlayerProfile.IsLevelUnlocked(level.levelIndex)) return;
            TutorialManager.PendingLevelIndex = level.levelIndex;
            SceneManager.LoadScene(GameplayScene());
        }

        private string GameplayScene()
            => (catalog != null && !string.IsNullOrEmpty(catalog.gameplayScene)) ? catalog.gameplayScene : "Gameplay";

        private void Toast(string message)
        {
            if (toastText == null) return;
            if (toastRoutine != null) StopCoroutine(toastRoutine);
            toastRoutine = StartCoroutine(ToastRoutine(message));
        }

        private IEnumerator ToastRoutine(string message)
        {
            toastText.text = message;
            toastText.gameObject.SetActive(true);
            yield return new WaitForSecondsRealtime(toastSeconds);
            toastText.gameObject.SetActive(false);
            toastRoutine = null;
        }
    }
}
