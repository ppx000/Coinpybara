using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Coinpybara.Core;

namespace Coinpybara.Player
{
    /// <summary>
    /// Lồng sắt cho capy đang ở tù:
    /// - Vào tù (đầu vòng): capy bị lôi trượt lùi về góc sân của mình (điểm xuất phát Spawn_*), rồi lồng rơi từ trên
    ///   xuống chụp lấy, nảy một cái, bụi bung ra.
    /// - Bị bỏ lượt vì đang ở tù: lồng rung bần bật, capy lắc đầu.
    /// - Ra tù: lồng nhấc bổng lên rồi biến mất, capy nhảy cẫng — đứng ở góc, đi lại bình thường.
    ///
    /// Chống chụp hụt (user dặn 29/11/2026): khoá NGAY lúc bị giam (không chờ hoạt ảnh trước), khoá ở chính CapyMover
    /// (CapyMover.Locked bỏ qua mọi lệnh đi), tắt TapToMove / CapyWander; lồng đứng cố định ở góc, capy bị ghim đúng tâm
    /// lồng mỗi frame tới khi lồng nhấc lên hẳn.
    ///
    /// Đáy lồng = mặt sân (tia chiếu xuống ArenaFloor), không theo khung bao capy — mây nhấp nhô và hạt lấp lánh bay ở
    /// toạ độ world từng làm lồng chìm dưới bàn. Cỡ lồng đo theo mô hình capy + mây (bỏ hạt).
    ///
    /// Một component lo cả 4 người, đặt trên [GameFX] (Coinpybara ▸ Dựng hiệu ứng ván đấu). Lồng dựng lúc chạy.
    /// </summary>
    public class JailCageView : MonoBehaviour
    {
        [Header("Long sat")]
        [Tooltip("Material song sat. De trong thi dung material mac dinh, to mau Bar Color.")]
        [SerializeField] private Material barMaterial;
        [SerializeField] private Color barColor = new Color(0.22f, 0.22f, 0.25f);
        [Tooltip("So song quanh long (29/11/2026: 10 → 16 cho tron hon)")]
        [SerializeField] private int barTotal = 16;
        [Tooltip("So doan cua vanh tron + nap — cang nhieu cang tron")]
        [SerializeField] private int roundSegments = 48;
        [SerializeField] private float barThickness = 0.08f;
        [Tooltip("Co nap kin tren dinh. Tat (mac dinh, user thu 29/11/2026): chi vanh tron noi dau cac song, do che ban choi.")]
        [SerializeField] private bool closedTop = false;
        [Tooltip("Long rong hon capy bao nhieu lan")]
        [SerializeField] private float widthPadding = 1.15f;
        [Tooltip("Chieu cao long = (dinh khung bao capy - mat san) x he so nay. Khung bao capy (skinned) rong hon hinh that, " +
                 "nen 0,9 cho dinh long cao hon dau capy mot chut (29/11/2026: ha tu 1,12 theo user).")]
        [SerializeField] private float heightFactor = 0.9f;

        [Header("Nhip")]
        [Tooltip("Capy bi loi ve goc trong bay nhieu giay")]
        [SerializeField] private float pullSeconds = 0.6f;
        [Tooltip("Long roi tu do cao nay (don vi world, tinh tu chan long)")]
        [SerializeField] private float dropHeight = 7f;
        [SerializeField] private float dropSeconds = 0.4f;
        [SerializeField] private float liftSeconds = 0.5f;
        [SerializeField] private float rattleSeconds = 0.6f;
        [Tooltip("Capy nhay cao bao nhieu luc ra tu")]
        [SerializeField] private float releaseHopHeight = 0.6f;

        [Header("Goc giam")]
        [Tooltip("Ten diem xuat phat o goc san cua ghe 0..3 (ArenaBuilder: Spawn_Bottom / Left / Top / Right)")]
        [SerializeField] private string[] cornerNames = { "Spawn_Bottom", "Spawn_Left", "Spawn_Top", "Spawn_Right" };

        private class Cage
        {
            public PlayerController player;
            public Transform anchor;      // capy (gốc di chuyển)
            public GameObject root;       // lồng — đứng riêng trong world, không bám capy
            public float height;
            public bool shown;
            /// <summary>Đang khoá di chuyển (từ lúc bị giam tới khi lồng nhấc lên hẳn).</summary>
            public bool locked;
            /// <summary>Đã kéo tới góc: từ đây capy bị ghim ở <see cref="spot"/> mỗi frame.</summary>
            public bool pinned;
            public Vector3 spot;
            public Coroutine anim;
        }

