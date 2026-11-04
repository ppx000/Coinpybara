using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

namespace Coinpybara.UI
{
    /// <summary>
    /// Mô phỏng một cú ném bằng vật lý thật, trong một PhysicsScene riêng không tự chạy, ghi lại từng bước.
    /// Chỉ chạy lúc BAKE (menu Coinpybara ▸ Bake cú ném, ThrowLibraryBaker) — lúc chơi chỉ phát lại thư viện.
    ///
    /// Lần ném chỉ được nhận khi: nằm yên kịp giờ, lăn / lật đúng số lần, không đi sát mép sân, không chạm
    /// chồng bài / chỗ lá bài (user 03/11/2026), và nằm phẳng. Capy không tính — ném xuyên capy cũng được.
    ///
    /// Xúc xắc là khối bo góc (RoundedCubeMesh, bán kính DiceRounding) — cùng hình với mesh hiển thị.
    /// </summary>
    public class DiceThrowPlanner
    {
        /// <summary>Khối được thả: xúc xắc (6 mặt) hoặc đồng xu (2 mặt: 1 = SẤP ở −Z, 2 = NGỬA ở +Z).</summary>
        public enum Shape { Cube, Coin }

        /// <summary>
        /// Bán kính bo cạnh / góc xúc xắc, tính theo cạnh. Mesh hiển thị (ThrowPieceSkin) và khối va chạm dùng
        /// chung số này. Đổi thì chạy lại Dựng sân đấu VÀ bake lại cú ném.
        /// </summary>
        public const float DiceRounding = 0.08f;

        /// <summary>Cú ném phải cách chồng bài / chỗ lá bài ít nhất bấy nhiêu (ngang lẫn dọc).</summary>
        public const float BlockGap = 0.1f;

        [Serializable]
        public class Settings
        {
            public Shape shape = Shape.Cube;
            [Tooltip("Canh xuc xac / duong kinh dong xu, don vi world")]
            public float diceSize = 1.2f;
            [Tooltip("Chi dung cho dong xu: be day")]
            public float coinThickness = 0.17f;
            [Tooltip("Dem so lan doi mat tu luc THA (dong xu: lat tren khong la chinh) thay vi tu luc cham ban")]
            public bool countFlipsFromRelease = false;
            public float fieldHalfSize = 5f;
            public float floorTopY = 0.1f;

            [Header("Nem lien mach tu bang goc")]
            [Tooltip("Bat: vat ly chay tu DIEM XUAT PHAT (sau bang goc, Begin nhan vao) toi luc nam yen — mot " +
                     "duong cau vong lien mach, khong co doan bay ve tay nen khong phanh giua khong trung. " +
                     "Tat: tha tu diem tha tren ban (bo so ben duoi).")]
            public bool throwFromStart = false;
            [Tooltip("Bay tu diem xuat phat toi luc cham ban mat bao lau (ngau nhien). Cang lau cang vong cao, cham nhe hon.")]
            public Vector2 flightSeconds = new Vector2(0.9f, 1.2f);
            [Tooltip("Diem cham ban nam tren doan tu tam san toi goc san phia nguoi tung: 0 = tam, 1 = goc (da keo " +
                     "vao trong san mot canh + le mep), lon hon 1 = vuot qua goc do")]
            [Range(0f, 1.3f)] public float landTowardCorner = 0.6f;
            public float landJitter = 0.8f;
            [Tooltip("Tuong vo hinh quanh san ao cao bao nhieu (tinh tu mat ban). Nem tu ngoai vao thi phai thap " +
                     "de duong bay vuot qua duoc — gan bang go that (0.4).")]
            public float simWallHeight = 4f;

            [Header("Diem tha")]
            [Tooltip("Diem tha nam tren doan tu tam san toi goc san phia nguoi tung: 0 = tam, 1 = sat goc")]
            [Range(0f, 1f)] public float releaseTowardCorner = 0.75f;
            public float releaseJitter = 0.4f;
            [Tooltip("Tam xuc xac luc tha cao hon mat ban bao nhieu (ngau nhien trong khoang)")]
            public Vector2 releaseHeight = new Vector2(1.6f, 2.2f);

