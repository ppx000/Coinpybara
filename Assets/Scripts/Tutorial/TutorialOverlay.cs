using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Coinpybara.Tutorial
{
    /// <summary>
    /// Lớp phủ của chế độ Hướng dẫn: nền tối khoét sáng, bàn tay chỉ, bong bóng lời thoại,
    /// popup thông báo và bảng kết quả. Là một Canvas riêng, sort order cao, nằm trên mọi UI khác.
    ///
    /// Nền tối KHÔNG phải một tấm có lỗ — uGUI không khoét lỗ được nếu không viết shader.
    /// Thay vào đó là 4 tấm bao quanh ô trống. Cả 4 đều chặn click, nên đang chờ thao tác thì
    /// chỉ chỗ được chỉ là bấm được — kể cả khi chỗ đó là vật 3D (lá bài), vì ô trống không có
    /// UI nào đè lên nên CardZoomView vẫn bắn tia trúng thẻ như bình thường.
    ///
    /// Prefab dựng bằng menu Coinpybara ▸ Dựng dữ liệu Hướng dẫn — đừng kéo thả tay.
    /// </summary>
    public class TutorialOverlay : MonoBehaviour
    {
        [Header("Khung")]
        [SerializeField] private RectTransform canvasRect;

        [Header("Huong dan tung buoc")]
        [SerializeField] private GameObject coachRoot;
        [SerializeField] private RectTransform dimTop;
        [SerializeField] private RectTransform dimBottom;
        [SerializeField] private RectTransform dimLeft;
        [SerializeField] private RectTransform dimRight;
        [Tooltip("Tam trong suot phu len o trong — bat khi buoc chi can bam Tiep, de khong bam nham xuong duoi")]
        [SerializeField] private Image holeBlocker;
        [SerializeField] private Image holeFrame;
        [SerializeField] private RectTransform hand;

        [Header("Bong bong loi thoai")]
        [SerializeField] private RectTransform bubble;
        [SerializeField] private TextMeshProUGUI headerText;
        [SerializeField] private TextMeshProUGUI bodyText;
        [SerializeField] private TextMeshProUGUI hintText;
        [SerializeField] private Button nextButton;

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
        [SerializeField] private TextMeshProUGUI resultReward;
        [SerializeField] private Button resultPrimary;
        [SerializeField] private TextMeshProUGUI resultPrimaryLabel;
        [SerializeField] private Button resultSecondary;
        [SerializeField] private TextMeshProUGUI resultSecondaryLabel;

        [Header("Nhip")]
        [Tooltip("Khoang dem quanh doi tuong duoc khoet sang (pixel canvas)")]
        [SerializeField] private float holePadding = 14f;
        [Tooltip("Ban tay nhun len xuong bao nhieu pixel")]
        [SerializeField] private float handBob = 14f;
        [SerializeField] private float handBobSpeed = 5f;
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
            if (hintText != null) hintText.gameObject.SetActive(false);
            if (nextButton != null) nextButton.gameObject.SetActive(s.waitFor == TutorialWaitFor.NextButton);

            if (coachRoot != null) coachRoot.SetActive(true);
            Layout();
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

        /// <summary>Người chơi làm sai: hiện lời nhắc đỏ và lắc bong bóng, bước vẫn giữ nguyên.</summary>
        public void FlashHint(string message)
        {
            if (hintText == null) return;
            hintText.text = message;
            hintText.gameObject.SetActive(true);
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

        private void LateUpdate()
        {
            if (hintText != null && hintText.gameObject.activeSelf && Time.unscaledTime > hintUntil)
                hintText.gameObject.SetActive(false);

            if (IsCoachVisible) Layout();
        }

        /// <summary>
        /// Xếp lại nền tối, ô sáng, bàn tay và bong bóng theo vị trí đối tượng. Chạy mỗi frame
        /// vì capybara đi lại, lá bài bay, và cửa sổ có thể đổi cỡ.
        /// </summary>
        private void Layout()
        {
            if (step == null || canvasRect == null) return;

            Rect c = canvasRect.rect;
            bool waitingNext = step.waitFor == TutorialWaitFor.NextButton;
            bool hasHole = TutorialTargetResolver.TryGetScreenRect(step, out Rect screen);

            if (hasHole)
            {
                Rect h = ScreenToCanvas(screen);
                h.xMin = Mathf.Max(c.xMin, h.xMin - holePadding);
                h.yMin = Mathf.Max(c.yMin, h.yMin - holePadding);
                h.xMax = Mathf.Min(c.xMax, h.xMax + holePadding);
                h.yMax = Mathf.Min(c.yMax, h.yMax + holePadding);

                Place(dimBottom, c.xMin, c.yMin, c.xMax, h.yMin);
                Place(dimTop,    c.xMin, h.yMax, c.xMax, c.yMax);
                Place(dimLeft,   c.xMin, h.yMin, h.xMin, h.yMax);
                Place(dimRight,  h.xMax, h.yMin, c.xMax, h.yMax);

                if (holeFrame != null)
                {
                    holeFrame.gameObject.SetActive(true);
                    Place(holeFrame.rectTransform, h.xMin - 6f, h.yMin - 6f, h.xMax + 6f, h.yMax + 6f);
                    var col = holeFrame.color;
                    col.a = 0.65f + 0.35f * Mathf.Sin(Time.unscaledTime * 4f);
                    holeFrame.color = col;
                }

                // Chỉ cần bấm Tiếp → chặn luôn ô sáng, kẻo bấm nhầm thẻ hay nút phía dưới.
                if (holeBlocker != null)
                {
                    holeBlocker.gameObject.SetActive(waitingNext);
                    Place(holeBlocker.rectTransform, h.xMin, h.yMin, h.xMax, h.yMax);
                }

                PlaceBubbleAndHand(c, h);
            }
            else
            {
                // Không có gì để chỉ. Bước bấm Tiếp → tối cả màn cho người chơi tập trung đọc.
                // Bước chờ chuyện gì đó xảy ra (bot suy nghĩ...) → không phủ tối, để còn xem ván đấu.
                if (waitingNext) Place(dimTop, c.xMin, c.yMin, c.xMax, c.yMax);
                else Place(dimTop, 0f, 0f, 0f, 0f);
                Place(dimBottom, 0f, 0f, 0f, 0f);
                Place(dimLeft, 0f, 0f, 0f, 0f);
                Place(dimRight, 0f, 0f, 0f, 0f);

                if (holeFrame != null) holeFrame.gameObject.SetActive(false);
                if (holeBlocker != null) holeBlocker.gameObject.SetActive(false);
                if (hand != null) hand.gameObject.SetActive(false);

                if (bubble != null)
                {
                    float y = waitingNext ? 0f : (c.yMax - bubble.rect.height * 0.5f - 40f);
                    bubble.anchoredPosition = new Vector2(shakeOffset, y);
                }
            }
        }

        private void PlaceBubbleAndHand(Rect c, Rect h)
        {
            float bw = (bubble != null) ? bubble.rect.width : 0f;
            float bh = (bubble != null) ? bubble.rect.height : 0f;
            float handLen = (hand != null && step.showHandPointer) ? hand.rect.height + 10f : 0f;

            // Bong bóng nằm về phía còn nhiều chỗ trống hơn; bàn tay kẹp giữa bong bóng và đối tượng.
            float spaceBelow = h.yMin - c.yMin;
            float spaceAbove = c.yMax - h.yMax;
            bool below = spaceBelow >= spaceAbove;

            if (hand != null)
            {
                hand.gameObject.SetActive(step.showHandPointer);
                if (step.showHandPointer)
                {
                    float bob = Mathf.Abs(Mathf.Sin(Time.unscaledTime * handBobSpeed)) * handBob;
                    // Sprite bàn tay chỉ LÊN, pivot ở đầu ngón. Ở phía trên thì lật ngược lại.
                    hand.localRotation = below ? Quaternion.identity : Quaternion.Euler(0f, 0f, 180f);
                    hand.anchoredPosition = below
                        ? new Vector2(h.center.x, h.yMin - 4f - bob)
                        : new Vector2(h.center.x, h.yMax + 4f + bob);
                }
            }

            if (bubble == null) return;

            float y = below
                ? h.yMin - handLen - 24f - bh * 0.5f
                : h.yMax + handLen + 24f + bh * 0.5f;
            // Đối tượng to quá (cả sân đấu) thì không còn chỗ — đành đè lên mép trong, vẫn đọc được.
            y = Mathf.Clamp(y, c.yMin + bh * 0.5f + 16f, c.yMax - bh * 0.5f - 16f);
            float x = Mathf.Clamp(h.center.x, c.xMin + bw * 0.5f + 16f, c.xMax - bw * 0.5f - 16f);

            bubble.anchoredPosition = new Vector2(x + shakeOffset, y);
        }

        private Rect ScreenToCanvas(Rect screen)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screen.min, null, out Vector2 a);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screen.max, null, out Vector2 b);
            return Rect.MinMaxRect(a.x, a.y, b.x, b.y);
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

        public void ShowPopup(string title, string body, string buttonLabel, Action onClose)
        {
            if (popupRoot == null) { onClose?.Invoke(); return; }
            if (popupTitle != null) popupTitle.text = title;
            if (popupBody != null) popupBody.text = body;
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

        /// <summary>secondaryLabel để trống thì ẩn nút phụ.</summary>
        public void ShowResult(string title, string subtitle, string reward,
                               string primaryLabel, Action onPrimary,
                               string secondaryLabel, Action onSecondary)
        {
            HideCoach();
            if (resultRoot == null) return;

            if (resultTitle != null) resultTitle.text = title;
            if (resultSubtitle != null) resultSubtitle.text = subtitle;
            if (resultReward != null)
            {
                resultReward.text = reward ?? string.Empty;
                resultReward.gameObject.SetActive(!string.IsNullOrEmpty(reward));
            }

            primaryAction = onPrimary;
            secondaryAction = onSecondary;
            if (resultPrimaryLabel != null) resultPrimaryLabel.text = primaryLabel;
            if (resultSecondary != null) resultSecondary.gameObject.SetActive(!string.IsNullOrEmpty(secondaryLabel));
            if (resultSecondaryLabel != null) resultSecondaryLabel.text = secondaryLabel ?? string.Empty;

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
