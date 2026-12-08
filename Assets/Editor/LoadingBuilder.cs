using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Coinpybara.Loading;
using Coinpybara.UI;
using static Coinpybara.EditorTools.UIKit;

namespace Coinpybara.EditorTools
{
    /// <summary>
    /// Dựng scene màn Loading (Assets/Scenes/Loading.unity) — menu Coinpybara ▸ Dựng màn Loading + Đăng nhập.
    /// Cùng scene: Canvas Đăng nhập (LoginBuilder, HANDOFF Đăng nhập) — cần prefab hộp báo (Dựng hộp báo) có trước.
    /// Scene kế tiếp là màn hình chính (tên đọc từ catalog Hướng dẫn, chưa có thì "MainMenu").
    ///
    /// Bố cục theo bản bàn giao Figma <c>Loading_Mockup</c> (Phụ lục 17 của walkthrough). Mọi toạ độ dưới đây
    /// là px ở 1920×1080, gốc góc trên trái như Figma; hàm <see cref="FromBottom"/> đổi sang anchoredPosition.
    ///
    /// ẢNH: Assets/Sprites/UI/Loading/ — BG_Loading, Bar_Track, Bar_Fill, Logo, Capy/Capy_Run_01..12 (frame lẻ).
    /// Logo: Logo.png (logo thật, 22/10/2026), hiện rộng <see cref="LogoWidth"/>, cao theo tỉ lệ ảnh. Đổi logo thì đè file
    /// hoặc sửa <see cref="LogoFile"/>, rồi chạy lại menu.
    ///
    /// Scene là đồ sinh ra: chạy lại là dựng mới hoàn toàn. Chữ mẹo/trạng thái nằm ở asset
    /// <see cref="TextsPath"/> và KHÔNG bị ghi đè khi chạy lại.
    /// Bước Loading dựng AudioService (FMOD) từ SoundCatalog (mixer Unity MainMixer.mixer đã bỏ — rà lỗi 02/12, Đợt C).
    /// </summary>
    internal static class LoadingBuilder
    {
        private const string Who = "LoadingBuilder";

        internal const string ScenePath = "Assets/Scenes/Loading.unity";
        private const string ArtDir = "Assets/Sprites/UI/Loading/";
        private const string LogoFile = "Logo.png";
        private const string CapyDir = ArtDir + "Capy/";
        private const string GeneratedDir = ArtDir + "Generated";
        private const string TextsPath = "Assets/Data/LoadingTips.asset";

        private static readonly Color ColNavy = new Color(0.118f, 0.227f, 0.373f);   // #1E3A5F

        // ---------- Bố cục (px ở 1920×1080, gốc trên trái) ----------
        private const float BarX = 360f, BarY = 870f, BarW = 1200f, BarH = 56f;
        private const float FillInset = 6f, FillH = 44f;
        private const float CapySize = 180f;
        /// <summary>Chân capy ở y = 480/512 của frame → pivot cách đáy 32/512.</summary>
        private const float CapyPivotY = 32f / 512f;
        private const float LabelX = 370f, LabelTop = 934f, LabelSize = 34f;
        private const float PercentRight = 1550f, PercentTop = 930f, PercentSize = 38f;
        private const float TipSize = 30f;
        // Logo gốc 3520×1504 → 640×273, nằm ở y 40–313: gọn trên mái quầy đấu giá của BG_Loading (mái bắt đầu ~y 300).
        // Rộng 760 thì chữ đè lên mép mái.
        private const float LogoTop = 40f, LogoWidth = 640f;
        private const float ShadeTop = 700f;
        private const float VersionRight = 30f, VersionSize = 22f;
        /// <summary>
        /// Đường đáy chung của chân trang (user chốt 06/12/2026): đáy logo FMOD = chân chữ mẹo = chân chữ số phiên bản = chân chữ "Gặp sự cố…"
        /// (LoginBuilder), cách đáy vùng an toàn 26 như các bảng đáy trong ván. Chữ căn Baseline: chân chữ nằm giữa ô cao FmodLogoHeight.
        /// </summary>
        internal const float FooterBaseline = 26f;
        /// <summary>Logo FMOD góc dưới trái (giấy phép FMOD, 30/11/2026): cách lề như số phiên bản, cao 40.</summary>
        internal const float FmodLogoLeft = 30f, FmodLogoHeight = 40f;
        /// <summary>Logo trắng của gói FMOD for Unity — chép sang thư mục ảnh Loading để dùng làm Sprite (ảnh gốc là ảnh Editor).</summary>
        private const string FmodLogoSource = "Assets/Plugins/FMOD/images/FMODLogoWhite.png";
        private const string FmodLogoFile = "FMOD_Logo_White.png";