            [Header("Huong tha")]
            [Tooltip("Boc mot diem dich cach diem tha trong khoang nay, duong toi do phai trong (khong vuong " +
                     "chong bai, la bai). Nem ve phia diem do.")]
            public Vector2 goalDistance = new Vector2(2f, 3.5f);
            [Tooltip("Diem dich lech toi da bay nhieu do so voi huong ve tam san")]
            public float goalAngleJitter = 60f;

            [Header("Luc tha")]
            [Tooltip("Toc do ngang (ngau nhien trong khoang)")]
            public Vector2 throwSpeed = new Vector2(3f, 5.5f);
            [Tooltip("Toc do doc luc tha: am = dap xuong, duong = tung len")]
            public Vector2 throwUp = new Vector2(-0.5f, 1.5f);
            [Tooltip("Xoay lat ve phia truoc (theo huong nem), rad/giay — lam xuc xac LAT thay vi truot")]
            public Vector2 rollSpin = new Vector2(12f, 18f);   // chốt 28/10 theo thống kê: 23% đạt mỗi lần thử, cao nhất các bộ đã chạy
            [Tooltip("Xoay ngau nhien cong them, rad/giay — de moi cu lat lech truc mot chut, khong thang tap")]
            public Vector2 wobbleSpin = new Vector2(2f, 6f);
            [Tooltip("Trong luc rieng — manh hon 9.81 de roi dut khoat, khong lo lung")]
            public float gravity = 25f;

            [Header("Be mat")]
            [Range(0f, 1f)] public float bounce = 0.25f;
            [Range(0f, 1f)] public float friction = 0.7f;
            [Tooltip("Ham truot / ham xoay sau khi cham ban (luc bay ~0)")]
            public float landedDrag = 0.5f;
            public float landedAngularDrag = 1.0f;

            [Header("Dieu kien nhan")]
            [Tooltip("Tu luc tha toi luc nam yen khong qua bay nhieu giay")]
            public float maxRollSeconds = 1.5f;
            [Tooltip("So lan mat tren doi ke tu luc cham ban (ca hai dau)")]
            public Vector2Int flips = new Vector2Int(0, 2);   // user 28/10: xúc xắc chỉ lăn 0–2 lần trên sàn
            public float edgeMargin = 0.7f;
            [Tooltip("Tam xuc xac luc nao cung phai cach tuong it nhat bay nhieu (tinh ca nua canh)")]
            public float wallClearance = 0.3f;
            public int attempts = 40;

            /// <summary>
            /// Bộ số cho đồng xu: tung LÊN (không ném xa), lật nhanh quanh trục ngang, đếm lật cả lúc còn
            /// trên không. Đường kính / bề dày khớp FlipCoin của GameFxBuilder (1.0 × 0.12) phóng 1.4 lần.
            /// </summary>
            public static Settings CoinDefaults() => new Settings
            {
                shape = Shape.Coin,
                diceSize = 1.4f,
                coinThickness = 0.17f,
                countFlipsFromRelease = true,
                releaseTowardCorner = 0.85f,   // chỉ dùng khi không có bảng góc (thả trên bàn)
                releaseHeight = new Vector2(1.2f, 1.6f),
                goalDistance = new Vector2(0.8f, 1.8f),
                goalAngleJitter = 90f,
                throwSpeed = new Vector2(1.5f, 3f),
                throwUp = new Vector2(3f, 5f),
                rollSpin = new Vector2(16f, 26f),
                wobbleSpin = new Vector2(1f, 4f),
                flips = new Vector2Int(2, 14),

                // Ném liền mạch từ sau bảng góc, chốt 28/10/2026: chạm bàn ~16 đơn vị/giây, mặt bàn hãm mạnh để
                // đồng xu không lăn cạnh mãi. 03/11/2026: phải tránh chỗ lá bài (3,2 × 3,2 giữa bàn) nên rơi sát góc
                // (1.1, lệch 0,5) — thống kê PhysX 120/120, 63% lần thử đạt, lật 4–9 lần, nằm yên sau ~1,38s.
                throwFromStart = true,
                simWallHeight = 0.5f,
                gravity = 20f,
                flightSeconds = new Vector2(0.9f, 1.1f),
                landTowardCorner = 1.1f,
                landJitter = 0.5f,
                maxRollSeconds = 1.9f,
                bounce = 0.15f,
                friction = 0.8f,
                landedDrag = 3f,
                landedAngularDrag = 8f,
            };

