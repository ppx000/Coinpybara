using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Coinpybara.Shop;
using static Coinpybara.EditorTools.FigmaSkin;
using GS = Coinpybara.EditorTools.GameplaySkin;
using SK = Coinpybara.EditorTools.ShopSkin;

namespace Coinpybara.EditorTools
{
    /// <summary>
    /// Dựng scene Cửa hàng (Assets/Scenes/Shop.unity) — menu Coinpybara ▸ Dựng màn Cửa hàng.
    /// Bố cục theo Figma "Nguyễn Bảo Phú" ▸ trang "Coinpybara Shop UI" (HANDOFF_Coinpybara_Shop.md, 11/11/2026):
    /// khung 1920×1080 đặt giữa Canvas (Expand: màn rộng hơn chỉ lộ thêm nền hai bên), toạ độ trong code là
    /// toạ độ Figma, gốc góc trên-trái.
    ///
    /// ĐỢT 1: header, 7 tab, Nổi bật, Nhân vật, Xúc xắc, Lưng thẻ, popup Xác nhận mua + Nhận được.
    /// ĐỢT 2+3 (12/11/2026): tab Giới hạn (gacha Rung Cây: cây tách lớp, Kết quả, Thông tin / Lịch sử,
    /// Thiếu Ngọc) và màn Nạp Ngọc.
    ///
    /// Ảnh: Assets/Sprites/UI/Shop/ (chép từ gói bàn giao, giữ tên file). Hình UI (nút, nhãn, panel) vẽ bằng
    /// <see cref="ShopSkin"/> ra Assets/Sprites/UI/Shop/Generated. Danh mục hàng: <see cref="CatalogPath"/> —
    /// chạy lại menu KHÔNG ghi đè danh mục.
    /// </summary>
    internal static class ShopBuilder
    {
        private const string Who = "ShopBuilder";
        internal const string ScenePath = "Assets/Scenes/Shop.unity";
        internal const string CatalogPath = "Assets/Data/ShopCatalog.asset";
        internal const string ArtDir = "Assets/Sprites/UI/Shop/";

        private static readonly Color Navy = Hex("#1E3A5F");
        private static readonly Color Sub = Hex("#3D5A80");
        private static readonly Color White = Color.white;

        /// <summary>Ảnh bắt buộc của đợt 1 (tên file trong gói bàn giao).</summary>
        private static readonly string[] RequiredArt =
        {
            "BG_SanhMo", "Icon_Quyt", "Icon_Ngoc", "Icon_Sparkle", "Icon_Star", "Icon_Shirt", "Icon_QuaTang", "Icon_OKhoa",
            "Char_CapyCa", "Char_CapyGa", "Char_CapyCaSau", "Char_Vit", "Char_CapyVit", "Char_Bumblebara",
            "Dice_CapyCam", "Dice_GoSoi", "Dice_BacHa", "Dice_KeoDau", "Dice_DemSao", "Dice_HoangKim",
            "Back_BacHa_Thuong", "Back_BacHa_HuyenBi", "Back_ToOng_Thuong", "Back_ToOng_HuyenBi",
            "CardSet_CapyQuyt",
            "Gacha_BG", "Tree_Than", "Tree_Tan", "Fruit_Cam", "Fruit_QuytVang_KimLoai", "FX_Sparkle", "FX_La",
            "Pack_Ngoc_1", "Pack_Ngoc_2", "Pack_Ngoc_3", "Pack_Ngoc_4", "Pack_Ngoc_5", "Pack_Ngoc_6",
        };

        [MenuItem("Coinpybara/Dựng màn Cửa hàng", false, 24)]
        private static void Build()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            var missing = new List<string>();
            foreach (var f in RequiredArt) if (!File.Exists($"{ArtDir}{f}.png")) missing.Add(f + ".png");
            if (missing.Count > 0)
            {
                Debug.LogError($"[{Who}] Thiếu ảnh trong {ArtDir}: {string.Join(", ", missing)} — chép từ gói bàn giao Cửa hàng rồi chạy lại.");
                return;
            }
            if (GS.Font == null)
            {
                Debug.LogError($"[{Who}] Thiếu font {UIKit.FontPath} — chạy Coinpybara ▸ Công cụ lẻ ▸ Đặt font chữ trước.");
                return;
            }

            var catalog = EnsureCatalog();
            foreach (var f in BackArt) Art(f, BackArtSize);   // danh mục cũ không gọi lại Add → đặt cỡ nhập ở đây

            var rebuild = SceneRebuild.Begin(ScenePath);
            if (rebuild == null) return;   // bấm Huỷ ở hộp hỏi lưu
            using (Output(SK.OutDir)) BuildScene(rebuild.Scene, catalog);
            rebuild.End();

            SceneOrder.Apply();
            AssetDatabase.SaveAssets();
            Debug.Log($"<color=#FFB347>[{Who}] Xong.</color> Scene {ScenePath}, danh mục {CatalogPath}. " +
                      "Mở MainMenu rồi bấm Play → nút Cửa hàng (hiện sau khi xong Hướng dẫn).");
        }

        // ============================================================
        //  ẢNH
        // ============================================================