        /// <summary>Chép logo FMOD (nếu chưa có) rồi nạp làm Sprite. Thiếu ảnh gốc (chưa cài FMOD for Unity) thì báo lỗi, trả null.</summary>
        private static Sprite FmodLogo()
        {
            string path = ArtDir + FmodLogoFile;
            if (AssetDatabase.LoadAssetAtPath<Texture2D>(path) == null)
            {
                if (AssetDatabase.LoadAssetAtPath<Texture2D>(FmodLogoSource) == null || !AssetDatabase.CopyAsset(FmodLogoSource, path))
                {
                    Debug.LogError($"[{Who}] Không chép được logo FMOD từ {FmodLogoSource} — cài gói FMOD for Unity rồi chạy lại menu. " +
                                   "Giấy phép FMOD bắt buộc hiện logo lúc mở game.");
                    return null;
                }
            }
            return LoadSprite(path);
        }

        [MenuItem("Coinpybara/Dựng màn Loading + Đăng nhập", false, 22)]
        private static void Build()
        {
            // AudioService (tạo ở bước Loading) cần danh mục âm — HANDOFF Âm thanh đợt 1.
            if (AssetDatabase.LoadAssetAtPath<Coinpybara.Audio.SoundCatalog>(SoundBuilder.CatalogPath) == null)
            {
                Debug.LogError($"[{Who}] Chưa có {SoundBuilder.CatalogPath} — chạy Coinpybara ▸ Âm thanh ▸ Dựng danh mục âm thanh trước.");
                return;
            }
            // Hộp báo (mất mạng, bảo trì…) tạo từ Resources lúc chạy — HANDOFF Đăng nhập mục 4.4.
            if (!NoticeDialogBuilder.Exists)
            {
                Debug.LogError($"[{Who}] Chưa có {NoticeDialogBuilder.PrefabPath} — chạy Coinpybara ▸ Dựng hộp báo trước.");
                return;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            string next = SceneOrder.MenuSceneName;
            string path = BuildLoadingScene(next);
            SceneOrder.Apply();
            Debug.Log($"<color=#FFB347>[{Who}] Xong.</color> Màn Loading: {path}, chuyển sang \"{next}\". " +
                      "Mở scene này rồi bấm Play để chạy đủ luồng." +
                      (TutorialBuilder.FindScenePath(next) == null ? $" Chưa có scene \"{next}\" — chạy Coinpybara ▸ Dựng màn hình chính." : ""));
        }

        /// <summary>Dựng lại scene Loading. Trả về đường dẫn scene, hoặc null nếu không dựng được.</summary>
        internal static string BuildLoadingScene(string nextScene)
        {
            if (!File.Exists(ArtDir + "BG_Loading.png"))
                Debug.LogWarning($"[{Who}] Không thấy ảnh trong {ArtDir} — màn Loading dựng bằng ô màu thay.");

            var font = LoadFont(Who);
            var outline = MainMenuBuilder.GetOrCreateOutlineMaterial(font);
            var texts = EnsureTexts();

            var rebuild = SceneRebuild.Begin(ScenePath);
            if (rebuild == null) return ScenePath;   // bấm Huỷ ở hộp hỏi lưu
            var scene = rebuild.Scene;

            // Canvas Overlay không cần máy quay, nhưng thiếu máy quay thì Game view báo "No cameras rendering",
            // thiếu AudioListener thì nhạc menu ở màn Loading không phát.
            var camGo = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            camGo.tag = "MainCamera";
            var cam = camGo.GetComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = ColNavy;
            cam.cullingMask = 0;
            SceneManager.MoveGameObjectToScene(camGo, scene);

            // Màn Đăng nhập + hộp báo có nút bấm, ô nhập → cần EventSystem.
            var es = new GameObject("EventSystem", typeof(UnityEngine.EventSystems.EventSystem), typeof(UnityEngine.EventSystems.StandaloneInputModule));
            SceneManager.MoveGameObjectToScene(es, scene);

            var root = MakeCanvasRoot("[Canvas_Loading]", 0);
            root.GetComponent<CanvasScaler>().matchWidthOrHeight = 1f;   // khớp theo chiều cao: màn 20:9 chỉ rộng thêm hai bên
            Object.DestroyImmediate(root.GetComponent<GraphicRaycaster>());   // không có gì để bấm, chạm màn hình đọc bằng Input
            SceneManager.MoveGameObjectToScene(root.gameObject, scene);

            BuildUI(root, font, outline, texts, nextScene);

            rebuild.End();
            AssetDatabase.Refresh();
            return ScenePath;
        }

        // ============================================================
        //  UI
        // ============================================================

        private static void BuildUI(RectTransform root, TMP_FontAsset font, Material outline, LoadingTips texts,
                                    string nextScene)
        {
            // ---- Nền: phủ kín mọi tỉ lệ màn hình (Envelope) ----
            var bgSprite = LoadSprite(ArtDir + "BG_Loading.png");
            var bg = Img(root, "BG", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1920, 1080),
                         bgSprite != null ? Color.white : new Color(0.62f, 0.85f, 1f));
            bg.sprite = bgSprite;
            bg.raycastTarget = false;
            var fit = bg.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fit.aspectRatio = 1920f / 1080f;

            // ---- Dải tối dần ở nửa dưới cho chữ trắng dễ đọc ----
            var shade = MakeRect(root, "BottomShade", Vector2.zero, new Vector2(1f, 0f), new Vector2(0.5f, 0f),
                                 Vector2.zero, new Vector2(0f, 1080f - ShadeTop)).gameObject.AddComponent<Image>();
            shade.sprite = ShadeSprite();
            shade.color = shade.sprite != null ? Color.white : new Color(ColNavy.r, ColNavy.g, ColNavy.b, 0.3f);
            shade.raycastTarget = false;

            var safe = Stretch(root, "SafeArea");
            safe.gameObject.AddComponent<SafeAreaFitter>();

            // ---- Logo ----
            var logoSprite = LoadSprite(ArtDir + LogoFile);
            RectTransform logoRt = null;
            if (logoSprite != null)
            {
                var logo = MakeRect(safe, "Logo", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                                    new Vector2(0f, -LogoTop), new Vector2(LogoWidth, LogoWidth * logoSprite.rect.height / logoSprite.rect.width))
                           .gameObject.AddComponent<Image>();
                logo.sprite = logoSprite;
                logoRt = logo.rectTransform;
                logo.raycastTarget = false;
            }

            // ---- Thanh: neo giữa đáy, gốc ở góc trên trái rãnh ----
            var barRt = MakeRect(safe, "Bar", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 1f),
                                 FromBottom(BarX, BarY), new Vector2(BarW, BarH));

