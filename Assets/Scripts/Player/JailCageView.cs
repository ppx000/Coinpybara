using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Coinpybara.Core;

namespace Coinpybara.Player
{
    /// <summary>
    /// Lồng sắt cho capy đang ở tù:
    /// - Vào tù (đầu vòng): lồng rơi từ trên xuống chụp lấy capy, nảy một cái, bụi bung ra.
    /// - Bị bỏ lượt vì đang ở tù: lồng rung bần bật, capy lắc đầu.
    /// - Ra tù: lồng nhấc bổng lên rồi biến mất, capy nhảy cẫng.
    /// Trong lúc ở tù, capy không đi lại được (tắt TapToMove / CapyWander).
    ///
    /// Một component lo cả 4 người, đặt trên [GameFX]. Lồng dựng lúc chạy bằng khối có sẵn,
    /// cỡ đo theo chính con capy (cả mây) nên đổi model capy vẫn vừa.
    /// </summary>
    public class JailCageView : MonoBehaviour
    {
        [Header("Long sat")]
        [Tooltip("Material song sat. De trong thi dung material mac dinh, to mau Bar Color.")]
        [SerializeField] private Material barMaterial;
        [SerializeField] private Color barColor = new Color(0.22f, 0.22f, 0.25f);
        [SerializeField] private int barCount = 10;
        [SerializeField] private float barThickness = 0.08f;
        [Tooltip("Long rong hon capy bao nhieu lan")]
        [SerializeField] private float widthPadding = 1.15f;
        [Tooltip("Long cao hon capy bao nhieu lan")]
        [SerializeField] private float heightPadding = 1.12f;

        [Header("Nhip")]
        [Tooltip("Long roi tu do cao nay (don vi world, tinh tu chan long)")]
        [SerializeField] private float dropHeight = 7f;
        [SerializeField] private float dropSeconds = 0.4f;
        [SerializeField] private float liftSeconds = 0.5f;
        [SerializeField] private float rattleSeconds = 0.6f;
        [Tooltip("Capy nhay cao bao nhieu luc ra tu")]
        [SerializeField] private float releaseHopHeight = 0.6f;

        [Header("Di chuyen")]
        [Tooltip("Dang o tu thi capy dung yen, khong di dao / khong cham de di duoc")]
        [SerializeField] private bool lockMovement = true;

        private class Cage
        {
            public PlayerController player;
            public Transform anchor;      // capy (gốc di chuyển)
            public GameObject root;       // lồng, con của capy
            public float height;
            public bool shown;
            public Coroutine anim;
        }

        private readonly Dictionary<PlayerController, Cage> cages = new Dictionary<PlayerController, Cage>();

        private void Start()
        {
            if (TurnManager.Instance == null) return;
            TurnManager.Instance.OnPlayersSetup -= Track;
            TurnManager.Instance.OnPlayersSetup += Track;
            TurnManager.Instance.OnPlayerSkippedJail -= HandleSkipped;
            TurnManager.Instance.OnPlayerSkippedJail += HandleSkipped;
            if (TurnManager.Instance.Players != null) Track(TurnManager.Instance.Players);
        }

        private void OnDestroy()
        {
            if (TurnManager.Instance != null)
            {
                TurnManager.Instance.OnPlayersSetup -= Track;
                TurnManager.Instance.OnPlayerSkippedJail -= HandleSkipped;
            }
            Untrack();
        }

        private void Track(List<PlayerController> players)
        {
            Untrack();
            if (players == null) return;
            foreach (var p in players)
            {
                if (p == null) continue;
                cages[p] = new Cage { player = p };
                p.OnPlayerStatusChanged += HandleStatus;
            }
        }

        private void Untrack()
        {
            foreach (var c in cages.Values)
            {
                if (c.player != null) c.player.OnPlayerStatusChanged -= HandleStatus;
                if (c.root != null) Destroy(c.root);
                SetMovementLocked(c, false);
            }
            cages.Clear();
        }

        // ============================================================
        //  SU KIEN
        // ============================================================

        private void HandleStatus(PlayerController p)
        {
            if (!cages.TryGetValue(p, out var c) || p.IsInJail == c.shown) return;

            c.shown = p.IsInJail;
            Play(c, c.shown ? DropRoutine(c) : LiftRoutine(c));
        }

        private void HandleSkipped(PlayerController p)
        {
            if (cages.TryGetValue(p, out var c) && c.shown) Play(c, RattleRoutine(c));
        }

        /// <summary>
        /// Xếp hàng sau hoạt ảnh đang chạy, KHÔNG cắt ngang: Drop/Lift giữ PresentationGate, mà
        /// StopCoroutine giữa chừng thì khối finally không chạy — chốt bị kẹt tới hết ván.
        /// </summary>
        private void Play(Cage c, IEnumerator routine)
        {
            if (!isActiveAndEnabled) return;
            c.anim = StartCoroutine(After(c.anim, routine));
        }

        private static IEnumerator After(Coroutine previous, IEnumerator next)
        {
            if (previous != null) yield return previous;
            yield return next;
        }

