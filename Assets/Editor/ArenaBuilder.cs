using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Coinpybara.Cards;
using Coinpybara.Player;

namespace Coinpybara.EditorTools
{
    /// <summary>
    /// Dựng sân đấu Coinpybara theo đúng bộ số đã chốt 23/09/2026 (xem Docs/walkthrough.md Phần 0–4).
    ///
    /// Chạy lại được nhiều lần: object nào đã có thì cập nhật tại chỗ chứ không nhân bản.
    /// Mọi thao tác nằm trong một nhóm Undo — Ctrl+Z một lần là về như cũ.
    /// </summary>
    public static class ArenaBuilder
    {
        // ============================================================
        //  BỘ SỐ ĐÃ CHỐT — sửa ở đây rồi chạy lại là toàn scene đổi theo
        // ============================================================
        private const float FieldSize  = 10f;    // cạnh mặt sân
        private const float LedgeWidth = 1.5f;   // bề rộng gờ
        private const float LedgeTopY  = 0.5f;   // mặt trên gờ
        private const float CellGap    = 1.05f;  // khoảng cách giữa 6 ô
        private const float CamPitch   = 50f;
        private const float CamDist    = 27f;
        private const float CamPush    = 1f;     // đẩy sân lên
        private const float CamFov     = 30f;
        private const float CapyHeight = 2.5f;

        private static float Half   => FieldSize * 0.5f;             // 5.0
        private static float TrayC  => Half + LedgeWidth * 0.5f;     // 5.75
        private static float SpawnD => Half - 1.2f;                  // 3.8

        // Mô hình tượng (cỡ, hướng xoay, thư viện) nằm ở RelicLibraryBuilder.
        private const float SocketTopY = 0.09f;  // mặt trên CellSocket, gốc tượng đặt ở đây

        // Tượng lơ lửng, nghiêng, xoay quanh trục đứng (RelicStatueFloat). Hai số này chỉ dùng lúc
        // TẠO prefab; sau đó chỉnh thẳng trên prefab — Position Y của Hover và ô Tilt Angle.
        private const float StatueHoverGap = 0.25f;   // khe hở giữa điểm thấp nhất của tượng và mặt ô
        private const float StatueTilt     = 20f;     // nghiêng sang bên, độ

        private const string TabletopRoot = "[3D_Tabletop]";
        private const string MatFolder    = "Assets/Materials/Arena";
        private const string PrefabFolder = "Assets/Prefabs";

        private static string StatuePrefabPath => $"{PrefabFolder}/Relic_Statue.prefab";
        private static string CellPrefabPath   => $"{PrefabFolder}/Relic_Cell.prefab";
        private static string CapyPrefabPath   => $"{PrefabFolder}/Player_Capy.prefab";

        private struct Seat
        {
            public string station, capy, spawn;
            public int id;
            public Vector3 pos;
            public float yaw;
            public Color color;
        }

        private static readonly Seat[] Seats =
        {
            new Seat { station = "PlayerBottom", capy = "Capy_0", spawn = "Spawn_Bottom", id = 0,
                       yaw = 0f,    color = PlayerPalette.Get(0) },
            new Seat { station = "PlayerLeft",   capy = "Capy_1", spawn = "Spawn_Left",   id = 1,
                       yaw = 90f,   color = PlayerPalette.Get(1) },
            new Seat { station = "PlayerTop",    capy = "Capy_2", spawn = "Spawn_Top",    id = 2,
                       yaw = 180f,  color = PlayerPalette.Get(2) },
            new Seat { station = "PlayerRight",  capy = "Capy_3", spawn = "Spawn_Right",  id = 3,
                       yaw = -90f,  color = PlayerPalette.Get(3) },
        };

        // ============================================================

        [MenuItem("Coinpybara/Dựng sân đấu", false, 10)]
        private static void Build()
        {
            bool ok = EditorUtility.DisplayDialog(
                "Dựng sân đấu Coinpybara",
                "Sẽ dựng mặt sân 10×10, 4 gờ bảo vật, 4 khay 6 ô, 4 điểm spawn, 4 capybara cưỡi mây, " +
                "và đặt lại Main Camera. Kèm theo: import ảnh thẻ, thư viện tượng, nhịp độ ván đấu.\n\n" +
                "Ô khay và capybara dùng prefab trong Assets/Prefabs — prefab đã có thì giữ nguyên, " +
                "không ghi đè chỗ bạn đã chỉnh (riêng cỡ model capy do CapyModelBuilder quản).\n\n" +
                "Bàn elip cũ (CenterTable) và các khay cũ trong 4 station sẽ bị XOÁ.\n\n" +
                "Chạy lại nhiều lần được. Ctrl+Z một lần là hoàn tác hết.",
                "Dựng", "Huỷ");
            if (!ok) return;

            Undo.SetCurrentGroupName("Dựng sân đấu Coinpybara");
            int group = Undo.GetCurrentGroup();

            SetupCardSprites();

            var mats = BuildMaterials();
            var prefabs = BuildPrefabs(mats);
            if (prefabs == null) return;
            var root = GetOrCreate(null, TabletopRoot);

            RemoveOldTable(root);
            BuildFloor(root, mats);
            BuildLedges(root, mats);
            BuildSpawns(root);
            BuildCapys(root, mats, prefabs);
            BuildStations(root, prefabs);
            BuildCard(root, mats);
            SetupCamera();
            // Nhịp độ nằm ở field serialize nên scene luôn thắng mặc định trong code —
            // phải ghi đè, và ghi từ cả hai menu để chạy menu nào cũng đúng.
            CanvasBuilder.ApplyPacing();

            Undo.CollapseUndoOperations(group);
            var scene = EditorSceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);   // lưu luôn: quên Ctrl+S là chạy xong vẫn y nguyên

            Selection.activeGameObject = root;
            EditorGUIUtility.PingObject(root);
            Debug.Log($"<color=#6FC2B0>[ArenaBuilder {BuilderVersion}] Dựng sân đấu xong và ĐÃ LƯU scene.</color> " +
                      $"Sân {FieldSize}×{FieldSize}, gờ {LedgeWidth}, camera góc {CamPitch}° FOV {CamFov}. " +
                      "Không thấy dòng này trong Console = menu chưa chạy, hoặc Unity chưa biên dịch lại.");
        }

        /// <summary>
        /// Đổi mỗi lần sửa trình dựng. In ra Console lúc chạy xong, để phân biệt "đã chạy mà
        /// vẫn lỗi" với "Unity còn đang chạy bản code cũ".
        /// </summary>
        private const string BuilderVersion = "v14 — capy cưỡi mây, model capy thật, gộp menu";

