using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Coinpybara.Player;

namespace Coinpybara.EditorTools
{
    /// <summary>
    /// Menu Coinpybara ▸ Công cụ lẻ ▸ Cập nhật thư viện tượng.
    ///
    /// Thêm mô hình mới: bỏ thư mục chứa FBX vào Assets/Model rồi chạy menu. Với mỗi FBX chưa có
    /// prefab, script tạo Assets/Prefabs/RelicModels/RelicModel_&lt;tên&gt;.prefab đã căn sẵn (đứng thẳng,
    /// cao StatueHeight, tâm ở gốc), rồi điền lại RelicModelLibrary theo đúng các prefab trong thư mục đó.
    ///
    /// Prefab đã có thì GIỮ NGUYÊN — con nào lệch thì mở prefab của riêng nó ra chỉnh, chạy lại menu
    /// không bị ghi đè. Muốn bỏ một mô hình khỏi game: xoá prefab của nó (và FBX) rồi chạy lại menu.
    /// </summary>
    public static class RelicLibraryBuilder
    {
        internal const float StatueHeight    = 0.7f;   // cao tượng — bằng capsule cũ
        internal const float StatueFootprint = 0.8f;   // bề ngang tối đa, ô khay rộng 0.9 × 0.84

        /// <summary>
        /// Góc xoay của model FBX bên trong prefab mô hình. Các file hiện có (xuất bằng "mblend")
        /// khai Y-up nhưng các đỉnh mesh thật ra nằm theo trục Z, nên để nguyên thì tượng cắm đầu
        /// xuống đất — và Bake Axis Conversion không cứu được, vì Unity tin header.
        ///
        /// Là −90, KHÔNG phải +90: bản +90 dựng được model thẳng nhưng lộn đầu.
        /// Model nào từ nguồn khác mà vẫn lộn: mở prefab của nó, xoay object con cho thẳng.
        /// </summary>
        internal static readonly Vector3 ModelRotation = new Vector3(-90f, 0f, 0f);

        private const string ModelFolder       = "Assets/Model";
        private const string ModelPrefabFolder = "Assets/Prefabs/RelicModels";
        internal const string LibraryPath      = "Assets/Prefabs/RelicModelLibrary.asset";

        [MenuItem("Coinpybara/Công cụ lẻ/Cập nhật thư viện tượng", false, 100)]
        private static void Menu()
        {
            var lib = UpdateLibrary(out int added, out List<string> broken);

            string msg = $"Thư viện có {lib.models.Count} mô hình" +
                         (added > 0 ? $", vừa thêm {added}." : ", không có mô hình mới.");
            if (broken.Count > 0)
                msg += $"\n\nBỏ qua {broken.Count} prefab hỏng (FBX đã bị xoá?):\n" + string.Join("\n", broken);

            EditorUtility.DisplayDialog("Thư viện tượng bảo vật", msg, "OK");
            Selection.activeObject = lib;
            EditorGUIUtility.PingObject(lib);
        }

        /// <summary>Tạo prefab cho FBX mới rồi điền lại thư viện. ArenaBuilder cũng gọi hàm này.</summary>
        internal static RelicModelLibrary UpdateLibrary(out int added, out List<string> broken)
        {
            Directory.CreateDirectory(ModelPrefabFolder);
            added = 0;
            broken = new List<string>();

            foreach (var guid in AssetDatabase.FindAssets("t:Model", new[] { ModelFolder }))
            {
                string fbxPath = AssetDatabase.GUIDToAssetPath(guid);
                string prefabPath = $"{ModelPrefabFolder}/RelicModel_{Path.GetFileNameWithoutExtension(fbxPath)}.prefab";
                if (AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath) != null) continue;
                if (CreateModelPrefab(fbxPath, prefabPath)) added++;
            }

            // Danh sách = đúng những prefab đang nằm trong thư mục, xếp theo tên cho dễ nhìn.
            var models = new List<GameObject>();
            foreach (var path in AssetDatabase.FindAssets("t:Prefab", new[] { ModelPrefabFolder })
                                              .Select(AssetDatabase.GUIDToAssetPath).OrderBy(p => p))
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (prefab != null && prefab.GetComponentInChildren<Renderer>(true) != null) models.Add(prefab);
                else broken.Add(Path.GetFileName(path));
            }

