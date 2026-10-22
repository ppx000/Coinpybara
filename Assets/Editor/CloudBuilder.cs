using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Coinpybara.Player;

namespace Coinpybara.EditorTools
{
    /// <summary>
    /// Đám mây trắng cho capybara cưỡi + hạt lấp lánh bay quanh — dựng hoàn toàn bằng code,
    /// không cần Blender, Meshy hay asset ngoài.
    ///
    /// Mây kiểu đồ chơi đất sét: 11 khối cầu chồng lên nhau, gộp thành MỘT mesh (một draw call,
    /// nhẹ cho mobile), pivot ở giữa đáy. Lấp lánh: sao 4 cánh kiểu hoạt hình vẽ bằng code + Particle
    /// System (hạt nhấp nháy, trôi lơ lửng, bay nhiều hơn khi mây đang di chuyển — để lại vệt).
    ///
    /// Không có menu riêng — Coinpybara ▸ Dựng sân đấu gọi AttachToCapy, hàm này làm hai việc:
    /// ▸ Tạo mesh, material, texture, prefab Cloud trong Assets/Model/Cloud và Assets/Prefabs.
    ///   Mesh dựng lại mỗi lần (đổi CloudSeed để ra hình khác); material, texture và particle
    ///   đã có thì GIỮ NGUYÊN — chỉnh tay thoải mái.
    /// ▸ Sửa prefab Player_Capy thành:
    ///     Player_Capy (CapyMover, CapyCloudRider…)  ← CapyMover dời object này
    ///       └ Visual                                ← bồng bềnh, nghiêng theo hướng bay
    ///           ├ Cloud (+ Sparkles)
    ///           └ Rider                             ← con capy (tạm là khối capsule cũ)
    ///   Model capy thật do CapyModelBuilder gắn vào Rider (gỡ CapsulePlaceholder).
    /// </summary>
    public static class CloudBuilder
    {
        internal const string ModelParent = "Assets/Model";
        internal const string Folder = ModelParent + "/Cloud";
        internal const string MeshPath = Folder + "/CloudMesh.asset";
        private const string CloudMatPath = Folder + "/Cloud.mat";
        private const string SparkleTexPath = Folder + "/Sparkle.png";
        private const string SparkleMatPath = Folder + "/Sparkle.mat";
        internal const string CloudPrefabPath = "Assets/Prefabs/Cloud.prefab";
        private const string CapyPrefabPath = "Assets/Prefabs/Player_Capy.prefab";

        private const int CloudSeed = 7;
        private const float FlatY = 0.82f;          // bẹp khối cầu theo chiều đứng cho mây dẹt

        // ArenaBuilder đặt gốc capy cao CapyHeight·0.5 = 1.25 so với mặt sân (giữa khối capsule cũ).
        private const float RootHeight = 1.25f;
        // Đáy mây cách mặt sân. Phải cao hơn gờ (0.5): mây rộng hơn capy, bay sát mép sân thì chìa ra trên gờ.
        private const float HoverHeight = 0.65f;
        private const float RiderScale = 0.75f;     // capsule tạm nhỏ lại cho vừa mây
        internal const float RiderSink = 0.12f;     // capy lún vào mây một chút cho ra dáng đang ngồi

        // ============================================================
        //  MÂY
        // ============================================================

        private static GameObject BuildCloud()
        {
            if (!AssetDatabase.IsValidFolder(ModelParent)) AssetDatabase.CreateFolder("Assets", "Model");
            if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder(ModelParent, "Cloud");

            var mesh = BuildCloudMesh();
            var cloudMat = GetOrCreateCloudMaterial();
            var sparkleMat = GetOrCreateSparkleMaterial(GetOrCreateSparkleTexture());

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(CloudPrefabPath);
            if (prefab == null)
            {
                var g = new GameObject("Cloud");
                g.AddComponent<MeshFilter>().sharedMesh = mesh;
                var r = g.AddComponent<MeshRenderer>();
                r.sharedMaterial = cloudMat;
                AddSparkles(g.transform, mesh.bounds, sparkleMat);
                prefab = PrefabUtility.SaveAsPrefabAsset(g, CloudPrefabPath);
                Object.DestroyImmediate(g);
                Debug.Log($"[CloudBuilder] Tạo {CloudPrefabPath}.");
            }
            else
            {
                // Prefab cũ chưa có lấp lánh (hoặc lỡ xoá) thì thêm vào; có rồi thì giữ nguyên chỉnh tay.
                var contents = PrefabUtility.LoadPrefabContents(CloudPrefabPath);
                try
                {
                    if (contents.transform.Find("Sparkles") == null)
                    {
                        AddSparkles(contents.transform, mesh.bounds, sparkleMat);
                        PrefabUtility.SaveAsPrefabAsset(contents, CloudPrefabPath);
                        Debug.Log("[CloudBuilder] Thêm Sparkles vào Cloud.prefab.");
                    }
                }
                finally { PrefabUtility.UnloadPrefabContents(contents); }
            }

            AssetDatabase.SaveAssets();
            return prefab;
        }