            var track = Stretch(barRt, "Track").gameObject.AddComponent<Image>();
            track.raycastTarget = false;
            if (!Skin(track, LoadFrameAt(ArtDir + "Bar_Track.png", new Vector4(28, 0, 28, 0), Who), 1f))
                track.color = new Color(ColNavy.r, ColNavy.g, ColNavy.b, 0.8f);

            var fillRt = MakeRect(barRt, "Fill", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                                  new Vector2(FillInset, -FillInset), new Vector2(FillH, FillH));
            var fill = fillRt.gameObject.AddComponent<Image>();
            fill.raycastTarget = false;
            // Sliced, không dùng Filled: Filled cắt mất đầu bo tròn.
            if (!Skin(fill, LoadFrameAt(ArtDir + "Bar_Fill.png", new Vector4(22, 0, 22, 0), Who), 1f))
                fill.color = new Color(0.30f, 0.78f, 0.60f);

            var capyRt = MakeRect(barRt, "Capy", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0.5f, CapyPivotY),
                                  Vector2.zero, new Vector2(CapySize, CapySize));
            var bodyRt = MakeRect(capyRt, "Body", Vector2.zero, Vector2.one, new Vector2(0.5f, CapyPivotY), Vector2.zero, Vector2.zero);
            var body = bodyRt.gameObject.AddComponent<Image>();
            body.raycastTarget = false;
            body.preserveAspect = true;
            var frames = LoadCapyFrames();
            if (frames.Length > 0) body.sprite = frames[0];
            else body.color = new Color(0.75f, 0.50f, 0.30f);
            var runner = capyRt.gameObject.AddComponent<CapyRunner>();
            Wire(runner, so =>
            {
                so.FindProperty("body").objectReferenceValue = body;
                var arr = so.FindProperty("frames");
                arr.arraySize = frames.Length;
                for (int i = 0; i < frames.Length; i++) arr.GetArrayElementAtIndex(i).objectReferenceValue = frames[i];
            });

