using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Coinpybara.Tutorial;
using Coinpybara.UI;

namespace Coinpybara.TutorialSelect
{
    /// <summary>
    /// Màn chọn màn Hướng dẫn (bàn giao Màn chọn màn, Phần A, phương án B7): băng thẻ cuộn ngang với thẻ ở tâm phóng to, vuốt hoặc bấm
    /// trước / sau để đổi thẻ, chấm phân trang, mốc "Bạn đang ở đây" bám theo thẻ đang tới, ví Quýt, và chuyển cảnh thẻ → bảng mở đầu màn.
    ///
    /// Toàn bộ bố cục tính theo đơn vị khung 1200×540 của mockup; bố cục từng thẻ ở <see cref="TutorialSelectCard"/>.
    /// Vị trí băng là một số thực <c>pos</c> (0 = thẻ đầu ở tâm): kéo theo ngón, thả thì lò xo bắt về thẻ gần nhất.
    /// Dựng bằng Coinpybara ▸ Dựng màn Chọn màn — đừng kéo thả tay.
    /// </summary>
    public class TutorialSelectController : MonoBehaviour
    {
        // Ba cỡ thẻ theo khoảng cách tới tâm (mục 3.1) và khoảng cách giữa các thẻ (mục 2.3).
        private const float Gap = 24f;
        /// <summary>Khoảng cách tâm–tâm giữa thẻ ở tâm và thẻ kế (= (244+188)/2 + 24): vuốt bao nhiêu đơn vị khung thì băng trôi một thẻ.</summary>
        private const float Step = 240f;
        private const float OpenSeconds = 0.35f;
        private const float CloseSeconds = 0.3f;
        /// <summary>Thời gian lò xo bắt về thẻ gần nhất.</summary>
        private const float SettleSeconds = 0.14f;

        // Mốc "Bạn đang ở đây": lệch so với tâm thẻ đang tới cỡ lớn (244×290), trục y hướng LÊN (mockup 676,86 → +108, +149).
        private static readonly Vector2 MascotOffset = new Vector2(108f, 149f);

        [SerializeField] private TutorialCatalog catalog;
        [SerializeField] private string menuScene = "MainMenu";
        [SerializeField] private string loadingScene = "Loading";

        [Header("Thanh đầu")]
        [SerializeField] private Button backButton;
        [SerializeField] private TextMeshProUGUI walletText;

        [Header("Băng thẻ")]
        [SerializeField] private RectTransform band;
        [SerializeField] private TutorialSelectCard[] cards;
        [SerializeField] private RectTransform mascot;
        [SerializeField] private CanvasGroup mascotGroup;

        [Header("Phân trang")]
        [SerializeField] private Button prevButton;
        [SerializeField] private Button nextButton;
        [SerializeField] private CanvasGroup prevGroup;
        [SerializeField] private CanvasGroup nextGroup;
        [SerializeField] private RectTransform[] dots;
        [Tooltip("Hình tô của từng chấm (trắng đặc hoặc trắng .35) và quầng 3 px quanh chấm đang ở tâm.")]
        [SerializeField] private Image[] dotFills;
        [SerializeField] private Image[] dotHalos;
        [Tooltip("x (khung mockup, tính từ mép trái thanh phân trang) của chấm đầu tiên.")]
        [SerializeField] private float dotsLeft = 429f;

        [Header("Chuyển cảnh thẻ → bảng mở đầu")]
        [Tooltip("Bản sao nền thẻ phóng ra phủ kín màn (con của Canvas, ngoài khung).")]
        [SerializeField] private RectTransform transition;
        [SerializeField] private Image transitionBody;

        private float pos;
        private float posVel;
        private int target;
        private bool dragging;
        private float lastDragX;
        private float lastDragTime;
        private float dragSpeed;     // đơn vị khung / giây, dương = ngón sang phải
        private int currentIndex = -1;
        private bool busy;
        private LevelIntroBoard board;

        private float[] widths, heights, centers;

        private int Count => cards != null ? cards.Length : 0;

