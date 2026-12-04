using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Coinpybara.Achievements;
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
    /// Dựng scene màn Thành tựu (Assets/Scenes/Achievements.unity) — menu Coinpybara ▸ Dựng màn Thành tựu.
    /// Theo Docs/HANDOFF_Coinpybara_ThanhTuu.md + Docs/achievement-screen-mockup.dc.html (24/11/2026), đi theo khuôn
    /// màn Kho đồ: toạ độ trong code là toạ độ mockup 1920×1080 gốc trên-trái; khung trải hết vùng an toàn
    /// (thanh chọn khu bám mép trái, khung nội dung + ô Ngọc bám mép phải, Tổng quan + thông báo bám giữa).
    ///
    /// Cùng lúc: đặt kiểu nhập cho 15 ảnh trong Sprites/UI/Achievements, nướng icon thành tựu (path SVG của mockup)
    /// vào thư mục ảnh Cửa hàng, tạo Assets/Data/AchievementCatalog.asset lần đầu (chạy lại KHÔNG ghi đè).
    /// Cần có trước: ShopCatalog (Dựng màn Cửa hàng) và Resources/ShopCatalogLink (Dựng màn Kho đồ).
    /// </summary>
    internal static class AchievementBuilder
    {
        private const string Who = "AchievementBuilder";
        internal const string ScenePath = "Assets/Scenes/Achievements.unity";
        internal const string CatalogPath = "Assets/Data/AchievementCatalog.asset";
        private const string ArtDir = "Assets/Sprites/UI/Achievements/";
        private const string ShopLinkPath = "Assets/Resources/" + ShopCatalogLink.ResourcePath + ".asset";

        private static readonly Color Navy = Hex("#1E3A5F");
        private static readonly Color White = Color.white;
        private static readonly Color Muted = Hex("#5A7391");
        private static readonly Color SubInk = Hex("#3B5675");
        private static readonly Color Purple = Hex("#6B44C2");

        private const string LockPath = "M6 11h12v10H6zM8 11V8a4 4 0 0 1 8 0v3";

        /// <summary>
        /// Icon mới của mockup (hàm icons()) — các icon trùng bộ Nhiệm vụ (play, gavel, dice, gem, trophy, book, capy)
        /// dùng lại ảnh QuestIcon_* đã nướng. Nét 24×24, 2,2, đầu tròn.
        /// </summary>
        private static readonly Dictionary<string, string> NewIcons = new Dictionary<string, string>
        {
            { "cards",    "M9 3h9a2 2 0 0 1 2 2v12a2 2 0 0 1-2 2H9a2 2 0 0 1-2-2V5a2 2 0 0 1 2-2zM4 7v11a3 3 0 0 0 3 3h8" },
            { "box",      "M3 7.5L12 3l9 4.5v9L12 21l-9-4.5zM3 7.5l9 4.5 9-4.5M12 12v9" },
            { "shirt",    "M8 3l4 2 4-2 5 4-3 4-2-1v11H8V10l-2 1-3-4z" },
            { "sparkle",  "M11 2.5l2.1 6.2 6.2 2.1-6.2 2.1L11 19.1l-2.1-6.2-6.2-2.1 6.2-2.1zM19 15.5l.9 2.4 2.4.9-2.4.9-.9 2.4-.9-2.4-2.4-.9 2.4-.9z" },
            { "crown",    "M3 8l4.5 4L12 5l4.5 7L21 8l-2 11H5z" },
            { "tree",     "M12 22v-6M9 22h6M7 16a4.5 4.5 0 0 1-1-8.8A6 6 0 0 1 17.9 7.2 4.5 4.5 0 0 1 17 16z" },
            { "coins",    "M4 7c0-1.7 3.6-3 8-3s8 1.3 8 3-3.6 3-8 3-8-1.3-8-3zM4 7v5c0 1.7 3.6 3 8 3s8-1.3 8-3V7M4 12v5c0 1.7 3.6 3 8 3s8-1.3 8-3v-5" },
            { "calendar", "M4 5h16v16H4zM4 10h16M8 3v4M16 3v4M9 15l2 2 4-4" },
            { "friends",  "M9 11a4 4 0 1 0 0-8 4 4 0 0 0 0 8zM2 21a7 7 0 0 1 14 0M16 3.5a4 4 0 0 1 0 7.5M22 21a7 7 0 0 0-5-6.7" },
            { "secret",   "M9.1 9a3 3 0 1 1 4.2 2.7c-.8.4-1.3 1.1-1.3 2v.8M12 18h.01M12 22a10 10 0 1 0 0-20 10 10 0 0 0 0 20z" },
            { "swords",   "M14.5 17.5L3 6V3h3l11.5 11.5M13 19l6-6M16 16l4 4M19 21l2-2M9.5 17.5L21 6V3h-3L6.5 14.5M11 19l-6-6M8 16l-4 4M5 21l-2-2" },
            { "shield",   "M12 2.5l8 3v6.5c0 5-3.5 8.5-8 10-4.5-1.5-8-5-8-10V5.5zM12 8l1.4 2.8 3.1.5-2.2 2.2.5 3.1L12 15.1l-2.8 1.5.5-3.1-2.2-2.2 3.1-.5z" },
            { "flame",    "M12 2.5c1.2 4.2 6 6 6 11a6 6 0 0 1-12 0c0-3 1.8-4.6 3-6 .6 2.4 1.8 3.5 3 3.5 0-3.5-1.2-6 0-8.5z" },
            { "cal2",     "M4 5h16v16H4zM4 10h16M8 3v4M16 3v4M8 14h.01M12 14h.01M16 14h.01M8 18h.01M12 18h.01" },
        };

        /// <summary>Màu huy chương (mục 4): [sáng, giữa, viền] cho Chưa có / Đồng / Bạc / Vàng.</summary>
        private static readonly string[][] MedalColors =
        {
            new[] { "#EEF2F7", "#B9C6D3", "#8FA4BC" }, new[] { "#F9D3AE", "#D08A4E", "#9C5A26" },
            new[] { "#FFFFFF", "#C3D0DC", "#7F95AB" }, new[] { "#FFF0A8", "#F2B92E", "#A87A1C" },
        };

        [MenuItem("Coinpybara/Dựng màn Thành tựu", false, 27)]
        private static void Build()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            var shop = AssetDatabase.LoadAssetAtPath<ShopCatalog>(SB.CatalogPath);
            if (shop == null)
            {
                Debug.LogError($"[{Who}] Chưa có {SB.CatalogPath} — chạy Coinpybara ▸ Dựng màn Cửa hàng trước.");
                return;
            }
            if (AssetDatabase.LoadAssetAtPath<ShopCatalogLink>(ShopLinkPath) == null)
            {
                Debug.LogError($"[{Who}] Chưa có {ShopLinkPath} (thành tựu Sưu Tầm đếm đồ qua đó) — chạy Coinpybara ▸ Dựng màn Kho đồ trước.");
                return;
            }
            if (GS.Font == null)
            {
                Debug.LogError($"[{Who}] Thiếu font {UIKit.FontPath} — chạy Coinpybara ▸ Công cụ lẻ ▸ Đặt font chữ trước.");
                return;
            }

            AchievementCatalog catalog;
            using (Output(SK.OutDir)) catalog = EnsureCatalog(shop);
            if (catalog == null) return;

            var rebuild = SceneRebuild.Begin(ScenePath);
            if (rebuild == null) return;   // bấm Huỷ ở hộp hỏi lưu
            using (Output(SK.OutDir)) BuildScene(rebuild.Scene, catalog);
            rebuild.End();

            SceneOrder.Apply();
            AssetDatabase.SaveAssets();
            Debug.Log($"<color=#FFB347>[{Who}] Xong.</color> Scene {ScenePath}. Chạy lại Coinpybara ▸ Dựng màn hình chính để nút Thành tựu mở màn này.");
        }

        // ============================================================
        //  ẢNH + ICON + DANH MỤC
        // ============================================================

        /// <summary>Ảnh Figma AI (huy hiệu, khiên hạng): Sprite, tắt mipmap, nén chất lượng cao, giữ alpha. Thiếu → báo lỗi.</summary>
        private static Sprite Art(string file)
        {
            string path = ArtDir + file + ".png";
            var ti = AssetImporter.GetAtPath(path) as TextureImporter;
            if (ti == null)
            {
                Debug.LogError($"[{Who}] Không thấy {path} (HANDOFF Thành tựu mục 5).");
                return null;
            }
            if (ti.textureType != TextureImporterType.Sprite || ti.spriteImportMode != SpriteImportMode.Single || ti.mipmapEnabled
                || !ti.alphaIsTransparency || ti.textureCompression != TextureImporterCompression.CompressedHQ || ti.maxTextureSize != 512)
            {
                ti.textureType = TextureImporterType.Sprite;
                ti.spriteImportMode = SpriteImportMode.Single;
                ti.alphaIsTransparency = true;
                ti.mipmapEnabled = false;
                ti.textureCompression = TextureImporterCompression.CompressedHQ;
                ti.maxTextureSize = 512;
                ti.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        /// <summary>Icon trắng khung 64 (ảnh 128×128) — bộ Nhiệm vụ nếu trùng, không thì nướng AchIcon_*.</summary>
        private static Sprite Icon(string key)
        {
            if (QuestPopupBuilder.IconPaths.ContainsKey(key)) return QuestPopupBuilder.QuestIcon(key);
            const float size = 64f, k = size / 24f;
            return Bake($"AchIcon_{key}", size, size, Slice.None,
                        Lines(2.2f * k, Solid("#FFFFFF"), SvgPath.Parse(NewIcons[key], k, Vector2.zero))).sprite;
        }

        private static Sprite Stroke(string name, float size, float width, string color, string path)
        {
            float k = size / 24f;
            return Bake(name, size, size, Slice.None, Lines(width * k, Solid(color), SvgPath.Parse(path, k, Vector2.zero))).sprite;
        }

        private static AchievementDef A(string id, string icon, string name, string desc, AchievementCounter counter,
                                        int[] t, int[] r, string lockLabel = null, bool secret = false)
            => new AchievementDef { id = id, icon = Icon(icon), name = name, description = desc, counter = counter,
                                    targets = t, rewards = r, lockLabel = lockLabel, secret = secret };

        private static AchievementAreaDef Area(string id, string name, string sub, string c1, string c2, string c3, string ink,
                                               string emblem, string lockLabel, List<AchievementDef> list)
            => new AchievementAreaDef { id = id, name = name, subtitle = sub, light = Hex(c1), main = Hex(c2), dark = Hex(c3), ink = Hex(ink),
                                        emblem = Art(emblem), lockLabel = lockLabel, achievements = list };

        private static AchievementCatalog EnsureCatalog(ShopCatalog shop)
        {
            // Icon + ảnh đặt lại mỗi lần (cùng đường dẫn → GUID giữ nguyên, danh mục cũ vẫn trỏ đúng).
            foreach (var key in NewIcons.Keys) Icon(key);
            foreach (var f in new[] { "Emblem_SuuTam", "Emblem_DauChan", "Emblem_VinhQuang" }) Art(f);
            foreach (var f in RankFiles) { Art(f); Art(f + "_Ghost"); }

            var cat = AssetDatabase.LoadAssetAtPath<AchievementCatalog>(CatalogPath);
            if (cat != null) return cat;

            // Mốc cao nhất theo danh mục thật (mục 6.1): lệch thì sửa cho khớp tổng số món.
            int chars = shop.InCategory(ShopCategory.Character).Count, dice = shop.InCategory(ShopCategory.Dice).Count;
            int backs = shop.InCategory(ShopCategory.CardBack).Count, items = 0, legend = 0;
            foreach (var it in shop.items)
                if (it != null) { items++; if (it.rarity == ShopRarity.Legendary) legend++; }
            int[] Top(string what, int[] t, int count)
            {
                if (t[t.Length - 1] == count || count <= 0) return t;
                Debug.Log($"[{Who}] {what}: mốc cao nhất {t[t.Length - 1]} → {count} cho khớp ShopCatalog.");
                t[t.Length - 1] = count;
                return t;
            }

            Directory.CreateDirectory(Path.GetDirectoryName(CatalogPath));
            cat = ScriptableObject.CreateInstance<AchievementCatalog>();
            const string GloryLock = "Mở cùng Xếp hạng";
            // Tên + mô tả đúng mục 6 (user đã chốt, tránh chữ "Hồ").
            cat.areas = new List<AchievementAreaDef>
            {
                // 6.1 Sưu Tầm — tổng 500 Ngọc.
                Area("collect", "Sưu Tầm", "Gom đủ nhân vật, xúc xắc và bộ thẻ", "#C4F5DF", "#4FC896", "#2F9C6C", "#1E6B4A", "Emblem_SuuTam", null,
                    new List<AchievementDef>
                    {
                        A("c_chars", "capy", "Bạn Của Mọi Nhà", "Sở hữu {t} nhân vật", AchievementCounter.CharactersOwned,
                          Top("c_chars", new[] { 3, 5, 6 }, chars), new[] { 10, 20, 40 }),
                        A("c_dice", "dice", "Tay Xúc Xắc", "Sở hữu {t} mẫu xúc xắc", AchievementCounter.DiceOwned,
                          Top("c_dice", new[] { 3, 5, 6 }, dice), new[] { 10, 20, 40 }),
                        A("c_backs", "cards", "Mặt Sau Cũng Đẹp", "Sở hữu {t} bộ lưng thẻ", AchievementCounter.CardBacksOwned,
                          Top("c_backs", new[] { 2, 3 }, backs), new[] { 10, 30 }),
                        A("c_faces", "book", "Bộ Bài Của Riêng Tôi", "Sở hữu một bộ mặt thẻ ngoài bộ gốc", AchievementCounter.NonDefaultFaceOwned,
                          new[] { 1 }, new[] { 30 }),
                        A("c_items", "box", "Kho Đồ Đầy Ắp", "Sở hữu tổng cộng {t} vật phẩm", AchievementCounter.ItemsOwned,
                          Top("c_items", new[] { 10, 15, 20 }, items), new[] { 10, 20, 40 }),
                        A("c_fullset", "shirt", "Diện Từ Đầu Tới Chân", "Cùng lúc dùng nhân vật, xúc xắc, lưng và mặt thẻ không mặc định",
                          AchievementCounter.FullSetEquipped, new[] { 1 }, new[] { 30 }),
                        A("c_bee", "sparkle", "Ong Vàng Ghé Thăm", "Sở hữu Bumblebara", AchievementCounter.BumblebaraOwned,
                          new[] { 1 }, new[] { 50 }),
                        A("c_legend", "crown", "Kho Báu Huyền Thoại", "Sở hữu {t} vật phẩm Huyền Thoại", AchievementCounter.LegendaryOwned,
                          Top("c_legend", new[] { 1, 3 }, legend), new[] { 20, 50 }),
                        A("c_tree", "tree", "Người Rung Cây", "Rung Cây {t} lần", AchievementCounter.GachaSpins,
                          new[] { 10, 50, 100 }, new[] { 10, 20, 40 }),
                    }),
                // 6.2 Dấu Chân — tổng 530 Ngọc.
                Area("journey", "Dấu Chân", "Những chặng đường bạn đã đi qua", "#FFE36A", "#FF9F2E", "#C25E00", "#A34E00", "Emblem_DauChan", null,
                    new List<AchievementDef>
                    {
                        A("j_grad", "book", "Capy Tốt Nghiệp", "Hoàn thành {t} màn Hướng dẫn", AchievementCounter.TutorialLevelsDone,
                          new[] { 10 }, new[] { 30 }),
                        A("j_games", "play", "Capy Chăm Chỉ", "Chơi {t} ván", AchievementCounter.NormalGamePlayed,
                          new[] { 10, 50, 200 }, new[] { 10, 20, 40 }),
                        A("j_bids", "gavel", "Vua Đấu Giá", "Thắng {t} lượt đấu giá", AchievementCounter.AuctionWon,
                          new[] { 20, 100, 500 }, new[] { 10, 20, 40 }),
                        A("j_relics", "gem", "Thợ Săn Bảo Vật", "Nhận {t} bảo vật", AchievementCounter.RelicGained,
                          new[] { 50, 200, 1000 }, new[] { 10, 20, 40 }),
                        A("j_wins", "trophy", "Capy May Mắn", "Về nhất {t} ván", AchievementCounter.NormalGameWon,
                          new[] { 5, 25, 100 }, new[] { 10, 20, 40 }),
                        A("j_rich", "coins", "Túi Xu Căng Phồng", "Giữ {t} xu cùng lúc trong một ván", AchievementCounter.CoinsHeldMax,
                          new[] { 30 }, new[] { 30 }),
                        A("j_streak", "calendar", "Ngày Nào Cũng Ghé", "Vào game {t} ngày liên tiếp", AchievementCounter.DayStreakBest,
                          new[] { 7, 30 }, new[] { 20, 50 }),
                        A("j_friends", "friends", "Bạn Bè Khắp Nơi", "Kết bạn với {t} người", AchievementCounter.None,
                          new[] { 1, 5, 10 }, new[] { 10, 20, 40 }, lockLabel: "Cần chơi trực tuyến"),
                        A("j_secret", "secret", "Ra Tù Làm Vua", "Về nhất một ván mà bạn từng phải đi tù", AchievementCounter.JailWinner,
                          new[] { 1 }, new[] { 50 }, secret: true),
                    }),
                // 6.3 Vinh Quang — tổng 430 Ngọc, cả khu khoá tới khi có Xếp hạng.
                Area("glory", "Vinh Quang", "Dấu ấn của bạn trên bảng Xếp hạng", "#D6C0FF", "#8C5BEA", "#6B44C2", "#4A2A9A", "Emblem_VinhQuang",
                    "Mở cùng chế độ Xếp hạng",
                    new List<AchievementDef>
                    {
                        A("r_first", "swords", "Ra Trận", "Chơi ván Xếp hạng đầu tiên", AchievementCounter.None, new[] { 1 }, new[] { 20 }, lockLabel: GloryLock),
                        A("r_silver", "shield", "Lên Bạc", "Lần đầu đạt hạng Bạc", AchievementCounter.None, new[] { 1 }, new[] { 20 }, lockLabel: GloryLock),
                        A("r_gold", "shield", "Ánh Vàng", "Lần đầu đạt hạng Vàng", AchievementCounter.None, new[] { 1 }, new[] { 30 }, lockLabel: GloryLock),
                        A("r_plat", "shield", "Bạch Kim Lấp Lánh", "Lần đầu đạt hạng Bạch Kim", AchievementCounter.None, new[] { 1 }, new[] { 40 }, lockLabel: GloryLock),
                        A("r_dia", "gem", "Kim Cương Bất Hoại", "Lần đầu đạt hạng Kim Cương", AchievementCounter.None, new[] { 1 }, new[] { 50 }, lockLabel: GloryLock),
                        A("r_master", "crown", "Đỉnh Cao Capy", "Lần đầu đạt hạng Cao Thủ", AchievementCounter.None, new[] { 1 }, new[] { 100 }, lockLabel: GloryLock),
                        A("r_keep", "flame", "Giữ Vững Phong Độ", "Kết thúc {t} mùa liên tiếp ở hạng Vàng trở lên", AchievementCounter.None, new[] { 3 }, new[] { 50 }, lockLabel: GloryLock),
                        A("r_seasons", "cal2", "Bền Bỉ Như Capy", "Tham gia {t} mùa Xếp hạng", AchievementCounter.None, new[] { 3, 10 }, new[] { 20, 50 }, lockLabel: GloryLock),
                        A("r_top", "trophy", "Bất Bại Ba Ván", "Về nhất {t} ván Xếp hạng liên tiếp", AchievementCounter.None, new[] { 3 }, new[] { 50 }, lockLabel: GloryLock),
                    }),
            };
            cat.ranks = new List<RankDef>();
            for (int i = 0; i < RankFiles.Length; i++)
                cat.ranks.Add(new RankDef { name = RankNames[i], full = Art(RankFiles[i]), ghost = Art(RankFiles[i] + "_Ghost") });
            cat.secretIcon = Icon("secret");

            AssetDatabase.CreateAsset(cat, CatalogPath);
            AssetDatabase.SaveAssets();
            Debug.Log($"[{Who}] Tạo {CatalogPath} theo bàn giao — sửa chữ / mốc / thưởng trong Inspector.");
            return cat;
        }

        private static readonly string[] RankFiles = { "Rank_Dong", "Rank_Bac", "Rank_Vang", "Rank_BachKim", "Rank_KimCuong", "Rank_CaoThu" };
        private static readonly string[] RankNames = { "Đồng", "Bạc", "Vàng", "Bạch Kim", "Kim Cương", "Cao Thủ" };

        private static string H(Color c) => "#" + ColorUtility.ToHtmlStringRGB(c);

        // ============================================================
        //  SCENE
        // ============================================================

        private static void BuildScene(Scene scene, AchievementCatalog catalog)
        {
            // Máy quay chỉ để xoá màn (màn chính tắt hết gốc khi Thành tựu mở chồng lên); UI là Canvas Overlay.
            var camGo = new GameObject("Achievements Camera", typeof(Camera), typeof(AudioListener));
            var cam = camGo.GetComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Hex("#8ED5FF");
            cam.cullingMask = 0;
            SceneManager.MoveGameObjectToScene(camGo, scene);

            var es = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            SceneManager.MoveGameObjectToScene(es, scene);

            var root = UIKit.MakeCanvasRoot("[Canvas_Achievements]", 10);
            root.GetComponent<CanvasScaler>().screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            SceneManager.MoveGameObjectToScene(root.gameObject, scene);

            // Nền BG_SanhMo phủ kín + lớp "đèn chiếu giữa phòng trưng bày" (ngoài vùng an toàn).
            var bg = GS.Dim(root, "Nen", White);
            bg.raycastTarget = false;
            bg.sprite = SB.Art("BG_SanhMo", 2048, false);
            var fit = bg.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fit.aspectRatio = 2560f / 1440f;
            var spot = GS.Dim(root, "DenChieu", White);
            spot.raycastTarget = false;
            spot.sprite = SpotlightOverlay().sprite;

            var frame = SB.Stretch(root, "Khung");
            UIKit.WrapInSafeArea(root, frame.GetSiblingIndex(), 1);   // tránh tai thỏ; nền phía sau vẫn phủ kín

            var view = root.gameObject.AddComponent<AchievementScreen>();
            var so = new SerializedObject(view);
            so.FindProperty("catalog").objectReferenceValue = catalog;
            so.FindProperty("menuScene").stringValue = SceneOrder.MenuSceneName;

            var small = new Sprite[4];
            var big = new Sprite[4];
            for (int i = 0; i < 4; i++)
            {
                big[i] = Medal(i, 116f, 5f, 5f, 0.2f, true).sprite;
                small[i] = Medal(i, 64f, 4f, 4f, 0.18f, false).sprite;
            }

            BuildOverview(frame, so, catalog, small);
            BuildDetail(frame, so, catalog, big);
            var ngocIcon = BuildHeader(frame, so);
            BuildToast(frame, so);
            QuestPopupBuilder.BuildGemFly(root, so, ngocIcon);   // Ngọc bay như pop-up Nhiệm vụ, đích là icon ô Ngọc
            so.ApplyModifiedPropertiesWithoutUndo();

            // Lưu scene ở trạng thái lúc mở màn (Tổng quan). Lúc chạy AchievementScreen vẫn tự ẩn / điền lại.
            CB.HideRef(so, "detailRoot");
            CB.HideRef(so, "toast");
            CB.HideRef(so, "cardTemplate");
        }

        // ============================================================
        //  THANH TRÊN (HANDOFF 3.1)
        // ============================================================

        /// <summary>←, tiêu đề, ô "Đã đạt", ô Ngọc. Trả về icon Ngọc (đích Ngọc bay).</summary>
        private static RectTransform BuildHeader(RectTransform frame, SerializedObject so)
        {
            var row = SB.Hug(frame, "Hang", 40, 28, 92, Vector2.up, null, 0, 0, 0, 0, 28);

            var back = SB.HBox(row, "NutQuayLai", 92, 92);
            var backBg = Place(back, CB.BackButton92(), "Bg", raycast: true);
            var backBtn = Undo.AddComponent<Button>(back.gameObject);
            backBtn.targetGraphic = backBg;
            so.FindProperty("backButton").objectReferenceValue = backBtn;

            var title = SB.HText(row, "TieuDe", "Thành tựu", 64, true, White, GS.NavyOutline);
            so.FindProperty("pageTitle").objectReferenceValue = title;

            // Ô "Đã đạt" 360×58: chữ 24 · thanh 16 vàng (co giãn) · "7/27" 28 #FFD54A.
            var box = SB.HBox(row, "DaDat", 360, 58);
            Place(box, CB.NavyBox58(), "Bg");
            var inner = GS.Box(box, "NoiDung", 0, 0, 360, 58);
            var hl = Undo.AddComponent<HorizontalLayoutGroup>(inner.gameObject);
            hl.padding = new RectOffset(24, 24, 0, 0);
            hl.spacing = 14;
            hl.childAlignment = TextAnchor.MiddleLeft;
            hl.childControlWidth = hl.childControlHeight = true;
            hl.childForceExpandWidth = hl.childForceExpandHeight = false;
            SB.HText(inner, "Chu", "Đã đạt", 24, false, White, null);
            var track = SB.HBox(inner, "Thanh", 40, 16);
            var le = track.GetComponent<LayoutElement>();
            le.preferredWidth = -1f;
            le.flexibleWidth = 1f;
            Place(track, Bake("CharTrack", 28, 16, Slice.Horizontal, RR(0, 0, 28, 16, 8, Solid("#FFFFFF", 0.18f))), "Bg");
            so.FindProperty("doneFill").objectReferenceValue =
                Fill(track, "Day", Bake("AchTrackGold16", 28, 16, Slice.Horizontal, RR(0, 0, 28, 16, 8, V("#FFE680", "#F2B92E")))).rectTransform;
            so.FindProperty("doneText").objectReferenceValue = SB.HText(inner, "So", "0/27", 28, true, Hex("#FFD54A"), null);

            // Ô Ngọc 248×58 sát mép phải: icon 44 gọn trong ô ở (8, 7) như hộp thư — trước chờm ra (−4, −6) cỡ 62, user báo lệch 30/11/2026; số 29 trắng.
            var ngoc = GS.Box(frame, "O_Ngoc", 1880 - 248, 28 + (92 - 58) * 0.5f, 248, 58);
            CB.AnchorX(ngoc, 1f);
            Place(ngoc, CB.NavyBox58(), "Bg");
            var icon = GS.IconImage(ngoc, "Icon", 8, 7, 44, 44, SB.Icon("Icon_Ngoc"));
            var irt = icon.rectTransform;
            irt.pivot = new Vector2(0.5f, 0.5f);   // nảy quanh tâm
            irt.anchoredPosition = new Vector2(8f + 22f, -(7f + 22f));
            so.FindProperty("ngocText").objectReferenceValue =
                GS.FText(ngoc, "So", 60, 0, 248 - 60 - 16, 58, 29, true, White, TextAlignmentOptions.Center, null, "0");

            return irt;
        }

        // ============================================================
        //  TỔNG QUAN: 3 THẺ KHU VỰC (HANDOFF 3.2)
        // ============================================================

        private static void BuildOverview(RectTransform frame, SerializedObject so, AchievementCatalog catalog, Sprite[] small)
        {
            var ov = GS.Box(frame, "TongQuan", 40, 160, 1840, 880);
            CB.AnchorX(ov, 0.5f);
            so.FindProperty("overviewRoot").objectReferenceValue = ov.gameObject;

            const float w = (1840f - 2f * 60f) / 3f, h = 880f;
            var cards = so.FindProperty("areaCards");
            cards.arraySize = catalog.areas.Count;
            var ringTrack = Bake("AchRing_Track", 190, 190, Slice.None, Circle(15, 15, 160, null, Solid("#E1E9F2"), 18, Align.Center));
            var lockIcon = Stroke("AchLock22", 22, 2.6f, "#FFFFFF", LockPath);

            for (int i = 0; i < catalog.areas.Count; i++)
            {
                var area = catalog.areas[i];
                string c1 = H(area.light), c2 = H(area.main), c3 = H(area.dark);
                var rt = GS.Box(ov, "The_" + area.id, i * (w + 60f), 0, w, h);
                var card = Undo.AddComponent<AreaCard>(rt.gameObject);

                var bg = Place(rt, Bake($"AchAreaCard_{area.id}", 108, h, Slice.Horizontal,
                    RR(0, 0, 108, h, 48, G(0f, c1, 1f, 0.38f, "#FFFDF6", 1f, 1f, "#F5EFE8", 1f), Solid(c3), 5, Align.Inside,
                       Drop(c3, 1f, 0, 10, 0), Drop("#0A142E", 0.35f, 0, 18, 30))), "Bg", raycast: true);
                card.button = Undo.AddComponent<Button>(rt.gameObject);
                card.button.targetGraphic = bg;

                // Đèn chiếu trên huy hiệu: elip trắng mờ 520×420, top −60, cắt theo khung thẻ.
                var clip = GS.Box(rt, "Cat", 5, 5, w - 10, h - 10);
                Undo.AddComponent<RectMask2D>(clip.gameObject);
                var glow = Undo.AddComponent<Image>(GS.Box(clip, "DenChieu", (w - 520f) * 0.5f - 5f, -65, 520, 420).gameObject);
                Apply(glow, BakeRadial("RadialGlow"));
                glow.color = new Color(1f, 1f, 1f, 0.95f);
                glow.raycastTarget = false;

                // Huy hiệu 260 + bóng đặc 0 12 0 c3 + bóng mờ 0 18 18 navy 25%.
                Emblem(rt, area, (w - 260f) * 0.5f, 40, 260, area.dark, 1f, 12f, true);

                var ribbon = GS.Box(rt, "BangTen", 40, 318, w - 80, 84);
                Place(ribbon, Bake($"AchRibbon_{area.id}", 56, 84, Slice.Horizontal,
                    RR(0, 0, 56, 84, 22, V(c2, c3), null, 0, Align.Inside, Drop("#0A142E", 0.25f, 0, 6, 0))), "Bg");
                var nameT = GS.FText(ribbon, "Ten", 0, 0, w - 80, 84, 46, true, White, TextAlignmentOptions.Center, GS.NavyOutline, area.name);
                nameT.enableWordWrapping = false;

                GS.FText(rt, "DongPhu", 30, 414, w - 60, 40, 23, false, SubInk, TextAlignmentOptions.Top, null, area.subtitle);

                // Vòng tiến độ 190: bán kính 80, nét 18, bắt đầu 12 giờ, chiều kim đồng hồ, đầu tròn.
                var ring = GS.Box(rt, "Vong", (w - 190f) * 0.5f, 480, 190, 190);
                Place(ring, ringTrack, "Nen");
                var fill = Place(ring, Bake($"AchRing_{area.id}", 190, 190, Slice.None, Circle(15, 15, 160, null, Solid(c2), 18, Align.Center)), "DaDat");
                fill.type = Image.Type.Filled;
                fill.fillMethod = Image.FillMethod.Radial360;
                fill.fillOrigin = (int)Image.Origin360.Top;
                fill.fillClockwise = true;
                fill.fillAmount = 0.33f;
                card.ringFill = fill;
                var cap = Bake($"AchRingCap_{area.id}", 18, 18, Slice.None, Circle(0, 0, 18, Solid(c2)));
                var startCap = GS.Box(ring, "DauDau", 95 - 9, 15 - 9, 18, 18);
                Place(startCap, cap, "Bg");
                card.ringStartCap = startCap.gameObject;
                var pivot = GS.Box(ring, "XoayCuoi", 95, 95, 0, 0);
                pivot.pivot = new Vector2(0.5f, 0.5f);
                pivot.anchoredPosition = new Vector2(95f, -95f);
                Place(GS.Box(pivot, "DauCuoi", -9, -89, 18, 18), cap, "Bg");
                card.ringEndPivot = pivot;

                // Giữa vòng: "3" 60 navy liền "/9" 36 (một dòng), dưới là "đã đạt" 22.
                var num = SB.Hug(ring, "So", 95, 22, 92, new Vector2(0.5f, 1f), null, 0, 0, 0, 0, 0);
                num.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.LowerCenter;
                card.doneText = SB.HText(num, "DaDat", "3", 60, true, Navy, null);
                card.totalText = SB.HText(num, "Tong", "/9", 36, true, Muted, null);
                var under = GS.FText(ring, "Chu", 0, 112, 190, 36, 22, false, Muted, TextAlignmentOptions.Top, null, "đã đạt");
                under.enableWordWrapping = false;

                // Huy chương gần đây: tối đa 3 huy chương Ø64 cách 14, căn giữa, icon trắng 34.
                var recent = SB.Hug(rt, "GanDay", w * 0.5f, 700, 64, new Vector2(0.5f, 1f), null, 0, 0, 0, 0, 14);
                card.medalSprites = small;
                card.recentSlots = new GameObject[3];
                card.recentMedals = new Image[3];
                card.recentIcons = new Image[3];
                for (int m = 0; m < 3; m++)
                {
                    var slot = SB.HBox(recent, $"HuyChuong_{m + 1}", 64, 64);
                    card.recentSlots[m] = slot.gameObject;
                    card.recentMedals[m] = Place(slot, MedalBaked(small, m == 0 ? 3 : m, 64f), "Bg");
                    card.recentIcons[m] = GS.IconImage(card.recentMedals[m].rectTransform, "Icon", 0, 0, 34, 34, Icon("capy"));
                    CenterIn(card.recentIcons[m].rectTransform, 34);
                }
                card.footText = GS.FText(rt, "ChanThe", 0, 782, w, 36, 20, false, Muted, TextAlignmentOptions.Top, null, "Chưa có huy chương nào");

                // Pill "N chờ nhận" góc trên-phải, nhịp phóng 1 ↔ 1,06.
                var ready = SB.Hug(rt, "ChoNhan", w - 22, 22, 44, new Vector2(1f, 1f),
                    Bake("AchReadyPill44", 56, 44, Slice.Horizontal,
                         RR(0, 0, 56, 44, 22, V("#FF8FA3", "#E5485F"), Solid("#FFFFFF"), 3, Align.Inside, Drop("#0A142E", 0.3f, 0, 4, 0))),
                    16, 16, 0, 0, 0);
                card.readyText = SB.HText(ready, "Chu", "1 chờ nhận", 21, true, White, null);
                Undo.AddComponent<PulseScale>(ready.gameObject);
                card.readyPill = ready.gameObject;

                // Pill khoá góc trên-trái (khu có lockLabel — Vinh Quang).
                var lockPill = SB.Hug(rt, "Khoa", 22, 22, 44, Vector2.up,
                    Bake("AchLockPill44", 56, 44, Slice.Horizontal, RR(0, 0, 56, 44, 22, Solid("#1E3A5F", 0.92f), Solid("#B58CFF"), 2)),
                    10, 16, 0, 0, 6);
                SB.HIcon(lockPill, "Icon", lockIcon, 22);
                SB.HText(lockPill, "Chu", string.IsNullOrEmpty(area.lockLabel) ? "Mở cùng chế độ Xếp hạng" : area.lockLabel, 19, false, White, null);
                card.lockPill = lockPill.gameObject;
                lockPill.gameObject.SetActive(area.IsLocked);
                ready.gameObject.SetActive(false);

                EditorUtility.SetDirty(card);
                cards.GetArrayElementAtIndex(i).objectReferenceValue = card;
            }
        }

        // ============================================================
        //  CHI TIẾT (HANDOFF 3.3, 3.4)
        // ============================================================

        private static void BuildDetail(RectTransform frame, SerializedObject so, AchievementCatalog catalog, Sprite[] big)
        {
            var detail = SB.Stretch(frame, "ChiTiet");
            so.FindProperty("detailRoot").objectReferenceValue = detail.gameObject;

            // ---------- Thanh chọn khu bên trái: 3 ô 380×150 cách 18 ----------
            var rail = GS.Box(detail, "CotKhu", 40, 150, 380, 486);
            var off = Bake("AchRailOff", 76, 150, Slice.Horizontal,
                RR(0, 0, 76, 150, 32, V("#FFFFFF", "#F5EFE8"), Solid("#A9BCD0", 0.8f), 4, Align.Inside, Drop("#1E3A5F", 0.25f, 0, 6, 0)));
            var badge = Bake("AchBadge38", 38, 38, Slice.None, Circle(0, 0, 38, V("#FF8FA3", "#E5485F"), Solid("#FFFFFF"), 3));
            var tabs = so.FindProperty("areaTabs");
            tabs.arraySize = catalog.areas.Count;
            for (int i = 0; i < catalog.areas.Count; i++)
            {
                var area = catalog.areas[i];
                var tabRt = GS.Box(rail, "Khu_" + area.id, 0, i * 168f, 380, 150);
                var tab = Undo.AddComponent<AreaTab>(tabRt.gameObject);
                tab.body = GS.Box(tabRt, "Than", 0, 0, 380, 150);
                var on = Bake($"AchRailOn_{area.id}", 76, 150, Slice.Horizontal,
                    RR(0, 0, 76, 150, 32, V(H(area.light), "#FFFFFF"), Solid(H(area.dark)), 5, Align.Inside, Drop(H(area.dark), 1f, 0, 7, 0)));
                tab.background = Place(tab.body, off, "Bg", raycast: true);
                tab.activeSprite = on.sprite;
                tab.inactiveSprite = off.sprite;
                tab.button = Undo.AddComponent<Button>(tabRt.gameObject);
                tab.button.targetGraphic = tab.background;

                Emblem(tab.body, area, 22, 21, 108, Hex("#0A142E"), 0.2f, 5f, false);
                tab.nameText = GS.FText(tab.body, "Ten", 148, 30, 214, 56, 34, true, Navy, TextAlignmentOptions.MidlineLeft, null, area.name);
                tab.nameText.enableWordWrapping = false;
                tab.activeNameColor = area.ink;
                tab.inactiveNameColor = Navy;
                tab.doneText = GS.FText(tab.body, "DaDat", 148, 78, 214, 34, 20, false, Muted, TextAlignmentOptions.MidlineLeft, null, "0/9 đã đạt");
                tab.doneText.enableWordWrapping = false;

                var b = GS.Box(tab.body, "SoDo", 380 - 38 + 8, -10, 38, 38);
                Place(b, badge, "Bg");
                tab.badgeText = GS.FText(b, "So", 0, 0, 38, 38, 20, true, White, TextAlignmentOptions.Center, null, "1");
                tab.badge = b.gameObject;
                b.gameObject.SetActive(false);

                EditorUtility.SetDirty(tab);
                tabs.GetArrayElementAtIndex(i).objectReferenceValue = tab;
            }

            // ---------- Khung nội dung (450, 150) 1430×890, bám mép phải ----------
            var panel = GS.Box(detail, "NoiDung", 450, 150, 1430, 890);
            CB.AnchorX(panel, 1f);
            Place(panel, Bake("AchDetailPanel", 96, 890, Slice.Horizontal,
                RR(0, 0, 96, 890, 40, V("#FFFFFF", "#FFF9EF", "#F5EFE8"), Solid("#A9BCD0", 0.7f), 4, Align.Inside, Drop("#1E3A5F", 0.22f, 0, 8, 0))), "Nen");

            BuildBanner(panel, so, catalog);
            BuildGrid(panel, so, catalog, big);
        }

        /// <summary>Băng đầu khu (20, 20) 1382×172: huy hiệu 144 · cột chữ 520 · (thang hạng | NHẬN TẤT CẢ).</summary>
        private static void BuildBanner(RectTransform panel, SerializedObject so, AchievementCatalog catalog)
        {
            const float bw = 1382f, bh = 172f;
            var banner = GS.Box(panel, "BangDau", 20, 20, bw, bh);
            var sprites = new Sprite[catalog.areas.Count];
            var shadows = new Sprite[catalog.areas.Count];
            for (int i = 0; i < catalog.areas.Count; i++)
            {
                var area = catalog.areas[i];
                sprites[i] = BannerBackground(area, bw, bh).sprite;
                shadows[i] = Silhouette(area, false).sprite;
            }
            var bg = GS.IconImage(banner, "Nen", 0, 0, bw, bh, sprites[0]);
            bg.preserveAspect = false;
            so.FindProperty("bannerBackground").objectReferenceValue = bg;
            SetArray(so.FindProperty("bannerSprites"), sprites);
            SetArray(so.FindProperty("bannerShadowSprites"), shadows);

            // Huy hiệu 144 + bóng đặc 6 navy 25%.
            var shadow = GS.IconImage(banner, "BongHuyHieu", 22, (bh - 144f) * 0.5f + 6f, 144, 144, shadows[0]);
            shadow.color = Hex("#0A142E", 0.25f);
            so.FindProperty("bannerEmblemShadow").objectReferenceValue = shadow;
            so.FindProperty("bannerEmblem").objectReferenceValue =
                GS.IconImage(banner, "HuyHieu", 22, (bh - 144f) * 0.5f, 144, 144, catalog.areas[0].emblem);

            // Cột chữ ở x 188 rộng 520: tên 50 · dòng phụ 22 · thanh 300×18 + "3/9 đã đạt · 6/21 bậc".
            const float cx = 22f + 144f + 22f;
            var nameT = GS.FText(banner, "Ten", cx, 8, 520, 80, 50, true, White, TextAlignmentOptions.MidlineLeft, GS.NavyOutline, "Sưu Tầm");
            nameT.enableWordWrapping = false;
            so.FindProperty("bannerName").objectReferenceValue = nameT;
            var sub = GS.FText(banner, "DongPhu", cx, 78, 520, 36, 22, false, new Color(1f, 1f, 1f, 0.95f), TextAlignmentOptions.MidlineLeft, null, "");
            sub.enableWordWrapping = false;
            so.FindProperty("bannerSub").objectReferenceValue = sub;
            var track = GS.Box(banner, "Thanh", cx, 127, 300, 18);
            Place(track, Bake("AchBannerTrack", 30, 18, Slice.Horizontal, RR(0, 0, 30, 18, 9, Solid("#FFFFFF", 0.35f))), "Bg");
            so.FindProperty("bannerFill").objectReferenceValue =
                Fill(track, "Day", Bake("AchBannerFill", 30, 18, Slice.Horizontal, RR(0, 0, 30, 18, 9, Solid("#FFFFFF")))).rectTransform;
            var sum = GS.FText(banner, "TomTat", cx + 312f, 118, 320, 36, 22, true, White, TextAlignmentOptions.MidlineLeft, null, "0/9 đã đạt · 0/21 bậc");
            sum.enableWordWrapping = false;
            so.FindProperty("bannerSummary").objectReferenceValue = sum;

            // Thang 6 khiên (Vinh Quang): ô 92 cách 10, căn đáy, lề phải 10 → khối 602×115 giữa băng.
            const float lw = 6f * 92f + 5f * 10f, lh = 84f + 4f + 27f;
            var ladder = GS.Box(banner, "ThangHang", bw - 22f - 10f - lw, (bh - lh) * 0.5f, lw, lh);
            so.FindProperty("ladderRoot").objectReferenceValue = ladder.gameObject;
            var imgs = so.FindProperty("rankImages");
            var shads = so.FindProperty("rankShadows");
            var glows = so.FindProperty("rankGlows");
            var names = so.FindProperty("rankNames");
            imgs.arraySize = shads.arraySize = glows.arraySize = names.arraySize = 6;
            for (int i = 0; i < 6; i++)
            {
                var r = i < catalog.ranks.Count ? catalog.ranks[i] : null;
                var cell = GS.Box(ladder, $"Hang_{i + 1}", i * 102f, 0, 92, lh);
                var glow = Undo.AddComponent<Image>(GS.Box(cell, "QuangSang", -14, -18, 120, 120).gameObject);
                Apply(glow, BakeRadial("RadialGlow"));
                glow.color = new Color(1f, 240f / 255f, 170f / 255f, 0.95f);
                glow.raycastTarget = false;
                var sh = GS.IconImage(cell, "Bong", 4, 4, 84, 84, r?.full);
                sh.color = Hex("#0A142E", 0.25f);
                CenterPivot(sh.rectTransform);
                var img = GS.IconImage(cell, "Khien", 4, 0, 84, 84, r?.ghost);
                CenterPivot(img.rectTransform);
                var nm = GS.FText(cell, "Ten", -6, 88, 104, 28, 17, true, White, TextAlignmentOptions.Top, null, r != null ? r.name : "");
                nm.enableWordWrapping = false;
                imgs.GetArrayElementAtIndex(i).objectReferenceValue = img;
                shads.GetArrayElementAtIndex(i).objectReferenceValue = sh;
                glows.GetArrayElementAtIndex(i).objectReferenceValue = glow.gameObject;
                names.GetArrayElementAtIndex(i).objectReferenceValue = nm;
                glow.gameObject.SetActive(false);
                sh.gameObject.SetActive(false);
            }
            ladder.gameObject.SetActive(false);

            // NHẬN TẤT CẢ 250×72 bo 26, Green viền 4 #2F9C6C bóng đặc 7 — chỉ khi ≥ 2 thành tựu chờ nhận.
            var all = SB.BigButton(banner, "NhanTatCa", bw - 22f - 10f - 250f, (bh - 72f) * 0.5f, 250, 72, GreenButton("AchBtn_Green72", 72, 26, 4, 7), 0, out var content);
            SB.HText(content, "Chu", "NHẬN TẤT CẢ", 28, true, White, GS.NavyOutline);
            so.FindProperty("claimAllButton").objectReferenceValue = all;
            all.gameObject.SetActive(false);
        }

        /// <summary>Lưới (20, 210) 1382×652: 3 cột cách 16, cuộn dọc, thẻ 450×208.</summary>
        private static void BuildGrid(RectTransform panel, SerializedObject so, AchievementCatalog catalog, Sprite[] big)
        {
            var scroll = GS.Box(panel, "Luoi", 20, 210, 1382, 652);
            var hit = Undo.AddComponent<Image>(scroll.gameObject);
            hit.color = new Color(1f, 1f, 1f, 0f);
            Undo.AddComponent<RectMask2D>(scroll.gameObject);
            var sr = Undo.AddComponent<ScrollRect>(scroll.gameObject);
            sr.horizontal = false;
            sr.movementType = ScrollRect.MovementType.Clamped;
            var content = GS.Box(scroll, "LuoiThe", 0, 0, 1382, 652);
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.offsetMin = new Vector2(0f, content.offsetMin.y);
            content.offsetMax = new Vector2(0f, content.offsetMax.y);
            var gl = Undo.AddComponent<GridLayoutGroup>(content.gameObject);
            gl.cellSize = new Vector2(CardW, CardH);
            gl.spacing = new Vector2(16f, 16f);
            gl.padding = new RectOffset(0, 0, 0, 6);   // bóng đặc 5 của hàng cuối
            gl.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            gl.constraintCount = 3;
            Undo.AddComponent<ContentSizeFitter>(content.gameObject).verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            sr.viewport = scroll;
            sr.content = content;
            so.FindProperty("gridScroll").objectReferenceValue = sr;
            so.FindProperty("grid").objectReferenceValue = content;
            so.FindProperty("cardTemplate").objectReferenceValue = BuildCard(content, catalog, big);
        }

        private const float CardW = 450f, CardH = 208f;

        private static AchievementCard BuildCard(RectTransform content, AchievementCatalog catalog, Sprite[] big)
        {
            const float w = CardW, h = CardH, tx = 152f, right = 18f;
            var rt = GS.Box(content, "TheMau", 0, 0, w, h);
            var card = Undo.AddComponent<AchievementCard>(rt.gameObject);
            card.group = Undo.AddComponent<CanvasGroup>(rt.gameObject);

            var normal = Bake("AchCard_Normal", 68, h, Slice.Horizontal,
                RR(0, 0, 68, h, 28, Solid("#FFFFFF"), Solid("#DCE5EF"), 2, Align.Inside, Drop("#1E3A5F", 0.10f, 0, 5, 0)));
            var claim = Bake("AchCard_Claim", 68, h, Slice.Horizontal,
                RR(0, 0, 68, h, 28, V("#F2FCF7", "#FFFFFF"), Solid("#4FC896"), 3, Align.Inside, Drop("#2F9C6C", 0.30f, 0, 5, 0)));
            var done = Bake("AchCard_Complete", 68, h, Slice.Horizontal,
                RR(0, 0, 68, h, 28, V("#FFF8DC", "#FFFFFF"), Solid("#F2B92E"), 3, Align.Inside, Drop("#A87A1C", 0.30f, 0, 5, 0)));
            card.background = Place(rt, normal, "Nen");
            card.normalBackground = normal.sprite;
            card.claimBackground = claim.sprite;
            card.completeBackground = done.sprite;

            // Huy chương (22, 20) Ø116 — ảnh cùng lề nên đổi sprite không phải căn lại; icon trắng 54 giữa.
            var medalBox = GS.Box(rt, "HuyChuong", 22, 20, 116, 116);
            card.medal = Place(medalBox, MedalBaked(big, 0, 116f), "Bg");
            card.medalSprites = big;
            card.icon = GS.IconImage(medalBox, "Icon", 31, 31, 54, 54, Icon("capy"));

            // Hạt bậc: ô vuông 16 xoay 45°, bo 3, cách 8, căn giữa dưới huy chương (top 146).
            var pipsRow = SB.Hug(rt, "HatBac", 80, 143, 22, new Vector2(0.5f, 1f), null, 0, 0, 0, 0, 8);
            card.pips = new Image[3];
            for (int i = 0; i < 3; i++)
            {
                var p = SB.HBox(pipsRow, $"Hat_{i + 1}", 16, 16);
                var img = Undo.AddComponent<Image>(p.gameObject);
                img.raycastTarget = false;
                p.localEulerAngles = new Vector3(0f, 0f, 45f);
                card.pips[i] = img;
            }
            card.pipSprites = new Sprite[4];
            card.pipSprites[0] = Bake("AchPip_0", 16, 16, Slice.None, RR(0, 0, 16, 16, 3, Solid("#E1E9F2"), Solid("#B9C6D3"), 2)).sprite;
            for (int l = 1; l < 4; l++)
                card.pipSprites[l] = Bake($"AchPip_{l}", 16, 16, Slice.None, RR(0, 0, 16, 16, 3, Solid(MedalColors[l][1]), Solid(MedalColors[l][2]), 2)).sprite;
            foreach (var p in card.pips) p.sprite = card.pipSprites[0];

            // Chữ: tên 24 (một dòng, "…") · mô tả 18 tối đa 2 dòng (cách dòng 1,35) · thanh 14 + "12/50" 18.
            card.nameText = GS.FText(rt, "Ten", tx, 14, w - tx - right, 40, 24, true, Navy, TextAlignmentOptions.MidlineLeft, null, "Thành tựu");
            card.nameText.enableWordWrapping = false;
            card.nameText.overflowMode = TextOverflowModes.Ellipsis;
            card.descText = GS.FText(rt, "MoTa", tx, 50, w - tx - right, 60, 18, false, SubInk, TextAlignmentOptions.TopLeft, null, "Mô tả");
            card.descText.lineSpacing = -25f;   // Baloo 2 cao dòng 1,6 em → 1,35 như mockup
            card.descText.overflowMode = TextOverflowModes.Ellipsis;

            const float barW = 190f;
            var track = GS.Box(rt, "Thanh", tx, 110, barW, 14);
            Place(track, Bake("AchCardTrack", 26, 14, Slice.Horizontal, RR(0, 0, 26, 14, 7, Solid("#DCE5EF"))), "Bg");
            var yellow = Bake("AchCardFill_Yellow", 26, 14, Slice.Horizontal, RR(0, 0, 26, 14, 7, V("#FFD54A", "#FF9F2E")));
            var green = Bake("AchCardFill_Green", 26, 14, Slice.Horizontal, RR(0, 0, 26, 14, 7, V("#7EE0B5", "#4FC896")));
            card.barFillImage = Fill(track, "Day", yellow);
            card.barFill = card.barFillImage.rectTransform;
            card.barYellow = yellow.sprite;
            card.barGreen = green.sprite;
            card.progressText = GS.FText(rt, "TienDo", tx + barW + 10f, 102, w - tx - barW - 10f - right, 30, 18, true, SubInk,
                                         TextAlignmentOptions.MidlineLeft, null, "0/1");
            card.progressText.enableWordWrapping = false;

            // Thưởng (152, 146): Ngọc 34 + "+20" tím 22 = thưởng bậc kế tiếp; ẩn khi đã xong hết.
            var reward = SB.Hug(rt, "Thuong", tx, 146, 34, Vector2.up, null, 0, 0, 0, 0, 2);
            SB.HIcon(reward, "Icon", SB.Icon("Icon_Ngoc"), 34);
            card.rewardText = SB.HText(reward, "So", "+10", 22, true, Purple, null);
            card.rewardGroup = reward.gameObject;

            // Góc dưới-phải: NHẬN 120×48 (nhịp phóng) / ✓ HOÀN THÀNH / pill khoá.
            card.claimButton = SB.BigButton(rt, "NutNhan", w - 16f - 120f, h - 16f - 48f, 120, 48, GreenButton("AchBtn_Green48", 48, 16, 3, 4), 0, out var cc);
            SB.HText(cc, "Chu", "NHẬN", 22, true, White, GS.NavyOutline);
            CenterPivot((RectTransform)card.claimButton.transform);
            Undo.AddComponent<PulseScale>(card.claimButton.gameObject);

            var donePill = SB.Hug(rt, "HoanThanh", w - 16f, h - 20f - 38f, 38, new Vector2(1f, 1f),
                Bake("AchDonePill38", 50, 38, Slice.Horizontal, RR(0, 0, 50, 38, 19, V("#FFE680", "#F2B92E"), Solid("#B98500"), 2)),
                14, 14, 0, 0, 4);
            SB.HIcon(donePill, "Tich", Stroke("AchDoneCheck18", 18, 3.6f, "#5A3B00", "M5 12l5 5 9-10"), 18);
            SB.HText(donePill, "Chu", "HOÀN THÀNH", 18, true, Hex("#5A3B00"), null);
            card.completePill = donePill.gameObject;

            var lockPill = SB.Hug(rt, "Khoa", w - 16f, h - 20f - 36f, 36, new Vector2(1f, 1f),
                Bake("AchLockPill36", 48, 36, Slice.Horizontal, RR(0, 0, 48, 36, 18, Solid("#1E3A5F", 0.9f))),
                8, 12, 0, 0, 6);
            SB.HIcon(lockPill, "Icon", Stroke("AchLock18", 18, 2.6f, "#FFFFFF", LockPath), 18);
            card.lockText = SB.HText(lockPill, "Chu", "Mở cùng Xếp hạng", 16, false, White, null);
            card.lockPill = lockPill.gameObject;

            card.claimButton.gameObject.SetActive(false);
            donePill.gameObject.SetActive(false);
            lockPill.gameObject.SetActive(false);
            EditorUtility.SetDirty(card);
            rt.gameObject.SetActive(false);
            return card;
        }

        // ============================================================
        //  THÔNG BÁO NHANH (HANDOFF 3.5)
        // ============================================================

        private static void BuildToast(RectTransform frame, SerializedObject so)
        {
            var box = GS.Box(frame, "ThongBao", 610, 132, 700, 68);
            CB.AnchorX(box, 0.5f);
            Place(box, Bake("AchToast", 76, 68, Slice.Horizontal, RR(0, 0, 76, 68, 34, Solid("#1E3A5F", 0.95f), Solid("#FFD54A"), 3)), "Bg");
            var t = GS.FText(box, "Chu", 24, 0, 652, 68, 26, true, White, TextAlignmentOptions.Center, null, "");
            t.enableAutoSizing = true;
            t.fontSizeMin = 18;
            t.fontSizeMax = 26;
            so.FindProperty("toast").objectReferenceValue = box.gameObject;
            so.FindProperty("toastText").objectReferenceValue = t;
        }

        // ============================================================
        //  HÌNH
        // ============================================================

        private static Image Fill(RectTransform track, string name, Baked b)
        {
            var rt = GS.Box(track, name, 0, 0, 10, 10);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = new Vector2(0.3f, 1f);
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            var img = Undo.AddComponent<Image>(rt.gameObject);
            Apply(img, b);
            img.raycastTarget = false;
            return img;
        }

        private static Baked GreenButton(string name, float h, float r, float strokeW, float shadowY)
        {
            float w = r * 2f + 12f;
            return Bake(name, w, h, Slice.Horizontal,
                        RR(0, 0, w, h, r, V("#C4F5DF", 0f, "#7EE0B5", 0.5f, "#4FC896", 1f), Solid("#2F9C6C"), strokeW, Align.Inside,
                           Drop("#2F9C6C", 1f, 0, shadowY, 0)));
        }

        /// <summary>Đổi pivot sang giữa mà giữ nguyên chỗ (phóng / xoay quanh tâm).</summary>
        private static void CenterPivot(RectTransform rt)
        {
            var size = rt.sizeDelta;
            var delta = (new Vector2(0.5f, 0.5f) - rt.pivot) * size;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition += delta;
        }

        /// <summary>Đặt một ô cỡ <paramref name="size"/> vào giữa cha.</summary>
        private static void CenterIn(RectTransform rt, float size)
        {
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(size, size);
        }

        private static void SetArray(SerializedProperty p, Sprite[] values)
        {
            p.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        }

        /// <summary>
        /// Huy hiệu khu vực + bóng đặc (bóng hình huy hiệu, màu <paramref name="shadowColor"/>, lệch <paramref name="shadowY"/>);
        /// <paramref name="blurred"/> = thêm bóng mờ 0 18 18 navy 25% (thẻ Tổng quan). Ảnh đã có viền tròn riêng.
        /// </summary>
        private static void Emblem(RectTransform parent, AchievementAreaDef area, float x, float y, float size, Color shadowColor,
                                   float shadowA, float shadowY, bool blurred)
        {
            if (blurred)
            {
                const float m = BlurMargin / 256f;   // ảnh bóng mờ có thêm lề cho phần nhoè
                float s = size * (1f + 2f * m);
                var soft = GS.IconImage(parent, "BongMo", x - size * m, y + 18f - size * m, s, s, Silhouette(area, true).sprite);
                soft.color = Hex("#0A142E", 0.25f);
            }
            var hard = GS.IconImage(parent, "BongHuyHieu", x, y + shadowY, size, size, Silhouette(area, false).sprite);
            var c = shadowColor;
            c.a = shadowA;
            hard.color = c;
            GS.IconImage(parent, "HuyHieu", x, y, size, size, area.emblem);
        }

        private const int BlurMargin = 24;

        /// <summary>
        /// Bóng hình huy hiệu: trắng, giữ alpha của ảnh (nhuộm bằng Image.color). Bản mờ thêm lề 24 và nhoè 3 lượt
        /// hộp ≈ Gauss σ 9 ở cỡ 260 (CSS drop-shadow 0 18 18).
        /// </summary>
        private static Baked Silhouette(AchievementAreaDef area, bool blurred)
        {
            if (area.emblem == null) return new Baked { sprite = null, pad = Vector4.zero, slice = Slice.None };
            string src = AssetDatabase.GetAssetPath(area.emblem);
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            tex.LoadImage(File.ReadAllBytes(src));
            const int n = 256;
            int m = blurred ? BlurMargin : 0, size = n + 2 * m;
            var a = new float[size * size];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                    a[(y + m) * size + x + m] = tex.GetPixelBilinear((x + 0.5f) / n, (y + 0.5f) / n).a;
            Object.DestroyImmediate(tex);
            if (blurred) for (int pass = 0; pass < 3; pass++) BoxBlur(a, size, 5);

            // Băm theo NỘI DUNG ảnh nguồn, không theo giờ sửa file: giờ sửa đổi theo mỗi lần git checkout nên mỗi máy ra một băm khác.
            string key = $"sil|{AssetDatabase.AssetPathToGUID(src)}|{Hash128.Compute(File.ReadAllBytes(src))}|{blurred}";
            return BakePixels($"AchEmblem{(blurred ? "Blur" : "Sil")}_{area.id}", size, size, key,
                              (x, y) => new Color(1f, 1f, 1f, a[y * size + x]));
        }

        private static void BoxBlur(float[] a, int size, int r)
        {
            var tmp = new float[a.Length];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float s = 0f; int c = 0;
                    for (int k = -r; k <= r; k++) { int xx = x + k; if (xx < 0 || xx >= size) continue; s += a[y * size + xx]; c++; }
                    tmp[y * size + x] = s / c;
                }
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float s = 0f; int c = 0;
                    for (int k = -r; k <= r; k++) { int yy = y + k; if (yy < 0 || yy >= size) continue; s += tmp[yy * size + x]; c++; }
                    a[y * size + x] = s / c;
                }
        }

        /// <summary>Lớp phủ radial: tâm (50%, 38%), bán kính 70% × 60%, rgba(255,240,190,.18) → rgba(14,28,58,.55) ở 75%.</summary>
        private static Baked SpotlightOverlay()
        {
            const int tw = 480, th = 270;
            var inner = new Color(1f, 240f / 255f, 190f / 255f, 0.18f);
            var outer = new Color(14f / 255f, 28f / 255f, 58f / 255f, 0.55f);
            return BakePixels("AchSpotlight", tw, th, "spot|v1", (x, y) =>
            {
                float u = (x + 0.5f) / tw, v = 1f - (y + 0.5f) / th;   // v từ trên xuống
                float dx = (u - 0.5f) / 0.7f, dy = (v - 0.38f) / 0.6f;
                float t = Mathf.Clamp01(Mathf.Sqrt(dx * dx + dy * dy) / 0.75f);
                return Color.Lerp(inner, outer, t);
            });
        }

        /// <summary>Nền băng đầu khu: bo 30, chéo 135° c2 → c3, bóng trong 0 −6 0 đen 12%. Vẽ đúng cỡ (gradient chéo không cắt 9 mảnh được).</summary>
        private static Baked BannerBackground(AchievementAreaDef area, float w, float h)
        {
            int tw = Mathf.RoundToInt(w), th = Mathf.RoundToInt(h);
            Color c2 = area.main, c3 = area.dark;
            float len = (w + h) * 0.70710678f;
            return BakePixels($"AchBanner_{area.id}", tw, th, $"banner|{H(c2)}|{H(c3)}|{tw}x{th}", (x, y) =>
            {
                float u = x + 0.5f, v = th - (y + 0.5f);
                float cov = Mathf.Clamp01(0.5f - RRSdf(u, v, w, h, 30f));
                if (cov <= 0f) return Color.clear;
                float t = Mathf.Clamp01(((u - w * 0.5f) + (v - h * 0.5f)) * 0.70710678f / len + 0.5f);
                var c = Color.Lerp(c2, c3, t);
                // Bóng trong lệch lên 6: phần nằm ngoài hình khi dịch hình lên 6 px (dải sát mép dưới).
                float sh = 1f - Mathf.Clamp01(0.5f - RRSdf(u, v + 6f, w, h, 30f));
                c = Color.Lerp(c, Color.black, 0.12f * sh);
                c.a = cov;
                return c;
            });
        }

        private static float RRSdf(float x, float y, float w, float h, float r)
        {
            float qx = Mathf.Abs(x - w * 0.5f) - (w * 0.5f - r), qy = Mathf.Abs(y - h * 0.5f) - (h * 0.5f - r);
            return new Vector2(Mathf.Max(qx, 0f), Mathf.Max(qy, 0f)).magnitude + Mathf.Min(Mathf.Max(qx, qy), 0f) - r;
        }

        /// <summary>Lề chung của mọi ảnh huy chương (chỗ cho quầng vàng 18 + bóng) — đổi sprite không phải căn lại.</summary>
        private const float MedalPad = 22f;

        private static Baked MedalBaked(Sprite[] set, int level, float d)
            => new Baked { sprite = set[level], pad = new Vector4(MedalPad, MedalPad, MedalPad, MedalPad), slice = Slice.None };

        /// <summary>
        /// Huy chương Ø<paramref name="d"/> (mục 4): radial từ (35%, 30%) màu sáng → màu giữa ở 70%, viền màu đậm,
        /// bóng đặc. <paramref name="detail"/> = thẻ thành tựu: vòng nét đứt trắng 70% cách mép 10, ruột phủ xám 25% khi
        /// chưa có, quầng vàng mờ 18 khi Vàng (xong hết các bậc).
        /// </summary>
        private static Baked Medal(int level, float d, float border, float shadowY, float shadowA, bool detail)
        {
            const float S = 2f;
            int n = Mathf.CeilToInt((d + 2f * MedalPad) * S);
            var col = MedalColors[level];
            Color light = Hex(col[0]), mid = Hex(col[1]), edge = Hex(col[2]);
            Color shadow = Hex("#0A142E", shadowA), gold = Hex("#FFD54A", 0.8f), tint = Hex("#8FA4BC", 0.25f), dash = new Color(1f, 1f, 1f, 0.7f);
            float r = d * 0.5f, far = 0.955f * d, rd = r - 10f - 1f;
            bool glow = detail && level == 3, inner = detail && level == 0;
            const int dashes = 30;
            float Cov(float sd) => Mathf.Clamp01(0.5f - sd * S);
            string key = System.FormattableString.Invariant($"medal|{level}|{d}|{border}|{shadowY}|{shadowA}|{detail}|v1");
            var baked = BakePixels($"AchMedal{d:0}_{level}", n, n, key, (x, y) =>
            {
                float u = (x + 0.5f) / S - MedalPad, v = (n - y - 0.5f) / S - MedalPad;
                float dx = u - r, dy = v - r, dist = Mathf.Sqrt(dx * dx + dy * dy);
                float body = Cov(dist - r);
                var acc = Color.clear;
                if (glow)
                {
                    float k = Mathf.Clamp01((dist - r + 18f) / 36f);
                    acc = Over(new Color(gold.r, gold.g, gold.b, gold.a * (1f - k * k * (3f - 2f * k)) * (1f - body)), acc);
                }
                float sd = Mathf.Sqrt(dx * dx + (dy - shadowY) * (dy - shadowY)) - r;
                acc = Over(new Color(shadow.r, shadow.g, shadow.b, shadow.a * Cov(sd) * (1f - body)), acc);
                if (body > 0f)
                {
                    float gx = u - 0.35f * d, gy = v - 0.30f * d;
                    float t = Mathf.Sqrt(gx * gx + gy * gy) / far;
                    var c = t < 0.7f ? Color.Lerp(light, mid, t / 0.7f) : mid;
                    c.a = body;
                    acc = Over(c, acc);
                    if (inner) acc = Over(new Color(tint.r, tint.g, tint.b, tint.a * Cov(dist - (r - 10f))), acc);
                    float ring = Mathf.Clamp01(body - Cov(dist - (r - border)));
                    acc = Over(new Color(edge.r, edge.g, edge.b, ring), acc);
                    if (detail)
                    {
                        float ang = Mathf.Atan2(dy, dx) / (2f * Mathf.PI) + 0.5f;
                        bool on = Mathf.Repeat(ang * dashes, 1f) < 0.6f;
                        if (on) acc = Over(new Color(1f, 1f, 1f, dash.a * Cov(Mathf.Abs(dist - rd) - 1f)), acc);
                    }
                }
                return acc;
            });
            baked.pad = new Vector4(MedalPad, MedalPad, MedalPad, MedalPad);
            return baked;
        }

        private static Color Over(Color src, Color dst)
        {
            float a = src.a + dst.a * (1f - src.a);
            if (a <= 0.00001f) return Color.clear;
            var c = (src * src.a + dst * dst.a * (1f - src.a)) / a;
            c.a = a;
            return c;
        }
    }
}
