using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Coinpybara.Settings;
using static Coinpybara.EditorTools.FigmaSkin;
using GS = Coinpybara.EditorTools.GameplaySkin;
using SB = Coinpybara.EditorTools.ShopBuilder;
using SK = Coinpybara.EditorTools.ShopSkin;

namespace Coinpybara.EditorTools
{
    /// <summary>
    /// Prefab pop-up Cài đặt dùng chung (Docs/HANDOFF_Coinpybara_CaiDat.md + Docs/settings-popup-mockup.dc.html,
    /// 24/11/2026) — menu Coinpybara ▸ Dựng pop-up Cài đặt. Màn hình chính (MainMenuBuilder) và prefab nút cài đặt
    /// trong ván (MainMenuBuilder.BuildInGameMenuPrefab, chạy từ Dựng dữ liệu Hướng dẫn) lồng prefab này;
    /// chưa có prefab thì hai menu đó báo lỗi.
    ///
    /// Toạ độ trong code là toạ độ mockup tính từ góc trên-trái pop-up 1240×800, đặt ở (340, 140) của khung 1920×1080.
    /// Mọi hình (panel, nút, icon nét trắng từ path SVG của hàm icons() trong mockup) nướng vào <see cref="OutDir"/>.
    /// </summary>
    internal static class SettingsPopupBuilder
    {
        private const string Who = "SettingsPopupBuilder";
        internal const string PrefabPath = "Assets/Prefabs/UI/SettingsPopup.prefab";
        internal const string OutDir = "Assets/Sprites/UI/Settings/Generated";

        /// <summary>Sort của Canvas pop-up: màn hình chính (trên Ngọc bay 50 của pop-up Nhiệm vụ) / trong ván (InGameMenu 600).</summary>
        internal const int MenuSortOrder = 60;
        internal const int InGameSortOrder = 610;

        private static readonly Color Navy = Hex("#1E3A5F");
        private static readonly Color White = Color.white;
        private static readonly Color Muted = Hex("#5A7391");
        private static readonly Color Ink = Hex("#3B5675");
        private static readonly Color Faint = Hex("#8FA4BC");

        // Khung nội dung (344, 116) 860×644, padding 20 → dòng rộng 820, mép phải điều khiển ở 798 (lề dòng 22).
        private const float RowW = 820f, RowH = 112f, RowGap = 14f, RowPadX = 22f;
        private const float RowRight = RowW - RowPadX;
        private const float TextX = RowPadX + 68f + 20f;

        /// <summary>Icon nét 24×24 (hàm icons() của mockup).</summary>
        private static readonly Dictionary<string, string> Paths = new Dictionary<string, string>
        {
            { "sound",      "M4 9h4l5-4v14l-5-4H4zM16 9a4 4 0 0 1 0 6M18.5 6.5a7.5 7.5 0 0 1 0 11" },
            { "soundOff",   "M4 9h4l5-4v14l-5-4H4zM16.5 9.5l5 5M21.5 9.5l-5 5" },
            { "music",      "M9 18V5l11-2v13M9 18a3 3 0 1 1-6 0a3 3 0 1 1 6 0M20 16a3 3 0 1 1-6 0a3 3 0 1 1 6 0" },
            { "musicOff",   "M9 18V5l11-2v13M9 18a3 3 0 1 1-6 0a3 3 0 1 1 6 0M20 16a3 3 0 1 1-6 0a3 3 0 1 1 6 0M3 3l18 18" },
            { "vibrate",    "M8 3h8a1 1 0 0 1 1 1v16a1 1 0 0 1-1 1H8a1 1 0 0 1-1-1V4a1 1 0 0 1 1-1zM3.5 9v6M20.5 9v6M11 17.5h2" },
            { "vibrateOff", "M8 3h8a1 1 0 0 1 1 1v16a1 1 0 0 1-1 1H8a1 1 0 0 1-1-1V4a1 1 0 0 1 1-1zM3.5 9v6M20.5 9v6M3 3l18 18" },
            { "bell",       "M6 9a6 6 0 0 1 12 0c0 6.5 3 8 3 8H3s3-1.5 3-8M10 20.5a2 2 0 0 0 4 0" },
            { "bellOff",    "M6 9a6 6 0 0 1 12 0c0 6.5 3 8 3 8H3s3-1.5 3-8M10 20.5a2 2 0 0 0 4 0M3 3l18 18" },
            { "image",      "M3 5h18v14H3zM3 16l5-5 4 4 3-3 6 6M15 8.5a1 1 0 1 0 2 0a1 1 0 1 0-2 0" },
            { "gauge",      "M4 17a8 8 0 1 1 16 0M12 17l4-5M3.5 17h3M17.5 17h3" },
            { "book",       "M2 3h6a4 4 0 0 1 4 4v14a3 3 0 0 0-3-3H2zM22 3h-6a4 4 0 0 0-4 4v14a3 3 0 0 1 3-3h7z" },
            { "globe",      "M12 21a9 9 0 1 0 0-18a9 9 0 1 0 0 18zM3 12h18M12 3c2.5 2.5 3.5 5.5 3.5 9s-1 6.5-3.5 9c-2.5-2.5-3.5-5.5-3.5-9s1-6.5 3.5-9z" },
            { "user",       "M19 21v-2a4 4 0 0 0-4-4H9a4 4 0 0 0-4 4v2M8 7a4 4 0 1 0 8 0a4 4 0 1 0-8 0" },
            { "chat",       "M4 4h16v12H9l-5 4z" },
            { "trash",      "M4 7h16M9 7V4h6v3M6 7l1 13h10l1-13M10 11v6M14 11v6" },
            { "sliders",    "M4 6h9M17 6h3M4 12h3M11 12h9M4 18h11M19 18h1M15 4v4M9 10v4M17 16v4" },
            { "key",        "M2.6 17.4A2 2 0 0 0 2 18.8V21a1 1 0 0 0 1 1h3a1 1 0 0 0 1-1v-1a1 1 0 0 1 1-1h1a1 1 0 0 0 1-1v-1a1 1 0 0 1 1-1h.2a2 2 0 0 0 1.4-.6l.8-.8a6.5 6.5 0 1 0-4-4zM16 7.5a.5.5 0 1 0 1 0a.5.5 0 1 0-1 0" },
            { "logout",     "M10 4H5v16h5M15 8l4 4-4 4M19 12H9" },
            // Ngoài icons(): sao chép, mũi tên ô chọn, dấu tích (lấy từ thẻ svg của mockup).
            { "copy",       "M9 9h11v11H9zM5 15H4V4h11v1" },
            { "chevron",    "M9 6l6 6-6 6" },
            { "check",      "M5 12l5 5 9-10" },
        };

        // ============================================================
        //  MENU
        // ============================================================

        [MenuItem("Coinpybara/Dựng pop-up Cài đặt", false, 28)]
        private static void BuildMenu()
        {
            var prefab = BuildPrefab();
            if (prefab == null) return;
            Debug.Log($"<color=#FFB347>[{Who}] Xong.</color> Prefab {PrefabPath}. Chạy tiếp Coinpybara ▸ Dựng dữ liệu Hướng dẫn " +
                      "(nút cài đặt trong ván) và Dựng màn hình chính để hai nơi dùng bản mới.");
        }

        internal static SettingsPopup LoadPrefab() => AssetDatabase.LoadAssetAtPath<SettingsPopup>(PrefabPath);

        /// <summary>Lồng prefab vào <paramref name="parent"/> (tắt sẵn). inGame = bản trong ván.</summary>
        internal static SettingsPopup Instantiate(RectTransform parent, bool inGame)
        {
            var prefab = LoadPrefab();
            if (prefab == null)
            {
                Debug.LogError($"[{Who}] Chưa có {PrefabPath} — chạy Coinpybara ▸ Dựng pop-up Cài đặt trước.");
                return null;
            }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab.gameObject, parent);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            var popup = go.GetComponent<SettingsPopup>();
            popup.inGame = inGame;
            var canvas = go.GetComponent<Canvas>();
            canvas.sortingOrder = inGame ? InGameSortOrder : MenuSortOrder;
            go.SetActive(false);
            // Ghi thành override của bản lồng, không thì dựng lại prefab gốc là mất.
            PrefabUtility.RecordPrefabInstancePropertyModifications(popup);
            PrefabUtility.RecordPrefabInstancePropertyModifications(canvas);
            PrefabUtility.RecordPrefabInstancePropertyModifications(rt);
            return popup;
        }