        // ============================================================
        //  HOAT ANH
        // ============================================================

        private IEnumerator DropRoutine(Cage c)
        {
            if (!EnsureCage(c)) yield break;

            SetMovementLocked(c, true);
            PresentationGate.Acquire();
            try
            {
                var t = c.root.transform;
                c.root.SetActive(true);
                t.localScale = Vector3.one;
                float scaleY = Mathf.Max(0.0001f, c.anchor.lossyScale.y);
                Vector3 up = Vector3.up * (dropHeight / scaleY);

                // Rơi tự do: chậm lúc đầu, nhanh dần.
                float e = 0f;
                while (e < dropSeconds)
                {
                    e += Time.deltaTime;
                    float k = Mathf.Clamp01(e / dropSeconds);
                    t.localPosition = up * (1f - k * k);
                    yield return null;
                }
                t.localPosition = Vector3.zero;
                Effects.ArenaFx.JailSlam(c.anchor.position);

                // Nảy một cái rồi đứng yên, kèm bẹp nhẹ.
                const float bounce = 0.22f;
                Vector3 hop = Vector3.up * (0.25f / scaleY);
                e = 0f;
                while (e < bounce)
                {
                    e += Time.deltaTime;
                    float k = Mathf.Clamp01(e / bounce);
                    t.localPosition = hop * Mathf.Sin(k * Mathf.PI);
                    float squash = 0.08f * Mathf.Sin(k * Mathf.PI);
                    t.localScale = new Vector3(1f + squash, 1f - squash, 1f + squash);
                    yield return null;
                }
                t.localPosition = Vector3.zero;
                t.localScale = Vector3.one;
            }
            finally
            {
                PresentationGate.Release();
            }
        }

        private IEnumerator LiftRoutine(Cage c)
        {
            if (c.root == null) { SetMovementLocked(c, false); yield break; }

            PresentationGate.Acquire();
            try
            {
                var t = c.root.transform;
                float scaleY = Mathf.Max(0.0001f, c.anchor.lossyScale.y);
                Vector3 up = Vector3.up * (dropHeight / scaleY);
                Vector3 start = t.localPosition;

                Effects.ArenaFx.JailRelease(c.anchor.position + Vector3.up * c.height * 0.5f);

                // Nhấc bổng: nhanh dần, đồng thời thu nhỏ lại để biến mất trên không.
                float e = 0f;
                while (e < liftSeconds)
                {
                    e += Time.deltaTime;
                    float k = Mathf.Clamp01(e / liftSeconds);
                    t.localPosition = start + up * (k * k);
                    t.localScale = Vector3.one * (1f - 0.6f * k);
                    yield return null;
                }
                c.root.SetActive(false);
                t.localPosition = Vector3.zero;
                t.localScale = Vector3.one;
            }
            finally
            {
                PresentationGate.Release();
                SetMovementLocked(c, false);
            }

            // Capy nhảy mừng — trên con Model, vì Visual/Rider đã có CapyCloudRider điều khiển.
            var model = ModelOf(c);
            if (model == null) yield break;
            Vector3 basePos = model.localPosition;
            float scaleM = Mathf.Max(0.0001f, model.lossyScale.y / Mathf.Max(0.0001f, model.localScale.y));
            const float hopSeconds = 0.45f;
            float h = 0f;
            while (h < hopSeconds && model != null)
            {
                h += Time.deltaTime;
                float k = Mathf.Clamp01(h / hopSeconds);
                model.localPosition = basePos + Vector3.up * (releaseHopHeight / scaleM) * 4f * k * (1f - k);
                yield return null;
            }
            if (model != null) model.localPosition = basePos;
        }

        private IEnumerator RattleRoutine(Cage c)
        {
            if (c.root == null || !c.root.activeSelf) yield break;
            var t = c.root.transform;
            var model = ModelOf(c);
            Quaternion modelRot = (model != null) ? model.localRotation : Quaternion.identity;
            float scaleY = Mathf.Max(0.0001f, c.anchor.lossyScale.y);

            float e = 0f;
            while (e < rattleSeconds)
            {
                e += Time.deltaTime;
                float k = Mathf.Clamp01(e / rattleSeconds);
                float fade = 1f - k;

                // Lồng rung ngang bần bật.
                Vector2 j = Random.insideUnitCircle * (0.07f / scaleY) * fade;
                t.localPosition = new Vector3(j.x, 0f, j.y);

                // Capy lắc đầu: xoay qua lại quanh trục đứng.
                if (model != null)
                    model.localRotation = modelRot * Quaternion.Euler(0f, Mathf.Sin(k * Mathf.PI * 6f) * 25f * fade, 0f);
                yield return null;
            }
            t.localPosition = Vector3.zero;
            if (model != null) model.localRotation = modelRot;
        }

        // ============================================================
        //  DUNG LONG
        // ============================================================

