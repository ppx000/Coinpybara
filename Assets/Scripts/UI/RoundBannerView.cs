using System.Collections;
using TMPro;
using UnityEngine;
using Coinpybara.Core;
using Coinpybara.Rules;

namespace Coinpybara.UI
{
    /// <summary>
    /// Biểu ngữ "VÒNG n" lướt qua giữa sân khi sang vòng mới (user chốt 06/12/2026): dải nền mờ ngang màn + chữ trượt vào, dừng, trượt ra,
    /// tổng ≈ GameManager.roundBannerSeconds (1,2 s — GameManager chờ đúng ngần ấy rồi mới phát lương, máy chủ cũng chờ ROUND_BANNER_MS).
    /// Không bắt chạm (mọi Graphic raycastTarget = false), hết giờ thì tắt hẳn. Xu bay vào khung lúc phát lương là việc của CoinFlowView.
    /// Nằm trong Canvas con sort 605 (dưới pop-up Cài đặt 610).
    /// </summary>
    public class RoundBannerView : MonoBehaviour
    {
        [SerializeField] private GameObject panel;
        [SerializeField] private CanvasGroup bandGroup;
        [SerializeField] private RectTransform slide;
        [SerializeField] private TextMeshProUGUI text;
        [SerializeField] private float totalSeconds = 1.2f;
        [Tooltip("Phần đầu để trượt vào / phần cuối để trượt ra (giây)")]
        [SerializeField] private float inSeconds = 0.3f;
        [SerializeField] private float outSeconds = 0.3f;

        private Coroutine routine;

        private void Awake()
        {
            if (panel != null) panel.SetActive(false);
        }

        private void Start()
        {
            MatchFeed.OnEvent -= HandleEvent;
            MatchFeed.OnEvent += HandleEvent;
        }

        private void OnDestroy() => MatchFeed.OnEvent -= HandleEvent;

        private void HandleEvent(MatchEvent e)
        {
            if (e is RoundStarted r) Show(r.round);
        }

        private void Show(int round)
        {
            if (panel == null || slide == null) return;
            if (text != null) text.text = $"VÒNG {round}";
            panel.SetActive(true);
            if (routine != null) StopCoroutine(routine);
            routine = StartCoroutine(Run());
        }

        private IEnumerator Run()
        {
            var parent = slide.parent as RectTransform;
            float t = 0f;
            while (t < totalSeconds)
            {
                t += Time.unscaledDeltaTime;
                float reach = (parent != null ? parent.rect.width : 1920f) * 0.5f + slide.rect.width * 0.5f;
                float x;
                if (t < inSeconds) x = -reach * (1f - CssEase.EaseOut(t / inSeconds));
                else if (t > totalSeconds - outSeconds) x = reach * CssEase.EaseIn((t - (totalSeconds - outSeconds)) / outSeconds);
                else x = 0f;
                slide.anchoredPosition = new Vector2(x, 0f);
                if (bandGroup != null)
                    bandGroup.alpha = Mathf.Min(Mathf.Clamp01(t / inSeconds), Mathf.Clamp01((totalSeconds - t) / outSeconds));
                yield return null;
            }
            routine = null;
            panel.SetActive(false);
        }
    }
}