        /// <summary>Vị trí và bán kính các khối cầu (x, y, z, r). Mây rộng ~1.8, sâu ~1.5.</summary>
        private static List<Vector4> Puffs(int seed)
        {
            var rng = new System.Random(seed);
            float J(float a) => (float)(rng.NextDouble() * 2.0 - 1.0) * a;

            var list = new List<Vector4> { new Vector4(0f, 0.30f, 0f, 0.42f) };   // lõi
            for (int i = 0; i < 7; i++)                                            // vòng quanh
            {
                float ang = (i * 360f / 7f + J(10f)) * Mathf.Deg2Rad;
                list.Add(new Vector4(Mathf.Cos(ang) * 0.54f, 0.24f + J(0.04f), Mathf.Sin(ang) * 0.42f, 0.33f + J(0.04f)));
            }
            list.Add(new Vector4(0.20f + J(0.05f), 0.48f, 0.08f + J(0.05f), 0.27f));   // bướu trên
            list.Add(new Vector4(-0.20f + J(0.05f), 0.45f, -0.08f + J(0.05f), 0.26f));
            list.Add(new Vector4(0.02f + J(0.04f), 0.40f, 0.28f, 0.22f));
            return list;
        }

        private static Mesh BuildCloudMesh()
        {
            var tmp = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            var sphere = tmp.GetComponent<MeshFilter>().sharedMesh;   // đường kính 1
            Object.DestroyImmediate(tmp);

            var combine = new List<CombineInstance>();
            foreach (var p in Puffs(CloudSeed))
            {
                float d = p.w * 2f;
                combine.Add(new CombineInstance
                {
                    mesh = sphere,
                    transform = Matrix4x4.TRS(new Vector3(p.x, p.y * FlatY, p.z), Quaternion.identity,
                                              new Vector3(d, d * FlatY, d)),
                });
            }

            // Dựng lại vào đúng asset cũ (giữ GUID) để prefab đang trỏ tới tự cập nhật.
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(MeshPath);
            bool isNew = mesh == null;
            if (isNew) mesh = new Mesh();
            mesh.Clear();
            mesh.name = "CloudMesh";
            mesh.CombineMeshes(combine.ToArray(), true, true);

            // Pivot ở giữa đáy: đặt mây xuống là đáy chạm đúng chỗ.
            var b = mesh.bounds;
            var offset = new Vector3(-b.center.x, -b.min.y, -b.center.z);
            var v = mesh.vertices;
            for (int i = 0; i < v.Length; i++) v[i] += offset;
            mesh.vertices = v;
            mesh.RecalculateBounds();

            if (isNew) AssetDatabase.CreateAsset(mesh, MeshPath);
            else EditorUtility.SetDirty(mesh);
            return mesh;
        }

        private static Material GetOrCreateCloudMaterial()
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(CloudMatPath);
            if (mat != null) return mat;

