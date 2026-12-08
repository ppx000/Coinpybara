using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Coinpybara.UI;

namespace Coinpybara.Tutorial
{
    /// <summary>
    /// Lớp phủ của chế độ Hướng dẫn (Figma Tutorial_Step / StepNext / Popup / Result_Win / Result_Lose):
    /// nền tối khoét sáng bo góc + khung nhấp nháy (HoleMask), bong bóng lời thoại có mascot, popup thông báo
    /// và bảng kết quả. Không còn bàn tay chỉ (HANDOFF 04/11/2026).
    ///
    /// Nền tối chặn mọi chạm trừ ô sáng, nên đang chờ thao tác thì chỉ chỗ được chỉ là bấm được — kể cả khi chỗ
    /// đó là vật 3D (lá bài), vì ô trống không có UI nào đè lên nên CardZoomView vẫn bắn tia trúng thẻ.
    ///
    /// Canvas sort 640: trên mọi UI ván đấu VÀ trên nút cài đặt (600) — nền tối lẫn bong bóng phủ lên bánh răng
    /// (user chốt 29/11/2026; trước là 500, bánh răng lòi lên trên bong bóng). Popup và bảng kết quả có Canvas
    /// riêng sort 650.
    ///
    /// Prefab dựng bằng menu Coinpybara ▸ Dựng dữ liệu Hướng dẫn — đừng kéo thả tay.
    /// </summary>
    public class TutorialOverlay : MonoBehaviour
    {
        [Header("Khung")]
        [SerializeField] private RectTransform canvasRect;

        [Header("Huong dan tung buoc")]
        [SerializeField] private GameObject coachRoot;
        [SerializeField] private HoleMask mask;
        [Tooltip("Tam trong suot phu len o trong — bat khi buoc chi can bam Tiep, de khong bam nham xuong duoi")]
        [SerializeField] private Image holeBlocker;

        [Header("Bong bong loi thoai")]
        [SerializeField] private RectTransform bubble;
        [SerializeField] private TextMeshProUGUI headerText;
        [SerializeField] private TextMeshProUGUI bodyText;
        [Tooltip("O nhac khi lam sai (nen hong, icon canh bao, chu do) — an khi khong co loi nhac")]
        [SerializeField] private GameObject hintRoot;
        [SerializeField] private TextMeshProUGUI hintText;
        [SerializeField] private Button nextButton;
        [Tooltip("Mascot ngoi tren goc phai, nho len khoi mep tren bong bong — tinh vao khi kep bong bong trong man hinh")]
        [SerializeField] private RectTransform mascot;

        [Header("Chieu cao bong bong theo noi dung (TutorialBuilder ghi)")]
        [Tooltip("Mep tren bong bong -> mep tren loi thoai")]
        [SerializeField] private float bodyTop = 50f;
        [Tooltip("Loi thoai -> hang nut TIEP / o nhac")]
        [SerializeField] private float rowGap = 12f;
        [Tooltip("Hang nut tinh tu day bong bong (nut + le day)")]
        [SerializeField] private float rowBand = 78f;
        [Tooltip("Khong co hang nut: loi thoai -> day bong bong")]
        [SerializeField] private float textBottomPad = 24f;

        [Header("Popup")]
        [SerializeField] private GameObject popupRoot;
        [SerializeField] private RectTransform popupBox;
        [SerializeField] private TextMeshProUGUI popupTitle;
        [SerializeField] private TextMeshProUGUI popupBody;
        [SerializeField] private Button popupButton;
        [SerializeField] private TextMeshProUGUI popupButtonLabel;

