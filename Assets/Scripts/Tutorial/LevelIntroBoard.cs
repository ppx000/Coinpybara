using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Coinpybara.UI;

namespace Coinpybara.Tutorial
{
    /// <summary>
    /// Bảng mở đầu màn Hướng dẫn (HANDOFF_Coinpybara_ManChonMan, Phần B) — MỘT prefab cho cả 10 màn, đổ dữ liệu từ
    /// <see cref="TutorialLevelData.intro"/>. Gốc prefab là Canvas riêng (Screen Space - Overlay, sort <see cref="SortOrder"/>) nên hiện được
    /// cả ở màn chọn màn lẫn trên sân ván đấu, đè mọi UI ván (lớp Hướng dẫn 640–650, Cài đặt trong ván 610, khay 620) và chặn chạm phía dưới.
    /// Prefab dựng bằng menu Coinpybara ▸ Dựng bảng mở đầu màn — đừng kéo thả tay. Màu nền / bóng / chữ đổi theo
    /// <see cref="TutorialTheme.For"/>: prefab mang sẵn đủ 6 bộ (ảnh nền + hai vật liệu viền chữ), Show chọn bộ theo tên.
    /// </summary>
    public class LevelIntroBoard : MonoBehaviour
    {
        /// <summary>Đường dẫn prefab trong Resources.</summary>
        public const string ResourcePath = "Tutorial/LevelIntroBoard";

        /// <summary>Trên lớp Hướng dẫn (640 + kết quả 650), dưới lớp chờ máy chủ (890) và hộp báo (900).</summary>
        public const int SortOrder = 700;

        private const float FadeSeconds = 0.2f;
        private const float RaySecondsPerTurn = 40f;   // mockup: tia toả quay 360° trong 40 s
        private const float BadgeMaxWidth = 520f;      // cột trái của hàng 3
        private const int LevelCount = 10;             // "n/10" của thanh tiến độ (mockup)

        // ============================================================
        //  THAM CHIẾU DO LevelIntroBoardBuilder GHI
        // ============================================================

        [Serializable]
        public class ThemeArt
        {
            [Tooltip("Khớp TutorialTheme.name")] public string themeName;
            public Sprite background;
            [Tooltip("Viền chữ nhỏ (nhãn MÀN, hai ý, n/10) theo màu đậm của bộ màu")] public Material outlineThin;
            [Tooltip("Viền chữ tiêu đề")] public Material outlineThick;
        }

        [Serializable]
        public class PointRow
        {
            public GameObject root;
            public Image icon;
            [Tooltip("Bóng 0 2px 0 rgba(0,0,0,.2) của icon — cùng ảnh, tô đen")] public Image iconShadow;
            public GameObject goldRing;
            public TMP_Text text;
        }

        [Serializable]
        public class CardSlot
        {
            public RectTransform root;
            public Image face;
        }

        [Serializable]
        public class RewardItem
        {
            public GameObject root;
            public Image icon;
            public TMP_Text text;
        }

        public Canvas canvas;
        public CanvasGroup group;
        public ThemeArt[] themes;

        [Header("Nền")]
        public Image background;
        public RectTransform rays;

        [Header("Tô màu theo bộ màu")]
        [Tooltip("Đế đặc dưới nút / thẻ / huy hiệu (bóng 0 4px 0 <màu đậm>)")] public Image[] darkTints;
        [Tooltip("Mũi tên ←, vòng ngắm, mũi tên giữa hai thẻ (màu chữ-nút)")] public Graphic[] accentTints;
        [Tooltip("Chữ trắng viền mảnh theo màu đậm")] public TMP_Text[] thinOutlineTexts;

        [Header("Chữ")]
        public TMP_Text levelLabel;
        public TMP_Text titleText;
        public TMP_Text goalText;
        public TMP_Text progressText;
        public TMP_Text startLabel;

        [Header("Thanh tiến độ")]
        public RectTransform progressFill;
        public float progressTrackWidth = 296f;
        public float progressFillHeight = 14f;

        [Header("Nút")]
        public Button backButton;
        public Button startButton;

        [Header("Hai ý")]
        public PointRow[] points;

        [Header("Khung kính")]
        public CardSlot[] cardSlots;
        public RectTransform revealArrow;

        [Header("Huy hiệu thưởng")]
        public RectTransform badge;
        public CanvasGroup badgeGroup;
        public RewardItem[] rewards;

        // ============================================================
        //  TẠO
        // ============================================================

