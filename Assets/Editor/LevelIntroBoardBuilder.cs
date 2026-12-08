using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Coinpybara.Tutorial;
using Coinpybara.UI;
using static Coinpybara.EditorTools.FigmaSkin;
using GS = Coinpybara.EditorTools.GameplaySkin;
using SB = Coinpybara.EditorTools.ShopBuilder;

namespace Coinpybara.EditorTools
{
    /// <summary>
    /// Prefab bảng mở đầu màn Hướng dẫn (HANDOFF_Coinpybara_ManChonMan Phần B, mục 10–13) — menu Coinpybara ▸ Dựng bảng mở đầu màn.
    /// Assets/Resources/Tutorial/LevelIntroBoard.prefab: MỘT prefab cho cả 10 màn, nội dung đổ lúc chạy (LevelIntroBoard.Show).
    ///
    /// Cây: Canvas (Overlay, sort 700, CanvasScaler 1200×540 Expand, CanvasGroup) → Nen (gradient toả tròn) · HoaTiet (RawImage + PatternDrift) ·
    /// VienDuoi (phủ kín màn, ngoài vùng an toàn) → SafeArea → Khung (FitFrame 1200×540) → QuangSang · TiaToa · hàng 1–3 · Mascot.
    /// Toạ độ chép từ board Chot_Man01..10 (đơn vị khung 1200×540, góc trên-trái, y hướng xuống).
    ///
    /// Ảnh nướng gấp <see cref="K"/> lần cỡ khung (FigmaSkin.Scale = 2 → 3 texel mỗi đơn vị khung, đủ nét trên màn 3x), không mipmap,
    /// không nén. Ảnh nền 6 bộ màu nướng riêng, không nén (chống vệt).
    /// Ghi chú về blend "overlay" của mockup (quầng sáng, tia toả): Unity UI không có overlay → dùng alpha thường nhân <see cref="OverlayAlpha"/>.
    /// </summary>
    internal static class LevelIntroBoardBuilder
    {
        private const string Who = "LevelIntroBoardBuilder";
        internal const string PrefabPath = "Assets/Resources/" + LevelIntroBoard.ResourcePath + ".prefab";
        private const string ArtDir = "Assets/Sprites/UI/Tutorial/IntroBoard";

        /// <summary>Hệ số nướng ảnh: vẽ hình gấp K lần cỡ khung, Image đặt PPM = Scale × K để về đúng cỡ.</summary>
        private const float K = 1.5f;

        /// <summary>Alpha thường thay cho mix-blend-mode: overlay (lớp sáng trên nền cam / hồng / xanh: overlay giữ màu, alpha thường làm trắng hơn).</summary>
        private const float OverlayAlpha = 0.65f;

        private const float W = 1200f, H = 540f;

        // Danh sách gom qua các hàm dựng, ghi vào board ở cuối BuildBottomRow (Build chạy tuần tự trên luồng chính).
        private static readonly System.Collections.Generic.List<Image> _dark = new System.Collections.Generic.List<Image>();
        private static readonly System.Collections.Generic.List<Graphic> _accent = new System.Collections.Generic.List<Graphic>();
        private static readonly System.Collections.Generic.List<TMP_Text> _thin = new System.Collections.Generic.List<TMP_Text>();

        [MenuItem("Coinpybara/Dựng bảng mở đầu màn", false, 35)]
        private static void BuildMenu()
        {
            if (Build() != null)
                Debug.Log($"<color=#FFB347>[{Who}] Xong.</color> Prefab {PrefabPath} — 10 màn dùng chung, đổi nền / viền chữ theo TutorialTheme " +
                          $"({TutorialTheme.All.Length} bộ màu). Nội dung đổ từ TutorialLevelData.intro (menu Dựng dữ liệu Hướng dẫn).");
        }

        // ============================================================
        //  ẢNH NƯỚNG
        // ============================================================