        [Header("Bang ket qua")]
        [SerializeField] private GameObject resultRoot;
        [SerializeField] private RectTransform resultBox;
        [SerializeField] private TextMeshProUGUI resultTitle;
        [SerializeField] private TextMeshProUGUI resultSubtitle;
        [Tooltip("Thang: confetti + huy chuong. Thua: mascot.")]
        [SerializeField] private GameObject resultWinDeco;
        [SerializeField] private GameObject resultLoseDeco;
        [Tooltip("O thuong / ghi chu — an neu khong co gi")]
        [SerializeField] private GameObject resultRewardBox;
        [Tooltip("Dong +N Quyt co icon qua quyt")]
        [SerializeField] private GameObject resultQuytRow;
        [SerializeField] private TextMeshProUGUI resultQuytText;
        [Tooltip("Icon qua quyt dau dong Quyt — cung chu duoc doi vao giua hang")]
        [SerializeField] private RectTransform resultQuytIcon;
        [Tooltip("Dong nho duoi: Mo khoa ...")]
        [SerializeField] private TextMeshProUGUI resultUnlockText;
        [Tooltip("Ghi chu lon (thua: Lan thu thu 2.)")]
        [SerializeField] private TextMeshProUGUI resultNote;
        [SerializeField] private Color winTitleColor = new Color32(0xFF, 0xD4, 0x5E, 255);
        [SerializeField] private Color loseTitleColor = new Color32(0xBF, 0xE6, 0xFF, 255);
        [SerializeField] private Button resultPrimary;
        [SerializeField] private TextMeshProUGUI resultPrimaryLabel;
        [SerializeField] private Button resultSecondary;
        [SerializeField] private TextMeshProUGUI resultSecondaryLabel;

        [Header("Nhip")]
        [Tooltip("Khoang dem quanh doi tuong duoc khoet sang (pixel canvas)")]
        [SerializeField] private float holePadding = 14f;
        [Tooltip("Bong bong cach o sang bao nhieu")]
        [SerializeField] private float bubbleGap = 26f;
        [Tooltip("Loi nhac 'lam lai' hien bao lau")]
        [SerializeField] private float hintSeconds = 3f;

        private TutorialStep step;
        private bool nextClicked;
        private float hintUntil;
        private Coroutine shakeRoutine;
        private Action popupAction, primaryAction, secondaryAction;

        /// <summary>Đang có bước hiện trên màn hình (không tính popup / kết quả).</summary>
        public bool IsCoachVisible => coachRoot != null && coachRoot.activeSelf;

        private void Awake()
        {
            if (coachRoot != null) coachRoot.SetActive(false);
            if (popupRoot != null) popupRoot.SetActive(false);
            if (resultRoot != null) resultRoot.SetActive(false);
            if (hintRoot != null) hintRoot.SetActive(false);

            if (nextButton != null) nextButton.onClick.AddListener(() => nextClicked = true);
            if (popupButton != null) popupButton.onClick.AddListener(ClosePopup);
            if (resultPrimary != null) resultPrimary.onClick.AddListener(() => primaryAction?.Invoke());
            if (resultSecondary != null) resultSecondary.onClick.AddListener(() => secondaryAction?.Invoke());
        }

        // ============================================================
        //  BƯỚC HƯỚNG DẪN
        // ============================================================

        public void ShowStep(TutorialStep s, string header, string text)
        {
            step = s;
            nextClicked = false;
            hintUntil = 0f;

            if (headerText != null) headerText.text = header;
            if (bodyText != null) bodyText.text = text;
            if (hintRoot != null) hintRoot.SetActive(false);
            if (nextButton != null) nextButton.gameObject.SetActive(s.waitFor == TutorialWaitFor.NextButton);

            if (coachRoot != null) coachRoot.SetActive(true);
            MeasureBody();
            Layout();
        }

        private float bodyHeight;
        private readonly Vector3[] mascotCorners = new Vector3[4];

        /// <summary>Chiều cao lời thoại ở cỡ chữ cố định, theo bề ngang ô chữ. Chỉ đổi khi đổi bước.</summary>
        private void MeasureBody()
        {
            if (bodyText == null) return;
            var rt = bodyText.rectTransform;
            bodyHeight = Mathf.Ceil(bodyText.GetPreferredValues(bodyText.text, rt.rect.width, 0f).y);
            rt.sizeDelta = new Vector2(rt.sizeDelta.x, bodyHeight);
        }

