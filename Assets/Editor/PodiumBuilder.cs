using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Coinpybara.UI;

namespace Coinpybara.EditorTools
{
    /// <summary>
    /// Menu Coinpybara ▸ Dựng màn thắng — cảnh bục xếp hạng 3D của Gameplay_Victory: 4 bục đá (cùng vân với
    /// sân khung đá), mô hình capy của 4 ghế (cùng con với capy cưỡi mây), một camera riêng. Cảnh đặt xa sân
    /// đấu (PodiumOrigin) nên camera chính không thấy; lúc thắng VictoryPodiumView bật camera bục, vẽ vào
    /// RenderTexture rồi hiện trên lớp phủ tối, đặt capy lên bục theo hạng.
    ///
    /// Thứ tự bục từ trái sang: hạng 2, 1, 3, 4 (như Figma). Chiều cao theo tỉ lệ bục trong ảnh minh hoạ.
    /// Chạy lại được: [Podium] cũ bị xoá rồi dựng mới. Canvas đã có thì nối luôn; dựng Canvas sau cũng tự nối.
    /// </summary>
    internal static class PodiumBuilder
    {
        private const string RootName = "[Podium]";
        private static readonly Vector3 PodiumOrigin = new Vector3(500f, 0f, 0f);

        // Theo hạng 1..4: chỗ đặt (x) và chiều cao bục. Figma: bục cao 440 / 340 / 305 / 200 px.
        private static readonly float[] BoxX = { -1.0f, -3.0f, 1.0f, 3.0f };
        private static readonly float[] BoxH = { 2.4f, 1.85f, 1.65f, 1.1f };
        private const float BoxW = 1.9f;          // thân bục; mặt trên nhô ra một chút
        private const float TopW = 2.0f, TopH = 0.14f;
        private const float CapyScale = 1.5f;     // model capy cao 1,1 → 1,65, vừa ngang bục như ảnh minh hoạ

        // L7 (user chốt 06/12/2026): capy hạng 1 bị cắt đầu. Đỉnh capy trên bục 1 = 2,42 + (0,739 − 0,12 + 1,1) × 1,5 ≈ 5,0.
        // Tính theo hình học (FOV dọc 30°, không đổi theo tỉ lệ màn hình nên 20:9 và 16:9 như nhau): lùi máy −11 → −13,
        // nâng điểm nhìn 1,6 → 2,05 thì đỉnh capy cách mép trên ≈ 42/720 px (5,8%), chân bục 1 ở ≈ 592 px — vẫn trên dòng
        // "Bấm để trở về màn hình chính" (~628 px).
        private static readonly Vector3 CamOffset = new Vector3(0f, 3.2f, -13f);
        private static readonly Vector3 CamLook = new Vector3(0f, 2.05f, 0f);
        private const float CamFov = 30f;