        /// <summary>Layer vẽ ở cỡ khung → nhân K mọi toạ độ / bán kính / bóng, để nướng ở độ phân giải cao.</summary>
        private static Layer Up(Layer l)
        {
            var s = new Layer
            {
                rect = new Rect(l.rect.x * K, l.rect.y * K, l.rect.width * K, l.rect.height * K),
                radius = l.radius * K, circle = l.circle, fill = l.fill, stroke = l.stroke, strokeW = l.strokeW * K, align = l.align,
                ellipse = l.ellipse, hasClip = l.hasClip,
                clipRect = new Rect(l.clipRect.x * K, l.clipRect.y * K, l.clipRect.width * K, l.clipRect.height * K),
                clipRadius = l.clipRadius * K, radial = l.radial, lineW = l.lineW * K,
                diagonal = l.diagonal, horizontal = l.horizontal,
            };
            s.fx = l.fx.Select(f => new Fx { inner = f.inner, color = f.color, offset = f.offset * K, blur = f.blur * K, spread = f.spread * K }).ToArray();
            if (l.lines != null) s.lines = l.lines.Select(pl => pl.Select(p => p * K).ToArray()).ToArray();
            return s;
        }

        /// <summary>Nướng hình cỡ w×h (đơn vị khung) ở độ phân giải gấp K.</summary>
        private static Baked Bk(string name, float w, float h, Slice slice, params Layer[] layers)
            => Bake("Intro_" + name, w * K, h * K, slice, layers.Select(Up).ToArray());

        /// <summary>
        /// Đặt ảnh nướng vào <paramref name="frame"/>: mép HÌNH khớp rect khung (phần lề bóng nới ra ngoài), PPM = Scale × K.
        /// <paramref name="shift"/>: dịch cả ảnh (Unity y hướng lên) — đế đặc "0 4px 0" là ảnh dịch (0, −4).
        /// </summary>
        private static Image PlaceK(RectTransform frame, Baked b, string name, bool raycast = false, Vector2 shift = default)
        {
            var img = Place(frame, b, name, raycast);
            var rt = img.rectTransform;
            rt.offsetMin = new Vector2(-b.pad.x, -b.pad.y) / K + shift;
            rt.offsetMax = new Vector2(b.pad.z, b.pad.w) / K + shift;
            img.pixelsPerUnitMultiplier = Scale * K;
            return img;
        }

        /// <summary>Chữ nhật trắng đặc bo r, cắt 9 mảnh — dùng làm mặt thẻ mục tiêu và đế đặc (tô màu đậm lúc chạy).</summary>
        private static Baked Day(float r) => Bk($"Day_r{F(r)}", r * 2f + 12f, r * 2f + 12f, Slice.Full,
                                                RR(0, 0, r * 2f + 12f, r * 2f + 12f, r, Solid("#FFFFFF")));

        /// <summary>Alpha của lớp phủ TỐI sau khi bù không gian màu Linear (UIKit.DarkOverlay).</summary>
        private static float DarkA(float a) => UIKit.DarkOverlay(new Color(0f, 0f, 0f, a)).a;

        // ---------- Nền ----------

        /// <summary>
        /// Gradient toả tròn tâm 73% 47% (CSS radial-gradient(circle at 73% 47%, top 0%, mid 40%, bottom 100%)): đường toả dài tới góc xa nhất
        /// của khung 1200×540 (≈ 921,6). Ảnh 480×216 không nén, kéo giãn phủ kín màn.
        /// </summary>
        private static Sprite Background(TutorialTheme t)
        {
            const int tw = 480, th = 216;
            var grad = new Grad(new[] { 0f, 0.4f, 1f }, new[] { t.top, t.mid, t.bottom });
            float cx = 0.73f * W, cy = 0.47f * H;
            float far = Mathf.Sqrt(Mathf.Max(cx, W - cx) * Mathf.Max(cx, W - cx) + Mathf.Max(cy, H - cy) * Mathf.Max(cy, H - cy));
            string key = $"nen|v1|{ColorUtility.ToHtmlStringRGB(t.top)}{ColorUtility.ToHtmlStringRGB(t.mid)}{ColorUtility.ToHtmlStringRGB(t.bottom)}";
            return BakePixels($"Intro_Nen_{t.name}", tw, th, key, (x, y) =>
            {
                float dx = (x + 0.5f) / tw * W - cx;
                float dy = (th - 1 - y + 0.5f) / th * H - cy;   // y ảnh đếm từ dưới lên
                return grad.At(Mathf.Sqrt(dx * dx + dy * dy) / far);
            }).sprite;
        }

