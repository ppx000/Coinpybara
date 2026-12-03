using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Coinpybara.Characters;
using Coinpybara.Shop;
using static Coinpybara.EditorTools.FigmaSkin;
using GS = Coinpybara.EditorTools.GameplaySkin;
using SB = Coinpybara.EditorTools.ShopBuilder;
using SK = Coinpybara.EditorTools.ShopSkin;

namespace Coinpybara.EditorTools
{
    /// <summary>
    /// Dựng scene màn Nhân vật (Assets/Scenes/Characters.unity) — menu Coinpybara ▸ Dựng màn Nhân vật.
    /// Theo Docs/HANDOFF_Coinpybara_Characters.md + Docs/character-screen-mockup.dc.html (23/11/2026):
    /// khung 1920×1080 giữa Canvas (Expand), toạ độ trong code là toạ độ mockup, gốc trên-trái.
    ///
    /// Giữa màn là capy 3D cưỡi mây (MainMenuBuilder.BuildCapyRig) trên bệ gỗ của ảnh nền BG_SanhMo — đúng thứ
    /// sẽ hiện trên bàn. Hình UI vẽ bằng FigmaSkin vào thư mục của Cửa hàng (dùng chung ShopSkin).
    /// Scene là đồ sinh ra, không chỉnh tay. Cần có trước: ShopCatalog (Dựng màn Cửa hàng) và
    /// Resources/CharacterModels.asset (Dựng sân đấu / Gắn mô hình capy).
    /// </summary>
    internal static class CharacterBuilder
    {
        private const string Who = "CharacterBuilder";
        internal const string ScenePath = "Assets/Scenes/Characters.unity";
        private const string ModelLibraryPath = "Assets/Resources/" + CharacterModelLibrary.ResourcePath + ".asset";

        // Máy quay: capy + mây chiếm ~600×600 quanh (960, 480) của khung 1920×1080 (HANDOFF 3.3).
        // Capy to/nhỏ quá thì đổi CamDistance; cao/thấp quá thì đổi CamLookY (tăng = capy tụt xuống).
        private const float CamFov = 30f;
        private const float CamPitch = 10f;
        private const float CamDistance = 6.4f;
        private const float CamLookY = 0.7f;
        private const float StageYaw = 160f;   // như màn hình chính: capy nhìn chếch về phía máy quay

        private static readonly Color Navy = Hex("#1E3A5F");
        private static readonly Color White = Color.white;
        private static readonly Color Muted = Hex("#5A7391");

        // Màu theo độ hiếm (mockup): nhãn [trên, dưới, viền], nền thẻ [trên, dưới].
        internal static readonly string[][] Tag =
        {
            new[] { "#C4F5DF", "#7EE0B5", "#539477" }, new[] { "#D4EEFF", "#6EC6FF", "#4983A8" },
            new[] { "#E3D6FF", "#B58CFF", "#775CA8" }, new[] { "#FFF0B3", "#FFD54A", "#A88D31" },
        };
        internal static readonly string[][] CardGrad =
        {
            new[] { "#EAFBF3", "#A6EACB" }, new[] { "#E6F5FF", "#A6DAFF" },
            new[] { "#F1E9FF", "#CDB2FF" }, new[] { "#FFF7D6", "#FFD95E" },
        };

        private const float CardW = 246f, CardH = 240f, CardR = 30f;

        [MenuItem("Coinpybara/Dựng màn Nhân vật", false, 25)]
        private static void Build()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            var catalog = AssetDatabase.LoadAssetAtPath<ShopCatalog>(ShopBuilder.CatalogPath);
            if (catalog == null)
            {
                Debug.LogError($"[{Who}] Chưa có {ShopBuilder.CatalogPath} — chạy Coinpybara ▸ Dựng màn Cửa hàng trước.");
                return;
            }
            if (AssetDatabase.LoadAssetAtPath<CharacterModelLibrary>(ModelLibraryPath) == null)
            {
                Debug.LogError($"[{Who}] Chưa có {ModelLibraryPath} — chạy Coinpybara ▸ Dựng sân đấu (hoặc Công cụ lẻ ▸ Gắn mô hình capy) trước.");
                return;
            }
            if (GS.Font == null)
            {
                Debug.LogError($"[{Who}] Thiếu font {UIKit.FontPath} — chạy Coinpybara ▸ Công cụ lẻ ▸ Đặt font chữ trước.");
                return;
            }

            var rebuild = SceneRebuild.Begin(ScenePath);
            if (rebuild == null) return;   // bấm Huỷ ở hộp hỏi lưu
            using (Output(SK.OutDir)) BuildScene(rebuild.Scene, catalog);
            rebuild.End();

            SceneOrder.Apply();
            AssetDatabase.SaveAssets();
            Debug.Log($"<color=#FFB347>[{Who}] Xong.</color> Scene {ScenePath}. Chạy lại Coinpybara ▸ Dựng màn hình chính để nút Nhân vật mở màn này.");
        }

        // ============================================================
        //  SCENE
        // ============================================================

