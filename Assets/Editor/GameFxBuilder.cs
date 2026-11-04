using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Coinpybara.Core;
using Coinpybara.Effects;
using Coinpybara.Player;
using Coinpybara.UI;

namespace Coinpybara.EditorTools
{
    /// <summary>
    /// Menu Coinpybara ▸ Dựng hiệu ứng ván đấu — chỉ lo phần hoạt ảnh nhóm A:
    ///   • [GameFX] ở gốc scene: ArenaFx (prefab khói/bụi/loé), CoinFlowView (xu bay giữa các bảng),
    ///     CoinFlip3DView (đồng xu 3D), JailCageView (lồng sắt).
    ///   • FlipCoin dưới Main Camera — đồng xu 3D, cạnh DiceCube.
    ///
    /// Không đụng vào Canvas hay sân đấu, nên chạy lại "Dựng sân đấu" / "Dựng Canvas UI" không làm mất
    /// gì ở đây, và ngược lại. Chạy lại nhiều lần được: có rồi thì cập nhật tại chỗ.
    /// </summary>
    public static class GameFxBuilder
    {
        private const string BuilderVersion = "v2 — đồng xu dán ảnh capy / quả quýt";

        private const string RootName  = "[GameFX]";
        private const string CoinName  = "FlipCoin";
        private const string MatFolder = "Assets/Materials/Arena";
        private const string CoinIcon  = "Assets/Resources/UI/Icon_Coin.png";

        private const string CfxrDir = "Assets/Plugins/JMO Assets/Cartoon FX Remaster/CFXR Prefabs/";
        private const string FxRelicBreak  = CfxrDir + "Misc/CFXR Magic Poof.prefab";
        private const string FxRelicArrive = CfxrDir + "Light/CFXR3 Hit Light B (Air).prefab";
        private const string FxJailSlam    = CfxrDir + "Impacts/CFXR2 Ground Hit.prefab";
        private const string FxJailRelease = CfxrDir + "Light/CFXR3 Hit Light B (Air).prefab";

        // Đồng xu: cùng khoảng cách trước ống kính với cục xúc xắc (ArenaBuilder.BuildDice).
        private const float CoinDist      = 4f;
        private const float CoinDiameter  = 1.0f;   // khung hình ở khoảng cách 4, FOV 30 chỉ cao ~2.1
        private const float CoinThickness = 0.12f;

        [MenuItem("Coinpybara/Dựng hiệu ứng ván đấu", false, 12)]
        private static void Build()
        {
            if (Object.FindObjectOfType<TurnManager>() == null)
            {
                EditorUtility.DisplayDialog("Dựng hiệu ứng ván đấu",
                    "Scene đang mở không có TurnManager — mở scene Gameplay rồi chạy lại.", "OK");
                return;
            }
            var cam = Camera.main;
            if (cam == null)
            {
                EditorUtility.DisplayDialog("Dựng hiệu ứng ván đấu",
                    "Không thấy Main Camera (tag MainCamera). Chạy \"Coinpybara ▸ Dựng sân đấu\" trước.", "OK");
                return;
            }

            if (!EditorUtility.DisplayDialog("Dựng hiệu ứng ván đấu",
                "Sẽ tạo/cập nhật:\n" +
                "• [GameFX] ở gốc scene — xu bay, đồng xu 3D, lồng tù, hiệu ứng khói/loé\n" +
                "• FlipCoin dưới Main Camera — đồng xu 3D dán ảnh capy / quả quýt\n" +
                "• 4 material trong Assets/Materials/Arena (lồng tù, viền + 2 mặt đồng xu)\n\n" +
                "Không đụng Canvas hay sân đấu. Ctrl+Z một lần là hoàn tác.",
                "Dựng", "Huỷ")) return;

            Undo.SetCurrentGroupName("Dựng hiệu ứng ván đấu");
            int group = Undo.GetCurrentGroup();

            var bars = Mat("Arena_JailBars", new Color(0.22f, 0.22f, 0.25f), 0.80f, 0.45f);

            var coin = BuildCoin(cam);

            var root = GameObject.Find(RootName);
            if (root == null)
            {
                root = new GameObject(RootName);
                Undo.RegisterCreatedObjectUndo(root, "Tạo " + RootName);
            }

            WireArenaFx(root);
            WireCoinFlow(root);
            WireCoinFlip(root, coin);
            WireJail(root, bars);

            Undo.CollapseUndoOperations(group);
            var scene = EditorSceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);

            Selection.activeGameObject = root;
            EditorGUIUtility.PingObject(root);
            Debug.Log($"<color=#6FC2B0>[GameFxBuilder {BuilderVersion}] Dựng xong và ĐÃ LƯU scene.</color> " +
                      "Không thấy dòng này = menu chưa chạy hoặc Unity chưa biên dịch lại.");
        }

        // ============================================================
        //  [GameFX]
        // ============================================================

        private static T Comp<T>(GameObject g) where T : Component
        {
            var c = g.GetComponent<T>();
            return (c != null) ? c : Undo.AddComponent<T>(g);
        }

        private static void WireArenaFx(GameObject root)
        {
            var fx = Comp<ArenaFx>(root);
            Undo.RecordObject(fx, "Gán hiệu ứng");
            fx.relicBreak  = Prefab(FxRelicBreak);
            fx.relicArrive = Prefab(FxRelicArrive);
            fx.throwAppear = Prefab(FxRelicBreak);   // cùng làn khói nhỏ, cho xúc xắc / đồng xu hiện ra trên bàn
            fx.jailSlam    = Prefab(FxJailSlam);
            fx.jailRelease = Prefab(FxJailRelease);
            EditorUtility.SetDirty(fx);
        }