        /// <summary>Quầng sáng 600×600: radial rgba(255,250,220) .5 → .22 ở 30% → 0 ở 70% (đường toả tới góc xa của hộp = 300√2).</summary>
        private static Sprite Glow() => BakePixels("Intro_QuangSang", 256, 256, "glow|v1", (x, y) =>
        {
            float u = ((x + 0.5f) / 256f * 2f - 1f) * 300f, v = ((y + 0.5f) / 256f * 2f - 1f) * 300f;
            float rn = Mathf.Sqrt(u * u + v * v) / (300f * 1.41421356f);
            float a = rn < 0.3f ? Mathf.Lerp(0.5f, 0.22f, rn / 0.3f) : rn < 0.7f ? Mathf.Lerp(0.22f, 0f, (rn - 0.3f) / 0.4f) : 0f;
            return new Color(1f, 250f / 255f, 220f / 255f, a);
        }).sprite;

        /// <summary>
        /// Tia toả 1600×1600: repeating-conic-gradient sáng 9° / trong 9° màu rgba(255,250,225,.4), mặt nạ radial 1 ở 6% → .6 ở 30% → 0 ở 60%
        /// (đường toả tới góc xa của hộp = 800√2). Nướng thành MỘT ảnh 768² rồi quay cả ảnh. Mép tia khử răng cưa theo texel.
        /// </summary>
        private static Sprite Rays()
        {
            const int n = 768;
            return BakePixels("Intro_TiaToa", n, n, "tia|v1", (x, y) =>
            {
                float px = ((x + 0.5f) / n * 2f - 1f) * 800f, py = ((y + 0.5f) / n * 2f - 1f) * 800f;   // py hướng lên
                float r = Mathf.Sqrt(px * px + py * py);
                float rn = r / (800f * 1.41421356f);
                float mask = rn <= 0.06f ? 1f : rn <= 0.3f ? Mathf.Lerp(1f, 0.6f, (rn - 0.06f) / 0.24f)
                           : rn <= 0.6f ? Mathf.Lerp(0.6f, 0f, (rn - 0.3f) / 0.3f) : 0f;
                var rgb = new Color(1f, 250f / 255f, 225f / 255f, 0f);
                if (mask <= 0f) return rgb;
                // Góc CSS: từ trên, theo chiều kim đồng hồ. Sáng ở [0°, 9°) của mỗi 18°.
                float deg = Mathf.Atan2(px, py) * Mathf.Rad2Deg;
                if (deg < 0f) deg += 360f;
                float ph = deg % 18f;
                float edgeDeg = ph < 9f ? Mathf.Min(ph, 9f - ph) : -Mathf.Min(ph - 9f, 18f - ph);   // dương = trong tia
                float edgeTexel = edgeDeg * Mathf.Deg2Rad * r * (n / 1600f);
                float cov = Mathf.Clamp01(0.5f + edgeTexel);
                rgb.a = 0.4f * mask * cov;
                return rgb;
            }).sprite;
        }

        /// <summary>
        /// Viền trong khung "inset 0 -60px 80px -40px rgba(0,0,0,.18)": phần tối ở đáy — vùng sáng bị dịch lên 60, nới 40, mờ 80 (σ 40) nên mép
        /// vùng sáng nằm ở y = H − 20. Ảnh phủ 100 đơn vị cuối của màn, alpha đã bù Linear.
        /// </summary>
        private static Sprite BottomShade() => BakePixels("Intro_VienDuoi", 8, 128, "vienduoi|v1", (x, y) =>
        {
            float u = 1f - (y + 0.5f) / 128f;            // 0 = đỉnh dải, 1 = đáy màn
            float dist = u * 100f - 80f;                 // so với mép vùng sáng
            float phi = 1f / (1f + Mathf.Exp(-1.702f * dist / 40f));
            return new Color(0f, 0f, 0f, DarkA(0.18f * phi));
        }).sprite;

        // ---------- Chữ viền ----------

        /// <summary>
        /// Vật liệu chữ trắng viền + bóng màu <paramref name="color"/> theo px của mockup (xem <see cref="TmpStroke"/>): viền
        /// <paramref name="strokePx"/> quanh mặt chữ, bóng lệch xuống <paramref name="dropPx"/>, tính ở cỡ chữ <paramref name="fontSize"/>.
        /// </summary>
        private static Material OutlineMat(string suffix, Color color, float fontSize, float strokePx, float dropPx)
        {
            var font = GS.Font;
            string path = Path.ChangeExtension(UIKit.FontPath, null) + $" - {suffix}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(font.material);
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.mainTexture = font.material.mainTexture;
            return TmpStroke.Apply(mat, font, color, fontSize, strokePx, dropPx, Who) ? mat : null;
        }

        // ============================================================
        //  DỰNG PREFAB
        // ============================================================

