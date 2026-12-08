using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Coinpybara.TutorialSelect;
using Coinpybara.Tutorial;
using Coinpybara.UI;
using static Coinpybara.EditorTools.FigmaSkin;
using GS = Coinpybara.EditorTools.GameplaySkin;
using SB = Coinpybara.EditorTools.ShopBuilder;

namespace Coinpybara.EditorTools
{
    /// <summary>
    /// Dựng scene màn chọn màn Hướng dẫn (Assets/Scenes/TutorialSelect.unity) — menu Coinpybara ▸ Dựng màn Chọn màn.
    /// Theo Docs/HANDOFF_Coinpybara_ManChonMan.md Phần A + Docs/chon-man-mockup/Sel_B7_QuangXoayRo.dc.html (08/12/2026).
    ///
    /// Toạ độ trong code là toạ độ mockup, khung 1200×540, gốc trên-trái, y hướng xuống (GS.Box). Cây:
    /// Canvas (Screen Space - Camera, CanvasScaler 1200×540 Expand) → Nen (phủ kín màn) · SafeArea → Khung (FitFrame) → nội dung.
    ///
    /// PHỐI CẢNH: mockup dùng CSS perspective 900px nên thẻ nghiêng ±9° có chiều sâu. Canvas Screen Space - Camera phủ đúng khung
    /// nhìn của camera ở planeDistance, cao canvas 540 đơn vị ⇒ khoảng cách camera → mặt canvas tính bằng đơn vị canvas là
    /// d = 540 / (2·tan(FOV/2)). Muốn d = 900 thì FOV = 2·atan(270 / 900) ≈ 33,4° (<see cref="Fov"/>). Máy dài hơn 20:9 hay ngắn hơn
    /// thì canvas cao hơn 540 (Expand) nên phối cảnh yếu đi chút — chấp nhận.
    ///
    /// Ảnh nướng ≥ 3× cỡ hiển thị trong đơn vị khung (<see cref="K"/> × FigmaSkin.Scale), không mipmap, không nén (FigmaSkin.Bake).
    /// Thẻ đổi cỡ liên tục nên nền thẻ là ảnh 9-slice: mỗi bộ màu nướng 1 ảnh nền + 1 ảnh bóng cứng (+ huy hiệu, nút BẮT ĐẦU).
    /// Scene là đồ sinh ra, không chỉnh tay. Cần có trước: catalog Hướng dẫn với dữ liệu bảng mở đầu (Dựng dữ liệu Hướng dẫn),
    /// prefab bảng mở đầu (Dựng bảng mở đầu màn).
    /// </summary>
    internal static class TutorialSelectBuilder
    {
        private const string Who = "TutorialSelectBuilder";
        internal const string ScenePath = "Assets/Scenes/TutorialSelect.unity";
        private const string SpriteRoot = "Assets/Sprites/UI/TutorialSelect";
        private const string OutDir = SpriteRoot + "/Generated";
        private const string MascotPath = "Assets/Sprites/UI/Gameplay/Mascot.png";
        private const string QuytPath = "Assets/Sprites/UI/MainMenu/Icon_Quyt.png";

        private const float FrameW = 1200f, FrameH = 540f;
        private const float PerspectiveDistance = 900f;
        /// <summary>FOV dọc (độ) cho camera cách mặt canvas 900 đơn vị khung khi canvas cao 540.</summary>
        private static float Fov => 2f * Mathf.Atan(FrameH * 0.5f / PerspectiveDistance) * Mathf.Rad2Deg;

        /// <summary>Hệ số nướng thêm: FigmaSkin.Scale (2) × 1,5 = 3 điểm ảnh cho mỗi đơn vị khung.</summary>
        private const float K = 1.5f;
        private const float PixelsPerUnit = FigmaSkin.Scale * K;

        private static readonly Vector2 TL = new Vector2(0f, 1f), Mid = new Vector2(0.5f, 0.5f);

        // ============================================================
        //  MENU
        // ============================================================

        [MenuItem("Coinpybara/Dựng màn Chọn màn", false, 36)]
        private static void Build()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            var catalog = SceneOrder.Catalog();
            if (catalog == null)
            {
                Debug.LogError($"[{Who}] Chưa có {TutorialBuilder.CatalogPath} — chạy Coinpybara ▸ Dựng dữ liệu Hướng dẫn trước.");
                return;
            }
            var levels = catalog.levels.Where(l => l != null).OrderBy(l => l.levelIndex).ToList();
            if (levels.Count == 0)
            {
                Debug.LogError($"[{Who}] Catalog Hướng dẫn chưa có màn nào — chạy Coinpybara ▸ Dựng dữ liệu Hướng dẫn trước.");
                return;
            }
            if (GS.Font == null)
            {
                Debug.LogError($"[{Who}] Thiếu font {UIKit.FontPath} — chạy Coinpybara ▸ Công cụ lẻ ▸ Đặt font chữ trước.");
                return;
            }
            if (!CheckData(levels)) return;
            // Tạo trước mọi vật liệu chữ viền: hỏng cái nào (TmpStroke đã LogError) thì dừng trước khi đụng tới scene.
            if (Outline("#174F87", OutlineStyle.Day40) == null) return;
            foreach (var l in levels)
            {
                string dark = HexOf(TutorialTheme.For(l.levelIndex).dark);
                if (Outline(dark, OutlineStyle.Mong) == null || Outline(dark, OutlineStyle.Day22) == null) return;
            }

            var pattern = TutorialArt.Pattern(Who);
            if (pattern == null) return;   // Pattern đã LogError
            var mascot = AssetDatabase.LoadAssetAtPath<Sprite>(MascotPath);
            var quyt = AssetDatabase.LoadAssetAtPath<Sprite>(QuytPath);
            if (mascot == null || quyt == null)
            {
                Debug.LogError($"[{Who}] Thiếu ảnh {(mascot == null ? MascotPath : QuytPath)}.");
                return;
            }

            UIKit.EnsureFolder(SpriteRoot);
            UIKit.EnsureFolder(OutDir);