        /// <summary>Bong bóng cao vừa nội dung: tiêu đề + lời thoại + hàng nút TIẾP / ô nhắc nếu đang hiện.</summary>
        private void FitBubbleHeight()
        {
            if (bubble == null) return;
            bool hasRow = (nextButton != null && nextButton.gameObject.activeSelf)
                          || (hintRoot != null && hintRoot.activeSelf);
            float h = bodyTop + bodyHeight + (hasRow ? rowGap + rowBand : textBottomPad);
            if (!Mathf.Approximately(bubble.sizeDelta.y, h)) bubble.sizeDelta = new Vector2(bubble.sizeDelta.x, h);
        }

        /// <summary>Mascot nhô lên khỏi mép trên bong bóng bao nhiêu (0 nếu không nhô).</summary>
        private float MascotOverTop()
        {
            if (mascot == null || bubble == null || !mascot.gameObject.activeSelf) return 0f;
            mascot.GetWorldCorners(mascotCorners);
            float top = bubble.InverseTransformPoint(mascotCorners[1]).y;
            return Mathf.Max(0f, top - bubble.rect.yMax);
        }

        public void HideCoach()
        {
            step = null;
            if (coachRoot != null) coachRoot.SetActive(false);
        }

        /// <summary>Đọc một lần rồi xoá — tránh một cú bấm bị tính cho hai bước liền nhau.</summary>
        public bool ConsumeNextClicked()
        {
            bool v = nextClicked;
            nextClicked = false;
            return v;
        }

        /// <summary>Người chơi làm sai: hiện ô nhắc đỏ và lắc bong bóng, bước vẫn giữ nguyên.</summary>
        public void FlashHint(string message)
        {
            if (hintText == null) return;
            hintText.text = message;
            if (hintRoot != null) hintRoot.SetActive(true);
            hintUntil = Time.unscaledTime + hintSeconds;

            if (bubble != null && isActiveAndEnabled)
            {
                if (shakeRoutine != null) StopCoroutine(shakeRoutine);
                shakeRoutine = StartCoroutine(Shake());
            }
        }

        private IEnumerator Shake()
        {
            // Lắc quanh vị trí Layout() đặt — Layout chạy mỗi frame nên chỉ cộng thêm độ lệch.
            float t = 0f;
            while (t < 0.35f)
            {
                t += Time.unscaledDeltaTime;
                shakeOffset = Mathf.Sin(t * 60f) * 10f * (1f - t / 0.35f);
                yield return null;
            }
            shakeOffset = 0f;
            shakeRoutine = null;
        }

        private float shakeOffset;

        private CanvasGroup hideGroup;

        private void LateUpdate()
        {
            // Pop-up Cài đặt trong ván nằm thấp hơn lớp này (610 < 640): đang mở Cài đặt thì ẩn hẳn lớp Hướng dẫn (cả nền tối,
            // bong bóng, popup — CanvasGroup phủ cả Canvas lồng) và không chặn bấm, để Cài đặt ở trên cùng (user chốt 30/11/2026).
            bool settingsOpen = Coinpybara.Menu.InGameMenu.IsSettingsOpen;
            if (hideGroup == null)
            {
                hideGroup = GetComponent<CanvasGroup>();
                if (hideGroup == null) hideGroup = gameObject.AddComponent<CanvasGroup>();
            }
            hideGroup.alpha = settingsOpen ? 0f : 1f;
            hideGroup.blocksRaycasts = !settingsOpen;
            hideGroup.interactable = !settingsOpen;
            if (settingsOpen) return;

            if (hintRoot != null && hintRoot.activeSelf && Time.unscaledTime > hintUntil)
                hintRoot.SetActive(false);

            if (IsCoachVisible) Layout();
        }