            /// <summary>
            /// Bộ số cho xúc xắc ném liền mạch từ sau bảng góc. 28/10/2026 — user: "ném nhẹ hơn", "lăn 0–2 lần":
            /// trọng lực 16 để chạm bàn ~14 đơn vị/giây. 03/11/2026 — xúc xắc bo góc, phải tránh chỗ lá bài
            /// (3,2 × 3,2 giữa bàn): bộ cũ (rơi ở 0.4) đạt 0/200 vì điểm rơi nằm trong vùng lá bài. Giờ rơi sát góc
            /// (1.1, lệch 0,5), hãm 3/5 sau khi chạm bàn — thống kê PhysX 120/120, 38% lần thử đạt, lăn 0/1/2 lần =
            /// 33/78/9, nằm yên sau ~1,74s.
            /// </summary>
            public static Settings DiceDefaults() => new Settings
            {
                shape = Shape.Cube,
                throwFromStart = true,
                simWallHeight = 0.5f,
                gravity = 16f,
                flightSeconds = new Vector2(0.9f, 1.2f),
                landTowardCorner = 1.1f,
                landJitter = 0.5f,
                rollSpin = new Vector2(6f, 12f),
                wobbleSpin = new Vector2(2f, 5f),
                flips = new Vector2Int(0, 2),
                maxRollSeconds = 2.2f,
                bounce = 0.2f,
                landedDrag = 3f,
                landedAngularDrag = 5f,
            };

            [Header("Dung hinh")]
            [Tooltip("Cat ban ghi o lan dau xuc xac nam phang tren mat cuoi (lech duoi so do nay)...")]
            public float restTiltDegrees = 2.5f;
            [Tooltip("...va truot cham hon toc do nay (don vi/giay). Bo phan bap benh phia sau.")]
            public float restCutSpeed = 1.2f;

            // ---------- Hình dạng (theo shape, diceSize, coinThickness) ----------

            /// <summary>Tâm khối cao hơn mặt bàn bao nhiêu khi nằm phẳng.</summary>
            public float RestHalfHeight => (shape == Shape.Coin) ? coinThickness * 0.5f : diceSize * 0.5f;

            /// <summary>Khối đang xoay <paramref name="r"/> chiếu lên trục <paramref name="axis"/> dài bao nhiêu mỗi bên tâm.</summary>
            public float Extent(Quaternion r, Vector3 axis)
            {
                if (shape == Shape.Coin)
                {
                    float n = Mathf.Abs(Vector3.Dot(r * Vector3.forward, axis));   // trục hình trụ là Z
                    return diceSize * 0.5f * Mathf.Sqrt(Mathf.Max(0f, 1f - n * n)) + coinThickness * 0.5f * n;
                }
                float round = diceSize * DiceRounding;
                float core = diceSize * 0.5f - round;
                return core * (Mathf.Abs(Vector3.Dot(r * Vector3.right, axis)) + Mathf.Abs(Vector3.Dot(r * Vector3.up, axis))
                               + Mathf.Abs(Vector3.Dot(r * Vector3.forward, axis))) + round;
            }

            /// <summary>Khoảng từ tâm xuống điểm thấp nhất của khối đang xoay <paramref name="r"/>.</summary>
            public float LowestPointOffset(Quaternion r) => Extent(r, Vector3.up);

            /// <summary>Mặt đang ngửa, theo hình dạng của bộ số này.</summary>
            public int Up(Quaternion r) => (shape == Shape.Coin) ? CoinUpFace(r) : UpFace(r);

            /// <summary>Pháp tuyến của mặt <paramref name="face"/>, theo hình dạng của bộ số này.</summary>
            public Vector3 Normal(int face) => (shape == Shape.Coin) ? CoinFaceNormal(face) : FaceNormal(face);
        }