        private static GameObject Prefab(string path)
        {
            var p = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (p == null)
                Debug.LogWarning($"[GameFxBuilder] Không thấy {path} — ô này để trống, hoạt ảnh vẫn chạy nhưng thiếu hạt.");
            return p;
        }

        private static void WireCoinFlow(GameObject root)
        {
            var view = Comp<CoinFlowView>(root);
            var so = new SerializedObject(view);
            so.FindProperty("coinSprite").objectReferenceValue = CoinSprite();
            so.ApplyModifiedProperties();
        }

        /// <summary>Ảnh đồng xu phải import dạng Sprite thì Image mới dùng được.</summary>
        private static Sprite CoinSprite()
        {
            var ti = AssetImporter.GetAtPath(CoinIcon) as TextureImporter;
            if (ti == null)
            {
                Debug.LogWarning($"[GameFxBuilder] Không thấy {CoinIcon} — xu bay sẽ không hiện.");
                return null;
            }
            if (ti.textureType != TextureImporterType.Sprite || ti.mipmapEnabled)
            {
                ti.textureType = TextureImporterType.Sprite;
                ti.spriteImportMode = SpriteImportMode.Single;
                ti.alphaIsTransparency = true;
                ti.mipmapEnabled = false;
                ti.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(CoinIcon);
        }

        private static void WireCoinFlip(GameObject root, GameObject coin)
        {
            var view = Comp<CoinFlip3DView>(root);
            var so = new SerializedObject(view);
            so.FindProperty("coin").objectReferenceValue = coin;
            so.ApplyModifiedProperties();
        }

        private static void WireJail(GameObject root, Material bars)
        {
            var view = Comp<JailCageView>(root);
            var so = new SerializedObject(view);
            so.FindProperty("barMaterial").objectReferenceValue = bars;
            so.ApplyModifiedProperties();
        }

        // ============================================================
        //  DONG XU 3D
        // ============================================================

        /// <summary>
        /// Đồng xu là con của camera như cục xúc xắc. Gốc FlipCoin xoay (0,0,0) thì mặt SẤP (quả quýt) nhìn về
        /// camera (−Z cục bộ), NGỬA (capy) ở +Z. Ảnh và material lấy từ ThrowPieceSkin.
        /// </summary>
        private static GameObject BuildCoin(Camera cam)
        {
            var t = cam.transform.Find(CoinName);
            GameObject coin;
            if (t != null) coin = t.gameObject;
            else
            {
                coin = new GameObject(CoinName);
                Undo.RegisterCreatedObjectUndo(coin, "Tạo " + CoinName);
                coin.transform.SetParent(cam.transform, false);
            }

            Undo.RecordObject(coin.transform, "Đặt đồng xu");
            coin.transform.localPosition = new Vector3(0f, 0f, CoinDist);
            coin.transform.localRotation = Quaternion.identity;
            coin.transform.localScale = Vector3.one;

            // Xoá phần cũ rồi nặn lại — chạy lại không sinh mặt chồng mặt.
            for (int i = coin.transform.childCount - 1; i >= 0; i--)
                Undo.DestroyObjectImmediate(coin.transform.GetChild(i).gameObject);

            float half = CoinThickness * 0.5f;

            // Khối trụ có sẵn: trục Y, cao 2, đường kính 1 → xoay X 90 để mặt tròn nhìn theo trục Z.
            Disc(coin, "Body", 0f, CoinDiameter, half, ThrowPieceSkin.CoinEdge());

            // Mỗi mặt một Quad ảnh, sát ngoài mặt tròn của trụ. Quad có sẵn nhìn về −Z: SẤP = quả quýt.
            Face(coin, "Face_Sap",  -(half + 0.002f), Quaternion.identity, ThrowPieceSkin.CoinFace(false));
            // Mặt sau xoay X 180: khi cả đồng xu lật X 180 thì ảnh này quay về camera và đứng thẳng. NGỬA = capy.
            Face(coin, "Face_Ngua",   half + 0.002f,  Quaternion.Euler(180f, 0f, 0f), ThrowPieceSkin.CoinFace(true));

            coin.SetActive(false);
            return coin;
        }

        private static void Disc(GameObject parent, string name, float z, float diameter, float halfThick, Material m)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Undo.RegisterCreatedObjectUndo(g, "Tạo " + name);
            g.name = name;
            g.transform.SetParent(parent.transform, false);
            g.transform.localPosition = new Vector3(0f, 0f, z);
            g.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            g.transform.localScale = new Vector3(diameter, halfThick, diameter);
            Object.DestroyImmediate(g.GetComponent<Collider>());
            var r = g.GetComponent<Renderer>();
            r.sharedMaterial = m;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        private static void Face(GameObject parent, string name, float z, Quaternion rot, Material m)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Undo.RegisterCreatedObjectUndo(g, "Tạo " + name);
            g.name = name;
            g.transform.SetParent(parent.transform, false);
            g.transform.localPosition = new Vector3(0f, 0f, z);
            g.transform.localRotation = rot;
            // Phóng Quad cho hình tròn trên ảnh khít đúng đường kính thân.
            g.transform.localScale = Vector3.one * (CoinDiameter / ThrowPieceSkin.CoinImageFill);
            Object.DestroyImmediate(g.GetComponent<Collider>());
            var r = g.GetComponent<Renderer>();
            r.sharedMaterial = m;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        // ============================================================
        //  MATERIAL
        // ============================================================

        private static Material Mat(string name, Color c, float metallic, float smoothness)
        {
            Directory.CreateDirectory(MatFolder);
            string path = $"{MatFolder}/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                var sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                mat = new Material(sh) { name = name };
                AssetDatabase.CreateAsset(mat, path);
            }
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", c);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", c);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", smoothness);
            EditorUtility.SetDirty(mat);
            return mat;
        }
    }
}