        private readonly Dictionary<PlayerController, Cage> cages = new Dictionary<PlayerController, Cage>();

        private void Start()
        {
            MatchFeed.OnEvent -= HandleEvent;
            MatchFeed.OnEvent += HandleEvent;
            if (GameManager.Instance != null && GameManager.Instance.Players.Count > 0) Track(GameManager.Instance.Players);
        }

        private void OnDestroy()
        {
            MatchFeed.OnEvent -= HandleEvent;
            Untrack();
        }

        private void HandleEvent(Coinpybara.Rules.MatchEvent e)
        {
            switch (e)
            {
                case PlayersReady r: Track(r.players); break;
                case Coinpybara.Rules.TurnSkippedJail s: HandleSkipped(MatchFeed.Player(s.player)); break;
            }
        }

        private void Track(List<PlayerController> players)
        {
            Untrack();
            if (players == null) return;
            foreach (var p in players)
            {
                if (p == null) continue;
                var c = new Cage { player = p };
                cages[p] = c;
                p.OnPlayerStatusChanged += HandleStatus;
                // Vào lại ván / dựng lại bàn giữa lúc đang ở tù: trạng thái tù đã có sẵn từ ảnh chụp (báo đổi trạng thái
                // phát trước lúc view này nghe) → lồng đứng sẵn, không chạy hoạt ảnh (30/11/2026).
                if (p.IsInJail) ShowJailedNow(c);
            }
        }

        /// <summary>Lồng đứng sẵn ở góc, capy trong lồng, khoá đi lại — như lúc hoạt ảnh vào tù đã chạy xong.</summary>
        private void ShowJailedNow(Cage c)
        {
            c.shown = true;   // như HandleStatus: lúc ra tù LiftRoutine nhấc lồng và mở khoá
            if (!Lock(c) || !EnsureCage(c)) return;   // Lock / EnsureCage đã Debug.LogError
            var a = c.anchor.position;
            c.anchor.position = new Vector3(c.spot.x, a.y, c.spot.z);
            c.pinned = true;
            var t = c.root.transform;
            t.position = new Vector3(c.spot.x, t.position.y, c.spot.z);
            t.localScale = Vector3.one;
            c.root.SetActive(true);
        }

        private void Untrack()
        {
            foreach (var c in cages.Values)
            {
                if (c.player != null) c.player.OnPlayerStatusChanged -= HandleStatus;
                if (c.root != null) Destroy(c.root);
                Unlock(c);
            }
            cages.Clear();
        }

        /// <summary>Đang ghim: capy đứng đúng tâm lồng, dù có gì khác dời nó (chạy sau Update của mọi thứ).</summary>
        private void LateUpdate()
        {
            foreach (var c in cages.Values)
            {
                if (!c.pinned || c.anchor == null) continue;
                var p = c.anchor.position;
                if (p.x != c.spot.x || p.z != c.spot.z) c.anchor.position = new Vector3(c.spot.x, p.y, c.spot.z);
            }
        }

        // ============================================================
        //  SU KIEN
        // ============================================================

        private void HandleStatus(PlayerController p)
        {
            if (!cages.TryGetValue(p, out var c) || p.IsInJail == c.shown) return;

            c.shown = p.IsInJail;
            if (c.shown)
            {
                // Khoá ngay, không đợi hoạt ảnh trước chạy xong — kẻo người chơi kịp chạm đi chỗ khác.
                if (!Lock(c)) return;
                Play(c, JailRoutine(c));
            }
            else Play(c, LiftRoutine(c));
        }

        private void HandleSkipped(PlayerController p)
        {
            if (cages.TryGetValue(p, out var c) && c.shown) Play(c, RattleRoutine(c));
        }

        /// <summary>
        /// Xếp hàng sau hoạt ảnh đang chạy, KHÔNG cắt ngang: các hoạt ảnh giữ PresentationGate, mà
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
        //  KHOA DI CHUYEN
        // ============================================================

        private bool Lock(Cage c)
        {
            if (c.anchor == null)
            {
                var station = Player3DStation.Find(c.player.playerId);
                if (station == null)
                {
                    Debug.LogError($"[JailCageView] Không thấy Player3DStation của ghế {c.player.playerId} — không dựng được lồng.");
                    return false;
                }
                c.anchor = station.HomeAnchor;
            }
            var corner = Corner(c.player.playerId);
            if (corner == null) return false;
            c.spot = new Vector3(corner.position.x, c.anchor.position.y, corner.position.z);
            c.locked = true;
            SetMovement(c, false);
            return true;
        }

        private void Unlock(Cage c)
        {
            c.pinned = false;
            if (!c.locked) return;
            c.locked = false;
            SetMovement(c, true);
        }