        public enum Fail { None, NoSettle, NearWall, HitObstacle, Tilted, TooFewFlips, TooManyFlips }

        public class Recording
        {
            public readonly List<Vector3> pos = new List<Vector3>();
            public readonly List<Quaternion> rot = new List<Quaternion>();
            public Vector3 v0, w0;
            public bool settled;
            public int flips;
            public Fail fail = Fail.None;
            public bool Valid => settled && fail == Fail.None;

            /// <summary>
            /// Bước dừng hình: lần ĐẦU xúc xắc nằm phẳng trên mặt cuối mà gần như không còn trượt. Phần bản ghi
            /// sau đó (dư đà nhấc lên một cạnh rồi đổ ngược về) bị bỏ — trông như "ra mặt rồi lại nhấc lên".
            /// </summary>
            public int restIndex;
            public float Seconds => restIndex * Step;
        }

        public const float Step = 0.02f;              // 50 Hz, phát lại có nội suy
        private const float AirAngularDrag = 0.05f;

        public Settings S { get; }
        public int[] LastFails { get; } = new int[Enum.GetValues(typeof(Fail)).Length];
        public int LastTries { get; private set; }

        private readonly Scene scene;
        private readonly PhysicsScene physics;
        private readonly List<GameObject> created = new List<GameObject>();
        private readonly List<BoxCollider> blockPool = new List<BoxCollider>();
        private readonly PhysicMaterial mat;
        private readonly Rigidbody body;
        private readonly Mesh shapeMesh;

        /// <param name="scene">Scene chứa các khối va chạm (scene vật lý riêng). Không hợp lệ = scene đang mở.</param>
        public DiceThrowPlanner(Settings settings, Scene scene, PhysicsScene physics)
        {
            S = settings;
            this.scene = scene;
            this.physics = physics;

            mat = new PhysicMaterial("Dice")
            {
                bounciness = S.bounce,
                dynamicFriction = S.friction,
                staticFriction = S.friction,
                bounceCombine = PhysicMaterialCombine.Average,
                frictionCombine = PhysicMaterialCombine.Average,
            };

            float h = S.fieldHalfSize;
            float wallH = Mathf.Max(0.1f, S.simWallHeight);   // ném từ ngoài vào thì thấp như gờ thật để bay qua được
            Box("Floor", new Vector3(0f, S.floorTopY - 0.5f, 0f), new Vector3(h * 2f + 6f, 1f, h * 2f + 6f));
            float wy = S.floorTopY + wallH * 0.5f;
            Box("Wall_N", new Vector3(0f, wy,  h + 0.5f), new Vector3(h * 2f + 2f, wallH, 1f));
            Box("Wall_S", new Vector3(0f, wy, -h - 0.5f), new Vector3(h * 2f + 2f, wallH, 1f));
            Box("Wall_E", new Vector3( h + 0.5f, wy, 0f), new Vector3(1f, wallH, h * 2f + 2f));
            Box("Wall_W", new Vector3(-h - 0.5f, wy, 0f), new Vector3(1f, wallH, h * 2f + 2f));

            GameObject piece;
            if (S.shape == Shape.Coin)
            {
                // Đồng xu: hình trụ lồi, trục theo Z (mặt SẤP ở −Z, NGỬA ở +Z) — khớp FlipCoin của GameFxBuilder.
                piece = Make("Coin", typeof(Rigidbody));
                var probe = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                var cylMesh = probe.GetComponent<MeshFilter>().sharedMesh;
                if (Application.isPlaying) Object.Destroy(probe); else Object.DestroyImmediate(probe);

                var shapeGo = new GameObject("Shape", typeof(MeshCollider));
                shapeGo.transform.SetParent(piece.transform, false);
                shapeGo.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                // Khối trụ có sẵn: cao 2, đường kính 1.
                shapeGo.transform.localScale = new Vector3(S.diceSize, S.coinThickness * 0.5f, S.diceSize);
                var mc = shapeGo.GetComponent<MeshCollider>();
                mc.sharedMesh = cylMesh;
                mc.convex = true;
                mc.sharedMaterial = mat;
            }
            else
            {
                // Xúc xắc: khối bo góc lồi, cùng hình với mesh hiển thị.
                piece = Make("Dice", typeof(MeshCollider), typeof(Rigidbody));
                shapeMesh = new Mesh { name = "DiceCollider" };
                RoundedCubeMesh.Fill(shapeMesh, S.diceSize, S.diceSize * DiceRounding);
                var mc = piece.GetComponent<MeshCollider>();
                mc.sharedMesh = shapeMesh;
                mc.convex = true;
                mc.sharedMaterial = mat;
            }
            body = piece.GetComponent<Rigidbody>();
            body.useGravity = false;               // tự cộng trọng lực riêng mỗi bước
            body.mass = 1f;
            body.maxAngularVelocity = 60f;         // mặc định 7 rad/s — sẽ hãm cứng cú xoay lúc thả
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        }