        /// <summary>
        /// Xếp lại nền tối, ô sáng và bong bóng theo vị trí đối tượng. Chạy mỗi frame vì capybara đi lại,
        /// lá bài bay, và cửa sổ có thể đổi cỡ.
        /// </summary>
        private void Layout()
        {
            if (step == null || canvasRect == null || mask == null) return;

            FitBubbleHeight();   // ô nhắc bật/tắt giữa bước thì khung cao/thấp theo
            Rect c = canvasRect.rect;
            bool waitingNext = step.waitFor == TutorialWaitFor.NextButton;
            bool hasHole = TutorialTargetResolver.TryGetScreenRect(step, out Rect screen);

            if (hasHole)
            {
                Rect h = mask.ScreenToCanvas(screen);
                h.xMin = Mathf.Max(c.xMin, h.xMin - holePadding);
                h.yMin = Mathf.Max(c.yMin, h.yMin - holePadding);
                h.xMax = Mathf.Min(c.xMax, h.xMax + holePadding);
                h.yMax = Mathf.Min(c.yMax, h.yMax + holePadding);
                mask.Show(h);

                // Chỉ cần bấm Tiếp → chặn luôn ô sáng, kẻo bấm nhầm thẻ hay nút phía dưới.
                if (holeBlocker != null)
                {
                    holeBlocker.gameObject.SetActive(waitingNext);
                    Place(holeBlocker.rectTransform, h.xMin, h.yMin, h.xMax, h.yMax);
                }

                PlaceBubble(SafeRect(c), AvoidAuctionBar(h));
            }
            else
            {
                // Không có gì để chỉ. Bước bấm Tiếp → tối cả màn cho người chơi tập trung đọc.
                // Bước chờ chuyện gì đó xảy ra (bot suy nghĩ...) → không phủ tối, để còn xem ván đấu.
                if (waitingNext) mask.Cover();
                else mask.Clear();
                if (holeBlocker != null) holeBlocker.gameObject.SetActive(false);

                if (bubble != null)
                {
                    // Bước chờ: nằm trên cùng, đỉnh MASCOT (không phải đỉnh khung) cách mép trên 40 — hoặc dưới cùng nếu
                    // chuyện cần xem ở nửa trên (bubbleAtBottom), ngay trên bảng tung / thanh đấu giá.
                    float y = waitingNext ? 0f
                        : step.bubbleAtBottom ? BottomBubbleY(SafeRect(c))
                        : (SafeRect(c).yMax - MascotOverTop() - bubble.rect.height * 0.5f - 40f);
                    bubble.anchoredPosition = new Vector2(shakeOffset, y);
                }
            }
        }

        /// <summary>
        /// Ô sáng nằm trong thanh đấu giá (nút Đặt giá, thanh kéo...) thì bong bóng tránh CẢ thanh, để người chơi
        /// vẫn thấy giá và thanh kéo khi làm theo lời nhắc (Figma Tutorial_Step: bong bóng nằm trên thanh).
        /// </summary>
        private Rect AvoidAuctionBar(Rect h)
        {
            var ui = TabletopUIManager.Instance;
            var bar = (ui != null && ui.AuctionPanel != null && ui.AuctionPanel.activeInHierarchy)
                ? ui.AuctionPanel.transform as RectTransform : null;
            h = Avoid(h, bar);

            // Bảng mời tung cũng nằm dưới-giữa: bong bóng từng đè dòng "Lượt của …" (chụp màn hình 17/11).
            var roll = DiceRollPrompt.Instance;
            var rollPanel = (roll != null && roll.RollButton != null) ? roll.RollButton.transform.parent as RectTransform : null;
            return (rollPanel != null && rollPanel.gameObject.activeInHierarchy) ? Avoid(h, rollPanel) : h;
        }

