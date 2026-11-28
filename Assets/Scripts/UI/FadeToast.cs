using System;
using System.Collections;
using TMPro;
using UnityEngine;

namespace Coinpybara.UI
{
    /// <summary>
    /// Thông báo nhỏ tự mờ (HANDOFF Chơi online bản 2 mục 4): khối xanh đậm viền #6EC6FF, tâm ngang màn hình, top 400.
    /// Dòng chính trắng 30 đậm; dòng phụ vàng 26 (nếu có, vd. "Mở lại sau: 4:59" đếm theo từng giây).
    /// Mờ vào + phóng 0,9 → 1 trong 0,24 giây, giữ tới 2,25 giây, mờ dần tới 3 giây rồi biến mất. Không nút, không chặn bấm.
    /// Gọi lại khi đang hiện thì chạy lại từ đầu.
    /// </summary>
    public class FadeToast : MonoBehaviour
    {
        public const float Life = 3f, FadeIn = 0.24f, HoldUntil = 2.25f;

        public CanvasGroup group;
        public RectTransform box;
        public TextMeshProUGUI mainText;
        public TextMeshProUGUI subText;

        private Coroutine run;
        private Func<string> sub;

        public void Show(string text, Func<string> subLine = null)
        {
            mainText.text = text;
            sub = subLine;
            subText.gameObject.SetActive(sub != null);
            if (sub != null) subText.text = sub();
            gameObject.SetActive(true);
            transform.SetAsLastSibling();
            if (run != null) StopCoroutine(run);
            run = StartCoroutine(Run());
        }

        public void Hide()
        {
            if (run != null) StopCoroutine(run);
            run = null;
            gameObject.SetActive(false);
        }

        /// <summary>Bị tắt giữa chừng (màn hình chính ẩn khi mở màn chồng lên) → coroutine chết; bật lại thì đừng đứng yên giữa chừng.</summary>
        private void OnDisable()
        {
            if (run == null) return;
            run = null;
            stale = true;   // không SetActive ở đây: Unity cấm đổi cây khi cha đang tắt / bật
        }

        private void OnEnable()
        {
            if (!stale) return;
            stale = false;
            group.alpha = 0f;
            StartCoroutine(HideNextFrame());
        }

        private bool stale;

        private IEnumerator HideNextFrame()
        {
            yield return null;
            if (run == null) gameObject.SetActive(false);
        }

        private IEnumerator Run()
        {
            group.blocksRaycasts = false;
            group.interactable = false;
            float t = 0f;
            while (t < Life)
            {
                float a = t < FadeIn ? t / FadeIn : t < HoldUntil ? 1f : 1f - (t - HoldUntil) / (Life - HoldUntil);
                group.alpha = Mathf.Clamp01(a);
                float s = t < FadeIn ? Mathf.Lerp(0.9f, 1f, t / FadeIn) : 1f;
                box.localScale = new Vector3(s, s, 1f);
                if (sub != null) subText.text = sub();
                yield return null;
                t += Time.unscaledDeltaTime;
            }
            run = null;
            gameObject.SetActive(false);
        }
    }
}
