using System.IO;
using UnityEditor;
using UnityEngine;
using Coinpybara.Shop;

namespace Coinpybara.EditorTools
{
    /// <summary>
    /// Model capy thật ngồi trên mây, thay khối capsule tạm. Dựng sân đấu gọi tự động; muốn chạy
    /// riêng bước này: Coinpybara ▸ Công cụ lẻ ▸ Gắn mô hình capy.
    ///
    /// TẠM THỜI gắn cứng mỗi người một model (bảng Riders). Model không đặt trong prefab
    /// Player_Capy mà là con thêm vào từng instance Capy_0..3 trong scene:
    ///     Capy_i ▸ Visual ▸ Rider ▸ Model   ← instance của Assets/Prefabs/CapyModels/CapyModel_&lt;tên&gt;
    ///
    /// CỠ DO SCRIPT QUẢN: mỗi lần chạy, model trong prefab CapyModel_&lt;tên&gt; được căn lại — đứng
    /// thẳng, chân ở gốc, CAO đúng RiderHeight × heightScale. Căn theo chiều cao (không theo bề
    /// ngang) để con thân dài như cá sấu vẫn cao ngang các con khác. Chỉnh cỡ thì sửa hằng ở đây
    /// rồi chạy lại — chỉnh tay trong prefab sẽ bị ghi đè. Đám mây không bị đụng tới.
    ///
    /// Kèm theo: chụp mặt từng model ra Assets/Resources/Avatars/Avatar_&lt;id&gt;.png làm avatar ở
    /// bảng góc màn hình (hằng Avatar* bên dưới).
    ///
    /// NHÂN VẬT CỬA HÀNG (11/11/2026): dựng thêm prefab + avatar cho đủ 6 nhân vật bán ở Cửa hàng (bảng
    /// <see cref="Characters"/>) và ghi Assets/Resources/CharacterModels.asset — lúc vào ván, nhân vật đang
    /// dùng thay capy ghế 0 (Coinpybara.Shop.EquippedCharacter). Bot vẫn theo bảng Riders.
    /// </summary>
    public static class CapyModelBuilder
    {
        private struct RiderModel
        {
            public string fbx;
            public float heightScale;   // 1 = cao đúng RiderHeight; con nào trông to/nhỏ hơn thì nhích số này
        }

        /// <summary>Model của người 0..3. Né Duck (con vịt) và capy_and_duck_2 (có vịt).</summary>
        private static readonly RiderModel[] Riders =
        {
            new RiderModel { fbx = "Assets/Model/Capybara_Fish/Capybara_Fish.fbx",           heightScale = 1f },
            new RiderModel { fbx = "Assets/Model/Bumblebara/Bumblebara.fbx",                 heightScale = 1f },
            new RiderModel { fbx = "Assets/Model/Capybara_Chicken/Capybara_Chicken.fbx",     heightScale = 1f },
            new RiderModel { fbx = "Assets/Model/Capybara_Crocodile/Capybara_Crocodile.fbx", heightScale = 1f },
        };

        /// <summary>Nhân vật Cửa hàng → model. ID khớp Coinpybara.Shop.ShopIds và danh mục ShopCatalog.</summary>
        private static readonly (string id, RiderModel model)[] Characters =
        {
            (ShopIds.CapyCa,     new RiderModel { fbx = "Assets/Model/Capybara_Fish/Capybara_Fish.fbx",           heightScale = 1f }),
            (ShopIds.CapyGa,     new RiderModel { fbx = "Assets/Model/Capybara_Chicken/Capybara_Chicken.fbx",     heightScale = 1f }),
            (ShopIds.CapyCaSau,  new RiderModel { fbx = "Assets/Model/Capybara_Crocodile/Capybara_Crocodile.fbx", heightScale = 1f }),
            (ShopIds.Vit,        new RiderModel { fbx = "Assets/Model/Duck/Duck.fbx",                             heightScale = 1f }),
            (ShopIds.CapyVit,    new RiderModel { fbx = "Assets/Model/capy_and_duck_2/capy_and_duck_2.fbx",       heightScale = 1f }),
            (ShopIds.Bumblebara, new RiderModel { fbx = "Assets/Model/Bumblebara/Bumblebara.fbx",                 heightScale = 1f }),
        };

