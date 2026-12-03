using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Coinpybara.UI;
using static Coinpybara.EditorTools.FigmaSkin;
using GS = Coinpybara.EditorTools.GameplaySkin;
using SB = Coinpybara.EditorTools.ShopBuilder;
using SP = Coinpybara.EditorTools.SettingsPopupBuilder;

namespace Coinpybara.EditorTools
{
    /// <summary>
    /// Hàm dựng dùng chung cho giao diện chơi online (OnlineBuilder, LobbyBuilder) — theo bảng màu / cỡ của
    /// Docs/HANDOFF_Coinpybara_ChoiOnline_v2.md mục 4. Toạ độ là toạ độ mockup .dc.html (khung 2145×965, gốc trên-trái).
    /// Mọi hình nướng vào <see cref="OutDir"/>.
    /// </summary>
    internal static class OnlineKit
    {
        internal const string OutDir = "Assets/Sprites/UI/Online/Generated";
        internal const float W = 2145f, H = 965f;

        internal static readonly Color Navy = Hex("#1E3A5F");
        internal static readonly Color White = Color.white;
        internal static readonly Color Ink = Hex("#3B5677");
        internal static readonly Color Gold = Hex("#FFD54A");

        // ---------- Bảng màu nút (mục 4): trên, giữa, dưới, viền/độ dày ----------
        internal enum Kind { Orange, Green, Blue, Gray, Purple, Pink, Done }

        private static string[] Pal(Kind k)
        {
            switch (k)
            {
                case Kind.Orange: return new[] { "#FFD27A", "#FF9F2E", "#F28A12", "#C96A0C" };
                case Kind.Green:  return new[] { "#C4F5DF", "#7EE0B5", "#4FC896", "#2F9C6C" };
                case Kind.Blue:   return new[] { "#A9DEFF", "#6EC6FF", "#3FA9F0", "#2A7FC0" };
                case Kind.Gray:   return new[] { "#F4F7FB", "#DCE4EE", "#C9D4E2", "#8C9BB0" };
                case Kind.Purple: return new[] { "#E2D4FF", "#B58CFF", "#9A6CF2", "#8A62E0" };
                case Kind.Pink:   return new[] { "#FFC2CE", "#FF8FA3", "#F06A84", "#C2405E" };
                default:          return new[] { "#EEF2F6", "#E2E9F0", "#D5DEE8", "#A9BCD0" };   // nút đã bấm / khoá
            }
        }

        /// <summary>Nút gradient 3 điểm, viền 4, độ dày đặc <paramref name="dy"/> nằm dưới mặt (SettingsPopupBuilder.Raised).</summary>
        internal static Baked Btn(Kind k, float h, float r, float dy)
        {
            var p = Pal(k);
            return SP.Btn($"On{k}_{h}_{r}_{dy}", p[0], p[1], p[2], p[3], h, r, dy);
        }

        /// <summary>Nút nền trắng, viền 4 màu, độ dày đặc cùng màu (NHẬP MÃ BẠN BÈ, DÁN MÃ…).</summary>
        internal static Baked WhiteBtn(string name, string border, float h, float r, float strokeW, float dy)
        {
            float w = r * 2f + 12f;
            var face = RR(0, 0, w, h, r, Solid("#FFFFFF"), Solid(border), strokeW);
            return Bake(name, w, h, Slice.Horizontal, dy > 0f ? SP.Raised(face, border, 1f, dy) : new[] { face });
        }

        /// <summary>Hộp xanh đậm (mục 4): #24477A → #1E3A5F, viền <paramref name="strokeW"/> #6EC6FF, bo <paramref name="r"/>.</summary>
        internal static Baked NavyBox(string name, float r, float strokeW, string stroke = "#6EC6FF", float shadow = 0f)
        {
            float s = r * 2f + 16f;
            var face = RR(0, 0, s, s, r, V("#24477A", "#1E3A5F"), Solid(stroke, 1f), strokeW);
            return Bake(name, s, s, Slice.Full, shadow > 0f ? SP.Raised(face, "#0A142E", 0.35f, shadow) : new[] { face });
        }

