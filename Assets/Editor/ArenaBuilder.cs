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

        // Sân khung đá (bàn giao bản 2, 04/11/2026): models/san_khung_da dựng bằng Blender, đơn vị mét,
        // khung rộng 3,0. Camera cũ chính là camera Blender phóng TableScale lần — cùng góc, cùng FOV, cùng
        // hình thang trong brief — nên phóng sân lên đúng chừng đó là nền BG_SanDau_V2 khớp.
        private const float TableScale    = 13f / 3f;    // khung 3,0 → 13, đúng cỡ bàn cũ
        private const float BlTableW      = 3.0f;        // các số Bl* là số Blender (mét), lấy từ HANDOFF mục 5
        private const float BlFrameW      = 0.30f;       // dải đá
        private const float BlStoneTopY   = 0.42f;       // mặt đá lát = độ dày bàn
        private const float BlGrassY      = 0.385f;      // mặt cỏ
        private const float BlGrassHalf   = 1.21f;       // mặt cỏ trong FBX lấn dưới mép đá 0,01
        private const float BlSlotRow     = 1.35f;       // tâm hàng ô cách tâm sân
        private const float BlSlotPitch   = 3f * 77.5f / 1136f;   // ±0,102 ±0,307 ±0,512
        private const float BlSlotW       = 0.172f;
        private const float BlSlotFloorY  = 0.012f;      // nền trong ô, chỗ bảo vật đứng — so với gốc ô
        private static readonly Vector3 BlCamPos = new Vector3(0f, 5.078f, -4.24f);

        // Mặt cỏ giữ đúng độ cao mặt sàn cũ, để lá bài, chồng bài, capy, xúc xắc khỏi dời toạ độ. Cỏ của bàn
        // đá chỉ thấp hơn mặt đá 0,15 (bàn cũ 0,4), nên cả bàn lẫn camera hạ xuống so với trước (user chốt
        // 04/11/2026: hạ camera, không nâng mặt chơi). Màn hình ra y hệt cách kia.
        private const float FloorTopY  = 0.1f;
        private const float CamPitch   = 50f;
        private const float CamFov     = 30f;
        private const float CapyHeight = 2.5f;

        private static float TableBaseY => FloorTopY - BlGrassY * TableScale;        // chân bàn = mặt đất của nền, -1.57
        private static float StoneTopY  => TableBaseY + BlStoneTopY * TableScale;    // 0.25
        private static float FieldSize  => (BlTableW - 2f * BlFrameW) * TableScale;  // 10.4 — mép trong dải đá
        private static float Half   => FieldSize * 0.5f;              // 5.2
        private static float TrayC  => BlSlotRow * TableScale;        // 5.85
        private static float CellGap => BlSlotPitch * TableScale;     // 0.887
        private static float SpawnD => Half - 1.2f;                   // 4.0

        // Ô bảo vật bằng đá nhỏ hơn ô cũ (rộng 0,75 thay vì 0,9; cách nhau 0,89 thay vì 1,05), nên tượng thu
        // nhỏ theo cùng tỉ lệ cho khỏi chạm nhau. Ăn vào ô Statue của prefab Relic_Cell.
        private const float OldCellW = 0.9f;
        private static float StatueScale => BlSlotW * TableScale / OldCellW;      // 0.83

        // Mô hình tượng (cỡ, hướng xoay, thư viện) nằm ở RelicLibraryBuilder.
        private static float SocketTopY => BlSlotFloorY * TableScale;   // nền ô so với gốc ô, gốc tượng đặt ở đây

        // Tượng lơ lửng, nghiêng, xoay quanh trục đứng (RelicStatueFloat). Hai số này chỉ dùng lúc
        // TẠO prefab; sau đó chỉnh thẳng trên prefab — Position Y của Hover và ô Tilt Angle.
        private const float StatueHoverGap = 0.25f;   // khe hở giữa điểm thấp nhất của tượng và mặt ô
        private const float StatueTilt     = 20f;     // nghiêng sang bên, độ

        private const string TabletopRoot = "[3D_Tabletop]";
        private const string MatFolder    = "Assets/Materials/Arena";
        private const string PrefabFolder = "Assets/Prefabs";

        // FBX sân KHÔNG được nằm trong Assets/Model: RelicLibraryBuilder biến mọi FBX trong đó thành tượng.
        private const string ArenaMeshFolder = "Assets/Meshes/SanKhungDa";
        private const string ArenaTexFolder  = "Assets/Textures/Arena";
        private static string ArenaFbxPath => $"{ArenaMeshFolder}/SanDau_KhungDa.fbx";
        private static string SlotFbxPath  => $"{ArenaMeshFolder}/O_BaoVat_Da.fbx";
        private const string ArenaModelName = "SanKhungDa";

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
                "Sẽ dựng sân khung đá (Assets/Meshes/SanKhungDa) phóng 13/3 lần, mặt cỏ, bóng giả dưới chân bàn, " +
                "nền BG_SanDau_V2 sau bàn, 4 khay 6 ô đá, 4 điểm spawn, 4 capybara cưỡi mây, ánh sáng, " +
                "và đặt lại Main Camera. Kèm theo: import ảnh thẻ, thư viện tượng, nhịp độ ván đấu.\n\n" +
                "Capybara dùng prefab trong Assets/Prefabs — prefab đã có thì giữ nguyên. Riêng Relic_Cell " +
                "được đổi phần hình sang ô đá (CellBase = gờ, CellSocket = nền ô), tượng thu nhỏ cho vừa ô.\n\n" +
                "4 gờ hộp của sân cũ (Ledge_*) và tấm nền xám Ground sẽ bị XOÁ.\n\n" +
                "Dựng xong nhớ chạy lại menu Bake cú ném: cột đá góc là vật cản mới.\n\n" +
                "Chạy lại nhiều lần được. Ctrl+Z một lần là hoàn tác (trừ ánh sáng môi trường).",
                "Dựng", "Huỷ");
            if (!ok) return;

            Undo.SetCurrentGroupName("Dựng sân đấu Coinpybara");
            int group = Undo.GetCurrentGroup();

            SetupCardSprites();
            if (!ImportArenaTextures()) return;
            var mats = BuildMaterials();
            var arena = ImportArenaModels(mats);
            if (arena == null) return;
            var prefabs = BuildPrefabs(mats, arena);
            if (prefabs == null) return;
            var root = GetOrCreate(null, TabletopRoot);

            RemoveOldTable(root);
            BuildArenaModel(root, arena);
            BuildFloor(root, mats, arena);
            BuildGroundShadow(root, mats);
            BuildSpawns(root);
            BuildCapys(root, mats, prefabs);
            BuildStations(root, prefabs);
            BuildCard(root, mats);
            var cam = SetupCamera();
            if (cam != null) BuildBackground(cam);
            SetupLighting();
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
                      $"Sân khung đá ×{TableScale:0.###}: mặt chơi {FieldSize:0.##}×{FieldSize:0.##}, mặt đá y={StoneTopY:0.###}, " +
                      $"camera góc {CamPitch}° FOV {CamFov}. Nhớ chạy lại Coinpybara ▸ Bake cú ném xúc xắc + đồng xu. " +
                      "Không thấy dòng này trong Console = menu chưa chạy, hoặc Unity chưa biên dịch lại.");
        }

        /// <summary>
        /// Đổi mỗi lần sửa trình dựng. In ra Console lúc chạy xong, để phân biệt "đã chạy mà
        /// vẫn lỗi" với "Unity còn đang chạy bản code cũ".
        /// </summary>
        private const string BuilderVersion = "v15 — sân khung đá, nền V2, ô đá";

        // ============================================================
        //  SÂN KHUNG ĐÁ
        // ============================================================

        private class ArenaAssets
        {
            public GameObject model;        // SanDau_KhungDa.fbx
            public Mesh grass;              // mặt cỏ trong FBX — dùng làm ArenaFloor
            public Mesh slotEdge, slotFloor; // O_BaoVat_Da tách đôi: gờ (Da_Lat) và nền ô (O_Nen)
        }

        /// <summary>Import settings cho texture đá + cỏ (chỉ ghi khi khác). Thiếu file thì báo lỗi rồi dừng.</summary>
        private static bool ImportArenaTextures()
        {
            foreach (var tex in new[] { "Da_Lat", "Da_Cot", "Da_Tuong", "Co_San" })
            {
                var ti = AssetImporter.GetAtPath($"{ArenaTexFolder}/{tex}.png") as TextureImporter;
                if (ti == null)
                {
                    Debug.LogError($"[ArenaBuilder] Không thấy {ArenaTexFolder}/{tex}.png — chép models/san_khung_da/textures vào đó.");
                    return false;
                }
                // Đá lát lặp liền; cỏ phủ đúng một lần (viền tối nhẹ vẽ sẵn ở mép) nên kẹp mép.
                var wrap = tex == "Co_San" ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
                if (ti.wrapMode == wrap && ti.mipmapEnabled && ti.maxTextureSize == 1024) continue;
                ti.textureType = TextureImporterType.Default;
                ti.sRGBTexture = true;
                ti.mipmapEnabled = true;
                ti.wrapMode = wrap;
                ti.maxTextureSize = 1024;
                ti.SaveAndReimport();
            }
            return true;
        }

        /// <summary>
        /// Import settings + remap vật liệu cho 2 FBX sân (chỉ reimport khi có gì khác), rồi tách ô bảo vật
        /// thành hai mesh. Nạp mesh SAU khi reimport — tham chiếu lấy trước đó bị huỷ theo lần reimport.
        /// </summary>
        private static ArenaAssets ImportArenaModels(Materials m)
        {
            // Vật liệu nhúng trong FBX → material URP của dự án (Assets/Materials/Arena), theo tên.
            var remaps = new Dictionary<string, Material>
            {
                { "Da_Lat", m.daLat }, { "Da_Cot", m.daCot }, { "Da_Tuong", m.daTuong }, { "Khe_Da", m.kheDa },
                { "Qua_Quyt", m.qua }, { "La_Xanh", m.la }, { "Co_Min", m.floor }, { "O_Nen", m.cellSocket },
            };

            foreach (var p in new[] { ArenaFbxPath, SlotFbxPath })
            {
                var mi = AssetImporter.GetAtPath(p) as ModelImporter;
                if (mi == null)
                {
                    Debug.LogError($"[ArenaBuilder] Không thấy {p} — chép models/san_khung_da của gói bàn giao vào {ArenaMeshFolder}.");
                    return null;
                }
                // Blender xuất "FBX All" + "Apply Transform": nhập vào đúng mét, trục Y lên (đã thử batchmode 04/11/2026).
                bool dirty = !mi.useFileScale || !Mathf.Approximately(mi.globalScale, 1f) || mi.importCameras
                             || mi.importLights || mi.importAnimation || mi.addCollider
                             || mi.importTangents != ModelImporterTangents.None
                             || mi.materialImportMode != ModelImporterMaterialImportMode.ImportStandard;
                mi.useFileScale = true;
                mi.globalScale = 1f;
                mi.importCameras = false;
                mi.importLights = false;
                mi.importAnimation = false;
                mi.animationType = ModelImporterAnimationType.None;
                mi.addCollider = false;
                mi.importTangents = ModelImporterTangents.None;   // không có normal map
                mi.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;

                var current = mi.GetExternalObjectMap();
                foreach (var kv in remaps)
                {
                    var id = new AssetImporter.SourceAssetIdentifier(typeof(Material), kv.Key);
                    if (current.TryGetValue(id, out var have) && have == kv.Value) continue;
                    mi.AddRemap(id, kv.Value);
                    dirty = true;
                }
                if (dirty) mi.SaveAndReimport();
            }

            var a = new ArenaAssets { model = AssetDatabase.LoadAssetAtPath<GameObject>(ArenaFbxPath) };
            a.grass = FindMesh(ArenaFbxPath, "MatSan_Co");
            var slot = FindMesh(SlotFbxPath, "O_BaoVat_Da");
            if (a.model == null || a.grass == null || slot == null || slot.subMeshCount < 2)
            {
                Debug.LogError("[ArenaBuilder] FBX sân thiếu KhungDa / MatSan_Co / O_BaoVat_Da (2 vật liệu) — kiểm tra lại file bàn giao.");
                return null;
            }
            a.slotEdge  = SplitSubMesh(slot, 0, $"{ArenaMeshFolder}/O_BaoVat_Vien.asset");
            a.slotFloor = SplitSubMesh(slot, 1, $"{ArenaMeshFolder}/O_BaoVat_Nen.asset");
            return a;
        }

        private static Mesh FindMesh(string path, string name)
        {
            foreach (var o in AssetDatabase.LoadAllAssetsAtPath(path))
                if (o is Mesh m && m.name == name) return m;
            return null;
        }

        /// <summary>
        /// Một vật liệu của ô thành một mesh riêng. Player3DStation tô màu NGUYÊN renderer (renderer.material),
        /// nên gờ và nền ô phải là hai renderer — giữ đúng hai vai CellBase / CellSocket của ô cũ, khỏi sửa logic.
        /// Ghi đè vào asset có sẵn để giữ GUID.
        /// </summary>
        private static Mesh SplitSubMesh(Mesh src, int sub, string path)
        {
            var srcV = src.vertices; var srcN = src.normals; var srcUv = src.uv;
            var srcTri = src.GetTriangles(sub);
            var remap = new Dictionary<int, int>();
            var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>();
            var tri = new int[srcTri.Length];
            for (int i = 0; i < srcTri.Length; i++)
            {
                int k = srcTri[i];
                if (!remap.TryGetValue(k, out int j))
                {
                    j = v.Count;
                    remap[k] = j;
                    v.Add(srcV[k]);
                    n.Add(srcN.Length > k ? srcN[k] : Vector3.up);
                    uv.Add(srcUv.Length > k ? srcUv[k] : Vector2.zero);
                }
                tri[i] = j;
            }

            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            bool isNew = mesh == null;
            if (isNew) mesh = new Mesh();
            mesh.Clear();
            mesh.name = System.IO.Path.GetFileNameWithoutExtension(path);
            mesh.SetVertices(v);
            mesh.SetNormals(n);
            mesh.SetUVs(0, uv);
            mesh.SetTriangles(tri, 0);
            mesh.RecalculateBounds();
            if (isNew) AssetDatabase.CreateAsset(mesh, path);
            else EditorUtility.SetDirty(mesh);
            return mesh;
        }

        private static void RemoveOldTable(GameObject root)
        {
            // Bàn elip đời đầu và 4 gờ hộp của sân cũ — sân đá đã có dải đá riêng.
            // "Ground": tấm nền xám 100×100 dựng tay từ hồi đầu, mặt trên ở y −0,175. Sân đá hạ chân xuống −1,57
            // nên tấm này vùi mất tường đá dưới mép bàn và che cả ảnh nền — mặt đất giờ do BG_SanDau_V2 vẽ.
            foreach (var name in new[] { "CenterTable", "Ledge_Bottom", "Ledge_Top", "Ledge_Left", "Ledge_Right", "Ground" })
            {
                var old = root.transform.Find(name);
                if (old == null) continue;
                Undo.DestroyObjectImmediate(old.gameObject);
                Debug.Log($"[ArenaBuilder] Xoá {name} của sân cũ.");
            }
        }

        /// <summary>
        /// Khung đá + 4 cột, nguyên FBX, phóng TableScale lần. Unity nhập mô hình xoay 180° quanh trục đứng
        /// so với Blender (cột .002 của Blender ở (−1,35; 1,35) ra (1,35; −1,35)), nên xoay lại 180° để mặt
        /// gần camera đúng là mặt gần trong file .blend và ảnh mẫu. Mặt cỏ của FBX tắt đi: ArenaFloor thay nó.
        /// </summary>
        private static void BuildArenaModel(GameObject root, ArenaAssets a)
        {
            var g = GetOrReplaceWithPrefab(root, ArenaModelName, a.model);
            Undo.RecordObject(g.transform, "Đặt sân khung đá");
            g.transform.localPosition = new Vector3(0f, TableBaseY, 0f);
            g.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            g.transform.localScale = Vector3.one * TableScale;

            var grass = g.transform.Find("MatSan_Co");
            if (grass != null && grass.gameObject.activeSelf)
            {
                Undo.RecordObject(grass.gameObject, "Tắt mặt cỏ FBX");
                grass.gameObject.SetActive(false);
            }

            // Bóng thật đang tắt cả game (ShadowToggle) — bóng tiếp đất là tấm bóng giả BongGia_Ban.
            foreach (var r in g.GetComponentsInChildren<Renderer>(true))
            {
                if (r.shadowCastingMode == UnityEngine.Rendering.ShadowCastingMode.Off) continue;
                Undo.RecordObject(r, "Tắt đổ bóng sân");
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        }

        /// <summary>
        /// ArenaFloor là MẶT CỎ của FBX (đúng UV, phủ một lần). Tên và vai giữ nguyên vì nhiều chỗ đọc nó:
        /// TapToMove bắn tia vào collider, TableThrowView đo cỡ + độ cao sân từ renderer, màn hướng dẫn khoanh sáng.
        /// </summary>
        private static void BuildFloor(GameObject root, Materials m, ArenaAssets a)
        {
            var floor = GetOrCreatePrimitive(root, "ArenaFloor", PrimitiveType.Cube);
            Undo.RecordObject(floor.transform, "Đặt mặt cỏ");
            floor.transform.localPosition = new Vector3(0f, TableBaseY, 0f);
            floor.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            floor.transform.localScale = Vector3.one * TableScale;

            var mf = floor.GetComponent<MeshFilter>();
            Undo.RecordObject(mf, "Đổi mesh mặt cỏ");
            mf.sharedMesh = a.grass;

            // Collider mỏng, mặt trên trùng mặt cỏ (local, trước khi nhân TableScale).
            var box = floor.GetComponent<BoxCollider>();
            if (box == null) box = Undo.AddComponent<BoxCollider>(floor);
            Undo.RecordObject(box, "Collider mặt cỏ");
            box.center = new Vector3(0f, BlGrassY - 0.01f, 0f);
            box.size = new Vector3(BlGrassHalf * 2f, 0.02f, BlGrassHalf * 2f);

            var r = floor.GetComponent<Renderer>();
            Undo.RecordObject(r, "Tắt đổ bóng mặt cỏ");
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            Paint(floor, m.floor);
        }

        // Bóng giả: ảnh nền là 2D nên không nhận bóng, và bóng thật đang tắt cả game. Một tấm mờ nằm sát mặt
        // đất của nền, to hơn chân bàn một chút; phần giữa bị bàn che, chỉ còn quầng tối quanh chân bàn và 4 cột.
        private const float ShadowMargin  = 0.2f;    // mét Blender, mỗi phía ngoài khung 3,0
        private const float ShadowOffsetZ = 0.06f;   // mét Blender, lệch về phía xa theo nắng
        private const float ShadowAlpha   = 0.5f;
        private static string ShadowTexPath => $"{ArenaTexFolder}/BongGia_Ban.png";

        private static void BuildGroundShadow(GameObject root, Materials m)
        {
            var q = GetOrCreatePrimitive(root, "BongGia_Ban", PrimitiveType.Quad);
            StripCollider(q);
            Undo.RecordObject(q.transform, "Đặt bóng giả");
            float size = (BlTableW + 2f * ShadowMargin) * TableScale;
            q.transform.localPosition = new Vector3(0f, TableBaseY + 0.01f, ShadowOffsetZ * TableScale);
            q.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);   // Quad nhìn về −Z, xoay cho ngửa lên
            q.transform.localScale = new Vector3(size, size, 1f);
            var r = q.GetComponent<Renderer>();
            Undo.RecordObject(r, "Bóng giả");
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            Paint(q, m.shadow);
        }

        /// <summary>
        /// Ảnh bóng: đặc ở phần chân bàn, mờ dần ra mép. Tạo một lần; muốn đổi độ nhoè thì xoá file rồi chạy lại.
        /// </summary>
        private static Texture2D EnsureShadowTexture()
        {
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(ShadowTexPath);
            if (tex != null) return tex;

            const int N = 256;
            float table = BlTableW / (BlTableW + 2f * ShadowMargin);   // chân bàn chiếm bao nhiêu phần ảnh
            var t = new Texture2D(N, N, TextureFormat.RGBA32, false);
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    // Khoảng cách ra ngoài chân bàn (bo góc), chuẩn hoá theo bề rộng phần mờ.
                    float u = Mathf.Abs((x + 0.5f) / N * 2f - 1f), v = Mathf.Abs((y + 0.5f) / N * 2f - 1f);
                    float dx = Mathf.Max(0f, u - table), dy = Mathf.Max(0f, v - table);
                    float d = Mathf.Sqrt(dx * dx + dy * dy) / (1f - table);
                    float a = 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(d));
                    t.SetPixel(x, y, new Color(0f, 0f, 0f, a * a));
                }
            t.Apply();
            System.IO.File.WriteAllBytes(ShadowTexPath, t.EncodeToPNG());
            Object.DestroyImmediate(t);
            AssetDatabase.ImportAsset(ShadowTexPath);
            var ti = (TextureImporter)AssetImporter.GetAtPath(ShadowTexPath);
            ti.alphaIsTransparency = true;
            ti.wrapMode = TextureWrapMode.Clamp;
            ti.mipmapEnabled = true;
            ti.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(ShadowTexPath);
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

                // Dải đá thẳng nên 6 ô xếp thẳng hàng, Rotation Y = 0 hết. Gốc ô ở tâm đáy, đặt lên mặt đá.
                var cell = GetOrReplaceWithPrefab(tray, $"Cell_{i + 1}", pf.cell);
                Undo.RecordObject(cell.transform, "Đặt ô khay");
                cell.transform.localPosition = new Vector3(x, StoneTopY, 0f);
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
        private static Prefabs BuildPrefabs(Materials m, ArenaAssets arena)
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

            var cell = AssetDatabase.LoadAssetAtPath<GameObject>(CellPrefabPath) ?? CreateCellPrefab(m, statue);
            UpgradeCellPrefab(m, arena);

            return new Prefabs
            {
                statue = statue,
                cell = cell,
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

        /// <summary>
        /// Relic_Cell: gờ ô (CellBase) + nền ô (CellSocket) + một Relic_Statue lồng bên trong. Phần hình do
        /// UpgradeCellPrefab đắp ngay sau, cho cả prefab mới lẫn prefab của bản builder cũ.
        /// </summary>
        private static GameObject CreateCellPrefab(Materials m, GameObject statuePrefab)
        {
            var root = new GameObject("Relic_Cell");
            new GameObject("CellBase", typeof(MeshFilter), typeof(MeshRenderer)).transform.SetParent(root.transform, false);
            new GameObject("CellSocket", typeof(MeshFilter), typeof(MeshRenderer)).transform.SetParent(root.transform, false);

            var st = (GameObject)PrefabUtility.InstantiatePrefab(statuePrefab);
            st.name = "Statue";
            st.transform.SetParent(root.transform, false);

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, CellPrefabPath);
            Object.DestroyImmediate(root);
            Debug.Log($"[ArenaBuilder] Tạo {CellPrefabPath}.");
            return prefab;
        }

        /// <summary>
        /// Đắp phần hình ô đá O_BaoVat_Da vào Relic_Cell, sửa tại chỗ để giữ GUID: gờ đá vào CellBase (sáng
        /// lên khi tới lượt), nền ô vào CellSocket (màu ghế, loé khi tung). Tên và vai hai renderer giữ nguyên
        /// nên Player3DStation không phải sửa gì. Tượng đứng trên nền ô, thu nhỏ theo cỡ ô mới.
        /// Chỉ đụng vào các phần này; chỉnh tay khác trong prefab (Hover, tốc độ xoay...) giữ nguyên.
        /// </summary>
        private static void UpgradeCellPrefab(Materials m, ArenaAssets arena)
        {
            var contents = PrefabUtility.LoadPrefabContents(CellPrefabPath);
            try
            {
                bool changed = SkinCellPart(contents.transform, "CellBase", arena.slotEdge, m.cellBase);
                changed |= SkinCellPart(contents.transform, "CellSocket", arena.slotFloor, m.cellSocket);

                var st = contents.transform.Find("Statue");
                if (st == null)
                {
                    Debug.LogError($"[ArenaBuilder] {CellPrefabPath} thiếu con Statue — tượng sẽ không hiện.");
                }
                else
                {
                    var pos = new Vector3(0f, SocketTopY, 0f);
                    var scale = Vector3.one * StatueScale;
                    if (st.localPosition != pos || st.localScale != scale)
                    {
                        st.localPosition = pos;
                        st.localScale = scale;
                        changed = true;
                    }
                }

                if (changed)
                {
                    PrefabUtility.SaveAsPrefabAsset(contents, CellPrefabPath);
                    Debug.Log($"[ArenaBuilder] Đổi {CellPrefabPath} sang ô đá, tượng ×{StatueScale:0.00}.");
                }
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(contents);
            }
        }

        private static bool SkinCellPart(Transform cell, string name, Mesh mesh, Material mat)
        {
            var t = cell.Find(name);
            if (t == null)
            {
                t = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer)).transform;
                t.SetParent(cell, false);
            }
            bool changed = false;

            // Ô cũ là khối Cube có collider — bỏ đi, ô không được chắn tia bấm vào thẻ bài.
            foreach (var c in t.GetComponents<Collider>()) { Object.DestroyImmediate(c); changed = true; }

            // So sánh tường minh: trong Editor GetComponent trả "null giả", toán tử ?? coi nó là có.
            var mf = t.GetComponent<MeshFilter>();
            if (mf == null) mf = t.gameObject.AddComponent<MeshFilter>();
            var mr = t.GetComponent<MeshRenderer>();
            if (mr == null) mr = t.gameObject.AddComponent<MeshRenderer>();
            if (mf.sharedMesh != mesh) { mf.sharedMesh = mesh; changed = true; }
            if (mr.sharedMaterial != mat) { mr.sharedMaterial = mat; changed = true; }
            if (mr.shadowCastingMode != UnityEngine.Rendering.ShadowCastingMode.Off)
            {
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                changed = true;
            }

            var scale = Vector3.one * TableScale;
            if (t.localPosition != Vector3.zero || t.localRotation != Quaternion.identity || t.localScale != scale)
            {
                t.localPosition = Vector3.zero;
                t.localRotation = Quaternion.identity;
                t.localScale = scale;
                changed = true;
            }
            return changed;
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
                // Thân bo góc khớp góc ảnh lưng (CardRounding, 16% bề ngang); BoxCollider giữ nguyên.
                SetSlab(deck.gameObject, "Assets/Meshes/Deck_Slab.asset", DeckW, DeckD);
            }

            if (LoadTexture("BACK_Normal") == null || LoadTexture("BACK_Mystery") == null)
            {
                Debug.LogError("[ArenaBuilder] Thiếu BACK_Normal.png hoặc BACK_Mystery.png trong " + CardRounding.RoundedDir +
                               " — chạy Coinpybara ▸ Công cụ lẻ ▸ Bo góc ảnh thẻ trước, không thì mặt lưng trắng trơn.");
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
                SetSlab(card.gameObject, "Assets/Meshes/Card_Slab.asset", CardW, CardD);
            }

            var front = cardRoot.Find("FrontFace") as RectTransform;
            var back = cardRoot.Find("BackFace") as RectTransform;
            Image faceImg = null, backImg = null;

            if (front == null) Debug.LogError("[ArenaBuilder] Không thấy CardRoot/FrontFace — mặt ngửa sẽ không hiện.");
            else
            {
                SizeCanvas(front);
                PlaceCardFace(front, faceUp: true);
                DisableFaceRaycasts(front.gameObject);
                // Nằm dưới cùng để lớp chữ dự phòng (thẻ chưa có ảnh) vẫn vẽ đè lên được.
                faceImg = EnsureStretchImage(front, "CardFaceImage", asFirstChild: true);
            }

            if (back == null) Debug.LogError("[ArenaBuilder] Không thấy CardRoot/BackFace — mặt úp sẽ không hiện.");
            else
            {
                SizeCanvas(back);
                PlaceCardFace(back, faceUp: false);
                DisableFaceRaycasts(back.gameObject);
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

        /// <summary>Thay mesh Cube bằng khối bo 4 góc (kích thước world sizeX × sizeZ, object vẫn kéo giãn như cũ).</summary>
        private static void SetSlab(GameObject g, string meshPath, float sizeX, float sizeZ)
        {
            var mf = g.GetComponent<MeshFilter>();
            if (mf == null) { Debug.LogError($"[ArenaBuilder] {g.name} không có MeshFilter — chưa bo góc được."); return; }
            Undo.RecordObject(mf, "Bo góc " + g.name);
            mf.sharedMesh = CardRounding.SlabMesh(meshPath, sizeX, sizeZ, CardRounding.RadiusOfWidth * sizeX);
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
            img.raycastTarget = false;
            return img;
        }

        private static void DisableFaceRaycasts(GameObject face)
        {
            if (face == null) return;
            foreach (var r in face.GetComponentsInChildren<GraphicRaycaster>(true))
            {
                Undo.RecordObject(r, "Tắt raycast mặt thẻ");
                r.enabled = false;
            }
            foreach (var g in face.GetComponentsInChildren<Graphic>(true))
            {
                Undo.RecordObject(g, "Tắt raycast mặt thẻ");
                g.raycastTarget = false;
            }
        }

        private static Sprite LoadSprite(string fileName)
        {
            return AssetDatabase.LoadAssetAtPath<Sprite>($"{CardRounding.RoundedDir}/{fileName}.png");   // bản bo góc
        }

        /// <summary>Cùng file ảnh, nhưng lấy dạng Texture để nhét vào material 3D.</summary>
        private static Texture2D LoadTexture(string fileName)
        {
            return AssetDatabase.LoadAssetAtPath<Texture2D>($"{CardRounding.RoundedDir}/{fileName}.png");   // bản bo góc
        }

        // ============================================================
        //  XÚC XẮC 3D
        // ============================================================

        /// <summary>
        /// Cục xúc xắc là CON CỦA CAMERA, đặt trước ống kính một khoảng cố định — nên nó luôn
        /// nằm giữa khung hình với đúng một kích thước, không phụ thuộc camera ngắm đâu.
        /// Mặt số vẽ sẵn trên texture capy (ThrowPieceSkin), không còn nặn chấm cầu.
        /// </summary>
        private static void BuildDice(Camera cam)
        {
            const float Dist = 4f;       // khoảng cách trước ống kính
            const float Size = 1.05f;

            var cube = GetOrCreatePrimitive(cam.gameObject, "DiceCube", PrimitiveType.Cube);
            cube.transform.localPosition = new Vector3(0f, 0f, Dist);
            cube.transform.localRotation = Quaternion.identity;
            cube.transform.localScale = Vector3.one * Size;
            StripCollider(cube);

            // Xoá chấm cầu của bản dựng cũ.
            for (int i = cube.transform.childCount - 1; i >= 0; i--)
                Undo.DestroyObjectImmediate(cube.transform.GetChild(i).gameObject);

            ThrowPieceSkin.Dice(cube);
            cube.SetActive(false);
        }

        // ============================================================
        //  CAMERA
        // ============================================================

        /// <summary>
        /// Camera Blender (HANDOFF mục 5) phóng TableScale lần, tính từ chân bàn — cùng chỗ đứng so với mặt đá
        /// như lúc vẽ nền BG_SanDau_V2. Sân cũ cũng ra đúng hình thang này (camera cũ cao hơn 0,25 vì mặt sàn
        /// cũ thấp hơn mặt gờ nhiều hơn). Nền vẽ không có trời nên camera xoá bằng màu mép ảnh, khỏi lộ skybox
        /// khi màn hình rộng hơn tỉ lệ 2,36.
        /// </summary>
        private static Camera SetupCamera()
        {
            var cam = Camera.main;
            if (cam == null)
            {
                Debug.LogWarning("[ArenaBuilder] Không tìm thấy Main Camera — bỏ qua bước đặt camera. " +
                                 "Kiểm tra camera đã gắn tag MainCamera chưa.");
                return null;
            }

            var pos = new Vector3(0f, TableBaseY, 0f) + BlCamPos * TableScale;

            Undo.RecordObject(cam.transform, "Đặt Main Camera");
            Undo.RecordObject(cam, "Đặt Main Camera");
            cam.transform.position = pos;
            cam.transform.rotation = Quaternion.Euler(CamPitch, 0f, 0f);
            cam.orthographic = false;
            cam.fieldOfView = CamFov;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = BgEdgeColor;
            if (cam.farClipPlane < BgDistance + 50f) cam.farClipPlane = BgDistance + 50f;
            EditorUtility.SetDirty(cam);

            BuildDice(cam);

            Debug.Log($"[ArenaBuilder] Main Camera → Position {pos}, Rotation ({CamPitch}, 0, 0), FOV {CamFov}");
            return cam;
        }

        // ============================================================
        //  NỀN SAU BÀN
        // ============================================================

        private const string BgSpritePath = "Assets/Sprites/Arena/BG_SanDau_V2.png";
        private const string BgRootName   = "[Background_SanDau]";
        private const float BgDistance    = 400f;   // xa hơn mọi thứ trên sân, nên bàn và hiệu ứng vẽ đè lên
        private static readonly Color BgEdgeColor = new Color32(134, 110, 55, 255);   // trung bình hai mép ảnh nền

        /// <summary>
        /// Ảnh nền vẽ riêng cho đúng camera này. Canvas Screen Space - Camera đặt ở BgDistance: ảnh cao bằng màn
        /// hình, canh giữa, giữ tỉ lệ (AspectRatioFitter) — đổi tỉ lệ màn hình thì nền và sân vẫn khớp, chỉ hai
        /// bên bị cắt. Không có GraphicRaycaster nên không chặn chạm nào.
        /// </summary>
        private static void BuildBackground(Camera cam)
        {
            var ti = AssetImporter.GetAtPath(BgSpritePath) as TextureImporter;
            if (ti == null)
            {
                Debug.LogError($"[ArenaBuilder] Không thấy {BgSpritePath} — chép figma/images/BG_SanDau_V2.png vào đó.");
                return;
            }
            // Ảnh 4096×1738, PNG 10 MB: nén khi nhập (Android ASTC 6x6). Mip để thu về 1080 không bị rỗ.
            var android = ti.GetPlatformTextureSettings("Android");
            if (ti.textureType != TextureImporterType.Sprite || ti.maxTextureSize != 4096 || !ti.mipmapEnabled
                || !android.overridden || android.format != TextureImporterFormat.ASTC_6x6)
            {
                ti.textureType = TextureImporterType.Sprite;
                ti.spriteImportMode = SpriteImportMode.Single;
                ti.mipmapEnabled = true;
                ti.maxTextureSize = 4096;
                ti.textureCompression = TextureImporterCompression.CompressedHQ;
                ti.wrapMode = TextureWrapMode.Clamp;
                android.overridden = true;
                android.maxTextureSize = 4096;
                android.format = TextureImporterFormat.ASTC_6x6;
                ti.SetPlatformTextureSettings(android);
                ti.SaveAndReimport();
            }
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(BgSpritePath);

            var root = GetOrCreate(null, BgRootName);
            var canvas = root.GetComponent<Canvas>();
            if (canvas == null) canvas = Undo.AddComponent<Canvas>(root);
            Undo.RecordObject(canvas, "Đặt canvas nền");
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = cam;
            canvas.planeDistance = BgDistance;
            canvas.sortingOrder = -100;   // trong suốt cùng lớp thì nền vẽ trước hiệu ứng

            var bg = root.transform.Find("BG") as RectTransform;
            if (bg == null)
            {
                var g = new GameObject("BG", typeof(RectTransform), typeof(Image), typeof(AspectRatioFitter));
                Undo.RegisterCreatedObjectUndo(g, "Tạo ảnh nền");
                bg = (RectTransform)g.transform;
                bg.SetParent(root.transform, false);
            }
            Undo.RecordObject(bg, "Căn ảnh nền");
            bg.anchorMin = new Vector2(0.5f, 0f);
            bg.anchorMax = new Vector2(0.5f, 1f);
            bg.pivot = new Vector2(0.5f, 0.5f);
            bg.anchoredPosition = Vector2.zero;
            bg.sizeDelta = Vector2.zero;
            bg.localScale = Vector3.one;

            var img = bg.GetComponent<Image>();
            Undo.RecordObject(img, "Ảnh nền");
            img.sprite = sprite;
            img.color = Color.white;
            img.raycastTarget = false;

            var fit = bg.GetComponent<AspectRatioFitter>();
            Undo.RecordObject(fit, "Giữ tỉ lệ nền");
            fit.aspectMode = AspectRatioFitter.AspectMode.HeightControlsWidth;
            fit.aspectRatio = sprite != null ? sprite.rect.width / sprite.rect.height : 4096f / 1738f;
        }

        // ============================================================
        //  ÁNH SÁNG
        // ============================================================

        // Theo ảnh mẫu (arena_stone.py): nắng ấm (1, 0.86, 0.66 tuyến tính) chiếu từ phía gần, chếch 52° khỏi
        // phương đứng, cộng ánh trời xanh nhạt. Cường độ quy đổi để mặt cỏ ra đúng màu ảnh mẫu (cỏ xanh tươi,
        // không thẫm): ảnh mẫu (137,211,78) ≈ ảnh gốc Co_San (135,217,71), tức tổng ánh sáng trên mặt ngửa ≈ 1.
        // Màu nhập ở đây là màu Inspector (sRGB).
        private static readonly Color SunColor     = new Color(1.00f, 0.935f, 0.835f);
        private const float SunIntensity           = 0.8f;
        private static readonly Vector3 SunEuler   = new Vector3(37.7f, 8.1f, 0f);
        private static readonly Color AmbientSky     = new Color(0.72f, 0.74f, 0.81f);
        private static readonly Color AmbientEquator = new Color(0.70f, 0.68f, 0.66f);
        private static readonly Color AmbientGround  = new Color(0.55f, 0.45f, 0.36f);   // hắt từ sân gạch

        /// <summary>
        /// Đèn mặt trời + ánh sáng môi trường cho cảnh. RenderSettings không vào Undo — muốn trả lại thì đổi
        /// trong Window ▸ Rendering ▸ Lighting.
        /// </summary>
        private static void SetupLighting()
        {
            Light sun = RenderSettings.sun;
            if (sun == null)
                foreach (var l in Object.FindObjectsOfType<Light>())
                    if (l.type == LightType.Directional) { sun = l; break; }

            if (sun == null) Debug.LogWarning("[ArenaBuilder] Không thấy Directional Light — bỏ qua bước đặt nắng.");
            else
            {
                Undo.RecordObject(sun, "Đặt nắng");
                Undo.RecordObject(sun.transform, "Đặt nắng");
                sun.color = SunColor;
                sun.intensity = SunIntensity;
                sun.transform.rotation = Quaternion.Euler(SunEuler);
                EditorUtility.SetDirty(sun);
            }

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = AmbientSky;
            RenderSettings.ambientEquatorColor = AmbientEquator;
            RenderSettings.ambientGroundColor = AmbientGround;
            RenderSettings.ambientIntensity = 1f;
        }

        // ============================================================
        //  TIỆN ÍCH
        // ============================================================

        private class Materials
        {
            public Material floor, cellBase, cellSocket, deckEdge, deckTop;
            public Material daLat, daCot, daTuong, kheDa, qua, la, shadow;
            public Material[] player = new Material[4];
        }

        private static Materials BuildMaterials()
        {
            Directory.CreateDirectory(MatFolder);
            // Màu vật liệu Blender là màu tuyến tính; ở đây đã đổi sang màu Inspector (sRGB).
            var m = new Materials
            {
                floor      = Mat("Arena_Floor", Color.white, ArenaTex("Co_San"), 0.05f),
                daLat      = Mat("Arena_DaLat", Color.white, ArenaTex("Da_Lat"), 0.1f),
                daCot      = Mat("Arena_DaCot", Color.white, ArenaTex("Da_Cot"), 0.08f),
                daTuong    = Mat("Arena_DaTuong", Color.white, ArenaTex("Da_Tuong"), 0.08f),
                kheDa      = Mat("Arena_KheDa", new Color32(0xA9, 0x68, 0x3F, 255), null, 0.03f),   // vữa đất nung giữa các viên đá
                qua        = Mat("Arena_QuaQuyt", new Color(0.98f, 0.66f, 0.19f), null, 0.5f),
                la         = Mat("Arena_LaXanh", new Color(0.49f, 0.70f, 0.35f), null, 0.4f),

                // Gờ ô dùng chung vân đá lát với khung; Player3DStation nhuộm màu ghế lên nó khi tới lượt
                // (màu nền trắng = giữ nguyên vân). Nền ô mang màu ghế lúc chơi, màu ở đây chỉ là lúc dựng.
                cellBase   = Mat("Arena_CellBase", Color.white, ArenaTex("Da_Lat"), 0.1f),
                cellSocket = Mat("Arena_CellSocket", new Color32(0xD9, 0xC4, 0xA0, 255), null, 0.1f),

                // Cạnh chồng bài là mép giấy — trắng ngà, không phải màu gỗ.
                deckEdge   = Mat("Arena_DeckEdge",   new Color(0.902f, 0.878f, 0.831f)),
                deckTop    = Mat("Arena_DeckTop",    Color.white, LoadTexture("BACK_Normal")),
            };
            for (int i = 0; i < 4; i++)
                m.player[i] = Mat($"Arena_Player{i}", Seats[i].color);
            m.shadow = ShadowMat();

            // Ảnh lưng bo góc có 4 góc trong suốt → cắt bỏ, lộ thân chồng bài bo góc bên dưới.
            if (m.deckTop.HasProperty("_AlphaClip")) m.deckTop.SetFloat("_AlphaClip", 1f);
            if (m.deckTop.HasProperty("_Cutoff")) m.deckTop.SetFloat("_Cutoff", 0.5f);
            m.deckTop.EnableKeyword("_ALPHATEST_ON");
            m.deckTop.SetOverrideTag("RenderType", "TransparentCutout");
            m.deckTop.renderQueue = (int)UnityEngine.Rendering.RenderQueue.AlphaTest;
            EditorUtility.SetDirty(m.deckTop);
            return m;
        }

        private static Texture2D ArenaTex(string name) =>
            AssetDatabase.LoadAssetAtPath<Texture2D>($"{ArenaTexFolder}/{name}.png");

        /// <summary>
        /// Bóng giả: Sprites/Default nhận alpha của ảnh và trong suốt sẵn (URP vẫn vẽ, như dấu chạm TapMarker).
        /// </summary>
        private static Material ShadowMat()
        {
            string path = $"{MatFolder}/Arena_BongGia.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(Shader.Find("Sprites/Default")) { name = "Arena_BongGia" };
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.mainTexture = EnsureShadowTexture();
            mat.color = new Color(1f, 1f, 1f, ShadowAlpha);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material Mat(string name, Color c) => Mat(name, c, null);

        private static Material Mat(string name, Color c, Texture tex, float smoothness)
        {
            var mat = Mat(name, c, tex);
            // Đá và cỏ nhám — để mặc định 0.5 thì nắng loá thành vệt bóng.
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", smoothness);
            return mat;
        }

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