            var lib = AssetDatabase.LoadAssetAtPath<RelicModelLibrary>(LibraryPath);
            if (lib == null)
            {
                lib = ScriptableObject.CreateInstance<RelicModelLibrary>();
                AssetDatabase.CreateAsset(lib, LibraryPath);
            }
            lib.models = models;
            EditorUtility.SetDirty(lib);
            AssetDatabase.SaveAssets();

            Debug.Log($"[RelicLibrary] {models.Count} mô hình trong thư viện, vừa thêm {added}." +
                      (broken.Count > 0 ? $" Bỏ qua prefab hỏng: {string.Join(", ", broken)}." : ""));
            return lib;
        }

        /// <summary>
        /// RelicModel_&lt;tên&gt;: một Empty làm gốc, model FBX là con đã xoay đứng thẳng, co cho vừa
        /// ô và dời để TÂM model trùng gốc — sinh ra dưới Hover là quay tại chỗ, không lắc vòng.
        /// </summary>
        private static bool CreateModelPrefab(string fbxPath, string prefabPath)
        {
            var fbx = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
            if (fbx == null) return false;

            var root = new GameObject(Path.GetFileNameWithoutExtension(prefabPath));
            var model = (GameObject)PrefabUtility.InstantiatePrefab(fbx);
            model.transform.SetParent(root.transform, false);
            model.transform.localPosition = Vector3.zero;
            // Xoay TRƯỚC khi đo — đo trên mesh đang nằm thì chiều cao ra là chiều dài thân.
            model.transform.localRotation = Quaternion.Euler(ModelRotation);
            model.transform.localScale = Vector3.one;

            Bounds b = RenderBounds(model);
            if (b.size.y <= 0f)
            {
                Debug.LogWarning($"[RelicLibrary] {fbxPath} không có mesh nào — bỏ qua.");
                Object.DestroyImmediate(root);
                return false;
            }

            // Co cho vừa cả chiều cao lẫn bề ngang ô, rồi đo lại để đưa tâm về gốc.
            float fit = Mathf.Min(StatueHeight / b.size.y,
                                  StatueFootprint / Mathf.Max(b.size.x, b.size.z));
            model.transform.localScale = Vector3.one * fit;
            b = RenderBounds(model);
            model.transform.localPosition = -b.center;

            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            Object.DestroyImmediate(root);
            Debug.Log($"[RelicLibrary] Tạo {prefabPath}: co ×{fit:0.####} → " +
                      $"{b.size.x:0.00} × {b.size.y:0.00} × {b.size.z:0.00}.");
            return true;
        }

        /// <summary>
        /// Khung bao world của mọi mesh trong <paramref name="g"/>. Tính thẳng từ mesh × ma trận
        /// transform thay vì Renderer.bounds — object vừa tạo trong Editor thì Renderer.bounds
        /// có lúc còn giữ transform cũ, đo ra sai scale.
        /// </summary>
        private static Bounds RenderBounds(GameObject g)
        {
            bool any = false;
            var b = new Bounds();
            foreach (var mf in g.GetComponentsInChildren<MeshFilter>())
            {
                if (mf.sharedMesh == null) continue;
                Bounds lb = mf.sharedMesh.bounds;
                Matrix4x4 mx = mf.transform.localToWorldMatrix;
                for (int c = 0; c < 8; c++)
                {
                    var corner = lb.center + Vector3.Scale(lb.extents,
                        new Vector3((c & 1) == 0 ? -1 : 1, (c & 2) == 0 ? -1 : 1, (c & 4) == 0 ? -1 : 1));
                    Vector3 w = mx.MultiplyPoint3x4(corner);
                    if (!any) { b = new Bounds(w, Vector3.zero); any = true; }
                    else b.Encapsulate(w);
                }
            }
            foreach (var sr in g.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                if (!any) { b = sr.bounds; any = true; }
                else b.Encapsulate(sr.bounds);
            }
            return any ? b : new Bounds(Vector3.zero, Vector3.zero);
        }
    }
}