        /// <summary>Xoá mọi khối đã tạo.</summary>
        public void Dispose()
        {
            foreach (var g in created)
            {
                if (g == null) continue;
                if (Application.isPlaying) Object.Destroy(g); else Object.DestroyImmediate(g);
            }
            created.Clear();
            if (shapeMesh != null)
            {
                if (Application.isPlaying) Object.Destroy(shapeMesh); else Object.DestroyImmediate(shapeMesh);
            }
        }

        private GameObject Make(string name, params Type[] comps)
        {
            var g = new GameObject(name, comps);
            if (scene.IsValid() && g.scene != scene) SceneManager.MoveGameObjectToScene(g, scene);
            created.Add(g);
            return g;
        }

        private BoxCollider Box(string name, Vector3 center, Vector3 size)
        {
            var g = Make(name, typeof(BoxCollider));
            g.transform.position = center;
            var b = g.GetComponent<BoxCollider>();
            b.size = size;
            b.sharedMaterial = mat;
            return b;
        }

        /// <summary>Đặt hộp va chạm khít chồng bài / lá bài thật, từ mặt bàn lên tới nóc.</summary>
        private void SetBlocks(List<Bounds> blocks)
        {
            int n = (blocks != null) ? blocks.Count : 0;
            while (blockPool.Count < n) blockPool.Add(Box("Block", Vector3.zero, Vector3.one));
            for (int i = 0; i < blockPool.Count; i++)
            {
                bool on = i < n;
                blockPool[i].enabled = on;
                if (!on) continue;
                var b = blocks[i];
                float top = Mathf.Max(b.max.y, S.floorTopY + 0.15f);
                blockPool[i].transform.position = new Vector3(b.center.x, (S.floorTopY + top) * 0.5f, b.center.z);
                blockPool[i].size = new Vector3(b.size.x, top - S.floorTopY, b.size.z);
            }
        }

        // Lượt lên kế hoạch đang chạy (Begin → TryOnce nhiều lần).
        private Vector3 corner;
        private Vector3? start;
        private List<Bounds> blocks;

        /// <summary>Thử thả cho tới khi được một lần đạt hết điều kiện. Trả null nếu hết lượt thử.</summary>
        public Recording Plan(Vector3 corner, List<Bounds> blocks, Vector3? start = null)
        {
            Begin(corner, blocks, start);
            while (LastTries < Mathf.Max(1, S.attempts))
            {
                var rec = TryOnce();
                if (rec != null) return rec;
            }
            return null;
        }

        /// <summary>
        /// Bắt đầu một lượt lên kế hoạch. corner: góc sân phía người tung (x, z), đã kéo vào trong sân.
        /// start: điểm xuất phát sau bảng góc — chỉ dùng khi throwFromStart bật.
        /// </summary>
        public void Begin(Vector3 corner, List<Bounds> blocks, Vector3? start = null)
        {
            this.corner = new Vector3(corner.x, 0f, corner.z);
            this.start = start;
            this.blocks = blocks;
            SetBlocks(blocks);
            Array.Clear(LastFails, 0, LastFails.Length);
            LastTries = 0;
        }

