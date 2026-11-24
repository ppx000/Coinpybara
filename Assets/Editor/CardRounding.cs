using System.IO;
using UnityEditor;
using UnityEngine;

namespace Coinpybara.EditorTools
{
    /// <summary>
    /// Thẻ bài bo góc (user chốt 23/11/2026: cắt sẵn góc trong ảnh).
    ///   • Menu "Bo góc ảnh thẻ": chép mọi ảnh Assets/Resources/Cards/*.png sang Assets/Resources/CardsRounded/
    ///     với 4 góc trong suốt (khử răng cưa), giữ nguyên cài đặt import. Ảnh gốc không bị đụng.
    ///     Thêm / sửa ảnh thẻ thì chạy lại menu này.
    ///   • SlabMesh: khối hộp bo 4 góc đứng cho thân lá bài và chồng bài (ArenaBuilder dùng).
    /// Bán kính = 7% bề ngang thẻ: ôm theo khung vát vẽ sẵn trong ảnh, không cắt vào vòng số góc trên-phải.
    /// </summary>
    internal static class CardRounding
    {
        internal const float RadiusOfWidth = 0.07f;   // user chốt 23/11 (16% cắt lẹm vòng số góc trên-phải)
        internal const string SourceDir = "Assets/Resources/Cards";
        internal const string RoundedDir = "Assets/Resources/CardsRounded";
        /// <summary>Đường dẫn Resources.Load của ảnh bo góc (CardDatabase).</summary>
        internal const string ResourcesFolder = "CardsRounded";

        [MenuItem("Coinpybara/Công cụ lẻ/Bo góc ảnh thẻ", false, 116)]
        private static void BakeAll()
        {
            Directory.CreateDirectory(RoundedDir);
            var files = Directory.GetFiles(SourceDir, "*.png");
            int done = 0;
            try
            {
                for (int i = 0; i < files.Length; i++)
                {
                    string src = files[i].Replace('\\', '/');
                    EditorUtility.DisplayProgressBar("Bo góc ảnh thẻ", Path.GetFileName(src), (float)i / files.Length);
                    if (Bake(src)) done++;
                }
            }
            finally { EditorUtility.ClearProgressBar(); }
            AssetDatabase.Refresh();
            Debug.Log($"<color=#6FC2B0>[CardRounding] Bo góc xong {done}/{files.Length} ảnh</color> → {RoundedDir}. " +
                      "Chạy lại Coinpybara ▸ Dựng sân đấu và Dựng Canvas UI để lá bài / chồng bài dùng ảnh mới.");
        }

        private static bool Bake(string srcPath)
        {
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (!tex.LoadImage(File.ReadAllBytes(srcPath)))
            {
                Debug.LogError($"[CardRounding] Không đọc được {srcPath}.");
                Object.DestroyImmediate(tex);
                return false;
            }

            int w = tex.width, h = tex.height;
            float r = RadiusOfWidth * w;
            int n = Mathf.CeilToInt(r);
            var px = tex.GetPixels32();
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    // Khoảng cách tới tâm cung (r, r) tính từ góc; 4 góc đối xứng.
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(r, r));
                    float k = Mathf.Clamp01(r - d + 0.5f);
                    if (k >= 1f) continue;
                    Cut(px, w, x, y, k);
                    Cut(px, w, w - 1 - x, y, k);
                    Cut(px, w, x, h - 1 - y, k);
                    Cut(px, w, w - 1 - x, h - 1 - y, k);
                }
            tex.SetPixels32(px);

            string dst = $"{RoundedDir}/{Path.GetFileName(srcPath)}";
            File.WriteAllBytes(dst, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(dst);

            // Cài đặt import y như ảnh gốc (Sprite, cỡ tối đa, nén theo từng nền tảng), alpha lấy từ ảnh.
            var srcTi = (TextureImporter)AssetImporter.GetAtPath(srcPath);
            var dstTi = (TextureImporter)AssetImporter.GetAtPath(dst);
            var s = new TextureImporterSettings();
            srcTi.ReadTextureSettings(s);
            dstTi.SetTextureSettings(s);
            dstTi.alphaSource = TextureImporterAlphaSource.FromInput;
            dstTi.alphaIsTransparency = true;
            dstTi.maxTextureSize = srcTi.maxTextureSize;
            dstTi.textureCompression = srcTi.textureCompression;
            foreach (var platform in new[] { "Standalone", "Android", "iPhone" })
            {
                var ps = srcTi.GetPlatformTextureSettings(platform);
                if (ps.overridden) ps.format = TextureImporterFormat.Automatic;   // định dạng tự chọn có alpha
                dstTi.SetPlatformTextureSettings(ps);
            }
            dstTi.SaveAndReimport();
            return true;
        }

        private static void Cut(Color32[] px, int w, int x, int y, float k)
        {
            int i = y * w + x;
            var c = px[i];
            c.a = (byte)(c.a * k);
            px[i] = c;
        }