        private bool EnsureCage(Cage c)
        {
            if (c.root != null) return true;

            var station = Player3DStation.Find(c.player.playerId);
            if (station == null) return false;
            c.anchor = station.HomeAnchor;

            // Đo con capy (cả mây) bằng khung bao trong toạ độ world.
            var renderers = c.anchor.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0) return false;
            var b = renderers[0].bounds;
            foreach (var r in renderers) b.Encapsulate(r.bounds);

            // Lồng là con của capy để đi theo nó. Đổi mọi số đo sang toạ độ cục bộ của capy
            // (capy có thể đang xoay mặt và có cỡ khác 1).
            float inv = 1f / Mathf.Max(0.0001f, c.anchor.lossyScale.y);
            float radius = Mathf.Max(b.extents.x, b.extents.z) * widthPadding * inv;
            float height = b.size.y * heightPadding * inv;
            float thick = barThickness * inv;
            Vector3 bottom = c.anchor.InverseTransformPoint(new Vector3(b.center.x, b.min.y, b.center.z));
            c.height = b.size.y * heightPadding;

            var root = new GameObject($"JailCage_{c.player.playerId}");
            root.transform.SetParent(c.anchor, false);
            root.transform.localPosition = Vector3.zero;
            root.transform.localRotation = Quaternion.identity;

            var mat = SharedBarMaterial();

            for (int i = 0; i < barCount; i++)
            {
                float a = i * Mathf.PI * 2f / barCount;
                var p = bottom + new Vector3(Mathf.Cos(a) * radius, height * 0.5f, Mathf.Sin(a) * radius);
                // Khối trụ có sẵn cao 2 đơn vị → scale Y = nửa chiều cao.
                Part(root.transform, PrimitiveType.Cylinder, "Bar", p, Quaternion.identity,
                     new Vector3(thick, height * 0.5f, thick), mat);
            }

            // Vành dưới, vành trên, nắp.
            Ring(root.transform, bottom + Vector3.up * thick, radius, thick, mat);
            Ring(root.transform, bottom + Vector3.up * height, radius, thick, mat);
            Part(root.transform, PrimitiveType.Cylinder, "Lid",
                 bottom + Vector3.up * (height + thick * 0.5f), Quaternion.identity,
                 new Vector3(radius * 2f + thick, thick * 0.5f, radius * 2f + thick), mat);

            root.SetActive(false);
            c.root = root;
            return true;
        }

        /// <summary>Vành tròn ghép từ các đoạn hộp nối đầu các song. Mọi số đều là toạ độ cục bộ của capy.</summary>
        private void Ring(Transform parent, Vector3 center, float radius, float thick, Material mat)
        {
            int n = Mathf.Max(barCount, 8);
            float seg = 2f * radius * Mathf.Sin(Mathf.PI / n) + thick;
            for (int i = 0; i < n; i++)
            {
                float a = (i + 0.5f) * Mathf.PI * 2f / n;
                var p = center + new Vector3(Mathf.Cos(a) * radius, 0f, Mathf.Sin(a) * radius);
                // Đoạn vành nằm tiếp tuyến với vòng tròn.
                var rot = Quaternion.LookRotation(new Vector3(-Mathf.Sin(a), 0f, Mathf.Cos(a)));
                Part(parent, PrimitiveType.Cube, "Ring", p, rot, new Vector3(thick, thick, seg), mat);
            }
        }

        private static void Part(Transform parent, PrimitiveType type, string name, Vector3 localPos,
                                 Quaternion localRot, Vector3 localScale, Material mat)
        {
            var g = GameObject.CreatePrimitive(type);
            g.name = name;
            // Bỏ collider: lồng không được chắn tia chạm xuống sân hay vào thẻ bài.
            var col = g.GetComponent<Collider>();
            if (col != null) Destroy(col);
            g.transform.SetParent(parent, false);
            g.transform.localPosition = localPos;
            g.transform.localRotation = localRot;
            g.transform.localScale = localScale;
            var r = g.GetComponent<Renderer>();
            if (mat != null) r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        private Material runtimeMat;

        private Material SharedBarMaterial()
        {
            if (barMaterial != null) return barMaterial;
            if (runtimeMat != null) return runtimeMat;

            // Không có material thì mượn material mặc định của khối có sẵn (đúng pipeline đang dùng).
            var probe = GameObject.CreatePrimitive(PrimitiveType.Cube);
            runtimeMat = new Material(probe.GetComponent<Renderer>().sharedMaterial) { color = barColor };
            Destroy(probe);
            return runtimeMat;
        }

        private static Transform ModelOf(Cage c)
        {
            if (c.anchor == null) return null;
            return c.anchor.Find("Visual/Rider/Model") ?? c.anchor.Find("Visual/Rider");
        }

        private void SetMovementLocked(Cage c, bool locked)
        {
            if (!lockMovement || c.anchor == null) return;

            var mover = c.anchor.GetComponent<CapyMover>();
            if (locked && mover != null) mover.Stop();

            var tap = c.anchor.GetComponent<TapToMove>();
            if (tap != null) tap.enabled = !locked;
            var wander = c.anchor.GetComponent<CapyWander>();
            if (wander != null) wander.enabled = !locked;
        }
    }
}