        internal static LevelIntroBoard Build()
        {
            if (GS.Font == null || GS.Font.material == null)
            {
                Debug.LogError($"[{Who}] Chưa có font {UIKit.FontPath} — chạy Coinpybara ▸ Dựng Canvas UI một lần để tạo font.");
                return null;
            }
            var pattern = TutorialArt.Pattern(Who);
            var mascot = GS.Icon("Mascot.png", 512);
            if (pattern == null || mascot == null) return null;

            UIKit.EnsureFolder("Assets/Resources/Tutorial");
            _dark.Clear();
            _accent.Clear();
            _thin.Clear();
            using (Output(ArtDir))
            {
                var go = new GameObject("LevelIntroBoard", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler),
                                        typeof(GraphicRaycaster), typeof(CanvasGroup));
                var canvas = go.GetComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder = LevelIntroBoard.SortOrder;
                canvas.additionalShaderChannels = AdditionalCanvasShaderChannels.TexCoord1 | AdditionalCanvasShaderChannels.Normal | AdditionalCanvasShaderChannels.Tangent;
                var scaler = go.GetComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(W, H);
                scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

                var board = go.AddComponent<LevelIntroBoard>();
                board.canvas = canvas;
                board.group = go.GetComponent<CanvasGroup>();
                var root = (RectTransform)go.transform;

                BuildThemes(board);
                if (board.themes.Any(t => t.outlineThin == null || t.outlineThick == null))
                {
                    Object.DestroyImmediate(go);
                    return null;   // TmpStroke đã báo lỗi
                }
                BuildBackdrop(root, board, pattern);

                var safe = SB.Stretch(root, "SafeArea");
                safe.gameObject.AddComponent<SafeAreaFitter>();
                var khung = GS.Box(safe, "Khung", 0, 0, W, H);
                khung.anchorMin = khung.anchorMax = khung.pivot = new Vector2(0.5f, 0.5f);
                khung.anchoredPosition = Vector2.zero;
                khung.gameObject.AddComponent<FitFrame>();

                BuildGlowAndRays(khung, board);
                BuildTopRow(khung, board);
                BuildLeftColumn(khung, board);
                BuildGlass(khung, board);
                BuildBottomRow(khung, board);
                var m = GS.IconImage(khung, "Mascot", W - 62f - 128f, 6, 128, 128, mascot);   // right 62, top 6, đè trên tất cả
                m.raycastTarget = false;

                var saved = PrefabUtility.SaveAsPrefabAsset(go, PrefabPath);
                Object.DestroyImmediate(go);
                AssetDatabase.SaveAssets();
                return saved != null ? saved.GetComponent<LevelIntroBoard>() : null;
            }
        }

        /// <summary>6 bộ màu: ảnh nền + hai vật liệu viền chữ (tên riêng "Intro …" để khỏi đụng builder khác).</summary>
        private static void BuildThemes(LevelIntroBoard board)
        {
            board.themes = TutorialTheme.All.Select(t => new LevelIntroBoard.ThemeArt
            {
                themeName = t.name,
                background = Background(t),
                // Mockup: chữ nhỏ 18 / 20 / 23 "0 2px 0 + viền 1px" → tính ở cỡ 21; tiêu đề 40 "0 3px 0 + viền 2px".
                outlineThin = OutlineMat($"Intro Thin {t.name}", t.dark, 21f, 1f, 2f),
                outlineThick = OutlineMat($"Intro Thick {t.name}", t.dark, 40f, 2f, 3f),
            }).ToArray();
        }

        /// <summary>Lớp nền phủ kín màn (ngoài vùng an toàn): gradient · hoạ tiết lặp · viền đáy.</summary>
        private static void BuildBackdrop(RectTransform root, LevelIntroBoard board, Texture2D pattern)
        {
            var nen = SB.Stretch(root, "Nen").gameObject.AddComponent<Image>();
            nen.sprite = board.themes[0].background;
            nen.raycastTarget = true;   // chặn chạm xuống ván / màn chọn màn
            board.background = nen;

            var tiet = SB.Stretch(root, "HoaTiet").gameObject.AddComponent<RawImage>();
            tiet.texture = pattern;
            tiet.color = new Color(1f, 1f, 1f, 0.14f);
            tiet.uvRect = new Rect(0f, 0f, W / 120f, H / 120f);
            tiet.raycastTarget = false;
            var drift = tiet.gameObject.AddComponent<PatternDrift>();
            drift.tileSize = 120f;
            drift.period = 7f;

            var duoi = SB.Stretch(root, "VienDuoi");
            duoi.anchorMin = new Vector2(0f, 0f);
            duoi.anchorMax = new Vector2(1f, 0f);
            duoi.pivot = new Vector2(0.5f, 0f);
            duoi.offsetMin = Vector2.zero;
            duoi.offsetMax = new Vector2(0f, 100f);
            var di = duoi.gameObject.AddComponent<Image>();
            di.sprite = BottomShade();
            di.raycastTarget = false;
            // Bỏ vạch sáng mép trên (bàn giao: inset 0 4px 0 rgba(255,255,255,.4)) — user chốt 08/12/2026:
            // nền phủ sát kính nên vạch trắng trông như khe hở giữa bảng và mép màn.
        }