        // ============================================================
        //  MẶT SÂN & GỜ
        // ============================================================

        private static void RemoveOldTable(GameObject root)
        {
            var old = root.transform.Find("CenterTable");
            if (old != null) Undo.DestroyObjectImmediate(old.gameObject);
        }

        private static void BuildFloor(GameObject root, Materials m)
        {
            var floor = GetOrCreatePrimitive(root, "ArenaFloor", PrimitiveType.Cube);
            floor.transform.localPosition = Vector3.zero;
            floor.transform.localRotation = Quaternion.identity;
            floor.transform.localScale = new Vector3(FieldSize, 0.2f, FieldSize);
            Paint(floor, m.floor);
        }

        private static void BuildLedges(GameObject root, Materials m)
        {
            // Gờ trên/dưới dài hơn để trùm hai góc; gờ trái/phải chỉ dài bằng mặt sân
            // nên bốn gờ không chồng lên nhau.
            float longSide = FieldSize + 2f * LedgeWidth;
            float y = LedgeTopY * 0.5f;

            MakeLedge(root, m, "Ledge_Bottom", new Vector3(0f, y, -TrayC), new Vector3(longSide, LedgeTopY, LedgeWidth));
            MakeLedge(root, m, "Ledge_Top",    new Vector3(0f, y,  TrayC), new Vector3(longSide, LedgeTopY, LedgeWidth));
            MakeLedge(root, m, "Ledge_Left",   new Vector3(-TrayC, y, 0f), new Vector3(LedgeWidth, LedgeTopY, FieldSize));
            MakeLedge(root, m, "Ledge_Right",  new Vector3( TrayC, y, 0f), new Vector3(LedgeWidth, LedgeTopY, FieldSize));
        }

        private static void MakeLedge(GameObject root, Materials m, string name, Vector3 pos, Vector3 scale)
        {
            var g = GetOrCreatePrimitive(root, name, PrimitiveType.Cube);
            g.transform.localPosition = pos;
            g.transform.localRotation = Quaternion.identity;
            g.transform.localScale = scale;
            Paint(g, m.ledge);
        }

        // ============================================================
        //  SPAWN & MÔ HÌNH
        // ============================================================

        private static Vector3 SpawnPos(int id)
        {
            // Mỗi người ở góc sân CHẠM vào gờ của chính họ.
            switch (id)
            {
                case 0:  return new Vector3(-SpawnD, 0f, -SpawnD);  // Bạn — gờ dưới
                case 1:  return new Vector3(-SpawnD, 0f,  SpawnD);  // Bot Trái
                case 2:  return new Vector3( SpawnD, 0f,  SpawnD);  // Bot Trên
                default: return new Vector3( SpawnD, 0f, -SpawnD);  // Bot Phải
            }
        }

        private static void BuildSpawns(GameObject root)
        {
            foreach (var s in Seats)
            {
                var g = GetOrCreate(root, s.spawn);
                g.transform.localPosition = SpawnPos(s.id);
                g.transform.localRotation = Quaternion.identity;
                g.transform.localScale = Vector3.one;
            }
        }

        private static void BuildCapys(GameObject root, Materials m, Prefabs pf)
        {
            foreach (var s in Seats)
            {
                // Mô hình TÁCH KHỎI station: capybara đi lại tự do nên không thể là con của station.
                var g = GetOrReplaceWithPrefab(root, s.capy, pf.capy);
                Vector3 p = SpawnPos(s.id);
                p.y = CapyHeight * 0.5f;
                Undo.RecordObject(g.transform, "Đặt " + s.capy);
                g.transform.localPosition = p;
                // Quay mặt về tâm sân
                g.transform.localRotation = Quaternion.LookRotation(-new Vector3(p.x, 0f, p.z).normalized, Vector3.up);
                // Scale nằm trong prefab. Chỉ màu là khác nhau giữa 4 người — thành override của instance.
                Paint(g, m.player[s.id]);

                SetupMovement(root, g, s.id, pf);
            }
            CapyModelBuilder.Apply(root);
        }

        /// <summary>
        /// Capy của bạn (người 0) nghe chạm vào sân — TapToMove; ba bot thỉnh thoảng đi dạo — CapyWander.
        /// Cả hai cùng ra lệnh cho CapyMover nằm sẵn trong prefab Player_Capy.
        /// </summary>
        private static void SetupMovement(GameObject root, GameObject capy, int id, Prefabs pf)
        {
            var mover = capy.GetComponent<CapyMover>();
            if (mover != null && mover.fieldCenter != root.transform.position)
            {
                Undo.RecordObject(mover, "Đặt tâm sân");
                mover.fieldCenter = root.transform.position;
            }

            bool isHuman = id == 0;

            var tap = capy.GetComponent<TapToMove>();
            if (isHuman)
            {
                if (tap == null) tap = Undo.AddComponent<TapToMove>(capy);
                Undo.RecordObject(tap, "Nối TapToMove");
                tap.playerId = id;
                tap.groundCollider = root.transform.Find("ArenaFloor")?.GetComponent<Collider>();
                if (tap.markerPrefab == null) tap.markerPrefab = pf.tapMarker;   // đã thay hiệu ứng riêng thì giữ
                if (tap.groundCollider == null)
                    Debug.LogError("[ArenaBuilder] ArenaFloor không có Collider — chạm vào sân sẽ không đi được.");
            }
            else if (tap != null) Undo.DestroyObjectImmediate(tap);

            var wander = capy.GetComponent<CapyWander>();
            if (!isHuman && wander == null) Undo.AddComponent<CapyWander>(capy);
            else if (isHuman && wander != null) Undo.DestroyObjectImmediate(wander);
        }

        // ============================================================
        //  4 TRẠM + KHAY 6 Ô
        // ============================================================

        private static void BuildStations(GameObject root, Prefabs pf)
        {
            foreach (var s in Seats)
            {
                var st = GetOrCreate(root, s.station);
                st.transform.localPosition = SeatPos(s.id);
                st.transform.localRotation = Quaternion.Euler(0f, s.yaw, 0f);
                st.transform.localScale = Vector3.one;

                ClearOldTray(st);
                var cells = BuildTray(st, pf);

                var comp = st.GetComponent<Player3DStation>();
                if (comp == null) comp = Undo.AddComponent<Player3DStation>(st);
                Undo.RecordObject(comp, "Gán Player3DStation");

                comp.targetPlayerId = s.id;
                comp.playerModel = root.transform.Find(s.capy)?.gameObject;
                comp.relicStatues = cells.statues;
                comp.modelLibrary = pf.library;
                comp.cellMissFlashColor = new Color(0.12f, 0.12f, 0.13f);   // xám tối — không lẫn với màu người chơi nào
                comp.relicCells = cells.sockets;
                comp.trayRenderer = null;
                comp.trayRenderers = cells.bases;
                EditorUtility.SetDirty(comp);
            }
        }