            var sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            mat = new Material(sh) { name = "Cloud" };
            var white = new Color(0.98f, 0.98f, 1f);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", white);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", white);
            // Mờ như đất sét, không bóng như nhựa.
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.1f);
            if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", 0.1f);
            // Tự sáng nhẹ để phần khuất bóng không xám xịt — mây trông trắng bông hơn.
            mat.EnableKeyword("_EMISSION");
            mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", new Color(0.22f, 0.22f, 0.25f));

            AssetDatabase.CreateAsset(mat, CloudMatPath);
            return mat;
        }

        // ============================================================
        //  LẤP LÁNH
        // ============================================================

        /// <summary>
        /// Sao 4 cánh kiểu hoạt hình (cạnh lõm vào, mũi nhọn) + quầng sáng mờ ở giữa, nền trong suốt.
        /// Hình sao: |x|^P + |y|^P ≤ 1 với P &lt; 1 — P càng nhỏ cánh càng mảnh. Lấy mẫu 4×4 mỗi pixel cho mép mịn.
        /// </summary>
        private static Texture2D GetOrCreateSparkleTexture()
        {
            var existing = AssetDatabase.LoadAssetAtPath<Texture2D>(SparkleTexPath);
            if (existing != null) return existing;

            const int N = 128, SS = 4;
            const float P = 0.55f, R = 0.92f;
            var tex = new Texture2D(N, N, TextureFormat.RGBA32, false);
            var px = new Color[N * N];
            for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
            {
                int inside = 0;
                for (int sy = 0; sy < SS; sy++)
                for (int sx = 0; sx < SS; sx++)
                {
                    float su = ((x * SS + sx) + 0.5f) / (N * SS) * 2f - 1f;
                    float sw = ((y * SS + sy) + 0.5f) / (N * SS) * 2f - 1f;
                    if (Mathf.Pow(Mathf.Abs(su) / R, P) + Mathf.Pow(Mathf.Abs(sw) / R, P) <= 1f) inside++;
                }
                float star = inside / (float)(SS * SS);

                float u = (x + 0.5f) / N * 2f - 1f;
                float w = (y + 0.5f) / N * 2f - 1f;
                float glow = 0.35f * Mathf.Exp(-(u * u + w * w) / 0.06f);

                px[y * N + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(star + glow));
            }
            tex.SetPixels(px);
            tex.Apply();
            File.WriteAllBytes(SparkleTexPath, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);

            AssetDatabase.ImportAsset(SparkleTexPath);
            var imp = (TextureImporter)AssetImporter.GetAtPath(SparkleTexPath);
            imp.textureType = TextureImporterType.Default;
            imp.alphaIsTransparency = true;
            imp.wrapMode = TextureWrapMode.Clamp;
            imp.mipmapEnabled = true;
            imp.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(SparkleTexPath);
        }

        /// <summary>
        /// Material hạt kiểu hoà trộn thường (Alpha). KHÔNG dùng cộng sáng (Additive): trên nền mây trắng
        /// cộng thêm sáng thì vẫn là trắng — hạt biến mất.
        /// </summary>
        private static Material GetOrCreateSparkleMaterial(Texture2D tex)
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(SparkleMatPath);
            if (mat != null) return mat;

            var sh = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Particles/Standard Unlit");
            mat = new Material(sh) { name = "Sparkle" };
            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
            if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", tex);

            // Transparent + Alpha theo đúng cách Inspector của URP đặt.
            if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
            if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", 0f);
            if (mat.HasProperty("_SrcBlend")) mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            if (mat.HasProperty("_DstBlend")) mat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            if (mat.HasProperty("_SrcBlendAlpha")) mat.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
            if (mat.HasProperty("_DstBlendAlpha")) mat.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
            if (mat.HasProperty("_ZWrite")) mat.SetFloat("_ZWrite", 0f);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.renderQueue = (int)RenderQueue.Transparent;

            AssetDatabase.CreateAsset(mat, SparkleMatPath);
            return mat;
        }

        private static void AddSparkles(Transform cloudRoot, Bounds cloudBounds, Material mat)
        {
            var go = new GameObject("Sparkles");
            go.transform.SetParent(cloudRoot, false);
            go.transform.localPosition = new Vector3(0f, cloudBounds.size.y * 0.5f, 0f);

            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.duration = 2f;
            main.loop = true;
            main.prewarm = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.9f, 1.8f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.03f, 0.15f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.07f, 0.16f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, 45f * Mathf.Deg2Rad);
            // Vàng ấm xen vàng kem: trắng tinh trên mây trắng sẽ chìm mất.
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.82f, 0.32f), new Color(1f, 0.95f, 0.7f));
            main.gravityModifier = -0.03f;                                   // hơi bay lên
            main.simulationSpace = ParticleSystemSimulationSpace.World;     // bay thì hạt ở lại thành vệt
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            main.maxParticles = 60;

            var emission = ps.emission;
            emission.rateOverTime = 12f;
            emission.rateOverDistance = 5f;                                  // bay càng xa càng rắc nhiều

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = Mathf.Max(cloudBounds.extents.x, cloudBounds.extents.z) * 1.1f;
            shape.radiusThickness = 0.35f;                                   // chỉ lớp vỏ ngoài, không sinh trong lòng mây
            shape.scale = new Vector3(1f, 0.7f, 1f);

            var color = ps.colorOverLifetime;
            color.enabled = true;
            var fade = new Gradient();
            fade.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.2f),
                        new GradientAlphaKey(1f, 0.6f), new GradientAlphaKey(0f, 1f) });
            color.color = fade;

            // Phập phồng hai lần trong đời hạt — chính là cái "nhấp nháy".
            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0f, 0f), new Keyframe(0.15f, 1f), new Keyframe(0.35f, 0.4f),
                new Keyframe(0.55f, 1f), new Keyframe(0.75f, 0.45f), new Keyframe(1f, 0f)));

            var rot = ps.rotationOverLifetime;
            rot.enabled = true;
            rot.z = new ParticleSystem.MinMaxCurve(-90f * Mathf.Deg2Rad, 90f * Mathf.Deg2Rad);

            var noise = ps.noise;                                            // trôi lững lờ, không bay thẳng
            noise.enabled = true;
            noise.strength = 0.25f;
            noise.frequency = 0.8f;
            noise.quality = ParticleSystemNoiseQuality.Low;

            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = mat;
            r.renderMode = ParticleSystemRenderMode.Billboard;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
        }

        // ============================================================
        //  GẮN VÀO CAPYBARA
        // ============================================================

        /// <summary>Dựng lại mây rồi gắn vào Player_Capy. Đã gắn từ trước thì chỉ nối lại CapyCloudRider.</summary>
        internal static void AttachToCapy()
        {
            var cloudPrefab = BuildCloud();
            var cloudMesh = AssetDatabase.LoadAssetAtPath<Mesh>(MeshPath);
            float cloudTop = cloudMesh != null ? cloudMesh.bounds.max.y : 0.6f;

            var contents = PrefabUtility.LoadPrefabContents(CapyPrefabPath);
            try
            {
                var root = contents.transform;
                if (root.Find("Visual") == null)
                {
                    Debug.Log("[CloudBuilder] Gắn mây cho Player_Capy.");
                    // Con cũ (nếu có) tách ra trước khi đổi scale gốc, để giữ nguyên vị trí/cỡ thật của chúng.
                    var olds = new List<Transform>();
                    foreach (Transform c in root) olds.Add(c);
                    foreach (var c in olds) c.SetParent(null, true);

                    Vector3 oldScale = root.localScale;
                    root.localScale = Vector3.one;

                    var visual = new GameObject("Visual").transform;
                    visual.SetParent(root, false);
                    visual.localPosition = new Vector3(0f, -RootHeight + HoverHeight, 0f);

                    var cloud = (GameObject)PrefabUtility.InstantiatePrefab(cloudPrefab, contents.scene);
                    cloud.name = "Cloud";
                    cloud.transform.SetParent(visual, false);

                    var rider = new GameObject("Rider").transform;
                    rider.SetParent(visual, false);
                    rider.localPosition = new Vector3(0f, cloudTop - RiderSink, 0f);

                    // Khối capsule cũ thành capy tạm ngồi trên mây, đến khi có model thật.
                    var mf = root.GetComponent<MeshFilter>();
                    var mr = root.GetComponent<MeshRenderer>();
                    if (mf != null && mr != null)
                    {
                        var body = new GameObject("CapsulePlaceholder");
                        body.transform.SetParent(rider, false);
                        Vector3 s = oldScale * RiderScale;
                        body.transform.localScale = s;
                        body.transform.localPosition = new Vector3(0f, s.y, 0f);   // capsule cao 2·scale.y, đáy ở gốc Rider
                        body.AddComponent<MeshFilter>().sharedMesh = mf.sharedMesh;
                        body.AddComponent<MeshRenderer>().sharedMaterials = mr.sharedMaterials;
                    }
                    if (mr != null) Object.DestroyImmediate(mr);
                    if (mf != null) Object.DestroyImmediate(mf);

                    foreach (var c in olds) c.SetParent(rider, true);
                }

                var hop = contents.GetComponent<CapyHopAnimator>();
                if (hop != null) Object.DestroyImmediate(hop);

                // Không dùng ?? với component Unity: trong Editor, GetComponent trả "null giả" mà ?? không nhận ra.
                var riderComp = contents.GetComponent<CapyCloudRider>();
                if (riderComp == null) riderComp = contents.AddComponent<CapyCloudRider>();
                riderComp.visual = root.Find("Visual");
                riderComp.cloud = root.Find("Visual/Cloud");
                riderComp.rider = root.Find("Visual/Rider");
                var mover = contents.GetComponent<CapyMover>();
                if (mover != null) riderComp.referenceSpeed = mover.moveSpeed;

                PrefabUtility.SaveAsPrefabAsset(contents, CapyPrefabPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(contents); }
        }
    }
}