        private const string LibraryPath = "Assets/Resources/" + CharacterModelLibrary.ResourcePath + ".asset";

        // Mây rộng ~1.76 × 1.5. Bản trước: 3 con cao ~1.5, cá sấu ~0.96 (bị bề ngang chặn).
        private const float RiderHeight = 1.1f;
        // Chặn trên bề ngang — chỉ để con nào quá dài không chìa hẳn ra ngoài mây.
        private const float MaxFootprint = 1.9f;

        /// <summary>Xoay quanh trục đứng để mặt capy nhìn về +Z (hướng đi). Model quay lưng thì đổi thành 180.</summary>
        private const float ModelYaw = 0f;

        // Avatar: chụp mặt từng model ra PNG nền trong suốt, mỗi lần gắn model. Bảng góc màn hình đặt
        // ảnh này đè lên ô màu người chơi (PlayerPalette.GetAvatar). Khung lệch thì chỉnh mấy số dưới.
        private const string AvatarFolder = "Assets/Resources/Avatars";   // Resources: lúc chơi nạp theo id
        private const int   AvatarPixels = 256;
        private const float AvatarAim    = 0.62f;  // tâm khung ở độ cao này, tính theo tỉ lệ chiều cao model
        private const float AvatarFrame  = 0.75f;  // khung cao bằng chừng này chiều cao model — nhỏ thì cận mặt hơn
        private const float AvatarYaw    = 25f;    // 0 = chụp thẳng mặt; 25 = góc 3/4 cho có khối
        private const float AvatarPitch  = 8f;     // máy ảnh hơi cao, chúc xuống
        private const float AvatarFov    = 25f;

        private const string TabletopRoot = "[3D_Tabletop]";
        private const string PrefabFolder = "Assets/Prefabs/CapyModels";
        private const string CapyPrefabPath = "Assets/Prefabs/Player_Capy.prefab";
        private const string ModelChild = "Model";

        [MenuItem("Coinpybara/Công cụ lẻ/Gắn mô hình capy", false, 101)]
        private static void Menu()
        {
            // Texture mô hình: tắt mipmap + nén màu chất lượng cao (vệt hở mép dọc đường nối UV — user báo 30/11/2026).
            ModelTextureFixer.Apply();
            Undo.SetCurrentGroupName("Gắn mô hình capy");
            int group = Undo.GetCurrentGroup();

            var root = GameObject.Find(TabletopRoot);
            if (root == null)
            {
                EditorUtility.DisplayDialog("Gắn mô hình capy",
                    $"Không thấy {TabletopRoot} trong scene — chạy Coinpybara ▸ Dựng sân đấu trước.", "OK");
                return;
            }
            Apply(root);
            Undo.CollapseUndoOperations(group);
        }

        /// <summary>Prefab model capy của ghế <paramref name="seat"/> (cùng con với capy cưỡi mây) — cho màn thắng.</summary>
        internal static GameObject ModelPrefabFor(int seat)
            => (seat >= 0 && seat < Riders.Length) ? GetOrCreateModelPrefab(Riders[seat]) : null;

        /// <summary>Gắn model cho Capy_0..3 dưới <paramref name="root"/>. ArenaBuilder gọi hàm này.</summary>
        internal static void Apply(GameObject root)
        {
            RemovePlaceholderFromPrefab();

            for (int id = 0; id < Riders.Length; id++)
            {
                var prefab = GetOrCreateModelPrefab(Riders[id]);
                if (prefab == null) continue;
                RenderAvatar(prefab, id.ToString());

                var capy = root.transform.Find($"Capy_{id}");
                if (capy == null) continue;
                var rider = capy.Find("Visual/Rider");
                if (rider == null)
                {
                    Debug.LogWarning($"[CapyModel] Capy_{id} chưa có Visual/Rider — chạy lại Coinpybara ▸ Dựng sân đấu.");
                    continue;
                }

                var old = rider.Find(ModelChild);
                if (old != null)
                {
                    if (PrefabUtility.GetCorrespondingObjectFromSource(old.gameObject) == prefab) continue;
                    Undo.DestroyObjectImmediate(old.gameObject);
                }

                var g = (GameObject)PrefabUtility.InstantiatePrefab(prefab, rider);
                g.name = ModelChild;
                g.transform.localPosition = Vector3.zero;
                g.transform.localRotation = Quaternion.identity;
                g.transform.localScale = Vector3.one;
                Undo.RegisterCreatedObjectUndo(g, "Gắn model Capy_" + id);
            }
            Debug.Log($"[CapyModel] Đã gắn model cho 4 capy, cao {RiderHeight}.");
            BuildCharacterLibrary();
        }