        /// <summary>Thả thử một lần. Đạt thì trả bản ghi, hỏng thì null (lý do cộng vào LastFails).</summary>
        public Recording TryOnce()
        {
            LastTries++;
            Vector3 release, v0, dir;

            if (S.throwFromStart && start.HasValue)
            {
                // Ném liền mạch: bốc điểm chạm bàn ở nửa sân phía người tung, tính vận tốc ném sao cho đường
                // cầu vồng từ điểm xuất phát rơi đúng chỗ đó sau T giây (chưa tính va chạm).
                release = start.Value;
                Vector2 j = Random.insideUnitCircle * S.landJitter;
                var land = corner * S.landTowardCorner + new Vector3(j.x, 0f, j.y);
                land.y = S.floorTopY + S.RestHalfHeight;
                float T = Random.Range(S.flightSeconds.x, S.flightSeconds.y);
                v0 = (land - release) / T + Vector3.up * (0.5f * S.gravity * T);
                var flat = new Vector3(land.x - release.x, 0f, land.z - release.z);
                dir = (flat.sqrMagnitude > 1e-4f) ? flat.normalized : Vector3.forward;
            }
            else
            {
                Vector2 j = Random.insideUnitCircle * S.releaseJitter;
                release = corner * S.releaseTowardCorner + new Vector3(j.x, 0f, j.y);
                release.y = S.floorTopY + Random.Range(S.releaseHeight.x, S.releaseHeight.y);
                dir = PickDirection(release);
                v0 = dir * Random.Range(S.throwSpeed.x, S.throwSpeed.y)
                   + Vector3.up * Random.Range(S.throwUp.x, S.throwUp.y);
            }

            // Xoay lật về phía trước (trục ngang vuông góc hướng ném) + một chút xoay lệch ngẫu nhiên.
            Vector3 w0 = Vector3.Cross(Vector3.up, dir) * Random.Range(S.rollSpin.x, S.rollSpin.y)
                       + Random.onUnitSphere * Random.Range(S.wobbleSpin.x, S.wobbleSpin.y);

            var rec = Simulate(release, Random.rotation, v0, w0);
            if (rec.Valid) return rec;
            LastFails[(int)rec.fail]++;
            return null;
        }

        /// <summary>
        /// Bốc hướng ném: một điểm đích quanh hướng về tâm sân, trong sân, và đường thẳng từ điểm thả tới đó
        /// không vướng chồng bài / lá bài. Không bốc được thì ném thẳng về tâm.
        /// </summary>
        private Vector3 PickDirection(Vector3 release)
        {
            var flat = new Vector3(release.x, 0f, release.z);
            Vector3 toCenter = (flat.sqrMagnitude > 0.01f) ? -flat.normalized : Vector3.forward;
            float half = S.diceSize * 0.5f;
            float lim = S.fieldHalfSize - S.edgeMargin - half;

            for (int k = 0; k < 16; k++)
            {
                Vector3 d = Quaternion.AngleAxis(Random.Range(-S.goalAngleJitter, S.goalAngleJitter), Vector3.up) * toCenter;
                Vector3 goal = flat + d * Random.Range(S.goalDistance.x, S.goalDistance.y);
                if (Mathf.Abs(goal.x) > lim || Mathf.Abs(goal.z) > lim) continue;
                if (PathHitsBlock(flat, goal, half + 0.2f)) continue;
                return d;
            }
            return toCenter;
        }

        private bool PathHitsBlock(Vector3 a, Vector3 b, float pad)
        {
            if (blocks == null) return false;
            foreach (var bb in blocks)
            {
                for (int i = 0; i <= 8; i++)
                {
                    Vector3 p = Vector3.Lerp(a, b, i / 8f);
                    if (p.x > bb.min.x - pad && p.x < bb.max.x + pad && p.z > bb.min.z - pad && p.z < bb.max.z + pad)
                        return true;
                }
            }
            return false;
        }