        private static Vector3 SeatPos(int id)
        {
            switch (id)
            {
                case 0:  return new Vector3(0f, 0f, -TrayC);
                case 1:  return new Vector3(-TrayC, 0f, 0f);
                case 2:  return new Vector3(0f, 0f,  TrayC);
                default: return new Vector3( TrayC, 0f, 0f);
            }
        }

        private static void ClearOldTray(GameObject station)
        {
            // Xoá khay cũ (cong, hoặc 6 bệ rời của bản cũ hơn nữa) trước khi dựng lại.
            for (int i = station.transform.childCount - 1; i >= 0; i--)
            {
                var c = station.transform.GetChild(i);
                if (c.name == "RelicTray" || c.name.StartsWith("Slot") || c.name == "PlayerModel")
                    Undo.DestroyObjectImmediate(c.gameObject);
            }
        }

        private struct TrayParts
        {
            public List<GameObject> statues;
            public List<Renderer> sockets;
            public List<Renderer> bases;
        }

        private static TrayParts BuildTray(GameObject station, Prefabs pf)
        {
            var parts = new TrayParts
            {
                statues = new List<GameObject>(),
                sockets = new List<Renderer>(),
                bases = new List<Renderer>()
            };

            var tray = GetOrCreate(station, "RelicTray");
            tray.transform.localPosition = Vector3.zero;
            tray.transform.localRotation = Quaternion.identity;
            tray.transform.localScale = Vector3.one;   // Empty cha PHẢI giữ (1,1,1)

            for (int i = 0; i < 6; i++)
            {
                float x = (i - 2.5f) * CellGap;

                // Gờ thẳng nên 6 ô xếp thẳng hàng, Rotation Y = 0 hết.
                var cell = GetOrReplaceWithPrefab(tray, $"Cell_{i + 1}", pf.cell);
                Undo.RecordObject(cell.transform, "Đặt ô khay");
                cell.transform.localPosition = new Vector3(x, LedgeTopY + 0.06f, 0f);
                cell.transform.localRotation = Quaternion.identity;

                parts.bases.Add(cell.transform.Find("CellBase").GetComponent<Renderer>());
                parts.sockets.Add(cell.transform.Find("CellSocket").GetComponent<Renderer>());

                // Hướng quay do RelicStatueFloat lo lúc Play, nên không cần override gì ở đây.
                parts.statues.Add(cell.transform.Find("Statue").gameObject);
            }

            return parts;
        }

        // ============================================================
        //  PREFAB
        // ============================================================

        private class Prefabs
        {
            public GameObject statue, cell, capy, tapMarker;
            public RelicModelLibrary library;
        }

        private static string TapMarkerPrefabPath => $"{PrefabFolder}/Effects/TapMarker.prefab";

        /// <summary>
        /// Vùng capy được đi: nửa cạnh sân trừ bán kính thân capy (capsule scale ngang
        /// CapyHeight·0.55, bán kính bằng nửa số đó) — để thân không lấn lên gờ.
        /// </summary>
        private static float CapyFieldHalfSize => Half - CapyHeight * 0.55f * 0.5f;

        /// <summary>
        /// Tạo 3 prefab trong Assets/Prefabs — CHỈ khi chưa có. Prefab đã tồn tại thì dùng nguyên,
        /// để chỗ bạn chỉnh tay trong Prefab Mode không bị chạy lại script xoá mất.
        /// Muốn script dựng lại prefab từ đầu: xoá file prefab đó đi.
        /// </summary>
        private static Prefabs BuildPrefabs(Materials m)
        {
            Directory.CreateDirectory(PrefabFolder);

            var library = RelicLibraryBuilder.UpdateLibrary(out _, out _);
            if (library.models.Count == 0)
                Debug.LogWarning("[ArenaBuilder] Thư viện tượng đang TRỐNG — tượng sẽ không hiện gì. " +
                                 "Bỏ FBX vào Assets/Model rồi chạy Coinpybara ▸ Công cụ lẻ ▸ Cập nhật thư viện tượng.");

            var statue = AssetDatabase.LoadAssetAtPath<GameObject>(StatuePrefabPath);
            if (statue == null) statue = CreateStatuePrefab();
            else UpgradeStatuePrefab();

            var capy = AssetDatabase.LoadAssetAtPath<GameObject>(CapyPrefabPath) ?? CreateCapyPrefab(m);
            UpgradeCapyPrefab();
            CloudBuilder.AttachToCapy();   // Visual ▸ Cloud + Rider; model capy gắn sau trong BuildCapys

            return new Prefabs
            {
                statue = statue,
                cell = AssetDatabase.LoadAssetAtPath<GameObject>(CellPrefabPath) ?? CreateCellPrefab(m, statue),
                capy = capy,
                tapMarker = AssetDatabase.LoadAssetAtPath<GameObject>(TapMarkerPrefabPath) ?? CreateTapMarkerPrefab(),
                library = library,
            };
        }

