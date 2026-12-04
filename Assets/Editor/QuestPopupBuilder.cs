using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Coinpybara.Quests;
using Coinpybara.UI;
using static Coinpybara.EditorTools.FigmaSkin;
using CB = Coinpybara.EditorTools.CharacterBuilder;
using GS = Coinpybara.EditorTools.GameplaySkin;
using IB = Coinpybara.EditorTools.InventoryBuilder;
using SB = Coinpybara.EditorTools.ShopBuilder;
using SK = Coinpybara.EditorTools.ShopSkin;

namespace Coinpybara.EditorTools
{
    /// <summary>
    /// Pop-up Nhiệm vụ trong scene MainMenu (Docs/HANDOFF_Coinpybara_NhiemVu.md + Docs/quest-popup-mockup.dc.html,
    /// 24/11/2026). MainMenuBuilder gọi <see cref="Build"/> khi dựng màn hình chính — không có menu riêng.
    /// Toạ độ trong code là toạ độ mockup tính từ góc trên-trái pop-up 1360×860 (đặt ở (280, 110) của khung 1920×1080).
    ///
    /// Cùng lúc: nướng 11 icon nhiệm vụ (path SVG của mockup) vào thư mục ảnh Cửa hàng, tạo Assets/Data/QuestCatalog.asset
    /// lần đầu (chạy lại KHÔNG ghi đè) và Resources/QuestCatalogLink.asset cho ván đấu.
    /// </summary>
    internal static class QuestPopupBuilder
    {
        private const string Who = "QuestPopupBuilder";
        internal const string CatalogPath = "Assets/Data/QuestCatalog.asset";
        private const string LinkPath = "Assets/Resources/" + QuestCatalogLink.ResourcePath + ".asset";

        private static readonly Color Navy = Hex("#1E3A5F");
        private static readonly Color White = Color.white;
        private static readonly Color Muted = Hex("#5A7391");
        private static readonly Color Purple = Hex("#6B44C2");

        /// <summary>Icon nét 24×24 của mockup (hàm icons()), nét 2,2, đầu tròn.</summary>
        internal static readonly Dictionary<string, string> IconPaths = new Dictionary<string, string>
        {
            { "play",   "M8 4.5v15l12-7.5z" },
            { "gavel",  "M14.5 12.5l-8 8a2.12 2.12 0 1 1-3-3l8-8M16 16l6-6M8 8l6-6M9 7l8 8M21 11l-8-8" },
            { "dice",   "M5 3h14a2 2 0 0 1 2 2v14a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2V5a2 2 0 0 1 2-2zM7.4 8a.6.6 0 1 0 1.2 0a.6.6 0 1 0-1.2 0M15.4 8a.6.6 0 1 0 1.2 0a.6.6 0 1 0-1.2 0M11.4 12a.6.6 0 1 0 1.2 0a.6.6 0 1 0-1.2 0M7.4 16a.6.6 0 1 0 1.2 0a.6.6 0 1 0-1.2 0M15.4 16a.6.6 0 1 0 1.2 0a.6.6 0 1 0-1.2 0" },
            { "gem",    "M6 3h12l4 6-10 13L2 9zM11 3L8 9l4 13 4-13-3-6M2 9h20" },
            { "card",   "M7 2h10a2 2 0 0 1 2 2v16a2 2 0 0 1-2 2H7a2 2 0 0 1-2-2V4a2 2 0 0 1 2-2zM9.6 9.2a2.4 2.4 0 1 1 3.4 2.2c-.6.3-1 .8-1 1.4v.4M12 17h.01" },
            { "star",   "M12.00 2.65L14.70 9.23L21.80 9.77L16.37 14.37L18.05 21.28L12.00 17.55L5.95 21.28L7.63 14.37L2.20 9.77L9.30 9.23Z" },
            { "trophy", "M6 9H4.5a2.5 2.5 0 0 1 0-5H6M18 9h1.5a2.5 2.5 0 0 0 0-5H18M4 22h16M10 14.66V17c0 .55-.47.98-.97 1.21C7.85 18.75 7 20.24 7 22M14 14.66V17c0 .55.47.98.97 1.21C16.15 18.75 17 20.24 17 22M18 2H6v7a6 6 0 0 0 12 0V2z" },
            { "book",   "M2 3h6a4 4 0 0 1 4 4v14a3 3 0 0 0-3-3H2zM22 3h-6a4 4 0 0 0-4 4v14a3 3 0 0 1 3-3h7z" },
            { "cart",   "M7 21a1 1 0 1 0 2 0a1 1 0 1 0-2 0M18 21a1 1 0 1 0 2 0a1 1 0 1 0-2 0M2.05 2.05h2l2.66 12.42a2 2 0 0 0 2 1.58h9.78a2 2 0 0 0 1.95-1.57l1.65-7.43H5.12" },
            { "capy",   "M19 21v-2a4 4 0 0 0-4-4H9a4 4 0 0 0-4 4v2M8 7a4 4 0 1 0 8 0a4 4 0 1 0-8 0" },
            { "list",   "M3 17l2 2 4-4M3 7l2 2 4-4M13 6h8M13 12h8M13 18h8" },
        };