        /// <summary>Tạo bảng từ prefab, đặt vào <paramref name="scene"/> (scene màn chọn màn tải chồng phải tự giữ bảng của nó).
        /// Thiếu prefab → LogError, trả null.</summary>
        public static LevelIntroBoard Spawn(Scene scene)
        {
            var prefab = Resources.Load<LevelIntroBoard>(ResourcePath);
            if (prefab == null)
            {
                Debug.LogError($"[Hướng dẫn] Không có prefab Resources/{ResourcePath} — chạy menu Coinpybara ▸ Dựng bảng mở đầu màn.");
                return null;
            }
            var board = Instantiate(prefab);
            board.name = "LevelIntroBoard";
            if (scene.IsValid() && scene.isLoaded) SceneManager.MoveGameObjectToScene(board.gameObject, scene);
            return board;
        }

        /// <summary>Đang hiện (kể cả lúc đang hiện dần / mờ dần).</summary>
        public bool IsOpen { get; private set; }

        private bool closing;
        private bool acted;
        private float rayAngle;
        private Coroutine fade;
        private Action onStart, onBack;

        private void Awake()
        {
            if (canvas != null) canvas.enabled = false;   // chưa Show thì không vẽ, không chặn chạm
            if (startButton != null) startButton.onClick.AddListener(() => Act(onStart));
            if (backButton != null) backButton.onClick.AddListener(() => Act(onBack));
        }

        /// <summary>Mỗi lần mở chỉ nhận MỘT cú bấm (BẮT ĐẦU hoặc ←) — bấm đúp không gọi hai lần.</summary>
        private void Act(Action a)
        {
            if (!IsOpen || closing || acted) return;
            acted = true;
            a?.Invoke();
        }

        // ============================================================
        //  HIỆN / ẨN
        // ============================================================

        /// <summary>
        /// Hiện bảng của <paramref name="level"/>. <paramref name="showBack"/> = false ở màn bắt buộc (không có nút ←).
        /// <paramref name="fadeIn"/>: nội dung hiện dần (~0,2 s) — dùng sau hiệu ứng thẻ phóng to; false = hiện ngay.
        /// Thiếu dữ liệu của màn → LogError, bảng không mở.
        /// </summary>
        public void Show(TutorialLevelData level, bool showBack, Action onStart, Action onBack, bool fadeIn)
        {
            var info = level != null ? level.intro : null;
            if (info == null || string.IsNullOrWhiteSpace(info.goal) || info.points == null || info.points.Count < points.Length
                || info.cards == null || info.cards.Count == 0 || info.rewards == null || info.rewards.Count == 0)
            {
                Debug.LogError($"[Hướng dẫn] Màn {(level != null ? level.levelIndex : 0)} chưa có đủ nội dung bảng mở đầu " +
                               "(mục tiêu, 2 ý, ảnh thẻ, phần thưởng) — chạy menu Coinpybara ▸ Dựng dữ liệu Hướng dẫn.");
                return;
            }
            if (info.rewards.Count > rewards.Length)
            {
                Debug.LogError($"[Hướng dẫn] Màn {level.levelIndex}: bảng chỉ chứa tối đa {rewards.Length} mục thưởng, màn có {info.rewards.Count}.");
                return;
            }

            TutorialTheme theme;
            try { theme = TutorialTheme.For(level.levelIndex); }
            catch (ArgumentOutOfRangeException e)
            {
                Debug.LogError(e.Message);
                return;
            }
            ThemeArt art = null;
            foreach (var t in themes) if (t != null && t.themeName == theme.name) { art = t; break; }
            if (art == null)
            {
                Debug.LogError($"[Hướng dẫn] Prefab bảng mở đầu không có bộ màu '{theme.name}' — chạy lại menu Coinpybara ▸ Dựng bảng mở đầu màn.");
                return;
            }

            if (fade != null) { StopCoroutine(fade); fade = null; }
            this.onStart = onStart;
            this.onBack = onBack;
            closing = false;
            acted = false;
            IsOpen = true;
            canvas.enabled = true;
            group.interactable = true;
            group.blocksRaycasts = true;

            ApplyTheme(theme, art);
            FillText(level, info);
            backButton.gameObject.SetActive(showBack);
            ArrangeCards(level, info);
            FillRewards(level, info);

            if (fadeIn) fade = StartCoroutine(Fade(0f, 1f, null));
            else group.alpha = 1f;
        }