        // ============================================================
        //  KHỐI BO GÓC
        // ============================================================

        /// <summary>
        /// Khối hộp đơn vị (−0,5…0,5) bo 4 cạnh đứng, lưu thành mesh asset. Object dùng nó vẫn kéo giãn
        /// (sizeX, ·, sizeZ) như Cube cũ — cung bo được bù theo tỉ lệ kéo giãn nên ra tròn đều, bán kính
        /// <paramref name="radius"/> (đơn vị world). Giữ BoxCollider của Cube để bấm / raycast như trước.
        /// </summary>
        internal static Mesh SlabMesh(string assetPath, float sizeX, float sizeZ, float radius, int segments = 10)
        {
            float rx = radius / sizeX, rz = radius / sizeZ;   // bán kính trong không gian đơn vị
            // Viền bo theo chiều kim đồng hồ nhìn từ trên xuống: 4 góc, mỗi góc một cung 90°.
            var ring = new Vector2[4 * (segments + 1)];
            var centers = new[] { new Vector2(0.5f - rx, 0.5f - rz), new Vector2(0.5f - rx, -0.5f + rz),
                                  new Vector2(-0.5f + rx, -0.5f + rz), new Vector2(-0.5f + rx, 0.5f - rz) };
            int k = 0;
            for (int c = 0; c < 4; c++)
                for (int s = 0; s <= segments; s++)
                {
                    float a = Mathf.Deg2Rad * (90f - 90f * c - 90f * s / segments);   // 90° → 0° → −90° …
                    ring[k++] = centers[c] + new Vector2(Mathf.Cos(a) * rx, Mathf.Sin(a) * rz);
                }

            var verts = new System.Collections.Generic.List<Vector3>();
            var norms = new System.Collections.Generic.List<Vector3>();
            var uvs = new System.Collections.Generic.List<Vector2>();
            var tris = new System.Collections.Generic.List<int>();
            int m = ring.Length;

            // Mặt trên (pháp tuyến +Y) và mặt dưới (−Y): quạt tam giác từ tâm.
            foreach (float y in new[] { 0.5f, -0.5f })
            {
                int baseIdx = verts.Count;
                var nrm = new Vector3(0f, Mathf.Sign(y), 0f);
                verts.Add(new Vector3(0f, y, 0f)); norms.Add(nrm); uvs.Add(new Vector2(0.5f, 0.5f));
                foreach (var p in ring) { verts.Add(new Vector3(p.x, y, p.y)); norms.Add(nrm); uvs.Add(new Vector2(p.x + 0.5f, p.y + 0.5f)); }
                for (int i = 0; i < m; i++)
                {
                    int a = baseIdx + 1 + i, b = baseIdx + 1 + (i + 1) % m;
                    if (y > 0f) { tris.Add(baseIdx); tris.Add(a); tris.Add(b); }   // vòng thuận chiều kim đồng hồ nhìn từ trên
                    else { tris.Add(baseIdx); tris.Add(b); tris.Add(a); }
                }
            }

            // Thành bên: mỗi đoạn viền một tứ giác, pháp tuyến hướng ra ngoài (mượt theo cung).
            int sideBase = verts.Count;
            for (int i = 0; i < m; i++)
            {
                var p = ring[i];
                int c = i / (segments + 1);
                var dir = p - centers[c];
                var n = new Vector3(dir.x / (rx * rx), 0f, dir.y / (rz * rz)).normalized;   // pháp tuyến elip trong không gian đơn vị
                verts.Add(new Vector3(p.x, 0.5f, p.y)); norms.Add(n); uvs.Add(new Vector2((float)i / m, 1f));
                verts.Add(new Vector3(p.x, -0.5f, p.y)); norms.Add(n); uvs.Add(new Vector2((float)i / m, 0f));
            }
            for (int i = 0; i < m; i++)
            {
                int t0 = sideBase + 2 * i, b0 = t0 + 1;
                int t1 = sideBase + 2 * ((i + 1) % m), b1 = t1 + 1;
                // Nhìn từ ngoài vào: viền chạy từ phải sang trái → (t0, b0, t1) là chiều kim đồng hồ = mặt trước.
                tris.Add(t0); tris.Add(b0); tris.Add(t1);
                tris.Add(t1); tris.Add(b0); tris.Add(b1);
            }

            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(assetPath);
            bool fresh = mesh == null;
            if (fresh) mesh = new Mesh();
            mesh.Clear();
            mesh.name = Path.GetFileNameWithoutExtension(assetPath);
            mesh.SetVertices(verts);
            mesh.SetNormals(norms);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            mesh.RecalculateTangents();
            if (fresh)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(assetPath));
                AssetDatabase.CreateAsset(mesh, assetPath);
            }
            else EditorUtility.SetDirty(mesh);
            AssetDatabase.SaveAssetIfDirty(mesh);
            return mesh;
        }
    }
}