        /// <summary>Ô sáng chạm bảng <paramref name="bar"/> thì gộp cả bảng vào vùng bong bóng phải tránh.</summary>
        private Rect Avoid(Rect h, RectTransform bar)
        {
            if (bar == null) return h;

            var corners = new Vector3[4];
            bar.GetWorldCorners(corners);
            Vector2 a = RectTransformUtility.WorldToScreenPoint(null, corners[0]);
            Vector2 b = RectTransformUtility.WorldToScreenPoint(null, corners[2]);
            Rect barRect = mask.ScreenToCanvas(Rect.MinMaxRect(a.x, a.y, b.x, b.y));
            if (!barRect.Overlaps(h)) return h;
            return Rect.MinMaxRect(Mathf.Min(h.xMin, barRect.xMin), Mathf.Min(h.yMin, barRect.yMin),
                                   Mathf.Max(h.xMax, barRect.xMax), Mathf.Max(h.yMax, barRect.yMax));
        }

        /// <summary>
        /// Phần của Canvas nằm trong vùng an toàn (tránh tai thỏ, lề trái/phải đều nhau). Nền tối và ô sáng
        /// vẫn phủ kín cả màn hình; chỉ bong bóng phải nằm trong vùng này.
        /// </summary>
        private Vector2? unlockHome;   // vị trí gốc của dòng "Mở khoá" trong ô thưởng
        private Vector2? unlockSizeHome;   // kích thước gốc của khung "Mở khoá"
        private Vector2? quytRowHome;  // vị trí gốc của dòng Quýt (sát đỉnh ô thưởng)
        private float quytGap = -1f;   // khoảng icon → chữ trong dòng Quýt, đo từ bố cục gốc
        private Vector2? primaryHome;  // vị trí gốc của nút chính bảng kết quả (cạnh nút phụ)

        /// <summary>
        /// Dòng "+N Quýt" nằm giữa ô thưởng:
        /// - dọc: có dòng "Mở khoá" thì giữ sát đỉnh (dòng kia nằm dưới), không có thì hạ vào giữa ô;
        /// - ngang: cụm icon + chữ canh giữa theo bề rộng chữ thật (số ngắn / dài đều giữa).
        /// </summary>
        private void LayoutQuytRow(bool hasUnlock)
        {
            if (resultQuytRow == null || resultRewardBox == null) return;
            var row = (RectTransform)resultQuytRow.transform;
            var box = (RectTransform)resultRewardBox.transform;
            if (quytRowHome == null) quytRowHome = row.anchoredPosition;
            float drop = hasUnlock ? 0f : Mathf.Max(0f, (box.rect.height - row.rect.height) * 0.5f);
            row.anchoredPosition = quytRowHome.Value + new Vector2(0f, -drop);

            if (resultQuytIcon == null || resultQuytText == null) return;
            var trt = resultQuytText.rectTransform;
            float iconW = resultQuytIcon.rect.width;
            if (quytGap < 0f) quytGap = Mathf.Max(0f, trt.anchoredPosition.x - (resultQuytIcon.anchoredPosition.x + iconW));
            float textW = Mathf.Ceil(resultQuytText.GetPreferredValues(resultQuytText.text).x);
            float x0 = (row.rect.width - (iconW + quytGap + textW)) * 0.5f;
            resultQuytIcon.anchoredPosition = new Vector2(x0, resultQuytIcon.anchoredPosition.y);
            trt.anchoredPosition = new Vector2(x0 + iconW + quytGap, trt.anchoredPosition.y);
            trt.sizeDelta = new Vector2(textW + 4f, trt.sizeDelta.y);   // +4: không xuống dòng vì làm tròn
        }

        /// <summary>Đổi chữ nút chính của bảng kết quả đang mở (đếm ngược "XUẤT PHÁT (12)").</summary>
        public void SetResultPrimaryLabel(string label)
        {
            if (resultPrimaryLabel != null) resultPrimaryLabel.text = label;
        }

