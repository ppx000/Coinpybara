using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Coinpybara.EditorTools
{
    /// <summary>
    /// Ảnh dùng chung của Màn chọn màn + bảng mở đầu màn (HANDOFF_Coinpybara_ManChonMan, mục 5 cài đặt import):
    /// <list type="bullet">
    /// <item>Bản sao nhỏ của ảnh lá bài — Assets/Resources/TutorialCards/&lt;mã&gt;.png, tối đa 1024, KHÔNG mipmap. Ảnh gốc
    /// (Resources/CardsRounded, 1620×2700, có mipmap) dùng trong ván nên không đổi cài đặt của nó.</item>
    /// <item>Hoạ tiết nền lặp (thẻ bài + xúc xắc) — ô 240 px, lặp (Repeat), không nén.</item>
    /// </list>
    /// </summary>
    internal static class TutorialArt
    {
        internal const string CardSourceDir = "Assets/Resources/CardsRounded/";
        internal const string CardCopyDir = "Assets/Resources/" + Coinpybara.Tutorial.LevelIntroInfo.CardResourceDir;
        internal const string PatternPath = "Assets/Sprites/UI/Tutorial/Pattern_TheXucXac.png";

        /// <summary>
        /// Chép ảnh lá bài sang thư mục bản sao (chỉ khi chưa có hoặc ảnh gốc mới hơn) và đặt cài đặt import.
        /// Thiếu ảnh gốc → LogError, trả false.
        /// </summary>
        internal static bool EnsureCardCopies(IEnumerable<string> ids, string who)
        {
            bool ok = true;
            Directory.CreateDirectory(CardCopyDir);
            var done = new HashSet<string>();
            foreach (var id in ids)
            {
                if (string.IsNullOrEmpty(id) || !done.Add(id)) continue;
                string src = CardSourceDir + id + ".png";
                string dst = CardCopyDir + id + ".png";
                if (!File.Exists(src))
                {
                    Debug.LogError($"[{who}] Không có ảnh lá bài {src} — không chép được sang {CardCopyDir}.");
                    ok = false;
                    continue;
                }
                if (!File.Exists(dst) || File.GetLastWriteTimeUtc(src) > File.GetLastWriteTimeUtc(dst))
                {
                    File.Copy(src, dst, true);
                    AssetDatabase.ImportAsset(dst, ImportAssetOptions.ForceSynchronousImport);
                }
                SetCardImport(dst);
            }
            return ok;
        }

        private static void SetCardImport(string path)
        {
            if (!(AssetImporter.GetAtPath(path) is TextureImporter ti)) return;
            bool dirty = false;
            void Set<T>(T cur, T want, System.Action<T> apply)
            {
                if (EqualityComparer<T>.Default.Equals(cur, want)) return;
                apply(want);
                dirty = true;
            }
            Set(ti.textureType, TextureImporterType.Sprite, v => ti.textureType = v);
            Set(ti.spriteImportMode, SpriteImportMode.Single, v => ti.spriteImportMode = v);
            Set(ti.mipmapEnabled, false, v => ti.mipmapEnabled = v);
            Set(ti.alphaIsTransparency, true, v => ti.alphaIsTransparency = v);
            Set(ti.filterMode, FilterMode.Bilinear, v => ti.filterMode = v);
            Set(ti.maxTextureSize, 1024, v => ti.maxTextureSize = v);
            Set(ti.textureCompression, TextureImporterCompression.CompressedHQ, v => ti.textureCompression = v);
            var android = ti.GetPlatformTextureSettings("Android");
            if (!android.overridden || android.format != TextureImporterFormat.ASTC_6x6 || android.maxTextureSize != 1024)
            {
                android.overridden = true;
                android.maxTextureSize = 1024;
                android.format = TextureImporterFormat.ASTC_6x6;
                ti.SetPlatformTextureSettings(android);
                dirty = true;
            }
            if (dirty) ti.SaveAndReimport();
        }

        /// <summary>Hoạ tiết nền lặp (dùng với RawImage + uvRect để lặp và trôi). Thiếu file → LogError, trả null.</summary>
        internal static Texture2D Pattern(string who)
        {
            if (!(AssetImporter.GetAtPath(PatternPath) is TextureImporter ti))
            {
                Debug.LogError($"[{who}] Không có hoạ tiết nền {PatternPath}.");
                return null;
            }
            if (ti.textureType != TextureImporterType.Default || ti.wrapMode != TextureWrapMode.Repeat || ti.mipmapEnabled
                || ti.textureCompression != TextureImporterCompression.Uncompressed || !ti.alphaIsTransparency)
            {
                ti.textureType = TextureImporterType.Default;
                ti.wrapMode = TextureWrapMode.Repeat;
                ti.mipmapEnabled = false;
                ti.alphaIsTransparency = true;
                ti.filterMode = FilterMode.Bilinear;
                ti.textureCompression = TextureImporterCompression.Uncompressed;
                ti.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(PatternPath);
        }

        internal const string IconCopyDir = "Assets/Sprites/UI/Tutorial/IntroIcons/";

        /// <summary>
        /// Bản sao icon đã CẮT SÁT phần trong suốt quanh hình (Assets/Sprites/UI/Tutorial/IntroIcons/&lt;tên&gt;.png) cho bảng mở đầu
        /// màn: mockup dùng ảnh cắt sát (vd biển cảnh báo 96×86), còn icon của dự án chừa lề trong suốt 13–39 % nên trong ô 40 trông
        /// nhỏ hơn mockup ~20 % (soát ảnh 08/12/2026). Ảnh gốc không đổi. Chỉ tạo lại khi chưa có hoặc ảnh gốc mới hơn.
        /// Thiếu ảnh gốc / không đọc được → LogError, trả null.
        /// </summary>
        internal static Sprite TrimmedIcon(string srcPath, string who)
        {
            if (!File.Exists(srcPath))
            {
                Debug.LogError($"[{who}] Không có icon {srcPath} (bảng mở đầu màn).");
                return null;
            }
            Directory.CreateDirectory(IconCopyDir);
            string dst = IconCopyDir + Path.GetFileName(srcPath);
            if (!File.Exists(dst) || File.GetLastWriteTimeUtc(srcPath) > File.GetLastWriteTimeUtc(dst))
            {
                var src = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                if (!src.LoadImage(File.ReadAllBytes(srcPath)))
                {
                    Object.DestroyImmediate(src);
                    Debug.LogError($"[{who}] Không đọc được ảnh {srcPath}.");
                    return null;
                }
                var px = src.GetPixels32();
                int w = src.width, h = src.height, x0 = w, y0 = h, x1 = -1, y1 = -1;
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                        if (px[y * w + x].a > 10)
                        {
                            if (x < x0) x0 = x;
                            if (x > x1) x1 = x;
                            if (y < y0) y0 = y;
                            if (y > y1) y1 = y;
                        }
                if (x1 < 0)
                {
                    Object.DestroyImmediate(src);
                    Debug.LogError($"[{who}] Icon {srcPath} trong suốt hoàn toàn.");
                    return null;
                }
                // Chừa 1 px trong suốt quanh hình để lọc ảnh (bilinear) không kéo màu mép.
                x0 = Mathf.Max(0, x0 - 1); y0 = Mathf.Max(0, y0 - 1);
                x1 = Mathf.Min(w - 1, x1 + 1); y1 = Mathf.Min(h - 1, y1 + 1);
                int cw = x1 - x0 + 1, ch = y1 - y0 + 1;
                var dstTex = new Texture2D(cw, ch, TextureFormat.RGBA32, false);
                dstTex.SetPixels(src.GetPixels(x0, y0, cw, ch));
                dstTex.Apply();
                File.WriteAllBytes(dst, dstTex.EncodeToPNG());
                Object.DestroyImmediate(src);
                Object.DestroyImmediate(dstTex);
                AssetDatabase.ImportAsset(dst, ImportAssetOptions.ForceSynchronousImport);
            }
            if (AssetImporter.GetAtPath(dst) is TextureImporter ti
                && (ti.textureType != TextureImporterType.Sprite || ti.spriteImportMode != SpriteImportMode.Single || ti.mipmapEnabled
                    || !ti.alphaIsTransparency || ti.maxTextureSize != 256 || ti.textureCompression != TextureImporterCompression.CompressedHQ))
            {
                ti.textureType = TextureImporterType.Sprite;
                ti.spriteImportMode = SpriteImportMode.Single;
                ti.mipmapEnabled = false;
                ti.alphaIsTransparency = true;
                ti.filterMode = FilterMode.Bilinear;
                ti.maxTextureSize = 256;
                ti.textureCompression = TextureImporterCompression.CompressedHQ;
                ti.SaveAndReimport();
            }
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(dst);
            if (sprite == null) Debug.LogError($"[{who}] Không tạo được bản icon cắt sát {dst}.");
            return sprite;
        }
    }
}