        /// <summary>Viên xanh đậm cao <paramref name="h"/> (cắt ngang).</summary>
        internal static Baked NavyPill(string name, float h, string stroke = null, float strokeA = 1f, float strokeW = 0f, float shadow = 0f, float shadowA = 0.35f)
        {
            float r = h * 0.5f, w = h + 12f;
            var face = RR(0, 0, w, h, r, V("#24477A", "#1E3A5F"), stroke != null ? Solid(stroke, strokeA) : null, strokeW);
            return Bake(name, w, h, Slice.Horizontal, shadow > 0f ? SP.Raised(face, "#0A142E", shadowA, shadow) : new[] { face });
        }

        // ============================================================
        //  KHUNG
        // ============================================================

        /// <summary>Canvas gốc của prefab (Screen Space Overlay 1920×1080, co 0,5 như mọi màn).</summary>
        internal static RectTransform CanvasRoot(string name, int sort)
        {
            var root = UIKit.MakeCanvasRoot(name, sort);
            root.GetComponent<Canvas>().additionalShaderChannels =
                AdditionalCanvasShaderChannels.TexCoord1 | AdditionalCanvasShaderChannels.Normal | AdditionalCanvasShaderChannels.Tangent;
            return root;
        }

        /// <summary>Khung 2145×965 giữa cha — toạ độ mockup đặt thẳng vào khung này.</summary>
        internal static RectTransform Frame(RectTransform parent, string name = "Khung")
        {
            var rt = GS.Box(parent, name, 0, 0, W, H);
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            return rt;
        }

        /// <summary>Lớp phủ tối kín cha, chạm vào là <paramref name="button"/> (null = chỉ chặn chạm).</summary>
        internal static Image Dim(RectTransform parent, float a, out Button button, bool clickable)
        {
            var dim = GS.Dim(parent, "PhuToi", Hex("#0A142E", a));
            button = null;
            if (!clickable) return dim;
            button = dim.gameObject.AddComponent<Button>();
            button.targetGraphic = dim;
            button.transition = Selectable.Transition.None;
            return dim;
        }

        /// <summary>Đổi neo của khối dựng theo toạ độ mockup (neo trên-trái, khung 2145×965) sang neo <paramref name="anchor"/>.</summary>
        internal static void Reanchor(RectTransform rt, Vector2 anchor)
        {
            var p = rt.anchoredPosition;   // tính từ góc trên-trái
            rt.anchorMin = rt.anchorMax = anchor;
            rt.anchoredPosition = new Vector2(p.x - anchor.x * W, p.y + (1f - anchor.y) * H);
        }

        // ============================================================
        //  CHỮ + NÚT
        // ============================================================

        /// <summary>Ô chữ theo toạ độ mockup. bold = font-weight 800 (Baloo 2 ExtraBold), ngược lại 700. outline = .ols (viền navy).</summary>
        internal static TextMeshProUGUI Text(RectTransform parent, string name, float x, float y, float w, float h, float size,
                                             bool bold, Color color, TextAlignmentOptions align, string text, bool outline = false)
        {
            var t = GS.FText(parent, name, x, y, w, h, size, bold, color, align, outline ? GS.NavyOutline : null, text);
            return t;
        }

        /// <summary>Dòng chữ căn giữa theo tâm <paramref name="cy"/> (ô cao 1,7 em để Baloo không bị cắt).</summary>
        internal static TextMeshProUGUI Centered(RectTransform parent, string name, float x, float cy, float w, float size,
                                                 bool bold, Color color, string text, bool outline = false)
        {
            float h = Mathf.Ceil(size * 1.7f);
            var t = Text(parent, name, x, cy - h * 0.5f, w, h, size, bold, color, TextAlignmentOptions.Center, text, outline);
            t.enableWordWrapping = false;
            return t;
        }

        /// <summary>Nút cỡ cố định: nền + chữ giữa mặt nút. ink null = chữ trắng viền navy (.ols).</summary>
        internal static Button Button(RectTransform parent, string name, float x, float y, float w, float h, Baked bg,
                                      string label, float size, Color? ink, out TextMeshProUGUI text)
        {
            var b = SB.BigButton(parent, name, x, y, w, h, bg, 10, out var content);
            text = SB.HText(content, "Chu", label, size, true, ink ?? White, ink == null ? GS.NavyOutline : null);
            return b;
        }