        private Rect SafeRect(Rect c)
        {
            Rect s = mask.ScreenToCanvas(SafeAreaFitter.SymmetricSafeArea());
            return Rect.MinMaxRect(Mathf.Max(c.xMin, s.xMin), Mathf.Max(c.yMin, s.yMin),
                                   Mathf.Min(c.xMax, s.xMax), Mathf.Min(c.yMax, s.yMax));
        }

        private void PlaceBubble(Rect c, Rect h)
        {
            if (bubble == null) return;
            float bw = bubble.rect.width, bh = bubble.rect.height;

            // Trên lẫn dưới đều không đủ chỗ (đối tượng cao gần hết màn hình, vd Nhật ký ván đấu) → đặt sang bên rộng hơn,
            // giữa theo chiều dọc của đối tượng. Trước đây bị kẹp đè lên chính đối tượng (29/11/2026).
            float roomBelow = h.yMin - c.yMin, roomAbove = c.yMax - h.yMax - MascotOverTop();
            float needV = bubbleGap + bh + 16f;
            if (roomBelow < needV && roomAbove < needV)
            {
                bool left = (h.xMin - c.xMin) >= (c.xMax - h.xMax);
                float sx = left ? h.xMin - bubbleGap - bw * 0.5f : h.xMax + bubbleGap + bw * 0.5f;
                sx = Mathf.Clamp(sx, c.xMin + bw * 0.5f + 16f, c.xMax - bw * 0.5f - 16f);
                float sy = Mathf.Clamp(h.center.y, c.yMin + bh * 0.5f + 16f, c.yMax - MascotOverTop() - bh * 0.5f - 16f);
                bubble.anchoredPosition = new Vector2(sx + shakeOffset, sy);
                return;
            }

            // Bong bóng nằm về phía còn nhiều chỗ trống hơn.
            bool below = (h.yMin - c.yMin) >= (c.yMax - h.yMax);
            float y = below ? h.yMin - bubbleGap - bh * 0.5f : h.yMax + bubbleGap + bh * 0.5f;
            // Đối tượng to quá (cả sân đấu) thì không còn chỗ — đành đè lên mép trong, vẫn đọc được.
            // Mép trên tính cả mascot nhô lên, kẻo mascot lọt ra ngoài màn hình.
            y = Mathf.Clamp(y, c.yMin + bh * 0.5f + 16f, c.yMax - MascotOverTop() - bh * 0.5f - 16f);
            float x = Mathf.Clamp(h.center.x, c.xMin + bw * 0.5f + 16f, c.xMax - bw * 0.5f - 16f);

            bubble.anchoredPosition = new Vector2(x + shakeOffset, y);
        }

        private readonly Vector3[] barCorners = new Vector3[4];

        /// <summary>
        /// Tâm bong bóng khi nằm dưới cùng: ngay trên bảng mời tung / thanh đấu giá (lấy khung của chúng kể cả lúc đang ẩn,
        /// để bong bóng không nhảy lên xuống giữa các lần tung), không có thì sát mép dưới.
        /// </summary>
        private float BottomBubbleY(Rect c)
        {
            float bh = bubble.rect.height;
            float floor = c.yMin + 26f;   // đáy ngang đáy bảng góc (lề 26 — user chốt 06/12/2026)
            var roll = DiceRollPrompt.Instance;
            var rollPanel = (roll != null && roll.RollButton != null) ? roll.RollButton.transform.parent as RectTransform : null;
            var ui = TabletopUIManager.Instance;
            var bar = (ui != null && ui.AuctionPanel != null) ? ui.AuctionPanel.transform as RectTransform : null;
            foreach (var rt in new[] { rollPanel, bar })
            {
                if (rt == null) continue;
                // Thanh đấu giá đổi cao thấp theo lượt — chỉ tính lúc đang hiện. Bảng mời tung tính cả lúc ẩn.
                if (rt == bar && !rt.gameObject.activeInHierarchy) continue;
                rt.GetWorldCorners(barCorners);
                Vector2 top = RectTransformUtility.WorldToScreenPoint(null, barCorners[1]);
                Rect r = mask.ScreenToCanvas(new Rect(top.x, top.y, 0f, 0f));
                floor = Mathf.Max(floor, r.yMin + bubbleGap);
            }
            return Mathf.Min(floor + bh * 0.5f, c.yMax - MascotOverTop() - bh * 0.5f - 16f);
        }