        /// <summary>Prefab + avatar cho 6 nhân vật Cửa hàng, ghi vào Resources/CharacterModels.asset.</summary>
        private static void BuildCharacterLibrary()
        {
            var entries = new System.Collections.Generic.List<CharacterModelLibrary.Entry>();
            foreach (var (id, rm) in Characters)
            {
                var prefab = GetOrCreateModelPrefab(rm);
                if (prefab == null)
                {
                    Debug.LogError($"[CapyModel] Nhân vật {id}: không dựng được model từ {rm.fbx}.");
                    continue;
                }
                string avatarName = "char_" + id;
                RenderAvatar(prefab, avatarName);
                entries.Add(new CharacterModelLibrary.Entry
                {
                    characterId = id,
                    model = prefab,
                    avatar = AssetDatabase.LoadAssetAtPath<Sprite>($"{AvatarFolder}/Avatar_{avatarName}.png"),
                });
            }

            Directory.CreateDirectory(Path.GetDirectoryName(LibraryPath));
            var lib = AssetDatabase.LoadAssetAtPath<CharacterModelLibrary>(LibraryPath);
            if (lib == null)
            {
                lib = ScriptableObject.CreateInstance<CharacterModelLibrary>();
                AssetDatabase.CreateAsset(lib, LibraryPath);
            }
            lib.entries = entries.ToArray();
            EditorUtility.SetDirty(lib);
            AssetDatabase.SaveAssets();
            Debug.Log($"[CapyModel] {LibraryPath}: {entries.Count}/{Characters.Length} nhân vật Cửa hàng.");
        }

        /// <summary>Gỡ khối capsule tạm khỏi prefab Player_Capy — model giờ nằm trên từng instance.</summary>
        private static void RemovePlaceholderFromPrefab()
        {
            var contents = PrefabUtility.LoadPrefabContents(CapyPrefabPath);
            try
            {
                var ph = contents.transform.Find("Visual/Rider/CapsulePlaceholder");
                if (ph == null) return;
                Object.DestroyImmediate(ph.gameObject);
                PrefabUtility.SaveAsPrefabAsset(contents, CapyPrefabPath);
                Debug.Log("[CapyModel] Gỡ CapsulePlaceholder khỏi Player_Capy.");
            }
            finally { PrefabUtility.UnloadPrefabContents(contents); }
        }

        /// <summary>
        /// CapyModel_&lt;tên&gt;: Empty làm gốc, FBX là con. Chưa có thì tạo; có rồi thì sửa tại chỗ
        /// (giữ GUID, instance trong scene không bị đứt) và căn lại cỡ theo hằng hiện tại.
        /// </summary>
        private static GameObject GetOrCreateModelPrefab(RiderModel rm)
        {
            string prefabPath = $"{PrefabFolder}/CapyModel_{Path.GetFileNameWithoutExtension(rm.fbx)}.prefab";
            if (AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath) != null)
            {
                var contents = PrefabUtility.LoadPrefabContents(prefabPath);
                try
                {
                    if (contents.transform.childCount > 0 && Fit(contents.transform.GetChild(0), rm, prefabPath))
                        PrefabUtility.SaveAsPrefabAsset(contents, prefabPath);
                }
                finally { PrefabUtility.UnloadPrefabContents(contents); }
                return AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            }

            var fbx = AssetDatabase.LoadAssetAtPath<GameObject>(rm.fbx);
            if (fbx == null)
            {
                Debug.LogWarning($"[CapyModel] Không thấy {rm.fbx} — bỏ qua.");
                return null;
            }
            Directory.CreateDirectory(PrefabFolder);