        /// <summary>Khối co theo chữ có nền, bấm được (SB.Hug + SettingsPopupBuilder.HugButton).</summary>
        internal static Button HugButton(RectTransform parent, string name, float x, float y, float h, Vector2 pivot, Baked bg,
                                         float padX, float spacing, out RectTransform hug, bool fit = true)
        {
            hug = SB.Hug(parent, name, x, y, h, pivot, bg, padX, padX, 0, 0, spacing, fit);
            return SP.HugButton(hug);
        }

        // ============================================================
        //  ẢNH
        // ============================================================

        /// <summary>Ảnh có sẵn trong project (builder khác đã nhập làm Sprite). Thiếu thì báo lỗi.</summary>
        internal static Sprite Existing(string path, string builder)
        {
            var s = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (s == null) Debug.LogError($"[OnlineKit] Không thấy Sprite {path} — chạy Coinpybara ▸ {builder} trước.");
            return s;
        }

        internal static Image Picture(RectTransform parent, string name, float x, float y, float w, float h, Sprite sprite)
        {
            var img = GS.IconImage(parent, name, x, y, w, h, sprite);
            img.preserveAspect = true;
            return img;
        }

        /// <summary>Icon nét từ path SVG khung 24 (mockup), vẽ trắng — tô màu bằng Image.color. Ảnh 128×128.</summary>
        internal static Sprite Stroke(string name, string path, float stroke)
        {
            const float size = 64f, k = size / 24f;
            return Bake($"OnIcon_{name}_{stroke:0.0}".Replace(',', '.'), size, size, Slice.None,
                        Lines(stroke * k, Solid("#FFFFFF"), SvgPath.Parse(path, k, Vector2.zero))).sprite;
        }

        internal const string PathSpinner = "M12 3a9 9 0 1 1-9 9";
        internal const string PathClose = "M6 6l12 12M18 6L6 18";
        internal const string PathMinus = "M6 12h12";
        internal const string PathPlus = "M6 12h12M12 6v12";
        internal const string PathInfo = "M12 3a9 9 0 1 0 0 18a9 9 0 1 0 0-18zM12 11v5M12 7.5h.01";
        internal const string PathPen = "M4 20h4L19 9l-4-4L4 16z";
        internal const string PathKeyboard = "M6 6h12a3 3 0 0 1 3 3v6a3 3 0 0 1-3 3H6a3 3 0 0 1-3-3V9a3 3 0 0 1 3-3zM7 10h.01M11 10h.01M15 10h.01M8 14h8";

        /// <summary>Vòng xoay chờ: icon nét + SpinIcon.</summary>
        internal static Image Spinner(RectTransform parent, string name, float x, float y, float size, float stroke, string color, float secondsPerTurn)
        {
            var img = GS.IconImage(parent, name, x, y, size, size, Stroke("spin", PathSpinner, stroke));
            img.color = Hex(color);
            img.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            img.rectTransform.anchoredPosition += new Vector2(size * 0.5f, -size * 0.5f);
            img.gameObject.AddComponent<SpinIcon>().secondsPerTurn = secondsPerTurn;
            return img;
        }