        /// <summary>Mọi mảnh đều neo giữa Canvas, pivot góc dưới-trái — đặt thẳng bằng toạ độ local.</summary>
        private static void Place(RectTransform rt, float x0, float y0, float x1, float y1)
        {
            if (rt == null) return;
            rt.anchoredPosition = new Vector2(x0, y0);
            rt.sizeDelta = new Vector2(Mathf.Max(0f, x1 - x0), Mathf.Max(0f, y1 - y0));
        }

        // ============================================================
        //  POPUP
        // ============================================================

        public bool IsPopupOpen => popupRoot != null && popupRoot.activeSelf;

        /// <summary>
        /// Popup đầu màn / "Khám phá hoàn tất!". Nội dung nhiều dòng thì dòng đầu (mục tiêu màn) tô vàng như Figma.
        /// </summary>
        public void ShowPopup(string title, string body, string buttonLabel, Action onClose)
        {
            if (popupRoot == null) { onClose?.Invoke(); return; }
            if (popupTitle != null) popupTitle.text = title;
            if (popupBody != null)
            {
                int nl = string.IsNullOrEmpty(body) ? -1 : body.IndexOf('\n');
                popupBody.text = nl > 0 ? $"<color=#FFD45E>{body.Substring(0, nl)}</color>{body.Substring(nl)}" : body;
            }
            if (popupButtonLabel != null) popupButtonLabel.text = buttonLabel;
            popupAction = onClose;
            popupRoot.SetActive(true);
            if (isActiveAndEnabled && popupBox != null) StartCoroutine(Pop(popupBox));
        }

        private void ClosePopup()
        {
            if (popupRoot != null) popupRoot.SetActive(false);
            var a = popupAction;
            popupAction = null;
            a?.Invoke();
        }

        // ============================================================
        //  BẢNG KẾT QUẢ
        // ============================================================