        /// <summary>
        /// Nâng Player_Capy của bản builder cũ lên bản hiện tại — sửa tại chỗ để giữ GUID và các chỉnh tay khác:
        ///
        /// - Thêm CapyMover vào PREFAB (không phải từng instance) để cả 4 con cùng có, chỉnh tốc độ
        ///   một chỗ là cả 4 đổi theo; vùng được đi cập nhật theo cỡ sân hiện tại.
        /// - Xoá mọi Collider của capy. Không code nào cần bấm vào capy, mà collider lại chặn tia
        ///   click: capy đứng đè lên lá bài là không phóng to thẻ được. Bỏ đi thì click xuyên qua
        ///   xuống thẻ, chạm lên capy thì xuyên xuống mặt sân. Sau này cần chạm vào capy (chọn
        ///   mục tiêu) hay cho capy tránh nhau thì phải thêm collider lại.
        /// </summary>
        private static void UpgradeCapyPrefab()
        {
            var contents = PrefabUtility.LoadPrefabContents(CapyPrefabPath);
            try
            {
                bool changed = false;

                var mover = contents.GetComponent<CapyMover>();
                if (mover == null)
                {
                    mover = contents.AddComponent<CapyMover>();
                    Debug.Log($"[ArenaBuilder] Thêm CapyMover vào {CapyPrefabPath}.");
                    changed = true;
                }
                if (!Mathf.Approximately(mover.fieldHalfSize, CapyFieldHalfSize))
                {
                    mover.fieldHalfSize = CapyFieldHalfSize;
                    changed = true;
                }

                foreach (var c in contents.GetComponentsInChildren<Collider>(true))
                {
                    Object.DestroyImmediate(c);
                    changed = true;
                }

                if (changed) PrefabUtility.SaveAsPrefabAsset(contents, CapyPrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(contents);
            }
        }

        /// <summary>
        /// Dấu chạm mặc định: vòng tròn LineRenderer + TapMarkerRing. Shader Sprites/Default vì nó
        /// nhận màu từng đỉnh và trong suốt sẵn — URP vẫn vẽ được, không phải chỉnh surface type.
        /// Muốn hiệu ứng riêng: kéo prefab khác vào ô Marker Prefab của TapToMove trên Capy_0.
        /// </summary>
        private static GameObject CreateTapMarkerPrefab()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(TapMarkerPrefabPath));

            string matPath = $"{MatFolder}/Arena_TapMarker.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null)
            {
                mat = new Material(Shader.Find("Sprites/Default")) { name = "Arena_TapMarker" };
                AssetDatabase.CreateAsset(mat, matPath);
            }

            var g = new GameObject("TapMarker");
            var line = g.AddComponent<LineRenderer>();
            line.sharedMaterial = mat;
            line.widthMultiplier = 0.06f;
            line.loop = true;
            line.useWorldSpace = false;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            line.receiveShadows = false;
            g.AddComponent<TapMarkerRing>();