        /// <summary>Vòng nét đứt (CSS border dashed): đường kính <paramref name="d"/>, viền <paramref name="w"/>, nền bên trong.</summary>
        internal static Baked DashedRing(string name, float d, float w, Color stroke, Color fill)
        {
            int n = Mathf.CeilToInt(d * Scale);
            float R = n * 0.5f, band = w * Scale, mid = R - band * 0.5f;
            float dash = w * 3f * Scale, gap = w * 2f * Scale;
            float circ = 2f * Mathf.PI * mid;
            int count = Mathf.Max(4, Mathf.RoundToInt(circ / (dash + gap)));
            float period = circ / count, on = period * dash / (dash + gap);
            string key = System.FormattableString.Invariant($"dash|{d}|{w}|{ColorUtility.ToHtmlStringRGBA(stroke)}|{ColorUtility.ToHtmlStringRGBA(fill)}");
            return BakePixels(name, n, n, key, (x, y) =>
            {
                float dx = x + 0.5f - R, dy = y + 0.5f - R;
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                float outer = Mathf.Clamp01(R - r + 0.5f);
                float inner = Mathf.Clamp01(R - band - r + 0.5f);
                var c = fill;
                c.a *= inner;
                float ringCov = outer - inner;
                if (ringCov > 0f)
                {
                    float s = (Mathf.Atan2(dy, dx) + Mathf.PI) * mid;
                    float m = Mathf.Repeat(s, period);
                    float dashCov = Mathf.Clamp01(Mathf.Min(m, on - m) + 0.5f);
                    float a = ringCov * dashCov * stroke.a;
                    c = Mix(c, new Color(stroke.r, stroke.g, stroke.b, a));
                }
                return c;
            });
        }

        /// <summary>Vương miện chủ phòng (path SVG trong mockup, khung 24×19): tô #FFD54A, viền #C99A00 1,4, góc tròn.</summary>
        internal static Baked Crown(string name, float w, float h)
        {
            var pts = new[] { new Vector2(2, 17), new Vector2(1, 5), new Vector2(7, 10), new Vector2(12, 1), new Vector2(17, 10),
                              new Vector2(23, 5), new Vector2(22, 17) };
            int tw = Mathf.CeilToInt(w * Scale), th = Mathf.CeilToInt(h * Scale);
            float kx = 24f / tw, ky = 19f / th;   // điểm ảnh → toạ độ khung SVG
            var fill = Hex("#FFD54A");
            var stroke = Hex("#C99A00");
            const float sw = 1.4f;
            return BakePixels(name, tw, th, System.FormattableString.Invariant($"crown|{w}|{h}"), (x, y) =>
            {
                var p = new Vector2((x + 0.5f) * kx, (th - 1 - y + 0.5f) * ky);
                float dist = float.MaxValue;
                bool inside = false;
                for (int i = 0, j = pts.Length - 1; i < pts.Length; j = i++)
                {
                    var a = pts[i];
                    var b = pts[j];
                    if ((a.y > p.y) != (b.y > p.y) && p.x < (b.x - a.x) * (p.y - a.y) / (b.y - a.y) + a.x) inside = !inside;
                    var ab = b - a;
                    float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(1e-5f, ab.sqrMagnitude));
                    dist = Mathf.Min(dist, (a + ab * t - p).magnitude);
                }
                float px = kx;   // 1 điểm ảnh tính theo khung SVG
                var c = new Color(0, 0, 0, 0);
                if (inside) c = fill;
                float sa = Mathf.Clamp01((sw * 0.5f - dist) / px + 0.5f);
                if (!inside) c = new Color(stroke.r, stroke.g, stroke.b, sa);
                else c = Color.Lerp(fill, stroke, sa);
                return c;
            });
        }

        private static Color Mix(Color dst, Color src)
        {
            float a = src.a + dst.a * (1f - src.a);
            if (a <= 0.0001f) return new Color(0, 0, 0, 0);
            var c = (src * src.a + dst * dst.a * (1f - src.a)) / a;
            c.a = a;
            return c;
        }

        /// <summary>Bục gỗ elip (mockup podium): gradient toả từ tâm #F3C892 → #DDA46A → #C98A4E, đế #A86B35 dày 18.</summary>
        internal static Baked Podium(string name, float w, float h, bool dim)
        {
            string C(string hex) => dim ? MixGray(hex, 0.6f) : hex;
            var shadow = Ellipse(0, 18, w, h, Solid(C("#A86B35")), Drop("#0A142E", dim ? 0.12f : 0.3f, 0, 12, 30));
            var face = Ellipse(0, 0, w, h, Solid(C("#DDA46A"))).WithRadial(G(0f, C("#F3C892"), 1f, 0.6f, C("#DDA46A"), 1f, 1f, C("#C98A4E"), 1f));
            return Bake(name, w, h, Slice.None, shadow, face);
        }