        private static void BuildScene(Scene scene, ShopCatalog catalog)
        {
            var cam = BuildCamera(scene);

            var es = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            SceneManager.MoveGameObjectToScene(es, scene);

            var glow = BuildBackground(scene, cam);

            var stageRoot = new GameObject("[3D_Stage]");
            SceneManager.MoveGameObjectToScene(stageRoot, scene);
            var stage = MainMenuBuilder.BuildCapyRig(scene, stageRoot.transform, StageYaw);

            var root = UIKit.MakeCanvasRoot("[Canvas_Characters]", 10);
            root.GetComponent<CanvasScaler>().screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            SceneManager.MoveGameObjectToScene(root.gameObject, scene);
            // Khung trải hết vùng an toàn (không phải khung 1920 đặt giữa): màn rộng hơn thì cột trái bám mép trái,
            // cột phải bám mép phải, không để trống hai bên (user báo 23/11). Toạ độ vẫn tính theo mockup 1920×1080,
            // AnchorX đổi neo cho các khối bên phải / giữa.
            var frame = SB.Stretch(root, "Khung");
            UIKit.WrapInSafeArea(root, frame.GetSiblingIndex(), 1);   // tránh tai thỏ; popup phía sau vẫn phủ kín

            var view = root.gameObject.AddComponent<CharacterScreen>();
            var so = new SerializedObject(view);
            so.FindProperty("catalog").objectReferenceValue = catalog;
            so.FindProperty("tutorialCatalog").objectReferenceValue = SceneOrder.Catalog();
            so.FindProperty("menuScene").stringValue = SceneOrder.MenuSceneName;
            so.FindProperty("stage").objectReferenceValue = stage;
            so.FindProperty("glow").objectReferenceValue = glow;

            BuildHeader(frame, so);
            BuildGrid(frame, so);
            BuildCenter(frame, so);
            BuildInfo(frame, so);
            BuildToast(frame, so);
            var confirm = SB.BuildConfirm(root);   // popup Xác nhận mua của Cửa hàng
            so.FindProperty("confirmPopup").objectReferenceValue = confirm;
            so.ApplyModifiedPropertiesWithoutUndo();

            // Lưu scene ở trạng thái lúc mở màn (xem trong Editor khi chưa Play không bị popup / thẻ mẫu che).
            // Lúc chạy CharacterScreen vẫn tự ẩn / điền lại như cũ.
            if (confirm.root != null) confirm.root.SetActive(false);
            HideRef(so, "toast");
            HideRef(so, "cardTemplate");
            HideRef(so, "actionQuytIcon");
            HideRef(so, "actionLockIcon");
        }

        internal static void HideRef(SerializedObject so, string field)
        {
            var o = so.FindProperty(field).objectReferenceValue;
            var go = o is Component c ? c.gameObject : o as GameObject;
            if (go != null) go.SetActive(false);
        }

        /// <summary>
        /// Đổi neo ngang của khối dựng theo toạ độ mockup (neo trên-trái) sang <paramref name="ax"/>
        /// (0,5 = giữa, 1 = mép phải), giữ đúng chỗ trên khung 1920 — màn rộng hơn thì khối bám theo neo mới.
        /// </summary>
        internal static void AnchorX(RectTransform rt, float ax)
        {
            var pos = rt.anchoredPosition;
            rt.anchorMin = new Vector2(ax, rt.anchorMin.y);
            rt.anchorMax = new Vector2(ax, rt.anchorMax.y);
            rt.anchoredPosition = new Vector2(pos.x - ax * 1920f, pos.y);
        }

        private static Camera BuildCamera(Scene scene)
        {
            var camGo = new GameObject("Characters Camera", typeof(Camera), typeof(AudioListener));
            camGo.tag = "MainCamera";   // MenuCapySpin bắn tia từ Camera.main (máy quay màn chính đang tắt)
            var cam = camGo.GetComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Hex("#8ED5FF");
            cam.fieldOfView = CamFov;
            cam.nearClipPlane = 0.3f;
            cam.farClipPlane = 60f;
            var target = new Vector3(0f, CamLookY, 0f);
            camGo.transform.position = target + Quaternion.Euler(CamPitch, 0f, 0f) * new Vector3(0f, 0f, -CamDistance);
            camGo.transform.rotation = Quaternion.LookRotation(target - camGo.transform.position);
            SceneManager.MoveGameObjectToScene(camGo, scene);

            // Đèn riêng: đèn của màn hình chính tắt cùng các gốc khác khi màn này mở chồng lên.
            var lightGo = new GameObject("Directional Light", typeof(Light));
            var light = lightGo.GetComponent<Light>();
            light.type = LightType.Directional;
            light.color = new Color(1f, 0.95f, 0.86f);
            light.intensity = 1.1f;
            light.shadows = LightShadows.Soft;
            lightGo.transform.rotation = Quaternion.Euler(45f, 20f, 0f);
            SceneManager.MoveGameObjectToScene(lightGo, scene);
            return cam;
        }