            var prefab = PrefabUtility.SaveAsPrefabAsset(g, TapMarkerPrefabPath);
            Object.DestroyImmediate(g);
            Debug.Log($"[ArenaBuilder] Tạo {TapMarkerPrefabPath}.");
            return prefab;
        }

        /// <summary>
        /// Relic_Statue — ba tầng, mỗi tầng một việc:
        ///
        ///   Relic_Statue     pivot ở mặt ô. Player3DStation bật/tắt + nảy (scale 0 → 1) ở đây,
        ///                    nên tượng vừa phồng to vừa bay từ mặt ô lên.
        ///   └── Hover        RelicStatueFloat: nghiêng + xoay quanh trục đứng world. Position Y = độ cao.
        ///       └── (trống)  lúc chơi, Player3DStation sinh một mô hình bốc từ RelicModelLibrary vào đây.
        /// </summary>
        private static GameObject CreateStatuePrefab()
        {
            var root = new GameObject("Relic_Statue");
            var hover = new GameObject("Hover");
            hover.transform.SetParent(root.transform, false);

            // Mọi mô hình đều được co vào cùng một hộp (cao H, ngang tối đa F) và tâm ở gốc, nên
            // điểm thấp nhất khi nghiêng góc t là −(H/2·cos t + F/2·sin t). Xoay quanh trục đứng
            // không đổi độ cao, nên khe hở này giữ nguyên suốt vòng quay.
            float t = StatueTilt * Mathf.Deg2Rad;
            float lowest = RelicLibraryBuilder.StatueHeight * 0.5f * Mathf.Cos(t)
                         + RelicLibraryBuilder.StatueFootprint * 0.5f * Mathf.Sin(t);
            hover.transform.localPosition = new Vector3(0f, StatueHoverGap + lowest, 0f);
            hover.transform.localRotation = Quaternion.Euler(0f, 0f, StatueTilt);

            var spin = hover.AddComponent<RelicStatueFloat>();
            spin.tiltAngle = StatueTilt;

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, StatuePrefabPath);
            Object.DestroyImmediate(root);
            Debug.Log($"[ArenaBuilder] Tạo {StatuePrefabPath}: Hover cao {StatueHoverGap + lowest:0.00}, nghiêng {StatueTilt}°.");
            return prefab;
        }

        /// <summary>
        /// Relic_Statue của bản builder cũ có một model gắn cứng dưới Hover — giờ mô hình được bốc
        /// lúc chơi nên phải gỡ nó ra, không thì mỗi tượng hiện HAI con chồng lên nhau.
        /// Sửa tại chỗ (không xoá file) để giữ GUID: Relic_Cell đang lồng prefab này, và các chỉnh
        /// tay của bạn (độ cao Hover, tốc độ xoay...) được giữ nguyên.
        /// </summary>
        private static void UpgradeStatuePrefab()
        {
            var contents = PrefabUtility.LoadPrefabContents(StatuePrefabPath);
            try
            {
                var hover = contents.GetComponentInChildren<RelicStatueFloat>(true);
                if (hover == null || hover.transform.childCount == 0) return;

                int n = hover.transform.childCount;
                for (int i = n - 1; i >= 0; i--)
                    Object.DestroyImmediate(hover.transform.GetChild(i).gameObject);

                PrefabUtility.SaveAsPrefabAsset(contents, StatuePrefabPath);
                Debug.Log($"[ArenaBuilder] Đã gỡ {n} model gắn cứng khỏi {StatuePrefabPath} — " +
                          "giờ mô hình được bốc ngẫu nhiên từ thư viện lúc chơi.");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(contents);
            }
        }

        /// <summary>Relic_Cell: đế ô + lòng ô + một Relic_Statue lồng bên trong.</summary>
        private static GameObject CreateCellPrefab(Materials m, GameObject statuePrefab)
        {
            var root = new GameObject("Relic_Cell");

            var b = GameObject.CreatePrimitive(PrimitiveType.Cube);
            b.name = "CellBase";
            b.transform.SetParent(root.transform, false);
            b.transform.localScale = new Vector3(0.90f, 0.12f, 0.84f);
            b.GetComponent<Renderer>().sharedMaterial = m.cellBase;
            Object.DestroyImmediate(b.GetComponent<Collider>());

            var sock = GameObject.CreatePrimitive(PrimitiveType.Cube);
            sock.name = "CellSocket";
            sock.transform.SetParent(root.transform, false);
            sock.transform.localPosition = new Vector3(0f, 0.07f, 0f);
            sock.transform.localScale = new Vector3(0.62f, 0.04f, 0.58f);
            sock.GetComponent<Renderer>().sharedMaterial = m.cellSocket;
            Object.DestroyImmediate(sock.GetComponent<Collider>());

            var st = (GameObject)PrefabUtility.InstantiatePrefab(statuePrefab);
            st.name = "Statue";
            st.transform.SetParent(root.transform, false);
            st.transform.localPosition = new Vector3(0f, SocketTopY, 0f);

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, CellPrefabPath);
            Object.DestroyImmediate(root);
            Debug.Log($"[ArenaBuilder] Tạo {CellPrefabPath}.");
            return prefab;
        }

        /// <summary>
        /// Player_Capy: tạm vẫn là capsule. Material trong prefab là của người 0; ba người còn
        /// lại mang màu riêng dưới dạng override. Đổi sang model thật thì chỉ sửa prefab này.
        /// </summary>
        private static GameObject CreateCapyPrefab(Materials m)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            g.name = "Player_Capy";
            g.transform.localScale = new Vector3(CapyHeight * 0.55f, CapyHeight * 0.5f, CapyHeight * 0.55f);
            g.GetComponent<Renderer>().sharedMaterial = m.player[0];

            var prefab = PrefabUtility.SaveAsPrefabAsset(g, CapyPrefabPath);
            Object.DestroyImmediate(g);
            Debug.Log($"[ArenaBuilder] Tạo {CapyPrefabPath}.");
            return prefab;
        }

        /// <summary>
        /// Lấy con tên <paramref name="name"/> nếu nó ĐÃ là instance của prefab; còn không (object
        /// primitive của bản builder cũ, hoặc chưa có) thì xoá đi và đặt một instance mới vào đúng chỗ.
        /// </summary>
        private static GameObject GetOrReplaceWithPrefab(GameObject parent, string name, GameObject prefab)
        {
            var old = parent.transform.Find(name);
            int sibling = -1;
            if (old != null)
            {
                if (PrefabUtility.IsOutermostPrefabInstanceRoot(old.gameObject)
                    && PrefabUtility.GetCorrespondingObjectFromSource(old.gameObject) == prefab)
                    return old.gameObject;

                sibling = old.GetSiblingIndex();
                Undo.DestroyObjectImmediate(old.gameObject);
            }

            var g = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent.transform);
            g.name = name;
            if (sibling >= 0) g.transform.SetSiblingIndex(sibling);
            Undo.RegisterCreatedObjectUndo(g, "Tạo " + name);
            return g;
        }

        // ============================================================
        //  THẺ BÀI 3D
        // ============================================================

        private static void SetupCardSprites()
        {
            const string dir = "Assets/Resources/Cards";
            if (!Directory.Exists(dir))
            {
                Debug.LogWarning($"[ArenaBuilder] Không thấy {dir} — bỏ qua bước import ảnh thẻ.");
                return;
            }

            int n = 0;
            foreach (var path in Directory.GetFiles(dir, "*.png"))
            {
                string p = path.Replace('\\', '/');
                var ti = AssetImporter.GetAtPath(p) as TextureImporter;
                if (ti == null) continue;

                bool dirty = ti.textureType != TextureImporterType.Sprite
                             || !ti.mipmapEnabled
                             || ti.maxTextureSize != 1024
                             || ti.textureCompression != TextureImporterCompression.CompressedHQ;
                if (!dirty) continue;

                ti.textureType = TextureImporterType.Sprite;
                ti.spriteImportMode = SpriteImportMode.Single;
                ti.mipmapEnabled = true;          // thẻ nằm phẳng dưới camera chúc 50° — thiếu mip là chữ rỗ
                ti.maxTextureSize = 1024;
                ti.textureCompression = TextureImporterCompression.CompressedHQ;
                ti.filterMode = FilterMode.Bilinear;
                ti.SaveAndReimport();
                n++;
            }
            if (n > 0) Debug.Log($"[ArenaBuilder] Đã đặt lại import settings cho {n} ảnh thẻ.");
        }

        // Chồng bài: thân là mép giấy, mặt trên là một tấm riêng in mặt lưng của lá kế tiếp.
        // Tấm mặt trên làm ANH EM của chồng bài chứ không phải con: chồng bài scale không đều
        // (1.3 × 0.35 × 2.17), mà con bị xoay dưới scale không đều thì Unity làm méo hình.
        private const float DeckW = 1.30f;
        private const float DeckH = 0.35f;
        private const float DeckD = DeckW / 0.6f;   // ảnh thẻ 1620×2700 → tỉ lệ 0.6
        private static readonly Vector3 DeckPos = new Vector3(-2.45f, 0.28f, 0.2f);

        /// <summary>
        /// Độ cao của tấm mặt trên. Mặt khối chồng bài ở 0.455; giá trị này do người dùng tự
        /// kéo trong Editor rồi chốt lại — nhỏ hơn thì hai bề mặt còn tranh nhau điểm ảnh.
        /// </summary>
        private const float DeckTopY = 0.5f;

        private static Transform BuildDeckPile(GameObject root, Materials m)
        {
            var deck = root.transform.Find("DrawDeckPile");
            if (deck == null)
            {
                Debug.LogError($"[ArenaBuilder] Không thấy DrawDeckPile dưới {TabletopRoot} — " +
                               "chồng bài sẽ không có mặt lưng.");
            }
            else
            {
                Undo.RecordObject(deck, "Dời chồng bài");
                deck.localPosition = DeckPos;
                deck.localScale = new Vector3(DeckW, DeckH, DeckD);
                Paint(deck.gameObject, m.deckEdge);
            }

            if (LoadTexture("BACK_Normal") == null || LoadTexture("BACK_Mystery") == null)
            {
                Debug.LogError("[ArenaBuilder] Thiếu BACK_Normal.png hoặc BACK_Mystery.png trong " +
                               "Assets/Resources/Cards — mặt lưng sẽ trắng trơn.");
            }

            // Plane (không phải Quad) vì pháp tuyến của Plane chắc chắn hướng LÊN ở rotation 0,
            // và chiều dương V của nó chạy về +Z — tức là "đầu" tấm ảnh nằm ở phía xa,
            // đọc xuôi từ chỗ người chơi ngồi. Mesh Plane là 10×10 nên scale phải chia 10.
            var top = GetOrCreatePrimitive(root, "DrawDeckTopFace", PrimitiveType.Plane);
            top.transform.localPosition = new Vector3(DeckPos.x, DeckTopY, DeckPos.z);
            // Chiều dương V của mesh Plane chạy về -Z chứ không phải +Z như tôi tưởng, nên
            // ảnh ra ngược đầu. Xoay 180° quanh trục đứng là đọc xuôi từ chỗ người chơi ngồi.
            top.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            top.transform.localScale = new Vector3(DeckW / 10f, 1f, DeckD / 10f);
            Paint(top, m.deckTop);
            StripCollider(top);

            var pile = top.GetComponent<DeckPileView>();
            if (pile == null) pile = Undo.AddComponent<DeckPileView>(top);

            var so = new SerializedObject(pile);
            so.FindProperty("topFace").objectReferenceValue = top.GetComponent<Renderer>();
            so.FindProperty("backNormal").objectReferenceValue = LoadTexture("BACK_Normal");
            so.FindProperty("backMystery").objectReferenceValue = LoadTexture("BACK_Mystery");
            so.ApplyModifiedPropertiesWithoutUndo();

            return deck;
        }

        private static void BuildCard(GameObject root, Materials m)
        {
            var deck = BuildDeckPile(root, m);

            var cm = root.transform.Find("CardManager");
            if (cm == null)
            {
                Debug.LogWarning("[ArenaBuilder] Không thấy CardManager — bỏ qua phần thẻ bài.");
                return;
            }

            var center = cm.Find("CenterPoint");
            if (center != null)
            {
                Undo.RecordObject(center, "Hạ thẻ xuống mặt sân");
                center.localPosition = new Vector3(0f, 0.13f, 0f);
            }

            var cardRoot = cm.Find("CardRoot");
            if (cardRoot == null) return;

            var card = cardRoot.Find("Card");
            if (card != null)
            {
                // Ảnh thẻ 1620×2700 → tỉ lệ 0.6. Để nguyên 2.2 là ảnh bị bè ngang.
                Undo.RecordObject(card, "Sửa tỉ lệ lá bài");
                card.localScale = new Vector3(CardW, CardT, CardD);
                // Chỉ còn nhìn thấy cạnh bên của khối này, nên sơn màu mép giấy.
                Paint(card.gameObject, m.deckEdge);
            }

            var front = cardRoot.Find("FrontFace") as RectTransform;
            var back = cardRoot.Find("BackFace") as RectTransform;
            Image faceImg = null, backImg = null;

            if (front == null) Debug.LogError("[ArenaBuilder] Không thấy CardRoot/FrontFace — mặt ngửa sẽ không hiện.");
            else
            {
                SizeCanvas(front);
                PlaceCardFace(front, faceUp: true);
                // Nằm dưới cùng để lớp chữ dự phòng (thẻ chưa có ảnh) vẫn vẽ đè lên được.
                faceImg = EnsureStretchImage(front, "CardFaceImage", asFirstChild: true);
            }

            if (back == null) Debug.LogError("[ArenaBuilder] Không thấy CardRoot/BackFace — mặt úp sẽ không hiện.");
            else
            {
                SizeCanvas(back);
                PlaceCardFace(back, faceUp: false);
                backImg = EnsureStretchImage(back, "CardBackImage", asFirstChild: true);

                // Mặt lưng chỉ cần ĐÚNG MỘT tấm ảnh, không có lớp chữ dự phòng nào
                // (BACK_Mystery.png đã có sẵn dấu ?).
                //
                // Scene dựng tay còn sót một Image màu tím đứng SAU CardBackImage trong danh
                // sách con, mà uGUI vẽ theo đúng thứ tự đó — nên nó phủ kín mặt lưng. Nhìn ra
                // là một tấm màu trơn, và mọi suy đoán về vị trí hay z-fighting đều trượt.
                int purged = 0;
                for (int i = back.childCount - 1; i >= 0; i--)
                {
                    var child = back.GetChild(i);
                    if (child == null || child.name == "CardBackImage") continue;
                    Undo.DestroyObjectImmediate(child.gameObject);
                    purged++;
                }
                if (purged > 0)
                    Debug.Log($"[ArenaBuilder] Đã xoá {purged} lớp thừa đè lên mặt lưng thẻ.");
            }

            // In ra đúng cái vừa ghi vào scene. Lần trước cả hai mặt nằm ở (0,0,0) — lọt trong
            // lòng khối thẻ — mà không có gì báo, nên nhìn vào chỉ thấy "vẫn y nguyên".
            if (front != null && back != null)
            {
                Debug.Log($"[ArenaBuilder] Mặt thẻ đã đặt lại: " +
                          $"FrontFace pos={front.localPosition} rot={front.localRotation.eulerAngles}, " +
                          $"BackFace pos={back.localPosition} rot={back.localRotation.eulerAngles}. " +
                          $"Cả hai phải KHÁC (0,0,0) thì mới nhô ra khỏi khối thẻ.");
            }

            var view = cm.GetComponent<Card3DView>();
            if (view == null) return;

            Undo.RecordObject(view, "Gán Card3DView");
            view.cardFaceImage = faceImg;
            view.cardBackImage = backImg;
            view.backNormalSprite = LoadSprite("BACK_Normal");
            view.backMysterySprite = LoadSprite("BACK_Mystery");
            view.normalCenterRotation = Vector3.zero;
            view.minigameYawDegrees = 90f;
            view.minigameYawDuration = 0.25f;
            if (view.deckPosition == null && deck != null) view.deckPosition = deck;
            if (view.centerPosition == null && center != null) view.centerPosition = center;
            EditorUtility.SetDirty(view);
        }

        private const float CardW = 1.92f;
        private const float CardT = 0.04f;    // bề dày lá bài
        private const float CardD = 3.2f;

        /// <summary>
        /// Khe hở giữa mặt thẻ và bề mặt khối thẻ nằm ngay dưới nó.
        ///
        /// Camera đứng cách sân 27 đơn vị với near clip 0.3, nên bước lượng tử của depth buffer
        /// ở đó vào khoảng 1.4e-4; khe 0.012 cho chừng 85 bước, trên màn hình chưa tới 1 pixel.
        ///
        /// (Không phải nguyên nhân của vụ "thẻ màu tím" — cái đó là một Image thừa vẽ đè.)
        /// </summary>
        private const float SurfaceLift = 0.012f;

        /// <summary>
        /// World rotation mà một mặt thẻ phải có KHI NÓ ĐANG NGỬA LÊN.
        ///
        /// Giá trị này đo ra từ màn hình thật, không suy từ lý thuyết nào về hướng của Canvas:
        ///
        ///   BackFace ở Rx(90), thẻ úp ở Rz(180) → world = Rz(180)·Rx(90)
        ///   → trên màn hình ảnh bị LẬT GƯƠNG ngang, chiều dọc vẫn đúng
        ///     (móc dấu "?" ngược, nhưng cái chấm vẫn nằm dưới)
        ///
        /// Lá bài nằm phẳng trong mặt phẳng XZ nên trục Z NẰM TRONG mặt phẳng lá bài — xoay
        /// 180° quanh Z là lật úp lá bài, tức đảo chiều ngang và giữ nguyên chiều dọc. Đang bị
        /// đảo ngang thì dùng thêm đúng một lần Rz(180) nữa là về:
        ///
        ///   Rz(180) · Rz(180) · Rx(90) = Rx(90)
        ///
        /// Phân biệt lật gương với xoay 180° bằng một chi tiết bất đối xứng theo chiều dọc:
        /// xoay thì cái chấm của dấu "?" nhảy lên trên, lật gương thì không.
        /// </summary>
        private static Quaternion FaceUpRot => Quaternion.Euler(90f, 0f, 0f);

        /// <summary>
        /// Đặt một mặt thẻ (Canvas world-space) cho đúng.
        ///
        /// Trong scene cũ cả hai mặt đều nằm ở localPosition (0,0,0) — tức là **lọt hẳn vào
        /// giữa lòng khối thẻ dày 0.04**. Mặt trên của khối nằm gần camera hơn nên che sạch,
        /// và cái người chơi nhìn thấy suốt từ trước tới nay chỉ là material của khối: một
        /// tấm màu trơn. Hai mặt lại còn quay ngược nhau: FrontFace hướng xuống đất.
        ///
        /// Lá bài lật quanh trục Z (flipSideways), nên mặt úp phải thoả: Rz(180) · Rb = Rf.
        /// Suy ra Rb = Rz(180)⁻¹ · Rf, và nằm ở mặt dưới để lật lên là đúng chiều.
        /// </summary>
        private static void PlaceCardFace(RectTransform rt, bool faceUp)
        {
            const float lift = CardT * 0.5f + SurfaceLift;   // nhô khỏi bề mặt khối, tránh z-fighting

            Undo.RecordObject(rt, "Đặt mặt thẻ");
            if (faceUp)
            {
                rt.localPosition = new Vector3(0f, lift, 0f);
                rt.localRotation = FaceUpRot;
            }
            else
            {
                rt.localPosition = new Vector3(0f, -lift, 0f);
                rt.localRotation = Quaternion.Inverse(Quaternion.Euler(0f, 0f, 180f)) * FaceUpRot;
            }
        }

        private static void SizeCanvas(RectTransform rt)
        {
            Undo.RecordObject(rt, "Sửa cỡ Canvas thẻ");
            rt.sizeDelta = new Vector2(384f, 640f);   // × Scale 0.005 = 1.92 × 3.2, khớp khối Card
        }

        private static Image EnsureStretchImage(RectTransform parent, string name, bool asFirstChild)
        {
            var t = parent.Find(name) as RectTransform;
            if (t == null)
            {
                var g = new GameObject(name, typeof(RectTransform), typeof(Image));
                Undo.RegisterCreatedObjectUndo(g, "Tạo " + name);
                t = (RectTransform)g.transform;
                t.SetParent(parent, false);
            }
            if (asFirstChild) t.SetAsFirstSibling();

            Undo.RecordObject(t, "Căn " + name);
            t.anchorMin = Vector2.zero;
            t.anchorMax = Vector2.one;
            t.offsetMin = Vector2.zero;
            t.offsetMax = Vector2.zero;
            t.localScale = Vector3.one;

            var img = t.GetComponent<Image>();
            if (img == null) img = Undo.AddComponent<Image>(t.gameObject);
            img.preserveAspect = false;   // khung đã đúng tỉ lệ; bật vào chỉ sinh viền
            img.color = Color.white;
            return img;
        }

        private static Sprite LoadSprite(string fileName)
        {
            return AssetDatabase.LoadAssetAtPath<Sprite>($"Assets/Resources/Cards/{fileName}.png");
        }

        /// <summary>Cùng file ảnh, nhưng lấy dạng Texture để nhét vào material 3D.</summary>
        private static Texture2D LoadTexture(string fileName)
        {
            return AssetDatabase.LoadAssetAtPath<Texture2D>($"Assets/Resources/Cards/{fileName}.png");
        }

        // ============================================================
        //  XÚC XẮC 3D
        // ============================================================

        /// <summary>
        /// Cục xúc xắc là CON CỦA CAMERA, đặt trước ống kính một khoảng cố định — nên nó luôn
        /// nằm giữa khung hình với đúng một kích thước, không phụ thuộc camera ngắm đâu.
        /// </summary>
        private static void BuildDice(Camera cam, Materials m)
        {
            const float Dist = 4f;       // khoảng cách trước ống kính
            const float Size = 1.05f;

            var cube = GetOrCreatePrimitive(cam.gameObject, "DiceCube", PrimitiveType.Cube);
            cube.transform.localPosition = new Vector3(0f, 0f, Dist);
            cube.transform.localRotation = Quaternion.identity;
            cube.transform.localScale = Vector3.one * Size;
            Paint(cube, m.diceBody);
            StripCollider(cube);

            // Xoá chấm cũ rồi nặn lại — để chạy lại script không sinh chấm chồng chấm.
            for (int i = cube.transform.childCount - 1; i >= 0; i--)
                Undo.DestroyObjectImmediate(cube.transform.GetChild(i).gameObject);

            // Xúc xắc chuẩn: hai mặt đối nhau cộng bằng 7.
            AddPips(cube, m, 1, Vector3.up);
            AddPips(cube, m, 6, Vector3.down);
            AddPips(cube, m, 2, Vector3.forward);
            AddPips(cube, m, 5, Vector3.back);
            AddPips(cube, m, 3, Vector3.right);
            AddPips(cube, m, 4, Vector3.left);

            cube.SetActive(false);
        }

        /// <summary>Vị trí các chấm trên một mặt, theo hệ 2D của mặt đó, đơn vị = nửa cạnh.</summary>
        private static Vector2[] PipLayout(int value)
        {
            const float o = 0.26f;   // lệch ra góc
            switch (value)
            {
                case 1: return new[] { Vector2.zero };
                case 2: return new[] { new Vector2(-o, -o), new Vector2(o, o) };
                case 3: return new[] { new Vector2(-o, -o), Vector2.zero, new Vector2(o, o) };
                case 4: return new[] { new Vector2(-o, -o), new Vector2(-o, o), new Vector2(o, -o), new Vector2(o, o) };
                case 5: return new[] { new Vector2(-o, -o), new Vector2(-o, o), Vector2.zero, new Vector2(o, -o), new Vector2(o, o) };
                default: return new[] { new Vector2(-o, -o), new Vector2(-o, 0f), new Vector2(-o, o),
                                        new Vector2(o, -o),  new Vector2(o, 0f),  new Vector2(o, o) };
            }
        }

        private static void AddPips(GameObject cube, Materials m, int value, Vector3 normal)
        {
            // Hai trục nằm trong mặt phẳng của mặt đó.
            Vector3 u = (Mathf.Abs(normal.y) > 0.5f) ? Vector3.right : Vector3.up;
            Vector3 v = Vector3.Cross(normal, u).normalized;
            u = Vector3.Cross(v, normal).normalized;

            var face = new GameObject($"Face_{value}");
            Undo.RegisterCreatedObjectUndo(face, "Tạo mặt xúc xắc");
            face.transform.SetParent(cube.transform, false);

            foreach (var p in PipLayout(value))
            {
                var pip = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                pip.name = "Pip";
                Undo.RegisterCreatedObjectUndo(pip, "Tạo chấm");
                pip.transform.SetParent(face.transform, false);
                // Nhô khỏi mặt một chút cho thấy rõ; bẹp lại theo phương pháp tuyến.
                pip.transform.localPosition = normal * 0.5f + u * p.x + v * p.y;
                pip.transform.localScale = new Vector3(0.17f, 0.17f, 0.17f) - AbsVec(normal) * 0.10f;
                Paint(pip, m.dicePip);
                StripCollider(pip);
            }
        }

        private static Vector3 AbsVec(Vector3 a) => new Vector3(Mathf.Abs(a.x), Mathf.Abs(a.y), Mathf.Abs(a.z));

        // ============================================================
        //  CAMERA
        // ============================================================

        private static void SetupCamera()
        {
            var cam = Camera.main;
            if (cam == null)
            {
                Debug.LogWarning("[ArenaBuilder] Không tìm thấy Main Camera — bỏ qua bước đặt camera. " +
                                 "Kiểm tra camera đã gắn tag MainCamera chưa.");
                return;
            }

            float rad = CamPitch * Mathf.Deg2Rad;
            // Camera ngắm vào (0, 0, -CamPush) thay vì tâm sân, nên sân trôi lên
            // và đáy màn hình rộng ra cho hàng nút đấu giá.
            var pos = new Vector3(0f,
                                  CamDist * Mathf.Sin(rad),
                                  -CamPush - CamDist * Mathf.Cos(rad));

            Undo.RecordObject(cam.transform, "Đặt Main Camera");
            Undo.RecordObject(cam, "Đặt Main Camera");
            cam.transform.position = pos;
            cam.transform.rotation = Quaternion.Euler(CamPitch, 0f, 0f);
            cam.orthographic = false;
            cam.fieldOfView = CamFov;
            EditorUtility.SetDirty(cam);

            BuildDice(cam, BuildMaterials());

            Debug.Log($"[ArenaBuilder] Main Camera → Position {pos}, Rotation ({CamPitch}, 0, 0), FOV {CamFov}");
        }

        // ============================================================
        //  TIỆN ÍCH
        // ============================================================

        private class Materials
        {
            public Material floor, ledge, cellBase, cellSocket, diceBody, dicePip, deckEdge, deckTop;
            public Material[] player = new Material[4];
        }

        private static Materials BuildMaterials()
        {
            Directory.CreateDirectory(MatFolder);
            var m = new Materials
            {
                floor      = Mat("Arena_Floor",  new Color(0.463f, 0.635f, 0.400f)),
                ledge      = Mat("Arena_Ledge",  new Color(0.663f, 0.616f, 0.518f)),
                cellBase   = Mat("Arena_CellBase",   new Color(0.216f, 0.188f, 0.145f)),
                cellSocket = Mat("Arena_CellSocket", new Color(0.275f, 0.247f, 0.200f)),
                diceBody   = Mat("Arena_DiceBody",   new Color(0.965f, 0.953f, 0.914f)),
                dicePip    = Mat("Arena_DicePip",    new Color(0.157f, 0.129f, 0.098f)),

                // Cạnh chồng bài là mép giấy — trắng ngà, không phải màu gỗ.
                deckEdge   = Mat("Arena_DeckEdge",   new Color(0.902f, 0.878f, 0.831f)),
                deckTop    = Mat("Arena_DeckTop",    Color.white, LoadTexture("BACK_Normal")),
            };
            for (int i = 0; i < 4; i++)
                m.player[i] = Mat($"Arena_Player{i}", Seats[i].color);
            return m;
        }

        private static Material Mat(string name, Color c) => Mat(name, c, null);

        private static Material Mat(string name, Color c, Texture tex)
        {
            string path = $"{MatFolder}/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                var sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                mat = new Material(sh) { name = name };
                AssetDatabase.CreateAsset(mat, path);
            }
            // _BaseColor cho URP, _Color cho Built-in — đặt cả hai cho chắc.
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", c);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", c);

            if (tex != null)
            {
                if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
                if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", tex);
                // Ảnh thẻ là giấy in, không phải kim loại bóng.
                if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.1f);
                if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", 0.1f);
            }

            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void Paint(GameObject g, Material m)
        {
            var r = g.GetComponent<Renderer>();
            if (r == null || m == null) return;
            Undo.RecordObject(r, "Gán material");
            r.sharedMaterial = m;
        }

        /// <summary>Bỏ Collider của các khối trang trí để chúng không chắn raycast bấm vào thẻ bài.</summary>
        private static void StripCollider(GameObject g)
        {
            var c = g.GetComponent<Collider>();
            if (c != null) Undo.DestroyObjectImmediate(c);
        }

        private static GameObject GetOrCreate(GameObject parent, string name)
        {
            Transform t = parent != null
                ? parent.transform.Find(name)
                : GameObject.Find(name)?.transform;

            if (t != null) return t.gameObject;

            var g = new GameObject(name);
            if (parent != null) g.transform.SetParent(parent.transform, false);
            Undo.RegisterCreatedObjectUndo(g, "Tạo " + name);
            return g;
        }

        private static GameObject GetOrCreatePrimitive(GameObject parent, string name, PrimitiveType type)
        {
            var t = parent.transform.Find(name);
            if (t != null) return t.gameObject;

            var g = GameObject.CreatePrimitive(type);
            g.name = name;
            g.transform.SetParent(parent.transform, false);
            Undo.RegisterCreatedObjectUndo(g, "Tạo " + name);
            return g;
        }
    }
}