        /// <summary>CSS grayscale(<paramref name="k"/>) của một màu hex.</summary>
        internal static string MixGray(string hex, float k)
        {
            var c = Hex(hex);
            float l = 0.2126f * c.r + 0.7152f * c.g + 0.0722f * c.b;
            var g = Color.Lerp(c, new Color(l, l, l), k);
            return "#" + ColorUtility.ToHtmlStringRGB(g);
        }

        /// <summary>Hình tròn đặc trắng (nhuộm màu bằng Image.color).</summary>
        internal static Sprite Disc(float d) => Bake($"OnDisc{d}", d, d, Slice.None, Circle(0, 0, d, Solid("#FFFFFF"))).sprite;

        /// <summary>Ảnh mặt tròn: vòng màu <paramref name="ring"/> dày 4 ngoài cùng, đĩa trắng, ảnh co trong khung tròn (padding).</summary>
        internal static void Avatar(RectTransform parent, string name, float x, float y, float d, float inset,
                                    out Image ring, out Image face, out RectTransform root)
        {
            root = GS.Box(parent, name, x, y, d, d);
            ring = GS.IconImage(root, "Vong", -4, -4, d + 8, d + 8, Disc(d + 8));
            ring.preserveAspect = false;
            var disc = GS.IconImage(root, "Dia", 0, 0, d, d, Disc(d));
            disc.preserveAspect = false;
            disc.gameObject.AddComponent<Mask>().showMaskGraphic = true;
            face = GS.IconImage(disc.rectTransform, "Anh", inset, inset, d - inset * 2f, d - inset * 2f, null);
        }

        // ============================================================
        //  HỘP XANH ĐẬM CAO VỪA NỘI DUNG (mục 4)
        // ============================================================

        /// <summary>
        /// Hộp xanh đậm giữa màn hình, rộng <paramref name="w"/>, cao vừa nội dung (đệm trên <paramref name="padTop"/>,
        /// dưới <paramref name="padBottom"/>): [vòng xoay] · tiêu đề vàng · nội dung · hàng nút. Trả về NavyDialog (tắt sẵn).
        /// </summary>
        internal static NavyDialog Dialog(RectTransform parent, string name, float w, float dimAlpha, bool spinner,
                                          string title, float titleSize, string body, float bodySize,
                                          (string label, Kind kind)[] buttons, float buttonText, float padTop, float padBottom)
        {
            var host = SB.Stretch(parent, name);
            Dim(host, dimAlpha, out _, false);
            var d = host.gameObject.AddComponent<NavyDialog>();
            d.root = host.gameObject;

            var panel = GS.Box(host, "Panel", 0, 0, w, 300);
            panel.anchorMin = panel.anchorMax = panel.pivot = new Vector2(0.5f, 0.5f);
            panel.anchoredPosition = Vector2.zero;
            var bg = Place(panel, NavyBox("OnDialog40", 40, 5), "Nen", raycast: true);
            bg.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            var vl = panel.gameObject.AddComponent<VerticalLayoutGroup>();
            vl.padding = new RectOffset(60, 60, Mathf.RoundToInt(padTop), Mathf.RoundToInt(padBottom));
            vl.spacing = 0;
            vl.childAlignment = TextAnchor.UpperCenter;
            vl.childControlWidth = vl.childControlHeight = true;
            vl.childForceExpandWidth = true;
            vl.childForceExpandHeight = false;
            panel.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            if (spinner)
            {
                var row = Row(panel, "VongXoay", 84);
                Spinner(row, "Icon", (w - 120f - 84f) * 0.5f, 0, 84, 2.6f, "#FFD54A", 1.2f);
                Gap(panel, 14);
            }

            d.title = LayoutText(panel, "TieuDe", title, titleSize, true, Gold, 1.1f);
            if (!string.IsNullOrEmpty(body))
            {
                Gap(panel, 14);
                d.body = LayoutText(panel, "NoiDung", body, bodySize, false, White, 1.35f);
                d.body.enableWordWrapping = true;
            }

            if (buttons != null && buttons.Length > 0)
            {
                Gap(panel, 30);
                var row = Row(panel, "HangNut", 82);
                float total = buttons.Length * 260f + (buttons.Length - 1) * 30f;
                float x0 = (w - 120f - total) * 0.5f;
                for (int i = 0; i < buttons.Length; i++)
                {
                    var (label, kind) = buttons[i];
                    bool light = kind == Kind.Gray;
                    var b = Button(row, i == 0 && buttons.Length > 1 ? "NutKhong" : "NutCo", x0 + i * 290f, 0, 260, 76, Btn(kind, 76, 26, 6),
                                   label, buttonText, light ? Navy : (Color?)null, out _);
                    if (i == 0) d.leftButton = b; else d.rightButton = b;
                }
            }
            host.gameObject.SetActive(false);
            return d;
        }