        /// <summary>
        /// Khối ở (p, r) có chạm hay sát chồng bài / chỗ lá bài không: so hộp bao của khối (nới BlockGap) với
        /// hộp va chạm của vật cản. Bay ngang qua phía trên thì không tính.
        /// </summary>
        private bool TouchesBlock(Vector3 p, Quaternion r)
        {
            if (blocks == null) return false;
            float low = p.y - S.LowestPointOffset(r);
            float ex = S.Extent(r, Vector3.right) + BlockGap;
            float ez = S.Extent(r, Vector3.forward) + BlockGap;
            foreach (var b in blocks)
            {
                float top = Mathf.Max(b.max.y, S.floorTopY + 0.15f);   // khớp SetBlocks
                if (low > top + BlockGap) continue;
                if (Mathf.Abs(p.x - b.center.x) < b.extents.x + ex && Mathf.Abs(p.z - b.center.z) < b.extents.z + ez)
                    return true;
            }
            return false;
        }

        public Recording Simulate(Vector3 start, Quaternion rot, Vector3 v0, Vector3 w0)
        {
            var rec = new Recording { v0 = v0, w0 = w0 };
            // Đặt cả Transform lẫn Rigidbody: Simulate đồng bộ Transform vào vật lý trước mỗi bước.
            body.transform.SetPositionAndRotation(start, rot);
            body.position = start;
            body.rotation = rot;
            body.velocity = v0;
            body.angularVelocity = w0;
            body.drag = 0f;
            body.angularDrag = AirAngularDrag;
            body.WakeUp();
            rec.pos.Add(start);
            rec.rot.Add(rot);

            float half = S.diceSize * 0.5f;
            float wallLimit = S.fieldHalfSize - half - S.wallClearance;
            int steps = Mathf.CeilToInt(S.maxRollSeconds / Step);
            bool landed = false, hitBlock = false, nearWall = false;
            int calm = 0;
            int upFace = S.countFlipsFromRelease ? S.Up(rot) : -1;

            for (int i = 0; i < steps; i++)
            {
                body.AddForce(Vector3.down * S.gravity, ForceMode.Acceleration);
                physics.Simulate(Step);

                Vector3 p = body.position;
                Quaternion r = body.rotation;
                rec.pos.Add(p);
                rec.rot.Add(r);

                // Chạm bàn THẬT (điểm thấp nhất của khối chạm mặt bàn) mới bật lực hãm. Bản trước xét theo độ
                // cao tâm (đồng xu: dưới 0,77) nên đồng xu bị hãm xoay khi còn đang bay — khựng giữa không trung.
                if (!landed && p.y - S.LowestPointOffset(r) <= S.floorTopY + 0.03f)
                {
                    landed = true;
                    body.drag = S.landedDrag;
                    body.angularDrag = S.landedAngularDrag;
                    if (!S.countFlipsFromRelease) upFace = S.Up(r);
                }
                if (upFace >= 0)
                {
                    int f = S.Up(r);
                    if (f != upFace) { rec.flips++; upFace = f; }
                }

                // Chỉ xét sau khi chạm bàn: ném từ sau bảng góc thì lúc đầu khối còn bay ở ngoài sân.
                if (landed && (Mathf.Abs(p.x) > wallLimit || Mathf.Abs(p.z) > wallLimit)) nearWall = true;

                if (!hitBlock && TouchesBlock(p, r)) hitBlock = true;

                // Dưới 0,15 đơn vị/giây và 0,3 rad/giây trong 4 bước liền = coi như nằm yên. Chặt hơn thì
                // khối cứ rung rinh tí xíu trên sàn, không bao giờ "dừng" kịp giờ.
                bool still = body.velocity.sqrMagnitude < 0.0225f && body.angularVelocity.sqrMagnitude < 0.09f;
                calm = (landed && still) ? calm + 1 : 0;
                if (calm >= 4 || (landed && body.IsSleeping())) { rec.settled = true; break; }
            }

            Vector3 end = body.position;
            Quaternion endRot = body.rotation;
            float lim = S.fieldHalfSize - S.edgeMargin;

            if (nearWall || Mathf.Abs(end.x) > lim || Mathf.Abs(end.z) > lim) rec.fail = Fail.NearWall;
            else if (!rec.settled) rec.fail = Fail.NoSettle;
            else if (hitBlock || end.y > S.floorTopY + S.RestHalfHeight + 0.05f) rec.fail = Fail.HitObstacle;
            else if (Vector3.Dot(endRot * S.Normal(S.Up(endRot)), Vector3.up) < 0.95f) rec.fail = Fail.Tilted;
            else if (rec.flips < S.flips.x) rec.fail = Fail.TooFewFlips;
            else if (rec.flips > S.flips.y) rec.fail = Fail.TooManyFlips;

            rec.restIndex = FindRestIndex(rec);
            return rec;
        }