        /// <summary>Ảnh minh hoạ từ gói bàn giao: Sprite, thu nhỏ khi nhập (maxSize), có mip, nén chất lượng cao.</summary>
        internal static Sprite Art(string file, int maxSize = 512, bool mip = true)
        {
            string path = $"{ArtDir}{file}.png";
            var ti = AssetImporter.GetAtPath(path) as TextureImporter;
            if (ti == null)
            {
                Debug.LogError($"[{Who}] Không thấy {path}.");
                return null;
            }
            if (ti.textureType != TextureImporterType.Sprite || ti.spriteImportMode != SpriteImportMode.Single
                || ti.maxTextureSize != maxSize || ti.mipmapEnabled != mip || !ti.alphaIsTransparency
                || ti.textureCompression != TextureImporterCompression.CompressedHQ)
            {
                ti.textureType = TextureImporterType.Sprite;
                ti.spriteImportMode = SpriteImportMode.Single;
                ti.alphaIsTransparency = true;
                ti.mipmapEnabled = mip;
                ti.maxTextureSize = maxSize;
                ti.textureCompression = TextureImporterCompression.CompressedHQ;
                ti.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        internal static Sprite Icon(string file) => Art(file, 256);

        /// <summary>Tỉ lệ rộng / cao của lưng thẻ (= lá bài trên bàn, BACK_Normal 1620×2700).</summary>
        internal const float BackAspect = 3f / 5f;

        /// <summary>Ảnh lưng thẻ cũng dán lên lá bài 3D và bảng phóng to trong ván → nhập đủ độ phân giải (720×1200 gốc).</summary>
        private const int BackArtSize = 2048;
        private static readonly string[] BackArt = { "Back_BacHa_Thuong", "Back_BacHa_HuyenBi", "Back_ToOng_Thuong", "Back_ToOng_HuyenBi" };

        // ============================================================
        //  DANH MỤC (số mẫu của bản thiết kế — chỉ tạo khi chưa có)
        // ============================================================

        private static ShopCatalog EnsureCatalog()
        {
            var cat = AssetDatabase.LoadAssetAtPath<ShopCatalog>(CatalogPath);
            if (cat != null) return cat;

            Directory.CreateDirectory(Path.GetDirectoryName(CatalogPath));
            cat = ScriptableObject.CreateInstance<ShopCatalog>();
            const string backSub = "Lưng thẻ · 2 mặt";

            // Nhân vật (Shop_NhanVat). Capy Gà, Gỗ Sồi: thưởng Hướng dẫn, thiết kế không có giá → khoá "Hướng dẫn".
            // Mô tả nhân vật: HANDOFF_Coinpybara_Characters mục 6 (bản tạm, user cho điền trước).
            Add(cat, ShopIds.CapyCa, "Capy Cá", ShopCategory.Character, ShopRarity.Common, 0, "Char_CapyCa", owned: true,
                desc: "Lúc nào cũng ôm khư khư chú cá xanh, ai hỏi mượn cũng lắc đầu.");
            Add(cat, ShopIds.CapyGa, "Capy Gà", ShopCategory.Character, ShopRarity.Rare, 0, "Char_CapyGa", lockLabel: "Hướng dẫn",
                desc: "Đội mũ gà con cho ấm đầu, má ửng hồng mỗi lần thắng đấu giá.");
            Add(cat, ShopIds.CapyCaSau, "Capy Cá Sấu", ShopCategory.Character, ShopRarity.Rare, 1000, "Char_CapyCaSau", isNew: true,
                desc: "Ngồi vững trên lưng bạn cá sấu, chẳng ai bắt nạt được.");
            Add(cat, ShopIds.Vit, "Vịt", ShopCategory.Character, ShopRarity.Epic, 1500, "Char_Vit",
                desc: "Bạn vịt mỏ to nhất hồ, há mỏ một cái là nuốt trọn cả đồng xu.");
            Add(cat, ShopIds.CapyVit, "Capy Vịt", ShopCategory.Character, ShopRarity.Epic, 0, "Char_CapyVit", lockLabel: "Hạng Vàng",
                desc: "Capy lim dim ôm chặt bạn vịt nhỏ, hai đứa chưa rời nhau nửa bước.");
            Add(cat, ShopIds.Bumblebara, "Bumblebara", ShopCategory.Character, ShopRarity.Legendary, 0, "Char_Bumblebara", lockLabel: "Giới hạn",
                desc: "Ong béo béo cực dễ thương. Áo len sọc ong vàng nâu, đôi cánh xanh nhỏ xíu. Vỗ cánh bay vo ve khi đi trên bàn.");

            // Xúc xắc (Shop_XucXac). Mô tả tạm: HANDOFF_Coinpybara_KhoDo mục 5.3 (user cho điền trước).
            Add(cat, ShopIds.DiceCapyCam, "Capy Cam", ShopCategory.Dice, ShopRarity.Common, 0, "Dice_CapyCam", owned: true,
                desc: "Cam bóng như quả quýt, mặt 1 là gương mặt capy đang cười.");
            Add(cat, ShopIds.DiceGoSoi, "Gỗ Sồi", ShopCategory.Dice, ShopRarity.Common, 0, "Dice_GoSoi", lockLabel: "Hướng dẫn",
                desc: "Gỗ sồi đánh bóng, chấm nâu khắc chìm, cầm lên nghe ấm tay.");
            Add(cat, ShopIds.DiceBacHa, "Bạc Hà", ShopCategory.Dice, ShopRarity.Common, 400, "Dice_BacHa",
                desc: "Xanh bạc hà mát mắt, chấm xanh đậm nổi bật trên bàn cỏ.");
            Add(cat, ShopIds.DiceKeoDau, "Kẹo Dâu", ShopCategory.Dice, ShopRarity.Rare, 700, "Dice_KeoDau", isNew: true,
                desc: "Hồng bóng như viên kẹo dâu, chấm trắng dễ đọc từ xa.");
            Add(cat, ShopIds.DiceDemSao, "Đêm Sao", ShopCategory.Dice, ShopRarity.Epic, 1200, "Dice_DemSao", discount: "−20%",
                desc: "Bầu trời đêm xoáy đầy sao, chấm vàng sáng như trăng tròn.");
            Add(cat, ShopIds.DiceHoangKim, "Hoàng Kim", ShopCategory.Dice, ShopRarity.Legendary, 0, "Dice_HoangKim", lockLabel: "Hạng Kim Cương",
                desc: "Vàng ròng lấp lánh, chấm đá tím. Phần thưởng của người lên Kim Cương.");

            // Lưng thẻ (Shop_LungThe). Bộ lưng Capycoin = lưng gốc của game, đứng ĐẦU loại để DefaultFor() trả về nó;
            // trang Lưng thẻ của Cửa hàng không hiện món mặc định (ShopCatalogPage).
            Add(cat, ShopIds.BackCapycoin, "Bộ lưng Capycoin", ShopCategory.CardBack, ShopRarity.Common, 0, null, owned: true,
                pic: RoundedCard("BACK_Normal"), picAlt: RoundedCard("BACK_Mystery"), sub: backSub,
                desc: "Lưng gốc của Coinpybara: đồng Capycoin trên nền tối. Lưng Huyền Bí thay đồng xu bằng dấu hỏi.");
            // Chỉ là quà màn 5 Hướng dẫn, không bán (user chốt 03/12/2026 — trước đây vừa bán 600 Quýt vừa là quà).
            Add(cat, ShopIds.BackBacHa, "Bộ lưng Bạc Hà", ShopCategory.CardBack, ShopRarity.Rare, 0, "Back_BacHa_Thuong",
                alt: "Back_BacHa_HuyenBi", sub: backSub, lockLabel: "Hướng dẫn",
                desc: "Lá bạc hà mát lạnh, đồng xu capy ở giữa. Lưng Huyền Bí đổi đồng xu thành dấu hỏi tím.");
            Add(cat, ShopIds.BackToOng, "Bộ lưng Tổ Ong", ShopCategory.CardBack, ShopRarity.Epic, 900, "Back_ToOng_Thuong",
                alt: "Back_ToOng_HuyenBi", sub: backSub,
                desc: "Mật ong chảy tràn mép thẻ, đồng xu capy nằm giữa tổ. Lưng Huyền Bí là dấu hỏi nâu mật.");

            // Mặt thẻ (Cửa hàng: chỉ có ở ưu đãi Nổi bật). Capy Nguyên Bản = bộ gốc, đứng ĐẦU loại; ảnh ô lưới tạm
            // dùng lá OPP_03 (sau này thay bằng ảnh xoè CardSet_NguyenBan).
            Add(cat, ShopIds.FaceNguyenBan, "Capy Nguyên Bản", ShopCategory.CardFace, ShopRarity.Common, 0, null, owned: true,
                pic: RoundedCard("OPP_03"), sub: "Mặt thẻ",
                desc: "Bộ thẻ gốc của Coinpybara, chuyển từ bản board game giấy.");
            Add(cat, ShopIds.FaceCapyQuyt, "Capy Quýt", ShopCategory.CardFace, ShopRarity.Legendary, 3000, "CardSet_CapyQuyt",
                sub: "Mặt thẻ",
                desc: "Cả bộ vẽ lại kiểu bài tây, capy nào cũng đội quả quýt trên đầu.");

            cat.offerIds = new[] { ShopIds.CapyCaSau, ShopIds.DiceKeoDau, ShopIds.FaceCapyQuyt };   // bỏ Bạc Hà (quà màn 5) — 03/12/2026
            cat.bannerLines = new[]
            {
                "Ong béo béo cực dễ thương",
                "Áo len sọc ong vàng nâu, đôi cánh xanh nhỏ xíu",
                "Vỗ cánh bay vo ve khi đi trên bàn",
            };

            // Rung Cây: luật, tỉ lệ, ngày bắt đầu (12/11/2026) để giá trị mặc định của ShopCatalog (số mẫu thiết kế).

            // Nạp Ngọc (Shop_NapNgoc)
            cat.topUpPacks = new[]
            {
                Pack(100, "10.000đ", "LẦN ĐẦU ×2", TopUpTag.Pink, true, "Pack_Ngoc_1"),
                Pack(300, "27.000đ", null, TopUpTag.None, false, "Pack_Ngoc_2"),
                Pack(600, "49.000đ", null, TopUpTag.None, false, "Pack_Ngoc_3"),
                Pack(1200, "89.000đ", "PHỔ BIẾN", TopUpTag.Gold, false, "Pack_Ngoc_4"),
                Pack(3000, "199.000đ", null, TopUpTag.None, false, "Pack_Ngoc_5"),
                Pack(6500, "399.000đ", "LỢI NHẤT", TopUpTag.Green, false, "Pack_Ngoc_6"),
            };

            AssetDatabase.CreateAsset(cat, CatalogPath);
            AssetDatabase.SaveAssets();
            Debug.Log($"[{Who}] Tạo {CatalogPath} bằng số mẫu của bản thiết kế — sửa giá / chữ trong Inspector.");
            return cat;
        }

        private static TopUpPack Pack(int ngoc, string price, string tag, TopUpTag style, bool firstDouble, string image)
            => new TopUpPack
            {
                ngoc = ngoc, priceLabel = price, tag = tag ?? string.Empty, tagStyle = style,
                firstTimeDouble = firstDouble, image = Art(image),
            };

        private static void Add(ShopCatalog cat, string id, string name, ShopCategory c, ShopRarity r, int price, string image,
                                bool owned = false, string lockLabel = null, bool isNew = false, string discount = null,
                                string alt = null, string sub = null, string desc = null, Sprite pic = null, Sprite picAlt = null)
        {
            cat.items.Add(new ShopItem
            {
                id = id, displayName = name, category = c, rarity = r, price = price,
                image = pic != null ? pic : Art(image, c == ShopCategory.CardBack ? BackArtSize : 512),
                imageAlt = picAlt != null ? picAlt : alt != null ? Art(alt, c == ShopCategory.CardBack ? BackArtSize : 512) : null,
                subtitle = sub ?? string.Empty, description = desc ?? string.Empty,
                lockLabel = lockLabel ?? string.Empty, isNew = isNew, discountLabel = discount ?? string.Empty,
                ownedByDefault = owned,
                unlockSource = SourceOf(owned, lockLabel),
            });
        }

        /// <summary>Ảnh thẻ bo góc của bộ gốc (Resources/CardsRounded — Công cụ lẻ ▸ Bo góc ảnh thẻ).</summary>
        internal static Sprite RoundedCard(string file)
        {
            string path = $"{CardRounding.RoundedDir}/{file}.png";
            var s = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (s == null) Debug.LogError($"[{Who}] Không thấy {path} — chạy Coinpybara ▸ Công cụ lẻ ▸ Bo góc ảnh thẻ.");
            return s;
        }

        /// <summary>Nguồn nhận suy từ cách khai báo: có sẵn / nhãn khoá (Hướng dẫn, Hạng…, Giới hạn) / còn lại mua bằng Quýt.</summary>
        private static UnlockSource SourceOf(bool owned, string lockLabel)
        {
            if (owned) return UnlockSource.Default;
            if (string.IsNullOrEmpty(lockLabel)) return UnlockSource.Shop;
            if (lockLabel == "Hướng dẫn") return UnlockSource.Tutorial;
            if (lockLabel == "Giới hạn") return UnlockSource.Gacha;
            return UnlockSource.Ranked;   // "Hạng Vàng", "Hạng Kim Cương"…
        }

        // ============================================================
        //  SCENE
        // ============================================================

        private static void BuildScene(Scene scene, ShopCatalog catalog)
        {
            var camGo = new GameObject("Shop Camera", typeof(Camera), typeof(AudioListener));
            var cam = camGo.GetComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Hex("#8ED5FF");
            cam.cullingMask = 0;   // chỉ có Canvas Overlay
            SceneManager.MoveGameObjectToScene(camGo, scene);

            var es = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            SceneManager.MoveGameObjectToScene(es, scene);

            var root = UIKit.MakeCanvasRoot("[Canvas_Shop]", 10);
            root.GetComponent<CanvasScaler>().screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            SceneManager.MoveGameObjectToScene(root.gameObject, scene);

            var ctrl = root.gameObject.AddComponent<ShopController>();
            var so = new SerializedObject(ctrl);
            so.FindProperty("catalog").objectReferenceValue = catalog;
            so.FindProperty("menuScene").stringValue = SceneOrder.MenuSceneName;
            so.FindProperty("startTab").enumValueIndex = (int)ShopTab.Limited;   // HANDOFF mục 4: mở Shop vào tab Giới hạn

            BuildBackground(root, so);
            var frame = CenteredFrame(root, "Khung");
            // Khung nội dung vào vùng an toàn (tránh tai thỏ); nền phía trước và popup phía sau vẫn phủ kín màn hình.
            UIKit.WrapInSafeArea(root, frame.GetSiblingIndex(), 1);

            BuildHeader(frame, so);
            BuildTabs(frame, so);

            so.FindProperty("limitedPage").objectReferenceValue = BuildLimited(frame);
            so.FindProperty("featuredPage").objectReferenceValue = BuildFeatured(frame);
            so.FindProperty("charactersPage").objectReferenceValue = BuildCatalogPage(frame, "Trang_NhanVat", ShopCategory.Character);
            so.FindProperty("dicePage").objectReferenceValue = BuildCatalogPage(frame, "Trang_XucXac", ShopCategory.Dice);
            so.FindProperty("cardBacksPage").objectReferenceValue = BuildCardBackPage(frame);
            so.FindProperty("topUpPage").objectReferenceValue = BuildTopUp(frame);

            so.FindProperty("confirmPopup").objectReferenceValue = BuildConfirm(root);
            so.FindProperty("receivedPopup").objectReferenceValue = BuildReceived(root);
            so.FindProperty("gachaInfoPopup").objectReferenceValue = BuildGachaInfo(root, catalog);
            so.FindProperty("noGemsPopup").objectReferenceValue = BuildNoGems(root);
            so.FindProperty("gachaResultPopup").objectReferenceValue = BuildGachaResults(root);
            BuildToast(root, so);
            so.FindProperty("busyBlocker").objectReferenceValue = BuildBlocker(root);

            // Lưu scene ở trạng thái lúc mở (tab Giới hạn, không popup) — xem trong Editor khi chưa Play không bị
            // 6 trang + 5 popup chồng lên nhau. Lúc chạy ShopController vẫn tự bật / tắt như cũ.
            foreach (var page in new[] { "featuredPage", "charactersPage", "dicePage", "cardBacksPage", "topUpPage" })
                if (so.FindProperty(page).objectReferenceValue is Component c) c.gameObject.SetActive(false);
            foreach (var popup in new[] { "confirmPopup", "receivedPopup", "gachaInfoPopup", "noGemsPopup", "gachaResultPopup" })
                if (so.FindProperty(popup).objectReferenceValue is Component c)
                {
                    var rootField = c.GetType().GetField("root");
                    var go = rootField?.GetValue(c) as GameObject ?? c.gameObject;
                    go.SetActive(false);
                }
            if (so.FindProperty("toast").objectReferenceValue is GameObject toastGo) toastGo.SetActive(false);
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void BuildBackground(RectTransform root, SerializedObject so)
        {
            // Figma: nền #8ed5ff → BG_SanhMo (đã mờ) phủ kín → "Phủ sáng" gradient #8ed5ff → #6ec6ff → #bde8ff, 55%.
            var fill = GS.Dim(root, "NenMau", Hex("#8ED5FF"));
            fill.raycastTarget = false;

            var bg = GS.Dim(root, "NenSanhMo", White);
            bg.raycastTarget = false;
            bg.sprite = Art("BG_SanhMo", 2048, false);
            var fit = bg.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fit.aspectRatio = 2560f / 1440f;

            var veil = GS.Dim(root, "PhuSang", White);
            veil.raycastTarget = false;
            veil.sprite = BakeVGradient("Veil", Alpha(V("#8ED5FF", "#6EC6FF", "#BDE8FF"), 0.55f)).sprite;
            so.FindProperty("shopVeil").objectReferenceValue = veil.gameObject;

            // Nạp Ngọc (Shop_NapNgoc ▸ "Phủ"): #b9a2ff → #9fd6ff → #c9ecff, 70%.
            var topUp = GS.Dim(root, "PhuNapNgoc", White);
            topUp.raycastTarget = false;
            topUp.sprite = BakeVGradient("VeilTopUp", Alpha(V("#B9A2FF", "#9FD6FF", "#C9ECFF"), 0.7f)).sprite;
            topUp.gameObject.SetActive(false);
            so.FindProperty("topUpVeil").objectReferenceValue = topUp.gameObject;
        }

        /// <summary>Khung 1920×1080 giữa cha — mọi toạ độ Figma tính trong khung này.</summary>
        internal static RectTransform CenteredFrame(RectTransform parent, string name)
        {
            var g = new GameObject(name, typeof(RectTransform));
            Undo.RegisterCreatedObjectUndo(g, "Tạo " + name);
            var rt = (RectTransform)g.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(1920f, 1080f);
            return rt;
        }

        // ============================================================
        //  HEADER (Shop/Header: 40, 28, 1840×92)
        // ============================================================

        private static void BuildHeader(RectTransform frame, SerializedObject so)
        {
            var back = GS.Box(frame, "NutQuayLai", 40, 32, 84, 84);
            var backBg = Place(back, SK.BackButton(), "Bg", raycast: true);
            var backBtn = Undo.AddComponent<Button>(back.gameObject);
            backBtn.targetGraphic = backBg;
            so.FindProperty("backButton").objectReferenceValue = backBtn;

            so.FindProperty("titleText").objectReferenceValue =
                GS.FText(frame, "TieuDe", 148, 28, 700, 92, 62, true, White, TextAlignmentOptions.MidlineLeft, GS.NavyOutline, "CỬA HÀNG");

            // Hai ô số dư dồn sang phải, cách nhau 24; mỗi ô co theo số.
            var right = Hug(frame, "SoDu", 1880, 40, 68, new Vector2(1f, 1f), null, 0, 0, 0, 0, 24);
            var pill = SK.CurrencyPill();

            var quyt = Hug(right, "Quyt", 0, 0, 68, Vector2.up, pill, 10, 32, 0, 0, 10, fit: false);
            so.FindProperty("quytPill").objectReferenceValue = quyt.gameObject;
            HIcon(quyt, "Icon", Icon("Icon_Quyt"), 56);
            so.FindProperty("quytText").objectReferenceValue = HText(quyt, "So", "0", 38, true, White, null);

            var ngoc = Hug(right, "Ngoc", 0, 0, 68, Vector2.up, pill, 10, 10, 0, 0, 10, fit: false);
            HIcon(ngoc, "Icon", Icon("Icon_Ngoc"), 56);
            so.FindProperty("ngocText").objectReferenceValue = HText(ngoc, "So", "0", 38, true, White, null);
            // Dấu + trắng trơn, bỏ nền tròn xanh (user chốt 06/12/2026, ảnh 574); vùng bấm giữ nguyên 42×42.
            const float plusSize = 42f;
            var plusBox = HBox(ngoc, "NutNap", plusSize, plusSize);
            var plus = Place(plusBox, SK.PlusGlyph(plusSize), "Bg", raycast: true);
            var plusBtn = Undo.AddComponent<Button>(plusBox.gameObject);
            plusBtn.targetGraphic = plus;
            UIKit.PadHitArea(plusBtn);   // vùng bấm nới 48×48, hình giữ 42 (G7, user duyệt 06/12/2026)
            so.FindProperty("topUpButton").objectReferenceValue = plusBtn;
        }

        // ============================================================
        //  THANH TAB (40, 150, 260×898 — tab cao 112, cách 19)
        // ============================================================

        private static void BuildTabs(RectTransform frame, SerializedObject so)
        {
            var tabs = new (ShopTab tab, string label, Sprite icon)[]
            {
                (ShopTab.Limited, "Giới hạn", Icon("Icon_Sparkle")),
                (ShopTab.Featured, "Nổi bật", Icon("Icon_Star")),
                (ShopTab.Characters, "Nhân vật", Art("Char_CapyCa")),
                (ShopTab.Outfits, "Trang phục", Icon("Icon_Shirt")),
                (ShopTab.Dice, "Xúc xắc", Art("Dice_CapyCam")),
                (ShopTab.CardBacks, "Lưng thẻ", Art("Back_BacHa_Thuong")),
                (ShopTab.CardFaces, "Mặt thẻ", Art("CardSet_CapyQuyt")),
            };
            var def = SK.Tab(false);
            var act = SK.Tab(true);
            var arr = so.FindProperty("tabs");
            arr.arraySize = tabs.Length;
            var bar = GS.Box(frame, "ThanhTab", 0, 0, 1920, 1080);   // màn Nạp Ngọc ẩn cả thanh
            so.FindProperty("tabBar").objectReferenceValue = bar.gameObject;

            for (int i = 0; i < tabs.Length; i++)
            {
                var rt = GS.Box(bar, $"Tab_{tabs[i].tab}", 40, 150 + i * 131, 260, 112);
                var bg = Place(rt, def, "Bg", raycast: true);
                var btn = Undo.AddComponent<Button>(rt.gameObject);
                btn.targetGraphic = bg;
                GS.IconImage(rt, "Icon", 16, 22, 68, 68, tabs[i].icon);
                var label = GS.FText(rt, "Nhan", 98, 0, 150, 112, 28, true, Navy, TextAlignmentOptions.MidlineLeft, null, tabs[i].label);

                var view = Undo.AddComponent<ShopTabView>(rt.gameObject);
                view.tab = tabs[i].tab;
                view.button = btn;
                view.background = bg;
                view.label = label;
                view.defaultSprite = def.sprite;
                view.activeSprite = act.sprite;
                view.defaultMaterial = GS.Font.material;
                view.activeMaterial = GS.NavyOutline;
                arr.GetArrayElementAtIndex(i).objectReferenceValue = view;
            }
        }

        // ============================================================
        //  TRANG NHÂN VẬT / XÚC XẮC (lưới 3×2 thẻ 304×402 + xem trước)
        // ============================================================

        private static ShopCatalogPage BuildCatalogPage(RectTransform frame, string name, ShopCategory category)
        {
            var page = GS.Box(frame, name, 0, 0, 1920, 1080);
            var view = Undo.AddComponent<ShopCatalogPage>(page.gameObject);
            view.category = category;

            // Đầu lưới (330, 150): "Bộ sưu tập" · thanh 220×24 · "2/6"
            var head = Hug(page, "DauLuoi", 330, 150, 35, Vector2.up, null, 0, 0, 0, 0, 18);
            HText(head, "Chu", "Bộ sưu tập", 32, true, White, GS.NavyOutline);
            var track = HBox(head, "TienDo", 220, 24);
            Place(track, SK.ProgressTrack(), "Bg");
            var fillRt = GS.Box(track, "Day", 0, 0, 220, 24);
            fillRt.anchorMin = Vector2.zero;
            fillRt.anchorMax = new Vector2(1f / 3f, 1f);
            fillRt.offsetMin = fillRt.offsetMax = Vector2.zero;
            var fill = Undo.AddComponent<Image>(fillRt.gameObject);
            Apply(fill, SK.ProgressFill());
            fill.raycastTarget = false;
            view.progressFill = fillRt;
            view.progressText = HText(head, "So", "0/6", 28, true, Navy, null);

            view.slots = new ShopItemSlot[6];
            for (int i = 0; i < 6; i++)
                view.slots[i] = BuildGridCard(page, $"The_{i + 1}", 330 + (i % 3) * 328, 218 + (i / 3) * 428);

            view.preview = BuildPreview(page, category == ShopCategory.Dice ? PreviewKind.Dice : PreviewKind.Character);
            return view;
        }

        /// <summary>Thẻ vật phẩm 304×402 (component Shop/Thẻ vật phẩm). Toạ độ con tính cả viền 2px.</summary>
        private static ShopItemSlot BuildGridCard(RectTransform parent, string name, float x, float y)
        {
            var rt = GS.Box(parent, name, x, y, 304, 402);
            var baseImg = Place(rt, SK.CardBase(30, 8, 14), "Nen", raycast: true);
            var slot = Undo.AddComponent<ShopItemSlot>(rt.gameObject);
            slot.button = Undo.AddComponent<Button>(rt.gameObject);
            slot.button.targetGraphic = baseImg;

            PictureArea(slot, rt, 2, 2, 300, 282, 28);
            slot.picture = GS.IconImage(rt, "Anh", 29, 30, 250, 250, null);
            slot.lockOverlay = GS.IconImage(rt, "OKhoa", 112, 102, 84, 84, Icon("Icon_OKhoa")).gameObject;

            // Nhãn độ hiếm: đệm trên = dưới + chữ Capline (06/12/2026, ảnh 547: Midline căn theo cả dấu Ế/Ử/Ờ nên chữ hoa tụt xuống).
            var chip = Hug(rt, "DoHiem", 16, 16, 26, Vector2.up, SK.RarityChip(), 14, 14, 3, 3, 0);
            slot.rarityText = HText(chip, "Chu", "HIẾM", 18, true, Navy, null);
            slot.rarityText.alignment = TextAlignmentOptions.Capline;

            slot.nameText = GS.FText(rt, "Ten", 20, 296, 270, 32, 28, true, Navy, TextAlignmentOptions.TopLeft, null);
            slot.nameText.enableWordWrapping = false;
            Footer(slot, rt, 20, 335, Vector2.up);

            Place(rt, SK.CardOverlay(30), "Vien");
            slot.selection = Place(GS.Box(rt, "VienChon", 0, 0, 304, 402), SK.Selection(30), "Bg").transform.parent.gameObject;
            Tags(slot, rt, 288, 14);
            return slot;
        }

        /// <summary>Nền ảnh theo độ hiếm (4 ảnh) + quầng sáng, trong khung (x, y, w, h) của ô.</summary>
        private static void PictureArea(ShopItemSlot slot, RectTransform rt, float x, float y, float w, float h, float innerR)
        {
            var box = GS.Box(rt, "NenAnh", x, y, w, h);
            slot.pictureAreaByRarity = new Sprite[4];
            Baked first = null;
            for (int r = 0; r < 4; r++)
            {
                var b = SK.PictureArea(r, h, innerR);
                slot.pictureAreaByRarity[r] = b.sprite;
                if (r == 1) first = b;
            }
            slot.pictureArea = Place(box, first, "Bg");
            var glow = Undo.AddComponent<Image>(GS.Box(rt, "Quang", x, y, w, h).gameObject);
            glow.sprite = SK.Glow().sprite;
            glow.raycastTarget = false;
        }

        /// <summary>
        /// Chân thẻ 5 trạng thái, đặt tại (x, y) theo <paramref name="pivot"/> (trái-trên cho thẻ lưới, phải-trên
        /// cho ô bộ lưng / ưu đãi — các viên canh giữa theo chiều cao viên giá 52).
        /// </summary>
        private static void Footer(ShopItemSlot slot, RectTransform rt, float x, float y, Vector2 pivot, bool centerOnPrice = false)
        {
            float Off(float h) => centerOnPrice ? (52f - h) * 0.5f : 0f;

            var eq = Hug(rt, "DangDung", x, y + Off(38), 38, pivot, SK.StatusPill(true), 16, 18, 7, 7, 6);
            HIcon(eq, "Tich", SK.Check().sprite, 20);
            HText(eq, "Chu", "ĐÃ TRANG BỊ", 22, true, Navy, null).alignment = TextAlignmentOptions.Capline;
            slot.equippedPill = eq.gameObject;

            var own = Hug(rt, "DaCo", x, y + Off(38), 38, pivot, SK.StatusPill(false), 18, 18, 7, 7, 0);
            HText(own, "Chu", "ĐÃ CÓ", 22, true, Navy, null).alignment = TextAlignmentOptions.Capline;   // như nhãn độ hiếm (ảnh 547)
            slot.ownedPill = own.gameObject;

            var buy = Hug(rt, "Gia", x, y, 52, pivot, SK.PricePill(false), 8, 18, 2, 2, 4);
            HIcon(buy, "Quyt", Icon("Icon_Quyt"), 38);
            slot.buyPriceText = HText(buy, "So", "1.000", 28, true, White, GS.NavyOutline);
            slot.buyPill = buy.gameObject;

            var shortP = Hug(rt, "GiaThieu", x, y, 52, pivot, SK.PricePill(true), 8, 18, 2, 2, 4);
            HIcon(shortP, "Quyt", Icon("Icon_Quyt"), 38);
            slot.shortPriceText = HText(shortP, "So", "1.000", 28, true, White, GS.NavyOutline);
            slot.shortPill = shortP.gameObject;

            var lockP = Hug(rt, "Khoa", x, y + Off(36), 36, pivot, SK.NavyPill(36), 12, 14, 6, 4, 6);
            HIcon(lockP, "OKhoa", Icon("Icon_OKhoa"), 26);
            slot.lockText = HText(lockP, "Chu", "Điều kiện", 20, false, White, null);
            slot.lockPill = lockP.gameObject;
        }

        /// <summary>Nhãn MỚI và −20% canh phải tại (right, top).</summary>
        private static void Tags(ShopItemSlot slot, RectTransform rt, float right, float top)
        {
            var nw = Hug(rt, "NhanMoi", right, top, 30, new Vector2(1f, 1f), SK.NewTag(), 18, 18, 6, 4, 0);
            HText(nw, "Chu", "MỚI", 18, true, Navy, null);
            slot.newTag = nw.gameObject;

            var dc = Hug(rt, "NhanGiam", right, top, 30, new Vector2(1f, 1f), SK.ColorTag("Discount", SK.RarityTag[3], 30), 18, 18, 6, 4, 0);
            slot.discountText = HText(dc, "Chu", "−20%", 18, true, Navy, null);
            slot.discountTag = dc.gameObject;
        }

        // ============================================================
        //  XEM TRƯỚC (1320, 150, 560×898)
        // ============================================================

        private enum PreviewKind { Character, Dice, CardBack }

        private static ShopPreview BuildPreview(RectTransform parent, PreviewKind kind)
        {
            bool backs = kind == PreviewKind.CardBack;
            var rt = GS.Box(parent, "XemTruoc", 1320, 150, 560, 898);
            Place(rt, SK.Panel(backs ? 36 : 40), "Nen");
            var view = Undo.AddComponent<ShopPreview>(rt.gameObject);

            // Loại: nhãn độ hiếm (màu theo độ hiếm) + tên loại
            var row = Hug(rt, "Loai", 30, 28, 32, Vector2.up, null, 0, 0, 0, 0, 12);
            view.rarityTagByRarity = new Sprite[4];
            for (int r = 0; r < 4; r++) view.rarityTagByRarity[r] = SK.ColorTag("RarityTag" + SK.RarityName[r], SK.RarityTag[r], 32).sprite;
            var tag = Hug(row, "DoHiem", 0, 0, 32, Vector2.up, SK.ColorTag("RarityTagRare", SK.RarityTag[1], 32), 18, 18, 5, 5, 0, fit: false);
            view.rarityTag = tag.Find("Bg").GetComponent<Image>();
            view.rarityText = HText(tag, "Chu", "HIẾM", 20, true, Navy, null);
            view.rarityText.alignment = TextAlignmentOptions.Capline;
            view.categoryText = HText(row, "TenLoai", "Nhân vật", 22, false, Sub, null);

            // Sân khấu
            float stageH = backs ? 400f : 330f;
            var stage = GS.Box(rt, "SanKhau", 30, 82, 500, stageH);
            view.stageByRarity = new Sprite[4];
            for (int r = 0; r < 4; r++) view.stageByRarity[r] = SK.Stage(r, stageH).sprite;
            view.stage = Place(stage, SK.Stage(1, stageH), "Bg");

            if (backs)
            {
                view.picture = BackCard(stage, "LungThuong", 132.9f, 188.3f, 180, 270, 14, 3, 5, -5f);
                view.pictureAlt = BackCard(stage, "LungHuyenBi", 366.4f, 172.6f, 180, 270, 14, 3, 5, 5f);
            }
            else
            {
                Ellipse(stage, "Be", 90, 262, 320, 56, 0.6f);
                view.picture = GS.IconImage(stage, "Anh", 105, 18, 290, 290, null);
            }

            if (kind == PreviewKind.Dice)
            {
                var tryRt = GS.Box(stage, "TungThu", 372, 272, 114, 44);
                var tryBg = Place(tryRt, SK.NavyPill(44, 0.85f), "Bg", raycast: true);
                view.tryButton = Undo.AddComponent<Button>(tryRt.gameObject);
                view.tryButton.targetGraphic = tryBg;
                GS.FText(tryRt, "Chu", 0, 0, 114, 44, 20, false, White, TextAlignmentOptions.Center, null, "Tung thử");
            }

            float nameY = backs ? 500 : 430, descY = backs ? 566 : 500;
            view.nameText = GS.FText(rt, "Ten", 30, nameY, 500, 60, backs ? 46 : 50, true, Navy, TextAlignmentOptions.TopLeft, null);
            view.nameText.enableWordWrapping = false;
            view.descriptionText = GS.FText(rt, "MoTa", 30, descY, 500, 120, 23, false, Sub, TextAlignmentOptions.TopLeft, null);

            if (kind == PreviewKind.Character)
            {
                GS.FText(rt, "TrangPhuc", 30, 625, 300, 30, 24, true, Navy, TextAlignmentOptions.TopLeft, null, "Trang phục");
                var opt = Hug(rt, "LuaChon", 30, 665, 31, Vector2.up, SK.WhiteTag(31), 18, 18, 6, 4, 0);
                HText(opt, "Chu", "Mở khi sở hữu nhân vật", 19, true, Navy, null);
            }

            // Nút đáy (30, 764, 500×104): 4 nền theo trạng thái, nội dung canh giữa
            view.buySprite = SK.Button("Btn_Orange_104", SK.Orange, 104, 31, 7, 13, 14, 0.22f).sprite;
            view.equipSprite = SK.Button("Btn_Green_104", SK.Green, 104, 31, 7, 13, 14, 0.22f).sprite;
            view.disabledSprite = SK.Button("Btn_Gray_104", SK.Gray, 104, 31, 7, 13, 14, 0.22f).sprite;
            view.lockedSprite = SK.Button("Btn_Navy_104", SK.Navy, 104, 31, 7, 13, 14, 0.22f).sprite;
            var btn = BigButton(rt, "NutMua", 30, 764, 500, 104, SK.Button("Btn_Orange_104", SK.Orange, 104, 31, 7, 13, 14, 0.22f), 14, out var content);
            view.actionButton = btn;
            view.actionBackground = (Image)btn.targetGraphic;
            view.lockIcon = HIcon(content, "OKhoa", Icon("Icon_OKhoa"), 44).gameObject;
            view.actionLabel = HText(content, "Chu", "MUA", 40, true, White, GS.NavyOutline);
            var price = HGroup(content, "Gia", 6);
            HIcon(price, "Quyt", Icon("Icon_Quyt"), 54);
            view.priceText = HText(price, "So", "1.000", 40, true, White, GS.NavyOutline);
            view.priceGroup = price.gameObject;
            return view;
        }

        // ============================================================
        //  TRANG LƯNG THẺ (2 ô 468×520 + xem trước)
        // ============================================================

        private static ShopCatalogPage BuildCardBackPage(RectTransform frame)
        {
            var page = GS.Box(frame, "Trang_LungThe", 0, 0, 1920, 1080);
            var view = Undo.AddComponent<ShopCatalogPage>(page.gameObject);
            view.category = ShopCategory.CardBack;

            var head = Hug(page, "DauLuoi", 330, 150, 35, Vector2.up, null, 0, 0, 0, 0, 18);
            HText(head, "Chu", "Bộ lưng thẻ", 32, true, White, GS.NavyOutline);
            HText(head, "Phu", "Mỗi bộ có đủ lưng thường và lưng Huyền Bí", 22, false, Navy, null);

            view.slots = new[] { BuildBackSet(page, "Bo_1", 330, 218), BuildBackSet(page, "Bo_2", 822, 218) };
            view.preview = BuildPreview(page, PreviewKind.CardBack);
            return view;
        }

        /// <summary>Ô bộ lưng 468×520: cặp lưng Thường (nghiêng 5°) + Huyền Bí (−5°), tên, "Lưng thẻ · 2 mặt", giá.</summary>
        private static ShopItemSlot BuildBackSet(RectTransform parent, string name, float x, float y)
        {
            var rt = GS.Box(parent, name, x, y, 468, 520);
            var baseImg = Place(rt, SK.CardBase(30, 10, 16), "Nen", raycast: true);
            var slot = Undo.AddComponent<ShopItemSlot>(rt.gameObject);
            slot.button = Undo.AddComponent<Button>(rt.gameObject);
            slot.button.targetGraphic = baseImg;

            PictureArea(slot, rt, 2, 2, 464, 388, 28);
            var tag = Hug(rt, "DoHiem", 16, 16, 30, Vector2.up, SK.WhiteTag(30), 18, 18, 5, 5, 0);
            slot.rarityText = HText(tag, "Chu", "HIẾM", 18, true, Navy, null);
            slot.rarityText.alignment = TextAlignmentOptions.Capline;

            slot.picture = BackCard(rt, "LungThuong", 134.4f, 180.6f, 150, 225, 12, 3, 5, -5f);
            slot.pictureAlt = BackCard(rt, "LungHuyenBi", 334.0f, 167.5f, 150, 225, 12, 3, 5, 5f);
            HText(Hug(rt, "NhanThuong", 92.5f, 291, 30, Vector2.up, SK.WhiteTag(30), 18, 18, 6, 4, 0), "Chu", "Thường", 18, true, Navy, null);
            HText(Hug(rt, "NhanHuyenBi", 269, 291, 30, Vector2.up, SK.ColorTag("RarityTagEpic", SK.RarityTag[2], 30), 18, 18, 6, 4, 0),
                  "Chu", "Huyền Bí", 18, true, White, GS.NavyOutline);

            slot.nameText = GS.FText(rt, "Ten", 22, 404, 300, 34, 30, true, Navy, TextAlignmentOptions.TopLeft, null);
            slot.nameText.enableWordWrapping = false;
            slot.subtitleText = GS.FText(rt, "Phu", 22, 444, 300, 24, 20, false, Sub, TextAlignmentOptions.TopLeft, null);
            Footer(slot, rt, 446, 420, new Vector2(1f, 1f), centerOnPrice: true);

            Place(rt, SK.CardOverlay(30), "Vien");
            slot.selection = Place(GS.Box(rt, "VienChon", 0, 0, 468, 520), SK.Selection(30), "Bg").transform.parent.gameObject;
            return slot;
        }

        /// <summary>
        /// Một lá lưng thẻ: khung navy bo góc + bóng cứng, ảnh lưng trong mặt nạ bo góc, viền navy đè trên.
        /// (cx, cy) là tâm lá trong cha; <paramref name="rotZ"/> theo Unity (dương = ngược kim đồng hồ;
        /// Figma rotate-5 = −5 ở đây). Trả về Image ảnh lưng.
        /// </summary>
        private static Image BackCard(RectTransform parent, string name, float cx, float cy, float w, float h,
                                      float r, float border, float dy, float rotZ)
        {
            // Ảnh lưng thay bằng bản 3:5 (720×1200, 24/11) cho khớp lá bài trên bàn: giữ chiều cao + tâm Figma,
            // bề ngang theo 3:5 (user chốt đổi khung thay vì để ảnh bị bóp).
            w = h * BackAspect;
            var rt = GS.Box(parent, name, 0, 0, w, h);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(cx, -cy);
            rt.localEulerAngles = new Vector3(0f, 0f, rotZ);
            Place(rt, SK.BackBase(r, dy), "Nen");

            var maskRt = GS.Box(rt, "MatNa", 0, 0, w, h);
            var maskImg = Undo.AddComponent<Image>(maskRt.gameObject);
            Apply(maskImg, SK.BackMask(r));
            maskImg.raycastTarget = false;
            Undo.AddComponent<Mask>(maskRt.gameObject).showMaskGraphic = false;

            var art = Undo.AddComponent<Image>(GS.Box(maskRt, "Anh", 0, 0, w, h).gameObject);
            art.raycastTarget = false;
            Place(rt, SK.BackBorder(r, border), "Vien");
            return art;
        }

        // ============================================================
        //  NỔI BẬT
        // ============================================================

        private static ShopFeaturedPage BuildFeatured(RectTransform frame)
        {
            var page = GS.Box(frame, "Trang_NoiBat", 0, 0, 1920, 1080);
            var view = Undo.AddComponent<ShopFeaturedPage>(page.gameObject);

            // ---- Banner Bumblebara (330, 150, 1022×500) ----
            var banner = GS.Box(page, "Banner", 330, 150, 1022, 500);
            Place(banner, SK.BannerPanel(), "Nen");
            var clip = GS.Box(banner, "Cat", 2, 2, 1018, 496);   // Figma overflow-clip: vòng sáng tràn mép
            Undo.AddComponent<RectMask2D>(clip.gameObject);
            var circle = Undo.AddComponent<Image>(GS.Box(clip, "VongSang", 558, -62, 520, 520).gameObject);
            circle.sprite = SK.WhiteCircle().sprite;
            circle.color = new Color(1f, 1f, 1f, 0.3f);
            circle.raycastTarget = false;

            var evTag = Hug(clip, "NhanSuKien", 38, 32, 34, Vector2.up, SK.ColorTag("RarityTagEpic", SK.RarityTag[2], 34), 18, 18, 6, 4, 0);
            view.bannerTag = HText(evTag, "Chu", "SỰ KIỆN GIỚI HẠN", 22, true, White, GS.NavyOutline);
            view.bannerTitle = GS.FText(clip, "Ten", 38, 84, 640, 95, 84, true, White, TextAlignmentOptions.TopLeft, GS.NavyOutline);
            view.bannerTitle.enableWordWrapping = false;

            var lines = GS.Box(clip, "MoTa", 38, 198, 506, 200);
            var vl = Undo.AddComponent<VerticalLayoutGroup>(lines.gameObject);
            vl.spacing = 0;   // khoảng dòng gốc của Baloo 2 (1,6 em) đã đủ thoáng giữa các hàng
            vl.childAlignment = TextAnchor.UpperLeft;
            vl.childControlWidth = vl.childControlHeight = true;
            vl.childForceExpandWidth = vl.childForceExpandHeight = false;
            view.bannerLines = new TextMeshProUGUI[3];
            for (int i = 0; i < 3; i++)
            {
                var line = HGroup(lines, $"Dong_{i + 1}", 12);
                Place(HBox(line, "Dau", 34, 34), SK.CheckBadge(), "Bg");   // Place nới lề bóng — gán thẳng sprite thì huy hiệu co lại, lệch lên
                var t = HText(line, "Chu", "", 27, false, Navy, null);
                t.enableWordWrapping = true;
                t.alignment = TextAlignmentOptions.MidlineLeft;
                // Figma: dòng xuống cách ~31px; Baloo 2 gốc 1,6 em = 43px ở cỡ 27 → bớt 45/100 em.
                t.lineSpacing = -45;
                var le = Undo.AddComponent<LayoutElement>(t.gameObject);
                le.preferredWidth = 460;
                view.bannerLines[i] = t;
            }

            view.shakeButton = BigButton(clip, "NutRungCay", 38, 368, 320, 96, SK.Button("Btn_Purple_96", SK.Purple, 96, 29, 7, 13, 14, 0.22f), 0, out var shakeContent);
            HText(shakeContent, "Chu", "RUNG CÂY", 36, true, White, GS.NavyOutline);
            view.bannerPicture = GS.IconImage(clip, "Anh", 588, 68, 400, 400, null);

            // ---- Quà mỗi ngày (1380, 150, 500×500) ----
            var daily = GS.Box(page, "QuaMoiNgay", 1380, 150, 500, 500);
            Place(daily, SK.Panel(36), "Nen");
            GS.FText(daily, "TieuDe", 30, 28, 330, 42, 36, true, Navy, TextAlignmentOptions.TopLeft, null, "Quà mỗi ngày");
            view.dayText = GS.FText(daily, "Ngay", 250, 38, 222, 30, 24, false, Sub, TextAlignmentOptions.TopRight, null, "Ngày 1/7");
            GS.IconImage(daily, "HopQua", 30, 96, 190, 190, Icon("Icon_QuaTang"));
            var reward = Hug(daily, "Thuong", 250, 176, 62, Vector2.up, null, 0, 0, 0, 0, 6);
            HIcon(reward, "Quyt", Icon("Icon_Quyt"), 60);
            view.rewardText = HText(reward, "So", "+20", 56, true, Navy, null);

            var claimBaked = SK.Button("Btn_Green_88", SK.Green, 88, 26, 6, 12, 14, 0.22f);
            view.claimSprite = claimBaked.sprite;
            view.claimedSprite = SK.Button("Btn_Gray_88", SK.Gray, 88, 26, 6, 12, 14, 0.22f).sprite;
            view.claimButton = BigButton(daily, "NutNhan", 30, 300, 440, 88, claimBaked, 0, out var claimContent);
            view.claimBackground = (Image)view.claimButton.targetGraphic;
            view.claimLabel = HText(claimContent, "Chu", "NHẬN", 33, true, White, GS.NavyOutline);

            view.tileClaimed = SK.DayTile(0).sprite;
            view.tileToday = SK.DayTile(1).sprite;
            view.tileFuture = SK.DayTile(2).sprite;
            view.dayTiles = new Image[7];
            for (int i = 0; i < 7; i++)
            {
                var tile = GS.Box(daily, $"Ngay_{i + 1}", 30 + i * 64, 414, 56, 56);
                view.dayTiles[i] = Place(tile, SK.DayTile(2), "Bg");
                if (i < 6) GS.FText(tile, "So", 0, 0, 56, 56, 24, true, Navy, TextAlignmentOptions.Center, null, (i + 1).ToString());
                else GS.IconImage(tile, "Qua", 8, 8, 40, 40, Icon("Icon_QuaTang"));
            }

            // ---- Ưu đãi (đầu ở 330, 676; 4 ô 366×310 từ y = 738) ----
            var head = Hug(page, "DauUuDai", 330, 676, 51, Vector2.up, null, 0, 0, 0, 0, 20);
            HText(head, "Chu", "Ưu đãi", 46, true, White, GS.NavyOutline);
            var timer = Hug(head, "DongHo", 0, 0, 34, Vector2.up, SK.NavyPill(34), 18, 18, 6, 4, 0, fit: false);
            view.offerTimer = HText(timer, "Chu", "Làm mới sau 14 ngày", 22, false, White, null);

            float[] xs = { 330, 725, 1119, 1514 };
            view.offers = new ShopItemSlot[4];
            for (int i = 0; i < 4; i++) view.offers[i] = BuildOffer(page, $"UuDai_{i + 1}", xs[i], 738);
            return view;
        }

        /// <summary>Ô ưu đãi 366×310: ảnh 176 (hoặc cặp lưng nhỏ), độ hiếm, tên, loại, viên giá canh phải (bấm = mua).</summary>
        private static ShopItemSlot BuildOffer(RectTransform parent, string name, float x, float y)
        {
            var rt = GS.Box(parent, name, x, y, 366, 310);
            Place(rt, SK.CardBase(28, 10, 16), "Nen");
            var slot = Undo.AddComponent<ShopItemSlot>(rt.gameObject);

            PictureArea(slot, rt, 2, 2, 362, 194, 26);
            slot.picture = GS.IconImage(rt, "Anh", 95, 12, 176, 176, null);
            // Lưng thẻ: cặp lá nhỏ thay ảnh đơn (Figma "Ưu đãi Bộ lưng Bạc Hà" ▸ Cặp lưng thẻ).
            var pair = GS.Box(rt, "CapLung", 0, 0, 366, 310);
            slot.backPair = pair.gameObject;
            slot.backThuong = BackCard(pair, "LungThuong", 109.4f, 94.2f, 90, 135, 7.5f, 4.5f, 7.5f, -5f);
            slot.backHuyenBi = BackCard(pair, "LungHuyenBi", 256.2f, 86.3f, 90, 135, 7.5f, 4.5f, 7.5f, 5f);

            var tag = Hug(rt, "DoHiem", 14, 14, 29, Vector2.up, SK.WhiteTag(29), 18, 18, 5, 5, 0);
            slot.rarityText = HText(tag, "Chu", "HIẾM", 17, true, Navy, null);
            slot.rarityText.alignment = TextAlignmentOptions.Capline;
            slot.nameText = GS.FText(rt, "Ten", 20, 206, 330, 30, 27, true, Navy, TextAlignmentOptions.TopLeft, null);
            slot.nameText.enableWordWrapping = false;
            slot.subtitleText = GS.FText(rt, "Phu", 20, 240, 200, 22, 19, false, Sub, TextAlignmentOptions.TopLeft, null);
            Footer(slot, rt, 344, 226, new Vector2(1f, 1f), centerOnPrice: true);

            // Viền giá là nút mua (HANDOFF: "viên giá ở ô ưu đãi mở popup Xác nhận mua").
            var priceBg = slot.buyPill.transform.Find("Bg").GetComponent<Image>();
            priceBg.raycastTarget = true;
            slot.button = Undo.AddComponent<Button>(slot.buyPill);
            slot.button.targetGraphic = priceBg;

            Place(rt, SK.CardOverlay(28), "Vien");
            return slot;
        }

        // ============================================================
        //  POPUP XÁC NHẬN MUA (500, 250, 920×600, phủ tối .72)
        // ============================================================

        internal static ShopConfirmPopup BuildConfirm(RectTransform root)
        {
            var host = Stretch(root, "Popup_XacNhan");
            var view = Undo.AddComponent<ShopConfirmPopup>(host.gameObject);
            view.root = host.gameObject;
            GS.Dim(host, "PhuToi", Hex("#0F2440", 0.72f));
            var frame = CenteredFrame(host, "Khung");

            var rt = GS.Box(frame, "Popup", 500, 250, 920, 600);
            Place(rt, SK.Panel(40), "Nen");

            var ribbon = Hug(rt, "RuyBang", 460, -44, 84, new Vector2(0.5f, 1f), SK.Button("Ribbon_84", SK.Orange, 84, 42, 7, 13, 14, 0.2f), 56, 56, 0, 0, 0);
            HText(ribbon, "Chu", "XÁC NHẬN MUA", 44, true, White, GS.NavyOutline);

            var close = GS.Box(rt, "NutDong", 874, -26, 72, 72);
            var closeBg = Place(close, SK.CloseButton(), "Bg", raycast: true);
            view.closeButton = Undo.AddComponent<Button>(close.gameObject);
            view.closeButton.targetGraphic = closeBg;

            var stage = GS.Box(rt, "SanKhau", 56, 76, 300, 340);
            view.stageByRarity = new Sprite[4];
            for (int r = 0; r < 4; r++) view.stageByRarity[r] = SK.Stage(r, 340).sprite;
            view.stage = Place(stage, SK.Stage(1, 340), "Bg");
            Ellipse(stage, "Be", 30, 270, 240, 50, 0.6f);
            view.picture = GS.IconImage(stage, "Anh", 10, 30, 280, 280, null);
            // Lưng thẻ: hai lá cạnh nhau, cân giữa khung (tâm x 150), nằm trên bóng "Be"
            var backs = GS.Box(stage, "Lung", 0, 0, 300, 340);
            view.backCommon = BackCard(backs, "LungThuong", 84, 165, 120, 200, 10, 3, 4, -5f);
            view.backMystery = BackCard(backs, "LungHuyenBi", 216, 165, 120, 200, 10, 3, 4, 5f);
            view.backPair = backs.gameObject;
            var tag = Hug(stage, "DoHiem", 14, 14, 30, Vector2.up, SK.WhiteTag(30), 18, 18, 5, 5, 0);
            view.rarityText = HText(tag, "Chu", "HIẾM", 18, true, Navy, null);
            view.rarityText.alignment = TextAlignmentOptions.Capline;

            view.nameText = GS.FText(rt, "Ten", 396, 76, 500, 62, 54, true, Navy, TextAlignmentOptions.TopLeft, null);
            view.nameText.enableWordWrapping = false;
            view.categoryText = GS.FText(rt, "Loai", 396, 142, 400, 30, 24, false, Sub, TextAlignmentOptions.TopLeft, null);

            // Bảng giá 474×167: viền 3 + đệm 22 / 16; Giá · Đang có · kẻ · Còn lại
            var table = GS.Box(rt, "BangGia", 396, 190, 474, 167);
            Place(table, SK.WhiteBox(24), "Nen");
            view.priceText = PriceRow(table, "Gia", "Giá", 19, 34, 26, 34, Navy);
            view.haveText = PriceRow(table, "DangCo", "Đang có", 59, 34, 26, 34, Sub);
            GS.Flat(table, "Ke", 25, 99, 424, 3, Hex("#1E3A5F", 0.2f));
            view.remainText = PriceRow(table, "ConLai", "Còn lại", 108, 40, 30, 40, Navy);

            view.cancelButton = BigButton(rt, "NutHuy", 85, 456, 300, 96, SK.Button("Btn_White_96", SK.White, 96, 29, 7, 13, 14, 0.22f), 0, out var cancelContent);
            // Capline như hộp NHẬN ĐƯỢC (dấu Ỷ làm Midline tụt chữ ~4 px so với MUA — ảnh 567).
            HText(cancelContent, "Chu", "HUỶ", 35, true, Navy, null).alignment = TextAlignmentOptions.Capline;
            view.buyButton = BigButton(rt, "NutMua", 415, 456, 420, 96, SK.Button("Btn_Orange_96", SK.Orange, 96, 29, 7, 13, 14, 0.22f), 14, out var buyContent);
            HText(buyContent, "Chu", "MUA", 36, true, White, GS.NavyOutline).alignment = TextAlignmentOptions.Capline;
            var price = HGroup(buyContent, "Gia", 6);
            HIcon(price, "Quyt", Icon("Icon_Quyt"), 54);
            view.buyPriceText = HText(price, "So", "1.000", 40, true, White, GS.NavyOutline);
            view.buyPriceText.alignment = TextAlignmentOptions.Capline;
            return view;
        }

        /// <summary>Một hàng bảng giá: chữ trái (x 25), icon Quýt + số canh phải (x 449).</summary>
        private static TextMeshProUGUI PriceRow(RectTransform table, string name, string label, float y, float h, float size, float icon, Color color)
        {
            GS.FText(table, name + "_Chu", 25, y, 220, h, size, true, color, TextAlignmentOptions.MidlineLeft, null, label);
            var val = Hug(table, name + "_So", 449, y, h, new Vector2(1f, 1f), null, 0, 0, 0, 0, 6);
            HIcon(val, "Quyt", Icon("Icon_Quyt"), icon);
            return HText(val, "So", "0", size, true, color, null);
        }

        // ============================================================
        //  NHẬN ĐƯỢC (phủ tối .85, tia sáng xoay, quầng, pháo giấy)
        // ============================================================

        private static ShopReceivedPopup BuildReceived(RectTransform root)
        {
            var host = Stretch(root, "Popup_NhanDuoc");
            var view = Undo.AddComponent<ShopReceivedPopup>(host.gameObject);
            view.root = host.gameObject;
            GS.Dim(host, "PhuToi", Hex("#0F2440", 0.85f));
            var frame = CenteredFrame(host, "Khung");

            var rays = GS.Box(frame, "TiaSang", 0, 0, 1520, 1520);
            rays.pivot = new Vector2(0.5f, 0.5f);
            rays.anchoredPosition = new Vector2(960f, -400f);   // Figma (200, −360, 1520) → tâm (960, 400)
            var raysImg = Undo.AddComponent<Image>(rays.gameObject);
            raysImg.sprite = SK.Rays().sprite;
            raysImg.raycastTarget = false;
            view.rays = rays;

            var halo = Undo.AddComponent<Image>(GS.Box(frame, "Quang", 680, 120, 560, 560).gameObject);
            halo.sprite = SK.Halo().sprite;
            halo.raycastTarget = false;

            GS.FText(frame, "TieuDe", 0, 60, 1920, 110, 100, true, White, TextAlignmentOptions.Top, GS.NavyOutline, "NHẬN ĐƯỢC!");
            Ellipse(frame, "Be", 780, 560, 360, 70, 0.35f);
            view.picture = GS.IconImage(frame, "Anh", 750, 190, 420, 420, null);
            // Lưng thẻ: hai lá cạnh nhau, cân quanh tâm x 960, cùng tâm với ảnh (y 400)
            var backs = GS.Box(frame, "Lung", 0, 0, 1920, 1080);
            view.backCommon = BackCard(backs, "LungThuong", 820, 385, 228, 380, 16, 4, 6, -5f);
            view.backMystery = BackCard(backs, "LungHuyenBi", 1100, 385, 228, 380, 16, 4, 6, 5f);
            view.backPair = backs.gameObject;

            view.tagByRarity = new Sprite[4];
            for (int r = 0; r < 4; r++) view.tagByRarity[r] = SK.ColorTag("RarityTag" + SK.RarityName[r], SK.RarityTag[r], 36).sprite;
            var tag = Hug(frame, "Nhan", 960, 640, 36, new Vector2(0.5f, 1f), SK.ColorTag("RarityTagRare", SK.RarityTag[1], 36), 18, 18, 5, 5, 0);
            view.tagImage = tag.Find("Bg").GetComponent<Image>();
            view.tagText = HText(tag, "Chu", "HIẾM", 24, true, Navy, null);
            view.tagText.alignment = TextAlignmentOptions.Capline;
            view.nameText = GS.FText(frame, "Ten", 0, 700, 1920, 90, 76, true, White, TextAlignmentOptions.Top, GS.NavyOutline);

            view.laterButton = BigButton(frame, "NutDeSau", 566, 860, 300, 100, SK.Button("Btn_White_100", SK.White, 100, 30, 7, 13, 14, 0.22f), 0, out var laterContent);
            // user chốt 06/12/2026: Midline căn theo chữ cao nhất của dòng nên "ĐỂ SAU" (dấu Ể) tụt thấp hơn "TRANG BỊ NGAY"; Capline căn theo chiều cao chữ hoa, hai nút cùng hàng.
            HText(laterContent, "Chu", "ĐỂ SAU", 36, true, Navy, null).alignment = TextAlignmentOptions.Capline;
            view.equipButton = BigButton(frame, "NutTrangBi", 894, 860, 460, 100, SK.Button("Btn_Orange_100", SK.Orange, 100, 30, 7, 13, 14, 0.22f), 0, out var equipContent);
            HText(equipContent, "Chu", "TRANG BỊ NGAY", 38, true, White, GS.NavyOutline).alignment = TextAlignmentOptions.Capline;
            return view;
        }

        // ============================================================
        //  GIỚI HẠN — sự kiện Rung Cây Quýt (330, 150, 1550×898; viền trắng 5, bo 40)
        //  Toạ độ con là toạ độ Figma trong lòng viền (node 312:109).
        // ============================================================

        /// <summary>Quả trên tán (Figma "TanPivot"): ô bao sau khi xoay (left, top, cạnh), cỡ quả, góc CSS (dương = cùng chiều kim đồng hồ).</summary>
        private static readonly (float left, float top, float box, float size, float rot)[] Fruits =
        {
            (85f, 203f, 110.312f, 91f, 14f),
            (162f, 133f, 111.815f, 99f, -8f),
            (358f, 152f, 115.4f, 105f, 6f),          // Fruit_3 — quả vàng kim loại (ảnh 90.3 lùi vào 7.35)
            (500f, 240f, 109.626f, 87f, -18f),
            (46f, 339f, 121.763f, 95f, 20f),
            (152f, 243f, 122.164f, 103f, -12f),
            (262f, 181f, 100.52f, 89f, 8f),
            (388f, 245f, 128.877f, 99f, -22f),
            (176f, 377f, 98.469f, 85f, -10f),
            (262f, 90f, 116.374f, 85f, -30.49f),
            (265f, 322f, 124.927f, 101f, 16f),
            (377.69f, 368.09f, 102.212f, 93f, -6f),
            (458f, 374f, 120.31f, 89f, -27.91f),
        };
        private const int GoldFruit = 2;

        /// <summary>Đốm lấp lánh đứng yên quanh cây (toạ độ trong lòng khung sự kiện).</summary>
        private static readonly (float left, float top, float box, float size, float rot)[] Sparkles =
        {
            (107.21f, 115f, 63.249f, 56f, 8f),
            (605f, 135.02f, 56.931f, 48f, -12f),
            (505.26f, 55f, 79.061f, 70f, 8f),
            (85f, 316.68f, 47.442f, 40f, -12f),
            (500f, 193.77f, 64.047f, 54f, -12f),
            (25f + 661f, 43f + 274f, 49.695f, 44f, 8f),   // "Lấp lánh 5" nằm trong rig cây
        };

        private static ShopLimitedPage BuildLimited(RectTransform frame)
        {
            var page = GS.Box(frame, "Trang_GioiHan", 0, 0, 1920, 1080);
            var view = Undo.AddComponent<ShopLimitedPage>(page.gameObject);

            var panel = GS.Box(page, "SuKien", 330, 150, 1550, 898);
            Place(panel, SK.EventBase(), "Nen");
            // Lòng khung: cắt bo 35 (bo 40 − viền 5) cho ảnh nền, hào quang tràn mép, quả rơi.
            var clip = GS.Box(panel, "Cat", 5, 5, 1540, 888);
            var maskImg = Undo.AddComponent<Image>(clip.gameObject);
            Apply(maskImg, SK.BackMask(35));
            maskImg.raycastTarget = false;
            Undo.AddComponent<Mask>(clip.gameObject).showMaskGraphic = false;

            var bg = Undo.AddComponent<Image>(GS.Box(clip, "NenDoi", 0, 0, 1540, 888).gameObject);
            bg.sprite = Art("Gacha_BG", 2048, false);
            bg.raycastTarget = false;
            var fit = bg.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fit.aspectRatio = 1800f / 1040f;

            var halo = Undo.AddComponent<Image>(GS.Box(clip, "HaoQuang", -33, -185, 820, 820).gameObject);
            halo.sprite = SK.TreeHalo().sprite;
            halo.raycastTarget = false;

            var sparkle = Icon("FX_Sparkle");
            for (int i = 0; i < Sparkles.Length; i++)
                Rotated(clip, $"LapLanh_{i + 1}", Sparkles[i], sparkle);

            view.tree = BuildTree(clip);

            // Chữ + nhân vật giải thưởng
            var tag = Hug(clip, "NhanSuKien", 755, 35, 34, Vector2.up, SK.ColorTag("RarityTagEpic", SK.RarityTag[2], 34), 18, 18, 4, 2, 0);
            view.eventTag = HText(tag, "Chu", "SỰ KIỆN GIỚI HẠN · CÒN 12 NGÀY", 22, true, White, GS.NavyOutline);
            var title = GS.FText(clip, "TieuDe", 755, 89, 780, 95, 84, true, White, TextAlignmentOptions.TopLeft, GS.NavyOutline, "Rung Cây Quýt");
            title.enableWordWrapping = false;
            view.prizePicture = GS.IconImage(clip, "NhanVat", 711, 181, 561, 471, null);
            // Nhãn tên canh giữa dưới ảnh (Figma 891 với "BUMBLEBARA" — tâm ảnh 991.5).
            var nameTag = Hug(clip, "NhanTen", 991.5f, 651, 39, new Vector2(0.5f, 1f), SK.ColorTag("RarityTagEpic", SK.RarityTag[2], 39), 18, 18, 4, 2, 0);
            view.prizeName = HText(nameTag, "Chu", "BUMBLEBARA", 26, true, White, GS.NavyOutline);

            // Nút rung (410×104 bo 31) + viên giá Ngọc navy (56, bo 20)
            view.oneButton = BigButton(clip, "NutRung1", 675, 759, 410, 104, SK.Button("Btn_Blue_104", SK.Blue, 104, 31, 7, 13, 14, 0.22f), 14, out var oneContent);
            HText(oneContent, "Chu", "RUNG 1 LẦN", 40, true, White, GS.NavyOutline);
            view.onePrice = NgocChip(oneContent);
            view.tenButton = BigButton(clip, "NutRung10", 1105, 759, 410, 104, SK.Button("Btn_Orange_104", SK.Orange, 104, 31, 7, 13, 14, 0.22f), 14, out var tenContent);
            HText(tenContent, "Chu", "RUNG 10 LẦN", 40, true, White, GS.NavyOutline);
            view.tenPrice = NgocChip(tenContent);

            // Figma 80×80 ở (1435, 25); user thấy hơi to (23/11) → 60, giữ góc trên-phải tại (1515, 25).
            const float infoSize = 60f;
            var info = GS.Box(clip, "NutThongTin", 1435 + 80 - infoSize, 25, infoSize, infoSize);
            var infoBg = Place(info, SK.InfoButton(infoSize), "Bg", raycast: true);
            view.infoButton = Undo.AddComponent<Button>(info.gameObject);
            view.infoButton.targetGraphic = infoBg;

            Place(panel, SK.EventBorder(), "Vien");
            return view;
        }

        /// <summary>Viên giá Ngọc trong nút RUNG: nền navy, icon 44, số 30.</summary>
        private static TextMeshProUGUI NgocChip(RectTransform content)
        {
            var chip = Hug(content, "Gia", 0, 0, 56, Vector2.up, SK.DarkChip(56, 20), 6, 14, 0, 0, 4, fit: false);
            HIcon(chip, "Ngoc", Icon("Icon_Ngoc"), 44);
            return HText(chip, "So", "100", 30, true, White, null);
        }

        /// <summary>Ảnh vuông xoay theo ô bao Figma (tâm = left + box/2), góc CSS → Unity đảo dấu.</summary>
        private static RectTransform Rotated(RectTransform parent, string name, (float left, float top, float box, float size, float rot) s, Sprite sprite)
        {
            var rt = GS.Box(parent, name, 0, 0, s.size, s.size);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(s.left + s.box * 0.5f, -(s.top + s.box * 0.5f));
            rt.localEulerAngles = new Vector3(0f, 0f, -s.rot);
            if (sprite != null)
            {
                var img = Undo.AddComponent<Image>(rt.gameObject);
                img.sprite = sprite;
                img.preserveAspect = true;
                img.raycastTarget = false;
            }
            return rt;
        }

        /// <summary>
        /// Cây tách lớp (Figma "Cây quýt (rig)" 25, 43, 704×896): thân 640 ở (32, 256); tán 640 ở (32, −32) xoay quanh
        /// điểm (320, 464) của tán — cùng tỉ lệ pivot (220, 270) trong khung Tree_Rig_Preview 440×560.
        /// </summary>
        private static GachaTree BuildTree(RectTransform clip)
        {
            var rig = GS.Box(clip, "Cay", 25, 43, 704, 896);
            var tree = Undo.AddComponent<GachaTree>(rig.gameObject);
            GS.IconImage(rig, "Than", 32, 256, 640, 640, Art("Tree_Than", 1024));

            var tan = GS.Box(rig, "TanPivot", 32, -32, 640, 640);
            tan.pivot = new Vector2(0.5f, 1f - 464f / 640f);
            tan.anchoredPosition = new Vector2(32f + 320f, -(-32f + 464f));
            GS.IconImage(tan, "Tan", 0, 0, 640, 640, Art("Tree_Tan", 1024));

            var orange = Art("Fruit_Cam", 256);
            var gold = Art("Fruit_QuytVang_KimLoai", 256);
            tree.fruits = new RectTransform[Fruits.Length];
            for (int i = 0; i < Fruits.Length; i++)
            {
                var f = Rotated(tan, i == GoldFruit ? "Qua_Vang" : $"Qua_{i + 1}", Fruits[i], i == GoldFruit ? null : orange);
                if (i == GoldFruit)
                {
                    float inset = 7.35f / 105f * Fruits[i].size;
                    GS.IconImage(f, "Anh", inset, inset, Fruits[i].size - inset * 2f, Fruits[i].size - inset * 2f, gold);
                }
                tree.fruits[i] = f;
            }
            tree.goldFruitIndex = GoldFruit;
            tree.canopy = tan;

            var fx = GS.Box(rig, "HieuUng", 0, 0, 704, 896);
            tree.fxLayer = fx;
            tree.leafTemplate = Template(fx, "La_Mau", Icon("FX_La"), 60);
            tree.sparkleTemplate = Template(fx, "LapLanh_Mau", Icon("FX_Sparkle"), 44);
            return tree;
        }

        private static Image Template(RectTransform parent, string name, Sprite sprite, float size)
        {
            var img = GS.IconImage(parent, name, 0, 0, size, size, sprite);
            img.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            img.gameObject.SetActive(false);
            return img;
        }

        // ============================================================
        //  NẠP NGỌC (lưới 3×2 gói 594×392)
        // ============================================================

        private static ShopTopUpPage BuildTopUp(RectTransform frame)
        {
            var page = GS.Box(frame, "Trang_NapNgoc", 0, 0, 1920, 1080);
            var view = Undo.AddComponent<ShopTopUpPage>(page.gameObject);
            var tagSprites = new Sprite[]
            {
                null,
                SK.ColorTag("TagPink", SK.TagPink, 32).sprite,
                SK.ColorTag("RarityTagLegendary", SK.RarityTag[3], 32).sprite,
                SK.ColorTag("TagGreen", SK.TagGreen, 32).sprite,
            };
            float[] xs = { 40, 663, 1286 };
            float[] ys = { 150, 566 };
            view.packs = new ShopTopUpPack[6];
            // Ô thứ 4 (gói PHỔ BIẾN) có viền vàng 7px như thiết kế.
            for (int i = 0; i < 6; i++)
                view.packs[i] = BuildPack(page, i, xs[i % 3], ys[i / 3], tagSprites, highlight: i == 3);
            return view;
        }

        private static ShopTopUpPack BuildPack(RectTransform parent, int index, float x, float y, Sprite[] tagSprites, bool highlight)
        {
            var rt = GS.Box(parent, $"Goi_{index + 1}", x, y, 594, 392);
            Place(rt, SK.Panel(32), "Nen");
            var pack = Undo.AddComponent<ShopTopUpPack>(rt.gameObject);

            Place(GS.Box(rt, "NenAnh", 2, 2, 590, 258), SK.PackArea(index, 258, 30), "Bg");
            var glow = Undo.AddComponent<Image>(GS.Box(rt, "Quang", 2, 2, 590, 258).gameObject);
            glow.sprite = SK.Glow().sprite;
            glow.raycastTarget = false;
            pack.picture = GS.IconImage(rt, "Anh", 177, 12, 240, 240, null);

            var tag = Hug(rt, "Nhan", 18, 18, 32, Vector2.up, SK.ColorTag("TagPink", SK.TagPink, 32), 16, 16, 4, 2, 0);
            pack.tagRoot = tag.gameObject;
            pack.tagBackground = tag.Find("Bg").GetComponent<Image>();
            pack.tagSprites = tagSprites;
            pack.tagText = HText(tag, "Chu", "", 20, true, Navy, null);

            var count = Hug(rt, "SoNgoc", 26, 290, 51, Vector2.up, null, 0, 0, 0, 0, 8);
            HIcon(count, "Ngoc", Icon("Icon_Ngoc"), 50);
            pack.ngocText = HText(count, "So", "0", 46, true, Navy, null);

            pack.buyButton = BigButton(rt, "NutGia", 318, 284, 250, 84, SK.Button("Btn_Orange_84", SK.Orange, 84, 25, 6, 12, 14, 0.22f), 0, out var content);
            pack.priceText = HText(content, "Chu", "", 32, true, White, GS.NavyOutline);

            if (highlight) Place(GS.Box(rt, "VienVang", 0, 0, 594, 392), SK.Selection(32), "Bg");
            return pack;
        }

        // ============================================================
        //  KẾT QUẢ (phủ tối .88, pháo giấy .6, lưới 2×5 ô 224×300 ở 352, 200)
        // ============================================================

        private static GachaResultPopup BuildGachaResults(RectTransform root)
        {
            var host = Stretch(root, "Popup_KetQua");
            var view = Undo.AddComponent<GachaResultPopup>(host.gameObject);
            view.root = host.gameObject;
            GS.Dim(host, "PhuToi", Hex("#0F2440", 0.88f));
            var frame = CenteredFrame(host, "Khung");

            GS.FText(frame, "TieuDe", 0, 60, 1920, 101, 92, true, White, TextAlignmentOptions.Top, GS.NavyOutline, "KẾT QUẢ");

            view.cards = new GachaResultCard[10];
            for (int i = 0; i < 10; i++)
                view.cards[i] = BuildResultCard(frame, $"O_{i + 1}", 352 + (i % 5) * 248, 200 + (i / 5) * 326);
            // Rung 1 lần: một ô giữa vùng lưới 1216×626.
            view.singlePosition = new Vector2(352f + (1216f - 224f) * 0.5f, -(200f + (626f - 300f) * 0.5f));
            view.quytIcon = Icon("Icon_Quyt");

            view.okButton = BigButton(frame, "NutOK", 830, 912, 260, 96, SK.Button("Btn_Orange_96", SK.Orange, 96, 29, 7, 13, 14, 0.22f), 0, out var okContent);
            HText(okContent, "Chu", "OK", 36, true, White, GS.NavyOutline);
            return view;
        }

        /// <summary>Ô kết quả: 4 nền (bật một), cột nhãn · ảnh · tên · dòng phụ dàn đều như Figma justify-between.</summary>
        private static GachaResultCard BuildResultCard(RectTransform parent, string name, float x, float y)
        {
            var rt = GS.Box(parent, name, x, y, 224, 300);
            var card = Undo.AddComponent<GachaResultCard>(rt.gameObject);
            card.backgrounds = new GameObject[4];
            for (int s = 0; s < 4; s++)
            {
                var bg = Place(rt, SK.ResultCard(s), $"Nen_{(GachaResultCard.Style)s}");
                bg.gameObject.SetActive(s == 0);
                card.backgrounds[s] = bg.gameObject;
            }

            var col = Stretch(rt, "NoiDung");
            var vl = Undo.AddComponent<VerticalLayoutGroup>(col.gameObject);
            vl.padding = new RectOffset(8, 8, 16, 18);
            vl.childAlignment = TextAnchor.UpperCenter;
            vl.childControlWidth = vl.childControlHeight = true;
            vl.childForceExpandWidth = vl.childForceExpandHeight = false;

            var tag = Hug(col, "Nhan", 0, 0, 24, Vector2.up, SK.ResultTag(), 10, 10, 2, 0, 0, fit: false);
            card.tagText = HText(tag, "Chu", "QUÝT", 16, true, Navy, null);
            Spacer(col);
            var pic = HBox(col, "Anh", 160, 160);
            var img = Undo.AddComponent<Image>(pic.gameObject);
            img.preserveAspect = true;
            img.raycastTarget = false;
            card.picture = img;
            card.pictureSize = pic.GetComponent<LayoutElement>();
            Spacer(col);
            card.nameText = HText(col, "Ten", "", 28, true, Navy, null);
            card.subText = HText(col, "Phu", "", 17, false, Sub, null);
            return card;
        }

        private static void Spacer(RectTransform parent)
        {
            var g = new GameObject("Gian", typeof(RectTransform));
            Undo.RegisterCreatedObjectUndo(g, "Tạo Gian");
            g.transform.SetParent(parent, false);
            var le = Undo.AddComponent<LayoutElement>(g);
            le.flexibleHeight = 1f;
        }

        // ============================================================
        //  POPUP RUNG CÂY: Thông tin chi tiết / Lịch sử quay (370, 151, 1180×778, phủ tối .72)
        // ============================================================

        private static GachaInfoPopup BuildGachaInfo(RectTransform root, ShopCatalog catalog)
        {
            var host = Stretch(root, "Popup_RungCay");
            var view = Undo.AddComponent<GachaInfoPopup>(host.gameObject);
            view.root = host.gameObject;
            GS.Dim(host, "PhuToi", Hex("#0F2440", 0.72f));
            var frame = CenteredFrame(host, "Khung");

            var rt = GS.Box(frame, "Popup", 370, 151, 1180, 778);
            Place(rt, SK.Panel(40), "Nen");

            var close = GS.Box(rt, "NutDong", 1132, -28, 72, 72);
            var closeBg = Place(close, SK.CloseButton(), "Bg", raycast: true);
            view.closeButton = Undo.AddComponent<Button>(close.gameObject);
            view.closeButton.targetGraphic = closeBg;

            var on = SK.PopupTab(true);
            var off = SK.PopupTab(false);
            view.tabOn = on.sprite;
            view.tabOff = off.sprite;
            var row = Hug(rt, "Tab", 38, 28, 72, Vector2.up, null, 0, 0, 0, 0, 16);
            view.infoTab = PopupTab(row, "Tab_ThongTin", "Chi tiết", on, out view.infoTabBg);
            view.historyTab = PopupTab(row, "Tab_LichSu", "Lịch sử", off, out view.historyTabBg);

            view.infoPage = BuildInfoPage(rt, view, catalog);
            view.historyPage = BuildHistoryPage(rt, view);
            return view;
        }

        private static Button PopupTab(RectTransform row, string name, string label, Baked bg, out Image bgImage)
        {
            var tab = Hug(row, name, 0, 0, 72, Vector2.up, bg, 34, 34, 0, 0, 0, fit: false);
            HText(tab, "Chu", label, 30, true, Navy, null);
            bgImage = tab.Find("Bg").GetComponent<Image>();
            bgImage.raycastTarget = true;
            var btn = Undo.AddComponent<Button>(tab.gameObject);
            btn.targetGraphic = bgImage;
            return btn;
        }

        private static GameObject BuildInfoPage(RectTransform popup, GachaInfoPopup view, ShopCatalog catalog)
        {
            var page = GS.Box(popup, "ThongTin", 0, 0, 1180, 778);

            // ---- Tỉ lệ mỗi lượt (38, 138, w 540; dòng 76 cách 12) ----
            GS.FText(page, "TieuDeTiLe", 38, 138, 540, 36, 32, true, Navy, TextAlignmentOptions.TopLeft, null, "Tỉ lệ mỗi lượt");
            float y = 185;
            var lim = RateRowBox(page, "Dong_GioiHan", y, "#EADFFF", out view.limitedName, out view.limitedPercent, 1);
            view.limitedPicture = GS.IconImage(lim, "Anh", 16, 10, 56, 56, null);
            y += 88;

            var com = RateRowBox(page, "Dong_NhanVat", y, "#DFF3FF", out var comName, out view.commonPercent, 3);
            comName.text = "Nhân vật thường";
            view.commonPictures = new Image[3];
            for (int i = 0; i < 3; i++) view.commonPictures[i] = GS.IconImage(com, $"Anh_{i + 1}", 16 + i * 34, 10, 56, 56, null);
            y += 88;

            int tiers = catalog.gachaQuyt != null ? catalog.gachaQuyt.Length : 0;
            view.tierNames = new TextMeshProUGUI[tiers];
            view.tierPercents = new TextMeshProUGUI[tiers];
            var quyt = Icon("Icon_Quyt");
            for (int i = 0; i < tiers; i++, y += 88)
            {
                var r = RateRowBox(page, $"Dong_Quyt_{i + 1}", y, "#FFFFFF", out view.tierNames[i], out view.tierPercents[i], 1);
                GS.IconImage(r, "Anh", 16, 10, 56, 56, quyt);
            }

            // ---- Bảo hiểm + Luật (618, 138, w 520; cột cách 16) ----
            var col = GS.Box(page, "BaoHiem", 618, 138, 520, 620);
            var vl = Undo.AddComponent<VerticalLayoutGroup>(col.gameObject);
            vl.spacing = 16;
            vl.childAlignment = TextAnchor.UpperLeft;
            vl.childControlWidth = vl.childControlHeight = true;
            vl.childForceExpandWidth = true;
            vl.childForceExpandHeight = false;

            ColText(col, "TieuDe", "Bảo hiểm", 32, true, Navy);
            var box = HBox(col, "Khung", 520, 102);
            Place(box, SK.PityBox(), "Nen");
            // Thanh 478×28 trong viền 3 + đệm 18 / 16
            var track = GS.Box(box, "Thanh", 21, 19, 478, 28);
            Place(track, SK.PityTrack(), "Nen");
            var fill = Undo.AddComponent<Image>(GS.Box(track, "Day", 0, 0, 478, 28).gameObject);
            fill.sprite = SK.PityFill(478).sprite;
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;
            fill.fillOrigin = (int)Image.OriginHorizontal.Left;
            fill.fillAmount = 0.36f;
            fill.raycastTarget = false;
            view.pityFill = fill;
            Place(track, SK.PityTrackOver(), "Vien");
            view.pityText = GS.FText(box, "Chu", 21, 57, 480, 30, 24, false, Navy, TextAlignmentOptions.TopLeft, null);

            ColText(col, "TieuDeLuat", "Luật", 32, true, Navy);
            view.rules = new TextMeshProUGUI[4];
            for (int i = 0; i < 4; i++)
            {
                view.rules[i] = ColText(col, $"Luat_{i + 1}", "", 22, false, Sub);
                view.rules[i].enableWordWrapping = true;
            }
            return page.gameObject;
        }

        /// <summary>Dòng tỉ lệ 540×76 tại (38, y): tên (sau <paramref name="pictures"/> ảnh 56 chồng 22) + tỉ lệ canh phải.</summary>
        private static RectTransform RateRowBox(RectTransform page, string name, float y, string fill,
                                                out TextMeshProUGUI label, out TextMeshProUGUI percent, int pictures)
        {
            var rt = GS.Box(page, name, 38, y, 540, 76);
            Place(rt, SK.RateRow(fill.TrimStart('#'), fill), "Nen");
            float nameX = 16 + 56 + (pictures - 1) * 34 + 12;
            label = GS.FText(rt, "Ten", nameX, 0, 360 - nameX, 76, 24, true, Navy, TextAlignmentOptions.MidlineLeft, null);
            label.enableWordWrapping = false;
            percent = GS.FText(rt, "TiLe", 360, 0, 160, 76, 32, true, Navy, TextAlignmentOptions.MidlineRight, null);
            return rt;
        }

        private static TextMeshProUGUI ColText(RectTransform col, string name, string text, float size, bool extraBold, Color color)
        {
            var t = HText(col, name, text, size, extraBold, color, null);
            t.alignment = TextAlignmentOptions.TopLeft;
            return t;
        }

        /// <summary>
        /// Bảng lịch sử (38, 138, 1100 rộng; viền 3 bo 22): hàng tiêu đề navy 52, dòng 60 (9 dòng thấy được, cuộn
        /// khi nhiều hơn). Cột Lượt 120 · Nhận được 430 · Kết quả 336 · Thời gian 160, lề trái 24.
        /// </summary>
        private static GameObject BuildHistoryPage(RectTransform popup, GachaInfoPopup view)
        {
            var page = GS.Box(popup, "LichSu", 0, 0, 1180, 778);
            var table = GS.Box(page, "Bang", 38, 138, 1100, 598);
            Place(table, SK.TableBase(), "Nen");

            var cut = GS.Box(table, "Cat", 3, 3, 1094, 592);
            var maskImg = Undo.AddComponent<Image>(cut.gameObject);
            Apply(maskImg, SK.BackMask(19));
            maskImg.raycastTarget = false;
            Undo.AddComponent<Mask>(cut.gameObject).showMaskGraphic = false;

            GS.Flat(cut, "TieuDe", 0, 0, 1094, 52, Navy);
            float[] cx = { 24, 144, 574, 910 };
            float[] cw = { 120, 430, 336, 160 };
            string[] heads = { "Lượt", "Nhận được", "Kết quả", "Thời gian" };
            for (int i = 0; i < 4; i++)
                GS.FText(cut, $"Cot_{i + 1}", cx[i], 0, cw[i], 52, 24, true, White, TextAlignmentOptions.MidlineLeft, null, heads[i]);

            var vp = GS.Box(cut, "Khung", 0, 52, 1094, 540);
            Undo.AddComponent<RectMask2D>(vp.gameObject);
            var hit = Undo.AddComponent<Image>(vp.gameObject);   // nhận kéo để cuộn
            hit.color = new Color(1f, 1f, 1f, 0f);
            var content = GS.Box(vp, "Dong", 0, 0, 1094, 0);
            var vl = Undo.AddComponent<VerticalLayoutGroup>(content.gameObject);
            vl.childControlWidth = vl.childControlHeight = true;
            vl.childForceExpandWidth = true;
            vl.childForceExpandHeight = false;
            Undo.AddComponent<ContentSizeFitter>(content.gameObject).verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var sr = Undo.AddComponent<ScrollRect>(vp.gameObject);
            sr.content = content;
            sr.viewport = vp;
            sr.horizontal = false;
            sr.vertical = true;
            sr.movementType = ScrollRect.MovementType.Clamped;
            sr.scrollSensitivity = 30f;
            view.historyContent = content;
            view.historyScroll = sr;

            var row = HBox(content, "Dong_Mau", 1094, 60);
            var bg = Undo.AddComponent<Image>(row.gameObject);
            bg.raycastTarget = false;
            var r = Undo.AddComponent<GachaHistoryRow>(row.gameObject);
            r.background = bg;
            r.numberText = RowText(row, "Luot", 24, 120, true, Navy);
            r.picture = GS.IconImage(row, "Anh", 144, 8, 44, 44, null);
            r.receivedText = RowText(row, "NhanDuoc", 198, 376, true, Navy);
            r.resultText = RowText(row, "KetQua", 574, 336, false, Sub);
            r.timeText = RowText(row, "Gio", 910, 160, false, Sub);
            r.quytIcon = Icon("Icon_Quyt");
            row.gameObject.SetActive(false);
            view.rowTemplate = r;

            Place(table, SK.TableOver(), "Vien");
            return page.gameObject;
        }

        private static TextMeshProUGUI RowText(RectTransform row, string name, float x, float w, bool extraBold, Color color)
        {
            var t = GS.FText(row, name, x, 0, w, 60, 23, extraBold, color, TextAlignmentOptions.MidlineLeft, null);
            t.enableWordWrapping = false;
            return t;
        }

        // ============================================================
        //  THIẾU NGỌC (580, 270, 760×540, phủ tối .78)
        // ============================================================

        private static ShopNoGemsPopup BuildNoGems(RectTransform root)
        {
            var host = Stretch(root, "Popup_ThieuNgoc");
            var view = Undo.AddComponent<ShopNoGemsPopup>(host.gameObject);
            view.root = host.gameObject;
            GS.Dim(host, "PhuToi", Hex("#0F2440", 0.78f));
            var frame = CenteredFrame(host, "Khung");

            var rt = GS.Box(frame, "Popup", 580, 270, 760, 540);
            Place(rt, SK.Panel(40), "Nen");
            var gem = Icon("Icon_Ngoc");
            GS.IconImage(rt, "Ngoc", 313, 34, 130, 130, gem);
            GS.FText(rt, "TieuDe", 0, 174, 760, 60, 52, true, Navy, TextAlignmentOptions.Top, null, "Không đủ Ngọc");

            var need = Hug(rt, "Can", 380, 254, 44, new Vector2(0.5f, 1f), null, 0, 0, 0, 0, 8);
            HText(need, "Chu_1", "Cần thêm", 30, false, Sub, null);
            HIcon(need, "Ngoc_1", gem, 40);
            view.needText = HText(need, "So_1", "0", 30, true, Navy, null);
            HText(need, "Chu_2", "· đang có", 30, false, Sub, null);
            HIcon(need, "Ngoc_2", gem, 40);
            view.haveText = HText(need, "So_2", "0", 30, true, Navy, null);

            view.closeButton = BigButton(rt, "NutDong", 66, 390, 260, 96, SK.Button("Btn_White_96", SK.White, 96, 29, 7, 13, 14, 0.22f), 0, out var closeContent);
            HText(closeContent, "Chu", "ĐÓNG", 35, true, Navy, null);
            view.topUpButton = BigButton(rt, "NutNap", 350, 390, 340, 96, SK.Button("Btn_Purple_96", SK.Purple, 96, 29, 7, 13, 14, 0.22f), 0, out var topUpContent);
            HText(topUpContent, "Chu", "NẠP NGỌC", 36, true, White, GS.NavyOutline);
            return view;
        }

        /// <summary>Lớp trong suốt chặn chạm khi cây đang rung (trên cùng).</summary>
        private static GameObject BuildBlocker(RectTransform root)
        {
            var rt = Stretch(root, "ChanCham");
            var img = Undo.AddComponent<Image>(rt.gameObject);
            img.color = new Color(1f, 1f, 1f, 0f);
            img.raycastTarget = true;
            rt.gameObject.SetActive(false);
            return rt.gameObject;
        }

        // ============================================================
        //  THÔNG BÁO "sắp ra mắt"
        // ============================================================

        private static void BuildToast(RectTransform root, SerializedObject so)
        {
            var frame = CenteredFrame(root, "ThongBao");
            var pill = Hug(frame, "Vien", 960, 960, 60, new Vector2(0.5f, 1f), SK.NavyPill(60, 0.92f), 30, 30, 0, 0, 0);
            so.FindProperty("toast").objectReferenceValue = frame.gameObject;
            so.FindProperty("toastText").objectReferenceValue = HText(pill, "Chu", "", 26, false, White, null);
        }

        // ============================================================
        //  HÀM DỰNG NHỎ
        // ============================================================

        internal static RectTransform Stretch(RectTransform parent, string name)
        {
            var g = new GameObject(name, typeof(RectTransform));
            Undo.RegisterCreatedObjectUndo(g, "Tạo " + name);
            var rt = (RectTransform)g.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            return rt;
        }

        /// <summary>
        /// Khối co theo nội dung (Figma auto-layout ngang "hug"): nền 9-slice cắt ngang (bỏ qua layout) + các con
        /// xếp ngang canh giữa dọc. (x, y) là vị trí điểm <paramref name="pivot"/> ở cạnh trên.
        /// fit = false khi khối nằm trong một khối ngang khác (cha quyết bề ngang).
        /// </summary>
        internal static RectTransform Hug(RectTransform parent, string name, float x, float y, float h, Vector2 pivot, Baked bg,
                                         float padL, float padR, float padT, float padB, float spacing, bool fit = true)
        {
            var rt = GS.Box(parent, name, x, y, 10, h);
            rt.pivot = pivot;
            rt.anchoredPosition = new Vector2(x, -y);
            if (bg != null)
            {
                var img = Place(rt, bg, "Bg");
                Undo.AddComponent<LayoutElement>(img.gameObject).ignoreLayout = true;
            }
            var hl = Undo.AddComponent<HorizontalLayoutGroup>(rt.gameObject);
            hl.padding = new RectOffset(Mathf.RoundToInt(padL), Mathf.RoundToInt(padR), Mathf.RoundToInt(padT), Mathf.RoundToInt(padB));
            hl.spacing = spacing;
            hl.childAlignment = pivot.x > 0.75f ? TextAnchor.MiddleRight : pivot.x > 0.25f ? TextAnchor.MiddleCenter : TextAnchor.MiddleLeft;
            hl.childControlWidth = hl.childControlHeight = true;
            hl.childForceExpandWidth = hl.childForceExpandHeight = false;
            if (fit)
                Undo.AddComponent<ContentSizeFitter>(rt.gameObject).horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            else
            {
                var le = Undo.AddComponent<LayoutElement>(rt.gameObject);
                le.preferredHeight = h;
                le.minHeight = h;
            }
            return rt;
        }

        /// <summary>Nhóm ngang không nền trong một khối layout (giá trong nút, dòng mô tả banner).</summary>
        internal static RectTransform HGroup(RectTransform parent, string name, float spacing)
        {
            var g = new GameObject(name, typeof(RectTransform));
            Undo.RegisterCreatedObjectUndo(g, "Tạo " + name);
            var rt = (RectTransform)g.transform;
            rt.SetParent(parent, false);
            var hl = Undo.AddComponent<HorizontalLayoutGroup>(g);
            hl.spacing = spacing;
            hl.childAlignment = TextAnchor.MiddleLeft;
            hl.childControlWidth = hl.childControlHeight = true;
            hl.childForceExpandWidth = hl.childForceExpandHeight = false;
            return rt;
        }

        /// <summary>Ô cỡ cố định trong một khối layout.</summary>
        internal static RectTransform HBox(RectTransform parent, string name, float w, float h)
        {
            var g = new GameObject(name, typeof(RectTransform));
            Undo.RegisterCreatedObjectUndo(g, "Tạo " + name);
            var rt = (RectTransform)g.transform;
            rt.SetParent(parent, false);
            var le = Undo.AddComponent<LayoutElement>(g);
            le.preferredWidth = le.minWidth = w;
            le.preferredHeight = le.minHeight = h;
            return rt;
        }

        internal static Image HIcon(RectTransform parent, string name, Sprite sprite, float size)
        {
            var rt = HBox(parent, name, size, size);
            var img = Undo.AddComponent<Image>(rt.gameObject);
            img.sprite = sprite;
            img.preserveAspect = true;
            img.raycastTarget = false;
            return img;
        }

        internal static TextMeshProUGUI HText(RectTransform parent, string name, string text, float size, bool extraBold, Color color, Material outline)
        {
            var g = new GameObject(name, typeof(RectTransform));
            Undo.RegisterCreatedObjectUndo(g, "Tạo " + name);
            g.transform.SetParent(parent, false);
            var t = Undo.AddComponent<TextMeshProUGUI>(g);
            t.font = GS.Font;
            if (outline != null) t.fontSharedMaterial = outline;
            t.fontSize = size;
            t.fontStyle = extraBold ? FontStyles.Bold : FontStyles.Normal;
            t.color = color;
            // Capline: căn giữa theo chiều cao chữ hoa, không tính dấu — Midline lấy nét cao nhất nên chữ có dấu (HUỶ, ĐỂ SAU, VÀO)
            // tụt 2–5 px so với nút bên cạnh (soát 06/12/2026, user chốt sửa ở hàm dùng chung).
            t.alignment = TextAlignmentOptions.Capline;
            t.enableWordWrapping = false;
            t.raycastTarget = false;
            t.text = text;
            return t;
        }

        /// <summary>
        /// Nút lớn cỡ cố định: nền (đã nới lề bóng) + Button + vùng nội dung xếp ngang canh giữa
        /// (chữ, icon, giá). Trả về Button; nền là targetGraphic.
        /// </summary>
        internal static Button BigButton(RectTransform parent, string name, float x, float y, float w, float h, Baked bg,
                                        float spacing, out RectTransform content)
        {
            var rt = GS.Box(parent, name, x, y, w, h);
            var img = Place(rt, bg, "Bg", raycast: true);
            var btn = Undo.AddComponent<Button>(rt.gameObject);
            btn.targetGraphic = img;
            content = Stretch(rt, "NoiDung");
            var hl = Undo.AddComponent<HorizontalLayoutGroup>(content.gameObject);
            hl.spacing = spacing;
            hl.childAlignment = TextAnchor.MiddleCenter;
            hl.childControlWidth = hl.childControlHeight = true;
            hl.childForceExpandWidth = hl.childForceExpandHeight = false;
            return btn;
        }

        /// <summary>Bệ ellipse trắng, độ mờ theo Figma.</summary>
        private static void Ellipse(RectTransform parent, string name, float x, float y, float w, float h, float alpha)
        {
            var img = Undo.AddComponent<Image>(GS.Box(parent, name, x, y, w, h).gameObject);
            img.sprite = SK.WhiteEllipse().sprite;
            img.color = new Color(1f, 1f, 1f, alpha);
            img.raycastTarget = false;
        }
    }
}