        /// <summary>Quầng sáng 600×600 ở (578, −48) và tia toả 1600×1600 ở (78, −548) — cùng tâm (878, 252), tia quay quanh tâm đó.</summary>
        private static void BuildGlowAndRays(RectTransform khung, LevelIntroBoard board)
        {
            var glow = GS.Box(khung, "QuangSang", 578, -48, 600, 600);
            var gi = glow.gameObject.AddComponent<Image>();
            gi.sprite = Glow();
            gi.color = new Color(1f, 1f, 1f, OverlayAlpha);
            gi.raycastTarget = false;

            var rays = GS.Box(khung, "TiaToa", 78, -548, 1600, 1600);
            rays.pivot = new Vector2(0.5f, 0.5f);
            rays.anchoredPosition = new Vector2(78f + 800f, -(-548f + 800f));
            var ri = rays.gameObject.AddComponent<Image>();
            ri.sprite = Rays();
            ri.color = new Color(1f, 1f, 1f, OverlayAlpha);
            ri.raycastTarget = false;
            board.rays = rays;
        }

        // ---------- Hàng 1: nút ← + thanh tiến độ ----------

        private static void BuildTopRow(RectTransform khung, LevelIntroBoard board)
        {
            // Nút quay lại 56×56 bo 17 viền 3 trắng — mặt #FFF→#DCE6F1, bóng 0 4px 0 <đậm> + 0 8px 14px rgba(0,0,0,.3).
            var back = GS.Box(khung, "NutQuayLai", 72, 28, 56, 56);
            PlaceK(back, Bk("NutQuayLai_Bong", 56, 56, Slice.None,
                            RR(0, 0, 56, 56, 17, Solid("#000000", 0f), null, 0, Align.Inside, Drop("#000000", 0.3f, 0, 8, 14))), "BongMem");
            _dark.Add(PlaceK(back, Day(17), "De", shift: new Vector2(0f, -4f)));
            var backFace = PlaceK(back, Bk("NutQuayLai_Mat", 56, 56, Slice.None,
                                           RR(0, 0, 56, 56, 17, V("#FFFFFF", "#DCE6F1"), Solid("#FFFFFF"), 3, Align.Inside,
                                              Inner("#FFFFFF", 0.35f, 0, 3, 0))), "Mat", raycast: true);
            // Mũi tên: svg 28×28 (viewBox 24, nét 3,6 → 4,2) đặt giữa nút.
            var arrowBox = GS.Box(back, "MuiTen", 14, 14, 28, 28);
            _accent.Add(PlaceK(arrowBox, Bk("MuiTenTrai", 28, 28, Slice.None,
                                            Lines(3.6f * 28f / 24f, Solid("#FFFFFF"), SvgPath.Parse("M15 5l-7 7 7 7", 28f / 24f, Vector2.zero))),
                               "Hinh"));
            board.backButton = back.gameObject.AddComponent<Button>();
            board.backButton.targetGraphic = backFace;

            // Thanh tiến độ: vỏ 374×36 bo 18 nền rgba(0,0,0,.2) — căn TRÁI cột phải; rãnh 296×14; phần đã đi n×10%; chữ n/10.
            var shell = GS.Box(khung, "ThanhTienDo", 628, 38, 374, 36);
            var shellBg = PlaceK(shell, Bk("TienDo_Vo", 48, 36, Slice.Horizontal, RR(0, 0, 48, 36, 18, Solid("#FFFFFF"))), "Vo");
            shellBg.color = UIKit.DarkOverlay(new Color(0f, 0f, 0f, 0.2f));
            var track = GS.Box(shell, "Ranh", 12, 11, 296, 14);
            PlaceK(track, Bk("TienDo_Ranh", 40, 14, Slice.Horizontal,
                             RR(0, 0, 40, 14, 7, Solid("#FFFFFF", 0.25f), null, 0, Align.Inside, Inner("#000000", 0.15f, 0, 2, 2))), "Nen");
            var fill = GS.Box(shell, "PhanDaDi", 12, 11, 29.6f, 14);
            PlaceK(fill, Bk("TienDo_Phan", 40, 14, Slice.Horizontal, RR(0, 0, 40, 14, 7, V("#FFFFFF", "#E3ECF6"))), "Mat");
            board.progressFill = fill;
            board.progressTrackWidth = 296f;
            board.progressFillHeight = 14f;
            var outline = board.themes[0].outlineThin;
            board.progressText = Tx(shell, "Chu", 320, 0, 54, 36, 20, true, Color.white, TextAlignmentOptions.CaplineLeft, outline, "1/10");
            _thin.Add(board.progressText);
        }