        // ============================================================
        //  VÒNG ĐỜI
        // ============================================================

        private void Start()
        {
            if (catalog == null || Count == 0)
            {
                Debug.LogError("[TutorialSelect] Thiếu catalog hoặc thẻ — chạy Coinpybara ▸ Dựng màn Chọn màn.");
                enabled = false;
                return;
            }
            Coinpybara.Analytics.GameAnalytics.Screen("tutorial_select");

            widths = new float[Count];
            heights = new float[Count];
            centers = new float[Count];

            if (backButton != null) backButton.onClick.AddListener(Back);
            if (prevButton != null) prevButton.onClick.AddListener(() => Move(-1));
            if (nextButton != null) nextButton.onClick.AddListener(() => Move(1));
            foreach (var c in cards)
            {
                c.Tapped += OnCardTapped;
                c.StartPressed += OnCardStart;
            }
            if (transition != null) transition.gameObject.SetActive(false);
            Coinpybara.Account.ServerState.ProfileChanged += Refresh;

            Refresh();
            // Mở màn: chọn sẵn thẻ đang tới ở tâm; xong cả mười thì màn cuối.
            target = currentIndex >= 0 ? currentIndex : Count - 1;
            pos = target;
            Layout(Time.unscaledTime);
        }

        private void OnDestroy()
        {
            Coinpybara.Account.ServerState.ProfileChanged -= Refresh;
        }

        private void Update()
        {
            if (!dragging)
            {
                pos = Mathf.SmoothDamp(pos, target, ref posVel, SettleSeconds, Mathf.Infinity, Time.unscaledDeltaTime);
                if (Mathf.Abs(pos - target) < 0.0005f && Mathf.Abs(posVel) < 0.01f)
                {
                    pos = target;
                    posVel = 0f;
                }
            }
            Layout(Time.unscaledTime);
        }

        // ============================================================
        //  DỮ LIỆU: trạng thái thẻ, ví, chấm
        // ============================================================

        private void Refresh()
        {
            if (walletText != null)
                walletText.text = PlayerProfile.Quyt.ToString("#,0", System.Globalization.CultureInfo.InvariantCulture).Replace(',', '.');

            // Đang tới = màn mở khoá chưa xong có số nhỏ nhất (duy nhất).
            currentIndex = -1;
            for (int i = 0; i < Count; i++)
            {
                int n = cards[i].LevelIndex;
                if (!PlayerProfile.IsLevelCompleted(n) && PlayerProfile.IsLevelUnlocked(n)) { currentIndex = i; break; }
            }
            for (int i = 0; i < Count; i++)
            {
                int n = cards[i].LevelIndex;
                CardStatus s = PlayerProfile.IsLevelCompleted(n) ? CardStatus.Done
                             : i == currentIndex ? CardStatus.Current
                             : PlayerProfile.IsLevelUnlocked(n) ? CardStatus.Open
                             : CardStatus.Locked;
                cards[i].SetStatus(s);
            }
        }

        /// <summary>Lưu scene ở trạng thái như mockup (builder gọi): màn <paramref name="current"/> đang tới, các màn trước đã xong, các màn sau khoá.</summary>
        public void EditorPreview(int current)
        {
            widths = new float[Count];
            heights = new float[Count];
            centers = new float[Count];
            currentIndex = current;
            for (int i = 0; i < Count; i++)
                cards[i].SetStatus(i < current ? CardStatus.Done : i == current ? CardStatus.Current : CardStatus.Locked, resolveReward: false);
            pos = target = current;
            Layout(0f);
        }

        // ============================================================
        //  BỐ CỤC BĂNG THẺ
        // ============================================================

        private static float SizeAt(float ad, float large, float mid, float small)
        {
            if (ad <= 1f) return Mathf.Lerp(large, mid, ad);
            if (ad <= 2f) return Mathf.Lerp(mid, small, ad - 1f);
            return small;
        }