            var rebuild = SceneRebuild.Begin(ScenePath);
            if (rebuild == null) return;   // bấm Huỷ ở hộp hỏi lưu
            using (Output(OutDir)) BuildScene(rebuild.Scene, catalog, levels, pattern, mascot, quyt);
            rebuild.End();

            SceneOrder.Apply();
            AssetDatabase.SaveAssets();
            Debug.Log($"<color=#FFB347>[{Who}] Xong.</color> Scene {ScenePath} ({levels.Count} thẻ). " +
                      "Chạy lại Coinpybara ▸ Dựng màn hình chính để bỏ bảng chọn màn cũ.");
        }

        /// <summary>Mỗi màn phải có bộ màu, huy hiệu thưởng (icon + chữ), ảnh lá bài bản sao nhỏ. Thiếu → LogError.</summary>
        private static bool CheckData(List<TutorialLevelData> levels)
        {
            bool ok = true;
            foreach (var l in levels)
            {
                string who = $"màn {l.levelIndex} ({l.name})";
                try { TutorialTheme.For(l.levelIndex); }
                catch (System.ArgumentOutOfRangeException)
                {
                    Debug.LogError($"[{Who}] {who}: không có bộ màu (chỉ có màn 1–10).");
                    ok = false;
                }
                if (l.intro == null || l.intro.cards.Count == 0)
                {
                    Debug.LogError($"[{Who}] {who}: chưa có dữ liệu bảng mở đầu (intro.cards) — chạy Coinpybara ▸ Dựng dữ liệu Hướng dẫn trước.");
                    ok = false;
                    continue;
                }
                if (l.intro.rewards.Count == 0 || l.intro.rewards[0].icon == null || string.IsNullOrEmpty(l.intro.rewards[0].text))
                {
                    Debug.LogError($"[{Who}] {who}: thiếu mục thưởng đầu tiên (intro.rewards[0] cần icon + chữ) — chạy Coinpybara ▸ Dựng dữ liệu Hướng dẫn trước.");
                    ok = false;
                }
                foreach (var id in l.intro.cards)
                    if (AssetDatabase.LoadAssetAtPath<Sprite>(TutorialArt.CardCopyDir + id + ".png") == null)
                    {
                        Debug.LogError($"[{Who}] {who}: không có ảnh lá bài {TutorialArt.CardCopyDir}{id}.png — chạy Coinpybara ▸ Dựng dữ liệu Hướng dẫn trước (chép ảnh lá bài).");
                        ok = false;
                    }
            }
            return ok;
        }

        // ============================================================
        //  NƯỚNG ẢNH (×1,5 trên FigmaSkin)
        // ============================================================

        /// <summary>Nướng như FigmaSkin.Bake nhưng ở cỡ ×<see cref="K"/>; lề (pad) trả về theo đơn vị khung. Dùng với <see cref="Place3"/>.</summary>
        private static Baked Bake3(string name, float w, float h, Slice slice, params Layer[] layers)
        {
            var b = Bake(name, w * K, h * K, slice, layers.Select(Scaled).ToArray());
            b.pad /= K;
            return b;
        }

        /// <summary>Gắn ảnh nướng vào khung như FigmaSkin.Place, đặt lại hệ số điểm ảnh cho đúng ×K.</summary>
        private static Image Place3(RectTransform frame, Baked b, string name = "Bg", bool raycast = false)
        {
            var img = Place(frame, b, name, raycast);
            img.pixelsPerUnitMultiplier = PixelsPerUnit;
            return img;
        }

        /// <summary>Hug của ShopBuilder tự Place ảnh nền với hệ số cũ — chỉnh lại các "Bg" bên trong.</summary>
        private static void FixPixels(RectTransform root)
        {
            foreach (var img in root.GetComponentsInChildren<Image>(true))
                if (img.name == "Bg" && img.sprite != null && img.type != Image.Type.Simple) img.pixelsPerUnitMultiplier = PixelsPerUnit;
        }

        private static Layer Scaled(Layer l)
        {
            var n = new Layer
            {
                rect = new Rect(l.rect.x * K, l.rect.y * K, l.rect.width * K, l.rect.height * K),
                radius = l.radius * K, circle = l.circle, fill = l.fill, stroke = l.stroke, strokeW = l.strokeW * K, align = l.align,
                ellipse = l.ellipse, hasClip = l.hasClip,
                clipRect = new Rect(l.clipRect.x * K, l.clipRect.y * K, l.clipRect.width * K, l.clipRect.height * K),
                clipRadius = l.clipRadius * K, radial = l.radial, lineW = l.lineW * K, diagonal = l.diagonal, horizontal = l.horizontal,
            };
            n.fx = l.fx.Select(f => new Fx { inner = f.inner, color = f.color, offset = f.offset * K, blur = f.blur * K, spread = f.spread * K }).ToArray();
            if (l.lines != null) n.lines = l.lines.Select(pl => pl.Select(p => p * K).ToArray()).ToArray();
            return n;
        }

        // ============================================================
        //  CHỮ: viền theo màu đậm
        // ============================================================

        private static readonly Dictionary<string, Material> Outlines = new Dictionary<string, Material>();

        /// <summary>Kiểu chữ viền theo mockup B7 (text-shadow): cỡ chữ tính viền + độ dày viền + độ lệch bóng, đơn vị px mockup.</summary>
        private enum OutlineStyle
        {
            /// <summary>Nhãn "MÀN n" 13 + tên màn thẻ vừa 16: "0 2px 0 + viền 1px" → tính ở cỡ 14,5.</summary>
            Mong,
            /// <summary>Tên màn thẻ ở tâm 22: "0 3px 0 + viền 2px".</summary>
            Day22,
            /// <summary>Tiêu đề "Hướng dẫn" 40: "0 3px 0 + viền 2px".</summary>
            Day40,
        }