        // ---------- Cột trái hàng 2: nhãn + tiêu đề · thẻ mục tiêu · hai ý ----------

        private static TextMeshProUGUI Tx(RectTransform parent, string name, float x, float y, float w, float h, float size, bool bold,
                                          Color color, TextAlignmentOptions align, Material outline, string text)
        {
            var t = GS.FText(parent, name, x, y, w, h, size, bold, color, align, outline, text);
            t.enableWordWrapping = false;
            return t;
        }

        private static void BuildLeftColumn(RectTransform khung, LevelIntroBoard board)
        {
            var outline = board.themes[0].outlineThin;
            var thick = board.themes[0].outlineThick;

            // Nhãn "MÀN n" 18/22 + tiêu đề 40/46 không xuống dòng (màn 3 dài nhất → tự co cho vừa 520).
            board.levelLabel = Tx(khung, "Nhan", 72, 102, 300, 22, 18, true, Color.white, TextAlignmentOptions.CaplineLeft, outline, "MÀN 1");
            _thin.Add(board.levelLabel);
            // Ô cao 70 (không phải 46): TMP tự co theo cả chiều cao khung, Baloo cao ~1,6 em nên 46 sẽ ép chữ 40 xuống còn ~28.
            board.titleText = Tx(khung, "TieuDe", 72, 114, 520, 70, 40, true, Color.white, TextAlignmentOptions.CaplineLeft, thick, "Tiêu đề màn");
            board.titleText.enableAutoSizing = true;
            board.titleText.fontSizeMin = 22f;
            board.titleText.fontSizeMax = 40f;

            // Thẻ mục tiêu 463×66 bo 16 nền trắng đặc, bóng 0 4px 0 <đậm>; icon vòng ngắm 30; chữ 25 #1E3A5F.
            var goal = GS.Box(khung, "MucTieu", 72, 205, 463, 66);
            _dark.Add(PlaceK(goal, Day(16), "De", shift: new Vector2(0f, -4f)));
            PlaceK(goal, Day(16), "Mat");
            var ring = GS.Box(goal, "Icon", 18, 18, 30, 30);
            var ringImg = PlaceK(ring, Bk("VongNgam", 30, 30, Slice.None,
                                          Circle(3.75f, 3.75f, 22.5f, null, Solid("#FFFFFF"), 3.25f, Align.Center),
                                          Circle(9.375f, 9.375f, 11.25f, null, Solid("#FFFFFF"), 3.25f, Align.Center),
                                          Circle(13.75f, 13.75f, 2.5f, Solid("#FFFFFF"))), "Hinh");
            _accent.Add(ringImg);
            // Chữ từ x = 18 + 30 + 14 = 62 tới lề phải − 26; top: 2px so với giữa thẻ.
            board.goalText = Tx(goal, "Chu", 62, 2, 463f - 62f - 26f, 66, 25, true, Hex("#1E3A5F"), TextAlignmentOptions.CaplineLeft, null, "Mục tiêu");
            board.goalText.enableAutoSizing = true;
            board.goalText.fontSizeMin = 16f;
            board.goalText.fontSizeMax = 25f;

            // Hai ý cao 44, padding trái 13, gap 10: icon 40 (bóng 0 2px 0 rgba(0,0,0,.2)) + chữ 23 trắng viền đậm.
            board.points = new LevelIntroBoard.PointRow[2];
            for (int i = 0; i < 2; i++)
            {
                float y = 304f + i * 54f;
                var row = GS.Box(khung, $"Y{i + 1}", 72, y, 520, 44);
                var box = GS.Box(row, "Icon", 13, 2, 40, 40);
                var ringGold = GS.Box(box, "VongVang", 1, 1, 38, 38);
                PlaceK(ringGold, Bk("VongVang", 38, 38, Slice.None,
                                               Circle(0, 0, 38, V("#FFD54A", "#F29A00"), Solid("#FFFFFF"), 2, Align.Inside)), "Hinh");
                var shadow = CenteredImage(box, "Bong", 40, 40, new Vector2(0f, -2f), UIKit.DarkOverlay(new Color(0f, 0f, 0f, 0.2f)));
                var icon = CenteredImage(box, "Hinh", 40, 40, Vector2.zero, Color.white);
                var text = Tx(row, "Chu", 63, 0, 457, 44, 23, true, Color.white, TextAlignmentOptions.CaplineLeft, outline, "Ý " + (i + 1));
                text.enableAutoSizing = true;
                text.fontSizeMin = 15f;
                text.fontSizeMax = 23f;
                _thin.Add(text);
                board.points[i] = new LevelIntroBoard.PointRow
                {
                    root = row.gameObject, icon = icon, iconShadow = shadow, goldRing = ringGold.gameObject, text = text,
                };
            }
        }