        /// <summary>
        /// Ảnh nền BG_SanhMo (có bệ gỗ giữa) + quầng sáng theo độ hiếm, trên Canvas Screen Space - Camera sát mặt
        /// phẳng xa → nằm SAU capy 3D. Trả về Image quầng sáng (đổi màu lúc chạy).
        /// </summary>
        private static Image BuildBackground(Scene scene, Camera cam)
        {
            var go = new GameObject("[Canvas_Background]", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = cam;
            canvas.planeDistance = cam.farClipPlane - 5f;
            var sc = go.GetComponent<CanvasScaler>();
            sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            sc.referenceResolution = new Vector2(1920, 1080);
            sc.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;   // cùng cách co với Canvas UI → quầng sáng khớp chỗ
            SceneManager.MoveGameObjectToScene(go, scene);
            var root = (RectTransform)go.transform;

            var bg = GS.Dim(root, "Nen", White);
            bg.raycastTarget = false;
            bg.sprite = SB.Art("BG_SanhMo", 2048, false);
            var fit = bg.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fit.aspectRatio = 2560f / 1440f;

            var frame = SB.CenteredFrame(root, "Khung");
            var glow = Undo.AddComponent<Image>(GS.Box(frame, "QuangSang", 610, 200, 700, 560).gameObject);
            Apply(glow, BakeRadial("RadialGlow"));
            glow.color = new Color(126 / 255f, 224 / 255f, 181 / 255f, 0.55f);
            glow.raycastTarget = false;
            return glow;
        }

        // ============================================================
        //  THANH TRÊN (HANDOFF 3.1)
        // ============================================================

        /// <summary>Thanh trên dùng chung với màn Kho đồ (InventoryBuilder): ←, tiêu đề, ô tiến độ 340×58, ô Quýt.</summary>
        internal static void BuildHeader(RectTransform frame, SerializedObject so, string title = "Nhân vật", string countLabel = "Bộ sưu tập")
        {
            var row = SB.Hug(frame, "Hang", 40, 28, 92, Vector2.up, null, 0, 0, 0, 0, 28);

            var back = SB.HBox(row, "NutQuayLai", 92, 92);
            var backBg = Place(back, BackButton92(), "Bg", raycast: true);
            var backBtn = Undo.AddComponent<Button>(back.gameObject);
            backBtn.targetGraphic = backBg;
            so.FindProperty("backButton").objectReferenceValue = backBtn;

            SB.HText(row, "TieuDe", title, 64, true, White, GS.NavyOutline);

            // Ô Bộ sưu tập 340×58: chữ · thanh tiến độ co giãn · "2/6" vàng.
            var col = SB.HBox(row, "BoSuuTap", 340, 58);
            Place(col, NavyBox58(), "Bg");
            var inner = GS.Box(col, "NoiDung", 0, 0, 340, 58);
            var hl = Undo.AddComponent<HorizontalLayoutGroup>(inner.gameObject);
            hl.padding = new RectOffset(24, 24, 0, 0);
            hl.spacing = 14;
            hl.childAlignment = TextAnchor.MiddleLeft;
            hl.childControlWidth = hl.childControlHeight = true;
            hl.childForceExpandWidth = hl.childForceExpandHeight = false;
            SB.HText(inner, "Chu", countLabel, 24, false, White, null);
            var track = SB.HBox(inner, "Thanh", 40, 16);
            var le = track.GetComponent<LayoutElement>();
            le.preferredWidth = -1f;
            le.flexibleWidth = 1f;
            Place(track, Bake("CharTrack", 28, 16, Slice.Horizontal, RR(0, 0, 28, 16, 8, Solid("#FFFFFF", 0.18f))), "Bg");
            var fillRt = GS.Box(track, "Day", 0, 0, 10, 16);
            fillRt.anchorMin = Vector2.zero;
            fillRt.anchorMax = new Vector2(1f / 6f, 1f);
            fillRt.offsetMin = fillRt.offsetMax = Vector2.zero;
            var fill = Undo.AddComponent<Image>(fillRt.gameObject);
            Apply(fill, Bake("CharTrackFill", 28, 16, Slice.Horizontal, RR(0, 0, 28, 16, 8, V("#7EE0B5", "#4FC896"))));
            fill.raycastTarget = false;
            so.FindProperty("collectionFill").objectReferenceValue = fillRt;
            so.FindProperty("collectionText").objectReferenceValue = SB.HText(inner, "So", "1/6", 28, true, Hex("#FFD54A"), null);

            // Ô Quýt 248×58 sát mép phải. Icon căn theo phần quả (ảnh có lá vươn lên) → lệch (-2, -7).
            var quyt = GS.Box(frame, "Quyt", 1880 - 248, 28 + (92 - 58) * 0.5f, 248, 58);
            AnchorX(quyt, 1f);
            Place(quyt, NavyBox58(), "Bg");
            GS.IconImage(quyt, "Icon", -2, -7, 64, 64, SB.Icon("Icon_Quyt"));
            so.FindProperty("quytText").objectReferenceValue =
                GS.FText(quyt, "So", 58, 0, 248 - 58 - 16, 58, 29, true, White, TextAlignmentOptions.Center, null, "0");
        }

        // ============================================================
        //  CỘT TRÁI: TAB LỌC + LƯỚI (HANDOFF 3.2)
        // ============================================================

        private static void BuildGrid(RectTransform frame, SerializedObject so)
        {
            var panel = GS.Box(frame, "CotTrai", 40, 150, 560, 890);
            Place(panel, SK.Panel(40), "Nen");

            var tabOn = SK.Button("CharFilter_On", SK.OrangeSoft, 58, 22, 5, 10, 14, 0.2f);
            var tabOff = SK.Button("CharFilter_Off", SK.TabDefault, 58, 22, 5, 10, 14, 0.2f);
            string[] labels = { "Tất cả", "Đã có", "Chưa có" };
            const float tabW = (512f - 2f * 12f) / 3f;
            var buttons = so.FindProperty("filterButtons");
            var bgs = so.FindProperty("filterBackgrounds");
            var texts = so.FindProperty("filterLabels");
            buttons.arraySize = bgs.arraySize = texts.arraySize = 3;
            for (int i = 0; i < 3; i++)
            {
                var tab = GS.Box(panel, $"Tab_{i + 1}", 24 + i * (tabW + 12f), 24, tabW, 58);
                var bg = Place(tab, i == 0 ? tabOn : tabOff, "Bg", raycast: true);
                var btn = Undo.AddComponent<Button>(tab.gameObject);
                btn.targetGraphic = bg;
                var t = GS.FText(tab, "Chu", 0, 0, tabW, 53, 24, true, i == 0 ? White : Navy, TextAlignmentOptions.Center,
                                 i == 0 ? GS.OrangeOutline : null, labels[i]);
                buttons.GetArrayElementAtIndex(i).objectReferenceValue = btn;
                bgs.GetArrayElementAtIndex(i).objectReferenceValue = bg;
                texts.GetArrayElementAtIndex(i).objectReferenceValue = t;
            }
            so.FindProperty("filterOnSprite").objectReferenceValue = tabOn.sprite;
            so.FindProperty("filterOffSprite").objectReferenceValue = tabOff.sprite;
            so.FindProperty("filterOnMaterial").objectReferenceValue = GS.OrangeOutline;
            so.FindProperty("filterOffMaterial").objectReferenceValue = GS.Font.material;

            // Lưới 2 cột trong ScrollRect (6 thẻ chưa cần cuộn, để sẵn cho nhân vật mới). Lề trên 4 cho thẻ nhô lên,
            // lề dưới 6 cho bóng đặc của thẻ.
            var scroll = GS.Box(panel, "Cuon", 24, 96, 512, 770);
            var hit = Undo.AddComponent<Image>(scroll.gameObject);
            hit.color = new Color(1f, 1f, 1f, 0f);
            Undo.AddComponent<RectMask2D>(scroll.gameObject);
            var sr = Undo.AddComponent<ScrollRect>(scroll.gameObject);
            sr.horizontal = false;
            sr.movementType = ScrollRect.MovementType.Clamped;
            var content = GS.Box(scroll, "LuoiThe", 0, 0, 512, 770);
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.offsetMin = new Vector2(0f, content.offsetMin.y);
            content.offsetMax = new Vector2(0f, content.offsetMax.y);
            var gl = Undo.AddComponent<GridLayoutGroup>(content.gameObject);
            gl.cellSize = new Vector2(CardW, CardH);
            gl.spacing = new Vector2(20f, 20f);
            gl.padding = new RectOffset(0, 0, 4, 6);
            gl.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            gl.constraintCount = 2;
            Undo.AddComponent<ContentSizeFitter>(content.gameObject).verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            sr.viewport = scroll;
            sr.content = content;
            so.FindProperty("grid").objectReferenceValue = content;
            so.FindProperty("cardTemplate").objectReferenceValue = BuildCardTemplate(content);
        }

        private static CharacterCard BuildCardTemplate(RectTransform content)
        {
            var rt = GS.Box(content, "TheMau", 0, 0, CardW, CardH);
            var card = Undo.AddComponent<CharacterCard>(rt.gameObject);
            var hit = Undo.AddComponent<Image>(rt.gameObject);
            hit.color = new Color(1f, 1f, 1f, 0f);
            card.button = Undo.AddComponent<Button>(rt.gameObject);
            card.button.targetGraphic = hit;
            card.button.transition = Selectable.Transition.None;

            var body = SB.Stretch(rt, "Than");
            card.body = body;
            card.backgroundByRarity = new Sprite[4];
            card.selectedByRarity = new Sprite[4];
            card.rarityTagByRarity = new Sprite[4];
            for (int r = 0; r < 4; r++)
            {
                card.backgroundByRarity[r] = CardBg(r, false).sprite;
                card.selectedByRarity[r] = CardBg(r, true).sprite;
                card.rarityTagByRarity[r] = RarityChip(r, 30).sprite;
            }
            card.background = Place(body, CardBg(0, false), "Nen");
            card.selectedBackground = Place(body, CardBg(0, true), "NenChon");
            card.selectedBackground.enabled = false;

            card.picture = GS.IconImage(body, "Anh", (CardW - 184f) * 0.5f, 4, 184, 184, null);

            var tag = SB.Hug(body, "DoHiem", CardW - 10f, 10, 30, Vector2.one, RarityChip(0, 30), 10, 10, 0, 0, 0);
            card.rarityTag = tag.Find("Bg").GetComponent<Image>();
            card.rarityText = SB.HText(tag, "Chu", "THƯỜNG", 15, true, Navy, null);

            var newTag = SB.Hug(body, "Moi", 10, 10, 34, Vector2.up, Chip("CharNewChip", "#FFC2CE", "#F06A84", "#C2405E", 34), 12, 12, 0, 0, 0);
            SB.HText(newTag, "Chu", "MỚI", 18, true, White, null);
            card.newTag = newTag.gameObject;

            // ✓ ĐANG DÙNG: góc dưới-trái ngay trên dải tên (không đè nhãn độ hiếm).
            var eq = SB.Hug(body, "DangDung", 10, CardH - 68f - 34f, 34, Vector2.up, Chip("CharEquipChip", "#C4F5DF", "#4FC896", "#2F9C6C", 34), 8, 12, 0, 0, 4);
            SB.HIcon(eq, "Tich", Bake("CharCheck", 18, 18, Slice.None,
                Lines(3f, Solid("#12452F"), new[] { new Vector2(3.75f, 9f), new Vector2(7.5f, 12.75f), new Vector2(14.25f, 5.25f) })).sprite, 18);
            SB.HText(eq, "Chu", "ĐANG DÙNG", 17, true, Hex("#12452F"), null);
            card.equippedTag = eq.gameObject;

            // Dải tên navy 92% đáy thẻ, trong viền trắng 4px, bo theo lòng thẻ.
            var strip = GS.Box(body, "DaiTen", 4, CardH - 4f - 58f, CardW - 8f, 58);
            Place(strip, Bake("CharNameStrip", 64, 58, Slice.Horizontal,
                RR(0, 0, 64, 58, 0, Solid("#1E3A5F", 0.92f)).Clip(0, -(CardH - 8f - 58f), 64, CardH - 8f, CardR - 4f)), "Bg");
            card.nameText = GS.FText(strip, "Ten", 14, 0, CardW - 8f - 14f - 56f, 58, 25, false, White, TextAlignmentOptions.MidlineLeft, null, "Capy");
            card.nameText.enableWordWrapping = false;
            card.lockIcon = GS.IconImage(strip, "Khoa", CardW - 8f - 10f - 36f, 11, 36, 36, SB.Icon("Icon_OKhoa")).gameObject;
            return card;
        }

        // ============================================================
        //  GIỮA: MŨI TÊN, BẢNG TÊN, GỢI Ý (HANDOFF 3.3) — quầng sáng ở Canvas nền
        // ============================================================

        private static void BuildCenter(RectTransform frame, SerializedObject so)
        {
            so.FindProperty("prevButton").objectReferenceValue = Arrow(frame, "MuiTrai", 640, false);
            so.FindProperty("nextButton").objectReferenceValue = Arrow(frame, "MuiPhai", 1200, true);

            var plate = GS.Box(frame, "BangTen", 730, 872, 460, 78);
            AnchorX(plate, 0.5f);
            Place(plate, Bake("CharNamePlate", 90, 78, Slice.Horizontal,
                RR(0, 0, 90, 78, 39, V("#24477A", "#1E3A5F"), Solid("#6EC6FF", 0.9f), 4, Align.Inside, Drop("#0F2440", 0.45f, 0, 6, 0))), "Bg");
            so.FindProperty("plateText").objectReferenceValue =
                GS.FText(plate, "Ten", 0, 0, 460, 72, 40, true, White, TextAlignmentOptions.Center, null, "Capy Cá");

            var hint = SB.Hug(frame, "GoiY", 960, 962, 36, new Vector2(0.5f, 1f), null, 0, 0, 0, 0, 8);
            AnchorX(hint, 0.5f);
            SB.HIcon(hint, "Icon", RotateIcon().sprite, 28);
            SB.HText(hint, "Chu", "Kéo để xoay", 26, false, White, GS.NavyOutline);
        }

        /// <summary>Mũi tên 80×120 không nền tròn (user chốt): chevron trắng viền navy + bóng 0 4 0 navy 35%.</summary>
        private static Button Arrow(RectTransform frame, string name, float x, bool right)
        {
            var rt = GS.Box(frame, name, x, 418, 80, 120);
            AnchorX(rt, 0.5f);
            var hit = Undo.AddComponent<Image>(rt.gameObject);
            hit.color = new Color(1f, 1f, 1f, 0f);
            var btn = Undo.AddComponent<Button>(rt.gameObject);
            btn.targetGraphic = hit;
            GS.IconImage(rt, "Hinh", 8, 12, 64, 96, Chevron(right).sprite);
            return btn;
        }

        // ============================================================
        //  CỘT PHẢI: THÔNG TIN + NÚT CHÍNH (HANDOFF 3.4, mục 7)
        // ============================================================

        private static void BuildInfo(RectTransform frame, SerializedObject so)
        {
            var panel = GS.Box(frame, "CotPhai", 1320, 150, 560, 890);
            AnchorX(panel, 1f);
            Place(panel, SK.Panel(40), "Nen");

            const float padX = 32f, innerW = 560f - 2f * padX;
            const float btnH = 116f, subH = 26f, gap = 8f, padBottom = 34f;
            float btnY = 890f - padBottom - subH - gap - btnH;

            // Các khối xếp dọc cách nhau 14 (không dựng ô thống kê — user chốt bỏ 23/11).
            var col = GS.Box(panel, "ThongTin", padX, 30, innerW, btnY - 14f - 30f);
            var vl = Undo.AddComponent<VerticalLayoutGroup>(col.gameObject);
            vl.spacing = 14;
            vl.childAlignment = TextAnchor.UpperLeft;
            vl.childControlWidth = vl.childControlHeight = true;
            vl.childForceExpandWidth = true;
            vl.childForceExpandHeight = false;

            // 1. Nhãn độ hiếm (38) + chip "Đang dùng trong ván".
            var tagRow = SB.HGroup(col, "HangNhan", 10);
            var tagRowLe = Undo.AddComponent<LayoutElement>(tagRow.gameObject);
            tagRowLe.preferredHeight = tagRowLe.minHeight = 38;
            var tag = SB.Hug(tagRow, "DoHiem", 0, 0, 38, Vector2.up, RarityChip(0, 38), 16, 16, 0, 0, 0, fit: false);
            so.FindProperty("infoRarityTag").objectReferenceValue = tag.Find("Bg").GetComponent<Image>();
            so.FindProperty("infoRarityText").objectReferenceValue = SB.HText(tag, "Chu", "THƯỜNG", 20, true, Navy, null);
            var inUse = SB.Hug(tagRow, "DangDung", 0, 0, 38, Vector2.up,
                Bake("CharInUseChip", 50, 38, Slice.Horizontal, RR(0, 0, 50, 38, 19, Solid("#DFF7EC"), Solid("#4FC896"), 2)),
                14, 14, 0, 0, 0, fit: false);
            SB.HText(inUse, "Chu", "Đang dùng trong ván", 19, true, Hex("#1E6B4A"), null);
            so.FindProperty("equippedChip").objectReferenceValue = inUse.gameObject;
            var ranks = so.FindProperty("infoRarityTagByRarity");
            ranks.arraySize = 4;
            for (int r = 0; r < 4; r++) ranks.GetArrayElementAtIndex(r).objectReferenceValue = RarityChip(r, 38).sprite;

            // 2. Tên 56.
            var name = LayoutText(col, "Ten", 56, true, Navy, "Capy Cá");
            so.FindProperty("infoName").objectReferenceValue = name;

            // 3. Mô tả 25, cao tối thiểu 68, giãn dòng 1,35 (Baloo gốc 1,6).
            var desc = LayoutText(col, "MoTa", 25, false, Hex("#3B5675"), "");
            desc.lineSpacing = -25f;
            desc.GetComponent<LayoutElement>().minHeight = 68;
            so.FindProperty("infoDescription").objectReferenceValue = desc;

            // 4. CÁCH NHẬN + hộp nguồn (chấm màu độ hiếm + dòng nguồn).
            LayoutText(col, "NhanCachNhan", 22, true, Muted, "CÁCH NHẬN");
            var src = GS.Box(col, "HopCachNhan", 0, 0, innerW, 64);
            Place(src, Bake("CharSourceBox", 48, 48, Slice.Full, RR(0, 0, 48, 48, 16, Solid("#EAF2FA"), Solid("#C9D8E8"), 2)), "Bg")
                .gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            var srcLe = Undo.AddComponent<LayoutElement>(src.gameObject);
            srcLe.minHeight = 64;
            var shl = Undo.AddComponent<HorizontalLayoutGroup>(src.gameObject);
            shl.padding = new RectOffset(18, 18, 14, 14);
            shl.spacing = 12;
            shl.childAlignment = TextAnchor.MiddleLeft;
            shl.childControlWidth = shl.childControlHeight = true;
            shl.childForceExpandWidth = shl.childForceExpandHeight = false;
            var dot = SB.HIcon(src, "Cham", Dot(0).sprite, 18);
            so.FindProperty("sourceDot").objectReferenceValue = dot;
            var dots = so.FindProperty("sourceDotByRarity");
            dots.arraySize = 4;
            for (int r = 0; r < 4; r++) dots.GetArrayElementAtIndex(r).objectReferenceValue = Dot(r).sprite;
            var srcText = SB.HText(src, "Chu", "Có sẵn từ đầu", 22, true, Navy, null);
            srcText.enableWordWrapping = true;
            srcText.alignment = TextAlignmentOptions.MidlineLeft;
            Undo.AddComponent<LayoutElement>(srcText.gameObject).flexibleWidth = 1f;
            so.FindProperty("sourceText").objectReferenceValue = srcText;

            // 5. TRANG PHỤC · Sắp ra mắt + 3 ô nét đứt (chưa có logic).
            var outfitHead = GS.Box(col, "DauTrangPhuc", 0, 0, innerW, 34);
            var ohLe = Undo.AddComponent<LayoutElement>(outfitHead.gameObject);
            ohLe.preferredHeight = ohLe.minHeight = 34;
            var ohL = GS.FText(outfitHead, "Chu", 0, 0, innerW, 34, 22, true, Muted, TextAlignmentOptions.MidlineLeft, null, "TRANG PHỤC");
            StretchText(ohL);
            var ohR = GS.FText(outfitHead, "SapRaMat", 0, 0, innerW, 34, 19, false, Hex("#6C819B"), TextAlignmentOptions.MidlineRight, null, "Sắp ra mắt");
            StretchText(ohR);

            var slots = GS.Box(col, "OTrangPhuc", 0, 0, innerW, 112);
            var slLe = Undo.AddComponent<LayoutElement>(slots.gameObject);
            slLe.preferredHeight = slLe.minHeight = 112;
            // 3 ô cỡ cố định 156×112 với mọi capy (user báo 23/11: ô bị co giãn → nét đứt méo), xếp từ trái.
            slLe.flexibleHeight = 0f;
            var sl = Undo.AddComponent<HorizontalLayoutGroup>(slots.gameObject);
            sl.spacing = 14;
            sl.childAlignment = TextAnchor.UpperLeft;
            sl.childControlWidth = sl.childControlHeight = false;
            sl.childForceExpandWidth = sl.childForceExpandHeight = false;
            float slotW = (innerW - 28f) / 3f;
            var dashed = DashedSlot(slotW, 112f);
            var shirt = SB.Icon("Icon_Shirt");
            for (int i = 0; i < 3; i++)
            {
                var s = GS.Box(slots, $"O_{i + 1}", 0, 0, slotW, 112);
                var img = Undo.AddComponent<Image>(s.gameObject);
                img.sprite = dashed.sprite;
                img.raycastTarget = false;
                var icon = GS.IconImage(s, "Ao", 0, 0, 72, 72, shirt);
                var irt = icon.rectTransform;
                irt.anchorMin = irt.anchorMax = irt.pivot = new Vector2(0.5f, 0.5f);
                irt.anchoredPosition = Vector2.zero;
                icon.color = new Color(1f, 1f, 1f, 0.4f);
            }

            // 7. Nút chính ghim đáy panel + dòng phụ.
            var styles = new[] { SK.Orange, SK.Green, SK.Gray, SK.Blue, SK.Navy, SK.Purple };
            string[] styleNames = { "Orange", "Green", "Gray", "Blue", "Navy", "Purple" };
            var sprites = so.FindProperty("actionSprites");
            sprites.arraySize = styles.Length;
            Baked first = null;
            for (int i = 0; i < styles.Length; i++)
            {
                var b = SK.Button($"CharAction_{styleNames[i]}", styles[i], btnH, 34, 9, 14, 16, 0.22f);
                if (i == 0) first = b;
                sprites.GetArrayElementAtIndex(i).objectReferenceValue = b.sprite;
            }
            var btn = SB.BigButton(panel, "NutChinh", padX, btnY, innerW, btnH, first, 12, out var content);
            var colors = btn.colors;
            colors.disabledColor = Color.white;   // nút xám đã vẽ sẵn màu, không làm mờ thêm
            btn.colors = colors;
            so.FindProperty("actionButton").objectReferenceValue = btn;
            so.FindProperty("actionBackground").objectReferenceValue = btn.targetGraphic;
            so.FindProperty("actionQuytIcon").objectReferenceValue = SB.HIcon(content, "Quyt", SB.Icon("Icon_Quyt"), 54).gameObject;
            so.FindProperty("actionLockIcon").objectReferenceValue = SB.HIcon(content, "Khoa", SB.Icon("Icon_OKhoa"), 52).gameObject;
            so.FindProperty("actionLabel").objectReferenceValue = SB.HText(content, "Chu", "ĐANG DÙNG", 40, true, White, GS.NavyOutline);
            so.FindProperty("actionSub").objectReferenceValue =
                GS.FText(panel, "DongPhu", padX, btnY + btnH + gap, innerW, subH + 6f, 20, false, Muted, TextAlignmentOptions.Top, null, "");
        }

        internal static TextMeshProUGUI LayoutText(RectTransform parent, string name, float size, bool bold, Color color, string text)
        {
            var t = GS.FText(parent, name, 0, 0, 100, 40, size, bold, color, TextAlignmentOptions.TopLeft, null, text);
            Undo.AddComponent<LayoutElement>(t.gameObject);
            return t;
        }

        internal static void StretchText(TextMeshProUGUI t)
        {
            var rt = t.rectTransform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }

        // ============================================================
        //  THÔNG BÁO (660, 132, 600×64)
        // ============================================================

        internal static void BuildToast(RectTransform frame, SerializedObject so)
        {
            var box = GS.Box(frame, "ThongBao", 660, 132, 600, 64);
            AnchorX(box, 0.5f);
            Place(box, Bake("CharToast", 76, 64, Slice.Horizontal,
                RR(0, 0, 76, 64, 32, Solid("#1E3A5F", 0.94f), Solid("#6EC6FF"), 3)), "Bg");
            var t = GS.FText(box, "Chu", 24, 0, 552, 64, 26, false, White, TextAlignmentOptions.Center, null, "");
            so.FindProperty("toast").objectReferenceValue = box.gameObject;
            so.FindProperty("toastText").objectReferenceValue = t;
        }

        // ============================================================
        //  HÌNH
        // ============================================================

        /// <summary>Nền thẻ theo độ hiếm: gradient dọc, viền trắng 4, bóng đặc 6 màu viền nhãn. Đang chọn: viền cam 6,
        /// vòng trắng 4 bên ngoài, bóng #C25E00 8. Cắt ngang — Image cao đúng <paramref name="h"/> (Nhân vật 240,
        /// Kho đồ 214 — tên ảnh có thêm _h khi khác 240).</summary>
        internal static Baked CardBg(int r, bool selected, float h = CardH)
        {
            const float w = CardR * 2f + 12f;
            string suffix = Mathf.Approximately(h, CardH) ? string.Empty : $"_{h:0}";
            var g = V(CardGrad[r][0], CardGrad[r][1]);
            if (!selected)
                return Bake($"CharCard_{SK.RarityName[r]}{suffix}", w, h, Slice.Horizontal,
                            RR(0, 0, w, h, CardR, g, Solid("#FFFFFF"), 4, Align.Inside, Drop(Tag[r][2], 1f, 0, 6, 0)));
            return Bake($"CharCardSel_{SK.RarityName[r]}{suffix}", w, h, Slice.Horizontal,
                        RR(0, 8, w, h, CardR, Solid("#C25E00")),
                        RR(-4, -4, w + 8, h + 8, CardR + 4, Solid("#FFFFFF")),
                        RR(0, 0, w, h, CardR, g, Solid("#FF9F2E"), 6, Align.Inside));
        }

        internal static Baked RarityChip(int r, float h)
            => Bake($"CharRarity{h}_{SK.RarityName[r]}", h + 12f, h, Slice.Horizontal,
                    RR(0, 0, h + 12f, h, h * 0.5f, V(Tag[r][0], Tag[r][1]), Solid(Tag[r][2]), 2));

        internal static Baked Chip(string name, string top, string bottom, string stroke, float h)
            => Bake(name, h + 12f, h, Slice.Horizontal, RR(0, 0, h + 12f, h, h * 0.5f, V(top, bottom), Solid(stroke), 3));

        private static Baked Dot(int r)
            => Bake($"CharDot_{SK.RarityName[r]}", 18, 18, Slice.None, Circle(0, 0, 18, Solid(Tag[r][1]), Solid(Tag[r][2]), 2));

        internal static Baked NavyBox58()
            => Bake("CharNavyBox58", 70, 58, Slice.Horizontal, RR(0, 0, 70, 58, 29, V("#24477A", "#1E3A5F"), Solid("#14263F", 0.5f), 3));

        /// <summary>Nút ← 92×92 bo 26 navy, mũi tên trắng (path M15 5 L8 12 L15 19 trên khung 24, icon 46).</summary>
        internal static Baked BackButton92()
        {
            const float k = 46f / 24f, o = (92f - 46f) * 0.5f;
            return Bake("CharBackButton", 92, 92, Slice.None,
                        RR(0, 0, 92, 92, 26, SK.Navy.Fill, Solid("#0F2440", 0.6f), 4, Align.Inside, Drop("#0F2440", 1f, 0, 7, 0)),
                        Lines(3.4f * k, Solid("#FFFFFF"),
                              new[] { new Vector2(o + 15 * k, o + 5 * k), new Vector2(o + 8 * k, o + 12 * k), new Vector2(o + 15 * k, o + 19 * k) }));
        }

        /// <summary>Chevron 64×96 (khung 16×24 phóng 4): nét navy 6,2 dưới nét trắng 3,2, bóng 0 4 0 navy 35%.</summary>
        private static Baked Chevron(bool right)
        {
            const float k = 4f;
            Vector2[] P(float dy) => right
                ? new[] { new Vector2(5 * k, 4 * k + dy), new Vector2(12 * k, 12 * k + dy), new Vector2(5 * k, 20 * k + dy) }
                : new[] { new Vector2(11 * k, 4 * k + dy), new Vector2(4 * k, 12 * k + dy), new Vector2(11 * k, 20 * k + dy) };
            return Bake(right ? "CharChevronR" : "CharChevronL", 64, 96, Slice.None,
                        Lines(6.2f * k, Solid("#0F2440", 0.35f), P(4f)),
                        Lines(6.2f * k, Solid("#1E3A5F"), P(0f)),
                        Lines(3.2f * k, Solid("#FFFFFF"), P(0f)));
        }

        /// <summary>Icon "kéo để xoay" 28×28: hai cung tròn có đầu mũi tên (path mockup, khung 24).</summary>
        private static Baked RotateIcon()
        {
            const float k = 28f / 24f;
            Vector2[] Arc(float from, float to)
            {
                var pts = new Vector2[13];
                for (int i = 0; i < pts.Length; i++)
                {
                    float a = Mathf.Deg2Rad * Mathf.Lerp(from, to, i / 12f);
                    pts[i] = new Vector2((12f + 9f * Mathf.Cos(a)) * k, (12f + 9f * Mathf.Sin(a)) * k);   // y hướng xuống
                }
                return pts;
            }
            Vector2[] Pl(params float[] xy)
            {
                var p = new Vector2[xy.Length / 2];
                for (int i = 0; i < p.Length; i++) p[i] = new Vector2(xy[i * 2] * k, xy[i * 2 + 1] * k);
                return p;
            }
            return Bake("CharRotateIcon", 28, 28, Slice.None,
                        Lines(2.6f * k, Solid("#FFFFFF"),
                              Arc(180f, 316.4f), Pl(21, 4, 21, 9, 16, 9),
                              Arc(0f, 136.4f), Pl(3, 20, 3, 15, 8, 15)));
        }

        /// <summary>Ô trang phục trống: nền trắng 70%, viền nét đứt 3px #B7C7D8, bo 22 (vẽ từng điểm ảnh ở 2×).</summary>
        private static Baked DashedSlot(float w, float h)
        {
            const float s = 2f, r = 22f, bw = 3f, dash = 10f, gapLen = 7f;
            int tw = Mathf.RoundToInt(w * s), th = Mathf.RoundToInt(h * s);
            var border = Hex("#B7C7D8");
            var inside = new Color(1f, 1f, 1f, 0.7f);
            return BakePixels($"CharOutfitSlot_{tw}x{th}", tw, th, System.FormattableString.Invariant($"dash2|{tw}|{th}|{r}|{bw}|{dash}|{gapLen}"), (px, py) =>
            {
                float x = (px + 0.5f) / s, y = (py + 0.5f) / s;
                // Khoảng cách có dấu tới mép chữ nhật bo góc (âm = bên trong).
                float qx = Mathf.Abs(x - w * 0.5f) - (w * 0.5f - r), qy = Mathf.Abs(y - h * 0.5f) - (h * 0.5f - r);
                float d = new Vector2(Mathf.Max(qx, 0f), Mathf.Max(qy, 0f)).magnitude + Mathf.Min(Mathf.Max(qx, qy), 0f) - r;
                float a = Mathf.Clamp01(0.5f - d * s);
                if (a <= 0f) return Color.clear;
                bool onBorder = d > -bw;
                if (!onBorder) { var c = inside; c.a *= a; return c; }
                // Nét đứt chạy liền quanh cả viền, kể cả góc bo (user muốn 23/11): vị trí tính theo chiều dài
                // dọc đường viền; chu kỳ co giãn chút để chu vi chia hết thành số nét chẵn — chỗ nối không lệch.
                float t = Along(x - w * 0.5f, y - h * 0.5f, w * 0.5f - r, h * 0.5f - r, r);
                float total = 4f * (w * 0.5f - r) + 4f * (h * 0.5f - r) + 2f * Mathf.PI * r;
                float period = total / Mathf.Max(1, Mathf.Round(total / (dash + gapLen)));
                bool on = (t % period) < period * dash / (dash + gapLen);
                var col = on ? border : inside;
                col.a *= a;
                return col;
            });
        }

        /// <summary>
        /// Chiều dài dọc viền chữ nhật bo góc (nửa cạnh thẳng ea × eb, bán kính r, tâm 0) tới điểm gần (cx, cy):
        /// đi theo chiều kim đồng hồ từ đầu cạnh trên.
        /// </summary>
        private static float Along(float cx, float cy, float ea, float eb, float r)
        {
            float q = Mathf.PI * 0.5f * r;
            float p1 = 2f * ea, p2 = p1 + q, p3 = p2 + 2f * eb, p4 = p3 + q, p5 = p4 + 2f * ea, p6 = p5 + q, p7 = p6 + 2f * eb;
            float Deg(float dx, float dy) => Mathf.Atan2(dy, dx) * Mathf.Rad2Deg;
            if (cx > ea && cy > eb) return p1 + (90f - Deg(cx - ea, cy - eb)) * Mathf.Deg2Rad * r;     // góc trên-phải
            if (cx > ea && cy < -eb) return p3 + (0f - Deg(cx - ea, cy + eb)) * Mathf.Deg2Rad * r;     // góc dưới-phải
            if (cx < -ea && cy < -eb) return p5 + (-90f - Deg(cx + ea, cy + eb)) * Mathf.Deg2Rad * r;  // góc dưới-trái
            if (cx < -ea && cy > eb) return p7 + (180f - Deg(cx + ea, cy - eb)) * Mathf.Deg2Rad * r;   // góc trên-trái
            // Cạnh thẳng: cạnh nào gần hơn (so khoảng vượt ra ngoài phần thẳng).
            float ox = Mathf.Abs(cx) - ea, oy = Mathf.Abs(cy) - eb;
            if (oy >= ox) return cy > 0f ? cx + ea : p4 + (ea - cx);   // trên / dưới
            return cx > 0f ? p2 + (eb - cy) : p6 + (cy + eb);         // phải / trái
        }
    }
}