        /// <summary>
        /// Ẩn bảng; <paramref name="fadeOut"/> = mờ dần (~0,2 s). <paramref name="done"/> gọi khi đã ẩn xong. Bảng vẫn tính là
        /// <see cref="IsOpen"/> cho tới lúc đó, nhưng không nhận thêm cú chạm. Gọi lúc đang ẩn rồi thì bỏ qua (done của lần đầu vẫn chạy).
        /// </summary>
        public void Hide(bool fadeOut, Action done)
        {
            if (!IsOpen) { done?.Invoke(); return; }
            if (closing) return;
            closing = true;
            group.interactable = false;
            group.blocksRaycasts = false;
            if (fade != null) { StopCoroutine(fade); fade = null; }

            if (!fadeOut || !isActiveAndEnabled) { Close(done); return; }
            fade = StartCoroutine(Fade(group.alpha, 0f, () => Close(done)));
        }

        private void Close(Action done)
        {
            fade = null;
            group.alpha = 0f;
            canvas.enabled = false;
            IsOpen = false;
            closing = false;
            done?.Invoke();
        }

        private IEnumerator Fade(float from, float to, Action done)
        {
            group.alpha = from;
            for (float t = 0f; t < FadeSeconds; t += Time.unscaledDeltaTime)
            {
                group.alpha = Mathf.Lerp(from, to, t / FadeSeconds);
                yield return null;
            }
            group.alpha = to;
            fade = null;
            done?.Invoke();
        }

        private void Update()
        {
            if (!IsOpen || rays == null) return;
            // Tia toả quay chỉ ở Chất lượng Cao; mức khác đứng yên ở góc ban đầu (user chốt 08/12/2026).
            rayAngle = MotionLevel.BackgroundMoves ? (rayAngle - 360f / RaySecondsPerTurn * Time.unscaledDeltaTime) % 360f : 0f;
            rays.localRotation = Quaternion.Euler(0f, 0f, rayAngle);
        }

        // ============================================================
        //  ĐỔ DỮ LIỆU
        // ============================================================

        private void ApplyTheme(TutorialTheme theme, ThemeArt art)
        {
            background.sprite = art.background;
            foreach (var d in darkTints) d.color = theme.dark;
            foreach (var a in accentTints) a.color = theme.accent;
            startLabel.color = theme.accent;
            foreach (var t in thinOutlineTexts) t.fontSharedMaterial = art.outlineThin;
            titleText.fontSharedMaterial = art.outlineThick;
        }

        private void FillText(TutorialLevelData level, LevelIntroInfo info)
        {
            int n = level.levelIndex;
            levelLabel.text = $"MÀN {n}";
            titleText.text = level.title;
            goalText.text = info.goal;
            progressText.text = $"{n}/{LevelCount}";
            progressFill.sizeDelta = new Vector2(progressTrackWidth * Mathf.Clamp01(n / (float)LevelCount), progressFillHeight);

            for (int i = 0; i < points.Length; i++)
            {
                var row = points[i];
                var p = info.points[i];
                row.text.text = p.text;
                row.icon.sprite = p.icon;
                row.iconShadow.sprite = p.icon;
                row.goldRing.SetActive(p.iconInGoldCircle);
                // Mockup: icon thường tối đa 40×40; icon trong vòng vàng 16×21 giữa vòng 38.
                var rt = row.icon.rectTransform;
                var shadow = row.iconShadow.rectTransform;
                Vector2 size = p.iconInGoldCircle ? new Vector2(16f, 21f) : new Vector2(40f, 40f);
                rt.sizeDelta = size;
                shadow.sizeDelta = size;
            }
        }

        private void FillRewards(TutorialLevelData level, LevelIntroInfo info)
        {
            for (int i = 0; i < rewards.Length; i++)
            {
                var item = rewards[i];
                bool on = i < info.rewards.Count;
                item.root.SetActive(on);
                if (!on) continue;
                item.icon.sprite = info.rewards[i].icon;
                item.text.text = LevelIntroInfo.Resolve(info.rewards[i].text, level.levelIndex);
            }

            // Màn đã thắng: chơi lại không thưởng nữa (user chốt 08/12/2026) → huy hiệu chỉ mờ, không thêm chữ "Đã nhận" (user bỏ 08/12).
            bool done = PlayerProfile.IsLevelCompleted(level.levelIndex);
            badgeGroup.alpha = done ? 0.5f : 1f;

            // Huy hiệu co theo nội dung (HorizontalLayoutGroup + ContentSizeFitter); vượt cột trái 520 thì thu nhỏ vừa cột.
            badge.localScale = Vector3.one;
            LayoutRebuilder.ForceRebuildLayoutImmediate(badge);
            float w = badge.rect.width;
            if (w > BadgeMaxWidth) badge.localScale = new Vector3(BadgeMaxWidth / w, BadgeMaxWidth / w, 1f);
        }

