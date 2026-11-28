using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Coinpybara.Cards;
using Coinpybara.Inventory;
using Coinpybara.Shop;
using Coinpybara.UI;
using static Coinpybara.EditorTools.FigmaSkin;
using CB = Coinpybara.EditorTools.CharacterBuilder;
using GS = Coinpybara.EditorTools.GameplaySkin;
using SB = Coinpybara.EditorTools.ShopBuilder;
using SK = Coinpybara.EditorTools.ShopSkin;

namespace Coinpybara.EditorTools
{
    /// <summary>
    /// Dựng scene màn Kho đồ (Assets/Scenes/Inventory.unity) — menu Coinpybara ▸ Dựng màn Kho đồ.
    /// Theo Docs/HANDOFF_Coinpybara_KhoDo.md + Docs/inventory-screen-mockup.dc.html (24/11/2026), đi theo khuôn màn
    /// Nhân vật (CharacterBuilder): toạ độ trong code là toạ độ mockup 1920×1080 gốc trên-trái, khung trải hết vùng
    /// an toàn (cột trái bám mép trái, cột phải bám mép phải, phần giữa bám giữa).
    ///
    /// Cùng lúc tạo lại ba bảng tra trong Resources cho ván đấu (EquippedCosmetics):
    ///   • ShopCatalogLink.asset — trỏ tới ShopCatalog;
    ///   • DiceSkins.asset — xúc xắc → material 3D (Capy Cam + xúc xắc nào có Textures/Dice/&lt;ảnh&gt;_Atlas.png + _Height.png);
    ///   • CardFaceSets.asset — bộ mặt thẻ → ảnh từng lá (bộ gốc: Resources/CardsRounded; bộ khác: Sprites/CardFaces/&lt;id bộ&gt;/).
    /// Scene là đồ sinh ra, không chỉnh tay. Cần có trước: ShopCatalog (Dựng màn Cửa hàng) có hai món mặc định mới.
    /// </summary>
    internal static class InventoryBuilder
    {
        private const string Who = "InventoryBuilder";
        internal const string ScenePath = "Assets/Scenes/Inventory.unity";
        private const string LinkPath = "Assets/Resources/" + ShopCatalogLink.ResourcePath + ".asset";
        private const string DiceSkinPath = "Assets/Resources/" + DiceSkinLibrary.ResourcePath + ".asset";
        private const string FaceSetPath = "Assets/Resources/" + CardFaceSet.ResourcePath + ".asset";
        /// <summary>Ảnh từng lá của các bộ mặt thẻ khác bộ gốc: CardFaces/&lt;id bộ&gt;/&lt;cardId&gt;.png (đã bo góc như CardsRounded).</summary>
        internal const string CardFacesDir = "Assets/Sprites/CardFaces";

        private static readonly Color Navy = Hex("#1E3A5F");
        private static readonly Color White = Color.white;
        private static readonly Color Muted = Hex("#5A7391");

        private const float CardW = 248f, CardH = 214f, CardR = 30f;

        [MenuItem("Coinpybara/Dựng màn Kho đồ", false, 26)]
        private static void Build()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            var catalog = AssetDatabase.LoadAssetAtPath<ShopCatalog>(SB.CatalogPath);
            if (catalog == null)
            {
                Debug.LogError($"[{Who}] Chưa có {SB.CatalogPath} — chạy Coinpybara ▸ Dựng màn Cửa hàng trước.");
                return;
            }
            foreach (var id in new[] { ShopIds.BackCapycoin, ShopIds.FaceNguyenBan })
                if (catalog.Find(id) == null)
                {
                    Debug.LogError($"[{Who}] {SB.CatalogPath} thiếu món mặc định \"{id}\" (HANDOFF Kho đồ mục 5.1) — thêm vào asset rồi chạy lại.");
                    return;
                }
            if (GS.Font == null)
            {
                Debug.LogError($"[{Who}] Thiếu font {UIKit.FontPath} — chạy Coinpybara ▸ Công cụ lẻ ▸ Đặt font chữ trước.");
                return;
            }

            BuildLookups(catalog);

            var rebuild = SceneRebuild.Begin(ScenePath);
            if (rebuild == null) return;   // bấm Huỷ ở hộp hỏi lưu
            using (Output(SK.OutDir)) BuildScene(rebuild.Scene, catalog);
            rebuild.End();

            SceneOrder.Apply();
            AssetDatabase.SaveAssets();
            Debug.Log($"<color=#FFB347>[{Who}] Xong.</color> Scene {ScenePath}. Chạy lại Coinpybara ▸ Dựng màn hình chính để nút Kho đồ mở màn này.");
        }

        // ============================================================
        //  BẢNG TRA CHO VÁN ĐẤU (Resources)
        // ============================================================

        private static T LoadOrCreate<T>(string path) where T : ScriptableObject
        {
            var a = AssetDatabase.LoadAssetAtPath<T>(path);
            if (a != null) return a;
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            a = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(a, path);
            return a;
        }