        private void Layout(float time)
        {
            int n = Count;
            for (int i = 0; i < n; i++)
            {
                float ad = Mathf.Abs(i - pos);
                widths[i] = SizeAt(ad, TutorialSelectCard.LargeW, TutorialSelectCard.MidW, TutorialSelectCard.SmallW);
                heights[i] = SizeAt(ad, TutorialSelectCard.LargeH, TutorialSelectCard.MidH, TutorialSelectCard.SmallH);
            }
            // Các thẻ xếp liền nhau, cách 24; vị trí thực pos nằm giữa tâm hai thẻ kề → dịch cho pos đúng tâm băng,
            // nên thẻ ở tâm luôn đúng giữa khung dù hai bên đổi cỡ thế nào.
            centers[0] = 0f;
            for (int i = 1; i < n; i++) centers[i] = centers[i - 1] + (widths[i - 1] + widths[i]) * 0.5f + Gap;
            float offset;
            if (n == 1) offset = 0f;
            else if (pos <= 0f) offset = pos * ((widths[0] + widths[1]) * 0.5f + Gap);
            else if (pos >= n - 1) offset = centers[n - 1] + (pos - (n - 1)) * ((widths[n - 2] + widths[n - 1]) * 0.5f + Gap);
            else
            {
                int f = (int)pos;
                offset = Mathf.Lerp(centers[f], centers[f + 1], pos - f);
            }

            for (int i = 0; i < n; i++)
            {
                float ad = Mathf.Abs(i - pos);
                // Cách tâm ≤2 hiện đủ; 2–3 mờ dần rồi ẩn (không cho thẻ ló ở mép băng).
                float alpha = ad <= 2f ? 1f : Mathf.Clamp01(3f - ad);
                var card = cards[i];
                bool visible = alpha > 0.001f;
                if (card.gameObject.activeSelf != visible) card.gameObject.SetActive(visible);
                if (!visible) continue;
                card.Rect.anchoredPosition = new Vector2(centers[i] - offset, 0f);
                card.Animate(widths[i], heights[i], ad, alpha, time);
            }

            LayoutMascot(offset);
            LayoutPager();
        }

        /// <summary>Mốc bám theo thẻ đang tới: lệch (+108, +149) so với tâm thẻ khi thẻ cỡ lớn, co theo cỡ thẻ.</summary>
        private void LayoutMascot(float offset)
        {
            if (mascot == null) return;
            bool show = currentIndex >= 0;
            if (mascotGroup != null) mascotGroup.alpha = 0f;
            if (!show) return;

            float ad = Mathf.Abs(currentIndex - pos);
            float alpha = ad <= 2f ? 1f : Mathf.Clamp01(3f - ad);
            if (mascotGroup != null) mascotGroup.alpha = alpha;
            if (alpha <= 0f) return;

            float kx = widths[currentIndex] / TutorialSelectCard.LargeW;
            float ky = heights[currentIndex] / TutorialSelectCard.LargeH;
            // Tâm băng trong toạ độ khung (neo trên-trái, pivot trên-trái, y hướng xuống = âm).
            Vector2 centre = band.anchoredPosition + new Vector2(band.rect.width * 0.5f, -band.rect.height * 0.5f);
            float cardX = centers[currentIndex] - offset;
            mascot.anchoredPosition = new Vector2(centre.x + cardX + MascotOffset.x * kx, centre.y + MascotOffset.y * ky);
            mascot.localScale = new Vector3(kx, kx, 1f);
        }