        private static Image CenteredImage(RectTransform parent, string name, float w, float h, Vector2 pos, Color color)
        {
            var g = new GameObject(name, typeof(RectTransform), typeof(Image));
            Undo.RegisterCreatedObjectUndo(g, "Tạo " + name);
            var rt = (RectTransform)g.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(w, h);
            var img = g.GetComponent<Image>();
            img.color = color;
            img.preserveAspect = true;
            img.raycastTarget = false;
            return img;
        }

        // ---------- Cột phải hàng 2: khung kính + ảnh thẻ ----------

        private static void BuildGlass(RectTransform khung, LevelIntroBoard board)
        {
            // Khung kính 500×300 bo 22, viền 3 rgba(255,255,255,.75), nền trắng .2, inset 0 2px 0 trắng .5, bóng 0 6px 16px rgba(0,0,0,.12).
            var glass = GS.Box(khung, "KhungKinh", 628, 102, 500, 300);
            PlaceK(glass, Bk("KhungKinh", 60, 60, Slice.Full,
                             RR(0, 0, 60, 60, 22, Solid("#FFFFFF", 0.2f), Solid("#FFFFFF", 0.75f), 3, Align.Inside,
                                Inner("#FFFFFF", 0.5f, 0, 2, 0), Drop("#000000", 0.12f, 0, 6, 16))), "Nen");

            // Bóng ảnh thẻ drop-shadow(0 6px 8px rgba(0,0,0,.45)) — ảnh 9 mảnh theo cỡ lá, quay cùng lá.
            var shadowSkin = Bk("BongThe", 40, 40, Slice.Full,
                                RR(0, 0, 40, 40, 10, Solid("#000000", 0f), null, 0, Align.Inside, Drop("#000000", 0.45f, 0, 6, 8)));

            board.cardSlots = new LevelIntroBoard.CardSlot[5];
            for (int i = 0; i < 5; i++)
            {
                var slot = new GameObject($"The{i + 1}", typeof(RectTransform));
                Undo.RegisterCreatedObjectUndo(slot, "Tạo The");
                var rt = (RectTransform)slot.transform;
                rt.SetParent(glass, false);
                rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
                rt.sizeDelta = new Vector2(138f, 230f);
                PlaceK(rt, shadowSkin, "Bong");
                var face = new GameObject("Anh", typeof(RectTransform), typeof(Image));
                var frt = (RectTransform)face.transform;
                frt.SetParent(rt, false);
                frt.anchorMin = Vector2.zero;
                frt.anchorMax = Vector2.one;
                frt.offsetMin = frt.offsetMax = Vector2.zero;
                var fi = face.GetComponent<Image>();
                fi.preserveAspect = false;
                fi.raycastTarget = false;
                slot.SetActive(false);
                board.cardSlots[i] = new LevelIntroBoard.CardSlot { root = rt, face = fi };
            }

            // Mũi tên giữa thẻ úp và thẻ mở (Reveal): 44×44, nét 3 trên viewBox 24 → 5,5 ở cỡ 44; màu chữ-nút.
            var arrow = GS.Box(glass, "MuiTen", 0, 0, 44, 44);
            arrow.anchorMin = arrow.anchorMax = arrow.pivot = new Vector2(0.5f, 0.5f);
            arrow.anchoredPosition = Vector2.zero;
            var ai = PlaceK(arrow, Bk("MuiTenPhai", 44, 44, Slice.None,
                                      Lines(3f * 44f / 24f, Solid("#FFFFFF"), SvgPath.Parse("M5 12h13M13 6l6 6-6 6", 44f / 24f, Vector2.zero))), "Hinh");
            _accent.Add(ai);
            arrow.gameObject.SetActive(false);
            board.revealArrow = arrow;
        }