        [MenuItem("Coinpybara/Dựng màn thắng", false, 14)]
        private static void Build()
        {
            Undo.SetCurrentGroupName("Dựng màn thắng");
            int group = Undo.GetCurrentGroup();

            var old = GameObject.Find(RootName);
            if (old != null) Undo.DestroyObjectImmediate(old);

            var daCot = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Arena/Arena_DaCot.mat");
            var daLat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Arena/Arena_DaLat.mat");
            var shadow = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Arena/Arena_BongGia.mat");
            if (daCot == null || daLat == null || shadow == null)
            {
                EditorUtility.DisplayDialog("Dựng màn thắng",
                    "Chưa có vật liệu sân đá (Arena_DaCot / Arena_DaLat / Arena_BongGia) — chạy Coinpybara ▸ Dựng sân đấu trước.", "OK");
                return;
            }

            var root = new GameObject(RootName);
            Undo.RegisterCreatedObjectUndo(root, "Tạo " + RootName);
            root.transform.position = PodiumOrigin;

            var floorShadow = GameObject.CreatePrimitive(PrimitiveType.Quad);
            floorShadow.name = "BongSan";
            floorShadow.transform.SetParent(root.transform, false);
            floorShadow.transform.localPosition = new Vector3(0f, 0.01f, 0.2f);
            floorShadow.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            floorShadow.transform.localScale = new Vector3(9.5f, 2.8f, 1f);
            Object.DestroyImmediate(floorShadow.GetComponent<Collider>());
            floorShadow.GetComponent<Renderer>().sharedMaterial = shadow;

            for (int r = 0; r < 4; r++)
            {
                var box = new GameObject($"Buc_Hang{r + 1}");
                box.transform.SetParent(root.transform, false);
                box.transform.localPosition = new Vector3(BoxX[r], 0f, 0f);

                Cube(box.transform, "Than", new Vector3(0f, BoxH[r] * 0.5f, 0f), new Vector3(BoxW, BoxH[r], BoxW), daCot);
                Cube(box.transform, "MatTren", new Vector3(0f, BoxH[r] - TopH * 0.5f + 0.02f, 0f), new Vector3(TopW, TopH, TopW), daLat);

                Point(box.transform, "ChoDung", new Vector3(0f, BoxH[r] + 0.02f, 0f));
                // Bục thấp nhất (1,1): số nằm giữa khoảng trống phía trên viên tên (≈ 0,49) — không thì "4" bị viên tên che (L7).
                Point(box.transform, "SoHang", new Vector3(0f, Mathf.Max(BoxH[r] * 0.55f, 0.8f), -BoxW * 0.5f - 0.01f));
                Point(box.transform, "BienTen", new Vector3(0f, 0.32f, -BoxW * 0.5f - 0.02f));
            }

            for (int seat = 0; seat < 4; seat++)
            {
                var prefab = CapyModelBuilder.ModelPrefabFor(seat);
                var holder = new GameObject($"Capy_Ghe{seat}");
                holder.transform.SetParent(root.transform, false);
                holder.transform.localScale = Vector3.one * CapyScale;
                if (prefab == null)
                {
                    Debug.LogError($"[PodiumBuilder] Không có model capy cho ghế {seat} — kiểm tra Assets/Model (CapyModelBuilder).");
                    continue;
                }
                // Capy CƯỠI MÂY như trên sân / màn hình chính (user chốt 28/11/2026): Cloud + Rider/Model, cùng tỉ lệ với
                // MainMenuBuilder.BuildCapyRig. VictoryPodiumView.ReplaceSeatModel thay model dưới Rider, giữ mây.
                var cloudPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(CloudBuilder.CloudPrefabPath);
                if (cloudPrefab != null)
                {
                    var cloud = (GameObject)PrefabUtility.InstantiatePrefab(cloudPrefab, holder.transform);
                    cloud.name = "Cloud";
                    cloud.transform.localPosition = Vector3.zero;
                    foreach (var c in cloud.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
                }
                else Debug.LogError($"[PodiumBuilder] Không thấy {CloudBuilder.CloudPrefabPath} — chạy Coinpybara ▸ Dựng sân đấu một lần để tạo mây.");
                var cloudMesh = AssetDatabase.LoadAssetAtPath<Mesh>(CloudBuilder.MeshPath);
                float cloudTop = cloudMesh != null ? cloudMesh.bounds.max.y : 0.6f;
                var rider = new GameObject("Rider").transform;
                rider.SetParent(holder.transform, false);
                rider.localPosition = cloudPrefab != null ? new Vector3(0f, cloudTop - CloudBuilder.RiderSink, 0f) : Vector3.zero;

                var m = (GameObject)PrefabUtility.InstantiatePrefab(prefab, rider);
                m.transform.localPosition = Vector3.zero;
                // Model nhìn về +Z; camera bục đứng phía −Z nên quay lại cho capy nhìn vào màn hình.
                m.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
                foreach (var c in m.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
                holder.SetActive(false);
            }

            var camGo = new GameObject("PodiumCamera", typeof(Camera));
            camGo.transform.SetParent(root.transform, false);
            camGo.transform.localPosition = CamOffset;
            camGo.transform.LookAt(root.transform.TransformPoint(CamLook));
            var cam = camGo.GetComponent<Camera>();
            cam.fieldOfView = CamFov;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0f, 0f, 0f, 0f);   // trong suốt: lớp phủ tối của UI làm nền
            cam.nearClipPlane = 0.3f;
            cam.farClipPlane = 60f;
            cam.depth = -10f;
            cam.enabled = false;

            var view = Object.FindObjectOfType<VictoryPodiumView>(true);
            if (view != null) Wire(view);
            else Debug.LogWarning("[PodiumBuilder] Chưa có [Canvas_TabletopUI] — chạy Coinpybara ▸ Dựng Canvas UI, màn thắng sẽ tự nối.");

            Undo.CollapseUndoOperations(group);
            var scene = EditorSceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("<color=#6FC2B0>[PodiumBuilder] Dựng màn thắng xong và ĐÃ LƯU scene.</color>");
        }

        /// <summary>Nối cảnh bục có sẵn vào VictoryPodiumView. Trả false nếu chưa dựng [Podium].</summary>
        internal static bool Wire(VictoryPodiumView view)
        {
            var root = GameObject.Find(RootName);
            if (view == null || root == null) return false;

            var so = new SerializedObject(view);
            so.FindProperty("podiumCamera").objectReferenceValue = root.transform.Find("PodiumCamera")?.GetComponent<Camera>();
            for (int r = 0; r < 4; r++)
            {
                var box = root.transform.Find($"Buc_Hang{r + 1}");
                Set(so, "boxes", r, box != null ? box.gameObject : null);
                Set(so, "standPoints", r, box != null ? box.Find("ChoDung") : null);
                Set(so, "rankPoints", r, box != null ? box.Find("SoHang") : null);
                Set(so, "platePoints", r, box != null ? box.Find("BienTen") : null);
            }
            for (int s = 0; s < 4; s++)
            {
                var c = root.transform.Find($"Capy_Ghe{s}");
                Set(so, "capyBySeat", s, c != null ? c.gameObject : null);
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(view);
            return true;
        }

        private static void Set(SerializedObject so, string list, int i, Object value)
        {
            var p = so.FindProperty(list);
            if (p.arraySize <= i) p.arraySize = i + 1;
            p.GetArrayElementAtIndex(i).objectReferenceValue = value;
        }

        private static void Cube(Transform parent, string name, Vector3 pos, Vector3 scale, Material mat)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
            g.name = name;
            g.transform.SetParent(parent, false);
            g.transform.localPosition = pos;
            g.transform.localScale = scale;
            Object.DestroyImmediate(g.GetComponent<Collider>());
            var r = g.GetComponent<Renderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        private static void Point(Transform parent, string name, Vector3 pos)
        {
            var g = new GameObject(name);
            g.transform.SetParent(parent, false);
            g.transform.localPosition = pos;
        }
    }
}