        /// <summary>
        /// Vật liệu chữ trắng viền + bóng màu <paramref name="hex"/> (Assets/Fonts/Coinpybara SDF - ChonMan XXXXXX Kieu.mat),
        /// mỗi màu × kiểu một cái — viền tính theo px nên chữ 13 và chữ 40 cần vật liệu khác nhau (xem <see cref="TmpStroke"/>).
        /// </summary>
        private static Material Outline(string hex, OutlineStyle style)
        {
            string key = $"{hex.TrimStart('#').ToUpperInvariant()} {style}";
            if (Outlines.TryGetValue(key, out var cached) && cached != null) return cached;
            var font = GS.Font;
            string path = Path.ChangeExtension(UIKit.FontPath, null) + $" - ChonMan {key}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(font.material);
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.mainTexture = font.material.mainTexture;   // atlas có thể đã đổi khi font dựng lại
            bool ok = style switch
            {
                OutlineStyle.Mong => TmpStroke.Apply(mat, font, Hex(hex), 14.5f, 1f, 2f, Who),
                OutlineStyle.Day22 => TmpStroke.Apply(mat, font, Hex(hex), 22f, 2f, 3f, Who),
                _ => TmpStroke.Apply(mat, font, Hex(hex), 40f, 2f, 3f, Who),
            };
            if (!ok) return null;
            Outlines[key] = mat;
            return mat;
        }

        private static string HexOf(Color c) => "#" + ColorUtility.ToHtmlStringRGB(c);

        // ============================================================
        //  ẢNH DÙNG CHUNG
        // ============================================================

        /// <summary>Ảnh nướng dùng lại cho mọi thẻ (cùng bộ màu thì cùng ảnh).</summary>
        private sealed class Art
        {
            public Baked softShadow, ring, mask, cardShadow, pill;
            public Sprite halo;
            public readonly Dictionary<string, Baked> body = new Dictionary<string, Baked>();
            public readonly Dictionary<string, Baked> hard = new Dictionary<string, Baked>();
            public readonly Dictionary<string, Baked> badge = new Dictionary<string, Baked>();
            public readonly Dictionary<string, Baked> start = new Dictionary<string, Baked>();
            public Material foilMat, sheenMat;
        }

        private static Art BakeArt()
        {
            var a = new Art();
            const string white = "#FFFFFF";

            // Bóng mờ của thẻ thường: 0 10 18 rgba(0,0,0,.18) — chỉ phần ngoài hình (phần tô trong suốt nên bóng không lộ qua thẻ).
            a.softShadow = Bake3("TS_BongMo", 60, 72, Slice.Full,
                RR(0, 0, 60, 72, 22, Solid("#000000", 0f), null, 0f, Align.Inside, Drop("#000000", 0.18f, 0, 10, 18)));
            // Vành trắng 0 0 0 5 rgba(255,255,255,.5) (trên) + quầng 0 0 28 rgba(255,255,255,.75) (dưới) — thẻ đang tới ở tâm.
            a.ring = Bake3("TS_Quang", 60, 72, Slice.Full,
                RR(0, 0, 60, 72, 22, Solid("#000000", 0f), null, 0f, Align.Inside,
                   Drop(white, 0.75f, 0, 0, 28), Drop(white, 0.5f, 0, 0, 0, 5)));
            // Hình bo góc 19 (= 22 − viền 3): vùng cắt ruột thẻ + hình làm mask cho ánh lấp lánh.
            a.mask = Bake3("TS_Vung", 60, 72, Slice.Full, RR(0, 0, 60, 72, 19, Solid(white)));
            // Bóng drop-shadow(0 6 8 rgba(0,0,0,.45)) của ảnh lá bài (bo ~7% bề rộng lá).
            a.cardShadow = Bake3("TS_BongLa", 24, 40, Slice.Full,
                RR(0, 0, 24, 40, 4, Solid("#000000", 0f), null, 0f, Align.Inside, Drop("#000000", 0.45f, 0, 6, 8)));
            // Viên thuốc trắng: chấm phân trang + quầng 3 px của chấm đang ở tâm.
            a.pill = Bake3("TS_Cham", 24, 12, Slice.Full, RR(0, 0, 24, 12, 6, Solid(white)));
            // Quầng sáng ellipse sau xoè bài: radial-gradient(ellipse, rgba(255,255,255,.45) 0%, trong suốt 70%) — 70% của bán kính
            // tới góc xa nhất ≈ 0,99 bán kính ellipse nội tiếp.
            a.halo = BakePixels("TS_QuangElip", 128, 80, "ellipse|.45|.99", (x, y) =>
            {
                float u = ((x + 0.5f) / 128f - 0.5f) * 2f, v = ((y + 0.5f) / 80f - 0.5f) * 2f;
                return new Color(1f, 1f, 1f, 0.45f * Mathf.Clamp01(1f - Mathf.Sqrt(u * u + v * v) / 0.99f));
            }).sprite;

            foreach (var t in TutorialTheme.All)
            {
                string dark = HexOf(t.dark);
                // Nền thẻ: gradient dọc 0 / 45 / 100%, viền trắng 3, highlight inset 0 3 0 rgba(255,255,255,.4) trong viền.
                // Cao 290 (cỡ lớn) để gradient của vùng giữa co giãn đúng tỉ lệ khi thẻ thấp hơn; rộng 60 vì gradient chỉ chạy dọc.
                a.body[t.name] = Bake3("TS_Than_" + t.name, 60, 290, Slice.Full,
                    RR(0, 0, 60, 290, 22, V(HexOf(t.top), 0f, HexOf(t.mid), 0.45f, HexOf(t.bottom), 1f), Solid(white), 3f, Align.Inside),
                    RR(3, 3, 54, 284, 19, null, null, 0f, Align.Inside, Inner(white, 0.4f, 0, 3, 0)));
                // Bóng khối 0 5 0 <đậm> nằm DƯỚI vành + quầng (CSS: vành liệt kê trước nên nằm trên bóng khối).
                a.hard[t.name] = Bake3("TS_Cung_" + t.name, 60, 72, Slice.Full,
                    RR(0, 0, 60, 72, 22, Solid("#000000", 0f), null, 0f, Align.Inside, Drop(dark, 1f, 0, 5, 0)));
                // Huy hiệu thưởng cao 30: bo 16, viền 3 #FFD54A, nền #FFFFFF → #FFF3D2, bóng 0 4 0 <đậm>.
                a.badge[t.name] = Bake3("TS_Huy_" + t.name, 44, 30, Slice.Horizontal,
                    RR(0, 0, 44, 30, 16, V("#FFFFFF", "#FFF3D2"), Solid("#FFD54A"), 3f, Align.Inside, Drop(dark, 1f, 0, 4, 0)));
                // Nút BẮT ĐẦU 210×44: bo 16, #FFFFFF → #E6EEF7, inset 0 −3 0 rgba(0,0,0,.06) + bóng 0 4 0 <đậm>.
                a.start[t.name] = Bake3("TS_BatDau_" + t.name, 44, 44, Slice.Horizontal,
                    RR(0, 0, 44, 44, 16, V("#FFFFFF", "#E6EEF7"), null, 0f, Align.Inside,
                       Drop(dark, 1f, 0, 4, 0), Inner("#000000", 0.06f, 0, -3, 0)));
            }

            a.foilMat = CardFoilAssets.FoilMaterial();
            a.sheenMat = CardFoilAssets.SheenMaterial();
            return a;
        }