        private void LayoutPager()
        {
            bool canPrev = target > 0, canNext = target < Count - 1;
            if (prevButton != null) prevButton.interactable = canPrev;
            if (nextButton != null) nextButton.interactable = canNext;
            if (prevGroup != null) prevGroup.alpha = canPrev ? 1f : 0.5f;
            if (nextGroup != null) nextGroup.alpha = canNext ? 1f : 0.5f;

            float x = dotsLeft;
            for (int i = 0; i < Count && i < dots.Length; i++)
            {
                // Chấm của thẻ đang ở tâm dài 34×12 có quầng 3; chuyển dài / ngắn mượt theo vị trí thực.
                float c = Mathf.Clamp01(1f - Mathf.Abs(i - pos));
                float w = Mathf.Lerp(12f, 34f, c);
                var d = dots[i];
                d.anchoredPosition = new Vector2(x, d.anchoredPosition.y);
                d.sizeDelta = new Vector2(w, 12f);
                x += w + 8f;

                // Đã xong + đang tới = trắng đặc; còn lại trắng .35.
                var st = cards[i].Status;
                if (i < dotFills.Length && dotFills[i] != null)
                    dotFills[i].color = new Color(1f, 1f, 1f, st == CardStatus.Done || st == CardStatus.Current ? 1f : 0.35f);
                if (i < dotHalos.Length && dotHalos[i] != null)
                {
                    dotHalos[i].enabled = c > 0.002f;
                    dotHalos[i].color = new Color(1f, 1f, 1f, 0.35f * c);
                }
            }
        }

        // ============================================================
        //  ĐIỀU KHIỂN: vuốt, nút trước / sau, chạm thẻ
        // ============================================================

        private void Move(int delta)
        {
            if (busy) return;
            dragging = false;
            target = Mathf.Clamp(target + delta, 0, Count - 1);
        }

        private float LocalX(PointerEventData e)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(band, e.position, e.pressEventCamera, out var local);
            return local.x;
        }

        public void BandBeginDrag(PointerEventData e)
        {
            if (busy) return;
            dragging = true;
            posVel = 0f;
            dragSpeed = 0f;
            lastDragX = LocalX(e);
            lastDragTime = Time.unscaledTime;
        }

        public void BandDrag(PointerEventData e)
        {
            if (!dragging) return;
            float x = LocalX(e);
            float dx = x - lastDragX;
            float now = Time.unscaledTime;
            float dt = Mathf.Max(now - lastDragTime, 1f / 120f);
            dragSpeed = Mathf.Lerp(dragSpeed, dx / dt, 0.4f);
            lastDragX = x;
            lastDragTime = now;

            // Kéo ngón sang phải = băng trôi sang phải = pos giảm. Quá đầu / cuối dãy thì nặng tay dần.
            float resist = (pos < 0f || pos > Count - 1) ? 0.4f : 1f;
            pos = Mathf.Clamp(pos - dx / Step * resist, -0.6f, Count - 1 + 0.6f);
        }

        public void BandEndDrag(PointerEventData e)
        {
            if (!dragging) return;
            dragging = false;
            // Quán tính vừa phải: bay thêm tối đa vài phần mười thẻ rồi bắt về thẻ gần nhất.
            if (Time.unscaledTime - lastDragTime > 0.1f) dragSpeed = 0f;   // ngón đã dừng trước khi nhấc
            posVel = Mathf.Clamp(-dragSpeed / Step, -6f, 6f);
            target = Mathf.Clamp(Mathf.RoundToInt(pos + posVel * 0.15f), 0, Count - 1);
        }

        private void OnCardTapped(TutorialSelectCard card)
        {
            if (busy) return;
            int i = System.Array.IndexOf(cards, card);
            if (i < 0) return;
            // Thẻ không ở tâm: cuộn thẻ đó về tâm.
            if (Mathf.Abs(i - pos) > 0.15f || target != i)
            {
                target = i;
                return;
            }
            // Thẻ ở tâm: đang tới / đã xong → mở bảng; khoá → không gì.
            if (card.Status != CardStatus.Locked) OpenBoard(card);
        }

        private void OnCardStart(TutorialSelectCard card)
        {
            if (busy || card.Status == CardStatus.Locked) return;
            OpenBoard(card);
        }

        private void Back()
        {
            if (busy) return;
            TutorialSelectScene.Close(menuScene);
        }

        // ============================================================
        //  BẢNG MỞ ĐẦU + CHUYỂN CẢNH
        // ============================================================

        private void OpenBoard(TutorialSelectCard card)
        {
            if (board == null)
            {
                board = LevelIntroBoard.Spawn(gameObject.scene);
                if (board == null) return;   // Spawn đã LogError
            }
            StartCoroutine(OpenBoardRoutine(card));
        }