            // Chữ dưới thanh, toạ độ tính theo góc trên trái rãnh.
            var label = Text(barRt, "Label", new Vector2(0f, 1f), new Vector2(LabelX - BarX, -(LabelTop - BarY)),
                             new Vector2(820, 56), LabelSize, TextAlignmentOptions.TopLeft, font, outline);
            label.text = "Đang xáo bài…";
            var labelFade = label.gameObject.AddComponent<FadingText>();

            var percent = Text(barRt, "Percent", new Vector2(1f, 1f), new Vector2(PercentRight - BarX, -(PercentTop - BarY)),
                               new Vector2(300, 60), PercentSize, TextAlignmentOptions.TopRight, font, outline);
            percent.text = "0%";

            var view = barRt.gameObject.AddComponent<LoadingBarView>();
            Wire(view, so =>
            {
                so.FindProperty("fill").objectReferenceValue = fillRt;
                so.FindProperty("fillImage").objectReferenceValue = fill;
                so.FindProperty("percent").objectReferenceValue = percent;
                so.FindProperty("capy").objectReferenceValue = runner;
            });

            // ---- Mẹo + phiên bản ----
            // Mẹo, logo FMOD và số phiên bản: ĐÁY ngang nhau trên FooterBaseline (user báo 06/12/2026 — căn tâm dọc thì chữ có dấu / nét
            // thả lệch đáy logo). Ô chữ cao FmodLogoHeight, tâm ô = FooterBaseline, căn Baseline → chân chữ nằm đúng đường đó.
            var tipRt = MakeRect(safe, "Tip", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                                 new Vector2(0f, FooterBaseline - FmodLogoHeight * 0.5f), new Vector2(1700, FmodLogoHeight));
            var tip = AddText(tipRt, TipSize, FontStyles.Bold, TextAlignmentOptions.Baseline, font, outline);
            tip.text = texts != null && texts.tips.Count > 0 ? texts.tips[0] : "Mẹo:";
            var tipFade = tip.gameObject.AddComponent<FadingText>();