        private static SettingsPopup BuildPrefab()
        {
            LoginBuilder.CopyLogos();   // logo Google / Facebook / Apple cho thẻ Liên kết tài khoản
            using (Output(OutDir))
            {
                Directory.CreateDirectory(Path.GetDirectoryName(PrefabPath));
                var root = new GameObject("SettingsPopup", typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster));
                var rt = (RectTransform)root.transform;
                rt.anchorMin = Vector2.zero;
                rt.anchorMax = Vector2.one;
                rt.offsetMin = rt.offsetMax = Vector2.zero;
                var canvas = root.GetComponent<Canvas>();
                canvas.overrideSorting = true;
                canvas.sortingOrder = MenuSortOrder;
                // Kênh phụ cho viền chữ TMP khi Canvas lồng (giống Canvas gốc).
                canvas.additionalShaderChannels = AdditionalCanvasShaderChannels.TexCoord1 | AdditionalCanvasShaderChannels.Normal | AdditionalCanvasShaderChannels.Tangent;

                var popup = root.AddComponent<SettingsPopup>();
                var toast = root.AddComponent<SettingsToast>();
                popup.toast = toast;

                Build(rt, popup, toast);

                var saved = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
                Object.DestroyImmediate(root);
                AssetDatabase.SaveAssets();
                return saved != null ? saved.GetComponent<SettingsPopup>() : null;
            }
        }

        // ============================================================
        //  POP-UP
        // ============================================================

        private static void Build(RectTransform root, SettingsPopup p, SettingsToast toast)
        {
            // Nền tối 55% — chạm ra ngoài pop-up là đóng.
            var dim = GS.Dim(root, "PhuToi", Hex("#0A142E", 0.55f));
            p.outsideButton = dim.gameObject.AddComponent<Button>();
            p.outsideButton.targetGraphic = dim;
            p.outsideButton.transition = Selectable.Transition.None;

            var frame = SB.CenteredFrame(root, "Khung");
            var panel = GS.Box(frame, "Panel", 340, 140, 1240, 800);
            Place(panel, CreamPanel("SetPanel44", 44f), "Nen", raycast: true);   // chặn chạm xuyên xuống lớp tối

            // ---------- Đầu pop-up ----------
            var title = SB.Hug(panel, "TieuDe", 620, 20, 76, new Vector2(0.5f, 1f), null, 0, 0, 0, 0, 12);
            SB.HIcon(title, "Icon", AssetDatabase.LoadAssetAtPath<Sprite>(MainMenuBuilder.MenuSpriteDir + "Icon_Settings.png"), 68);
            SB.HText(title, "Chu", "CÀI ĐẶT", 54, true, White, GS.NavyOutline);

            var close = GS.Box(panel, "NutDong", 1140, 20, 76, 76);
            var closeBg = Place(close, CloseButton76(), "Bg", raycast: true);
            p.closeButton = close.gameObject.AddComponent<Button>();
            p.closeButton.targetGraphic = closeBg;

            BuildTabs(panel, p);
            BuildFooter(panel, p);

            // ---------- Khung nội dung ----------
            var content = GS.Box(panel, "NoiDung", 344, 116, 860, 644);
            Place(content, Bake("SetContent30", 76, 76, Slice.Full, RR(0, 0, 76, 76, 30, Solid("#EAF2FA"), Solid("#C9D8E8"), 2)), "Nen");
            p.pages[0] = BuildSoundPage(content, p);
            p.pages[1] = BuildGraphicsPage(content, p);
            p.pages[2] = BuildGeneralPage(content, p);
            p.pages[3] = BuildAccountPage(content, p);
            for (int i = 1; i < 4; i++) p.pages[i].SetActive(false);

            // ---------- Hộp phụ + thông báo nhanh (trên cùng) ----------
            p.renameDialog = BuildRename(root);
            p.feedbackDialog = BuildFeedback(root, toast);
            p.languageDialog = BuildLanguage(root);
            p.linkEmailDialog = BuildLinkEmail(root, toast);
            p.confirmDialog = BuildConfirm(root);
            BuildToast(root, toast);
        }

        // ---------- Cột tab bên trái: (36, 116) rộng 284, tab cao 84 cách 14 ----------

        private static void BuildTabs(RectTransform panel, SettingsPopup p)
        {
            var on = Bake("SetTab_On", 64, 84, Slice.Horizontal,
                          Raised(RR(0, 0, 64, 84, 26, V("#FFE36A", "#FFB12E", "#F08A12"), Solid("#C25E00"), 3), "#C25E00", 1f, 5));
            var off = Bake("SetTab_Off", 64, 84, Slice.Horizontal,
                           Raised(RR(0, 0, 64, 84, 26, V("#FFFFFF", "#FFF8EC", "#FFEFD6"), Solid("#A9B9CC"), 3), "#A9B9CC", 1f, 5));
            string[] labels = { "Âm thanh", "Đồ họa", "Chung", "Tài khoản" };
            string[] icons = { "sound", "image", "sliders", "user" };
            for (int i = 0; i < 4; i++)
            {
                var tab = GS.Box(panel, $"Tab_{i + 1}", 36, 116 + i * 98, 284, 84);
                var hit = tab.gameObject.AddComponent<Image>();
                hit.color = new Color(1f, 1f, 1f, 0f);
                p.tabOff[i] = Place(tab, off, "Thuong");
                p.tabOn[i] = Place(tab, on, "DangChon");
                p.tabButtons[i] = tab.gameObject.AddComponent<Button>();
                p.tabButtons[i].targetGraphic = hit;
                p.tabRects[i] = tab;
                p.tabIcons[i] = GS.IconImage(tab, "Icon", 24, 24, 36, 36, Icon(icons[i], 2.4f));
                var label = GS.FText(tab, "Chu", 76, 18, 200, 48, 30, true, Navy, TextAlignmentOptions.MidlineLeft, null, labels[i]);
                label.enableWordWrapping = false;
                p.tabLabels[i] = label;
                p.tabOn[i].enabled = i == 0;
                p.tabOff[i].enabled = i != 0;
            }
            p.tabOnMaterial = GS.OrangeOutline;
            p.tabOffMaterial = GS.Font.material;

            // Chấm đỏ Ø22 trên tab Tài khoản khi là khách (HANDOFF Đăng nhập mục 8.6): góc trên-phải tab, phải 14, trên 12.
            var dot = GS.Box(p.tabRects[3], "ChamDo", 284 - 14 - 22, 12, 22, 22);
            Place(dot, LoginKit.RedDot(), "Bg");
            dot.gameObject.SetActive(false);
            p.accountDot = dot.gameObject;
        }

        // ---------- Chân cột trái ----------

        private static void BuildFooter(RectTransform panel, SettingsPopup p)
        {
            // Màn hình chính: "Phiên bản x" + Điều khoản · Bảo mật, chữ 18, giữa cột (36…320), từ y 690.
            var footer = GS.Box(panel, "ChanMenu", 36, 690, 284, 64);
            p.menuFooter = footer.gameObject;
            p.versionText = GS.FText(footer, "PhienBan", 0, 0, 284, 30, 18, false, Faint, TextAlignmentOptions.Center, null,
                                     "Phiên bản " + PlayerSettings.bundleVersion);
            // Ghi công FMOD (giấy phép FMOD miễn phí, 30/11/2026): 2 dòng ngay trên "Phiên bản", trong khoảng trống dưới các tab;
            // con của chân cột nên ẩn theo lúc trong ván (chỗ đó là nút RỜI TRẬN).
            GS.FText(footer, "GhiCongFmod", 0, -48, 284, 44, 15, false, Faint, TextAlignmentOptions.Center, null,
                     "Made with FMOD Studio\nby Firelight Technologies Pty Ltd.");
            var links = SB.Hug(footer, "LienKet", 142, 31, 30, new Vector2(0.5f, 1f), null, 0, 0, 0, 0, 6);
            p.termsButton = LinkButton(links, "DieuKhoan", "Điều khoản");
            SB.HText(links, "Cham", "·", 18, false, Faint, null);
            p.privacyButton = LinkButton(links, "BaoMat", "Bảo mật");

            // Trong ván: RỜI TRẬN (36, 678) 284×80 bo 26 đỏ, icon cửa + mũi tên ra 34, chữ 32.
            var red = Btn("SetBtnRed80", "#FFB0A8", "#F25C5C", "#D93B3B", "#A82626", 80, 26, 7);
            p.leaveButton = SB.BigButton(panel, "NutRoiTran", 36, 678, 284, 80, red, 10, out var leave);
            SB.HIcon(leave, "Icon", Icon("logout", 3f), 34);
            SB.HText(leave, "Chu", "RỜI TRẬN", 32, true, White, GS.NavyOutline);
            p.leaveButton.gameObject.SetActive(false);
        }

        private static Button LinkButton(RectTransform parent, string name, string text)
        {
            var t = SB.HText(parent, name, text, 18, false, Muted, null);
            t.fontStyle |= FontStyles.Underline;
            t.raycastTarget = true;
            var b = t.gameObject.AddComponent<Button>();
            b.targetGraphic = t;
            return b;
        }

        // ============================================================
        //  TAB
        // ============================================================

        private static RectTransform Page(RectTransform content, string name)
        {
            var page = SB.Stretch(content, name);
            return page;
        }

        private static float RowY(int i, float top = 20f) => top + i * (RowH + RowGap);

        private static void Note(RectTransform page, float y, string text)
        {
            GS.FText(page, "GhiChu", 28, y, 804, 32, 19, false, Muted, TextAlignmentOptions.MidlineLeft, null, text);
        }

        private static GameObject BuildSoundPage(RectTransform content, SettingsPopup p)
        {
            var page = Page(content, "Trang_AmThanh");
            p.musicRow = Row(page, "NhacNen", RowY(0), "#B58CFF", "music", "musicOff", "Nhạc nền",
                             "Nhạc ở màn hình chính và trong ván", 390f, true, out var r1, out _);
            p.musicSlider = Slider(r1);
            p.sfxRow = Row(page, "HieuUng", RowY(1), "#5BBAF7", "sound", "soundOff", "Hiệu ứng âm thanh",
                           "Tung xúc xắc, đấu giá, nhận xu, bấm nút", 390f, true, out var r2, out _);
            p.sfxSlider = Slider(r2);
            p.vibrateRow = Row(page, "Rung", RowY(2), "#FF8FA3", "vibrate", "vibrateOff", "Rung",
                               "Rung nhẹ khi tung xúc xắc, thắng đấu giá, tới lượt bạn", 132f, true, out var r3, out _);
            p.vibrateSwitch = Switch(r3);
            Note(page, RowY(3), "Bấm vào biểu tượng tròn để bật / tắt nhanh từng mục.");
            return page.gameObject;
        }

        private static GameObject BuildGraphicsPage(RectTransform content, SettingsPopup p)
        {
            var page = Page(content, "Trang_DoHoa");
            Row(page, "ChatLuong", RowY(0), "#4FC896", "image", null, "Chất lượng",
                "Vừa: cân bằng giữa đẹp và mượt (khuyên dùng)", 328f, false, out var r1, out var qSub);
            p.qualitySub = qSub;
            p.qualitySegment = Segment(r1, "ChonChatLuong", RowRight - 328f, 26, new[] { "Thấp", "Vừa", "Cao" }, 104f);
            Row(page, "KhungHinh", RowY(1), "#5BBAF7", "gauge", null, "Khung hình",
                "60 hình/giây mượt hơn nhưng tốn pin hơn", 220f, false, out var r2, out _);
            p.fpsSegment = Segment(r2, "ChonKhungHinh", RowRight - 220f, 26, new[] { "30", "60" }, 104f);
            Note(page, RowY(2), "Lần đầu mở game, Chất lượng được chọn sẵn theo cấu hình máy.");
            return page.gameObject;
        }

        private static GameObject BuildGeneralPage(RectTransform content, SettingsPopup p)
        {
            var page = Page(content, "Trang_Chung");

            // Ngôn ngữ: ô chọn "Tiếng Việt ›" cao 60, lề 0 16 0 24, bo 22, viền 3 #A9BCD0, độ dày 4.
            Row(page, "NgonNgu", RowY(0), "#4FC896", "globe", null, "Ngôn ngữ", "Ngôn ngữ của chữ trong game", 200f, false, out var r1, out _);
            var select = SB.Hug(r1, "OChon", RowRight, 26, 60, new Vector2(1f, 1f),
                                Bake("SetSelect60", 56, 60, Slice.Horizontal,
                                     Raised(RR(0, 0, 56, 60, 22, Solid("#FFFFFF"), Solid("#A9BCD0"), 3), "#A9BCD0", 1f, 4)),
                                24, 16, 0, 0, 12);
            p.languageText = SB.HText(select, "Chu", "Tiếng Việt", 24, true, Navy, null);
            var chevron = SB.HIcon(select, "MuiTen", Icon("chevron", 3f), 26);
            chevron.color = Ink;
            p.languageButton = HugButton(select);

            p.notifyRow = Row(page, "ThongBao", RowY(1), "#FFB12E", "bell", "bellOff", "Thông báo",
                              "Lời mời kết bạn, lời mời vào ván, quà hằng ngày", 132f, true, out var r2, out _);
            p.notifySwitch = Switch(r2);

            var blue = Btn("SetBtnBlue60", "#9ED8FF", "#5BBAF7", "#3A9BE0", "#2A6FA8", 60, 22, 6);
            Row(page, "HuongDan", RowY(2), "#5BBAF7", "book", null, "Hướng dẫn chơi", "Mở lại danh sách 10 màn Hướng dẫn",
                150f, false, out var r3, out _);
            p.tutorialRow = r3.gameObject;
            p.tutorialButton = RowButton(r3, "NutXemLai", blue, "XEM LẠI");
            Row(page, "GopY", RowY(3), "#4FC896", "chat", null, "Hỗ trợ và góp ý", "Báo lỗi hoặc gửi ý kiến cho nhóm làm game",
                150f, false, out var r4, out _);
            p.feedbackRow = r4.gameObject;
            p.feedbackButton = RowButton(r4, "NutGui", blue, "GỬI");
            return page.gameObject;
        }

        private static GameObject BuildAccountPage(RectTransform content, SettingsPopup p)
        {
            var page = Page(content, "Trang_TaiKhoan");
            BuildProfileCard(page, p);

            // HANDOFF Đăng nhập mục 8.1: thẻ hồ sơ → thẻ Liên kết tài khoản (~170) → Đăng xuất → Xoá tài khoản, cách 14.
            const float linkTop = 20f + 150f + RowGap, linkH = 170f;
            p.linkCard = BuildLinkCard(page, linkTop, linkH);
            const float top = linkTop + linkH + RowGap;

            var blue = Btn("SetBtnBlue60", "#9ED8FF", "#5BBAF7", "#3A9BE0", "#2A6FA8", 60, 22, 6);
            var red = Btn("SetBtnRed60", "#FFB0A8", "#F25C5C", "#D93B3B", "#A82626", 60, 22, 6);
            Row(page, "DangXuat", RowY(0, top), "#8FA4BC", "logout", null, "Đăng xuất",
                "Lần sau cần đăng nhập lại mới vào được game", 190f, false, out var r2, out p.logoutSub);
            p.logoutButton = RowButton(r2, "NutDangXuat", blue, "ĐĂNG XUẤT");
            Row(page, "XoaTaiKhoan", RowY(1, top), "#F25C5C", "trash", null, "Xoá tài khoản",
                "Xoá vĩnh viễn tài khoản cùng Quýt, Ngọc và vật phẩm", 150f, false, out var r3, out _);
            p.deleteButton = RowButton(r3, "NutXoa", red, "XOÁ");
            return page.gameObject;
        }

        /// <summary>
        /// Thẻ "Liên kết tài khoản" (mục 8.3): nền trắng viền 2 #DCE5EF bo 24 độ dày 4, lề 14 / 22 / 16. Hàng đầu vòng
        /// Ø56 #5BBAF7 icon chìa khoá + tiêu đề 27 + dòng phụ 18; hàng ô cách 12: Google, Facebook, Apple (iOS), Email.
        /// </summary>
        private static LinkCard BuildLinkCard(RectTransform page, float y, float h)
        {
            var card = GS.Box(page, "TheLienKet", 20, y, RowW, h);
            Place(card, Bake("SetLinkCard", 64, 64, Slice.Full,
                             Raised(RR(0, 0, 64, 64, 24, Solid("#FFFFFF"), Solid("#DCE5EF"), 2), "#1E3A5F", 0.10f, 4)), "Nen");
            var c = card.gameObject.AddComponent<LinkCard>();

            var circle = GS.Box(card, "VongIcon", 22, 14, 56, 56);
            var ci = circle.gameObject.AddComponent<Image>();
            Apply(ci, Bake("SetIconCircle56", 56, 56, Slice.None,
                           Circle(0, 0, 56, Solid("#FFFFFF"), null, 0, Align.Inside, Inner("#000000", 0.14f, 0, -5, 0))));
            ci.color = Hex("#5BBAF7");
            ci.raycastTarget = false;
            GS.IconImage(circle, "Hinh", 13, 13, 30, 30, Icon("key", 2.3f));
            GS.FText(card, "TieuDe", 94, 12, RowW - 94 - 22, 34, 27, true, Navy, TextAlignmentOptions.MidlineLeft, null, "Liên kết tài khoản")
              .enableWordWrapping = false;
            c.sub = GS.FText(card, "MoTa", 94, 44, RowW - 94 - 22, 26, 18, false, Muted, TextAlignmentOptions.MidlineLeft, null,
                             "Liên kết thêm để vào game bằng cách nào cũng được.");
            c.sub.enableWordWrapping = false;

            // Hàng ô: cao 68 bo 18, chia đều, cách 12 (Apple ẩn thì 3 ô còn lại giãn ra).
            var row = GS.Box(card, "HangO", 22, 14 + 56 + 12, RowW - 44, 68);
            var hl = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            hl.spacing = 12;
            hl.childControlWidth = hl.childControlHeight = true;
            hl.childForceExpandWidth = hl.childForceExpandHeight = true;

            var linked = Bake("SetLinkTile_On", 48, 68, Slice.Horizontal, RR(0, 0, 48, 68, 18, Solid("#F2FCF7"), Solid("#4FC896"), 3));
            var unlinked = Bake("SetLinkTile_Off", 48, 68, Slice.Horizontal,
                                Raised(RR(0, 0, 48, 68, 18, Solid("#FFFFFF"), Solid("#5BBAF7"), 3), "#2A6FA8", 1f, 4));
            var mail = LoginKit.Icon("mail", 2.2f);
            (Coinpybara.Account.AuthProvider p, string name, Sprite logo)[] defs =
            {
                (Coinpybara.Account.AuthProvider.Google, "Google", LoginKit.Logo("Logo_Google.png")),
                (Coinpybara.Account.AuthProvider.Facebook, "Facebook", LoginKit.Logo("Logo_Facebook.png")),
                (Coinpybara.Account.AuthProvider.Apple, "Apple", LoginKit.Logo("Logo_Apple_Black.png")),
                (Coinpybara.Account.AuthProvider.Email, "Email", mail),
            };
            for (int i = 0; i < defs.Length; i++)
            {
                var tile = SB.HBox(row, "O_" + defs[i].name, 10, 68);
                tile.GetComponent<LayoutElement>().minWidth = 0f;
                var t = tile.gameObject.AddComponent<LinkTile>();
                t.provider = defs[i].p;
                t.background = Place(tile, unlinked, "Bg", raycast: true);
                t.background.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
                t.linkedSprite = linked.sprite;
                t.unlinkedSprite = unlinked.sprite;
                t.button = tile.gameObject.AddComponent<Button>();
                t.button.targetGraphic = t.background;

                var thl = tile.gameObject.AddComponent<HorizontalLayoutGroup>();
                thl.padding = new RectOffset(12, 10, 0, 0);
                thl.spacing = 10;
                thl.childAlignment = TextAnchor.MiddleLeft;
                thl.childControlWidth = thl.childControlHeight = true;
                thl.childForceExpandWidth = thl.childForceExpandHeight = false;
                var logo = SB.HIcon(tile, "Logo", defs[i].logo, 32);
                if (defs[i].p == Coinpybara.Account.AuthProvider.Email) logo.color = Ink;

                var col = new GameObject("Chu", typeof(RectTransform)).GetComponent<RectTransform>();
                col.SetParent(tile, false);
                col.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
                var cvl = col.gameObject.AddComponent<VerticalLayoutGroup>();
                cvl.childAlignment = TextAnchor.MiddleLeft;
                cvl.childControlWidth = cvl.childControlHeight = true;
                cvl.childForceExpandWidth = true;
                cvl.childForceExpandHeight = false;
                cvl.spacing = -6f;
                var nm = SB.HText(col, "Ten", defs[i].name, 19, true, Navy, null);
                nm.alignment = TextAlignmentOptions.MidlineLeft;
                var subRow = SB.HGroup(col, "Dong", 4);
                t.subCheck = SB.HIcon(subRow, "Tich", Icon("check", 3.4f), 15).gameObject;
                t.subCheck.GetComponent<Image>().color = Hex("#2F9C6C");
                t.sub = SB.HText(subRow, "Chu", "+ Liên kết", 15, true, Hex("#2A6FA8"), null);
                t.sub.alignment = TextAlignmentOptions.MidlineLeft;
                t.sub.overflowMode = TextOverflowModes.Ellipsis;
                t.sub.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
                t.subCheck.SetActive(false);
                c.tiles[i] = t;
            }
            return c;
        }

        /// <summary>
        /// Hộp THÊM EMAIL 760 rộng (mục 8.4), lề 30 / 40 / 32, cách 14, cao theo nội dung. Bước 2 xác minh bằng link trong thư
        /// (Firebase — không có ô mã).
        /// </summary>
        private static LinkEmailDialog BuildLinkEmail(RectTransform root, SettingsToast toast)
        {
            var host = SB.Stretch(root, "Hop_ThemEmail");
            GS.Dim(host, "PhuToi", Hex("#0A142E", 0.55f));
            var d = host.gameObject.AddComponent<LinkEmailDialog>();
            d.root = host.gameObject;
            d.toast = toast;

            var panel = GS.Box(host, "Panel", 0, 0, 760, 500);
            panel.anchorMin = panel.anchorMax = panel.pivot = new Vector2(0.5f, 0.5f);
            panel.anchoredPosition = Vector2.zero;
            var vl = panel.gameObject.AddComponent<VerticalLayoutGroup>();
            vl.padding = new RectOffset(40, 40, 30, 32);
            vl.spacing = 14;
            vl.childAlignment = TextAnchor.UpperCenter;
            vl.childControlWidth = vl.childControlHeight = true;
            vl.childForceExpandWidth = true;
            vl.childForceExpandHeight = false;
            panel.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            LoginKit.Background(panel, CreamPanel("SetDialog40", 40f), raycast: true);
            d.panel = panel;

            d.title = LoginKit.Title(panel, "THÊM EMAIL", 46, 56);

            var s1 = LoginKit.Column(panel, "Buoc1", 14, false);
            d.step1 = s1.gameObject;
            d.step1Description = LoginKit.Text(s1, "MoTa", "Dùng email và mật khẩu này để vào tài khoản trên máy khác.", 21, false, Ink, 30).gameObject;
            LoginKit.Text(s1, "NhanEmail", "Email", 22, true, Ink, 26, TextAlignmentOptions.BottomLeft);
            d.emailBox = LoginKit.Field(s1, "OEmail", "ten@gmail.com", type: TMP_InputField.ContentType.EmailAddress);
            LoginKit.Text(s1, "NhanMatKhau", "Mật khẩu", 22, true, Ink, 26, TextAlignmentOptions.BottomLeft);
            d.password = LoginKit.Password(s1, "OMatKhau", eye: false);
            d.checks = LoginKit.Checks(s1);

            var s2 = LoginKit.Column(panel, "Buoc2", 14, false);
            d.step2 = s2.gameObject;
            d.description = LoginKit.Text(s2, "MoTa", "Mở thư gửi tới … và bấm link xác minh, rồi bấm XÁC MINH.", 22, false, Ink, 64,
                                          TextAlignmentOptions.Center, true);
            d.description.lineSpacing = -18f;
            d.resend = LoginKit.Resend(s2, 20, Muted);
            s2.gameObject.SetActive(false);

            d.message = LoginKit.Message(panel);

            // HUỶ (xám) · TIẾP TỤC / XÁC MINH (xanh lá, mờ khi chưa đủ) — 260×76 cách 28.
            var row = LoginKit.CenterRow(panel, "HangNut", 84, 28);
            row.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.UpperCenter;
            d.cancelButton = LoginKit.FixedButton(row, "NutHuy", Gray76(), "HUỶ", 30, 260, 76, out _, out _);
            var on = Green76();
            var submit = LoginKit.FixedButton(row, "NutTiep", on, "TIẾP TỤC", 30, 260, 76, out var label, out var bg);
            d.submitButton = new Coinpybara.Login.ActionButton
            {
                button = submit, background = bg, on = on.sprite, off = GreenOff76().sprite,
                group = submit.gameObject.AddComponent<CanvasGroup>(), label = label,
            };
            host.gameObject.SetActive(false);
            return d;
        }

        /// <summary>Thẻ hồ sơ (20, 20) 820×150 bo 26, tím chéo 135°, độ dày 5 #4A2A9A, lề 24, các phần cách 22.</summary>
        private static void BuildProfileCard(RectTransform page, SettingsPopup p)
        {
            var card = GS.Box(page, "TheHoSo", 20, 20, RowW, 150);
            Place(card, Bake("SetProfileCard", RowW, 150, Slice.None,
                             Raised(RR(0, 0, RowW, 150, 26, V("#8C5BEA", "#6B44C2")).Diagonal(), "#4A2A9A", 1f, 5)), "Nen");

            // Ảnh đại diện Ø104 viền 5 trắng — cùng ảnh với khung người chơi màn hình chính.
            var avatar = GS.Box(card, "AnhDaiDien", 24, 23, 104, 104);
            var maskImg = avatar.gameObject.AddComponent<Image>();
            Apply(maskImg, Bake("SetCircle104", 104, 104, Slice.None, Circle(0, 0, 104, Solid("#FFFFFF"))));
            maskImg.raycastTarget = false;
            avatar.gameObject.AddComponent<Mask>().showMaskGraphic = true;
            var face = UIKit.LoadSprite(MainMenuBuilder.MenuSpriteDir + "Icon_Character.png")
                       ?? AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/Avatars/Avatar_0.png");
            GS.IconImage(avatar, "Anh", 0, 0, 104, 104, face);
            var ring = GS.Box(card, "Vien", 24, 23, 104, 104);
            Place(ring, Bake("SetRing104", 104, 104, Slice.None, Circle(0, 0, 104, null, Solid("#FFFFFF"), 5)), "Bg");

            // Cột chữ x 150: tên 40 (khung 64 = 1,6 em, lề 6 hai bên cho viền chữ loe ra), cách 6, hàng ID 44.
            const float colX = 150f, renameW = 140f;
            float colW = RowW - 24f - renameW - 22f - colX;
            // Ô cao 72 (> 1,6 em = 64): bằng sát 64 thì chế độ "…" của TMP xoá sạch cả dòng (tên không hiện, ảnh chụp 24/11).
            p.nameText = GS.FText(card, "Ten", colX - 6f, 14, colW + 12f, 72, 40, true, White, TextAlignmentOptions.MidlineLeft,
                                  GS.PurpleOutline, "Người chơi");
            p.nameText.enableWordWrapping = false;
            p.nameText.overflowMode = TextOverflowModes.Ellipsis;
            p.nameText.margin = new Vector4(6f, 0f, 6f, 0f);

            var idRow = SB.Hug(card, "HangID", colX, 88, 44, Vector2.up, null, 0, 0, 0, 0, 10);
            p.idText = SB.HText(idRow, "ID", "ID: 0000-0000", 22, true, Hex("#EDE4FF"), null);
            var copy = SB.HBox(idRow, "NutSaoChep", 44, 44);
            var copyBg = Place(copy, Bake("SetCopy44", 44, 44, Slice.None, RR(0, 0, 44, 44, 14, Solid("#FFFFFF", 0.18f), Solid("#FFFFFF", 0.7f), 2)),
                               "Bg", raycast: true);
            GS.IconImage(copy, "Icon", 10, 10, 24, 24, Icon("copy", 2.4f));
            p.copyIdButton = copy.gameObject.AddComponent<Button>();
            p.copyIdButton.targetGraphic = copyBg;

            // Nhãn "Tài khoản khách" (HANDOFF Đăng nhập mục 8.2): cao 36 bo 18 nền #FFE36A viền 2 #C25E00, chữ 18 #7A3E00.
            var tag = SB.Hug(idRow, "NhanKhach", 0, 0, 36, Vector2.up,
                             Bake("SetGuestTag36", 48, 36, Slice.Horizontal, RR(0, 0, 48, 36, 18, Solid("#FFE36A"), Solid("#C25E00"), 2)),
                             14, 14, 0, 0, 0, fit: false);
            SB.HText(tag, "Chu", "Tài khoản khách", 18, true, Hex("#7A3E00"), null);
            tag.gameObject.SetActive(false);
            p.guestTag = tag.gameObject;

            // ĐỔI TÊN xanh cao 60, lề 24, sát phải thẻ.
            var blue = Btn("SetBtnBlue60", "#9ED8FF", "#5BBAF7", "#3A9BE0", "#2A6FA8", 60, 22, 6);
            var rename = SB.Hug(card, "NutDoiTen", RowW - 24f, 45, 60, new Vector2(1f, 1f), blue, 24, 24, 0, 0, 0);
            SB.HText(rename, "Chu", "ĐỔI TÊN", 24, true, White, GS.NavyOutline);
            p.renameButton = HugButton(rename);
        }

        // ============================================================
        //  DÒNG + ĐIỀU KHIỂN
        // ============================================================

        /// <summary>
        /// Một dòng (20, y) 820×112 bo 24 nền trắng: vòng icon Ø68 màu theo dòng (là nút nếu <paramref name="iconButton"/>),
        /// cột chữ (tên 27 đậm + mô tả 18, tối đa 2 dòng), chừa <paramref name="controlW"/> bên phải cho điều khiển.
        /// </summary>
        private static SettingsRow Row(RectTransform page, string name, float y, string color, string icon, string iconOff,
                                       string title, string sub, float controlW, bool iconButton,
                                       out RectTransform row, out TextMeshProUGUI subText)
        {
            row = GS.Box(page, "Dong_" + name, 20, y, RowW, RowH);
            Place(row, Bake("SetRow", 64, 64, Slice.Full,
                            Raised(RR(0, 0, 64, 64, 24, Solid("#FFFFFF"), Solid("#DCE5EF"), 2), "#1E3A5F", 0.10f, 4)), "Nen");

            var circle = GS.Box(row, "VongIcon", RowPadX, (RowH - 68f) * 0.5f, 68, 68);
            var comp = circle.gameObject.AddComponent<SettingsRow>();
            comp.circle = circle.gameObject.AddComponent<Image>();
            Apply(comp.circle, Bake("SetIconCircle68", 68, 68, Slice.None,
                                    Circle(0, 0, 68, Solid("#FFFFFF"), null, 0, Align.Inside, Inner("#000000", 0.14f, 0, -5, 0))));
            comp.color = Hex(color);
            comp.circle.color = comp.color;
            comp.circle.raycastTarget = iconButton;
            comp.group = circle.gameObject.AddComponent<CanvasGroup>();
            comp.onSprite = Icon(icon, 2.3f);
            comp.offSprite = iconOff != null ? Icon(iconOff, 2.3f) : null;
            comp.glyph = GS.IconImage(circle, "Hinh", 16, 16, 36, 36, comp.onSprite);
            if (iconButton)
            {
                comp.button = circle.gameObject.AddComponent<Button>();
                comp.button.targetGraphic = comp.circle;
            }

            // Cột chữ giữa vòng icon và điều khiển, canh giữa dọc.
            float textW = RowRight - controlW - 20f - TextX;
            var col = GS.Box(row, "Chu", TextX, 0, textW, RowH);
            var vl = col.gameObject.AddComponent<VerticalLayoutGroup>();
            vl.childAlignment = TextAnchor.MiddleLeft;
            vl.childControlWidth = vl.childControlHeight = true;
            vl.childForceExpandWidth = true;
            vl.childForceExpandHeight = false;
            vl.spacing = -4f;   // Baloo cao dòng 1,6 em, mockup 1,15 / 1,3 → khít lại
            var t = SB.HText(col, "Ten", title, 27, true, Navy, null);
            t.alignment = TextAlignmentOptions.MidlineLeft;
            t.overflowMode = TextOverflowModes.Ellipsis;
            subText = SB.HText(col, "MoTa", sub, 18, false, Muted, null);
            subText.alignment = TextAlignmentOptions.TopLeft;
            subText.enableWordWrapping = true;
            subText.lineSpacing = -30f;   // 1,3 em
            subText.maxVisibleLines = 2;
            return comp;
        }

        /// <summary>Thanh trượt 300×44 + số 0–100 rộng 76 (cách 14), sát phải dòng.</summary>
        private static SettingsSlider Slider(RectTransform row)
        {
            float x = RowRight - 390f, y = (RowH - 44f) * 0.5f;
            var rt = GS.Box(row, "ThanhTruot", x, y, 300, 44);
            var hit = rt.gameObject.AddComponent<Image>();   // bấm vào cả dải cao 44, không chỉ ray 18
            hit.color = new Color(1f, 1f, 1f, 0f);
            var slider = rt.gameObject.AddComponent<UnityEngine.UI.Slider>();
            var view = rt.gameObject.AddComponent<SettingsSlider>();
            view.slider = slider;

            var track = GS.Box(rt, "Ray", 0, 13, 300, 18);
            Place(track, Bake("SetSliderTrack", 30, 18, Slice.Horizontal,
                              RR(0, 0, 30, 18, 9, Solid("#D3E0EE"), null, 0, Align.Inside, Inner("#1E3A5F", 0.12f, 0, 2, 0))), "Bg");
            // Phần đã kéo: ảnh đủ 300, vàng → cam theo chiều ngang, Image Filled (Slider đặt fillAmount). Mép cắt nằm dưới núm.
            var fillArea = GS.Box(rt, "VungDay", 0, 13, 300, 18);
            var fill = GS.Box(fillArea, "Day", 0, 0, 300, 18);
            Stretch(fill);
            var fillImg = fill.gameObject.AddComponent<Image>();
            Apply(fillImg, Bake("SetSliderFill300", 300, 18, Slice.None, RR(0, 0, 300, 18, 9, V("#FFD54A", "#FF9F2E")).Horizontal()));
            fillImg.type = Image.Type.Filled;
            fillImg.fillMethod = Image.FillMethod.Horizontal;
            fillImg.fillOrigin = (int)Image.OriginHorizontal.Left;
            fillImg.raycastTarget = false;
            view.fill = fill.gameObject;

            var handleArea = GS.Box(rt, "VungNum", 0, 0, 300, 44);
            // Slider neo núm theo chiều dọc 0…1 của vùng núm (cao 44) → sizeDelta.y = 40 − 44 cho núm Ø40 giữa dải.
            var knob = GS.Box(handleArea, "Num", 0, 0, 40, 40);
            knob.anchorMin = new Vector2(0f, 0f);
            knob.anchorMax = new Vector2(0f, 1f);
            knob.pivot = new Vector2(0.5f, 0.5f);
            knob.sizeDelta = new Vector2(40f, -4f);
            knob.anchoredPosition = Vector2.zero;
            Baked KnobSkin(string n, string border) => Bake(n, 40, 40, Slice.None,
                Raised(Circle(0, 0, 40, V("#FFFFFF", "#F1F4F8"), Solid(border), 4), "#1E3A5F", 0.25f, 3));
            var knobOn = KnobSkin("SetKnob_On", "#F08A12");
            var knobZero = KnobSkin("SetKnob_Zero", "#AEBBCA");
            view.knob = Place(knob, knobOn, "Bg");
            view.knobOn = knobOn.sprite;
            view.knobZero = knobZero.sprite;

            slider.fillRect = fill;
            slider.handleRect = knob;
            slider.targetGraphic = view.knob;
            slider.direction = UnityEngine.UI.Slider.Direction.LeftToRight;
            slider.minValue = 0f;
            slider.maxValue = 100f;
            slider.wholeNumbers = true;
            slider.transition = Selectable.Transition.None;
            slider.navigation = new Navigation { mode = Navigation.Mode.None };
            slider.SetValueWithoutNotify(80f);

            view.valueText = GS.FText(row, "So", x + 314f, y, 76, 44, 24, true, Navy, TextAlignmentOptions.MidlineRight, null, "80");
            view.valueText.enableWordWrapping = false;
            return view;
        }

        /// <summary>Công tắc 132×60 bo 30 viền 4, núm Ø44, sát phải dòng.</summary>
        private static SettingsSwitch Switch(RectTransform row)
        {
            var rt = GS.Box(row, "CongTac", RowRight - 132f, (RowH - 60f) * 0.5f, 132, 60);
            var view = rt.gameObject.AddComponent<SettingsSwitch>();
            var on = Bake("SetSwitch_On", 72, 60, Slice.Horizontal,
                          RR(0, 0, 72, 60, 30, V("#7EE0B5", "#4FC896"), Solid("#2F9C6C"), 4, Align.Inside, Inner("#000000", 0.10f, 0, 3, 0)));
            var off = Bake("SetSwitch_Off", 72, 60, Slice.Horizontal,
                           RR(0, 0, 72, 60, 30, Solid("#D3DCE6"), Solid("#AEBBCA"), 4, Align.Inside, Inner("#000000", 0.10f, 0, 3, 0)));
            view.background = Place(rt, on, "Bg", raycast: true);
            view.onSprite = on.sprite;
            view.offSprite = off.sprite;
            view.button = rt.gameObject.AddComponent<Button>();
            view.button.targetGraphic = view.background;

            view.label = GS.FText(rt, "Chu", 0, 0, 132, 60, 20, true, White, TextAlignmentOptions.MidlineLeft, null, "BẬT");
            view.label.enableWordWrapping = false;
            // Mockup đặt chữ / núm tính từ mép TRONG viền 4: chữ cách 16 → 20 từ mép ngoài; núm top 4 → y 8,
            // BẬT right 4 → x 132 − 4 − 4 − 44 = 80, TẮT left 4 → x 8 (trước đặt y 4 nên núm lệch lên, ảnh chụp 24/11).
            view.labelInset = 20f;
            view.label.margin = new Vector4(20f, 0f, 0f, 0f);

            var knob = GS.Box(rt, "Num", 80, 8, 44, 44);
            Place(knob, Bake("SetSwitchKnob", 44, 44, Slice.None,
                             Raised(Circle(0, 0, 44, V("#FFFFFF", "#F1F4F8")), "#1E3A5F", 0.25f, 3)), "Bg");
            view.knob = knob;
            view.knobOnX = 80f;
            view.knobOffX = 8f;
            return view;
        }

        /// <summary>Ô chọn một: hộp cao 60 padding 4 bo 30, lựa chọn cao 52 bo 26 cách 4, chữ 22.</summary>
        private static SettingsSegment Segment(RectTransform parent, string name, float x, float y, string[] labels, float optW)
        {
            float w = 8f + labels.Length * optW + (labels.Length - 1) * 4f;
            var rt = GS.Box(parent, name, x, y, w, 60);
            Place(rt, Bake("SetSegBox", 72, 60, Slice.Horizontal,
                           RR(0, 0, 72, 60, 30, Solid("#D3E0EE"), null, 0, Align.Inside, Inner("#1E3A5F", 0.12f, 0, 2, 0))), "Nen");
            var seg = rt.gameObject.AddComponent<SettingsSegment>();
            int n = labels.Length;
            seg.options = new Button[n];
            seg.selected = new Image[n];
            seg.labels = new TextMeshProUGUI[n];
            // Mặt cam cao 48 + độ dày 4 = 52 nằm gọn trong lòng hộp (lề 4 đều trên / dưới). Mockup để mặt 52 + bóng 4
            // nên bóng chạm sát đáy hộp, trông phình ra ngoài (ảnh chụp 24/11).
            const float face = 48f;
            var on = Bake("SetSegOn48", 64, face, Slice.Horizontal,
                          Raised(RR(0, 0, 64, face, 24, V("#FFE36A", "#FFB12E", "#F08A12"), Solid("#C25E00"), 3), "#C25E00", 1f, 4));
            for (int i = 0; i < n; i++)
            {
                var opt = GS.Box(rt, $"LuaChon_{i + 1}", 4f + i * (optW + 4f), 4, optW, 52);
                var hit = opt.gameObject.AddComponent<Image>();
                hit.color = new Color(1f, 1f, 1f, 0f);
                var faceBox = GS.Box(opt, "Mat", 0, 0, optW, face);
                seg.selected[i] = Place(faceBox, on, "DangChon");
                seg.selected[i].enabled = i == 0;
                seg.options[i] = opt.gameObject.AddComponent<Button>();
                seg.options[i].targetGraphic = hit;
                seg.labels[i] = GS.FText(opt, "Chu", 0, 0, optW, face, 22, true, Ink, TextAlignmentOptions.Center, null, labels[i]);
                seg.labels[i].enableWordWrapping = false;
            }
            seg.onMaterial = GS.OrangeOutline;
            seg.offMaterial = GS.Font.material;
            return seg;
        }

        /// <summary>Nút trong dòng: cao 60, rộng tối thiểu 150, lề ngang 22, chữ 24 trắng viền navy, sát phải dòng.</summary>
        private static Button RowButton(RectTransform row, string name, Baked bg, string label)
        {
            var rt = SB.Hug(row, name, RowRight, (RowH - 60f) * 0.5f, 60, new Vector2(1f, 1f), bg, 22, 22, 0, 0, 0);
            rt.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.MiddleCenter;
            rt.gameObject.AddComponent<LayoutElement>().minWidth = 150f;   // ưu tiên 1 > LayoutGroup → rộng = max(150, nội dung)
            SB.HText(rt, "Chu", label, 24, true, White, GS.NavyOutline);
            return HugButton(rt);
        }

        /// <summary>
        /// Biến khối co theo chữ (SB.Hug) thành nút. Nền do Hug đặt KHÔNG nhận chạm (raycastTarget = false) —
        /// phải bật lại, không thì Button không có gì để bấm (lỗi lần chạy đầu 24/11).
        /// </summary>
        internal static Button HugButton(RectTransform hug)
        {
            var bg = hug.GetChild(0).GetComponent<Image>();
            bg.raycastTarget = true;
            var b = hug.gameObject.AddComponent<Button>();
            b.targetGraphic = bg;
            return b;
        }

        // ============================================================
        //  HỘP PHỤ (nền tối, panel kem bo 40 giữa màn hình, nút đáy 260×76 cách 28)
        // ============================================================

        internal static RectTransform Dialog(RectTransform root, string name, float w, float h, out GameObject host)
        {
            var rt = SB.Stretch(root, name);
            host = rt.gameObject;
            GS.Dim(rt, "PhuToi", Hex("#0A142E", 0.55f));
            var frame = SB.CenteredFrame(rt, "Khung");
            var panel = GS.Box(frame, "Panel", (1920f - w) * 0.5f, (1080f - h) * 0.5f, w, h);
            Place(panel, CreamPanel("SetDialog40", 40f), "Nen", raycast: true);
            return panel;
        }

        /// <summary>Tiêu đề chữ 46 viền navy; <paramref name="centerY"/> = tâm dòng chữ theo mockup.</summary>
        internal static void DialogTitle(RectTransform panel, float w, float centerY, string text, out TextMeshProUGUI t)
        {
            t = GS.FText(panel, "TieuDe", 30, centerY - 37f, w - 60f, 74, 46, true, White, TextAlignmentOptions.Center, GS.NavyOutline, text);
            t.enableWordWrapping = false;
        }

        internal static Button DialogButton(RectTransform panel, string name, float x, float y, Baked bg, string label, out TextMeshProUGUI text)
        {
            var b = SB.BigButton(panel, name, x, y, 260, 76, bg, 0, out var c);
            text = SB.HText(c, "Chu", label, 30, true, White, GS.NavyOutline);
            return b;
        }

        internal static Baked Gray76() => Btn("SetBtnGray76", "#F4F7FA", "#DCE4EC", "#C9D3DE", "#8FA4BC", 76, 26, 7);
        internal static Baked Green76() => Btn("SetBtnGreen76", "#C4F5DF", "#7EE0B5", "#4FC896", "#2F9C6C", 76, 26, 7);
        /// <summary>Nút xanh lá khoá: CSS grayscale(1) của Green76 (thêm alpha 0,5 bằng CanvasGroup).</summary>
        internal static Baked GreenOff76() => Btn("SetBtnGreenOff76", Gray("#C4F5DF"), Gray("#7EE0B5"), Gray("#4FC896"), Gray("#2F9C6C"), 76, 26, 7);
        internal static Baked Blue76() => Btn("SetBtnBlue76", "#9ED8FF", "#5BBAF7", "#3A9BE0", "#2A6FA8", 76, 26, 7);
        internal static Baked Red76() => Btn("SetBtnRed76", "#FFB0A8", "#F25C5C", "#D93B3B", "#A82626", 76, 26, 7);

        /// <summary>ĐỔI TÊN 760×440, lề 30 / 40, cách 16.</summary>
        internal static RenameDialog BuildRename(RectTransform root)
        {
            const float w = 760f, h = 440f;
            var panel = Dialog(root, "Hop_DoiTen", w, h, out var host);
            var d = host.AddComponent<RenameDialog>();
            d.root = host;
            DialogTitle(panel, w, 30f + 26.5f, "ĐỔI TÊN", out _);
            GS.FText(panel, "DongPhu", 40, 99, w - 80f, 36, 22, false, Ink, TextAlignmentOptions.Center, null,
                     "Tên hiện ở hồ sơ, màn hình chính và trong ván");

            // Ô nhập cao 76 bo 24 nền trắng viền 3 (lỗi thì đỏ), chữ 32 đậm, lề 24 / 92, đếm "8/12" ở mép phải.
            Baked InputSkin(string n, string border) => Bake(n, 60, 76, Slice.Horizontal, RR(0, 0, 60, 76, 24, Solid("#FFFFFF"), Solid(border), 3));
            var normal = InputSkin("SetInput76", "#A9BCD0");
            var error = InputSkin("SetInput76_Err", "#E5485F");
            d.input = Input(panel, "ONhap", 40, 150, w - 80f, 76, normal, 32, true, new Vector4(24, 0, 92, 0), false, "", out d.inputBackground);
            d.inputNormal = normal.sprite;
            d.inputError = error.sprite;
            d.counter = GS.FText(panel, "Dem", w - 40f - 22f - 80f, 150, 80, 76, 22, true, Faint, TextAlignmentOptions.MidlineRight, null, "0/12");
            d.counter.enableWordWrapping = false;

            // Dòng báo giữa hộp: [dấu tích xanh 22] + chữ 21. Dấu tích là icon vì Baloo 2 không có ký tự ✓ (hiện ô vuông, 24/11).
            var hintRow = SB.Hug(panel, "DongBao", w * 0.5f, 242, 34, new Vector2(0.5f, 1f), null, 0, 0, 0, 0, 6);
            var check = SB.HIcon(hintRow, "Tich", Icon("check", 3.4f), 22);
            check.color = Hex("#2F9C6C");
            d.hintCheck = check.gameObject;
            d.hint = SB.HText(hintRow, "Chu", "", 21, false, Muted, null);
            check.gameObject.SetActive(false);

            float bx = (w - 548f) * 0.5f, by = h - 30f - 76f;
            d.cancelButton = DialogButton(panel, "NutHuy", bx, by, Gray76(), "HUỶ", out _);
            var on = Green76();
            d.saveButton = DialogButton(panel, "NutLuu", bx + 288f, by, on, "LƯU", out _);
            d.saveBackground = d.saveButton.transform.GetChild(0).GetComponent<Image>();
            d.saveOn = on.sprite;
            d.saveOff = GreenOff76().sprite;
            d.saveGroup = d.saveButton.gameObject.AddComponent<CanvasGroup>();

            host.SetActive(false);
            return d;
        }

        /// <summary>HỖ TRỢ VÀ GÓP Ý 1000×740.</summary>
        private static FeedbackDialog BuildFeedback(RectTransform root, SettingsToast toast)
        {
            const float w = 1000f, h = 740f;
            var panel = Dialog(root, "Hop_GopY", w, h, out var host);
            var d = host.AddComponent<FeedbackDialog>();
            d.root = host;
            d.toast = toast;
            DialogTitle(panel, w, 30f + 26.5f, "HỖ TRỢ VÀ GÓP Ý", out _);

            // Hàng Loại (y 99, cao 60): nhãn rộng 130 + ô chọn một (mỗi lựa chọn tối thiểu 140).
            GS.FText(panel, "NhanLoai", 40, 99, 130, 60, 24, true, Navy, TextAlignmentOptions.MidlineLeft, null, "Loại");
            d.typeSegment = Segment(panel, "ChonLoai", 40f + 130f + 20f, 99, new[] { "Báo lỗi", "Góp ý", "Khác" }, 140f);

            // Nội dung: nhãn + dòng đếm (y 175), ô nhập nhiều dòng cao 190 (y 219), bo 22, viền 3 #C9D8E8, chữ 22.
            GS.FText(panel, "NhanNoiDung", 40, 175, 300, 38, 24, true, Navy, TextAlignmentOptions.MidlineLeft, null, "Nội dung");
            d.counter = GS.FText(panel, "Dem", w - 40f - 560f, 177, 560, 36, 20, true, Faint, TextAlignmentOptions.MidlineRight, null, "0/500");
            d.counter.enableWordWrapping = false;
            var box = Bake("SetTextArea", 76, 76, Slice.Full, RR(0, 0, 76, 76, 22, Solid("#FFFFFF"), Solid("#C9D8E8"), 3));
            d.input = Input(panel, "ONhap", 40, 219, w - 80f, 190, box, 22, false, new Vector4(20, 16, 20, 16), true,
                            "Bạn gặp lỗi gì? Lỗi xảy ra lúc nào, ở màn nào?", out _);
            d.placeholder = (TextMeshProUGUI)d.input.placeholder;

            // Ô tích 38×38 bo 10 + chữ 21 (y 425).
            var attach = GS.Box(panel, "GuiKem", 40, 425, w - 80f, 38);
            var hit = attach.gameObject.AddComponent<Image>();
            hit.color = new Color(1f, 1f, 1f, 0f);
            d.attachButton = attach.gameObject.AddComponent<Button>();
            d.attachButton.targetGraphic = hit;
            var boxOn = Bake("SetCheck38_On", 38, 38, Slice.None, RR(0, 0, 38, 38, 10, Solid("#4FC896"), Solid("#2F9C6C"), 3));
            var boxOff = Bake("SetCheck38_Off", 38, 38, Slice.None, RR(0, 0, 38, 38, 10, Solid("#FFFFFF"), Solid("#A9BCD0"), 3));
            d.attachBox = GS.IconImage(attach, "O", 0, 0, 38, 38, boxOn.sprite);
            d.attachBox.preserveAspect = false;
            d.attachOn = boxOn.sprite;
            d.attachOff = boxOff.sprite;
            d.attachCheck = GS.IconImage(attach, "Tich", 7, 7, 24, 24, Icon("check", 4f)).gameObject;
            GS.FText(attach, "Chu", 52, 0, w - 80f - 52f, 38, 21, false, Ink, TextAlignmentOptions.MidlineLeft, null,
                     "Gửi kèm thông tin máy (phiên bản game, loại máy) để nhóm dễ tìm lỗi").enableWordWrapping = false;

            GS.FText(panel, "GhiChu", 40, 479, w - 80f, 32, 20, false, Muted, TextAlignmentOptions.MidlineLeft, null,
                     "Nhóm làm game sẽ trả lời bạn qua Hộp thư trong game.");

            float bx = (w - 548f) * 0.5f, by = h - 30f - 76f;
            d.cancelButton = DialogButton(panel, "NutHuy", bx, by, Gray76(), "HUỶ", out _);
            var on = Green76();
            d.sendButton = DialogButton(panel, "NutGui", bx + 288f, by, on, "GỬI", out _);
            d.sendBackground = d.sendButton.transform.GetChild(0).GetComponent<Image>();
            d.sendOn = on.sprite;
            d.sendOff = GreenOff76().sprite;
            d.sendGroup = d.sendButton.gameObject.AddComponent<CanvasGroup>();

            host.SetActive(false);
            return d;
        }

        /// <summary>NGÔN NGỮ 640×500: danh sách dòng cao 84 cách 12 (dựng từ dòng mẫu), ghi chú, XONG.</summary>
        private static LanguageDialog BuildLanguage(RectTransform root)
        {
            const float w = 640f, h = 500f;
            var panel = Dialog(root, "Hop_NgonNgu", w, h, out var host);
            var d = host.AddComponent<LanguageDialog>();
            d.root = host;
            DialogTitle(panel, w, 30f + 26.5f, "NGÔN NGỮ", out _);

            var list = GS.Box(panel, "DanhSach", 40, 99, w - 80f, 180);
            var vl = list.gameObject.AddComponent<VerticalLayoutGroup>();
            vl.spacing = 12;
            vl.childAlignment = TextAnchor.UpperLeft;
            vl.childControlWidth = vl.childControlHeight = true;
            vl.childForceExpandWidth = true;
            vl.childForceExpandHeight = false;
            d.list = list;

            const float rw = w - 80f;
            var row = GS.Box(list, "DongMau", 0, 0, rw, 84);
            var le = row.gameObject.AddComponent<LayoutElement>();
            le.minHeight = le.preferredHeight = 84;
            var r = row.gameObject.AddComponent<LanguageRow>();
            var hit = row.gameObject.AddComponent<Image>();
            hit.color = new Color(1f, 1f, 1f, 0f);
            r.button = row.gameObject.AddComponent<Button>();
            r.button.targetGraphic = hit;
            r.group = row.gameObject.AddComponent<CanvasGroup>();
            r.normalBackground = Place(row, Bake("SetLangRow", 64, 64, Slice.Full, RR(0, 0, 64, 64, 24, Solid("#FFFFFF"), Solid("#DCE5EF"), 2)), "Thuong");
            r.selectedBackground = Place(row, Bake("SetLangRow_On", 64, 64, Slice.Full,
                Raised(RR(0, 0, 64, 64, 24, Solid("#F2FCF7"), Solid("#4FC896"), 3), "#2F9C6C", 1f, 4)), "DangChon");
            var col = GS.Box(row, "Chu", 24, 0, rw - 24f - 42f - 24f - 12f, 84);
            var cl = col.gameObject.AddComponent<VerticalLayoutGroup>();
            cl.childAlignment = TextAnchor.MiddleLeft;
            cl.childControlWidth = cl.childControlHeight = true;
            cl.childForceExpandWidth = true;
            cl.childForceExpandHeight = false;
            cl.spacing = -8f;
            r.nameText = SB.HText(col, "Ten", "Tiếng Việt", 28, true, Navy, null);
            r.nameText.alignment = TextAlignmentOptions.MidlineLeft;
            r.subText = SB.HText(col, "Phu", "Đang dùng", 18, false, Muted, null);
            r.subText.alignment = TextAlignmentOptions.MidlineLeft;
            var markOn = Bake("SetMark42_On", 42, 42, Slice.None, Circle(0, 0, 42, Solid("#4FC896"), Solid("#2F9C6C"), 3));
            var markOff = Bake("SetMark42_Off", 42, 42, Slice.None, Circle(0, 0, 42, Solid("#FFFFFF"), Solid("#C9D3DE"), 3));
            r.mark = GS.IconImage(row, "Vong", rw - 24f - 42f, 21, 42, 42, markOn.sprite);
            r.mark.preserveAspect = false;
            r.markOn = markOn.sprite;
            r.markOff = markOff.sprite;
            r.check = GS.IconImage(row, "Tich", rw - 24f - 42f + 8f, 29, 26, 26, Icon("check", 4f)).gameObject;
            d.rowTemplate = r;

            GS.FText(panel, "GhiChu", 40, 295, w - 80f, 32, 20, false, Muted, TextAlignmentOptions.Center, null,
                     "Đổi ngôn ngữ có tác dụng ngay, không cần mở lại game.");
            d.doneButton = DialogButton(panel, "NutXong", (w - 260f) * 0.5f, h - 30f - 76f, Blue76(), "XONG", out _);

            host.SetActive(false);
            return d;
        }

        /// <summary>Hộp hỏi 720×340, lề 34 / 40, cách 12: tiêu đề 46, nội dung 24 #3B5675, nút trái xanh, phải đỏ.</summary>
        private static ConfirmDialog BuildConfirm(RectTransform root)
        {
            const float w = 720f, h = 340f;
            var panel = Dialog(root, "Hop_Hoi", w, h, out var host);
            var d = host.AddComponent<ConfirmDialog>();
            d.root = host;
            DialogTitle(panel, w, 34f + 27.5f, "Về màn hình chính?", out d.title);
            d.body = GS.FText(panel, "NoiDung", 40, 98, w - 80f, 76, 24, false, Ink, TextAlignmentOptions.Top, null,
                              "Ván đang chơi sẽ không được lưu.");
            d.body.lineSpacing = -25f;   // 1,35 em
            float bx = (w - 548f) * 0.5f, by = h - 34f - 76f;
            d.noButton = DialogButton(panel, "NutKhong", bx, by, Blue76(), "Ở LẠI", out d.noLabel);
            d.yesButton = DialogButton(panel, "NutCo", bx + 288f, by, Red76(), "VỀ MENU", out d.yesLabel);
            host.SetActive(false);
            return d;
        }

        /// <summary>Thông báo nhanh: pill rộng 700, cao tối thiểu 64, đầu màn hình (y 30), navy 95% viền 3 #FFD54A, chữ 24.</summary>
        internal static void BuildToast(RectTransform root, SettingsToast toast)
        {
            var frame = SB.Stretch(root, "ThongBao");
            var pill = GS.Box(frame, "Pill", 0, 30, 700, 64);
            // Neo vào mép trên-giữa toàn màn hình để màn tỉ lệ rộng (20:9, cao 965) không bị cắt mất phần đầu.
            pill.anchorMin = pill.anchorMax = new Vector2(0.5f, 1f);
            pill.pivot = new Vector2(0.5f, 1f);
            pill.anchoredPosition = new Vector2(0f, -30f);
            Place(pill, Bake("SetToast", 76, 76, Slice.Full, RR(0, 0, 76, 76, 32, Solid("#1E3A5F", 0.95f), Solid("#FFD54A"), 3)), "Bg")
                .gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            var vl = pill.gameObject.AddComponent<VerticalLayoutGroup>();
            vl.padding = new RectOffset(24, 24, 6, 6);
            vl.childAlignment = TextAnchor.MiddleCenter;
            vl.childControlWidth = vl.childControlHeight = true;
            vl.childForceExpandWidth = true;
            vl.childForceExpandHeight = false;
            pill.gameObject.AddComponent<LayoutElement>().minHeight = 64f;
            pill.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var text = SB.HText(pill, "Chu", "", 24, true, White, null);
            text.alignment = TextAlignmentOptions.Center;
            text.enableWordWrapping = true;
            toast.pill = pill.gameObject;
            toast.text = text;
            pill.gameObject.SetActive(false);
        }

        // ============================================================
        //  HÌNH + Ô NHẬP
        // ============================================================

        /// <summary>Panel kem như pop-up Nhiệm vụ: trắng → #FFF9EF → #F5EFE8, viền 4 #A9BCD0 80%, độ dày 10 navy 35%.</summary>
        internal static Baked CreamPanel(string name, float r)
        {
            float s = r * 2f + 16f;
            return Bake(name, s, s, Slice.Full,
                        Raised(RR(0, 0, s, s, r, SK.Cream.Fill, Solid("#A9BCD0", 0.8f), 4), "#0A142E", 0.35f, 10));
        }

        /// <summary>Nút × tròn 76 hồng, viền 4 #C2405E, độ dày 6; dấu × trắng nét 4 (khung 24, icon 34) — như Kho đồ nhưng bóng là đế đặc.</summary>
        internal static Baked CloseButton76()
        {
            const float k = 34f / 24f, o = (76f - 34f) * 0.5f;
            Vector2 P(float x, float y) => new Vector2(o + x * k, o + y * k);
            var layers = new List<Layer>(Raised(RR(0, 0, 76, 76, 38, SK.Pink.Fill, Solid("#C2405E"), 4), "#C2405E", 1f, 6));
            layers.Add(Lines(4f * k, Solid("#FFFFFF"), new[] { P(6, 6), P(18, 18) }, new[] { P(18, 6), P(6, 18) }));
            return Bake("SetClose76", 76, 76, Slice.None, layers.ToArray());
        }

        /// <summary>Nút gradient 3 điểm, viền 4, độ dày (bóng đặc màu viền) dy — cắt ngang, Image cao đúng h.</summary>
        internal static Baked Btn(string name, string a, string b, string c, string border, float h, float r, float dy)
        {
            float w = r * 2f + 12f;
            return Bake(name, w, h, Slice.Horizontal, Raised(RR(0, 0, w, h, r, V(a, b, c), Solid(border), 4), border, 1f, dy));
        }

        /// <summary>
        /// Mặt + "độ dày" (bóng đặc 0 dy 0): vẽ bóng thành một lớp đặc NẰM DƯỚI mặt (kiểu đế + mặt của nút ván đấu).
        /// Không dùng Drop: Drop chỉ tô phần ngoài hình, ở mép khử răng cưa hai lớp cùng mờ một nửa → hở một đường sáng
        /// giữa mặt và bóng (ảnh chụp lần chạy đầu 24/11).
        /// </summary>
        internal static Layer[] Raised(Layer face, string shadowHex, float shadowA, float dy)
        {
            var r = face.rect;
            var shadow = face.circle
                ? Circle(r.x, r.y + dy, r.width, Solid(shadowHex, shadowA))
                : RR(r.x, r.y + dy, r.width, r.height, face.radius, Solid(shadowHex, shadowA));
            return new[] { shadow, face };
        }

        /// <summary>CSS grayscale(1) của một màu hex.</summary>
        internal static string Gray(string hex)
        {
            var c = Hex(hex);
            float l = 0.2126f * c.r + 0.7152f * c.g + 0.0722f * c.b;
            return "#" + ColorUtility.ToHtmlStringRGB(new Color(l, l, l));
        }

        /// <summary>Icon nét trắng từ path của mockup, vẽ khung 64 (ảnh 128×128), nét <paramref name="stroke"/> trên khung 24.</summary>
        private static Sprite Icon(string key, float stroke)
        {
            const float size = 64f, k = size / 24f;
            return Bake($"SetIcon_{key}_{stroke:0.0}".Replace(',', '.'), size, size, Slice.None,
                        Lines(stroke * k, Solid("#FFFFFF"), SvgPath.Parse(Paths[key], k, Vector2.zero))).sprite;
        }

        private static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }

        /// <summary>
        /// Ô nhập TMP (TMP_DefaultControls) đặt theo toạ độ mockup: nền <paramref name="bg"/>, chữ navy,
        /// lề trong (trái, trên, phải, dưới) = <paramref name="pad"/>.
        /// </summary>
        internal static TMP_InputField Input(RectTransform parent, string name, float x, float y, float w, float h, Baked bg,
                                            float size, bool extraBold, Vector4 pad, bool multiline, string placeholder, out Image bgImage)
        {
            var go = TMP_DefaultControls.CreateInputField(new TMP_DefaultControls.Resources());
            go.name = name;
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(x, -y);
            rt.sizeDelta = new Vector2(w, h);
            bgImage = go.GetComponent<Image>();
            Apply(bgImage, bg);

            var field = go.GetComponent<TMP_InputField>();
            field.lineType = multiline ? TMP_InputField.LineType.MultiLineNewline : TMP_InputField.LineType.SingleLine;
            field.richText = false;
            field.pointSize = size;
            field.caretColor = Navy;
            field.customCaretColor = true;
            field.caretWidth = 3;
            field.selectionColor = Hex("#8FD3FF", 0.6f);

            var area = field.textViewport;
            area.anchorMin = Vector2.zero;
            area.anchorMax = Vector2.one;
            area.offsetMin = new Vector2(pad.x, pad.w);
            area.offsetMax = new Vector2(-pad.z, -pad.y);

            foreach (var t in go.GetComponentsInChildren<TextMeshProUGUI>(true))
            {
                t.font = GS.Font;
                t.fontSharedMaterial = GS.Font.material;
                t.fontSize = size;
                t.fontStyle = extraBold ? FontStyles.Bold : FontStyles.Normal;
                t.color = Navy;
                t.alignment = multiline ? TextAlignmentOptions.TopLeft : TextAlignmentOptions.MidlineLeft;
                t.enableWordWrapping = multiline;
                t.richText = false;
            }
            if (field.placeholder is TextMeshProUGUI ph)
            {
                ph.text = placeholder;
                ph.color = Faint;
                ph.fontStyle = FontStyles.Normal;
            }
            return field;
        }
    }
}