        /// <summary>Dòng chữ trong khối dọc: cao theo nội dung, khoảng dòng <paramref name="lineHeight"/> em.</summary>
        internal static TextMeshProUGUI LayoutText(RectTransform parent, string name, string text, float size, bool bold, Color color, float lineHeight)
        {
            var t = SB.HText(parent, name, text, size, bold, color, null);
            t.alignment = TextAlignmentOptions.Center;
            t.enableWordWrapping = true;
            // Baloo 2 cao dòng ~1,6 em; mockup ghi 1,1–1,35 → khít lại (đơn vị TMP: phần trăm em).
            t.lineSpacing = (lineHeight - 1.6f) * 100f;
            return t;
        }

        /// <summary>Khoảng trống cố định trong khối dọc.</summary>
        internal static void Gap(RectTransform parent, float h)
        {
            var g = SB.HBox(parent, "Cach", 1, h);
            g.GetComponent<LayoutElement>().minWidth = 0f;
        }

        /// <summary>Hàng cao cố định trong khối dọc (con đặt theo toạ độ trong hàng).</summary>
        internal static RectTransform Row(RectTransform parent, string name, float h)
        {
            var r = SB.HBox(parent, name, 10, h);
            var le = r.GetComponent<LayoutElement>();
            le.minWidth = 0f;
            le.preferredWidth = -1f;
            return r;
        }

        /// <summary>Thông báo nhỏ tự mờ (mục 4): khối xanh đậm viền 4 #6EC6FF bo 30, rộng tối thiểu 640, đệm 22×40, tâm ngang, top 400.</summary>
        internal static FadeToast Toast(RectTransform frame)
        {
            var box = GS.Box(frame, "ThongBaoNho", W * 0.5f, 400, 640, 100);
            box.pivot = new Vector2(0.5f, 1f);
            box.anchoredPosition = new Vector2(W * 0.5f, -400f);
            var toast = box.gameObject.AddComponent<FadeToast>();
            toast.group = box.gameObject.AddComponent<CanvasGroup>();
            toast.box = box;
            var bg = Place(box, NavyBox("OnToast30", 30, 4, "#6EC6FF", 8), "Nen");
            bg.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            var vl = box.gameObject.AddComponent<VerticalLayoutGroup>();
            vl.padding = new RectOffset(40, 40, 22, 22);
            vl.spacing = 6;
            vl.childAlignment = TextAnchor.UpperCenter;
            vl.childControlWidth = vl.childControlHeight = true;
            vl.childForceExpandWidth = true;
            vl.childForceExpandHeight = false;
            var fit = box.gameObject.AddComponent<ContentSizeFitter>();
            fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            fit.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            box.gameObject.AddComponent<LayoutElement>().minWidth = 640f;
            toast.mainText = LayoutText(box, "Chinh", "", 30, true, White, 1.3f);
            toast.subText = LayoutText(box, "Phu", "", 26, false, Gold, 1.3f);
            toast.mainText.enableWordWrapping = false;
            toast.subText.enableWordWrapping = false;
            box.gameObject.SetActive(false);
            return toast;
        }

        /// <summary>Danh sách tên GameObject đã tạo bằng Undo → lưu prefab rồi xoá gốc.</summary>
        internal static T SavePrefab<T>(GameObject root, string path) where T : Component
        {
            UIKit.EnsureFolder(System.IO.Path.GetDirectoryName(path).Replace('\\', '/'));
            var saved = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return saved != null ? saved.GetComponent<T>() : null;
        }

        internal static readonly List<string> Built = new List<string>();
    }
}