            var verRt = MakeRect(safe, "Version", new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f),
                                 new Vector2(-VersionRight, FooterBaseline - FmodLogoHeight * 0.5f), new Vector2(200, FmodLogoHeight));
            var version = AddText(verRt, VersionSize, FontStyles.Bold, TextAlignmentOptions.BaselineRight, font, null);
            version.color = new Color(1f, 1f, 1f, 0.8f);
            version.text = "v" + PlayerSettings.bundleVersion;

            // ---- Logo FMOD: giấy phép FMOD miễn phí bắt buộc hiện logo lúc mở game (user chốt 30/11/2026: góc dưới màn
            //      Loading). Góc dưới trái, đối xứng số phiên bản; logo trắng trên dải tối. ----
            var fmodLogo = FmodLogo();
            if (fmodLogo != null)
            {
                float w = FmodLogoHeight * fmodLogo.rect.width / fmodLogo.rect.height;
                var fmodRt = MakeRect(safe, "FmodLogo", Vector2.zero, Vector2.zero, Vector2.zero,
                                      new Vector2(FmodLogoLeft, FooterBaseline), new Vector2(w, FmodLogoHeight));   // ảnh logo không có lề trong suốt: đáy ảnh = đáy nét
                var fmodImg = fmodRt.gameObject.AddComponent<Image>();
                fmodImg.sprite = fmodLogo;
                fmodImg.color = new Color(1f, 1f, 1f, 0.8f);
                fmodImg.preserveAspect = true;
                fmodImg.raycastTarget = false;
            }

            // ---- Panel Đăng nhập (HANDOFF Đăng nhập): Canvas riêng trong scene này ----
            LoginBuilder.CopyLogos();
            var login = LoginBuilder.Build(logoSprite);
            SceneManager.MoveGameObjectToScene(login.gameObject, root.gameObject.scene);

            var controller = root.gameObject.AddComponent<LoadingScreenController>();
            Wire(controller, so =>
            {
                so.FindProperty("bar").objectReferenceValue = view;
                so.FindProperty("statusText").objectReferenceValue = labelFade;
                so.FindProperty("tipText").objectReferenceValue = tipFade;
                so.FindProperty("versionText").objectReferenceValue = version;
                so.FindProperty("texts").objectReferenceValue = texts;
                so.FindProperty("nextScene").stringValue = nextScene;
                so.FindProperty("gameplayScene").stringValue = SceneOrder.GameplaySceneName;
                so.FindProperty("logo").objectReferenceValue = logoRt;
                so.FindProperty("login").objectReferenceValue = login;
                // AudioService (FMOD) tạo ở bước Loading theo danh mục này. Ô mixer Unity đã bỏ (rà lỗi 02/12, Đợt C).
                so.FindProperty("soundCatalog").objectReferenceValue =
                    AssetDatabase.LoadAssetAtPath<Coinpybara.Audio.SoundCatalog>(SoundBuilder.CatalogPath);
            });
        }

        // ============================================================
        //  ẢNH
        // ============================================================

        /// <summary>
        /// Nạp các frame lẻ Capy_Run_01.png, Capy_Run_02.png… (dừng ở số đầu tiên không có file), mỗi file
        /// một sprite đơn. Không cắt từ Capy_Run_Sheet: cắt lại một sheet đã có sprite cũ bằng
        /// TextureImporter.spritesheet làm frame 01 mất fileID (tham chiếu rỗng → ô vuông trắng mỗi vòng chạy),
        /// mà Unity 2022 không cho đặt ID qua SpriteMetaData. Sprite đơn thì ID luôn cố định.
        /// Không trim hay căn lại: các frame đã căn sẵn theo thân capy và cùng đường đất. Pivot ở chân
        /// đặt trên RectTransform của Body (Image UI bỏ qua pivot của sprite).
        /// </summary>
        private static Sprite[] LoadCapyFrames()
        {
            var list = new System.Collections.Generic.List<Sprite>();
            for (int i = 1; ; i++)
            {
                string path = $"{CapyDir}Capy_Run_{i:00}.png";
                if (!File.Exists(path)) break;
                var s = LoadSprite(path);
                if (s == null) { Debug.LogWarning($"[{Who}] Không nạp được {path} làm sprite."); break; }
                list.Add(s);
            }
            if (list.Count == 0) Debug.LogWarning($"[{Who}] Không thấy {CapyDir}Capy_Run_01.png — capy dùng ô màu thay.");
            return list.ToArray();
        }

        /// <summary>Dải dọc navy, trong suốt ở trên → alpha 0.6 ở dưới. Vẽ lại mỗi lần chạy.</summary>
        private static Sprite ShadeSprite()
        {
            EnsureFolder(ArtDir.TrimEnd('/'));
            EnsureFolder(GeneratedDir);
            string path = GeneratedDir + "/Shade_Bottom.png";
            const int w = 4, h = 256;
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
            {
                var c = ColNavy;
                c.a = 0.6f * (1f - (y + 0.5f) / h);   // y = 0 là đáy ảnh
                for (int x = 0; x < w; x++) px[y * w + x] = c;
            }
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.SetPixels32(px);
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path);

            var ti = AssetImporter.GetAtPath(path) as TextureImporter;
            if (ti != null && ti.wrapMode != TextureWrapMode.Clamp)
            {
                ti.wrapMode = TextureWrapMode.Clamp;   // Repeat thì mép trên ăn màu của mép dưới
                ti.SaveAndReimport();
            }
            return LoadSprite(path);
        }

        // ============================================================
        //  DỮ LIỆU CHỮ
        // ============================================================

        /// <summary>Asset chứa câu trạng thái + mẹo. Có rồi thì giữ nguyên, chỉ điền danh sách nào đang trống.</summary>
        private static LoadingTips EnsureTexts()
        {
            var texts = AssetDatabase.LoadAssetAtPath<LoadingTips>(TextsPath);
            if (texts == null)
            {
                EnsureFolder(Path.GetDirectoryName(TextsPath).Replace('\\', '/'));
                texts = ScriptableObject.CreateInstance<LoadingTips>();
                texts.FillDefaults();
                AssetDatabase.CreateAsset(texts, TextsPath);
            }
            else if (texts.FillDefaults())
            {
                EditorUtility.SetDirty(texts);
            }
            return texts;
        }

        // ============================================================
        //  HÀM DỰNG NHỎ
        // ============================================================

        /// <summary>Toạ độ Figma (gốc trên trái) → anchoredPosition khi neo giữa đáy màn hình.</summary>
        private static Vector2 FromBottom(float x, float y) => new Vector2(x - 960f, 1080f - y);

        /// <summary>Chữ ExtraBold neo góc trên trái của <paramref name="parent"/>; pivot theo phía căn lề.</summary>
        private static TextMeshProUGUI Text(RectTransform parent, string name, Vector2 pivot, Vector2 pos, Vector2 size,
                                            float fontSize, TextAlignmentOptions align, TMP_FontAsset font, Material outline)
        {
            var rt = MakeRect(parent, name, new Vector2(0f, 1f), new Vector2(0f, 1f), pivot, pos, size);
            return AddText(rt, fontSize, FontStyles.Bold, align, font, outline);
        }

        private static TextMeshProUGUI AddText(RectTransform rt, float fontSize, FontStyles style, TextAlignmentOptions align,
                                               TMP_FontAsset font, Material outline)
        {
            var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
            if (font != null) t.font = font;
            if (outline != null) t.fontSharedMaterial = outline;
            t.fontSize = fontSize;
            t.fontStyle = style;
            t.color = Color.white;
            t.alignment = align;
            t.enableWordWrapping = false;
            t.overflowMode = TextOverflowModes.Overflow;
            t.raycastTarget = false;
            return t;
        }

        private static void Wire(Object target, System.Action<SerializedObject> set)
        {
            var so = new SerializedObject(target);
            set(so);
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