        // ============================================================
        //  ẢNH THẺ TRONG KHUNG KÍNH
        // ============================================================

        // Xếp theo số lá (mục 10.6 + số của 10 board): 1 lá cao 236 · 2 lá 230 cách 18 xoay ±4 · 3 lá 222 cách 12 xoay −5/0/5 ·
        // 4 lá 210 đè −28 xoay −8/−3/3/8 · 5 lá 196 đè −42 xoay −10..10. Reveal (úp → mũi tên → mở): cao 230, cách 14, không xoay.
        private static bool FanRule(int count, out float height, out float gap, out float[] rotate)
        {
            switch (count)
            {
                case 1: height = 236f; gap = 0f;   rotate = new[] { 0f }; return true;
                case 2: height = 230f; gap = 18f;  rotate = new[] { -4f, 4f }; return true;
                case 3: height = 222f; gap = 12f;  rotate = new[] { -5f, 0f, 5f }; return true;
                case 4: height = 210f; gap = -28f; rotate = new[] { -8f, -3f, 3f, 8f }; return true;
                case 5: height = 196f; gap = -42f; rotate = new[] { -10f, -5f, 0f, 5f, 10f }; return true;
                default: height = gap = 0f; rotate = null; return false;
            }
        }

        private const float RevealHeight = 230f, RevealGap = 14f, RevealArrowSize = 44f;

        private void ArrangeCards(TutorialLevelData level, LevelIntroInfo info)
        {
            foreach (var s in cardSlots) s.root.gameObject.SetActive(false);
            revealArrow.gameObject.SetActive(false);

            int n = info.cards.Count;
            bool reveal = info.cardLayout == LevelIntroCardLayout.Reveal;
            float height, gap;
            float[] rotate;
            if (reveal)
            {
                if (n != 2)
                {
                    Debug.LogError($"[Hướng dẫn] Màn {level.levelIndex}: kiểu Reveal cần đúng 2 ảnh (úp, mở), màn có {n}.");
                    return;
                }
                height = RevealHeight; gap = RevealGap; rotate = new[] { 0f, 0f };
            }
            else if (!FanRule(n, out height, out gap, out rotate) || n > cardSlots.Length)
            {
                Debug.LogError($"[Hướng dẫn] Màn {level.levelIndex}: bảng xếp được 1–{cardSlots.Length} lá thẻ, màn có {n}.");
                return;
            }

            var sprites = new Sprite[n];
            var widths = new float[n];
            for (int i = 0; i < n; i++)
            {
                sprites[i] = LevelIntroInfo.CardSprite(info.cards[i]);
                if (sprites[i] == null) return;   // CardSprite đã báo lỗi
                widths[i] = height * sprites[i].rect.width / sprites[i].rect.height;
            }

            // Chiều ngang cả hàng, rồi đặt từng lá từ mép trái (hàng canh giữa khung kính). Slot xếp sẵn theo thứ tự trong prefab:
            // lá sau vẽ đè lá trước như thứ tự DOM của mockup.
            float total = 0f;
            for (int i = 0; i < n; i++) total += widths[i];
            total += gap * (n - 1);
            if (reveal) total = widths[0] + RevealGap + RevealArrowSize + RevealGap + widths[1];

            float x = -total * 0.5f;
            for (int i = 0; i < n; i++)
            {
                var slot = cardSlots[i];
                slot.root.gameObject.SetActive(true);
                slot.face.sprite = sprites[i];
                slot.root.sizeDelta = new Vector2(widths[i], height);
                slot.root.anchoredPosition = new Vector2(x + widths[i] * 0.5f, 0f);
                slot.root.localRotation = Quaternion.Euler(0f, 0f, -rotate[i]);   // CSS rotate dương = chiều kim đồng hồ
                x += widths[i] + (reveal ? RevealGap + RevealArrowSize + RevealGap : gap);
                if (reveal && i == 0)
                {
                    revealArrow.gameObject.SetActive(true);
                    revealArrow.anchoredPosition = new Vector2(x - RevealGap - RevealArrowSize * 0.5f, 0f);
                }
            }
        }
    }
}
