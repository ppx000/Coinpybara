using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Coinpybara.EditorTools
{
    /// <summary>
    /// Bake lại texture mô hình nhân vật lên UV mới có khoảng đệm rộng (user chốt 30/11/2026 — Phụ lục 72).
    ///
    /// Vì sao: texture AI (Assets/Model/&lt;tên&gt;/&lt;tên&gt;_texture.png) có hàng trăm mảnh UV nhỏ xếp sát nhau, không đệm. Capy nhỏ
    /// trên màn hình thì bật mipmap → màu các mảnh trộn nhau (vệt hở mép); tắt mipmap → răng cưa (đốm trắng lấm tấm, capy Gà).
    /// Không chỉnh thiết lập nào chữa được cả hai. Sửa tận gốc: trải lại UV (ít mảnh, mảnh to, đệm rộng), chép màu sang UV
    /// mới, bật lại mipmap.
    ///
    /// Hai phần:
    ///   • <see cref="ModelRebakeImport"/> (lúc import FBX nhân vật): UV mới = Unwrapping.GenerateSecondaryUVSet (đệm
    ///     <see cref="PackMarginTexels"/> px) ở kênh 1; UV gốc của AI cất ở kênh 3. Đã có texture bake thì kênh 0 = UV mới
    ///     (vật liệu đọc kênh 0).
    ///   • Menu Coinpybara ▸ Công cụ lẻ ▸ Bake lại texture mô hình nhân vật: chép từng pixel (CPU, không phụ thuộc GPU) từ
    ///     texture gốc theo UV gốc sang &lt;tên&gt;_texture_baked.png theo UV mới, tô kín phần đệm bằng màu mảnh gần nhất, tự so màu
    ///     vài trăm điểm để kiểm; vật liệu chuyển sang texture mới (mipmap bật, nén chất lượng cao), gỡ normal map (của UV cũ,
    ///     không dùng được với UV mới; ở cỡ nhỏ gần như không thấy) và metallic map (đen kịt — gỡ đi hình không đổi); import lại
    ///     FBX để đổi UV.
    /// Mô hình có nhiều mesh dùng chung một texture thì báo lỗi và bỏ qua (UV mới của từng mesh sẽ chồng lên nhau).
    /// </summary>
    internal static class ModelRebake
    {
        internal const string Who = "ModelRebake";
        internal const string ModelFolder = "Assets/Model/";

        /// <summary>FBX menu Bake đang xử lý — ModelRebakeImport không cảnh báo lệch mã băm cho file này.</summary>
        internal static readonly HashSet<string> BakingNow = new HashSet<string>();
        /// <summary>Cỡ texture bake (cạnh, px) — capy hiện nhỏ, 2048 dư.</summary>
        private const int BakeSize = 2048;
        /// <summary>Đệm giữa các mảnh UV mới, tính theo pixel texture bake → mỗi mảnh ~12 px màu của chính nó.</summary>
        internal const float PackMarginTexels = 24f;
        /// <summary>Số tam giác lấy mẫu để tự kiểm màu sau khi bake.</summary>
        private const int CheckSamples = 400;
        /// <summary>Sai khác màu trung bình (0–255) quá mức này thì báo lỗi bake.</summary>
        private const float MaxMeanError = 12f;

        internal static string BakedPath(string dir, string name) => $"{dir}/{name}_texture_baked.png";
        /// <summary>File cạnh ảnh bake, ghi mã băm bố cục UV mới lúc bake — import so lại để biết FBX có bị đổi sau khi bake không.</summary>
        internal static string HashPath(string dir, string name) => $"{dir}/{name}_texture_baked.uvhash";

        /// <summary>Mã băm (FNV-1a) của danh sách UV mới (kênh 1) — đổi FBX hay thiết lập import là mã đổi.</summary>
        internal static string UvHash(List<Vector2> uv)
        {
            ulong h = 14695981039346656037UL;
            void Mix(float f) { foreach (byte b in System.BitConverter.GetBytes(f)) { h ^= b; h *= 1099511628211UL; } }
            Mix(uv.Count);
            foreach (var v in uv) { Mix(v.x); Mix(v.y); }
            return h.ToString("x16");
        }

        /// <summary>FBX trong Assets/Model/&lt;tên&gt;/&lt;tên&gt;.fbx, thư mục có &lt;tên&gt;_texture.png (gốc) hoặc &lt;tên&gt;_texture_baked.png (đã bake) → mô hình nhân vật.</summary>
        internal static bool IsCharacterModel(string assetPath, out string dir, out string name)
        {
            string p = assetPath.Replace('\\', '/');
            dir = Path.GetDirectoryName(p)?.Replace('\\', '/');
            name = dir != null ? Path.GetFileName(dir) : null;
            return p.StartsWith(ModelFolder) && p.EndsWith(".fbx", System.StringComparison.OrdinalIgnoreCase)
                   && name != null && Path.GetFileNameWithoutExtension(p) == name
                   && (File.Exists($"{dir}/{name}_texture.png") || File.Exists(BakedPath(dir, name)));
        }

        internal static UnwrapParam Unwrap()
        {
            UnwrapParam.SetDefaults(out var u);
            u.packMargin = PackMarginTexels / BakeSize;
            return u;
        }

        // ============================================================
        //  MENU BAKE
        // ============================================================

        [MenuItem("Coinpybara/Công cụ lẻ/Bake lại texture mô hình nhân vật", false, 103)]
        private static void Menu()
        {
            int ok = 0, failed = 0;
            foreach (var guid in AssetDatabase.FindAssets("t:Model", new[] { ModelFolder.TrimEnd('/') }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (!IsCharacterModel(path, out string dir, out string name)) continue;
                // Lúc bake, FBX bị import lại vài lần trước khi kịp ghi mã băm mới → đừng cảnh báo "ảnh bake lệch UV"
                // lúc đó (user thấy 12 cảnh báo báo nhầm ở lần bake đầu, 04/12/2026). Bake hỏng thì Bake() tự báo lỗi đỏ.
                BakingNow.Add(path);
                try { if (Bake(path, dir, name)) ok++; else failed++; }
                finally { BakingNow.Remove(path); }
            }
            Debug.Log($"<color=#FFB347>[{Who}] Xong.</color> Bake lại {ok} mô hình{(failed > 0 ? $", {failed} lỗi (xem log đỏ)" : "")}. " +
                      "Chạy tiếp Coinpybara ▸ Công cụ lẻ ▸ Gắn mô hình capy để chụp lại avatar, rồi mở ván xem capy ở cỡ nhỏ.");
        }

        private static bool Bake(string fbx, string dir, string name)
        {
            // UV mới (kênh 1) + UV gốc (kênh 3) do ModelRebakeImport ghi lúc import — import lại cho chắc là bản mới nhất.
            AssetDatabase.ImportAsset(fbx, ImportAssetOptions.ForceUpdate);
            var meshes = new List<Mesh>();
            foreach (var o in AssetDatabase.LoadAllAssetsAtPath(fbx)) if (o is Mesh m) meshes.Add(m);
            if (meshes.Count != 1)
            {
                Debug.LogError($"[{Who}] {fbx}: có {meshes.Count} mesh — công cụ chỉ bake mô hình một mesh (UV mới của nhiều mesh sẽ chồng nhau). Bỏ qua.");
                return false;
            }
            var mesh = meshes[0];
            var orig = new List<Vector2>();
            var fresh = new List<Vector2>();
            mesh.GetUVs(3, orig);
            mesh.GetUVs(1, fresh);
            if (orig.Count == 0 || fresh.Count != orig.Count)
            {
                Debug.LogError($"[{Who}] {fbx}: chưa có UV mới / UV gốc (ModelRebakeImport chưa chạy — import lại FBX). Bỏ qua.");
                return false;
            }

            string srcPath = $"{dir}/{name}_texture.png";
            if (!File.Exists(srcPath))
            {
                Debug.LogError($"[{Who}] {fbx}: thiếu texture gốc {srcPath} — không bake lại được (giữ nguyên ảnh bake hiện có).");
                return false;
            }
            var src = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (!src.LoadImage(File.ReadAllBytes(srcPath)))
            {
                Debug.LogError($"[{Who}] Không đọc được {srcPath}.");
                return false;
            }
            int sw = src.width, sh = src.height;
            var sp = src.GetPixels32();
            Object.DestroyImmediate(src);

            int n = BakeSize;
            var dst = new Color32[n * n];
            var covered = new bool[n * n];
            var tris = mesh.triangles;
            for (int t = 0; t < tris.Length; t += 3)
            {
                int i0 = tris[t], i1 = tris[t + 1], i2 = tris[t + 2];
                Raster(fresh[i0] * n, fresh[i1] * n, fresh[i2] * n, orig[i0], orig[i1], orig[i2], sp, sw, sh, dst, covered, n);
            }
            int filled = 0;
            foreach (bool c in covered) if (c) filled++;
            if (filled == 0)
            {
                Debug.LogError($"[{Who}] {fbx}: không tam giác nào phủ được điểm ảnh nào trên UV mới. Bỏ qua.");
                return false;
            }
            Dilate(dst, covered, n);

            // Tự kiểm: màu ở tâm tam giác theo UV gốc (texture gốc) so với theo UV mới (texture bake).
            float err = 0f;
            int samples = 0;
            var rng = new System.Random(12345);
            for (int k = 0; k < CheckSamples && tris.Length >= 3; k++)
            {
                int t = rng.Next(tris.Length / 3) * 3;
                Vector2 o = (orig[tris[t]] + orig[tris[t + 1]] + orig[tris[t + 2]]) / 3f;
                Vector2 f = (fresh[tris[t]] + fresh[tris[t + 1]] + fresh[tris[t + 2]]) / 3f;
                var a = Nearest(sp, sw, sh, o);
                var b = dst[Mathf.Clamp((int)(f.y * n), 0, n - 1) * n + Mathf.Clamp((int)(f.x * n), 0, n - 1)];
                err += (Mathf.Abs(a.r - b.r) + Mathf.Abs(a.g - b.g) + Mathf.Abs(a.b - b.b)) / 3f;
                samples++;
            }
            float mean = samples > 0 ? err / samples : 0f;

            string outPath = BakedPath(dir, name);
            if (mean > MaxMeanError)
            {
                Debug.LogError($"[{Who}] {fbx}: màu sau bake lệch trung bình {mean:0.0}/255 ở {samples} điểm (ngưỡng {MaxMeanError}) — " +
                               "bake sai, KHÔNG ghi ảnh bake, KHÔNG đổi vật liệu.");
                return false;
            }
            // Ảnh bake chỉ được để lại khi vật liệu đã chuyển sang nó: file có mặt = ModelRebakeImport đổi UV0.
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
            tex.SetPixels32(dst);
            File.WriteAllBytes(outPath, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(outPath, ImportAssetOptions.ForceUpdate);
            SetupBakedImporter(outPath);
            if (!SwitchMaterial(dir, srcPath, outPath))
            {
                AssetDatabase.DeleteAsset(outPath);
                return false;
            }
            File.WriteAllText(HashPath(dir, name), UvHash(fresh));
            AssetDatabase.ImportAsset(HashPath(dir, name), ImportAssetOptions.ForceUpdate);
            // Import lại FBX: đã có texture bake → kênh 0 = UV mới.
            AssetDatabase.ImportAsset(fbx, ImportAssetOptions.ForceUpdate);
            Debug.Log($"[{Who}] {name}: bake {filled * 100 / (n * n)}% diện tích, lệch màu trung bình {mean:0.0}/255 ở {samples} điểm → {outPath}.");
            return true;
        }

        /// <summary>Tô tam giác (toạ độ pixel UV mới) — mỗi điểm ảnh lấy màu texture gốc theo UV gốc (điểm gần nhất, không trộn mảnh).</summary>
        private static void Raster(Vector2 p0, Vector2 p1, Vector2 p2, Vector2 q0, Vector2 q1, Vector2 q2,
                                   Color32[] sp, int sw, int sh, Color32[] dst, bool[] covered, int n)
        {
            float area = (p1.x - p0.x) * (p2.y - p0.y) - (p2.x - p0.x) * (p1.y - p0.y);
            if (Mathf.Abs(area) < 1e-8f) return;
            int x0 = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(p0.x, Mathf.Min(p1.x, p2.x))));
            int x1 = Mathf.Min(n - 1, Mathf.CeilToInt(Mathf.Max(p0.x, Mathf.Max(p1.x, p2.x))));
            int y0 = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(p0.y, Mathf.Min(p1.y, p2.y))));
            int y1 = Mathf.Min(n - 1, Mathf.CeilToInt(Mathf.Max(p0.y, Mathf.Max(p1.y, p2.y))));
            const float eps = -1e-4f;
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    float px = x + 0.5f, py = y + 0.5f;
                    float w0 = ((p1.x - px) * (p2.y - py) - (p2.x - px) * (p1.y - py)) / area;
                    float w1 = ((p2.x - px) * (p0.y - py) - (p0.x - px) * (p2.y - py)) / area;
                    float w2 = 1f - w0 - w1;
                    if (w0 < eps || w1 < eps || w2 < eps) continue;
                    int i = y * n + x;
                    dst[i] = Nearest(sp, sw, sh, q0 * w0 + q1 * w1 + q2 * w2);
                    covered[i] = true;
                }
        }

        private static Color32 Nearest(Color32[] sp, int sw, int sh, Vector2 uv)
        {
            float u = uv.x - Mathf.Floor(uv.x), v = uv.y - Mathf.Floor(uv.y);   // UV gốc ngoài 0–1 thì lặp như Wrap Repeat
            int x = Mathf.Clamp((int)(u * sw), 0, sw - 1);
            int y = Mathf.Clamp((int)(v * sh), 0, sh - 1);
            var c = sp[y * sw + x];
            c.a = 255;
            return c;
        }

        /// <summary>Tô kín phần đệm: mỗi điểm trống lấy màu điểm đã tô gần nhất (lan theo hàng đợi từ mọi điểm đã tô).</summary>
        private static void Dilate(Color32[] dst, bool[] covered, int n)
        {
            var q = new Queue<int>();
            for (int i = 0; i < covered.Length; i++) if (covered[i]) q.Enqueue(i);
            var done = (bool[])covered.Clone();
            while (q.Count > 0)
            {
                int i = q.Dequeue();
                int x = i % n, y = i / n;
                Spread(x - 1, y); Spread(x + 1, y); Spread(x, y - 1); Spread(x, y + 1);
                void Spread(int ax, int ay)
                {
                    if (ax < 0 || ay < 0 || ax >= n || ay >= n) return;
                    int j = ay * n + ax;
                    if (done[j]) return;
                    done[j] = true;
                    dst[j] = dst[i];
                    q.Enqueue(j);
                }
            }
        }

        private static void SetupBakedImporter(string path)
        {
            var ti = AssetImporter.GetAtPath(path) as TextureImporter;
            if (ti == null) return;
            ti.textureType = TextureImporterType.Default;
            ti.sRGBTexture = true;
            ti.mipmapEnabled = true;
            ti.alphaSource = TextureImporterAlphaSource.None;
            ti.textureCompression = TextureImporterCompression.CompressedHQ;
            ti.maxTextureSize = BakeSize;
            ti.SaveAndReimport();
        }

        /// <summary>Vật liệu Lit trong thư mục mô hình đang dùng texture gốc → texture bake; gỡ normal map + metallic map.</summary>
        private static bool SwitchMaterial(string dir, string srcPath, string bakedPath)
        {
            var baked = AssetDatabase.LoadAssetAtPath<Texture2D>(bakedPath);
            int switched = 0;
            foreach (var guid in AssetDatabase.FindAssets("t:Material", new[] { dir }))
            {
                var mat = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid));
                if (mat == null) continue;
                string baseProp = mat.HasProperty("_BaseMap") ? "_BaseMap" : mat.HasProperty("_MainTex") ? "_MainTex" : null;
                if (baseProp == null) continue;
                string cur = AssetDatabase.GetAssetPath(mat.GetTexture(baseProp));
                if (cur != srcPath && cur != bakedPath) continue;
                mat.SetTexture(baseProp, baked);
                if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", baked);
                if (mat.HasProperty("_BumpMap")) mat.SetTexture("_BumpMap", null);
                mat.DisableKeyword("_NORMALMAP");
                if (mat.HasProperty("_MetallicGlossMap")) mat.SetTexture("_MetallicGlossMap", null);
                mat.DisableKeyword("_METALLICSPECGLOSSMAP");
                EditorUtility.SetDirty(mat);
                switched++;
            }
            AssetDatabase.SaveAssets();
            if (switched == 0)
            {
                Debug.LogError($"[{Who}] Không thấy vật liệu nào trong {dir} dùng {srcPath} — chưa đổi sang texture bake.");
                return false;
            }
            return true;
        }
    }

    /// <summary>Lúc import FBX nhân vật: UV mới ở kênh 1, UV gốc ở kênh 3; đã có texture bake thì kênh 0 = UV mới.</summary>
    internal sealed class ModelRebakeImport : AssetPostprocessor
    {
        /// <summary>Đổi luật trải UV thì tăng số này (Unity import lại) — và bake lại.</summary>
        private const uint Version = 2;

        public override uint GetVersion() => Version;

        private void OnPostprocessModel(GameObject root)
        {
            if (!ModelRebake.IsCharacterModel(assetPath, out string dir, out string name)) return;
            var meshes = new List<Mesh>();
            foreach (var mf in root.GetComponentsInChildren<MeshFilter>(true)) if (mf.sharedMesh != null && !meshes.Contains(mf.sharedMesh)) meshes.Add(mf.sharedMesh);
            foreach (var sr in root.GetComponentsInChildren<SkinnedMeshRenderer>(true)) if (sr.sharedMesh != null && !meshes.Contains(sr.sharedMesh)) meshes.Add(sr.sharedMesh);
            if (meshes.Count != 1) return;   // menu bake báo lỗi cho trường hợp này
            var mesh = meshes[0];
            if (mesh.uv.Length == 0) return;
            if (!Unwrapping.GenerateSecondaryUVSet(mesh, ModelRebake.Unwrap()))
            {
                Debug.LogError($"[{ModelRebake.Who}] {assetPath}: Unity không trải được UV mới — giữ UV gốc.");
                return;
            }
            // GenerateSecondaryUVSet tách đỉnh theo đường nối UV mới → đọc UV gốc SAU khi trải để cùng số đỉnh với UV mới.
            var orig = new List<Vector2>();
            mesh.GetUVs(0, orig);
            mesh.SetUVs(3, orig);
            string bakedPath = ModelRebake.BakedPath(dir, name);
            string hashPath = ModelRebake.HashPath(dir, name);
            // Kết quả import phụ thuộc ảnh bake và mã băm → hai file này đổi (kể cả có/không) là Unity import lại FBX.
            context.DependsOnSourceAsset(bakedPath);
            context.DependsOnSourceAsset(hashPath);
            if (!File.Exists(bakedPath)) return;
            var fresh = new List<Vector2>();
            mesh.GetUVs(1, fresh);
            string saved = File.Exists(hashPath) ? File.ReadAllText(hashPath).Trim() : null;
            if (saved != ModelRebake.UvHash(fresh) && !ModelRebake.BakingNow.Contains(assetPath))
                Debug.LogWarning($"[{ModelRebake.Who}] {assetPath}: FBX (hoặc thiết lập import) đã đổi so với lúc bake — ảnh {bakedPath} " +
                                 "không còn khớp UV mới, capy sẽ loạn màu. Chạy lại Coinpybara ▸ Công cụ lẻ ▸ Bake lại texture mô hình nhân vật.");
            mesh.SetUVs(0, fresh);
            mesh.RecalculateTangents();
        }
    }
}
