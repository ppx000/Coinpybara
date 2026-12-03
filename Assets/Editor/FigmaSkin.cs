using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Coinpybara.EditorTools
{
    /// <summary>
    /// Vẽ lại hình của bộ Figma "Coinpybara Gameplay UI" thành PNG: chữ nhật bo góc / hình tròn với gradient dọc,
    /// viền (trong / giữa / ngoài), bóng đổ, bóng trong — theo đúng số trong spec JSON của gói
    /// bàn giao (figma/spec). Ảnh component trong gói dính sẵn chữ mẫu nên không dùng thẳng được.
    ///
    /// Ảnh vẽ gấp <see cref="Scale"/> lần cỡ thiết kế; Image dùng pixelsPerUnitMultiplier = Scale. Bóng nằm ngoài
    /// hình nên ảnh to hơn hình một khoảng lề (<see cref="Baked.pad"/>); <see cref="Place"/> nới Image ra đúng
    /// chừng đó để mép hình khớp ô thiết kế. Thông số không đổi thì không vẽ lại (băm lưu ở userData của importer).
    /// </summary>
    internal static class FigmaSkin
    {
        internal const string DefaultOutDir = "Assets/Sprites/UI/Gameplay/Generated";
        internal const float Scale = 2f;

        /// <summary>
        /// Số thực → chuỗi KHÔNG phụ thuộc ngôn ngữ máy. Băm lưu ở userData PNG.meta được tính từ chuỗi mô tả hình;
        /// nếu dùng float.ToString() mặc định thì máy dùng dấu phẩy thập phân (vi-VN) ra "0,5" còn máy en-US ra "0.5"
        /// → băm lệch nhau → mỗi lần đổi máy là vẽ lại ảnh và sửa .meta hàng loạt (lỗi K5).
        /// </summary>
        internal static string F(float v) => v.ToString(CultureInfo.InvariantCulture);

        /// <summary>Thư mục ghi ảnh. Builder khác (Cửa hàng) đổi tạm bằng <c>using (FigmaSkin.Output(dir))</c>.</summary>
        internal static string OutDir { get; private set; } = DefaultOutDir;

        internal static System.IDisposable Output(string dir)
        {
            var restore = new RestoreDir(OutDir);
            OutDir = dir;
            return restore;
        }

        private sealed class RestoreDir : System.IDisposable
        {
            private readonly string prev;
            public RestoreDir(string prev) { this.prev = prev; }
            public void Dispose() => OutDir = prev;
        }

        // ============================================================
        //  MÔ TẢ HÌNH
        // ============================================================

        internal sealed class Grad
        {
            public readonly float[] pos;
            public readonly Color[] col;
            public Grad(float[] pos, Color[] col) { this.pos = pos; this.col = col; }

            public Color At(float t)
            {
                if (t <= pos[0]) return col[0];
                for (int i = 1; i < pos.Length; i++)
                    if (t <= pos[i]) return Color.Lerp(col[i - 1], col[i], Mathf.InverseLerp(pos[i - 1], pos[i], t));
                return col[col.Length - 1];
            }

            public override string ToString()
            {
                var sb = new StringBuilder();
                for (int i = 0; i < pos.Length; i++) sb.Append(pos[i].ToString("0.###", CultureInfo.InvariantCulture)).Append(ColorUtility.ToHtmlStringRGBA(col[i]));
                return sb.ToString();
            }
        }

        internal static Color Hex(string hex, float a = 1f)
        {
            ColorUtility.TryParseHtmlString(hex.StartsWith("#") ? hex : "#" + hex, out var c);
            c.a *= a;
            return c;
        }

        internal static Grad Solid(string hex, float a = 1f) => new Grad(new[] { 0f }, new[] { Hex(hex, a) });

        /// <summary>Gradient dọc trên → dưới: V("#FFF", 0, "#000", 1) hoặc V("#A","#B") chia đều.</summary>
        internal static Grad V(params object[] args)
        {
            var pos = new List<float>();
            var col = new List<Color>();
            bool explicitPos = args.Length >= 2 && args[1] is float;
            if (explicitPos)
                for (int i = 0; i + 1 < args.Length; i += 2) { col.Add(Hex((string)args[i])); pos.Add((float)args[i + 1]); }
            else
                for (int i = 0; i < args.Length; i++) { col.Add(Hex((string)args[i])); pos.Add(args.Length == 1 ? 0f : i / (float)(args.Length - 1)); }
            return new Grad(pos.ToArray(), col.ToArray());
        }

        internal static Grad Alpha(Grad g, float a)
        {
            var c = (Color[])g.col.Clone();
            for (int i = 0; i < c.Length; i++) c[i].a *= a;
            return new Grad(g.pos, c);
        }

        internal enum Align { Inside, Center, Outside }

        internal sealed class Fx
        {
            public bool inner;
            public Color color;
            public Vector2 offset;
            public float blur, spread;
            public override string ToString() => $"{(inner ? 'i' : 'd')}{ColorUtility.ToHtmlStringRGBA(color)}{offset}{F(blur)}{F(spread)}";
        }

        internal static Fx Drop(string hex, float a, float ox, float oy, float blur, float spread = 0f)
            => new Fx { color = Hex(hex, a), offset = new Vector2(ox, oy), blur = blur, spread = spread };

        internal static Fx Inner(string hex, float a, float ox, float oy, float blur)
            => new Fx { inner = true, color = Hex(hex, a), offset = new Vector2(ox, oy), blur = blur };

        /// <summary>Một lớp hình. Toạ độ theo góc trên-trái của hình chính, đơn vị px thiết kế, y hướng xuống.</summary>
        internal sealed class Layer
        {
            public Rect rect;
            public float radius;
            public bool circle;
            public Grad fill;
            public Grad stroke;
            public float strokeW;
            public Align align = Align.Inside;
            public Fx[] fx = new Fx[0];

            /// <summary>Hình ellipse nội tiếp rect (Figma Ellipse không tròn đều).</summary>
            public bool ellipse;
            /// <summary>Cắt lớp theo chữ nhật bo góc này (Figma: cha có Clip content / overflow-clip).</summary>
            public bool hasClip;
            public Rect clipRect;
            public float clipRadius;
            /// <summary>Gradient toả tròn từ tâm rect (bán kính = nửa rộng, nửa cao), vẽ đè lên phần tô.</summary>
            public Grad radial;
            /// <summary>Nét vẽ bo đầu (icon SVG stroke-linecap round): các đường gấp khúc, toạ độ px thiết kế.</summary>
            public Vector2[][] lines;
            public float lineW;
            /// <summary>Phần tô chạy chéo 135° (CSS linear-gradient(135deg…)): góc trên-trái → góc dưới-phải.</summary>
            public bool diagonal;
            /// <summary>Phần tô chạy ngang trái → phải (CSS linear-gradient(90deg…)).</summary>
            public bool horizontal;

            public override string ToString()
            {
                var sb = new StringBuilder();
                sb.Append(rect).Append(F(radius)).Append(circle).Append(fill).Append('|').Append(stroke).Append(F(strokeW))
                  .Append(align);
                foreach (var f in fx) sb.Append(f);
                // Chỉ ghi phần mới khi có dùng, để băm của ảnh cũ không đổi (khỏi vẽ lại cả bộ ván đấu).
                if (ellipse) sb.Append("|E");
                if (hasClip) sb.Append("|C").Append(clipRect).Append(F(clipRadius));
                if (radial != null) sb.Append("|R").Append(radial);
                if (diagonal) sb.Append("|D");
                if (horizontal) sb.Append("|H");
                if (lines != null)
                {
                    sb.Append("|L").Append(F(lineW));
                    foreach (var pl in lines) { sb.Append(';'); foreach (var p in pl) sb.Append(p); }
                }
                return sb.ToString();
            }
        }

        internal static Layer RR(float x, float y, float w, float h, float r, Grad fill,
                                 Grad stroke = null, float strokeW = 0f, Align align = Align.Inside, params Fx[] fx)
            => new Layer { rect = new Rect(x, y, w, h), radius = r, fill = fill, stroke = stroke, strokeW = strokeW, align = align, fx = fx };

        internal static Layer Circle(float x, float y, float d, Grad fill, Grad stroke = null, float strokeW = 0f,
                                     Align align = Align.Inside, params Fx[] fx)
            => new Layer { rect = new Rect(x, y, d, d), radius = d * 0.5f, circle = true, fill = fill, stroke = stroke,
                           strokeW = strokeW, align = align, fx = fx };

        internal static Layer Ellipse(float x, float y, float w, float h, Grad fill, params Fx[] fx)
            => new Layer { rect = new Rect(x, y, w, h), radius = Mathf.Min(w, h) * 0.5f, ellipse = true, fill = fill, fx = fx };

        /// <summary>
        /// Nét vẽ bo tròn hai đầu, dày <paramref name="width"/>, tô màu <paramref name="color"/> — chép từ path SVG
        /// của icon Figma (M x y L x y …). Mỗi mảng là một đường gấp khúc.
        /// </summary>
        internal static Layer Lines(float width, Grad color, params Vector2[][] polylines)
        {
            float x0 = float.MaxValue, y0 = float.MaxValue, x1 = float.MinValue, y1 = float.MinValue;
            foreach (var pl in polylines)
                foreach (var p in pl)
                {
                    x0 = Mathf.Min(x0, p.x); y0 = Mathf.Min(y0, p.y);
                    x1 = Mathf.Max(x1, p.x); y1 = Mathf.Max(y1, p.y);
                }
            float h = width * 0.5f;
            return new Layer
            {
                rect = Rect.MinMaxRect(x0 - h, y0 - h, x1 + h, y1 + h),
                lines = polylines, lineW = width, fill = color,
            };
        }

        /// <summary>Cắt lớp theo chữ nhật bo góc (toạ độ như rect của lớp).</summary>
        internal static Layer Clip(this Layer l, float x, float y, float w, float h, float r)
        {
            l.hasClip = true;
            l.clipRect = new Rect(x, y, w, h);
            l.clipRadius = r;
            return l;
        }

        /// <summary>Thêm gradient toả tròn từ tâm (Figma radial: tâm giữa hình, bán kính nửa rộng × nửa cao).</summary>
        internal static Layer WithRadial(this Layer l, Grad radial)
        {
            l.radial = radial;
            return l;
        }

        /// <summary>Phần tô chạy chéo 135° thay cho dọc (thẻ hồ sơ pop-up Cài đặt).</summary>
        internal static Layer Diagonal(this Layer l)
        {
            l.diagonal = true;
            return l;
        }

        /// <summary>Phần tô chạy ngang trái → phải thay cho dọc (thanh trượt pop-up Cài đặt).</summary>
        internal static Layer Horizontal(this Layer l)
        {
            l.horizontal = true;
            return l;
        }

        /// <summary>Gradient theo vị trí 0..1: G(0f, "#FFF", 0.5f, 1f, "#000", 0f) — (vị trí, màu, alpha) lặp lại.</summary>
        internal static Grad G(params object[] posHexAlpha)
        {
            var pos = new List<float>();
            var col = new List<Color>();
            for (int i = 0; i + 2 < posHexAlpha.Length; i += 3)
            {
                pos.Add(System.Convert.ToSingle(posHexAlpha[i]));
                col.Add(Hex((string)posHexAlpha[i + 1], System.Convert.ToSingle(posHexAlpha[i + 2])));
            }
            return new Grad(pos.ToArray(), col.ToArray());
        }

        internal enum Slice { None, Horizontal, Full }

        internal sealed class Baked
        {
            public Sprite sprite;
            public Vector4 pad;   // trái, dưới, phải, trên — px thiết kế
            public Slice slice;
        }

        // ============================================================
        //  NƯỚNG ẢNH
        // ============================================================

        /// <summary>
        /// Vẽ hình cỡ w×h (px thiết kế) từ các lớp (lớp đầu nằm dưới cùng) ra {OutDir}/{name}.png.
        /// slice: Horizontal = chỉ cắt 9 mảnh theo chiều ngang (gradient dọc giữ nguyên, Image phải cao đúng h);
        /// Full = cắt cả 4 phía; None = ảnh đơn.
        /// </summary>
        internal static Baked Bake(string name, float w, float h, Slice slice, params Layer[] layers)
        {
            Directory.CreateDirectory(OutDir);
            string path = $"{OutDir}/{name}.png";

            var pad = ComputePad(w, h, layers);
            int tw = Mathf.CeilToInt((w + pad.x + pad.z) * Scale);
            int th = Mathf.CeilToInt((h + pad.y + pad.w) * Scale);

            float maxR = 0f;
            foreach (var l in layers)
            {
                maxR = Mathf.Max(maxR, l.radius + (l.align == Align.Outside ? l.strokeW : 0f));
                if (l.hasClip) maxR = Mathf.Max(maxR, l.clipRadius);
            }
            Vector4 border = Vector4.zero;
            if (slice != Slice.None)
            {
                float bx = Mathf.Min((pad.x + maxR + 2f) * Scale, tw * 0.5f - 1f);
                float bz = Mathf.Min((pad.z + maxR + 2f) * Scale, tw * 0.5f - 1f);
                border.x = Mathf.Floor(bx); border.z = Mathf.Floor(bz);
                if (slice == Slice.Full)
                {
                    border.y = Mathf.Floor(Mathf.Min((pad.y + maxR + 2f) * Scale, th * 0.5f - 1f));
                    border.w = Mathf.Floor(Mathf.Min((pad.w + maxR + 2f) * Scale, th * 0.5f - 1f));
                }
            }

            // v4 (24/11/2026): bóng dưới phần tô đặc không còn bị trừ ở mép → vẽ lại mọi ảnh khi chạy lại builder.
            var key = new StringBuilder($"v4|{F(w)}|{F(h)}|{slice}|");
            foreach (var l in layers) key.Append(l).Append(';');
            string hash = Hash128.Compute(key.ToString()).ToString();

            var ti = AssetImporter.GetAtPath(path) as TextureImporter;
            bool dirty = false;
            if (ti == null || ti.userData != hash || !File.Exists(path))
            {
                var px = Render(w, h, pad, tw, th, layers);
                var tex = new Texture2D(tw, th, TextureFormat.RGBA32, false);
                tex.SetPixels32(px);
                tex.Apply();
                File.WriteAllBytes(path, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
                ti = (TextureImporter)AssetImporter.GetAtPath(path);
                ti.userData = hash;
                dirty = true;
            }

            // Ảnh UI không nén: nén làm vỡ mép bo góc và dải chuyển sắc (như UIKit).
            if (ti.textureType != TextureImporterType.Sprite || ti.spriteBorder != border || ti.mipmapEnabled
                || ti.textureCompression != TextureImporterCompression.Uncompressed || ti.maxTextureSize < 4096)
            {
                ti.textureType = TextureImporterType.Sprite;
                ti.spriteImportMode = SpriteImportMode.Single;
                ti.alphaIsTransparency = true;
                ti.mipmapEnabled = false;
                ti.wrapMode = TextureWrapMode.Clamp;
                ti.textureCompression = TextureImporterCompression.Uncompressed;
                ti.maxTextureSize = 4096;
                ti.spriteBorder = border;
                dirty = true;
            }
            if (dirty) ti.SaveAndReimport();

            return new Baked { sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path), pad = pad, slice = slice };
        }

        /// <summary>
        /// Mảnh góc của lỗ khoét bo tròn (HoleMask): ô vuông r×r trắng, khuyết một phần tư hình tròn tâm ở góc
        /// dưới-phải — vẽ cho góc trên-trái của lỗ, ba góc kia xoay. Nhuộm màu lớp phủ lúc dựng.
        /// </summary>
        internal static Baked BakeHoleCorner(string name, float r)
        {
            int n = Mathf.CeilToInt(r * Scale);
            return BakePixels(name, n, n, $"corner|{F(r)}", (x, y) =>
            {
                // y ảnh đếm từ dưới lên: tâm cung ở (n, 0) theo toạ độ ảnh = góc dưới-phải.
                float dx = n - (x + 0.5f), dy = (y + 0.5f);
                float d = Mathf.Sqrt(dx * dx + dy * dy) - n;   // > 0 = ngoài cung = phần tối
                return new Color(1f, 1f, 1f, Mathf.Clamp01(0.5f + d));
            });
        }

        /// <summary>Quầng sáng tròn (Figma "Ánh sáng sân khấu"): trắng, đậm ở tâm, mờ hết ở mép. Nhuộm màu lúc dựng.</summary>
        internal static Baked BakeRadial(string name, int size = 256)
        {
            return BakePixels(name, size, size, $"radial|{size}", (x, y) =>
            {
                float u = (x + 0.5f) / size * 2f - 1f, v = (y + 0.5f) / size * 2f - 1f;
                float t = Mathf.Clamp01(1f - Mathf.Sqrt(u * u + v * v));
                return new Color(1f, 1f, 1f, t * t * (3f - 2f * t));
            });
        }

        /// <summary>Dải gradient dọc 8×h (lớp phủ cả màn hình) — Image kéo giãn thoải mái.</summary>
        internal static Baked BakeVGradient(string name, Grad g, int h = 256)
        {
            return BakePixels(name, 8, h, $"vgrad|{g}|{h}", (x, y) => g.At(1f - (y + 0.5f) / h));
        }

        /// <summary>Ảnh tự vẽ từng điểm ảnh tw×th (y đếm từ dưới lên), không 9-slice. key đổi thì vẽ lại.</summary>
        internal static Baked BakePixels(string name, int tw, int th, string key, System.Func<int, int, Color> f)
        {
            Directory.CreateDirectory(OutDir);
            string path = $"{OutDir}/{name}.png";
            string hash = Hash128.Compute("px|" + key).ToString();
            var ti = AssetImporter.GetAtPath(path) as TextureImporter;
            bool dirty = false;
            if (ti == null || ti.userData != hash || !File.Exists(path))
            {
                var px = new Color32[tw * th];
                for (int y = 0; y < th; y++)
                    for (int x = 0; x < tw; x++)
                        px[y * tw + x] = f(x, y);
                var tex = new Texture2D(tw, th, TextureFormat.RGBA32, false);
                tex.SetPixels32(px);
                tex.Apply();
                File.WriteAllBytes(path, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
                ti = (TextureImporter)AssetImporter.GetAtPath(path);
                ti.userData = hash;
                dirty = true;
            }
            if (ti.textureType != TextureImporterType.Sprite || ti.mipmapEnabled
                || ti.textureCompression != TextureImporterCompression.Uncompressed)
            {
                ti.textureType = TextureImporterType.Sprite;
                ti.spriteImportMode = SpriteImportMode.Single;
                ti.alphaIsTransparency = true;
                ti.mipmapEnabled = false;
                ti.wrapMode = TextureWrapMode.Clamp;
                ti.textureCompression = TextureImporterCompression.Uncompressed;
                ti.spriteBorder = Vector4.zero;
                dirty = true;
            }
            if (dirty) ti.SaveAndReimport();
            return new Baked { sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path), pad = Vector4.zero, slice = Slice.None };
        }

        private static Vector4 ComputePad(float w, float h, Layer[] layers)
        {
            float l = 1f, b = 1f, r = 1f, t = 1f;   // 1 px cho viền khử răng cưa
            foreach (var L in layers)
            {
                float grow = (L.align == Align.Outside ? L.strokeW : L.align == Align.Center ? L.strokeW * 0.5f : 0f) + 1f;
                l = Mathf.Max(l, -L.rect.xMin + grow);
                t = Mathf.Max(t, -L.rect.yMin + grow);
                r = Mathf.Max(r, L.rect.xMax - w + grow);
                b = Mathf.Max(b, L.rect.yMax - h + grow);
                foreach (var f in L.fx)
                {
                    if (f.inner) continue;
                    float e = f.blur + f.spread + grow;
                    l = Mathf.Max(l, -L.rect.xMin + e - f.offset.x);
                    r = Mathf.Max(r, L.rect.xMax - w + e + f.offset.x);
                    t = Mathf.Max(t, -L.rect.yMin + e - f.offset.y);
                    b = Mathf.Max(b, L.rect.yMax - h + e + f.offset.y);
                }
            }
            return new Vector4(Mathf.Ceil(l), Mathf.Ceil(b), Mathf.Ceil(r), Mathf.Ceil(t));
        }

        private static Color32[] Render(float w, float h, Vector4 pad, int tw, int th, Layer[] layers)
        {
            var px = new Color32[tw * th];
            for (int y = 0; y < th; y++)
            {
                // Texture đếm y từ dưới lên, thiết kế đếm từ trên xuống.
                float dy = (th - 1 - y + 0.5f) / Scale - pad.w;
                for (int x = 0; x < tw; x++)
                {
                    float dx = (x + 0.5f) / Scale - pad.x;
                    var acc = new Color(0f, 0f, 0f, 0f);
                    foreach (var L in layers) acc = Composite(L, dx, dy, acc);
                    px[y * tw + x] = acc;
                }
            }
            return px;
        }

        private static Color Composite(Layer L, float x, float y, Color dst)
        {
            if (!L.hasClip) return CompositeRaw(L, x, y, dst);
            float clip = Cov(RRSdf(L.clipRect, L.clipRadius, x, y));
            if (clip <= 0f) return dst;
            var src = CompositeRaw(L, x, y, dst);
            return clip >= 1f ? src : Color.Lerp(dst, src, clip);
        }

        private static Color CompositeRaw(Layer L, float x, float y, Color dst)
        {
            float d = Sdf(L, x, y);
            float covShape = Cov(d);
            float t = L.diagonal
                // 135°: đường gradient dài (w + h)/√2, toạ độ chiếu = (dx + dy)/(w + h).
                ? Mathf.Clamp01((x - L.rect.xMin + y - L.rect.yMin) / Mathf.Max(0.001f, L.rect.width + L.rect.height))
                : L.horizontal ? Mathf.Clamp01((x - L.rect.xMin) / Mathf.Max(0.001f, L.rect.width))
                : Mathf.Clamp01((y - L.rect.yMin) / Mathf.Max(0.001f, L.rect.height));

            // Bóng đổ nằm dưới hình; như Figma, không lộ ra dưới phần tô.
            // Phần tô ĐẶC: để bóng nằm trọn bên dưới (phần tô tự che). Trừ bóng theo (1 − độ phủ) ở đây làm mép khử
            // răng cưa chỉ còn phủ ~75% → hở một đường sáng giữa mặt nút và "độ dày" (user báo khắp các màn, 24/11/2026).
            // Phần tô trong suốt thì vẫn trừ, để bóng không lộ qua lớp tô.
            bool solidFill = L.fill != null && L.fill.At(t).a >= 0.999f;
            foreach (var f in L.fx)
            {
                if (f.inner) continue;
                float ds = SourceSdf(L, x - f.offset.x, y - f.offset.y) - f.spread;
                float mask = solidFill ? 1f : L.fill != null ? 1f - covShape : 1f - StrokeCov(L, d);
                float a = f.color.a * Blur(ds, f.blur) * mask;
                dst = Over(new Color(f.color.r, f.color.g, f.color.b, a), dst);
            }

            if (L.fill != null)
            {
                var c = L.fill.At(t);
                c.a *= covShape;
                dst = Over(c, dst);
            }

            if (L.radial != null)
            {
                float u = (x - L.rect.center.x) / Mathf.Max(0.001f, L.rect.width * 0.5f);
                float v = (y - L.rect.center.y) / Mathf.Max(0.001f, L.rect.height * 0.5f);
                var c = L.radial.At(Mathf.Sqrt(u * u + v * v));
                c.a *= covShape;
                dst = Over(c, dst);
            }

            foreach (var f in L.fx)
            {
                if (!f.inner) continue;
                float ds = Sdf(L, x - f.offset.x, y - f.offset.y) + f.spread;
                float a = f.color.a * covShape * (1f - Blur(ds, f.blur));
                dst = Over(new Color(f.color.r, f.color.g, f.color.b, a), dst);
            }

            if (L.stroke != null && L.strokeW > 0f)
            {
                float a = StrokeCov(L, d);
                if (a > 0f)
                {
                    var c = L.stroke.At(t);
                    c.a *= a;
                    dst = Over(c, dst);
                }
            }
            return dst;
        }

        /// <summary>Khoảng cách có dấu tới mép hình (âm = bên trong), px thiết kế.</summary>
        private static float Sdf(Layer L, float x, float y)
        {
            if (L.lines != null) return LinesSdf(L, x, y);
            float cx = L.rect.center.x, cy = L.rect.center.y;
            if (L.circle) return new Vector2(x - cx, y - cy).magnitude - L.rect.width * 0.5f;
            if (L.ellipse) return EllipseSdf(L.rect, x, y);
            return RRSdf(L.rect, L.radius, x, y);
        }

        private static float RRSdf(Rect rect, float radius, float x, float y)
        {
            float cx = rect.center.x, cy = rect.center.y;
            float hx = rect.width * 0.5f, hy = rect.height * 0.5f;
            float r = Mathf.Min(radius, Mathf.Min(hx, hy));
            float qx = Mathf.Abs(x - cx) - (hx - r), qy = Mathf.Abs(y - cy) - (hy - r);
            float outside = new Vector2(Mathf.Max(qx, 0f), Mathf.Max(qy, 0f)).magnitude;
            return outside + Mathf.Min(Mathf.Max(qx, qy), 0f) - r;
        }

        /// <summary>Khoảng cách gần đúng tới mép ellipse: f / |∇f| với f = (x/rx)² + (y/ry)² − 1 — đúng sát mép, đủ cho khử răng cưa.</summary>
        private static float EllipseSdf(Rect rect, float x, float y)
        {
            float rx = rect.width * 0.5f, ry = rect.height * 0.5f;
            float px = x - rect.center.x, py = y - rect.center.y;
            float f = px * px / (rx * rx) + py * py / (ry * ry) - 1f;
            float gx = 2f * px / (rx * rx), gy = 2f * py / (ry * ry);
            float g = Mathf.Sqrt(gx * gx + gy * gy);
            return g < 1e-5f ? -Mathf.Min(rx, ry) : f / g;
        }

        private static float LinesSdf(Layer L, float x, float y)
        {
            var p = new Vector2(x, y);
            float best = float.MaxValue;
            foreach (var pl in L.lines)
                for (int i = 0; i + 1 < pl.Length; i++)
                {
                    Vector2 a = pl[i], ab = pl[i + 1] - a;
                    float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(1e-6f, ab.sqrMagnitude));
                    best = Mathf.Min(best, (p - (a + ab * t)).magnitude);
                }
            return best - L.lineW * 0.5f;
        }

        /// <summary>Hình làm nguồn bóng: phần tô nếu có, không thì chính dải viền.</summary>
        private static float SourceSdf(Layer L, float x, float y)
        {
            float d = Sdf(L, x, y);
            if (L.fill != null || L.stroke == null) return d;
            StrokeBand(L, out float lo, out float hi);
            return Mathf.Max(d - hi, lo - d);
        }

        private static void StrokeBand(Layer L, out float lo, out float hi)
        {
            switch (L.align)
            {
                case Align.Center:  lo = -L.strokeW * 0.5f; hi = L.strokeW * 0.5f; break;
                case Align.Outside: lo = 0f; hi = L.strokeW; break;
                default:            lo = -L.strokeW; hi = 0f; break;
            }
        }

        private static float StrokeCov(Layer L, float d)
        {
            if (L.stroke == null || L.strokeW <= 0f) return 0f;
            StrokeBand(L, out float lo, out float hi);
            return Mathf.Clamp01(Cov(d - hi) - Cov(d - lo));
        }

        /// <summary>Độ phủ khử răng cưa từ khoảng cách (px thiết kế), tính theo px ảnh.</summary>
        private static float Cov(float d) => Mathf.Clamp01(0.5f - d * Scale);

        /// <summary>Độ phủ của hình bị làm mờ bán kính r (xấp xỉ Gauss bằng smoothstep ±r).</summary>
        private static float Blur(float d, float r)
        {
            if (r <= 0.01f) return Cov(d);
            float k = Mathf.Clamp01((d + r) / (2f * r));
            return 1f - k * k * (3f - 2f * k);
        }

        private static Color Over(Color src, Color dst)
        {
            float a = src.a + dst.a * (1f - src.a);
            if (a <= 0.00001f) return new Color(0f, 0f, 0f, 0f);
            var c = (src * src.a + dst * dst.a * (1f - src.a)) / a;
            c.a = a;
            return c;
        }

        // ============================================================
        //  ĐẶT ẢNH VÀO UI
        // ============================================================

        /// <summary>
        /// Gắn ảnh vào Image và nới rect ra đúng phần lề bóng, để mép HÌNH khớp với rect thiết kế của
        /// <paramref name="frame"/> (Image là con, căn theo frame). Trả về Image.
        /// </summary>
        internal static Image Place(RectTransform frame, Baked b, string name = "Bg", bool raycast = false)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            Undo.RegisterCreatedObjectUndo(go, "Tạo " + name);
            // Thứ tự vẽ theo thứ tự dựng: gọi Place trước các con khác thì ảnh nằm dưới cùng.
            var rt = (RectTransform)go.transform;
            rt.SetParent(frame, false);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = new Vector2(-b.pad.x, -b.pad.y);
            rt.offsetMax = new Vector2(b.pad.z, b.pad.w);
            var img = go.GetComponent<Image>();
            Apply(img, b);
            img.raycastTarget = raycast;
            return img;
        }

        /// <summary>Gắn ảnh vào một Image có sẵn (không nới rect).</summary>
        internal static void Apply(Image img, Baked b)
        {
            img.sprite = b.sprite;
            img.type = b.slice == Slice.None ? Image.Type.Simple : Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = Scale;
            img.preserveAspect = false;
            img.color = Color.white;
        }
    }
}