        // ============================================================
        //  SCENE
        // ============================================================

        private static void BuildScene(Scene scene, TutorialCatalog catalog, List<TutorialLevelData> levels,
                                       Texture2D pattern, Sprite mascotSprite, Sprite quytSprite)
        {
            var art = BakeArt();

            var cam = BuildCamera(scene);
            var es = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            SceneManager.MoveGameObjectToScene(es, scene);

            var root = BuildCanvas(scene, cam);
            var ctrl = root.gameObject.AddComponent<TutorialSelectController>();
            var so = new SerializedObject(ctrl);
            so.FindProperty("catalog").objectReferenceValue = catalog;
            so.FindProperty("menuScene").stringValue = SceneOrder.MenuSceneName;
            so.FindProperty("loadingScene").stringValue = "Loading";

            BuildBackground(root, pattern);

            // Khung nội dung trong vùng an toàn; nền ở trên nằm ngoài nên vẫn phủ kín màn hình.
            var safe = UIKit.Stretch(root, "SafeArea");
            safe.gameObject.AddComponent<SafeAreaFitter>();
            var frame = UIKit.MakeRect(safe, "Khung", Mid, Mid, Mid, Vector2.zero, new Vector2(FrameW, FrameH));
            frame.gameObject.AddComponent<FitFrame>();

            BuildHeader(frame, so, quytSprite);
            BuildBand(frame, ctrl, so, levels, art);
            BuildPager(frame, so, levels.Count, art);
            BuildMascot(frame, so, mascotSprite);
            BuildTransition(root, so);
            so.ApplyModifiedPropertiesWithoutUndo();

            // Mọi thứ nằm ở lớp UI để camera riêng chỉ vẽ đúng màn này.
            int ui = LayerMask.NameToLayer("UI");
            foreach (var t in root.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = ui;
            cam.cullingMask = 1 << ui;

            // Lưu scene ở trạng thái như mockup (màn 4 đang tới, 1–3 đã xong, còn lại khoá); lúc chạy controller tự đặt lại theo tiến trình thật.
            ctrl.EditorPreview(Mathf.Min(3, levels.Count - 1));
        }

        private static Camera BuildCamera(Scene scene)
        {
            // Camera phối cảnh riêng: chỉ vẽ UI của scene này (lớp UI), nền màu xanh đáy gradient. Không cần đèn (toàn UI).
            // AudioListener: màn hình chính (camera + AudioListener của nó) bị tắt khi scene này mở chồng — như màn Nhân vật.
            var go = new GameObject("TutorialSelect Camera", typeof(Camera), typeof(AudioListener));
            go.tag = "MainCamera";
            var cam = go.GetComponent<Camera>();
            cam.orthographic = false;
            cam.fieldOfView = Fov;
            cam.nearClipPlane = 0.3f;
            cam.farClipPlane = 100f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Hex("#2A82CC");
            go.transform.position = Vector3.zero;
            go.transform.rotation = Quaternion.identity;
            SceneManager.MoveGameObjectToScene(go, scene);
            return cam;
        }

        private static RectTransform BuildCanvas(Scene scene, Camera cam)
        {
            var go = new GameObject("[Canvas_ChonMan]", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = cam;
            canvas.planeDistance = 10f;
            canvas.sortingOrder = 10;
            var sc = go.GetComponent<CanvasScaler>();
            sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            sc.referenceResolution = new Vector2(FrameW, FrameH);
            sc.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            SceneManager.MoveGameObjectToScene(go, scene);
            return (RectTransform)go.transform;
        }

        // ============================================================
        //  NỀN (mục 2.1)
        // ============================================================

        private static void BuildBackground(RectTransform root, Texture2D pattern)
        {
            var nen = UIKit.Stretch(root, "Nen");

            // Gradient chéo 135°: #86CFFF 0% → #3FA9F0 48% → #2A82CC 100%. Toạ độ chiếu (x·W + y·H)/(W + H) như CSS trên khung 1200×540,
            // ảnh nhỏ giãn ra phủ màn (gradient mượt nên không cần nhiều điểm ảnh).
            var g = G(0f, "#86CFFF", 1f, 0.48f, "#3FA9F0", 1f, 1f, "#2A82CC", 1f);
            var bg = BakePixels("TS_Nen", 256, 116, "nen135|" + g, (x, y) =>
            {
                float u = (x + 0.5f) / 256f, v = 1f - (y + 0.5f) / 116f;
                return g.At((u * FrameW + v * FrameH) / (FrameW + FrameH));
            });
            var gradient = UIKit.Stretch(nen, "Gradient").gameObject.AddComponent<Image>();
            gradient.sprite = bg.sprite;
            gradient.raycastTarget = false;

            // Hoạ tiết thẻ + xúc xắc, opacity .14, trôi chéo 120 đơn vị / 7 s (PatternDrift; chỉ trôi ở Chất lượng Cao).
            var tile = UIKit.Stretch(nen, "HoaTiet");
            var raw = tile.gameObject.AddComponent<RawImage>();
            raw.texture = pattern;
            raw.color = new Color(1f, 1f, 1f, 0.14f);
            raw.raycastTarget = false;
            raw.uvRect = new Rect(0f, 0f, FrameW / 120f, FrameH / 120f);
            var drift = tile.gameObject.AddComponent<PatternDrift>();
            drift.tileSize = 120f;
            drift.period = 7f;

            // Quầng sáng toả giữa: radial-gradient(ellipse at 50% 55%, rgba(255,255,255,.22) 0%, trong suốt 60%) — ellipse "farthest-corner":
            // bán kính (600·√2, 297·√2) trên khung 1200×540.
            var glow = BakePixels("TS_NenQuang", 256, 116, "quang|.22|.6|.55", (x, y) =>
            {
                float u = (x + 0.5f) / 256f, v = 1f - (y + 0.5f) / 116f;
                float dx = (u - 0.5f) * FrameW / (600f * Mathf.Sqrt(2f));
                float dy = (v - 0.55f) * FrameH / (297f * Mathf.Sqrt(2f));
                float t = Mathf.Sqrt(dx * dx + dy * dy);
                return new Color(1f, 1f, 1f, 0.22f * (1f - Mathf.Clamp01(t / 0.6f)));
            });
            var glowImg = UIKit.Stretch(nen, "QuangSang").gameObject.AddComponent<Image>();
            glowImg.sprite = glow.sprite;
            glowImg.raycastTarget = false;
        }

        // ============================================================
        //  THANH ĐẦU (mục 2.2)
        // ============================================================

        private static void BuildHeader(RectTransform frame, SerializedObject so, Sprite quyt)
        {
            var head = GS.Box(frame, "ThanhDau", 64, 22, 1072, 60);

            // Nút ←: 56×56 bo 17, viền 3 trắng, nền #FFFFFF → #DCE6F1, bóng khối 0 4 0 #174F87 + 0 8 14 rgba(0,0,0,.3), mũi tên stroke 3.6 #2A7AC0.
            // SVG 28px (viewBox 24) đặt giữa nút: nét 3,6 × 28/24.
            var backBaked = Bake3("TS_NutQuayLai", 56, 56, Slice.None,
                RR(0, 0, 56, 56, 17, V("#FFFFFF", "#DCE6F1"), Solid("#FFFFFF"), 3f, Align.Inside,
                   Drop("#000000", 0.3f, 0, 8, 14), Drop("#174F87", 1f, 0, 4, 0)),
                Lines(3.6f * 28f / 24f, Solid("#2A7AC0"), SvgPath.Parse("M15 5l-7 7 7 7", 28f / 24f, new Vector2(14f, 14f))));
            var back = GS.Box(head, "NutQuayLai", 0, 2, 56, 56);
            var backBg = Place3(back, backBaked, "Bg", raycast: true);
            var backBtn = back.gameObject.AddComponent<Button>();
            backBtn.targetGraphic = backBg;
            so.FindProperty("backButton").objectReferenceValue = backBtn;

            // Tiêu đề: 40px, chữ trắng viền #174F87; cách nút 16.
            GS.FText(head, "TieuDe", 72, 0, 420, 60, 40, true, Color.white, TextAlignmentOptions.CaplineLeft, Outline("#174F87", OutlineStyle.Day40), "Hướng dẫn");

            // Ví Quýt sát phải: cao 46, bo 16, viền 3 #FFD54A, nền #FFFFFF → #FFF3D2, bóng 0 4 0 #174F87; padding 0 18 0 10 (trong viền 3), icon 30, gap 8, số 22.
            var walletBg = Bake3("TS_Vi", 44, 46, Slice.Horizontal,
                RR(0, 0, 44, 46, 16, V("#FFFFFF", "#FFF3D2"), Solid("#FFD54A"), 3f, Align.Inside, Drop("#174F87", 1f, 0, 4, 0)));
            var wallet = SB.Hug(head, "ViQuyt", 1072, 7, 46, Vector2.one, walletBg, 13, 21, 0, 0, 8);
            FixPixels(wallet);
            SB.HIcon(wallet, "BieuTuong", quyt, 30);
            var number = SB.HText(wallet, "So", "200", 22, true, Hex("#A34E00"), null);
            so.FindProperty("walletText").objectReferenceValue = number;
        }

        // ============================================================
        //  BĂNG THẺ (mục 2.3, 3)
        // ============================================================

        private static void BuildBand(RectTransform frame, TutorialSelectController ctrl, SerializedObject so,
                                      List<TutorialLevelData> levels, Art art)
        {
            var band = GS.Box(frame, "BangThe", 64, 122, 1072, 290);
            // Ảnh trong suốt hứng cú vuốt cả những chỗ giữa các thẻ.
            var catcher = band.gameObject.AddComponent<Image>();
            catcher.color = new Color(1f, 1f, 1f, 0f);
            catcher.raycastTarget = true;
            var swipe = band.gameObject.AddComponent<TutorialSelectBand>();
            var swipeSo = new SerializedObject(swipe);
            swipeSo.FindProperty("controller").objectReferenceValue = ctrl;
            swipeSo.ApplyModifiedPropertiesWithoutUndo();

            var list = new List<TutorialSelectCard>();
            foreach (var level in levels) list.Add(BuildCard(band, level, TutorialTheme.For(level.levelIndex), art));

            so.FindProperty("band").objectReferenceValue = band;
            var cards = so.FindProperty("cards");
            cards.arraySize = list.Count;
            for (int i = 0; i < list.Count; i++) cards.GetArrayElementAtIndex(i).objectReferenceValue = list[i];
        }

        private static TutorialSelectCard BuildCard(RectTransform band, TutorialLevelData level, TutorialTheme theme, Art art)
        {
            int n = level.levelIndex;
            string dark = HexOf(theme.dark);
            var root = UIKit.MakeRect(band, $"The_{n:00}", Mid, Mid, Mid, Vector2.zero,
                                      new Vector2(TutorialSelectCard.LargeW, TutorialSelectCard.LargeH));
            root.gameObject.AddComponent<CanvasGroup>();
            var card = root.gameObject.AddComponent<TutorialSelectCard>();

            // Nghieng: con xoay 3D, tâm xoay 50% 62% từ trên = pivot (0,5; 0,38).
            var tilt = UIKit.MakeRect(root, "Nghieng", Vector2.zero, Vector2.one, new Vector2(0.5f, 0.38f), Vector2.zero, Vector2.zero);
            var soft = Place3(tilt, art.softShadow, "BongMo");
            Place3(tilt, art.hard[theme.name], "Cung");
            var ring = Place3(tilt, art.ring, "Quang");
            var body = Place3(tilt, art.body[theme.name], "Than", raycast: true);

            // Vùng cắt bo góc: hình bo 19 thụt 3 so với mép thẻ (padding box), Mask stencil nên chạy được khi thẻ nghiêng 3D.
            var vung = UIKit.MakeRect(tilt, "Vung", Vector2.zero, Vector2.one, Mid, Vector2.zero, Vector2.zero);
            var pad = art.mask.pad;
            vung.offsetMin = new Vector2(3f - pad.x, 3f - pad.y);
            vung.offsetMax = new Vector2(-(3f - pad.z), -(3f - pad.w));
            var vungImg = vung.gameObject.AddComponent<Image>();
            Apply(vungImg, art.mask);
            vungImg.pixelsPerUnitMultiplier = PixelsPerUnit;
            vungImg.raycastTarget = false;
            vung.gameObject.AddComponent<Mask>().showMaskGraphic = false;

            // Giữa nền và ruột: ánh lấp lánh (CardFoil, sprite = hình thẻ làm mask). Chỉ bật cho thẻ đang tới lúc chạy.
            var foil = MaskShape(vung, "Foil", art);
            foil.material = art.foilMat;
            foil.gameObject.AddComponent<CardFoil>().tiltSource = tilt;
            foil.enabled = false;

            var sprites = level.intro.cards.Select(id => AssetDatabase.LoadAssetAtPath<Sprite>(TutorialArt.CardCopyDir + id + ".png")).ToList();
            var outline = Outline(dark, OutlineStyle.Mong);
            var outlineDay = Outline(dark, OutlineStyle.Day22);

            // ---------- Nhóm nhỏ 148×176 (cách tâm 2) ----------
            var small = Group(vung, "Nho", TutorialSelectCard.SmallW, TutorialSelectCard.SmallH);
            AddFan(small.rt, sprites.Take(1).ToList(), 74f, 77.5f, 84f, i => -6f, art);
            Label(small.rt, "MAN", $"MÀN {n}", 74f, 153.5f, 148f, 13f, outline);

            // ---------- Nhóm vừa 188×224 (cách tâm 1) ----------
            var mid = Group(vung, "Vua", TutorialSelectCard.MidW, TutorialSelectCard.MidH);
            AddFan(mid.rt, sprites.Take(1).ToList(), 94f, 81.5f, 108f, i => -6f, art);
            Label(mid.rt, "MAN", $"MÀN {n}", 94f, 159.5f, 158f, 13f, outline);
            var midTitle = Title(mid.rt, level.title, 94f, 190f, 158f, 38f, 11f, 16f, outline);
            midTitle.text = BalanceTwoLines(midTitle, level.title, 158f);

            // ---------- Nhóm lớn 244×290 (ở tâm) ----------
            var large = Group(vung, "Lon", TutorialSelectCard.LargeW, TutorialSelectCard.LargeH);
            var halo = C(large.rt, "QuangElip", 122f, 112f, 210f, 130f).gameObject.AddComponent<Image>();
            halo.sprite = art.halo;
            halo.raycastTarget = false;
            AddFan(large.rt, sprites, 122f, 112f, 102f, i => sprites.Count == 1 ? -6f : Mathf.Lerp(-10f, 10f, i / (float)(sprites.Count - 1)), art);
            Label(large.rt, "MAN", $"MÀN {n}", 122f, 186f, 210f, 13f, outline);
            Title(large.rt, level.title, 122f, 208f, 210f, 34f, 12f, 22f, outlineDay);

            // Huy hiệu thưởng + nút BẮT ĐẦU: chỉ thẻ đang tới (bật / tắt ở TutorialSelectCard.SetStatus).
            var extras = UIKit.MakeRect(large.rt, "ThuongVaNut", Vector2.zero, Vector2.one, Mid, Vector2.zero, Vector2.zero);
            var extrasGroup = extras.gameObject.AddComponent<CanvasGroup>();
            var reward = level.intro.rewards[0];
            var badge = SB.Hug(extras, "HuyHieu", 17, 15, 30, Vector2.up, art.badge[theme.name], 13, 19, 0, 0, 6);
            FixPixels(badge);
            SB.HIcon(badge, "BieuTuong", reward.icon, 22);
            var rewardText = SB.HText(badge, "Chu", reward.text, 15, true, Hex("#A34E00"), null);

            var startRt = GS.Box(extras, "NutBatDau", 17, 229, 210, 44);
            var startBg = Place3(startRt, art.start[theme.name], "Bg", raycast: true);
            var startBtn = startRt.gameObject.AddComponent<Button>();
            startBtn.targetGraphic = startBg;
            GS.FText(startRt, "Chu", 0, 0, 210, 44, 20, true, theme.accent, TextAlignmentOptions.Capline, null, "BẮT ĐẦU");

            // Vệt sáng quét: TRÊN ruột.
            var sheen = MaskShape(vung, "Sheen", art);
            sheen.material = art.sheenMat;
            sheen.gameObject.AddComponent<CardSheen>();
            sheen.enabled = false;

            // Khoá: rgba(28,38,66,.5) phủ lên TRÊN mọi thứ trong thẻ (bù Linear qua UIKit.DarkOverlay).
            var lockRt = UIKit.Stretch(vung, "Khoa");
            var lockImg = lockRt.gameObject.AddComponent<Image>();
            lockImg.color = UIKit.DarkOverlay(new Color(28f / 255f, 38f / 255f, 66f / 255f, 0.5f));
            lockImg.raycastTarget = false;
            lockRt.gameObject.SetActive(false);

            var cso = new SerializedObject(card);
            cso.FindProperty("level").objectReferenceValue = level;
            cso.FindProperty("tilt").objectReferenceValue = tilt;
            cso.FindProperty("softShadow").objectReferenceValue = soft;
            cso.FindProperty("ring").objectReferenceValue = ring;
            cso.FindProperty("body").objectReferenceValue = body;
            cso.FindProperty("smallGroup").objectReferenceValue = small.group;
            cso.FindProperty("midGroup").objectReferenceValue = mid.group;
            cso.FindProperty("largeGroup").objectReferenceValue = large.group;
            cso.FindProperty("foil").objectReferenceValue = foil;
            cso.FindProperty("sheen").objectReferenceValue = sheen;
            cso.FindProperty("lockOverlay").objectReferenceValue = lockRt.gameObject;
            cso.FindProperty("extras").objectReferenceValue = extrasGroup;
            cso.FindProperty("startButton").objectReferenceValue = startBtn;
            cso.FindProperty("rewardText").objectReferenceValue = rewardText;
            cso.ApplyModifiedPropertiesWithoutUndo();
            ring.enabled = false;
            return card;
        }

        /// <summary>Image phủ kín vùng cắt, sprite = hình thẻ bo góc (cho shader ánh sáng dùng làm mask).</summary>
        private static Image MaskShape(RectTransform vung, string name, Art art)
        {
            var rt = UIKit.Stretch(vung, name);
            var img = rt.gameObject.AddComponent<Image>();
            Apply(img, art.mask);
            img.pixelsPerUnitMultiplier = PixelsPerUnit;
            img.raycastTarget = false;
            return img;
        }

        private struct GroupRef { public RectTransform rt; public CanvasGroup group; }

        /// <summary>Nhóm ruột thiết kế ở cỡ w×h, đặt giữa thẻ; toạ độ con tính từ góc trên-trái của nhóm (y hướng xuống).</summary>
        private static GroupRef Group(RectTransform parent, string name, float w, float h)
        {
            var rt = UIKit.MakeRect(parent, name, Mid, Mid, Mid, Vector2.zero, new Vector2(w, h));
            var g = rt.gameObject.AddComponent<CanvasGroup>();
            g.blocksRaycasts = false;
            return new GroupRef { rt = rt, group = g };
        }

        /// <summary>RectTransform đặt theo TÂM (cx, cy) trong nhóm, pivot giữa — xoay quanh tâm.</summary>
        private static RectTransform C(RectTransform parent, string name, float cx, float cy, float w, float h)
            => UIKit.MakeRect(parent, name, TL, TL, Mid, new Vector2(cx, -cy), new Vector2(w, h));

        /// <summary>
        /// Xoè các lá bài, lá sau đè lá trước −38, canh giữa tại (cx, cy); mỗi lá cao <paramref name="h"/>, xoay theo góc CSS
        /// (CSS dương = theo chiều kim đồng hồ, Unity z dương ngược lại → đảo dấu), kèm bóng drop 0 6 8 rgba(0,0,0,.45) xoay cùng lá.
        /// </summary>
        private static void AddFan(RectTransform group, List<Sprite> sprites, float cx, float cy, float h,
                                   System.Func<int, float> cssAngle, Art art)
        {
            const float overlap = 38f;
            var widths = sprites.Select(s => h * s.rect.width / s.rect.height).ToList();
            float total = widths.Sum() - overlap * (sprites.Count - 1);
            float x = cx - total * 0.5f;
            for (int i = 0; i < sprites.Count; i++)
            {
                var holder = C(group, $"La_{i + 1}", x + widths[i] * 0.5f, cy, widths[i], h);
                x += widths[i] - overlap;
                holder.localEulerAngles = new Vector3(0f, 0f, -cssAngle(i));
                Place3(holder, art.cardShadow, "Bong");
                var imgRt = UIKit.Stretch(holder, "Anh");
                var img = imgRt.gameObject.AddComponent<Image>();
                img.sprite = sprites[i];
                img.raycastTarget = false;
            }
        }

        private static TextMeshProUGUI Label(RectTransform group, string name, string text, float cx, float cy, float w, float size, Material outline)
            => GS.FText(group, name, cx - w * 0.5f, cy - 11f, w, 22f, size, true, Color.white, TextAlignmentOptions.Capline, outline, text);

        /// <summary>Tên màn: tự co chữ cho vừa khung (tên dài như màn 3 xuống hai dòng), canh giữa.</summary>
        private static TextMeshProUGUI Title(RectTransform group, string text, float cx, float cy, float w, float h,
                                              float minSize, float maxSize, Material outline)
        {
            var t = GS.FText(group, "Ten", cx - w * 0.5f, cy - h * 0.5f, w, h, maxSize, true, Color.white, TextAlignmentOptions.Center, outline, text);
            t.enableAutoSizing = true;
            t.fontSizeMin = minSize;
            t.fontSizeMax = maxSize;
            return t;
        }

        /// <summary>
        /// <c>text-wrap: balance</c> (mục 3.1) cho tối đa hai dòng: tên không vừa một dòng ở cỡ lớn nhất thì ngắt ở khoảng trắng
        /// cho hai dòng dài gần bằng nhau (TextMeshPro chỉ tự ngắt khi dòng đầu đã đầy, kiểu "Thẻ Bảo Vật và cách nhận / bảo vật").
        /// </summary>
        private static string BalanceTwoLines(TMP_Text t, string text, float width)
        {
            if (string.IsNullOrEmpty(text) || text.IndexOf(' ') < 0) return text;
            float W(string s) => t.GetPreferredValues(s, Mathf.Infinity, Mathf.Infinity).x;
            if (W(text) <= width) return text;
            string best = text;
            float bestW = float.MaxValue;
            for (int i = text.IndexOf(' '); i >= 0; i = text.IndexOf(' ', i + 1))
            {
                string a = text.Substring(0, i), b = text.Substring(i + 1);
                float w = Mathf.Max(W(a), W(b));
                if (w < bestW) { bestW = w; best = a + "\n" + b; }
            }
            return best;
        }

        // ============================================================
        //  THANH PHÂN TRANG (mục 2.4)
        // ============================================================

        private static void BuildPager(RectTransform frame, SerializedObject so, int count, Art art)
        {
            var pager = GS.Box(frame, "PhanTrang", 64, 456, 1072, 44);

            // Chiều ngang: nút 44 · gap 18 · dãy chấm (mỗi chấm 12, một chấm dài 34, gap 8) · gap 18 · nút 44, canh giữa.
            float dotsW = count * 12f + 22f + (count - 1) * 8f;
            float left = (1072f - (44f + 18f + dotsW + 18f + 44f)) * 0.5f;
            float dotsLeft = left + 44f + 18f;

            var prev = ArrowButton(pager, "NutTruoc", left, "M15 5l-7 7 7 7");
            var next = ArrowButton(pager, "NutSau", dotsLeft + dotsW + 18f, "M9 5l7 7-7 7");
            so.FindProperty("prevButton").objectReferenceValue = prev;
            so.FindProperty("nextButton").objectReferenceValue = next;
            so.FindProperty("prevGroup").objectReferenceValue = prev.gameObject.AddComponent<CanvasGroup>();
            so.FindProperty("nextGroup").objectReferenceValue = next.gameObject.AddComponent<CanvasGroup>();

            var dots = so.FindProperty("dots");
            var fills = so.FindProperty("dotFills");
            var halos = so.FindProperty("dotHalos");
            dots.arraySize = fills.arraySize = halos.arraySize = count;
            for (int i = 0; i < count; i++)
            {
                var dot = UIKit.MakeRect(pager, $"Cham_{i + 1:00}", TL, TL, new Vector2(0f, 0.5f),
                                         new Vector2(dotsLeft + i * 20f, -22f), new Vector2(12f, 12f));
                // Quầng 0 0 0 3 rgba(255,255,255,.35) — nằm dưới hình tô.
                var haloRt = UIKit.MakeRect(dot, "Quang", Vector2.zero, Vector2.one, Mid, Vector2.zero, Vector2.zero);
                haloRt.offsetMin = new Vector2(-3f, -3f);
                haloRt.offsetMax = new Vector2(3f, 3f);
                var halo = Place3(haloRt, art.pill, "Bg");
                halo.color = new Color(1f, 1f, 1f, 0f);
                halo.enabled = false;
                var fill = Place3(dot, art.pill, "Bg");
                fill.color = new Color(1f, 1f, 1f, 0.35f);
                dots.GetArrayElementAtIndex(i).objectReferenceValue = dot;
                fills.GetArrayElementAtIndex(i).objectReferenceValue = fill;
                halos.GetArrayElementAtIndex(i).objectReferenceValue = halo;
            }
            so.FindProperty("dotsLeft").floatValue = dotsLeft;
        }

        /// <summary>Nút tròn 44: viền 3 trắng, nền #FFFFFF → #DCE6F1, bóng 0 3 0 #174F87, mũi tên SVG 20px nét 3,6 × 20/24 #2A7AC0.</summary>
        private static Button ArrowButton(RectTransform pager, string name, float x, string path)
        {
            var baked = Bake3("TS_" + name, 44, 44, Slice.None,
                Circle(0, 0, 44, V("#FFFFFF", "#DCE6F1"), Solid("#FFFFFF"), 3f, Align.Inside, Drop("#174F87", 1f, 0, 3, 0)),
                Lines(3.6f * 20f / 24f, Solid("#2A7AC0"), SvgPath.Parse(path, 20f / 24f, new Vector2(12f, 12f))));
            var rt = GS.Box(pager, name, x, 0, 44, 44);
            var bg = Place3(rt, baked, "Bg", raycast: true);
            var btn = rt.gameObject.AddComponent<Button>();
            btn.targetGraphic = bg;
            // Vùng chạm ≥ 44 (nút đúng 44): không nới thêm.
            return btn;
        }

        // ============================================================
        //  MỐC "BẠN ĐANG Ở ĐÂY" + CHUYỂN CẢNH
        // ============================================================

        private static void BuildMascot(RectTransform frame, SerializedObject so, Sprite sprite)
        {
            // Mockup: 676,86 cỡ 64×64 khi thẻ đang tới (244×290) ở tâm; controller đặt lại theo thẻ + co theo cỡ thẻ.
            var rt = UIKit.MakeRect(frame, "Moc", TL, TL, Mid, new Vector2(676f + 32f, -(86f + 32f)), new Vector2(64f, 64f));
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.preserveAspect = true;
            img.raycastTarget = false;
            so.FindProperty("mascot").objectReferenceValue = rt;
            so.FindProperty("mascotGroup").objectReferenceValue = rt.gameObject.AddComponent<CanvasGroup>();
        }

        private static void BuildTransition(RectTransform root, SerializedObject so)
        {
            // Bản sao nền thẻ phóng ra phủ kín màn (con của Canvas, ngoài khung). Ảnh + lề gán lúc chạy theo thẻ được chọn.
            var tr = UIKit.MakeRect(root, "ChuyenCanh", Mid, Mid, Mid, Vector2.zero, new Vector2(100f, 100f));
            var body = UIKit.Stretch(tr, "Than").gameObject.AddComponent<Image>();
            body.type = Image.Type.Sliced;
            body.raycastTarget = true;   // chặn chạm xuyên xuống băng thẻ trong lúc chuyển cảnh
            tr.gameObject.SetActive(false);
            so.FindProperty("transition").objectReferenceValue = tr;
            so.FindProperty("transitionBody").objectReferenceValue = body;
        }
    }
}