        private static void BuildLookups(ShopCatalog catalog)
        {
            var link = LoadOrCreate<ShopCatalogLink>(LinkPath);
            link.catalog = catalog;
            EditorUtility.SetDirty(link);

            // Xúc xắc: Capy Cam dùng material sân đấu sẵn có; xúc xắc khác cần atlas + height cùng bố cục.
            var dice = LoadOrCreate<DiceSkinLibrary>(DiceSkinPath);
            var diceEntries = new List<DiceSkinLibrary.Entry>();
            var diceMissing = new List<string>();
            foreach (var item in catalog.InCategory(ShopCategory.Dice))
            {
                Material mat = null;
                if (item.ownedByDefault)
                    mat = AssetDatabase.LoadAssetAtPath<Material>(ThrowPieceSkin.DefaultDiceMaterialPath);
                else if (item.image != null)
                {
                    string name = Path.GetFileNameWithoutExtension(AssetDatabase.GetAssetPath(item.image));
                    string atlas = $"{ThrowPieceSkin.DiceTextureDir}/{name}_Atlas.png";
                    string height = $"{ThrowPieceSkin.DiceTextureDir}/{name}_Height.png";
                    if (File.Exists(atlas) && File.Exists(height)) mat = ThrowPieceSkin.DiceSkin("Arena_" + name, atlas, height);
                    else diceMissing.Add($"{item.displayName} ({name}_Atlas.png + {name}_Height.png)");
                }
                if (mat != null) diceEntries.Add(new DiceSkinLibrary.Entry { itemId = item.id, material = mat });
            }
            dice.entries = diceEntries.ToArray();
            EditorUtility.SetDirty(dice);
            if (diceMissing.Count > 0)
                Debug.Log($"[{Who}] Xúc xắc chưa có atlas 3D trong {ThrowPieceSkin.DiceTextureDir} (trong ván rơi về Capy Cam): {string.Join(", ", diceMissing)}.");

            // Mặt thẻ: bộ gốc trỏ vào Resources/CardsRounded; bộ khác lấy ảnh nào có trong Sprites/CardFaces/<id bộ>/.
            var kinds = CardDatabase.Kinds();
            var faces = LoadOrCreate<CardFaceSet>(FaceSetPath);
            var sets = new List<CardFaceSet.Set>();
            foreach (var item in catalog.InCategory(ShopCategory.CardFace))
            {
                var cards = new List<CardFaceSet.Card>();
                foreach (var k in kinds)
                {
                    var sprite = item.ownedByDefault
                        ? AssetDatabase.LoadAssetAtPath<Sprite>($"{CardRounding.RoundedDir}/{k.cardId}.png")
                        : FaceSprite($"{CardFacesDir}/{item.id}/{k.cardId}.png");
                    if (sprite != null) cards.Add(new CardFaceSet.Card { cardId = k.cardId, face = sprite });
                }
                sets.Add(new CardFaceSet.Set { itemId = item.id, cards = cards.ToArray() });
                if (cards.Count < kinds.Count)
                    Debug.Log($"[{Who}] Bộ mặt thẻ {item.displayName}: có {cards.Count}/{kinds.Count} ảnh lá" +
                              (item.ownedByDefault ? $" trong {CardRounding.RoundedDir}." : $" trong {CardFacesDir}/{item.id}/ — chưa đủ thì ẩn XEM BỘ THẺ, trong ván lá thiếu dùng bộ gốc."));
            }
            faces.sets = sets.ToArray();
            EditorUtility.SetDirty(faces);
            AssetDatabase.SaveAssets();
        }