        /// <summary>
        /// Sau lần đổi mặt cuối cùng, tìm bước đầu tiên khối nằm phẳng (lệch dưới restTiltDegrees) và trượt
        /// chậm hơn restCutSpeed. Không có thì dùng bước cuối.
        /// </summary>
        private int FindRestIndex(Recording rec)
        {
            int last = rec.pos.Count - 1;
            int face = S.Up(rec.rot[last]);
            Vector3 n = S.Normal(face);

            int lastChange = 0;
            for (int i = last; i >= 0; i--)
            {
                if (S.Up(rec.rot[i]) != face) { lastChange = i; break; }
            }

            for (int i = Mathf.Max(1, lastChange + 1); i <= last; i++)
            {
                if (rec.pos[i].y > S.floorTopY + S.RestHalfHeight + 0.05f) continue;   // còn đang nảy trên không
                float tilt = Vector3.Angle(rec.rot[i] * n, Vector3.up);
                Vector3 d = rec.pos[i] - rec.pos[i - 1];
                float speed = new Vector2(d.x, d.z).magnitude / Step;
                if (tilt < S.restTiltDegrees && speed < S.restCutSpeed) return i;
            }
            return last;
        }

        // ============================================================
        //  MAT (hình dạng theo bộ số nằm ở Settings: RestHalfHeight, Extent, Up, Normal)
        // ============================================================

        /// <summary>Đồng xu: 1 = SẤP (pháp tuyến −Z), 2 = NGỬA (+Z) — đúng như FlipCoin của GameFxBuilder.</summary>
        public static Vector3 CoinFaceNormal(int face) => (face == 1) ? Vector3.back : Vector3.forward;

        public static int CoinUpFace(Quaternion r) => (Vector3.Dot(r * Vector3.back, Vector3.up) >= 0f) ? 1 : 2;

        // ---------- Xúc xắc ----------

        /// <summary>
        /// Pháp tuyến của từng mặt trong toạ độ cục xúc xắc. Xúc xắc chuẩn có hai mặt đối
        /// nhau cộng lại bằng 7: 1↔6, 2↔5, 3↔4 (ThrowPieceSkin trải ô atlas theo đúng bảng này).
        /// </summary>
        public static Vector3 FaceNormal(int value)
        {
            switch (value)
            {
                case 1:  return Vector3.up;
                case 2:  return Vector3.forward;
                case 3:  return Vector3.right;
                case 4:  return Vector3.left;
                case 5:  return Vector3.back;
                default: return Vector3.down;   // 6
            }
        }

        /// <summary>Mặt đang ngửa lên trời khi cục xúc xắc xoay <paramref name="rot"/>.</summary>
        public static int UpFace(Quaternion rot)
        {
            int best = 1;
            float bestDot = float.NegativeInfinity;
            for (int v = 1; v <= 6; v++)
            {
                float d = Vector3.Dot(rot * FaceNormal(v), Vector3.up);
                if (d > bestDot) { bestDot = d; best = v; }
            }
            return best;
        }

        /// <summary>
        /// Một phép xoay đối xứng của khối lập phương (bội 90° quanh các trục) đưa pháp tuyến
        /// <paramref name="from"/> về <paramref name="to"/>. Khối vẫn thẳng cạnh theo các trục.
        /// </summary>
        public static Quaternion CubeRotationMapping(Vector3 from, Vector3 to)
        {
            for (int x = 0; x < 4; x++)
            for (int y = 0; y < 4; y++)
            for (int z = 0; z < 4; z++)
            {
                var q = Quaternion.Euler(x * 90f, y * 90f, z * 90f);
                if ((q * from - to).sqrMagnitude < 0.01f) return q;
            }
            return Quaternion.identity;
        }
    }
}