        // ---------- Hàng 3: huy hiệu thưởng + nút BẮT ĐẦU ----------

        private static void BuildBottomRow(RectTransform khung, LevelIntroBoard board)
        {
            // Huy hiệu: cao 66 bo 18 viền 3 #FFD54A nền #FFF→#FFF3D2, bóng 0 4px 0 <đậm>; mỗi mục = icon 40 + chữ 22 #A34E00 (gap 8), giữa các mục gap 12;
            // padding 0 18 0 14 + viền 3 mỗi bên. Rộng theo nội dung.
            var badge = GS.Box(khung, "HuyHieuThuong", 72, 420, 120, 66);
            board.badge = badge;
            board.badgeGroup = badge.gameObject.AddComponent<CanvasGroup>();
            var hl = badge.gameObject.AddComponent<HorizontalLayoutGroup>();
            hl.padding = new RectOffset(17, 21, 0, 0);
            hl.spacing = 12;
            hl.childAlignment = TextAnchor.MiddleLeft;
            hl.childControlWidth = hl.childControlHeight = true;
            hl.childForceExpandWidth = hl.childForceExpandHeight = false;
            badge.gameObject.AddComponent<ContentSizeFitter>().horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            // Chiều cao cố định 66 (ContentSizeFitter chỉ co bề ngang; LayoutGroup điều khiển cao con, không đổi cao khung).

            var de = PlaceK(badge, Day(18), "De", shift: new Vector2(0f, -4f));
            de.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            _dark.Add(de);
            var mat = PlaceK(badge, Bk("HuyHieu_Mat", 60, 66, Slice.Horizontal,
                                       RR(0, 0, 60, 66, 18, V("#FFFFFF", "#FFF3D2"), Solid("#FFD54A"), 3, Align.Inside)), "Mat");
            mat.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;

            var brown = Hex("#A34E00");
            board.rewards = new LevelIntroBoard.RewardItem[3];
            for (int i = 0; i < 3; i++)
            {
                var item = SB.HGroup(badge, $"Muc{i + 1}", 8);
                var icon = SB.HIcon(item, "Hinh", null, 40);
                icon.sprite = null;
                var text = SB.HText(item, "Chu", "Phần thưởng", 22, true, brown, null);
                board.rewards[i] = new LevelIntroBoard.RewardItem { root = item.gameObject, icon = icon, text = text };
                item.gameObject.SetActive(false);
            }

            // Nút BẮT ĐẦU 500×66 bo 18: mặt #FFF→#E6EEF7, inset 0 −3px 0 rgba(0,0,0,.06), đế 0 4px 0 <đậm>; chữ 30 màu chữ-nút.
            var start = GS.Box(khung, "NutBatDau", 628, 420, 500, 66);
            _dark.Add(PlaceK(start, Day(18), "De", shift: new Vector2(0f, -4f)));
            var face = PlaceK(start, Bk("NutBatDau_Mat", 60, 66, Slice.Horizontal,
                                        RR(0, 0, 60, 66, 18, V("#FFFFFF", "#E6EEF7"), null, 0, Align.Inside, Inner("#000000", 0.06f, 0, -3, 0))),
                              "Mat", raycast: true);
            board.startLabel = Tx(start, "Chu", 0, 0, 500, 66, 30, true, Hex("#D46A00"), TextAlignmentOptions.Capline, null, "BẮT ĐẦU");
            board.startButton = start.gameObject.AddComponent<Button>();
            board.startButton.targetGraphic = face;

            // Gom danh sách tô màu / viền chữ.
            board.darkTints = _dark.ToArray();
            board.accentTints = _accent.ToArray();
            board.thinOutlineTexts = _thin.ToArray();
        }
    }
}