        /// <summary>Ảnh lá của bộ mặt thẻ mới: nhập thành Sprite đơn (như CardsRounded). Không có file thì null.</summary>
        private static Sprite FaceSprite(string path)
        {
            if (!File.Exists(path)) return null;
            var ti = AssetImporter.GetAtPath(path) as TextureImporter;
            if (ti != null && (ti.textureType != TextureImporterType.Sprite || ti.spriteImportMode != SpriteImportMode.Single))
            {
                ti.textureType = TextureImporterType.Sprite;
                ti.spriteImportMode = SpriteImportMode.Single;
                ti.alphaIsTransparency = true;
                ti.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        // ============================================================
        //  SCENE
        // ============================================================

        private static void BuildScene(Scene scene, ShopCatalog catalog)
        {
            // Máy quay chỉ để xoá màn (màn chính tắt hết gốc khi Kho đồ mở chồng lên); UI là Canvas Overlay.
            var camGo = new GameObject("Inventory Camera", typeof(Camera), typeof(AudioListener));
            var cam = camGo.GetComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Hex("#8ED5FF");
            cam.cullingMask = 0;
            SceneManager.MoveGameObjectToScene(camGo, scene);

            var es = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            SceneManager.MoveGameObjectToScene(es, scene);

            var root = UIKit.MakeCanvasRoot("[Canvas_Inventory]", 10);
            root.GetComponent<CanvasScaler>().screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            SceneManager.MoveGameObjectToScene(root.gameObject, scene);

            // Nền BG_SanhMo phủ kín (ngoài vùng an toàn).
            var bg = GS.Dim(root, "Nen", White);
            bg.raycastTarget = false;
            bg.sprite = SB.Art("BG_SanhMo", 2048, false);
            var fit = bg.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fit.aspectRatio = 2560f / 1440f;

            var frame = SB.Stretch(root, "Khung");
            UIKit.WrapInSafeArea(root, frame.GetSiblingIndex(), 1);   // tránh tai thỏ; lớp phủ phía sau vẫn phủ kín

            var view = root.gameObject.AddComponent<InventoryScreen>();
            var so = new SerializedObject(view);
            so.FindProperty("catalog").objectReferenceValue = catalog;
            so.FindProperty("tutorialCatalog").objectReferenceValue = SceneOrder.Catalog();
            so.FindProperty("menuScene").stringValue = SceneOrder.MenuSceneName;

            BuildPreview(frame, so);
            CB.BuildHeader(frame, so, "Kho đồ", "Đã có");
            BuildGrid(frame, so);
            BuildInfo(frame, so);
            CB.BuildToast(frame, so);
            var gallery = BuildGallery(root);
            so.FindProperty("gallery").objectReferenceValue = gallery;
            var confirm = SB.BuildConfirm(root);   // popup Xác nhận mua của Cửa hàng
            so.FindProperty("confirmPopup").objectReferenceValue = confirm;
            so.ApplyModifiedPropertiesWithoutUndo();

            // Lưu scene ở trạng thái lúc mở màn (tab Xúc xắc). Lúc chạy InventoryScreen vẫn tự ẩn / điền lại.
            if (confirm.root != null) confirm.root.SetActive(false);
            gallery.gameObject.SetActive(false);
            CB.HideRef(so, "toast");
            CB.HideRef(so, "cardTemplate");
            CB.HideRef(so, "actionQuytIcon");
            CB.HideRef(so, "actionLockIcon");
            CB.HideRef(so, "backPair");
            CB.HideRef(so, "fanButton");
            CB.HideRef(so, "galleryButton");
            var dots = so.FindProperty("tabNewDots");
            for (int i = 0; i < dots.arraySize; i++)
                if (dots.GetArrayElementAtIndex(i).objectReferenceValue is GameObject dot) dot.SetActive(false);
        }

        // ============================================================
        //  GIỮA: QUẦNG SÁNG + XEM TRƯỚC + BẢNG TÊN (HANDOFF 3.3)
        // ============================================================

        private static void BuildPreview(RectTransform frame, SerializedObject so)
        {
            var glowRt = GS.Box(frame, "QuangSang", 610, 220, 700, 560);
            CB.AnchorX(glowRt, 0.5f);
            var glow = Undo.AddComponent<Image>(glowRt.gameObject);
            Apply(glow, BakeRadial("RadialGlow"));
            glow.color = new Color(126 / 255f, 224 / 255f, 181 / 255f, 0.55f);
            glow.raycastTarget = false;
            so.FindProperty("glow").objectReferenceValue = glow;

            // Một ảnh 520×520: xúc xắc, ảnh đại diện bộ thẻ.
            var single = GS.IconImage(frame, "AnhXemTruoc", 700, 250, 520, 520, null);
            CB.AnchorX(single.rectTransform, 0.5f);
            so.FindProperty("singleImage").objectReferenceValue = single;

            // Lưng: hai lá 240×360 trong khung 560 tại (680, 236), cách nhau 44; mỗi cột (lá + pill) xoay quanh tâm.
            // Web: trái −5°, phải +5° (xuôi kim đồng hồ) → Unity đổi dấu.
            var pair = GS.Box(frame, "HaiMatLung", 680, 236, 560, 418);
            CB.AnchorX(pair, 0.5f);
            so.FindProperty("backPair").objectReferenceValue = pair.gameObject;
            var navyPill = Bake("InvPillNavy", 52, 40, Slice.Horizontal, RR(0, 0, 52, 40, 20, Solid("#1E3A5F", 0.9f)));
            var purplePill = Bake("InvPillPurple", 52, 40, Slice.Horizontal, RR(0, 0, 52, 40, 20, V("#8C5BEA", "#6B44C2")));
            const float colStart = (560f - (240f * 2f + 44f)) * 0.5f;
            so.FindProperty("backNormalImage").objectReferenceValue = BackColumn(pair, "LungThuong", colStart + 120f, 5f, "Thẻ thường", navyPill);
            so.FindProperty("backMysteryImage").objectReferenceValue = BackColumn(pair, "LungHuyenBi", colStart + 120f + 284f, -5f, "Thẻ Huyền Bí", purplePill);

            // Mặt thẻ bộ gốc: xoè 3 lá 228×380 quanh mép dưới-giữa (web −13° / 0° / +13° → Unity +13 / 0 / −13), lá giữa trên cùng.
            var fanRt = GS.Box(frame, "XoeThe", 680, 250, 560, 520);
            CB.AnchorX(fanRt, 0.5f);
            var hit = Undo.AddComponent<Image>(fanRt.gameObject);
            hit.color = new Color(1f, 1f, 1f, 0f);
            var fanBtn = Undo.AddComponent<Button>(fanRt.gameObject);
            fanBtn.targetGraphic = hit;
            fanBtn.transition = Selectable.Transition.None;
            so.FindProperty("fanButton").objectReferenceValue = fanBtn;
            var fan = so.FindProperty("fanImages");
            fan.arraySize = 3;
            fan.GetArrayElementAtIndex(0).objectReferenceValue = FanCard(fanRt, "LaTrai", 184f, 430f, 13f);
            fan.GetArrayElementAtIndex(1).objectReferenceValue = FanCard(fanRt, "LaPhai", 376f, 430f, -13f);
            fan.GetArrayElementAtIndex(2).objectReferenceValue = FanCard(fanRt, "LaGiua", 280f, 400f, 0f);

            var plate = GS.Box(frame, "BangTen", 700, 872, 520, 78);
            CB.AnchorX(plate, 0.5f);
            Place(plate, Bake("CharNamePlate", 90, 78, Slice.Horizontal,
                RR(0, 0, 90, 78, 39, V("#24477A", "#1E3A5F"), Solid("#6EC6FF", 0.9f), 4, Align.Inside, Drop("#0F2440", 0.45f, 0, 6, 0))), "Bg");
            so.FindProperty("plateText").objectReferenceValue =
                GS.FText(plate, "Ten", 0, 0, 520, 72, 38, true, White, TextAlignmentOptions.Center, null, "Capy Cam");
        }

        /// <summary>Một cột lưng 240×418 (lá 240×360 + pill cách 18), tâm (cx, 209) trong khung, xoay <paramref name="rotZ"/> (Unity).</summary>
        private static Image BackColumn(RectTransform pair, string name, float cx, float rotZ, string label, Baked pill)
        {
            var col = GS.Box(pair, name, 0, 0, 240, 418);
            col.pivot = new Vector2(0.5f, 0.5f);
            col.anchoredPosition = new Vector2(cx, -209f);
            col.localEulerAngles = new Vector3(0f, 0f, rotZ);
            var img = GS.IconImage(col, "Anh", 0, 0, 240, 360, null);
            var tag = SB.Hug(col, "Nhan", 120, 378, 40, new Vector2(0.5f, 1f), pill, 18, 18, 0, 0, 0);
            SB.HText(tag, "Chu", label, 20, true, White, null);
            return img;
        }

        /// <summary>Một lá trong xấp xoè: mép dưới-giữa tại (bx, by) trong khung, xoay quanh điểm đó.</summary>
        private static Image FanCard(RectTransform parent, string name, float bx, float by, float rotZ)
        {
            var img = GS.IconImage(parent, name, 0, 0, 228, 380, null);
            var rt = img.rectTransform;
            rt.pivot = new Vector2(0.5f, 0f);
            rt.anchoredPosition = new Vector2(bx, -by);
            rt.localEulerAngles = new Vector3(0f, 0f, rotZ);
            return img;
        }

        // ============================================================
        //  CỘT TRÁI: 3 TAB LOẠI + LƯỚI (HANDOFF 3.2)
        // ============================================================

        private static void BuildGrid(RectTransform frame, SerializedObject so)
        {
            var panel = GS.Box(frame, "CotTrai", 40, 150, 560, 890);
            Place(panel, SK.Panel(40), "Nen");

            var tabOn = SK.Button("InvTab_On", SK.OrangeSoft, 112, 24, 5, 10, 14, 0.2f);
            var tabOff = SK.Button("InvTab_Off", SK.TabDefault, 112, 24, 5, 10, 14, 0.2f);
            var newDot = Bake("InvNewDot", 26, 26, Slice.None, Circle(0, 0, 26, V("#FF8FA3", "#E5485F"), Solid("#FFFFFF"), 3));
            string[] labels = { "Xúc xắc", "Lưng thẻ", "Mặt thẻ" };
            Sprite[] icons = { SB.Icon("Dice_CapyCam"), SB.RoundedCard("BACK_Normal"), SB.Icon("Icon_MatThe") };
            float[] iconW = { 58f, 40f, 58f };   // lưng thẻ dạng lá: 40×58
            const float tabW = (512f - 2f * 12f) / 3f;
            var buttons = so.FindProperty("tabButtons");
            var bgs = so.FindProperty("tabBackgrounds");
            var texts = so.FindProperty("tabLabels");
            var dots = so.FindProperty("tabNewDots");
            buttons.arraySize = bgs.arraySize = texts.arraySize = dots.arraySize = 3;
            for (int i = 0; i < 3; i++)
            {
                var tab = GS.Box(panel, $"Tab_{i + 1}", 24 + i * (tabW + 12f), 24, tabW, 112);
                var bg = Place(tab, i == 0 ? tabOn : tabOff, "Bg", raycast: true);
                var btn = Undo.AddComponent<Button>(tab.gameObject);
                btn.targetGraphic = bg;
                // Icon 58 cao + chữ 22, cả cụm canh giữa ô (chừa 5px bóng đáy).
                GS.IconImage(tab, "Icon", (tabW - iconW[i]) * 0.5f, 14, iconW[i], 58, icons[i]);
                var t = GS.FText(tab, "Chu", 0, 68, tabW, 36, 22, true, i == 0 ? White : Navy, TextAlignmentOptions.Center,
                                 i == 0 ? GS.OrangeOutline : null, labels[i]);
                t.enableWordWrapping = false;
                var dot = GS.IconImage(tab, "ChamMoi", tabW - 26f + 6f, -6f, 26, 26, newDot.sprite);
                buttons.GetArrayElementAtIndex(i).objectReferenceValue = btn;
                bgs.GetArrayElementAtIndex(i).objectReferenceValue = bg;
                texts.GetArrayElementAtIndex(i).objectReferenceValue = t;
                dots.GetArrayElementAtIndex(i).objectReferenceValue = dot.gameObject;
            }
            so.FindProperty("tabOnSprite").objectReferenceValue = tabOn.sprite;
            so.FindProperty("tabOffSprite").objectReferenceValue = tabOff.sprite;
            so.FindProperty("tabOnMaterial").objectReferenceValue = GS.OrangeOutline;
            so.FindProperty("tabOffMaterial").objectReferenceValue = GS.Font.material;

            // Lưới 2 cột cách 16 trong ScrollRect (6 xúc xắc = 3 hàng, vừa panel). Lề trên 4 cho thẻ nhô lên, dưới 6 cho bóng.
            const float gridY = 24f + 112f + 22f;
            var scroll = GS.Box(panel, "Cuon", 24, gridY, 512, 890f - 24f - gridY);
            var hit = Undo.AddComponent<Image>(scroll.gameObject);
            hit.color = new Color(1f, 1f, 1f, 0f);
            Undo.AddComponent<RectMask2D>(scroll.gameObject);
            var sr = Undo.AddComponent<ScrollRect>(scroll.gameObject);
            sr.horizontal = false;
            sr.movementType = ScrollRect.MovementType.Clamped;
            var content = TopStretch(scroll, "LuoiThe");
            var gl = Undo.AddComponent<GridLayoutGroup>(content.gameObject);
            gl.cellSize = new Vector2(CardW, CardH);
            gl.spacing = new Vector2(16f, 16f);
            gl.padding = new RectOffset(0, 0, 4, 6);
            gl.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            gl.constraintCount = 2;
            Undo.AddComponent<ContentSizeFitter>(content.gameObject).verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            sr.viewport = scroll;
            sr.content = content;
            so.FindProperty("gridScroll").objectReferenceValue = sr;
            so.FindProperty("grid").objectReferenceValue = content;
            so.FindProperty("cardTemplate").objectReferenceValue = BuildCardTemplate(content);
        }

        /// <summary>Nội dung cuộn dọc: neo trên, giãn ngang theo khung nhìn.</summary>
        private static RectTransform TopStretch(RectTransform parent, string name)
        {
            var content = GS.Box(parent, name, 0, 0, parent.sizeDelta.x, parent.sizeDelta.y);
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.offsetMin = new Vector2(0f, content.offsetMin.y);
            content.offsetMax = new Vector2(0f, content.offsetMax.y);
            content.anchoredPosition = new Vector2(0f, 0f);
            return content;
        }

        private static InventoryCard BuildCardTemplate(RectTransform content)
        {
            var rt = GS.Box(content, "TheMau", 0, 0, CardW, CardH);
            var card = Undo.AddComponent<InventoryCard>(rt.gameObject);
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
                card.backgroundByRarity[r] = CB.CardBg(r, false, CardH).sprite;
                card.selectedByRarity[r] = CB.CardBg(r, true, CardH).sprite;
                card.rarityTagByRarity[r] = CB.RarityChip(r, 30).sprite;
            }
            card.background = Place(body, CB.CardBg(0, false, CardH), "Nen");
            card.selectedBackground = Place(body, CB.CardBg(0, true, CardH), "NenChon");
            card.selectedBackground.enabled = false;

            // Ảnh canh giữa vùng cao 150 trên cùng (lề trên 4); cỡ đổi lúc chạy theo dạng ảnh (vuông / lá).
            card.picture = GS.IconImage(body, "Anh", 0, 0, 150, 150, null);
            var prt = card.picture.rectTransform;
            prt.anchorMin = prt.anchorMax = new Vector2(0.5f, 1f);
            prt.pivot = new Vector2(0.5f, 0.5f);
            prt.anchoredPosition = new Vector2(0f, -(4f + 75f));
            card.squareSize = new Vector2(150f, 150f);
            card.cardSize = new Vector2(92f, 144f);

            var tag = SB.Hug(body, "DoHiem", CardW - 10f, 10, 30, Vector2.one, CB.RarityChip(0, 30), 10, 10, 0, 0, 0);
            card.rarityTag = tag.Find("Bg").GetComponent<Image>();
            card.rarityText = SB.HText(tag, "Chu", "THƯỜNG", 15, true, Navy, null);

            var newTag = SB.Hug(body, "Moi", 10, 10, 34, Vector2.up, CB.Chip("CharNewChip", "#FFC2CE", "#F06A84", "#C2405E", 34), 12, 12, 0, 0, 0);
            SB.HText(newTag, "Chu", "MỚI", 18, true, White, null);
            card.newTag = newTag.gameObject;

            // ✓ ĐANG DÙNG: góc dưới-trái ngay trên dải tên (bottom 64 trong viền 4).
            var eq = SB.Hug(body, "DangDung", 10, CardH - 68f - 34f, 34, Vector2.up, CB.Chip("CharEquipChip", "#C4F5DF", "#4FC896", "#2F9C6C", 34), 8, 12, 0, 0, 4);
            SB.HIcon(eq, "Tich", Bake("CharCheck", 18, 18, Slice.None,
                Lines(3f, Solid("#12452F"), new[] { new Vector2(3.75f, 9f), new Vector2(7.5f, 12.75f), new Vector2(14.25f, 5.25f) })).sprite, 18);
            SB.HText(eq, "Chu", "ĐANG DÙNG", 17, true, Hex("#12452F"), null);
            card.equippedTag = eq.gameObject;

            // Dải tên cao 54, navy 92%, trong viền trắng 4, bo theo lòng thẻ. Chữ 23, lề 18 / 14, ổ khoá 34 bên phải.
            const float stripH = 54f;
            var strip = GS.Box(body, "DaiTen", 4, CardH - 4f - stripH, CardW - 8f, stripH);
            Place(strip, Bake("InvNameStrip", 64, stripH, Slice.Horizontal,
                RR(0, 0, 64, stripH, 0, Solid("#1E3A5F", 0.92f)).Clip(0, -(CardH - 8f - stripH), 64, CardH - 8f, CardR - 4f)), "Bg");
            card.nameText = GS.FText(strip, "Ten", 18, 0, CardW - 8f - 18f - 14f - 34f - 6f, stripH, 23, true, White,
                                     TextAlignmentOptions.MidlineLeft, null, "Capy Cam");
            card.nameText.enableWordWrapping = false;
            card.lockIcon = GS.IconImage(strip, "Khoa", CardW - 8f - 14f - 34f, (stripH - 34f) * 0.5f, 34, 34, SB.Icon("Icon_OKhoa")).gameObject;
            return card;
        }

        // ============================================================
        //  CỘT PHẢI: THÔNG TIN + XEM BỘ THẺ + NÚT CHÍNH (HANDOFF 3.4, 3.5)
        // ============================================================

        private static void BuildInfo(RectTransform frame, SerializedObject so)
        {
            var panel = GS.Box(frame, "CotPhai", 1320, 150, 560, 890);
            CB.AnchorX(panel, 1f);
            Place(panel, SK.Panel(40), "Nen");

            const float padX = 32f, innerW = 560f - 2f * padX;
            const float btnH = 116f, subH = 26f, gap = 8f, padBottom = 34f;
            const float galH = 96f, galGap = 18f;
            float btnY = 890f - padBottom - subH - gap - btnH;
            float galY = btnY - galGap - galH;

            // Các khối xếp dọc cách nhau 14 (không có khối Nguồn / Cách nhận — user bỏ ở màn này).
            var col = GS.Box(panel, "ThongTin", padX, 30, innerW, galY - 14f - 30f);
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
            var tag = SB.Hug(tagRow, "DoHiem", 0, 0, 38, Vector2.up, CB.RarityChip(0, 38), 16, 16, 0, 0, 0, fit: false);
            so.FindProperty("infoRarityTag").objectReferenceValue = tag.Find("Bg").GetComponent<Image>();
            so.FindProperty("infoRarityText").objectReferenceValue = SB.HText(tag, "Chu", "THƯỜNG", 20, true, Navy, null);
            var inUse = SB.Hug(tagRow, "DangDung", 0, 0, 38, Vector2.up,
                Bake("CharInUseChip", 50, 38, Slice.Horizontal, RR(0, 0, 50, 38, 19, Solid("#DFF7EC"), Solid("#4FC896"), 2)),
                14, 14, 0, 0, 0, fit: false);
            SB.HText(inUse, "Chu", "Đang dùng trong ván", 19, true, Hex("#1E6B4A"), null);
            so.FindProperty("equippedChip").objectReferenceValue = inUse.gameObject;
            var ranks = so.FindProperty("infoRarityTagByRarity");
            ranks.arraySize = 4;
            for (int r = 0; r < 4; r++) ranks.GetArrayElementAtIndex(r).objectReferenceValue = CB.RarityChip(r, 38).sprite;

            // 2. Tên 54 đậm.
            so.FindProperty("infoName").objectReferenceValue = CB.LayoutText(col, "Ten", 54, true, Navy, "Capy Cam");

            // 3. Dòng loại 23 #5A7391, lùi lên 6 (khung bọc có lề trên −6).
            var typeBox = GS.Box(col, "KhoiLoai", 0, 0, innerW, 37);
            var tv = Undo.AddComponent<VerticalLayoutGroup>(typeBox.gameObject);
            tv.padding = new RectOffset(0, 0, -6, 0);
            tv.childControlWidth = tv.childControlHeight = true;
            tv.childForceExpandWidth = true;
            tv.childForceExpandHeight = false;
            so.FindProperty("infoType").objectReferenceValue = CB.LayoutText(typeBox, "Loai", 23, true, Muted, "Xúc xắc");

            // 4. Mô tả 25, cao tối thiểu 68, giãn dòng 1,35 (Baloo gốc 1,6).
            var desc = CB.LayoutText(col, "MoTa", 25, false, Hex("#3B5675"), "");
            desc.lineSpacing = -25f;
            desc.GetComponent<LayoutElement>().minHeight = 68;
            so.FindProperty("infoDescription").objectReferenceValue = desc;

            // 5. Chỉ tab Mặt thẻ: XEM BỘ THẺ (Blue, cao 96, bo 30, bóng đặc 9), cách nút chính 18.
            var gal = SB.BigButton(panel, "NutXemBoThe", padX, galY, innerW, galH, SK.Button("InvGallery_Blue", SK.Blue, galH, 30, 9, 14, 16, 0.22f), 14, out var galContent);
            SB.HIcon(galContent, "Icon", GridIcon().sprite, 40);
            SB.HText(galContent, "Chu", "XEM BỘ THẺ", 36, true, White, GS.NavyOutline);
            so.FindProperty("galleryButton").objectReferenceValue = gal;

            // 6. Nút chính ghim đáy panel + dòng phụ (cùng ảnh nút với màn Nhân vật).
            var styles = new[] { SK.Orange, SK.Green, SK.Gray, SK.Blue, SK.Navy };
            string[] styleNames = { "Orange", "Green", "Gray", "Blue", "Navy" };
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

        // ============================================================
        //  XEM CẢ BỘ THẺ (HANDOFF mục 4)
        // ============================================================

        private static CardGalleryView BuildGallery(RectTransform root)
        {
            var host = SB.Stretch(root, "XemCaBoThe");
            var view = Undo.AddComponent<CardGalleryView>(host.gameObject);
            var so = new SerializedObject(view);
            so.FindProperty("root").objectReferenceValue = host.gameObject;

            GS.Dim(host, "PhuToi", Hex("#0A142E", 0.62f));
            var frame = SB.CenteredFrame(host, "Khung");

            const float panelR = 44f, ps = panelR * 2f + 16f;
            var panel = GS.Box(frame, "Panel", 100, 56, 1720, 968);
            Place(panel, Bake("InvGalleryPanel", ps, ps, Slice.Full,
                RR(0, 0, ps, ps, panelR, SK.Cream.Fill, Solid("#A9BCD0", 0.8f), 4, Align.Inside, Drop("#0A142E", 0.35f, 0, 10, 0))), "Nen");

            // Đầu panel: tên bộ 50 đậm tại (44, 26) + "35 mẫu · 88 lá" 26; khung chữ cao 80 (Baloo 1,6 em).
            var head = SB.Hug(panel, "Dau", 44, 26f - 12f, 80, Vector2.up, null, 0, 0, 0, 0, 18);
            so.FindProperty("titleText").objectReferenceValue = SB.HText(head, "Ten", "Capy Nguyên Bản", 50, true, Navy, null);
            so.FindProperty("countText").objectReferenceValue = SB.HText(head, "So", "35 mẫu · 88 lá", 26, true, Muted, null);

            var close = GS.Box(panel, "NutDong", 1720f - 28f - 76f, 22, 76, 76);
            var closeBg = Place(close, CloseButton76(), "Bg", raycast: true);
            var closeBtn = Undo.AddComponent<Button>(close.gameObject);
            closeBtn.targetGraphic = closeBg;
            so.FindProperty("closeButton").objectReferenceValue = closeBtn;

            // Hàng nút lọc tại (44, 118), cao 58, cách 12 — kiểu tab lọc màn Nhân vật.
            var row = SB.Hug(panel, "HangLoc", 44, 118, 58, Vector2.up, null, 0, 0, 0, 0, 12);
            var chipOn = SK.Button("CharFilter_On", SK.OrangeSoft, 58, 22, 5, 10, 14, 0.2f);
            var chipOff = SK.Button("CharFilter_Off", SK.TabDefault, 58, 22, 5, 10, 14, 0.2f);
            var chip = SB.Hug(row, "LocMau", 0, 0, 58, Vector2.up, chipOff, 22, 22, 0, 5, 0, fit: false);
            var chipBg = chip.Find("Bg").GetComponent<Image>();
            chipBg.raycastTarget = true;
            var chipBtn = Undo.AddComponent<Button>(chip.gameObject);
            chipBtn.targetGraphic = chipBg;
            SB.HText(chip, "Chu", "Tất cả · 35", 23, true, Navy, null);
            so.FindProperty("chipRow").objectReferenceValue = row;
            so.FindProperty("chipTemplate").objectReferenceValue = chipBtn;
            so.FindProperty("chipOnSprite").objectReferenceValue = chipOn.sprite;
            so.FindProperty("chipOffSprite").objectReferenceValue = chipOff.sprite;
            so.FindProperty("chipOnMaterial").objectReferenceValue = GS.OrangeOutline;
            so.FindProperty("chipOffMaterial").objectReferenceValue = GS.Font.material;

            // Vùng cuộn dọc (44, 200) 1632×736: tiêu đề nhóm + lưới, xếp dọc.
            var scroll = GS.Box(panel, "Cuon", 44, 200, 1632, 736);
            var hit = Undo.AddComponent<Image>(scroll.gameObject);
            hit.color = new Color(1f, 1f, 1f, 0f);
            Undo.AddComponent<RectMask2D>(scroll.gameObject);
            var sr = Undo.AddComponent<ScrollRect>(scroll.gameObject);
            sr.horizontal = false;
            sr.movementType = ScrollRect.MovementType.Clamped;
            var content = TopStretch(scroll, "NoiDung");
            var vl = Undo.AddComponent<VerticalLayoutGroup>(content.gameObject);
            vl.childAlignment = TextAnchor.UpperLeft;
            vl.childControlWidth = vl.childControlHeight = true;
            vl.childForceExpandWidth = true;
            vl.childForceExpandHeight = false;
            Undo.AddComponent<ContentSizeFitter>(content.gameObject).verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            sr.viewport = scroll;
            sr.content = content;
            so.FindProperty("scroll").objectReferenceValue = sr;
            so.FindProperty("content").objectReferenceValue = content;

            // Mẫu (tắt), CardGalleryView nhân bản vào NoiDung.
            var holder = GS.Box(panel, "Mau", 44, 200, 1632, 0);

            // Tiêu đề nhóm: tên 28 đậm + "{mẫu} · {lá}" 22; cách nhóm trên 6, cách lưới 14.
            var header = GS.Box(holder, "TieuDeMau", 0, 0, 1632, 64);
            var hl = Undo.AddComponent<HorizontalLayoutGroup>(header.gameObject);
            hl.padding = new RectOffset(0, 0, 6, 14);
            hl.spacing = 12;
            hl.childAlignment = TextAnchor.LowerLeft;
            hl.childControlWidth = hl.childControlHeight = true;
            hl.childForceExpandWidth = hl.childForceExpandHeight = false;
            SB.HText(header, "Ten", "Bảo vật", 28, true, Navy, null);
            SB.HText(header, "So", "5 mẫu · 28 lá", 22, true, Muted, null);
            so.FindProperty("headerTemplate").objectReferenceValue = header;

            // Lưới: cách nhau 20, lề phải 16, lề dưới 30. Cỡ ô / số cột đặt lúc chạy (dọc 8 cột 3:5, Minigame 4 cột cao 233).
            var grid = GS.Box(holder, "LuoiMau", 0, 0, 1632, 100);
            var gl = Undo.AddComponent<GridLayoutGroup>(grid.gameObject);
            gl.padding = new RectOffset(0, 16, 0, 30);
            gl.spacing = new Vector2(20f, 20f);
            gl.childAlignment = TextAnchor.UpperLeft;
            gl.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            gl.constraintCount = 8;
            gl.cellSize = new Vector2(184.5f, 307.5f);
            so.FindProperty("gridTemplate").objectReferenceValue = gl;

            // Ô một lá: ảnh canh giữa (xoay −90° nếu Minigame) + nhãn ×N góc dưới-phải (right 6, bottom 8).
            var cell = GS.Box(holder, "LaMau", 0, 0, 184.5f, 307.5f);
            var cellHit = Undo.AddComponent<Image>(cell.gameObject);
            cellHit.color = new Color(1f, 1f, 1f, 0f);
            var cellBtn = Undo.AddComponent<Button>(cell.gameObject);
            cellBtn.targetGraphic = cellHit;
            cellBtn.transition = Selectable.Transition.None;
            var art = GS.IconImage(cell, "Anh", 0, 0, 184.5f, 307.5f, null);
            var art_rt = art.rectTransform;
            art_rt.anchorMin = art_rt.anchorMax = art_rt.pivot = new Vector2(0.5f, 0.5f);
            art_rt.anchoredPosition = Vector2.zero;
            var copies = GS.Box(cell, "SoBan", 0, 0, 44, 32);
            copies.anchorMin = copies.anchorMax = copies.pivot = new Vector2(1f, 0f);
            copies.anchoredPosition = new Vector2(-6f, 8f);
            var cbg = Place(copies, Bake("InvCopiesPill", 44, 32, Slice.Horizontal, RR(0, 0, 44, 32, 16, Solid("#1E3A5F", 0.92f), Solid("#8FD3FF"), 2)), "Bg");
            Undo.AddComponent<LayoutElement>(cbg.gameObject).ignoreLayout = true;
            var chl = Undo.AddComponent<HorizontalLayoutGroup>(copies.gameObject);
            chl.padding = new RectOffset(10, 10, 0, 0);
            chl.childAlignment = TextAnchor.MiddleCenter;
            chl.childControlWidth = chl.childControlHeight = true;
            chl.childForceExpandWidth = chl.childForceExpandHeight = false;
            Undo.AddComponent<ContentSizeFitter>(copies.gameObject).horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            SB.HText(copies, "Chu", "×2", 18, true, White, null);
            so.FindProperty("cellTemplate").objectReferenceValue = cellBtn;

            header.gameObject.SetActive(false);
            grid.gameObject.SetActive(false);
            cell.gameObject.SetActive(false);
            chip.gameObject.SetActive(false);

            // Phóng to: lớp tối 72% kín màn hình, chạm đâu cũng đóng. Lá 456×760 trong khung tại (732, 70).
            var zoom = SB.Stretch(host, "PhongTo");
            var zoomBg = Undo.AddComponent<Image>(zoom.gameObject);
            zoomBg.color = UIKit.DarkOverlay(Hex("#0A142E", 0.72f));   // bù cho không gian màu Linear
            var zoomBtn = Undo.AddComponent<Button>(zoom.gameObject);
            zoomBtn.targetGraphic = zoomBg;
            zoomBtn.transition = Selectable.Transition.None;
            var zf = SB.CenteredFrame(zoom, "Khung");
            var zImg = GS.IconImage(zf, "La", 0, 0, 456, 760, null);
            var zrt = zImg.rectTransform;
            zrt.pivot = new Vector2(0.5f, 0.5f);
            zrt.anchoredPosition = new Vector2(732f + 228f, -(70f + 380f));
            var pill = GS.Box(zf, "SoBan", 760, 860, 400, 56);
            Place(pill, Bake("InvZoomPill", 68, 56, Slice.Horizontal, RR(0, 0, 68, 56, 28, Solid("#1E3A5F", 0.94f), Solid("#8FD3FF"), 3)), "Bg");
            so.FindProperty("zoomCopiesText").objectReferenceValue =
                GS.FText(pill, "Chu", 0, 0, 400, 56, 24, true, White, TextAlignmentOptions.Center, null, "2 lá như thế này trong bộ");
            GS.FText(zf, "GoiY", 610, 944, 700, 40, 24, true, White, TextAlignmentOptions.Center, GS.NavyOutline, "Chạm bất kỳ đâu để thu nhỏ");
            so.FindProperty("zoomLayer").objectReferenceValue = zoomBtn;
            so.FindProperty("zoomImage").objectReferenceValue = zImg;
            zoom.gameObject.SetActive(false);

            so.ApplyModifiedPropertiesWithoutUndo();
            return view;
        }

        // ============================================================
        //  HÌNH
        // ============================================================

        /// <summary>Nút × tròn 76 hồng (Pink), viền 4 #C2405E, bóng đặc 0 6 0; dấu × trắng nét 4 (khung 24, icon 34).</summary>
        internal static Baked CloseButton76()
        {
            const float k = 34f / 24f, o = (76f - 34f) * 0.5f;
            Vector2 P(float x, float y) => new Vector2(o + x * k, o + y * k);
            return Bake("InvCloseButton76", 76, 76, Slice.None,
                        RR(0, 0, 76, 76, 38, SK.Pink.Fill, Solid("#C2405E"), 4, Align.Inside, Drop("#C2405E", 1f, 0, 6, 0)),
                        Lines(4f * k, Solid("#FFFFFF"), new[] { P(6, 6), P(18, 18) }, new[] { P(18, 6), P(6, 18) }));
        }

        /// <summary>Icon lưới 4 ô 40×40 (khung 24): nét navy 5 dưới nét trắng 2,4, ô 7×7 bo 1,5.</summary>
        private static Baked GridIcon()
        {
            const float k = 40f / 24f;
            var layers = new List<Layer>();
            foreach (var (stroke, w) in new[] { ("#1E3A5F", 5f), ("#FFFFFF", 2.4f) })
                foreach (var p in new[] { new Vector2(3, 3), new Vector2(14, 3), new Vector2(3, 14), new Vector2(14, 14) })
                    layers.Add(RR(p.x * k, p.y * k, 7f * k, 7f * k, 1.5f * k, null, Solid(stroke), w * k, Align.Center));
            return Bake("InvGridIcon", 40, 40, Slice.None, layers.ToArray());
        }
    }
}