            var root = new GameObject(Path.GetFileNameWithoutExtension(prefabPath));
            var model = (GameObject)PrefabUtility.InstantiatePrefab(fbx);
            model.transform.SetParent(root.transform, false);
            // Capy không cần collider: click phải xuyên qua xuống thẻ bài và mặt sân.
            foreach (var c in root.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);

            GameObject prefab = null;
            if (Fit(model.transform, rm, prefabPath)) prefab = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            Object.DestroyImmediate(root);
            return prefab;
        }

        /// <summary>
        /// Xoay đứng thẳng (cùng lỗi trục Z như tượng — xem RelicLibraryBuilder.ModelRotation), co cho
        /// cao đúng RiderHeight × heightScale, đáy chạm gốc, tâm ngang ở gốc. Trả false nếu không có mesh.
        /// </summary>
        private static bool Fit(Transform model, RiderModel rm, string label)
        {
            model.localPosition = Vector3.zero;
            // Xoay TRƯỚC khi đo — đo trên mesh đang nằm thì chiều cao ra là chiều dài thân.
            model.localRotation = Quaternion.Euler(0f, ModelYaw, 0f) * Quaternion.Euler(RelicLibraryBuilder.ModelRotation);
            model.localScale = Vector3.one;

            Bounds b = MeshBounds(model.gameObject);
            if (b.size.y <= 0f)
            {
                Debug.LogWarning($"[CapyModel] {label} không có mesh nào — bỏ qua.");
                return false;
            }

            float fit = Mathf.Min(RiderHeight * rm.heightScale / b.size.y,
                                  MaxFootprint / Mathf.Max(b.size.x, b.size.z));
            model.localScale = Vector3.one * fit;
            b = MeshBounds(model.gameObject);
            model.localPosition = new Vector3(-b.center.x, -b.min.y, -b.center.z);

            Debug.Log($"[CapyModel] {label}: co ×{fit:0.####} → {b.size.x:0.00} × {b.size.y:0.00} × {b.size.z:0.00}.");
            return true;
        }

        // ============================================================
        //  AVATAR
        // ============================================================

