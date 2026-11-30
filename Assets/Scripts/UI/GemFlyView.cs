using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Coinpybara.UI
{
    /// <summary>
    /// Hiệu ứng Ngọc bay (HANDOFF Nhiệm vụ mục 6): N viên Ngọc bung ra quanh nguồn (0,25 s), lần lượt bay theo đường
    /// cong về icon Ngọc đích (mỗi viên 0,55 s, cách nhau 0,04 s), icon đích nảy, số đếm tăng dần, cuối cùng chữ "+N"
    /// bay lên và mờ đi. Vẽ trên Canvas con sort cao, không chặn chạm. Ngọc đã cộng vào PlayerProfile từ trước —
    /// hiệu ứng chỉ để nhìn; <see cref="StopAll"/> khi đóng pop-up giữa chừng.
    /// Toạ độ: đơn vị Canvas, trong khung của chính <see cref="layer"/>.
    /// </summary>
    public class GemFlyView : MonoBehaviour
    {
        [SerializeField] private RectTransform layer;
        [Tooltip("Vien Ngoc mau (tat) — nhan ban vao pool")]
        [SerializeField] private Image gemTemplate;
        [Tooltip("Chu +N mau (tat)")]
        [SerializeField] private TextMeshProUGUI plusTemplate;
        [Tooltip("Tia FX_Sparkle mau (tat)")]
        [SerializeField] private Image sparkleTemplate;
        [Tooltip("Icon Ngoc dich (trong o Ngoc)")]
        [SerializeField] private RectTransform target;
        [Tooltip("Cho chu +N hien (canh o Ngoc)")]
        [SerializeField] private RectTransform plusAnchor;

        [SerializeField] private float burstSeconds = 0.25f;
        [SerializeField] private float flySeconds = 0.55f;
        [SerializeField] private float gemStagger = 0.04f;
        [SerializeField] private Vector2 burstRadius = new Vector2(60f, 120f);
        [SerializeField] private float plusRise = 40f;
        [SerializeField] private float plusSeconds = 0.8f;
        [SerializeField] private float bumpSeconds = 0.12f;

        private readonly Stack<Image> gemPool = new Stack<Image>();
        private readonly Stack<TextMeshProUGUI> plusPool = new Stack<TextMeshProUGUI>();
        private readonly Stack<Image> sparklePool = new Stack<Image>();
        // Mọi bản đã tạo, để StopAll trả hết về pool.
        private readonly List<Image> allGems = new List<Image>();
        private readonly List<TextMeshProUGUI> allPlus = new List<TextMeshProUGUI>();
        private readonly List<Image> allSparkles = new List<Image>();
        private float bumpT = -1f;

        private void Awake()
        {
            if (gemTemplate != null) gemTemplate.gameObject.SetActive(false);
            if (plusTemplate != null) plusTemplate.gameObject.SetActive(false);
            if (sparkleTemplate != null) sparkleTemplate.gameObject.SetActive(false);
        }

        /// <summary>Số viên theo lượng Ngọc: ≤ 20 → 5, ≤ 50 → 7, còn lại 10.</summary>
        public static int GemCount(int amount) => amount <= 20 ? 5 : amount <= 50 ? 7 : 10;

        /// <summary>
        /// Phát một chùm từ <paramref name="sourceWorld"/> sau <paramref name="delay"/> giây.
        /// <paramref name="arrived"/>(phần, là viên cuối) gọi mỗi khi một viên tới đích — tổng các phần = amount.
        /// </summary>
        public void Fly(Vector3 sourceWorld, int amount, float delay, Action<int, bool> arrived)
        {
            if (amount <= 0 || layer == null || target == null) { arrived?.Invoke(amount, true); return; }
            StartCoroutine(FlightRoutine(Local(sourceWorld), amount, delay, arrived));
        }

        /// <summary>Vài tia lấp lánh quanh một điểm (hộp quà vừa mở).</summary>
        public void Sparkle(Vector3 world)
        {
            if (sparkleTemplate == null || layer == null) return;
            StartCoroutine(SparkleRoutine(Local(world)));
        }

        /// <summary>Đóng pop-up giữa chừng: dừng hết, ẩn mọi viên (số Ngọc do pop-up chốt lại).</summary>
        public void StopAll()
        {
            StopAllCoroutines();
            Reclaim(gemPool, allGems);
            Reclaim(plusPool, allPlus);
            Reclaim(sparklePool, allSparkles);
            bumpT = -1f;
            if (target != null) target.localScale = Vector3.one;
        }

        private Vector2 Local(Vector3 world) => layer.InverseTransformPoint(world);

        private T Take<T>(Stack<T> pool, List<T> all, T template) where T : Component
        {
            T c;
            if (pool.Count > 0) c = pool.Pop();
            else
            {
                c = Instantiate(template, layer);
                all.Add(c);
            }
            c.gameObject.SetActive(true);
            c.transform.SetAsLastSibling();
            return c;
        }

        private static void Give<T>(Stack<T> pool, T c) where T : Component
        {
            c.gameObject.SetActive(false);
            pool.Push(c);
        }

        private static void Reclaim<T>(Stack<T> pool, List<T> all) where T : Component
        {
            pool.Clear();
            foreach (var c in all)
            {
                if (c == null) continue;
                c.gameObject.SetActive(false);
                pool.Push(c);
            }
        }

        private static float EaseOut(float t) => 1f - (1f - t) * (1f - t);

        private IEnumerator FlightRoutine(Vector2 src, int amount, float delay, Action<int, bool> arrived)
        {
            if (delay > 0f) yield return new WaitForSecondsRealtime(delay);

            int n = GemCount(amount);
            var gems = new Image[n];
            var burst = new Vector2[n];
            var rot = new float[n];
            for (int i = 0; i < n; i++)
            {
                gems[i] = Take(gemPool, allGems, gemTemplate);
                float a = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
                burst[i] = src + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * UnityEngine.Random.Range(burstRadius.x, burstRadius.y);
                rot[i] = UnityEngine.Random.Range(-20f, 20f);
            }

            // 1. Bung ra: ease-out tới điểm ngẫu nhiên, cỡ 0,3 → 1,1 → 1.
            for (float t = 0f; t < burstSeconds; t += Time.unscaledDeltaTime)
            {
                float k = t / burstSeconds, e = EaseOut(k);
                float s = k < 0.6f ? Mathf.Lerp(0.3f, 1.1f, k / 0.6f) : Mathf.Lerp(1.1f, 1f, (k - 0.6f) / 0.4f);
                for (int i = 0; i < n; i++)
                {
                    gems[i].rectTransform.localPosition = Vector2.Lerp(src, burst[i], e);
                    gems[i].rectTransform.localScale = Vector3.one * s;
                    gems[i].rectTransform.localEulerAngles = new Vector3(0f, 0f, rot[i] * k);
                }
                yield return null;
            }

            // 2. Bay về: bezier bậc hai, điểm kiểm soát lệch LÊN 30% độ dài; ease-in, nhỏ dần còn 0,6.
            Vector2 dst = Local(target.position);
            int portion = amount / n, left = amount;
            int landed = 0;
            float start = Time.unscaledTime;
            while (landed < n)
            {
                float now = Time.unscaledTime - start;
                for (int i = 0; i < n; i++)
                {
                    if (gems[i] == null) continue;   // đã tới
                    float k = Mathf.Clamp01((now - i * gemStagger) / flySeconds);
                    if (k <= 0f) continue;            // chưa tới lượt xuất phát
                    float e = k * k;
                    Vector2 p0 = burst[i], p2 = dst;
                    Vector2 ctrl = (p0 + p2) * 0.5f + Vector2.up * (p2 - p0).magnitude * 0.3f;
                    Vector2 p = (1 - e) * (1 - e) * p0 + 2 * (1 - e) * e * ctrl + e * e * p2;
                    gems[i].rectTransform.localPosition = p;
                    gems[i].rectTransform.localScale = Vector3.one * Mathf.Lerp(1f, 0.6f, e);
                    if (k >= 1f)
                    {
                        Give(gemPool, gems[i]);
                        gems[i] = null;
                        landed++;
                        bool last = landed == n;
                        int part = last ? left : portion;
                        left -= part;
                        bumpT = 0f;
                        // Mỗi viên chạm ô Ngọc một tiếng "ting" (gem_fly, user chọn 30/11/2026), viên sau cao hơn nửa cung
                        // (tối đa 7 nửa cung); tối đa 6 tiếng chồng (danh mục).
                        Coinpybara.Audio.AudioService.Play("gem_fly", 0f, 0d, Coinpybara.Audio.AudioService.Semitones(Mathf.Min(landed - 1, 7)));
                        arrived?.Invoke(part, last);
                    }
                }
                yield return null;
            }

            // 3. "+N" bay lên 40 và mờ dần.
            if (plusTemplate == null) yield break;
            var plus = Take(plusPool, allPlus, plusTemplate);
            plus.text = "+" + amount;
            plus.alpha = 1f;   // bản bị StopAll giữa chừng có thể còn mờ
            Vector2 from = plusAnchor != null ? Local(plusAnchor.position) : dst;
            for (float t = 0f; t < plusSeconds; t += Time.unscaledDeltaTime)
            {
                float k = t / plusSeconds;
                plus.rectTransform.localPosition = from + Vector2.up * plusRise * EaseOut(k);
                plus.alpha = 1f - k;
                yield return null;
            }
            plus.alpha = 1f;
            Give(plusPool, plus);
        }

        private IEnumerator SparkleRoutine(Vector2 at)
        {
            const int count = 5;
            const float seconds = 0.5f;
            var s = new Image[count];
            var dir = new Vector2[count];
            for (int i = 0; i < count; i++)
            {
                s[i] = Take(sparklePool, allSparkles, sparkleTemplate);
                float a = (i / (float)count) * Mathf.PI * 2f + UnityEngine.Random.Range(-0.3f, 0.3f);
                dir[i] = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * UnityEngine.Random.Range(50f, 80f);
            }
            for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
            {
                float k = t / seconds;
                for (int i = 0; i < count; i++)
                {
                    s[i].rectTransform.localPosition = at + dir[i] * EaseOut(k);
                    s[i].rectTransform.localScale = Vector3.one * Mathf.Sin(Mathf.PI * k);
                    var c = s[i].color; c.a = 1f - k * k; s[i].color = c;
                }
                yield return null;
            }
            for (int i = 0; i < count; i++)
            {
                var c = s[i].color; c.a = 1f; s[i].color = c;
                Give(sparklePool, s[i]);
            }
        }

        private void Update()
        {
            if (bumpT < 0f || target == null) return;
            bumpT += Time.unscaledDeltaTime;
            float k = Mathf.Clamp01(bumpT / bumpSeconds);
            target.localScale = Vector3.one * Mathf.Lerp(1.15f, 1f, k);
            if (k >= 1f) bumpT = -1f;
        }
    }
}