        private static void SetMovement(Cage c, bool free)
        {
            if (c.anchor == null) return;
            var mover = c.anchor.GetComponent<CapyMover>();
            if (mover != null) mover.Locked = !free;
            var tap = c.anchor.GetComponent<TapToMove>();
            if (tap != null) tap.enabled = free;
            var wander = c.anchor.GetComponent<CapyWander>();
            if (wander != null) wander.enabled = free;
        }

        private Transform Corner(int seat)
        {
            string name = seat >= 0 && seat < cornerNames.Length ? cornerNames[seat] : null;
            var go = string.IsNullOrEmpty(name) ? null : GameObject.Find(name);
            if (go == null)
                Debug.LogError($"[JailCageView] Không thấy điểm góc \"{name}\" của ghế {seat} trong scene — chạy Coinpybara ▸ Dựng sân đấu.");
            return go != null ? go.transform : null;
        }

        // ============================================================
        //  HOAT ANH
        // ============================================================

        /// <summary>Lôi capy trượt lùi về góc (giữ hướng đang đứng), ghim lại, rồi lồng rơi xuống chụp.</summary>
        private IEnumerator JailRoutine(Cage c)
        {
            if (!c.shown) yield break;   // đã ra tù trước khi tới lượt hoạt ảnh này
            if (!EnsureCage(c)) yield break;

            PresentationGate.Acquire();
            try
            {
                // Kéo về góc. Hoạt ảnh trước (nếu có) đã xong, nên lấy vị trí ngay lúc này.
                Vector3 from = c.anchor.position;
                Vector3 to = new Vector3(c.spot.x, from.y, c.spot.z);
                float e = 0f;
                while (e < pullSeconds && c.anchor != null)
                {
                    e += Time.deltaTime;
                    float k = Mathf.Clamp01(e / pullSeconds);
                    k = k * k * (3f - 2f * k);   // chậm – nhanh – chậm như bị giật dây lôi đi
                    c.anchor.position = Vector3.LerpUnclamped(from, to, k);
                    yield return null;
                }
                if (c.anchor == null) yield break;
                c.anchor.position = to;
                c.pinned = true;

                // Lồng đứng giữa góc, đáy chạm mặt sân.
                var t = c.root.transform;
                var ground = new Vector3(c.spot.x, c.root.transform.position.y, c.spot.z);
                c.root.SetActive(true);
                t.localScale = Vector3.one;

                // Rơi tự do: chậm lúc đầu, nhanh dần.
                e = 0f;
                while (e < dropSeconds)
                {
                    e += Time.deltaTime;
                    float k = Mathf.Clamp01(e / dropSeconds);
                    t.position = ground + Vector3.up * (dropHeight * (1f - k * k));
                    yield return null;
                }
                t.position = ground;
                Effects.ArenaFx.JailSlam(ground);
                Coinpybara.Audio.MatchAudio.Jailed(c.player);   // lồng sập (jail_in), cùng khung bụi tung

                // Nảy một cái rồi đứng yên, kèm bẹp nhẹ.
                const float bounce = 0.22f;
                e = 0f;
                while (e < bounce)
                {
                    e += Time.deltaTime;
                    float k = Mathf.Clamp01(e / bounce);
                    t.position = ground + Vector3.up * (0.25f * Mathf.Sin(k * Mathf.PI));
                    float squash = 0.08f * Mathf.Sin(k * Mathf.PI);
                    t.localScale = new Vector3(1f + squash, 1f - squash, 1f + squash);
                    yield return null;
                }
                t.position = ground;
                t.localScale = Vector3.one;
            }
            finally
            {
                PresentationGate.Release();
            }
        }