        /// <summary>Dựng pop-up (tắt sẵn) làm con cuối của <paramref name="root"/>. Trả về QuestPopup để MainMenuController trỏ tới.</summary>
        internal static QuestPopup Build(RectTransform root)
        {
            using (Output(SK.OutDir))
            {
                var catalog = EnsureCatalog();
                var link = AssetDatabase.LoadAssetAtPath<QuestCatalogLink>(LinkPath);
                if (link == null)
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(LinkPath));
                    link = ScriptableObject.CreateInstance<QuestCatalogLink>();
                    AssetDatabase.CreateAsset(link, LinkPath);
                }
                link.catalog = catalog;
                EditorUtility.SetDirty(link);
                AssetDatabase.SaveAssets();
                return BuildPopup(root, catalog);
            }
        }

        // ============================================================
        //  ICON + DANH MỤC
        // ============================================================

        /// <summary>Icon nhiệm vụ trắng: vẽ ở khung 64 (ảnh 128×128), hiện cỡ 38. Nét 2,2 trên khung 24.</summary>
        internal static Sprite QuestIcon(string key)
        {
            const float size = 64f, k = size / 24f;
            return Bake($"QuestIcon_{key}", size, size, Slice.None,
                        Lines(2.2f * k, Solid("#FFFFFF"), SvgPath.Parse(IconPaths[key], k, Vector2.zero))).sprite;
        }

        private static QuestDef Q(string id, string icon, string color, string title, QuestStat stat, int target, int reward, QuestGo go)
            => new QuestDef { id = id, icon = QuestIcon(icon), iconColor = Hex(color), title = title, stat = stat, target = target, reward = reward, go = go };

        private static QuestCatalog EnsureCatalog()
        {
            // Icon nướng lại mỗi lần (cùng đường dẫn → GUID giữ nguyên, danh mục cũ vẫn trỏ đúng).
            foreach (var key in IconPaths.Keys) QuestIcon(key);

            var cat = AssetDatabase.LoadAssetAtPath<QuestCatalog>(CatalogPath);
            if (cat != null) return cat;

            Directory.CreateDirectory(Path.GetDirectoryName(CatalogPath));
            cat = ScriptableObject.CreateInstance<QuestCatalog>();
            // Hằng ngày (mục 5.1): tổng 120 điểm — bỏ qua một nhiệm vụ vẫn đủ 100.
            // Số trong tên nhiệm vụ viết {0}: app thay bằng mục tiêu của cấu hình máy chủ (QuestDef.TitleText).
            cat.daily = new List<QuestDef>
            {
                Q(QuestIds.DailyPlay,  "play",  "#5BBAF7", "Chơi {0} ván chế độ Thường",        QuestStat.NormalGamePlayed, 2, 25, QuestGo.NormalGame),
                Q(QuestIds.DailyBid,   "gavel", "#FFB12E", "Thắng {0} lượt đấu giá",            QuestStat.AuctionWon,       3, 20, QuestGo.NormalGame),
                Q(QuestIds.DailyDice,  "dice",  "#FF8FA3", "Tung xúc xắc tìm bảo vật {0} lần",  QuestStat.RelicDiceRolled,  6, 20, QuestGo.NormalGame),
                Q(QuestIds.DailyRelic, "gem",   "#4FC896", "Nhận {0} bảo vật",                  QuestStat.RelicGained,      3, 20, QuestGo.NormalGame),
                Q(QuestIds.DailyMys,   "card",  "#B58CFF", "Mua {0} Thẻ Huyền Bí",              QuestStat.MysteryBought,    1, 20, QuestGo.NormalGame),
                Q(QuestIds.DailyMini,  "star",  "#F2B92E", "Chơi {0} lượt Minigame",            QuestStat.MinigamePlayed,   1, 15, QuestGo.NormalGame),
            };
            // Hành trình (mục 5.2): tổng 560 Ngọc.
            cat.journey = new List<QuestDef>
            {
                Q(QuestIds.JourneyTutorial, "book",   "#5BBAF7", "Hoàn thành {0} màn Hướng dẫn",        QuestStat.TutorialLevelsDone,     10, 100, QuestGo.TutorialLevels),
                Q(QuestIds.JourneyShop,     "cart",   "#FFB12E", "Mua món đầu tiên ở Cửa hàng",         QuestStat.ShopPurchase,            1,  30, QuestGo.Shop),
                Q(QuestIds.JourneyPlay10,   "play",   "#5BBAF7", "Chơi {0} ván chế độ Thường",           QuestStat.NormalGamePlayed,       10,  50, QuestGo.NormalGame),
                Q(QuestIds.JourneyWin,      "trophy", "#F2B92E", "Về nhất {0} ván chế độ Thường",         QuestStat.NormalGameWon,           1,  50, QuestGo.NormalGame),
                Q(QuestIds.JourneyEquip,    "capy",   "#B58CFF", "Trang bị một nhân vật khác Capy Cá",  QuestStat.EquippedOtherCharacter,  1,  30, QuestGo.Characters),
                Q(QuestIds.JourneyBid30,    "gavel",  "#FFB12E", "Thắng tổng cộng {0} lượt đấu giá",     QuestStat.AuctionWon,             30,  50, QuestGo.NormalGame),
                Q(QuestIds.JourneyRelic50,  "gem",    "#4FC896", "Nhận tổng cộng {0} bảo vật",           QuestStat.RelicGained,            50, 100, QuestGo.NormalGame),
                Q(QuestIds.JourneyDaily20,  "list",   "#FF8FA3", "Hoàn thành {0} nhiệm vụ hằng ngày",    QuestStat.DailyQuestsDone,        20, 150, QuestGo.None),
            };
            cat.dailyPointsMax = 100;
            cat.chests = new List<QuestChestDef>
            {
                new QuestChestDef { points = 30, ngoc = 20 },
                new QuestChestDef { points = 60, ngoc = 30 },
                new QuestChestDef { points = 100, ngoc = 50 },
            };
            AssetDatabase.CreateAsset(cat, CatalogPath);
            AssetDatabase.SaveAssets();
            Debug.Log($"[{Who}] Tạo {CatalogPath} theo bàn giao — sửa chữ / mục tiêu / thưởng trong Inspector.");
            return cat;
        }

        // ============================================================
        //  POP-UP
        // ============================================================

        private static QuestPopup BuildPopup(RectTransform root, QuestCatalog catalog)
        {
            var host = SB.Stretch(root, "Popup_NhiemVu");
            var view = Undo.AddComponent<QuestPopup>(host.gameObject);
            var so = new SerializedObject(view);
            so.FindProperty("catalog").objectReferenceValue = catalog;
            so.FindProperty("root").objectReferenceValue = host.gameObject;

            // Nền tối 55% — chạm ra ngoài pop-up là đóng.
            var dim = GS.Dim(host, "PhuToi", Hex("#0A142E", 0.55f));
            var outside = Undo.AddComponent<Button>(dim.gameObject);
            outside.targetGraphic = dim;
            outside.transition = Selectable.Transition.None;
            so.FindProperty("outsideButton").objectReferenceValue = outside;

            var frame = SB.CenteredFrame(host, "Khung");
            var panel = GS.Box(frame, "Panel", 280, 110, 1360, 860);
            const float pr = 44f, ps = pr * 2f + 16f;
            Place(panel, Bake("InvGalleryPanel", ps, ps, Slice.Full,
                RR(0, 0, ps, ps, pr, SK.Cream.Fill, Solid("#A9BCD0", 0.8f), 4, Align.Inside, Drop("#0A142E", 0.35f, 0, 10, 0))), "Nen", raycast: true);

            var ngocIcon = BuildHeader(panel, so);
            BuildDaily(panel, so, catalog);
            BuildList(panel, so);
            BuildGemFly(host, so, ngocIcon);

            so.ApplyModifiedPropertiesWithoutUndo();
            host.gameObject.SetActive(false);
            return view;
        }

        /// <summary>Ô Ngọc, tiêu đề, nút đóng, 2 tab, NHẬN TẤT CẢ, ô bên phải. Trả về icon Ngọc (đích Ngọc bay).</summary>
        private static RectTransform BuildHeader(RectTransform panel, SerializedObject so)
        {
            // Ô Ngọc 248×58 tại (40, 30): icon 44 gọn trong ô ở (8, 7) như hộp thư — trước chờm ra (−4, −6) cỡ 62, user báo lệch 30/11/2026; số 29 trắng, lề trái 58.
            var box = GS.Box(panel, "O_Ngoc", 40, 30, 248, 58);
            Place(box, CB.NavyBox58(), "Bg");
            var icon = GS.IconImage(box, "Icon", 8, 7, 44, 44, SB.Icon("Icon_Ngoc"));
            var irt = icon.rectTransform;
            irt.pivot = new Vector2(0.5f, 0.5f);   // nảy quanh tâm
            irt.anchoredPosition = new Vector2(8f + 22f, -(7f + 22f));
            so.FindProperty("ngocText").objectReferenceValue =
                GS.FText(box, "So", 60, 0, 248 - 60 - 16, 58, 29, true, White, TextAlignmentOptions.Center, null, "0");

            // Tiêu đề giữa pop-up, y 22, cao 72: Icon_Quest 68 + "NHIỆM VỤ" 54.
            var title = SB.Hug(panel, "TieuDe", 680, 22, 72, new Vector2(0.5f, 1f), null, 0, 0, 0, 0, 12);
            SB.HIcon(title, "Icon", AssetDatabase.LoadAssetAtPath<Sprite>(MainMenuBuilder.MenuSpriteDir + "Icon_Quest.png"), 68);
            SB.HText(title, "Chu", "NHIỆM VỤ", 54, true, White, GS.NavyOutline);

            var close = GS.Box(panel, "NutDong", 1260, 22, 76, 76);
            var closeBg = Place(close, IB.CloseButton76(), "Bg", raycast: true);
            var closeBtn = Undo.AddComponent<Button>(close.gameObject);
            closeBtn.targetGraphic = closeBg;
            so.FindProperty("closeButton").objectReferenceValue = closeBtn;

            // 2 tab 250×68 tại (40, 112), cách 12; số đỏ Ø36 lệch (−10, −12) ở góc trên-phải.
            var tabOn = SK.Button("QuestTab_On", SK.OrangeSoft, 68, 24, 5, 10, 14, 0.2f);
            var tabOff = SK.Button("QuestTab_Off", SK.TabDefault, 68, 24, 5, 10, 14, 0.2f);
            var badge = Bake("QuestBadge36", 36, 36, Slice.None, Circle(0, 0, 36, V("#FF8FA3", "#E5485F"), Solid("#FFFFFF"), 3));
            string[] labels = { "Hằng ngày", "Hành trình" };
            var buttons = so.FindProperty("tabButtons");
            var bgs = so.FindProperty("tabBackgrounds");
            var texts = so.FindProperty("tabLabels");
            var badges = so.FindProperty("tabBadges");
            var badgeTexts = so.FindProperty("tabBadgeTexts");
            buttons.arraySize = bgs.arraySize = texts.arraySize = badges.arraySize = badgeTexts.arraySize = 2;
            for (int i = 0; i < 2; i++)
            {
                var tab = GS.Box(panel, $"Tab_{i + 1}", 40 + i * 262, 112, 250, 68);
                var bg = Place(tab, i == 0 ? tabOn : tabOff, "Bg", raycast: true);
                var btn = Undo.AddComponent<Button>(tab.gameObject);
                btn.targetGraphic = bg;
                var t = GS.FText(tab, "Chu", 0, 0, 250, 63, 28, true, i == 0 ? White : Navy, TextAlignmentOptions.Center,
                                 i == 0 ? GS.OrangeOutline : null, labels[i]);
                t.enableWordWrapping = false;
                var b = GS.Box(tab, "SoDo", 250 - 36 + 10, -12, 36, 36);
                Place(b, badge, "Bg");
                var bt = GS.FText(b, "So", 0, 0, 36, 36, 19, true, White, TextAlignmentOptions.Center, null, "1");
                buttons.GetArrayElementAtIndex(i).objectReferenceValue = btn;
                bgs.GetArrayElementAtIndex(i).objectReferenceValue = bg;
                texts.GetArrayElementAtIndex(i).objectReferenceValue = t;
                badges.GetArrayElementAtIndex(i).objectReferenceValue = b.gameObject;
                badgeTexts.GetArrayElementAtIndex(i).objectReferenceValue = bt;
                b.gameObject.SetActive(false);
            }
            so.FindProperty("tabOnSprite").objectReferenceValue = tabOn.sprite;
            so.FindProperty("tabOffSprite").objectReferenceValue = tabOff.sprite;
            so.FindProperty("tabOnMaterial").objectReferenceValue = GS.OrangeOutline;
            so.FindProperty("tabOffMaterial").objectReferenceValue = GS.Font.material;

            // NHẬN TẤT CẢ (724, 112) 250×68, Green — chỉ tab Hành trình, ≥ 2 thưởng.
            var all = SB.BigButton(panel, "NhanTatCa", 724, 112, 250, 68, SK.Button("QuestBtn_Green68", SK.Green, 68, 24, 6, 10, 12, 0.2f), 0, out var allContent);
            SB.HText(allContent, "Chu", "NHẬN TẤT CẢ", 28, true, White, GS.NavyOutline);
            so.FindProperty("claimAllButton").objectReferenceValue = all;
            all.gameObject.SetActive(false);

            // Ô bên phải (990, 116) 330×60 navy: đồng hồ + "Làm mới sau HH:MM:SS" / "Đã xong x/8".
            var pill = GS.Box(panel, "OPhai", 990, 116, 330, 60);
            Place(pill, Bake("QuestNavyPill60", 72, 60, Slice.Horizontal,
                RR(0, 0, 72, 60, 30, V("#24477A", "#1E3A5F"), Solid("#14263F", 0.5f), 3)), "Bg");
            var pc = SB.Hug(pill, "NoiDung", 165, 0, 60, new Vector2(0.5f, 1f), null, 0, 0, 0, 0, 10);
            so.FindProperty("clockIcon").objectReferenceValue = SB.HIcon(pc, "DongHo", Stroke("QuestClock", 28, 2.6f, "#8FD3FF",
                "M3 12a9 9 0 1 0 18 0a9 9 0 1 0-18 0M12 7v5l3 2"), 28).gameObject;
            so.FindProperty("pillText").objectReferenceValue = SB.HText(pc, "Chu", "Làm mới sau 00:00:00", 22, true, White, null);

            return irt;
        }

        /// <summary>Khung điểm hôm nay (40, 200) 1280×150: chữ trái, thanh 960×22 ở (260, 92), 3 hộp quà tâm đúng mốc.</summary>
        private static void BuildDaily(RectTransform panel, SerializedObject so, QuestCatalog catalog)
        {
            var hdr = GS.Box(panel, "DiemHomNay", 40, 200, 1280, 150);
            Place(hdr, Bake("QuestScoreBox", 72, 72, Slice.Full, RR(0, 0, 72, 72, 28, Solid("#EAF2FA"), Solid("#C9D8E8"), 2)), "Bg");
            so.FindProperty("dailyHeader").objectReferenceValue = hdr.gameObject;

            GS.FText(hdr, "Nhan", 32, 12, 300, 36, 20, true, Muted, TextAlignmentOptions.MidlineLeft, null, "ĐIỂM HÔM NAY");
            var pts = SB.Hug(hdr, "Diem", 32, 34, 90, Vector2.up, null, 0, 0, 0, 0, 4);
            pts.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.LowerLeft;   // gần canh chân chữ
            so.FindProperty("pointsText").objectReferenceValue = SB.HText(pts, "So", "0", 56, true, Navy, null);
            so.FindProperty("pointsMaxText").objectReferenceValue = SB.HText(pts, "Tong", "/100", 28, true, Muted, null);

            const float barX = 260f, barY = 92f, barW = 960f, barH = 22f;
            var track = GS.Box(hdr, "Thanh", barX, barY, barW, barH);
            Place(track, Bake("QuestBarTrack", 34, barH, Slice.Horizontal, RR(0, 0, 34, barH, 11, Solid("#D3E0EE"))), "Bg");
            var yellow = Bake("QuestBarFill_Yellow", 34, barH, Slice.Horizontal, RR(0, 0, 34, barH, 11, V("#FFD54A", "#FF9F2E")));
            var green = Bake("QuestBarFill_Green", 34, barH, Slice.Horizontal, RR(0, 0, 34, barH, 11, V("#7EE0B5", "#4FC896")));
            var fill = Fill(track, "Day", yellow);
            so.FindProperty("pointsFill").objectReferenceValue = fill.rectTransform;
            so.FindProperty("pointsFillImage").objectReferenceValue = fill;
            so.FindProperty("barYellow").objectReferenceValue = yellow.sprite;
            so.FindProperty("barGreen").objectReferenceValue = green.sprite;
            so.FindProperty("barX").floatValue = barX;
            so.FindProperty("barWidth").floatValue = barW;
            so.FindProperty("labelRightLimit").floatValue = 1260f;

            // Hộp quà: ảnh màu / xám hẳn / xám nhẹ; quầng vàng khi đủ điểm; huy hiệu ✓ khi đã mở.
            var gift = SB.Icon("Icon_QuaTang");
            var gray = GrayCopy(gift, "Icon_QuaTang_Xam", 1f);
            var dimGift = GrayCopy(gift, "Icon_QuaTang_XamNhe", 0.4f);
            var checkBadge = Bake("QuestCheckBadge30", 30, 30, Slice.None,
                Circle(0, 0, 30, V("#C4F5DF", "#4FC896"), Solid("#2F9C6C"), 3),
                Lines(4f * 15f / 24f, Solid("#12452F"), SvgPath.Parse("M5 12l5 5 9-10", 15f / 24f, new Vector2(7.5f, 7.5f))));
            var dot = Bake("QuestDot4", 4, 4, Slice.None, Circle(0, 0, 4, Solid("#8FA4BC")));
            var chestArr = so.FindProperty("chests");
            chestArr.arraySize = 3;
            for (int i = 0; i < 3; i++)
            {
                var def = i < catalog.chests.Count ? catalog.chests[i] : null;
                float x = barX + barW * (def != null ? def.points / (float)Mathf.Max(1, catalog.dailyPointsMax) : (i + 1) / 3f);

                var rt = GS.Box(hdr, $"Hop_{i + 1}", x - 40f, 4, 80, 80);
                var hit = Undo.AddComponent<Image>(rt.gameObject);
                hit.color = new Color(1f, 1f, 1f, 0f);
                var chest = Undo.AddComponent<QuestChest>(rt.gameObject);
                chest.button = Undo.AddComponent<Button>(rt.gameObject);
                chest.button.targetGraphic = hit;
                chest.button.transition = Selectable.Transition.None;
                chest.body = SB.Stretch(rt, "Than");

                // Quầng vàng #FFD54A mờ 12 + viền sáng trắng (hai lớp toả tròn).
                var glow = GS.Box(chest.body, "QuangSang", -30, -30, 140, 140);
                var g1 = Undo.AddComponent<Image>(glow.gameObject);
                Apply(g1, BakeRadial("RadialGlow"));
                g1.color = Hex("#FFD54A");
                g1.raycastTarget = false;
                var g2 = GS.IconImage(glow, "VienSang", 30, 30, 80, 80, BakeRadial("RadialGlow").sprite);
                g2.color = new Color(1f, 1f, 1f, 0.9f);
                g2.preserveAspect = false;
                chest.glow = glow.gameObject;

                chest.picture = GS.IconImage(chest.body, "Anh", 0, 0, 80, 80, gift);
                chest.colorSprite = gift;
                chest.graySprite = gray;
                chest.dimSprite = dimGift;
                var badgeImg = GS.IconImage(chest.body, "DaMo", 80 - 2 - 30, 80 - 2 - 30, 30, 30, checkBadge.sprite);
                chest.openedBadge = badgeImg.gameObject;

                // Nhãn dưới hộp ở y 118: "30 · [Ngọc 24] 20" (hộp cuối canh phải — QuestPopup đặt lúc chạy).
                var label = GS.Box(hdr, $"NhanHop_{i + 1}", x - 70f, 114, 140, 32);
                var hl = Undo.AddComponent<HorizontalLayoutGroup>(label.gameObject);
                hl.spacing = 6;
                hl.childAlignment = TextAnchor.MiddleCenter;
                hl.childControlWidth = hl.childControlHeight = true;
                hl.childForceExpandWidth = hl.childForceExpandHeight = false;
                chest.pointsText = SB.HText(label, "Diem", def != null ? def.points.ToString() : "0", 18, true, Navy, null);
                SB.HIcon(label, "Cham", dot.sprite, 4);
                SB.HIcon(label, "Ngoc", SB.Icon("Icon_Ngoc"), 24);
                chest.ngocText = SB.HText(label, "So", def != null ? def.ngoc.ToString() : "0", 18, true, Purple, null);
                chest.label = label;

                chest.Bind(false, false);
                chestArr.GetArrayElementAtIndex(i).objectReferenceValue = chest;
            }
        }

        /// <summary>Phần đã đạt của thanh: neo trái, giãn theo anchorMax.x (script kéo).</summary>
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

        // ============================================================
        //  DANH SÁCH
        // ============================================================

        private static void BuildList(RectTransform panel, SerializedObject so)
        {
            var scroll = GS.Box(panel, "DanhSach", 40, 370, 1280, 458);
            var hit = Undo.AddComponent<Image>(scroll.gameObject);
            hit.color = new Color(1f, 1f, 1f, 0f);
            Undo.AddComponent<RectMask2D>(scroll.gameObject);
            var sr = Undo.AddComponent<ScrollRect>(scroll.gameObject);
            sr.horizontal = false;
            sr.movementType = ScrollRect.MovementType.Clamped;
            var content = GS.Box(scroll, "NoiDung", 0, 0, 1280, 458);
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.offsetMin = new Vector2(0f, content.offsetMin.y);
            content.offsetMax = new Vector2(0f, content.offsetMax.y);
            content.anchoredPosition = Vector2.zero;
            var vl = Undo.AddComponent<VerticalLayoutGroup>(content.gameObject);
            vl.spacing = 12;
            vl.padding = new RectOffset(0, 10, 4, 12);
            vl.childAlignment = TextAnchor.UpperLeft;
            vl.childControlWidth = vl.childControlHeight = true;
            vl.childForceExpandWidth = true;
            vl.childForceExpandHeight = false;
            Undo.AddComponent<ContentSizeFitter>(content.gameObject).verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            sr.viewport = scroll;
            sr.content = content;
            so.FindProperty("listScroll").objectReferenceValue = sr;
            so.FindProperty("listContent").objectReferenceValue = content;
            so.FindProperty("rowTemplate").objectReferenceValue = BuildRow(content);
        }

        /// <summary>Dòng 1270×104 bo 24, lề 18, các phần cách 20: icon 72 · chữ (co giãn) · thưởng 330 · nút 160.</summary>
        private static QuestRow BuildRow(RectTransform content)
        {
            const float w = 1270f, h = 104f;
            const float iconX = 18f, textX = iconX + 72f + 20f, btnColX = w - 18f - 160f, rewardX = btnColX - 20f - 330f;
            const float textW = rewardX - 20f - textX;

            var rt = GS.Box(content, "DongMau", 0, 0, w, h);
            var le = Undo.AddComponent<LayoutElement>(rt.gameObject);
            le.preferredHeight = le.minHeight = h;
            var row = Undo.AddComponent<QuestRow>(rt.gameObject);
            row.group = Undo.AddComponent<CanvasGroup>(rt.gameObject);

            var normal = Bake("QuestRow_Normal", 64, 64, Slice.Full,
                RR(0, 0, 64, 64, 24, Solid("#FFFFFF"), Solid("#DCE5EF"), 2, Align.Inside, Drop("#1E3A5F", 0.10f, 0, 4, 0)));
            var claim = Bake("QuestRow_Claim", 64, 64, Slice.Full,
                RR(0, 0, 64, 64, 24, Solid("#F2FCF7"), Solid("#4FC896"), 3, Align.Inside, Drop("#2F9C6C", 0.25f, 0, 4, 0)));
            row.background = Place(rt, normal, "Nen");
            row.normalBackground = normal.sprite;
            row.claimBackground = claim.sprite;

            // Icon tròn 72 (màu theo loại = Image.color) + bóng trong 0 −5 0 đen 14%; nét trắng 38.
            var circle = GS.Box(rt, "VongIcon", iconX, (h - 72f) * 0.5f, 72, 72);
            row.iconCircle = Undo.AddComponent<Image>(circle.gameObject);
            Apply(row.iconCircle, Bake("QuestIconCircle", 72, 72, Slice.None,
                Circle(0, 0, 72, Solid("#FFFFFF"), null, 0, Align.Inside, Inner("#000000", 0.14f, 0, -5, 0))));
            row.iconCircle.raycastTarget = false;
            row.iconGlyph = GS.IconImage(circle, "Hinh", 17, 17, 38, 38, null);

            // Tên 26 đậm (cắt "…") + cách 8 + thanh 300×16 và "4/6" 20.
            row.titleText = GS.FText(rt, "Ten", textX, 19, textW, 42, 26, true, Navy, TextAlignmentOptions.MidlineLeft, null, "Nhiệm vụ");
            row.titleText.enableWordWrapping = false;
            row.titleText.overflowMode = TextOverflowModes.Ellipsis;
            var track = GS.Box(rt, "Thanh", textX, 62, 300, 16);
            Place(track, Bake("QuestRowTrack", 28, 16, Slice.Horizontal, RR(0, 0, 28, 16, 8, Solid("#DCE5EF"))), "Bg");
            var yellow = Bake("QuestRowFill_Yellow", 28, 16, Slice.Horizontal, RR(0, 0, 28, 16, 8, V("#FFD54A", "#FF9F2E")));
            var green = Bake("QuestRowFill_Green", 28, 16, Slice.Horizontal, RR(0, 0, 28, 16, 8, V("#7EE0B5", "#4FC896")));
            row.barFillImage = Fill(track, "Day", yellow);
            row.barFill = row.barFillImage.rectTransform;
            row.barYellow = yellow.sprite;
            row.barGreen = green.sprite;
            row.progressText = GS.FText(rt, "TienDo", textX + 300f + 12f, 50, 160, 40, 20, true, Hex("#3B5675"), TextAlignmentOptions.MidlineLeft, null, "0/1");

            // Thưởng: pill "+20 điểm" (Hằng ngày) hoặc Ngọc 44 + "+100" tím 28 (Hành trình).
            var ptsPill = SB.Hug(rt, "Diem", rewardX, (h - 40f) * 0.5f, 40, Vector2.up,
                Bake("QuestPtsPill", 52, 40, Slice.Horizontal, RR(0, 0, 52, 40, 20, Solid("#D4EEFF"), Solid("#4983A8"), 2)), 16, 16, 0, 0, 0);
            row.pointsText = SB.HText(ptsPill, "Chu", "+20 điểm", 22, true, Navy, null);
            row.pointsPill = ptsPill.gameObject;
            var ngoc = SB.Hug(rt, "Ngoc", rewardX, (h - 46f) * 0.5f, 46, Vector2.up, null, 0, 0, 0, 0, 6);
            SB.HIcon(ngoc, "Icon", SB.Icon("Icon_Ngoc"), 44);
            row.ngocText = SB.HText(ngoc, "So", "+100", 28, true, Purple, null);
            row.ngocGroup = ngoc.gameObject;

            // Nút 140×54 bo 18 viền 3 bóng đặc 5 giữa cột 160: ĐI (Blue) / NHẬN (Green) / "✓ Xong" / "✓ Đã nhận".
            float bx = btnColX + 10f, by = (h - 54f) * 0.5f;
            row.goButton = SB.BigButton(rt, "NutDi", bx, by, 140, 54, SK.Button("QuestBtn_Blue54", SK.Blue, 54, 18, 5, 9, 10, 0.2f), 0, out var goContent);
            SB.HText(goContent, "Chu", "ĐI", 24, true, White, GS.NavyOutline);
            row.claimButton = SB.BigButton(rt, "NutNhan", bx, by, 140, 54, SK.Button("QuestBtn_Green54", SK.Green, 54, 18, 5, 9, 10, 0.2f), 0, out var claimContent);
            SB.HText(claimContent, "Chu", "NHẬN", 24, true, White, GS.NavyOutline);
            var done = SB.Hug(rt, "Xong", btnColX + 80f, (h - 40f) * 0.5f, 40, new Vector2(0.5f, 1f), null, 0, 0, 0, 0, 6);
            SB.HIcon(done, "Tich", Stroke("QuestDoneCheck", 24, 3.4f, "#4F9C78", "M5 12l5 5 9-10"), 24);
            row.doneText = SB.HText(done, "Chu", "Xong", 22, true, Hex("#4F9C78"), null);
            row.doneGroup = done.gameObject;
            row.claimButton.gameObject.SetActive(false);
            row.doneGroup.SetActive(false);
            row.ngocGroup.SetActive(false);

            rt.gameObject.SetActive(false);
            return row;
        }

        // ============================================================
        //  NGỌC BAY (Canvas con sort cao, không chặn chạm)
        // ============================================================

        /// <summary>Lớp Ngọc bay; gán vào trường "gems" của <paramref name="so"/>. Màn Thành tựu dùng lại (AchievementBuilder).</summary>
        internal static void BuildGemFly(RectTransform host, SerializedObject so, RectTransform ngocIcon, float boxW = 248f, float boxH = 58f)
        {
            var layer = SB.Stretch(host, "NgocBay");
            var canvas = Undo.AddComponent<Canvas>(layer.gameObject);
            canvas.overrideSorting = true;
            canvas.sortingOrder = 50;   // đè lên pop-up; không có GraphicRaycaster → không chặn chạm
            var fly = Undo.AddComponent<GemFlyView>(layer.gameObject);
            var fso = new SerializedObject(fly);
            fso.FindProperty("layer").objectReferenceValue = layer;

            var gem = GS.IconImage(layer, "NgocMau", 0, 0, 44, 44, SB.Icon("Icon_Ngoc"));
            Center(gem.rectTransform);
            fso.FindProperty("gemTemplate").objectReferenceValue = gem;

            var plus = GS.FText(layer, "CongMau", 0, 0, 200, 52, 32, true, Hex("#B58CFF"), TextAlignmentOptions.Center, GS.WhiteOutline, "+20");
            plus.enableWordWrapping = false;
            Center(plus.rectTransform);
            fso.FindProperty("plusTemplate").objectReferenceValue = plus;

            var spark = GS.IconImage(layer, "LapLanhMau", 0, 0, 40, 40, SB.Art("FX_Sparkle"));
            Center(spark.rectTransform);
            fso.FindProperty("sparkleTemplate").objectReferenceValue = spark;

            fso.FindProperty("target").objectReferenceValue = ngocIcon;
            // "+N" hiện cạnh phải ô Ngọc.
            // Cách mép phải ô Ngọc 56, giữa chiều cao ô (ô Nhiệm vụ 248×58; Hộp thư 170×56).
            var anchor = GS.Box((RectTransform)ngocIcon.parent, "ChoCong", boxW + 56f, boxH * 0.5f, 0, 0);
            fso.FindProperty("plusAnchor").objectReferenceValue = anchor;
            fso.ApplyModifiedPropertiesWithoutUndo();

            gem.gameObject.SetActive(false);
            plus.gameObject.SetActive(false);
            spark.gameObject.SetActive(false);
            so.FindProperty("gems").objectReferenceValue = fly;
        }

        private static void Center(RectTransform rt)
        {
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
        }

        // ============================================================
        //  HÌNH
        // ============================================================

        /// <summary>Icon nét từ path SVG khung 24, hiện cỡ <paramref name="size"/>.</summary>
        private static Sprite Stroke(string name, float size, float width, string color, string path)
        {
            float k = size / 24f;
            return Bake(name, size, size, Slice.None, Lines(width * k, Solid(color), SvgPath.Parse(path, k, Vector2.zero))).sprite;
        }

        /// <summary>Bản xám của ảnh (<paramref name="amount"/> 1 = xám hẳn) — CSS grayscale(); Unity UI không có bộ lọc này.</summary>
        internal static Sprite GrayCopy(Sprite src, string name, float amount)
        {
            if (src == null) return null;
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            tex.LoadImage(File.ReadAllBytes(AssetDatabase.GetAssetPath(src)));
            var px = tex.GetPixels32();
            for (int i = 0; i < px.Length; i++)
            {
                var c = px[i];
                float l = 0.299f * c.r + 0.587f * c.g + 0.114f * c.b;
                px[i] = new Color32((byte)Mathf.Lerp(c.r, l, amount), (byte)Mathf.Lerp(c.g, l, amount), (byte)Mathf.Lerp(c.b, l, amount), c.a);
            }
            tex.SetPixels32(px);
            Directory.CreateDirectory(SK.OutDir);
            string path = $"{SK.OutDir}/{name}.png";
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path);
            var ti = (TextureImporter)AssetImporter.GetAtPath(path);
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.alphaIsTransparency = true;
            ti.mipmapEnabled = true;
            ti.maxTextureSize = 256;
            ti.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }
    }
}
