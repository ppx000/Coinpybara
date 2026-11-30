using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Coinpybara.Shop
{
    /// <summary>
    /// Cây quýt tách lớp ở tab Giới hạn (Figma "Cây quýt (rig)", Tree_Rig_Preview): thân đứng yên, tán xoay
    /// quanh điểm pivot phía trên đỉnh thân (biên độ ±7°), các quả là con của tán nên rung theo.
    /// Khi rung: lá (FX_La) và lấp lánh (FX_Sparkle) bay ra, một số quả rụng xuống bãi cỏ.
    /// Lượt có nhân vật giới hạn thì quả vàng rụng, còn lại chỉ rụng quả cam (user chốt 11/11/2026).
    /// Không dùng sprite sheet trong gói bàn giao (vẽ quả vàng phiên bản cũ).
    /// </summary>
    public class GachaTree : MonoBehaviour
    {
        [Header("Rig")]
        [Tooltip("TanPivot: pivot dat dung diem xoay")]
        public RectTransform canopy;
        [Tooltip("Cac qua tren tan (con cua canopy)")]
        public RectTransform[] fruits = new RectTransform[0];
        [Tooltip("Chi so qua vang trong fruits")]
        public int goldFruitIndex = 2;
        [Tooltip("Lop khong xoay cung tan: qua roi, la bay, lap lanh bay")]
        public RectTransform fxLayer;
        [Tooltip("Mau la / lap lanh (tat san), sao ra khi rung")]
        public Image leafTemplate;
        public Image sparkleTemplate;

        [Header("Rung")]
        public float shakeSeconds = 1.4f;
        [Tooltip("Bien do nghieng tan (do)")]
        public float shakeAngle = 7f;
        [Tooltip("So lan lac qua lai moi giay")]
        public float shakeFrequency = 2.6f;

        [Header("Qua rung")]
        [Tooltip("Rung 10 lan: so qua rung (ngau nhien trong khoang, user chot 5–6 — nhieu nhung khong du 10)")]
        public int tenFallMin = 5;
        public int tenFallMax = 6;
        public float fallStart = 0.3f;
        public float fallStagger = 0.12f;
        public float gravity = 2600f;
        [Tooltip("Vung bai co qua roi xuong, toa do trong lop fxLayer (x trai→phai, y tu tren xuong)")]
        public Vector2 groundX = new Vector2(150f, 560f);
        public Vector2 groundY = new Vector2(790f, 835f);
        [Tooltip("Giu canh qua nam tren co truoc khi hien ket qua")]
        public float holdSeconds = 0.45f;

        [Header("La + lap lanh bay ra")]
        public int leafCount = 7;
        public int sparkleCount = 5;
        public float fxSeconds = 1.1f;

        private struct Home
        {
            public Transform parent;
            public int sibling;
            public Vector2 pos;
            public Quaternion rot;
        }

        private Home[] homes;
        private readonly List<int> fallen = new List<int>();
        private Coroutine routine;

        public bool Busy => routine != null;

        private void Awake()
        {
            homes = new Home[fruits.Length];
            for (int i = 0; i < fruits.Length; i++)
            {
                var f = fruits[i];
                if (f == null) continue;
                homes[i] = new Home { parent = f.parent, sibling = f.GetSiblingIndex(), pos = f.anchoredPosition, rot = f.localRotation };
            }
            if (leafTemplate != null) leafTemplate.gameObject.SetActive(false);
            if (sparkleTemplate != null) sparkleTemplate.gameObject.SetActive(false);
        }

        /// <summary>Rung cây. <paramref name="spins"/> = 1 hoặc 10; <paramref name="gold"/> = có nhân vật giới hạn.</summary>
        public void Shake(int spins, bool gold, Action done)
        {
            ResetRig();
            routine = StartCoroutine(ShakeRoutine(FallCount(spins), gold, done));
        }

        /// <summary>Quả đã rụng mọc lại trên tán (gọi khi đóng màn Kết quả).</summary>
        public void Regrow()
        {
            if (routine != null || fallen.Count == 0) return;
            var back = new List<int>(fallen);
            ReturnFruits();
            routine = StartCoroutine(RegrowRoutine(back));
        }

        private int FallCount(int spins)
        {
            if (spins <= 1) return 1;
            int lo = Mathf.Max(1, Mathf.Min(tenFallMin, tenFallMax));
            int hi = Mathf.Max(lo, tenFallMax);
            return UnityEngine.Random.Range(lo, hi + 1);
        }

        private List<int> PickFruits(int count, bool gold)
        {
            var pool = new List<int>();
            for (int i = 0; i < fruits.Length; i++) if (fruits[i] != null && i != goldFruitIndex) pool.Add(i);
            var pick = new List<int>();
            if (gold && goldFruitIndex >= 0 && goldFruitIndex < fruits.Length && fruits[goldFruitIndex] != null)
            {
                pick.Add(goldFruitIndex);
                count--;
            }
            for (int n = 0; n < count && pool.Count > 0; n++)
            {
                int k = UnityEngine.Random.Range(0, pool.Count);
                pick.Add(pool[k]);
                pool.RemoveAt(k);
            }
            return pick;
        }

        private IEnumerator ShakeRoutine(int count, bool gold, Action done)
        {
            var pick = PickFruits(count, gold);
            SpawnBurst(leafTemplate, leafCount, true);
            SpawnBurst(sparkleTemplate, sparkleCount, false);
            Coinpybara.Audio.AudioService.Play("gacha_shake");   // lá xào xạc suốt lúc lắc (user chọn 30/11/2026)

            int dropped = 0;
            float lastLand = 0f;
            for (float t = 0f; t < shakeSeconds || dropped < pick.Count; t += Time.unscaledDeltaTime)
            {
                if (canopy != null)
                {
                    float k = Mathf.Clamp01(t / shakeSeconds);
                    float env = Mathf.Min(1f, t / 0.12f) * (1f - k);
                    canopy.localRotation = Quaternion.Euler(0f, 0f, shakeAngle * env * Mathf.Sin(t * shakeFrequency * Mathf.PI * 2f));
                }
                while (dropped < pick.Count && t >= fallStart + dropped * fallStagger)
                {
                    float land = Drop(pick[dropped]);
                    lastLand = Mathf.Max(lastLand, t + land);
                    dropped++;
                }
                yield return null;
            }
            if (canopy != null) canopy.localRotation = Quaternion.identity;

            float wait = lastLand - shakeSeconds + holdSeconds;
            for (float t = 0f; t < wait; t += Time.unscaledDeltaTime) yield return null;
            routine = null;
            done?.Invoke();
        }

        /// <summary>Tách quả khỏi tán và cho rơi. Trả số giây tới khi nằm yên.</summary>
        private float Drop(int index)
        {
            var f = fruits[index];
            if (f == null || fxLayer == null) return 0f;
            f.SetParent(fxLayer, true);
            fallen.Add(index);
            var from = f.anchoredPosition;
            var to = new Vector2(UnityEngine.Random.Range(groundX.x, groundX.y), -UnityEngine.Random.Range(groundY.x, groundY.y));
            float h = Mathf.Max(1f, from.y - to.y);
            float fall = Mathf.Sqrt(2f * h / gravity);
            StartCoroutine(FallRoutine(f, from, to, fall));
            return fall + 0.35f;
        }

        private IEnumerator FallRoutine(RectTransform f, Vector2 from, Vector2 to, float fall)
        {
            float spin = UnityEngine.Random.Range(-200f, 200f);
            var rot0 = f.localEulerAngles.z;
            for (float t = 0f; t < fall; t += Time.unscaledDeltaTime)
            {
                float k = t / fall;
                f.anchoredPosition = new Vector2(Mathf.Lerp(from.x, to.x, k), from.y - 0.5f * gravity * t * t);
                f.localRotation = Quaternion.Euler(0f, 0f, rot0 + spin * t);
                yield return null;
            }
            Coinpybara.Audio.AudioService.Play("gacha_drop");   // quả chạm cỏ (user chọn 30/11/2026)
            // Nảy nhẹ một lần rồi nằm yên.
            const float bounce = 0.35f, height = 26f;
            for (float t = 0f; t < bounce; t += Time.unscaledDeltaTime)
            {
                float k = t / bounce;
                f.anchoredPosition = to + Vector2.up * (height * 4f * k * (1f - k));
                yield return null;
            }
            f.anchoredPosition = to;
        }

        private IEnumerator RegrowRoutine(List<int> back)
        {
            foreach (var i in back) if (fruits[i] != null) fruits[i].localScale = Vector3.zero;
            const float dur = 0.3f;
            for (float t = 0f; t < dur; t += Time.unscaledDeltaTime)
            {
                float k = t / dur;
                float s = 1f + 0.15f * Mathf.Sin(k * Mathf.PI) - (1f - k) * (1f - k);   // nở ra hơi quá rồi về 1
                foreach (var i in back) if (fruits[i] != null) fruits[i].localScale = Vector3.one * Mathf.Max(0f, s);
                yield return null;
            }
            foreach (var i in back) if (fruits[i] != null) fruits[i].localScale = Vector3.one;
            routine = null;
        }

        /// <summary>Dừng mọi hoạt ảnh, xoá lá / lấp lánh còn bay, trả tán và quả về tư thế nghỉ.</summary>
        private void ResetRig()
        {
            StopAllCoroutines();
            routine = null;
            needsReset = false;
            if (canopy != null) canopy.localRotation = Quaternion.identity;
            ReturnFruits();
            if (fxLayer == null) return;
            for (int i = fxLayer.childCount - 1; i >= 0; i--)
            {
                var ch = fxLayer.GetChild(i);
                bool isTemplate = (leafTemplate != null && ch == leafTemplate.transform) || (sparkleTemplate != null && ch == sparkleTemplate.transform);
                if (!isTemplate && Array.IndexOf(fruits, ch as RectTransform) < 0) Destroy(ch.gameObject);
            }
        }

        private void ReturnFruits()
        {
            foreach (var i in fallen)
            {
                var f = fruits[i];
                if (f == null) continue;
                f.SetParent(homes[i].parent, false);
                f.SetSiblingIndex(homes[i].sibling);
                f.anchoredPosition = homes[i].pos;
                f.localRotation = homes[i].rot;
                f.localScale = Vector3.one;
            }
            fallen.Clear();
        }

        // ---------- Lá / lấp lánh bay ra từ tán ----------

        private void SpawnBurst(Image template, int count, bool leaf)
        {
            if (template == null || fxLayer == null || canopy == null) return;
            var area = canopy.rect;
            for (int i = 0; i < count; i++)
            {
                var img = Instantiate(template, fxLayer);
                img.gameObject.SetActive(true);
                var rt = img.rectTransform;
                // Điểm xuất phát rải trên nửa trên của tán (toạ độ tán → lớp fx).
                var local = new Vector2(UnityEngine.Random.Range(area.xMin + area.width * 0.15f, area.xMax - area.width * 0.15f),
                                        UnityEngine.Random.Range(area.center.y, area.yMax - area.height * 0.1f));
                rt.position = canopy.TransformPoint(local);
                StartCoroutine(BurstRoutine(rt, img, leaf));
            }
        }

        private IEnumerator BurstRoutine(RectTransform rt, Image img, bool leaf)
        {
            var from = rt.anchoredPosition;
            float dir = from.x < (fxLayer.rect.width * 0.5f) ? -1f : 1f;
            var vel = leaf
                ? new Vector2(dir * UnityEngine.Random.Range(80f, 240f), UnityEngine.Random.Range(60f, 180f))
                : new Vector2(dir * UnityEngine.Random.Range(120f, 320f), UnityEngine.Random.Range(160f, 320f));
            float g = leaf ? 520f : 260f;
            float spin = UnityEngine.Random.Range(-260f, 260f);
            float life = fxSeconds * UnityEngine.Random.Range(0.8f, 1.15f);
            float delay = UnityEngine.Random.Range(0f, 0.35f);
            var c = img.color;
            img.color = new Color(c.r, c.g, c.b, 0f);
            for (float t = 0f; t < delay; t += Time.unscaledDeltaTime) yield return null;

            for (float t = 0f; t < life; t += Time.unscaledDeltaTime)
            {
                float k = t / life;
                rt.anchoredPosition = from + vel * t + Vector2.down * (0.5f * g * t * t);
                rt.localRotation = Quaternion.Euler(0f, 0f, spin * t);
                float a = k < 0.15f ? k / 0.15f : 1f - Mathf.InverseLerp(0.55f, 1f, k);
                img.color = new Color(c.r, c.g, c.b, c.a * a);
                if (!leaf) rt.localScale = Vector3.one * (0.6f + 0.6f * Mathf.Sin(k * Mathf.PI));
                yield return null;
            }
            Destroy(rt.gameObject);
        }

        // Đổi tab khi quả còn nằm dưới cỏ: lần sau mở lại tab thì cây nguyên vẹn. Không đổi cha trong OnDisable
        // (Unity cấm sửa cây object khi cha đang tắt) — dọn ở Update đầu tiên sau khi bật lại, trước lúc vẽ.
        private bool needsReset;

        private void OnDisable()
        {
            StopAllCoroutines();
            routine = null;
            needsReset = true;
        }

        private void Update()
        {
            if (needsReset) ResetRig();
        }
    }
}