        /// <summary>
        /// won: thắng thì confetti + huy chương, tiêu đề vàng; thua thì mascot, tiêu đề xanh nhạt.
        /// reward: các dòng ngăn bởi \n. Thắng: dòng "+N Quýt" hiện to kèm icon quả quýt, các dòng còn lại
        /// (Mở khoá …) hiện nhỏ bên dưới. Thua: cả ghi chú hiện to. Trống thì ẩn ô.
        /// secondaryLabel để trống thì ẩn nút phụ.
        /// </summary>
        public void ShowResult(bool won, string title, string subtitle, string reward,
                               string primaryLabel, Action onPrimary,
                               string secondaryLabel, Action onSecondary)
        {
            HideCoach();
            if (resultRoot == null) return;
            Coinpybara.Analytics.GameAnalytics.Screen("match_result_tutorial");
            // Lá bài đang phóng to thì thu lại — không thì còn lộ sau lớp tối của bảng kết quả (chụp màn hình 17/11).
            if (CardZoomView.Instance != null && CardZoomView.Instance.IsOpen) CardZoomView.Instance.Hide();

            if (resultTitle != null)
            {
                resultTitle.text = title;
                resultTitle.color = won ? winTitleColor : loseTitleColor;
            }
            if (resultSubtitle != null) resultSubtitle.text = subtitle;
            if (resultWinDeco != null) resultWinDeco.SetActive(won);
            if (resultLoseDeco != null) resultLoseDeco.SetActive(!won);

            bool any = !string.IsNullOrEmpty(reward);
            if (resultRewardBox != null) resultRewardBox.SetActive(any);
            string quyt = null, rest = reward;
            if (won && any)
            {
                int nl = reward.IndexOf('\n');
                string first = nl >= 0 ? reward.Substring(0, nl) : reward;
                if (first.StartsWith("+") && first.Contains("Quýt"))
                {
                    quyt = first;
                    rest = nl >= 0 ? reward.Substring(nl + 1) : string.Empty;
                }
            }
            if (resultQuytRow != null) resultQuytRow.SetActive(quyt != null);
            if (resultQuytText != null) resultQuytText.text = quyt ?? string.Empty;
            bool hasUnlock = won && !string.IsNullOrEmpty(rest);
            if (quyt != null) LayoutQuytRow(hasUnlock);
            if (resultUnlockText != null)
            {
                resultUnlockText.gameObject.SetActive(hasUnlock);
                resultUnlockText.text = won ? rest : string.Empty;
                // Khung gốc (builder) cao 96 phủ gần hết ô 130 → hai dòng cỡ 24–28 đủ chỗ (C1, user chốt 06/12/2026).
                // Có dòng Quýt ở đầu ô thì "Mở khoá" thu về dải dưới Quýt (y 78, cao 46); không có Quýt (chơi lại màn
                // đã xong) thì dùng nguyên khung gốc, nằm giữa ô.
                var urt = resultUnlockText.rectTransform;
                if (unlockHome == null) { unlockHome = urt.anchoredPosition; unlockSizeHome = urt.sizeDelta; }
                urt.anchoredPosition = unlockHome.Value + (quyt == null ? Vector2.zero : new Vector2(0f, -61f));
                urt.sizeDelta = quyt == null ? unlockSizeHome.Value : new Vector2(unlockSizeHome.Value.x, 46f);
            }
            if (resultNote != null)
            {
                resultNote.gameObject.SetActive(!won && any);
                resultNote.text = won ? string.Empty : reward;
            }

            primaryAction = onPrimary;
            secondaryAction = onSecondary;
            if (resultPrimaryLabel != null) resultPrimaryLabel.text = primaryLabel;
            bool hasSecondary = !string.IsNullOrEmpty(secondaryLabel);
            if (resultSecondary != null) resultSecondary.gameObject.SetActive(hasSecondary);
            if (resultSecondaryLabel != null) resultSecondaryLabel.text = secondaryLabel ?? string.Empty;

            // Chỉ còn một nút thì dời nó vào giữa cặp nút (cũng là giữa hộp). Hai nút cùng neo, cùng cỡ,
            // nên điểm giữa hai vị trí gốc là chỗ đứng của nút lẻ.
            if (resultPrimary != null && resultSecondary != null)
            {
                var prt = (RectTransform)resultPrimary.transform;
                var srt = (RectTransform)resultSecondary.transform;
                if (primaryHome == null) primaryHome = prt.anchoredPosition;
                prt.anchoredPosition = hasSecondary
                    ? primaryHome.Value
                    : new Vector2((primaryHome.Value.x + srt.anchoredPosition.x) * 0.5f, primaryHome.Value.y);
            }

            resultRoot.SetActive(true);
            if (isActiveAndEnabled && resultBox != null) StartCoroutine(Pop(resultBox));
        }

        private IEnumerator Pop(RectTransform box)
        {
            const float dur = 0.25f;
            float t = 0f;
            while (t < dur)
            {
                t += Time.unscaledDeltaTime;
                float k = Mathf.Clamp01(t / dur);
                // Vọt nhẹ quá 1 rồi lắng về, cùng kiểu với CardZoomView
                float u = k - 1f;
                float eased = 1f + 2.2f * u * u * u + 1.2f * u * u;
                box.localScale = Vector3.one * Mathf.LerpUnclamped(0.7f, 1f, eased);
                yield return null;
            }
            box.localScale = Vector3.one;
        }
    }
}