        /// <summary>Hình chữ nhật của thẻ (đã dựng thẳng) trong toạ độ của Canvas gốc: (tâm, cỡ).</summary>
        private Rect CardRect(TutorialSelectCard card)
        {
            var canvas = (RectTransform)transform;
            var corners = new Vector3[4];
            card.Rect.GetWorldCorners(corners);
            Vector3 a = canvas.InverseTransformPoint(corners[0]);
            Vector3 b = canvas.InverseTransformPoint(corners[2]);
            return new Rect(a.x, a.y, b.x - a.x, b.y - a.y);
        }

        /// <summary>Phủ kín màn, rộng ra quá mép một đoạn để viền trắng + góc bo của bản sao nằm ngoài màn hình.</summary>
        private Rect FullRect()
        {
            var r = ((RectTransform)transform).rect;
            const float margin = 80f;
            return new Rect(r.xMin - margin, r.yMin - margin, r.width + margin * 2f, r.height + margin * 2f);
        }

        private void SetTransition(Rect r)
        {
            transition.anchoredPosition = r.center;
            transition.sizeDelta = r.size;
        }

        private static Rect LerpRect(Rect a, Rect b, float t)
            => new Rect(Vector2.LerpUnclamped(a.position, b.position, t), Vector2.LerpUnclamped(a.size, b.size, t));

        private IEnumerator OpenBoardRoutine(TutorialSelectCard card)
        {
            busy = true;
            dragging = false;
            var from = CardRect(card);
            var full = FullRect();

            // Bản sao NỀN thẻ (cùng ảnh 9-slice màu theo màn, không ruột) phóng từ đúng rect thẻ ra phủ kín màn.
            transitionBody.sprite = card.Body.sprite;
            transitionBody.pixelsPerUnitMultiplier = card.Body.pixelsPerUnitMultiplier;
            var src = card.Body.rectTransform;
            transitionBody.rectTransform.offsetMin = src.offsetMin;
            transitionBody.rectTransform.offsetMax = src.offsetMax;
            SetTransition(from);
            transition.gameObject.SetActive(true);

            for (float t = 0f; t < OpenSeconds; t += Time.unscaledDeltaTime)
            {
                SetTransition(LerpRect(from, full, CssEase.EaseOut(t / OpenSeconds)));
                yield return null;
            }
            SetTransition(full);

            board.Show(card.Level, true, () => StartLevel(card.LevelIndex), () => StartCoroutine(CloseBoardRoutine(card)), true);

            // Bảng hiện dần trên bản sao; hết hiện dần thì bản sao không còn cần nữa.
            yield return new WaitForSecondsRealtime(0.3f);
            transition.gameObject.SetActive(false);
        }

        private IEnumerator CloseBoardRoutine(TutorialSelectCard card)
        {
            var full = FullRect();
            SetTransition(full);
            transition.gameObject.SetActive(true);   // nằm dưới bảng, lộ ra khi bảng mờ đi

            bool hidden = false;
            board.Hide(true, () => hidden = true);
            yield return new WaitUntil(() => hidden);

            var from = CardRect(card);
            for (float t = 0f; t < CloseSeconds; t += Time.unscaledDeltaTime)
            {
                SetTransition(LerpRect(from, full, CssEase.EaseOut(1f - t / CloseSeconds)));
                yield return null;
            }
            transition.gameObject.SetActive(false);
            busy = false;
        }

        private void StartLevel(int levelIndex)
        {
            if (!PlayerProfile.IsLevelUnlocked(levelIndex)) return;
            TutorialManager.PendingLevelIndex = levelIndex;
            TutorialManager.SkipIntroBoardOnce = true;   // bảng đã đọc ở đây — vào sân khỏi hiện lại
            // Qua màn Loading: ván mở sẵn trên máy chủ trong lúc nạp scene (như MÀN TIẾP).
            SceneManager.LoadScene(loadingScene);
        }
    }
}