        /// <summary>
        /// Chụp mặt model (đã căn trong prefab: chân ở gốc, mặt nhìn +Z) ra Avatar_&lt;id&gt;.png.
        /// Chụp hai lần trên nền đen và nền trắng rồi suy ra độ trong suốt từ chênh lệch — không
        /// phụ thuộc pipeline có giữ kênh alpha hay không, viền khử răng cưa vẫn mịn.
        /// </summary>
        private static void RenderAvatar(GameObject modelPrefab, string id)
        {
            var pru = new PreviewRenderUtility();
            Texture2D onBlack = null, onWhite = null;
            try
            {
                var go = (GameObject)Object.Instantiate(modelPrefab);
                pru.AddSingleGO(go);
                Bounds b = MeshBounds(go);

                var cam = pru.camera;
                cam.fieldOfView = AvatarFov;
                cam.nearClipPlane = 0.01f;
                cam.farClipPlane = 50f;
                cam.clearFlags = CameraClearFlags.SolidColor;

                var target = new Vector3(b.center.x, b.min.y + b.size.y * AvatarAim, b.center.z);
                float half = b.size.y * AvatarFrame * 0.5f;
                float dist = half / Mathf.Tan(AvatarFov * 0.5f * Mathf.Deg2Rad);
                // Yaw 180: máy ảnh đứng phía +Z (trước mặt capy), nhìn ngược về −Z.
                var rot = Quaternion.Euler(AvatarPitch, 180f + AvatarYaw, 0f);
                cam.transform.SetPositionAndRotation(target - rot * Vector3.forward * dist, rot);

                // Đèn chính chiếu từ phía máy ảnh lệch lên trên, đèn phụ bên kia cho mặt khỏi tối.
                pru.lights[0].intensity = 1.2f;
                pru.lights[0].transform.rotation = Quaternion.Euler(35f, 180f + AvatarYaw - 35f, 0f);
                pru.lights[1].intensity = 0.5f;
                pru.lights[1].transform.rotation = Quaternion.Euler(10f, 180f + AvatarYaw + 60f, 0f);
                pru.ambientColor = new Color(0.4f, 0.4f, 0.42f);

                onBlack = Shot(pru, Color.black);
                onWhite = Shot(pru, Color.white);
                var k = onBlack.GetPixels();
                var w = onWhite.GetPixels();
                var px = new Color[k.Length];
                for (int i = 0; i < k.Length; i++)
                {
                    float a = 1f - ((w[i].r - k[i].r) + (w[i].g - k[i].g) + (w[i].b - k[i].b)) / 3f;
                    a = Mathf.Clamp01(a);
                    px[i] = a > 0.004f
                        ? new Color(Mathf.Clamp01(k[i].r / a), Mathf.Clamp01(k[i].g / a), Mathf.Clamp01(k[i].b / a), a)
                        : Color.clear;
                }

                var outTex = new Texture2D(onBlack.width, onBlack.height, TextureFormat.RGBA32, false);
                outTex.SetPixels(px);
                outTex.Apply();
                Directory.CreateDirectory(AvatarFolder);
                string path = $"{AvatarFolder}/Avatar_{id}.png";
                File.WriteAllBytes(path, outTex.EncodeToPNG());
                Object.DestroyImmediate(outTex);

                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
                var ti = (TextureImporter)AssetImporter.GetAtPath(path);
                if (ti.textureType != TextureImporterType.Sprite || ti.mipmapEnabled || !ti.alphaIsTransparency)
                {
                    ti.textureType = TextureImporterType.Sprite;
                    ti.spriteImportMode = SpriteImportMode.Single;
                    ti.alphaIsTransparency = true;   // không thì viền ảnh ăn màu nền đen
                    ti.mipmapEnabled = false;
                    ti.maxTextureSize = AvatarPixels;
                    ti.SaveAndReimport();
                }
            }
            finally
            {
                if (onBlack != null) Object.DestroyImmediate(onBlack);
                if (onWhite != null) Object.DestroyImmediate(onWhite);
                pru.Cleanup();   // đóng preview scene, xoá luôn bản model vừa tạo
            }
        }

        private static Texture2D Shot(PreviewRenderUtility pru, Color background)
        {
            // BeginStaticPreview nhân kích thước với pixelsPerPoint của màn hình — chia lại cho đúng AvatarPixels.
            float s = AvatarPixels / EditorGUIUtility.pixelsPerPoint;
            pru.BeginStaticPreview(new Rect(0, 0, s, s));
            pru.camera.backgroundColor = background;
            pru.Render(true, false);   // true: vẽ bằng URP; false: không để nó tự đặt lại FOV
            return pru.EndStaticPreview();
        }

        /// <summary>Khung bao world tính thẳng từ mesh × ma trận — Renderer.bounds của object vừa tạo có lúc còn cũ.</summary>
        private static Bounds MeshBounds(GameObject g)
        {
            bool any = false;
            var b = new Bounds();
            foreach (var mf in g.GetComponentsInChildren<MeshFilter>())
                Encapsulate(mf.sharedMesh, mf.transform.localToWorldMatrix, ref b, ref any);
            foreach (var smr in g.GetComponentsInChildren<SkinnedMeshRenderer>())
                Encapsulate(smr.sharedMesh, smr.transform.localToWorldMatrix, ref b, ref any);
            return b;
        }

        private static void Encapsulate(Mesh mesh, Matrix4x4 mx, ref Bounds b, ref bool any)
        {
            if (mesh == null) return;
            Bounds lb = mesh.bounds;
            for (int c = 0; c < 8; c++)
            {
                var corner = lb.center + Vector3.Scale(lb.extents,
                    new Vector3((c & 1) == 0 ? -1 : 1, (c & 2) == 0 ? -1 : 1, (c & 4) == 0 ? -1 : 1));
                var p = mx.MultiplyPoint3x4(corner);
                if (!any) { b = new Bounds(p, Vector3.zero); any = true; }
                else b.Encapsulate(p);
            }
        }
    }
}