        private IEnumerator LiftRoutine(Cage c)
        {
            if (c.root == null || !c.root.activeSelf)
            {
                if (!c.shown) Unlock(c);
                yield break;
            }

            PresentationGate.Acquire();
            try
            {
                var t = c.root.transform;
                Vector3 start = t.position;
                Effects.ArenaFx.JailRelease(start + Vector3.up * c.height * 0.5f);

                // Nhấc bổng: nhanh dần, đồng thời thu nhỏ lại để biến mất trên không.
                float e = 0f;
                while (e < liftSeconds)
                {
                    e += Time.deltaTime;
                    float k = Mathf.Clamp01(e / liftSeconds);
                    t.position = start + Vector3.up * (dropHeight * k * k);
                    t.localScale = Vector3.one * (1f - 0.6f * k);
                    yield return null;
                }
                c.root.SetActive(false);
                t.position = start;
                t.localScale = Vector3.one;
            }
            finally
            {
                PresentationGate.Release();
                // Bị giam lại ngay (đã khoá lại ở HandleStatus) thì giữ khoá.
                if (!c.shown) Unlock(c);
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
            Vector3 basePos = t.position;
            var model = ModelOf(c);
            Quaternion modelRot = (model != null) ? model.localRotation : Quaternion.identity;

            float e = 0f;
            while (e < rattleSeconds)
            {
                e += Time.deltaTime;
                float k = Mathf.Clamp01(e / rattleSeconds);
                float fade = 1f - k;

                // Lồng rung ngang bần bật.
                Vector2 j = Random.insideUnitCircle * 0.07f * fade;
                t.position = basePos + new Vector3(j.x, 0f, j.y);

                // Capy lắc đầu: xoay qua lại quanh trục đứng.
                if (model != null)
                    model.localRotation = modelRot * Quaternion.Euler(0f, Mathf.Sin(k * Mathf.PI * 6f) * 25f * fade, 0f);
                yield return null;
            }
            t.position = basePos;
            if (model != null) model.localRotation = modelRot;
        }

        // ============================================================
        //  DUNG LONG
        // ============================================================

        /// <summary>
        /// Dựng lồng (một lần) ở góc của ghế, đáy đúng mặt sân. Cỡ đo theo mô hình capy + mây — bỏ hạt lấp lánh
        /// (ParticleSystem bay ở toạ độ world, kéo khung bao lệch đi).
        /// </summary>
        private bool EnsureCage(Cage c)
        {
            if (c.root != null)
            {
                var p = c.root.transform.position;
                c.root.transform.position = new Vector3(c.spot.x, p.y, c.spot.z);
                return true;
            }

            float? floor = FloorY(c.spot);
            if (floor == null) return false;

            bool any = false;
            var b = new Bounds();
            foreach (var r in c.anchor.GetComponentsInChildren<Renderer>())
            {
                if (!(r is MeshRenderer) && !(r is SkinnedMeshRenderer)) continue;
                if (!any) { b = r.bounds; any = true; }
                else b.Encapsulate(r.bounds);
            }
            if (!any)
            {
                Debug.LogError($"[JailCageView] Capy ghế {c.player.playerId} không có mô hình nào để đo cỡ lồng.");
                return false;
            }

            float radius = Mathf.Max(b.extents.x, b.extents.z) * widthPadding;
            float height = Mathf.Max(0.5f, b.max.y - floor.Value) * heightFactor;
            float thick = barThickness;
            c.height = height;

            var root = new GameObject($"JailCage_{c.player.playerId}");
            root.transform.SetParent(transform, false);
            root.transform.position = new Vector3(c.spot.x, floor.Value, c.spot.z);
            root.transform.rotation = Quaternion.identity;
            root.transform.localScale = Vector3.one;

            var mat = SharedBarMaterial();
            int bars = Mathf.Max(6, barTotal);
            for (int i = 0; i < bars; i++)
            {
                float a = i * Mathf.PI * 2f / bars;
                var p = new Vector3(Mathf.Cos(a) * radius, height * 0.5f, Mathf.Sin(a) * radius);
                // Khối trụ có sẵn cao 2 đơn vị → scale Y = nửa chiều cao.
                Primitive(root.transform, PrimitiveType.Cylinder, "Bar", p, new Vector3(thick, height * 0.5f, thick), mat);
            }

            // Vành dưới, vành trên: ống tròn liền (không ghép hộp) nối đầu các song. Nắp kín chỉ khi bật closedTop.
            int seg = Mathf.Max(16, roundSegments);
            MeshPart(root.transform, "RingBottom", Torus(radius, thick * 0.6f, seg, 10), new Vector3(0f, thick * 0.6f, 0f), mat);
            MeshPart(root.transform, "RingTop", Torus(radius, thick * 0.6f, seg, 10), new Vector3(0f, height, 0f), mat);
            if (closedTop)
                MeshPart(root.transform, "Lid", Disc(radius + thick * 0.5f, thick * 0.5f, seg), new Vector3(0f, height + thick * 0.5f, 0f), mat);

            root.SetActive(false);
            c.root = root;
            return true;
        }

        /// <summary>Độ cao mặt sân tại điểm này: tia chiếu xuống, lấy chỗ chạm collider mặt sân (TapToMove.groundCollider).</summary>
        private static float? FloorY(Vector3 at)
        {
            Collider ground = null;
            foreach (var tap in FindObjectsOfType<TapToMove>(true))
                if (tap.groundCollider != null) { ground = tap.groundCollider; break; }
            if (ground == null)
            {
                Debug.LogError("[JailCageView] Không có collider mặt sân (TapToMove.groundCollider) — chạy Coinpybara ▸ Dựng sân đấu.");
                return null;
            }
            var ray = new Ray(new Vector3(at.x, ground.bounds.max.y + 10f, at.z), Vector3.down);
            if (ground.Raycast(ray, out var hit, 100f)) return hit.point.y;
            Debug.LogError($"[JailCageView] Góc giam ({at.x:0.00}, {at.z:0.00}) nằm ngoài mặt sân.");
            return null;
        }

        private static void Primitive(Transform parent, PrimitiveType type, string name, Vector3 localPos, Vector3 localScale, Material mat)
        {
            var g = GameObject.CreatePrimitive(type);
            g.name = name;
            // Bỏ collider: lồng không được chắn tia chạm xuống sân hay vào thẻ bài.
            var col = g.GetComponent<Collider>();
            if (col != null) Destroy(col);
            g.transform.SetParent(parent, false);
            g.transform.localPosition = localPos;
            g.transform.localScale = localScale;
            var r = g.GetComponent<Renderer>();
            if (mat != null) r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        private static void MeshPart(Transform parent, string name, Mesh mesh, Vector3 localPos, Material mat)
        {
            var g = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            g.transform.SetParent(parent, false);
            g.transform.localPosition = localPos;
            g.GetComponent<MeshFilter>().sharedMesh = mesh;
            var r = g.GetComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        /// <summary>Vòng ống tròn nằm ngang (bán kính vòng <paramref name="R"/>, bán kính ống <paramref name="r"/>).</summary>
        private static Mesh Torus(float R, float r, int segments, int sides)
        {
            var v = new List<Vector3>();
            var n = new List<Vector3>();
            var tris = new List<int>();
            for (int i = 0; i <= segments; i++)
            {
                float a = i * Mathf.PI * 2f / segments;
                var dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                for (int j = 0; j <= sides; j++)
                {
                    float b = j * Mathf.PI * 2f / sides;
                    var normal = dir * Mathf.Cos(b) + Vector3.up * Mathf.Sin(b);
                    v.Add(dir * R + normal * r);
                    n.Add(normal);
                }
            }
            int row = sides + 1;
            for (int i = 0; i < segments; i++)
                for (int j = 0; j < sides; j++)
                {
                    int a0 = i * row + j, a1 = a0 + 1, b0 = a0 + row, b1 = b0 + 1;
                    tris.AddRange(new[] { a0, a1, b0, a1, b1, b0 });
                }
            var m = new Mesh { name = "JailRing" };
            m.SetVertices(v);
            m.SetNormals(n);
            m.SetTriangles(tris, 0);
            m.RecalculateBounds();
            return m;
        }

        /// <summary>Đĩa tròn dày (nắp lồng): mặt trên, mặt dưới, viền — <paramref name="segments"/> cạnh.</summary>
        private static Mesh Disc(float radius, float halfThick, int segments)
        {
            var v = new List<Vector3>();
            var n = new List<Vector3>();
            var tris = new List<int>();
            foreach (float s in new[] { 1f, -1f })
            {
                int c = v.Count;
                v.Add(new Vector3(0f, halfThick * s, 0f));
                n.Add(Vector3.up * s);
                for (int i = 0; i <= segments; i++)
                {
                    float a = i * Mathf.PI * 2f / segments;
                    v.Add(new Vector3(Mathf.Cos(a) * radius, halfThick * s, Mathf.Sin(a) * radius));
                    n.Add(Vector3.up * s);
                }
                for (int i = 0; i < segments; i++)
                {
                    if (s > 0f) tris.AddRange(new[] { c, c + 2 + i, c + 1 + i });
                    else tris.AddRange(new[] { c, c + 1 + i, c + 2 + i });
                }
            }
            int e = v.Count;
            for (int i = 0; i <= segments; i++)
            {
                float a = i * Mathf.PI * 2f / segments;
                var dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                v.Add(dir * radius + Vector3.up * halfThick);
                v.Add(dir * radius - Vector3.up * halfThick);
                n.Add(dir);
                n.Add(dir);
            }
            for (int i = 0; i < segments; i++)
            {
                int t0 = e + i * 2, b0 = t0 + 1, t1 = t0 + 2, b1 = t0 + 3;
                tris.AddRange(new[] { t0, t1, b0, t1, b1, b0 });
            }
            var m = new Mesh { name = "JailLid" };
            m.SetVertices(v);
            m.SetNormals(n);
            m.SetTriangles(tris, 0);
            m.RecalculateBounds();
            return m;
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
    }
}
