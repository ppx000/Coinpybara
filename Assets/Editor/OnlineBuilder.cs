using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Coinpybara.Characters;
using Coinpybara.Loading;
using Coinpybara.Menu;
using Coinpybara.Online;
using Coinpybara.Profile;
using Coinpybara.UI;
using static Coinpybara.EditorTools.FigmaSkin;
using static Coinpybara.EditorTools.OnlineKit;
using GS = Coinpybara.EditorTools.GameplaySkin;
using SB = Coinpybara.EditorTools.ShopBuilder;
using SP = Coinpybara.EditorTools.SettingsPopupBuilder;

namespace Coinpybara.EditorTools
{
    /// <summary>
    /// Menu Coinpybara ▸ Dựng giao diện online (Docs/HANDOFF_Coinpybara_ChoiOnline_v2.md, mockup Docs/online-mockup-v2/).
    /// Dựng các prefab nạp lúc chạy từ Assets/Resources/Online/:
    ///   • CapyRig — cụm capy-trên-mây cho CapyPortrait (Phòng chờ, Hồ sơ);
    ///   • OnlineMenu — pop-up CHẾ ĐỘ, màn GHÉP BÀN, thông báo nhỏ tự mờ, hộp "Phòng đã đóng" (màn hình chính);
    ///   • ProfilePopup — Hồ sơ người chơi (của mình có nút LỊCH SỬ ĐẤU);
    ///   • MatchHistoryPopup — Lịch sử đấu 20 ván gần nhất (K33), mở từ Hồ sơ của mình;
    ///   • OnlineMatchHud — chỉ báo mạng, rớt mạng, hộp Rời ván (trong ván online);
    ///   • ResumeMatch — màn Vào lại (màn Loading).
    /// Cần có trước: font (Đặt font chữ), mây + mô hình capy (Dựng sân đấu), ảnh màn hình chính / Cửa hàng / Thành tựu / Cài đặt.
    /// Chạy xong thì chạy Coinpybara ▸ Dựng Phòng chờ và Dựng màn hình chính.
    /// </summary>
    internal static class OnlineBuilder
    {
        private const string Who = "OnlineBuilder";
        internal const string PrefabDir = "Assets/Resources/Online";

        private const int MenuSort = 70, ProfileSort = 650, HistorySort = 660, HudSort = 620, ResumeSort = 800;

        /// <summary>Nền huy hiệu hạng 1..4: vàng, bạc, đồng, xám — dùng cho phong độ trong Hồ sơ và Lịch sử đấu.</summary>
        private static readonly string[] RankColors = { "#FFB020", "#A9BCD0", "#D9925A", "#E6EDF5" };

        [MenuItem("Coinpybara/Dựng giao diện online", false, 32)]
        private static void Build()
        {
            if (GS.Font == null)
            {
                Debug.LogError($"[{Who}] Thiếu font {UIKit.FontPath} — chạy Coinpybara ▸ Công cụ lẻ ▸ Đặt font chữ trước.");
                return;
            }
            UIKit.EnsureFolder(PrefabDir);
            using (Output(OnlineKit.OutDir))
            {
                if (!BuildCapyRig()) return;
                BuildOnlineMenu();
                BuildProfile();
                BuildHistory();
                BuildHud();
                BuildResume();
            }
            AssetDatabase.SaveAssets();
            Debug.Log($"<color=#FFB347>[{Who}] Xong.</color> Prefab trong {PrefabDir}. " +
                      "Chạy tiếp Coinpybara ▸ Dựng Phòng chờ và Dựng màn hình chính.");
        }

        // ============================================================
        //  CỤM CAPY 3D
        // ============================================================

        /// <summary>
        /// Cụm mây + capy dựng bằng MainMenuBuilder.BuildCapyRig, bỏ phần kéo-xoay (không dùng trong ảnh) và bồng bềnh 3D
        /// (ô UI tự bồng bềnh cả capy lẫn vương miện).
        /// </summary>
        private static bool BuildCapyRig()
        {
            var preview = EditorSceneManager.NewPreviewScene();
            try
            {
                var holder = new GameObject("Holder");
                SceneManager.MoveGameObjectToScene(holder, preview);
                var stage = MainMenuBuilder.BuildCapyRig(preview, holder.transform, 0f);
                var rig = stage.gameObject;
                Object.DestroyImmediate(rig.GetComponent<MenuCapySpin>());
                Object.DestroyImmediate(rig.GetComponent<BoxCollider>());
                var so = new SerializedObject(stage);
                so.FindProperty("hitBox").objectReferenceValue = null;
                so.ApplyModifiedPropertiesWithoutUndo();
                var rider = rig.GetComponent<Coinpybara.Player.CapyCloudRider>();
                if (rider != null) rider.bobHeight = 0f;
                rig.transform.SetParent(null, false);
                rig.name = "CapyRig";
                var saved = PrefabUtility.SaveAsPrefabAsset(rig, $"{PrefabDir}/CapyRig.prefab");
                if (saved == null)
                {
                    Debug.LogError($"[{Who}] Không lưu được {PrefabDir}/CapyRig.prefab.");
                    return false;
                }
                return true;
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(preview);
            }
        }

        // ============================================================
        //  MÀN HÌNH CHÍNH: CHẾ ĐỘ + GHÉP BÀN + THÔNG BÁO + PHÒNG ĐÃ ĐÓNG
        // ============================================================

        private static void BuildOnlineMenu()
        {
            var root = CanvasRoot("OnlineMenu", MenuSort);
            var menu = root.gameObject.AddComponent<OnlineMenu>();
            menu.modeSelect = BuildModeSelect(root);
            menu.matchmaking = BuildMatchmaking(root);
            menu.roomClosed = Dialog(root, "Hop_PhongDaDong", 800, 0.55f, false, "Phòng đã đóng", 46,
                                     "Phòng chờ quá lâu mà chưa xuất phát nên đã tự đóng.", 27,
                                     new[] { ("OK", Kind.Orange) }, 32, 34, 40);
            menu.toast = Toast(Frame(root, "KhungThongBao"));
            menu.loadingScene = System.IO.Path.GetFileNameWithoutExtension(LoadingBuilder.ScenePath);
            SavePrefab<OnlineMenu>(root.gameObject, $"{PrefabDir}/OnlineMenu.prefab");
        }

        // ---------- Pop-up CHẾ ĐỘ (Main.dc.html): 1500×780 tại (322, 92) ----------

        private static ModeSelectPopup BuildModeSelect(RectTransform root)
        {
            var host = SB.Stretch(root, "CheDo");
            var p = host.gameObject.AddComponent<ModeSelectPopup>();
            p.root = host.gameObject;
            Dim(host, 0.55f, out p.outsideButton, true);
            var frame = Frame(host);
            var panel = GS.Box(frame, "Panel", 322, 92, 1500, 780);
            Place(panel, SP.CreamPanel("OnPanel44", 44f), "Nen", raycast: true);

            Centered(panel, "TieuDe", 0, 28 + 28, 1500, 56, true, White, "CHẾ ĐỘ", true);
            var close = GS.Box(panel, "NutDong", 1400, 22, 76, 76);
            var closeBg = Place(close, SP.CloseButton76(), "Bg", raycast: true);
            p.closeButton = close.gameObject.AddComponent<Button>();
            p.closeButton.targetGraphic = closeBg;

            p.optionOn = OptionSprite(true, "#964600");
            p.optionOff = OptionSprite(false, null);

            // 3 thẻ 440×540 cách 30, bắt đầu x 56, y 130.
            var quick = Card(panel, "GhepNhanh", 56, "#FFD27A", "#FF9F2E", "#F28A12", "#C96A0C");
            var tag = SB.Hug(quick, "DeXuat", 440 - 22, 22, 34, new Vector2(1f, 1f),
                             Bake("OnTagWhite", 44, 34, Slice.Horizontal, RR(0, 0, 44, 34, 16, Solid("#FFFFFF"))), 14, 14, 0, 0, 0);
            SB.HText(tag, "Chu", "ĐỀ XUẤT", 20, true, Hex("#C96A0C"), null);
            Picture(quick, "Anh", 145, 52, 150, 150, Existing("Assets/Sprites/UI/Gameplay/Icon_Dice.png", "Dựng Canvas UI"));
            Centered(quick, "Ten", 0, 218 + 28.6f, 440, 52, true, White, "Ghép nhanh", true);
            p.quick.description = Desc(quick, 283, "#5A2A00", "Tự tìm 3 người chơi khác\nrồi vào ván ngay.");
            p.quick.descriptionFormat = "Tự tìm {0} người chơi khác\nrồi vào ván ngay.";
            p.quick.inkOff = Hex("#5A2A00");
            Picker(quick, p.quick, 362, p.optionOff);
            p.findButton = CardButton(quick, "NutTimVan", "TÌM VÁN", "#C96A0C", "#964600");

            var room = Card(panel, "LapDoi", 56 + 470, "#A9DEFF", "#6EC6FF", "#3FA9F0", "#2A7FC0");
            Picture(room, "CapyGa", 115, 42 + 14, 130, 130, Existing("Assets/Sprites/UI/Shop/Char_CapyGa.png", "Dựng màn Cửa hàng"));
            Picture(room, "CapyCaSau", 115 + 70, 42, 140, 140, Existing("Assets/Sprites/UI/Shop/Char_CapyCaSau.png", "Dựng màn Cửa hàng"));
            Centered(room, "Ten", 0, 224 + 28.6f, 440, 52, true, White, "Lập đội", true);
            Desc(room, 295, "#0F3558", "Mở ngay một phòng riêng, rủ bạn bè hoặc ghép thêm người.");
            // Chỉ nút MỞ PHÒNG bấm được và xám khi bấm, như TÌM VÁN / CHƠI NGAY (user chốt 30/11/2026 — trước cả thẻ là nút,
            // bấm nền thẻ cũng mở phòng và nền thẻ xám).
            // Đang chờ máy chủ mở phòng thì chữ thành "ĐANG MỞ…" và nút xám (ModeSelectPopup.SetRoomBusy — Đợt 3, 30/11/2026).
            p.roomCard = CardButton(room, "NutMoPhong", "MỞ PHÒNG", "#2A7FC0", "#144678", out p.roomLabel);

            var bots = Card(panel, "ChoiVoiMay", 56 + 940, "#C4F5DF", "#7EE0B5", "#4FC896", "#2F9C6C");
            Picture(bots, "Anh", 145, 52, 150, 150, Existing("Assets/Sprites/UI/MainMenu/Mode_Normal.png", "Dựng màn hình chính"));
            Centered(bots, "Ten", 0, 218 + 28.6f, 440, 52, true, White, "Chơi với máy", true);
            // Rà lỗi 02/12 K3 (user chốt): Chơi với máy chạy trên máy chủ, không có mạng thì không vào được — bỏ "không cần mạng".
            p.bots.description = Desc(bots, 283, "#0E4A31", "Đấu 3 máy ngay,\nkhông chờ ghép.");
            p.bots.descriptionFormat = "Đấu {0} máy ngay,\nkhông chờ ghép.";
            p.bots.inkOff = Hex("#0E4A31");
            Picker(bots, p.bots, 362, p.optionOff);
            p.playBotsButton = CardButton(bots, "NutChoiNgay", "CHƠI NGAY", "#2F9C6C", "#145A3C");

            host.gameObject.SetActive(false);
            return p;
        }

        private static RectTransform Card(RectTransform panel, string name, float x, string a, string b, string c, string border)
        {
            var card = GS.Box(panel, name, x, 130, 440, 540);
            Place(card, Bake($"OnCard_{name}", 440, 540, Slice.None,
                             SP.Raised(RR(0, 0, 440, 540, 36, V(a, 0f, b, 0.55f, c, 1f), Solid(border), 4), border, 1f, 10)), "Nen");
            return card;
        }

        private static TextMeshProUGUI Desc(RectTransform card, float y, string color, string text)
        {
            var t = Text(card, "MoTa", 30, y, 380, 70, 25, false, Hex(color), TextAlignmentOptions.Top, text);
            t.lineSpacing = -30f;   // 1,3 em
            return t;
        }

        /// <summary>Hàng chọn số người: 3 nút cao 58 chia đều (rộng 120, cách 10).</summary>
        private static void Picker(RectTransform card, ModeSelectPopup.SizePicker p, float y, Sprite off)
        {
            for (int i = 0; i < 3; i++)
            {
                var opt = GS.Box(card, $"Chon_{i + 2}", 30 + i * 130, y, 120, 58);
                var bg = opt.gameObject.AddComponent<Image>();
                bg.sprite = off;
                bg.type = Image.Type.Sliced;
                bg.pixelsPerUnitMultiplier = Scale;
                p.backgrounds[i] = bg;
                p.options[i] = opt.gameObject.AddComponent<Button>();
                p.options[i].targetGraphic = bg;
                p.options[i].transition = Selectable.Transition.None;
                p.labels[i] = Text(opt, "Chu", 0, 0, 120, 58, 26, true, p.inkOff, TextAlignmentOptions.Center, $"{i + 2} người");
                p.labels[i].enableWordWrapping = false;
            }
        }

        /// <summary>Đang chọn: nền #1E3A5F viền trắng 4 + độ dày 4. Chưa chọn: nền trắng 25%, viền trắng 70% dày 3.</summary>
        private static Sprite OptionSprite(bool on, string shade)
        {
            const float w = 56f, h = 58f, r = 20f;
            if (on)
                return Bake("OnOption_On", w, h, Slice.Horizontal,
                            SP.Raised(RR(0, 0, w, h, r, Solid("#1E3A5F"), Solid("#FFFFFF"), 4), shade, 0.4f, 4)).sprite;
            return Bake("OnOption_Off", w, h, Slice.Horizontal, RR(0, 0, w, h, r, Solid("#FFFFFF", 0.25f), Solid("#FFFFFF", 0.7f), 3)).sprite;
        }

        /// <summary>Nút trắng đáy thẻ: cách đáy 26, trái/phải 30, cao 70, bo 24, độ dày 5.</summary>
        private static Button CardButton(RectTransform card, string name, string label, string ink, string shade)
            => CardButton(card, name, label, ink, shade, out _);

        private static Button CardButton(RectTransform card, string name, string label, string ink, string shade, out TextMeshProUGUI text)
        {
            var bg = Bake($"OnCardBtn_{shade.Substring(1)}", 60, 70, Slice.Horizontal,
                          SP.Raised(RR(0, 0, 60, 70, 24, Solid("#FFFFFF")), shade, 0.35f, 5));
            return Button(card, name, 30, 540 - 26 - 70, 380, 70, bg, label, 32, Hex(ink), out text);
        }

        // ---------- GHÉP BÀN (GhepNhanh.dc.html): 1400×780 tại (372, 92) ----------

        private static MatchmakingOverlay BuildMatchmaking(RectTransform root)
        {
            var host = SB.Stretch(root, "GhepBan");
            var o = host.gameObject.AddComponent<MatchmakingOverlay>();
            o.root = host.gameObject;
            Dim(host, 0.6f, out _, false);
            var frame = Frame(host);
            var panel = GS.Box(frame, "Panel", 372, 92, 1400, 780);
            Place(panel, SP.CreamPanel("OnPanel44", 44f), "Nen", raycast: true);

            o.title = Centered(panel, "TieuDe", 0, 28 + 28, 1400, 56, true, White, "ĐANG GHÉP BÀN", true);

            // Đồng hồ: viên cao 60, đệm 28, icon QuestClock 36 + chữ 34.
            o.clockNavy = Bake("OnClockNavy", 72, 60, Slice.Horizontal, RR(0, 0, 72, 60, 30, V("#24477A", "#1E3A5F"))).sprite;
            o.clockRed = Bake("OnClockRed", 72, 60, Slice.Horizontal, RR(0, 0, 72, 60, 30, V("#F06A84", "#C2405E"))).sprite;
            var clock = SB.Hug(panel, "DongHo", 700, 104, 60, new Vector2(0.5f, 1f), null, 28, 28, 0, 0, 12);
            o.clockPill = GS.Box(clock, "Nen", 0, 0, 10, 60).gameObject.AddComponent<Image>();
            o.clockPill.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            var cpr = o.clockPill.rectTransform;
            cpr.anchorMin = Vector2.zero; cpr.anchorMax = Vector2.one; cpr.offsetMin = cpr.offsetMax = Vector2.zero;
            o.clockPill.sprite = o.clockNavy;
            o.clockPill.type = Image.Type.Sliced;
            o.clockPill.pixelsPerUnitMultiplier = Scale;
            o.clockPill.raycastTarget = false;
            SB.HIcon(clock, "Icon", Existing("Assets/Sprites/UI/Shop/Generated/QuestClock.png", "Dựng màn Cửa hàng"), 36);
            o.clockText = SB.HText(clock, "Chu", "0:00", 34, true, White, null);

            // Ghế 292×340.
            var cardNormal = Bake("OnSeatCard", 80, 80, Slice.Full,
                                  SP.Raised(RR(0, 0, 80, 80, 32, Solid("#FFFFFF"), Solid("#D9E4EF"), 4), "#D9E4EF", 1f, 6));
            var cardReady = Bake("OnSeatCardReady", 80, 340, Slice.Horizontal,
                                 SP.Raised(RR(0, 0, 80, 340, 32, V("#C4F5DF", "#7EE0B5"), Solid("#2F9C6C"), 4), "#2F9C6C", 1f, 6));
            var dashed = DashedRing("OnDashed150", 150, 5, Hex("#A9BCD0"), Hex("#FFFFFF", 0.4f)).sprite;
            for (int i = 0; i < 4; i++)
            {
                var seat = GS.Box(panel, $"Ghe_{i + 1}", 70 + i * 322, 200, 292, 340);
                var v = seat.gameObject.AddComponent<MatchSeatView>();
                // Hai ảnh cùng bo / viền / độ dày nên cùng lề bóng — đổi sprite không lệch.
                v.card = Place(seat, cardNormal, "The");
                v.cardNormal = cardNormal.sprite;
                v.cardReady = cardReady.sprite;

                Avatar(seat, "AnhDaiDien", 71, 70, 150, 13, out v.avatarRing, out v.avatar, out var av);
                v.filled = av.gameObject;
                var empty = GS.Box(seat, "Trong", 71, 70, 150, 150);
                v.empty = empty.gameObject;
                GS.IconImage(empty, "NetDut", 0, 0, 150, 150, dashed).preserveAspect = false;
                Spinner(empty, "VongXoay", 45, 45, 60, 3f, "#6EC6FF", 1.4f);
                v.nameText = Text(seat, "Ten", 6, 228, 280, 56, 32, true, Navy, TextAlignmentOptions.Center, "Đang tìm…");
                v.nameText.enableWordWrapping = false;
                o.seats[i] = v;
                empty.gameObject.SetActive(false);
            }

            // Dòng trạng thái (x 170, y 580, rộng 1060) + thanh cao 22.
            o.hint = Text(panel, "TrangThai", 170, 578, 760, 38, 24, false, Ink, TextAlignmentOptions.MidlineLeft, "Đang tìm bạn cùng bàn xứng tầm…");
            o.hint.enableWordWrapping = false;
            o.counter = Text(panel, "Dem", 930, 578, 300, 38, 24, false, Ink, TextAlignmentOptions.MidlineRight, "1/4 người");
            o.counter.enableWordWrapping = false;
            var track = GS.Box(panel, "Thanh", 170, 622, 1060, 22);
            Place(track, Bake("OnBarTrack", 40, 22, Slice.Horizontal, RR(0, 0, 40, 22, 11, Solid("#DCE5EF"))), "Nen");
            var fill = GS.Box(track, "Day", 0, 0, 1060, 22);
            fill.anchorMin = Vector2.zero; fill.anchorMax = new Vector2(0.25f, 1f); fill.pivot = new Vector2(0f, 0.5f);
            fill.offsetMin = fill.offsetMax = Vector2.zero;
            o.barFill = fill;
            o.barImage = fill.gameObject.AddComponent<Image>();
            o.barSearch = Bake("OnBarSearch", 1060, 22, Slice.Horizontal, RR(0, 0, 1060, 22, 11, V("#FFD54A", "#FF9F2E")).Horizontal()).sprite;
            o.barRed = Bake("OnBarRed", 40, 22, Slice.Horizontal, RR(0, 0, 40, 22, 11, Solid("#F06A84"))).sprite;
            o.barGreen = Bake("OnBarGreen", 40, 22, Slice.Horizontal, RR(0, 0, 40, 22, 11, Solid("#7EE0B5"))).sprite;
            o.barImage.sprite = o.barSearch;
            o.barImage.type = Image.Type.Sliced;
            o.barImage.pixelsPerUnitMultiplier = Scale;
            o.barImage.raycastTarget = false;

            // Nút: HUỶ GHÉP (xám 360×76 tại 520, 672) · SẴN SÀNG (xanh lá 400×84 tại 500, 668).
            o.cancelButton = Button(panel, "NutHuyGhep", 520, 672, 360, 76, Btn(Kind.Gray, 76, 26, 6), "HUỶ GHÉP", 32, Navy, out _);
            var readyOn = Btn(Kind.Green, 84, 28, 7);
            var readyDone = Btn(Kind.Done, 84, 28, 7);
            o.readyButton = Button(panel, "NutSanSang", 500, 668, 400, 84, readyOn, "SẴN SÀNG", 34, null, out o.readyLabel);
            o.readyBackground = (Image)o.readyButton.targetGraphic;
            o.readyOn = readyOn.sprite;
            o.readyDone = readyDone.sprite;
            o.readyButton.transition = Selectable.Transition.None;
            o.readyButton.gameObject.SetActive(false);

            host.gameObject.SetActive(false);
            return o;
        }

        // ============================================================
        //  HỒ SƠ (HoSo.dc.html): 1800×860 tại (172, 50)
        // ============================================================

        private static void BuildProfile()
        {
            var root = CanvasRoot("ProfilePopup", ProfileSort);
            var p = root.gameObject.AddComponent<ProfilePopup>();
            var host = SB.Stretch(root, "HoSo");
            p.root = host.gameObject;
            Dim(host, 0.55f, out p.outsideButton, true);
            var frame = Frame(host);
            var panel = GS.Box(frame, "Panel", 172, 50, 1800, 860);
            Place(panel, SP.CreamPanel("OnPanel44", 44f), "Nen", raycast: true);

            // ---------- Cột trái 600×804 tại (24, 24) ----------
            var col = GS.Box(panel, "CotTrai", 24, 24, 600, 804);
            Place(col, Bake("OnProfileCol", 600, 804, Slice.None,
                            RR(0, 0, 600, 804, 34, V("#B58CFF", 0f, "#8FB8FF", 0.45f, "#6EC6FF", 1f), Solid("#FFFFFF"), 4,
                               Align.Inside, Inner("#1E3A5F", 0.25f, 0, -60, 120))), "Nen");
            var clip = GS.Box(col, "Cat", 4, 4, 592, 796);
            clip.gameObject.AddComponent<RectMask2D>();
            var deco1 = GS.IconImage(clip, "Tron1", -64, 56, 260, 260, Disc(260));
            deco1.color = new Color(1f, 1f, 1f, 0.18f);
            var deco2 = GS.IconImage(clip, "Tron2", 592 - 300 + 76, 216, 300, 300, Disc(300));
            deco2.color = new Color(1f, 1f, 1f, 0.14f);
            var podium = GS.Box(col, "Buc", 110, 520, 380, 110);
            Place(podium, Podium("OnPodium380", 380, 110, false), "Bg");
            var bob = GS.Box(col, "BongBenh", 0, 0, 600, 640);
            var bu = bob.gameObject.AddComponent<BobUI>();
            bu.height = 12f;
            var portraitRt = GS.Box(bob, "Capy", 70, 90, 460, 460);
            var raw = portraitRt.gameObject.AddComponent<RawImage>();
            raw.raycastTarget = false;
            p.portrait = portraitRt.gameObject.AddComponent<CapyPortrait>();

            var nameRow = SB.Hug(col, "HangTen", 300, 640, 100, new Vector2(0.5f, 1f), null, 0, 0, 0, 0, 12);
            p.nameText = SB.HText(nameRow, "Ten", "Người chơi", 60, true, White, GS.NavyOutline);
            var pen = SB.HBox(nameRow, "NutDoiTen", 52, 52);
            var penBg = Place(pen, Bake("OnPen52", 52, 52, Slice.None,
                                        SP.Raised(Circle(0, 0, 52, V("#FFD27A", "#FF9F2E"), Solid("#C96A0C"), 3), "#C96A0C", 1f, 4)), "Bg", raycast: true);
            GS.IconImage(pen, "Icon", 13, 13, 26, 26, Stroke("pen", PathPen, 3f));
            p.renameButton = pen.gameObject.AddComponent<Button>();
            p.renameButton.targetGraphic = penBg;

            var idPill = SB.Hug(col, "ID", 300, 736, 36, new Vector2(0.5f, 1f),
                                Bake("OnIdPill", 44, 36, Slice.Horizontal, RR(0, 0, 44, 36, 16, Solid("#1E3A5F", 0.55f))), 16, 16, 0, 0, 10);
            p.idText = SB.HText(idPill, "Chu", "ID 000 000", 22, false, White, null);
            SB.HIcon(idPill, "Chep", Existing("Assets/Sprites/UI/Settings/Generated/SetIcon_copy_2.4.png", "Dựng pop-up Cài đặt"), 22);
            p.idButton = SP.HugButton(idPill);

            var close = GS.Box(panel, "NutDong", 1700, 22, 76, 76);
            var closeBg = Place(close, SP.CloseButton76(), "Bg", raycast: true);
            p.closeButton = close.gameObject.AddComponent<Button>();
            p.closeButton.targetGraphic = closeBg;

            // ---------- Nút LỊCH SỬ ĐẤU (K33, chỉ hồ sơ của mình): khoảng trống bên phải khối hạng, mép phải cách nút đóng 20 ----------
            p.historyButton = HugButton(panel, "NutLichSu", 1680, 48, 60, new Vector2(1f, 1f),
                                        WhiteBtn("OnOutlineBlue60", "#2A7FC0", 60, 22, 3, 0), 24, 0, out var history);
            SB.HText(history, "Chu", "LỊCH SỬ ĐẤU", 26, true, Hex("#2A7FC0"), null);

            // ---------- Hạng (chỗ giữ) ----------
            // Chưa có chế độ Xếp hạng: chỉ VIỀN khiên bậc thấp nhất (Rank_Dong_Ghost — viền, mặt trong gần trong suốt, không sao),
            // tô xanh xám như chữ "HẠNG MÙA NÀY" (ảnh gốc trắng, nền kem thì không thấy). User chốt 30/11/2026.
            var khien = Picture(panel, "KhienHang", 660, 26, 104, 104, Existing("Assets/Sprites/UI/Achievements/Rank_Dong_Ghost.png", "Dựng màn Thành tựu"));
            khien.color = Hex("#6E86A6");
            Text(panel, "NhanHang", 782, 38, 300, 30, 22, false, Hex("#6E86A6"), TextAlignmentOptions.MidlineLeft, "HẠNG MÙA NÀY").enableWordWrapping = false;
            p.rankName = Text(panel, "TenHang", 782, 58, 300, 62, 44, true, Hex("#C98A00"), TextAlignmentOptions.MidlineLeft, "Vàng II");
            p.rankName.enableWordWrapping = false;
            p.rankNext = Text(panel, "LenHang", 966, 49, 240, 32, 20, false, Hex("#6E86A6"), TextAlignmentOptions.MidlineLeft, "Lên Vàng I");
            p.rankPoints = Text(panel, "DiemHang", 1206, 49, 120, 32, 20, false, Hex("#6E86A6"), TextAlignmentOptions.MidlineRight, "64/100");
            var rTrack = GS.Box(panel, "ThanhHang", 966, 85, 360, 18);
            Place(rTrack, Bake("OnRankTrack", 30, 18, Slice.Horizontal, RR(0, 0, 30, 18, 9, Solid("#E6DCC8"))), "Nen");
            var rFill = GS.Box(rTrack, "Day", 0, 0, 360, 18);
            rFill.anchorMin = Vector2.zero; rFill.anchorMax = new Vector2(0.64f, 1f); rFill.offsetMin = rFill.offsetMax = Vector2.zero;
            var rImg = rFill.gameObject.AddComponent<Image>();
            rImg.sprite = Bake("OnRankFill", 360, 18, Slice.Horizontal, RR(0, 0, 360, 18, 9, V("#FFD54A", "#FF9F2E")).Horizontal()).sprite;
            rImg.type = Image.Type.Sliced;
            rImg.pixelsPerUnitMultiplier = Scale;
            rImg.raycastTarget = false;
            p.rankFill = rFill;

            // ---------- 6 ô số liệu (lưới 3×2 tại 660, 146; ô 358×128 cách 18) ----------
            (string label, string bg, string border, string icon, string iconPath)[] stats =
            {
                ("Ván đã chơi", "#FFF3DC", "#F2C27A", "#FF9F2E", "Assets/Sprites/UI/Shop/Generated/QuestIcon_play.png"),
                ("Lần về nhất", "#FFF6CC", "#F2D46A", "#F2B400", "Assets/Sprites/UI/Shop/Generated/QuestIcon_trophy.png"),
                ("Tỉ lệ về nhất", "#E7F6FF", "#9FD4F7", "#3FA9F0", "Assets/Sprites/UI/Shop/Generated/AchIcon_crown.png"),
                ("Bảo vật đã gom", "#E8FBF2", "#9FE3C3", "#3FBF86", "Assets/Sprites/UI/Shop/Generated/AchIcon_box.png"),
                ("Phiên đấu giá thắng", "#F2ECFF", "#CDB6FF", "#9A6CF2", "Assets/Sprites/UI/Shop/Generated/QuestIcon_gavel.png"),
                ("Ngày ghé liên tiếp", "#FFEDF1", "#FFC2CE", "#F06A84", "Assets/Sprites/UI/Shop/Generated/AchIcon_flame.png"),
            };
            for (int i = 0; i < 6; i++)
            {
                var s = stats[i];
                var cell = GS.Box(panel, $"SoLieu_{i + 1}", 660 + (i % 3) * 376, 146 + (i / 3) * 146, 358, 128);
                Place(cell, Bake($"OnStat_{s.bg.Substring(1)}", 76, 76, Slice.Full, RR(0, 0, 76, 76, 26, Solid(s.bg), Solid(s.border), 3)), "Nen");
                var box = GS.Box(cell, "OIcon", 22, 28, 72, 72);
                Place(box, Bake($"OnStatIcon_{s.icon.Substring(1)}", 72, 72, Slice.None,
                                SP.Raised(RR(0, 0, 72, 72, 22, Solid(s.icon)), "#0A142E", 0.18f, 4)), "Bg");
                GS.IconImage(box, "Icon", 14, 14, 44, 44, Existing(s.iconPath, "Dựng màn Cửa hàng / Dựng màn Thành tựu"));
                p.statValues[i] = Text(cell, "So", 112, 10, 230, 72, 44, true, Navy, TextAlignmentOptions.MidlineLeft, "0");
                p.statValues[i].enableWordWrapping = false;
                Text(cell, "Nhan", 112, 70, 240, 36, 22, false, Ink, TextAlignmentOptions.MidlineLeft, s.label).enableWordWrapping = false;
            }

            // ---------- Phong độ (660, 438) 1110×76 ----------
            var formBox = GS.Box(panel, "PhongDo", 660, 438, 1110, 76);
            Place(formBox, WhiteBox(), "Nen");
            Text(formBox, "TieuDe", 24, 0, 500, 76, 28, true, Navy, TextAlignmentOptions.MidlineLeft, "Phong độ 5 ván gần đây").enableWordWrapping = false;
            for (int r = 0; r < 4; r++) p.formSprites[r] = Bake($"OnForm{r + 1}", 56, 56, Slice.None, Circle(0, 0, 56, Solid(RankColors[r]))).sprite;
            for (int i = 0; i < 5; i++)
            {
                var dot = GS.Box(formBox, $"Van_{i + 1}", 758 + i * 68, 10, 56, 56);
                var img = dot.gameObject.AddComponent<Image>();
                img.sprite = p.formSprites[0];
                img.raycastTarget = false;
                var label = Text(dot, "Chu", 0, 0, 56, 56, 22, true, White, TextAlignmentOptions.Center, "#1");
                label.enableWordWrapping = false;
                p.form[i] = new ProfilePopup.FormDot { root = dot.gameObject, background = img, label = label };
            }

            // ---------- Đang diện (660, 540) 546×288 ----------
            var equip = GS.Box(panel, "DangDien", 660, 540, 546, 288);
            Place(equip, WhiteBox(), "Nen");
            Text(equip, "TieuDe", 22, 18, 300, 42, 28, true, Navy, TextAlignmentOptions.MidlineLeft, "Đang diện").enableWordWrapping = false;
            p.changeOutfitButton = HugButton(equip, "NutDoiDo", 546 - 22, 18, 42, new Vector2(1f, 1f),
                                             WhiteBtn("OnOutlineBlue42", "#2A7FC0", 42, 16, 3, 0), 16, 0, out var outfit);
            SB.HText(outfit, "Chu", "ĐỔI ĐỒ", 20, true, Hex("#2A7FC0"), null);
            Tile(equip, 0, "#FFF3DC", "#FFE2B0", 110, 110, out p.characterImage, out p.characterName);
            Tile(equip, 1, "#FFF6CC", "#FFE27A", 112, 112, out p.diceImage, out p.diceName);
            Tile(equip, 2, "#E7F6FF", "#B6E2FF", 70, 116, out p.backImage, out p.backName);

            // ---------- Thành tựu (1224, 540) 546×288 ----------
            var ach = GS.Box(panel, "ThanhTuu", 1224, 540, 546, 288);
            Place(ach, WhiteBox(), "Nen");
            Text(ach, "TieuDe", 22, 18, 300, 42, 28, true, Navy, TextAlignmentOptions.MidlineLeft, "Thành tựu").enableWordWrapping = false;
            (string name, string top, string bottom, string emblem)[] areas =
            {
                ("Sưu Tầm", "#E8FBF2", "#C4F5DF", "Emblem_SuuTam"),
                ("Dấu Chân", "#E7F6FF", "#B6E2FF", "Emblem_DauChan"),
                ("Vinh Quang", "#F2ECFF", "#DCCBFF", "Emblem_VinhQuang"),
            };
            for (int i = 0; i < 3; i++)
            {
                var a = areas[i];
                var tile = GS.Box(ach, $"Khu_{i + 1}", 22 + i * 172, 72, 158, 186);
                Place(tile, Bake($"OnTile_{a.top.Substring(1)}", 158, 186, Slice.None, RR(0, 0, 158, 186, 22, V(a.top, a.bottom))), "Nen");
                Picture(tile, "Huy", 27, 10, 104, 104, Existing($"Assets/Sprites/UI/Achievements/{a.emblem}.png", "Dựng màn Thành tựu"));
                Text(tile, "Ten", 0, 112, 158, 34, 21, true, Navy, TextAlignmentOptions.Center, a.name).enableWordWrapping = false;
                p.areaDone[i] = Text(tile, "Xong", 0, 142, 158, 32, 20, false, Ink, TextAlignmentOptions.Center, "0/9");
                p.areaDone[i].enableWordWrapping = false;
            }

            p.shopCatalog = AssetDatabase.LoadAssetAtPath<Coinpybara.Shop.ShopCatalog>(ShopBuilder.CatalogPath);
            if (p.shopCatalog == null) Debug.LogError($"[{Who}] Chưa có {ShopBuilder.CatalogPath} — chạy Coinpybara ▸ Dựng màn Cửa hàng rồi chạy lại menu này.");
            p.achievementCatalog = AssetDatabase.LoadAssetAtPath<Coinpybara.Achievements.AchievementCatalog>(AchievementBuilder.CatalogPath);
            if (p.achievementCatalog == null) Debug.LogError($"[{Who}] Chưa có {AchievementBuilder.CatalogPath} — chạy Coinpybara ▸ Dựng màn Thành tựu rồi chạy lại menu này.");

            p.renameDialog = SP.BuildRename(root);
            host.gameObject.SetActive(true);   // ProfilePopup.Awake tự tắt
            SavePrefab<ProfilePopup>(root.gameObject, $"{PrefabDir}/ProfilePopup.prefab");
        }

        // ============================================================
        //  LỊCH SỬ ĐẤU (K33) — giao diện tạm, 1800×860 tại (172, 50) như Hồ sơ
        // ============================================================

        private static void BuildHistory()
        {
            const float rowW = 1690f, rowH = 128f;
            var root = CanvasRoot("MatchHistoryPopup", HistorySort);
            var p = root.gameObject.AddComponent<MatchHistoryPopup>();
            var host = SB.Stretch(root, "LichSu");
            p.root = host.gameObject;
            Dim(host, 0.55f, out p.outsideButton, true);
            var frame = Frame(host);
            var panel = GS.Box(frame, "Panel", 172, 50, 1800, 860);
            Place(panel, SP.CreamPanel("OnPanel44", 44f), "Nen", raycast: true);

            Text(panel, "TieuDe", 48, 20, 800, 88, 52, true, Navy, TextAlignmentOptions.MidlineLeft, "LỊCH SỬ ĐẤU").enableWordWrapping = false;
            Text(panel, "PhuDe", 52, 104, 800, 42, 24, false, Hex("#6E86A6"), TextAlignmentOptions.MidlineLeft, "20 ván gần nhất").enableWordWrapping = false;

            var close = GS.Box(panel, "NutDong", 1700, 22, 76, 76);
            var closeBg = Place(close, SP.CloseButton76(), "Bg", raycast: true);
            p.closeButton = close.gameObject.AddComponent<Button>();
            p.closeButton.targetGraphic = closeBg;

            // ---------- Danh sách: cuộn dọc, 48..1752 × 160..830 ----------
            var scroll = GS.Box(panel, "DanhSach", 48, 160, 1704, 670);
            var hit = scroll.gameObject.AddComponent<Image>();
            hit.color = new Color(1f, 1f, 1f, 0f);
            scroll.gameObject.AddComponent<RectMask2D>();
            var sr = scroll.gameObject.AddComponent<ScrollRect>();
            sr.horizontal = false;
            sr.movementType = ScrollRect.MovementType.Clamped;
            var content = GS.Box(scroll, "NoiDung", 0, 0, 1704, 670);
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.offsetMin = new Vector2(0f, content.offsetMin.y);
            content.offsetMax = new Vector2(0f, content.offsetMax.y);
            content.anchoredPosition = Vector2.zero;
            var vl = content.gameObject.AddComponent<VerticalLayoutGroup>();
            vl.spacing = 12;
            vl.padding = new RectOffset(0, 14, 4, 12);   // 14 bên phải = chỗ ngón tay kéo, dòng rộng đúng rowW
            vl.childAlignment = TextAnchor.UpperLeft;
            vl.childControlWidth = vl.childControlHeight = true;
            vl.childForceExpandWidth = true;
            vl.childForceExpandHeight = false;
            content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            sr.viewport = scroll;
            sr.content = content;
            p.scroll = sr;
            p.content = content;

            // ---------- Dòng mẫu (nhân bản lúc chạy) 1690×128: giờ + chế độ · hạng của mình · 4 ô người chơi ----------
            var rt = GS.Box(content, "DongMau", 0, 0, rowW, rowH);
            var le = rt.gameObject.AddComponent<LayoutElement>();
            le.preferredHeight = le.minHeight = rowH;
            var row = rt.gameObject.AddComponent<MatchHistoryRow>();
            Place(rt, Bake("OnHistRow", 64, 64, Slice.Full, RR(0, 0, 64, 64, 24, Solid("#FFFFFF"), Solid("#DCE5EF"), 2)), "Nen");
            row.timeText = Text(rt, "Gio", 24, 16, 260, 50, 30, true, Navy, TextAlignmentOptions.MidlineLeft, "01/01 00:00");
            row.modeText = Text(rt, "CheDo", 24, 66, 260, 44, 24, false, Ink, TextAlignmentOptions.MidlineLeft, "Online");
            row.myRankText = Text(rt, "Hang", 290, 32, 190, 64, 36, true, Navy, TextAlignmentOptions.MidlineLeft, "Hạng 1/4");
            row.timeText.enableWordWrapping = row.modeText.enableWordWrapping = row.myRankText.enableWordWrapping = false;
            row.cellNormal = Bake("OnHistCell", 64, 64, Slice.Full, RR(0, 0, 64, 64, 20, Solid("#F3F7FC"), Solid("#DCE5EF"), 2)).sprite;
            row.cellMine = Bake("OnHistCellMine", 64, 64, Slice.Full, RR(0, 0, 64, 64, 20, Solid("#FFF3C4"), Solid("#F2B400"), 3)).sprite;
            for (int r = 0; r < 4; r++) row.rankSprites[r] = Bake($"OnForm{r + 1}", 56, 56, Slice.None, Circle(0, 0, 56, Solid(RankColors[r]))).sprite;
            for (int i = 0; i < 4; i++)
            {
                var cell = GS.Box(rt, $"Ghe_{i + 1}", 500 + i * 296, 14, 284, 100);
                var c = new MatchHistoryRow.PlayerCell { root = cell.gameObject };
                c.background = Place(cell, Bake("OnHistCell", 64, 64, Slice.Full, RR(0, 0, 64, 64, 20, Solid("#F3F7FC"), Solid("#DCE5EF"), 2)), "Nen");
                var badge = GS.Box(cell, "Huy", 12, 28, 44, 44);
                c.badge = badge.gameObject.AddComponent<Image>();
                c.badge.sprite = row.rankSprites[0];
                c.badge.raycastTarget = false;
                c.rank = Text(badge, "Chu", 0, 0, 44, 44, 24, true, White, TextAlignmentOptions.Center, "1");
                c.rank.enableWordWrapping = false;
                c.playerName = Text(cell, "Ten", 64, 8, 212, 48, 26, true, Navy, TextAlignmentOptions.MidlineLeft, "Tên người chơi");
                c.playerName.enableWordWrapping = false;
                c.playerName.overflowMode = TextOverflowModes.Ellipsis;   // khung cao 48 ≥ 1,6 em nên không bị xoá sạch chữ
                c.coins = Text(cell, "Xu", 64, 54, 212, 40, 22, false, Ink, TextAlignmentOptions.MidlineLeft, "0 xu");
                c.coins.enableWordWrapping = false;
                row.cells[i] = c;
            }
            p.rowTemplate = row;

            // ---------- Giữa khung: Đang tải… / Chưa có ván nào. / lỗi + THỬ LẠI ----------
            p.statusText = Centered(panel, "TrangThai", 48, 400, 1704, 36, true, Ink, "Đang tải…");
            p.retryButton = Button(panel, "NutThuLai", 700, 450, 400, 84, Btn(Kind.Orange, 84, 28, 7), "THỬ LẠI", 34, null, out _);

            host.gameObject.SetActive(true);   // MatchHistoryPopup.Awake tự tắt
            SavePrefab<MatchHistoryPopup>(root.gameObject, $"{PrefabDir}/MatchHistoryPopup.prefab");
        }

        private static Baked WhiteBox() => Bake("OnWhiteBox28", 76, 76, Slice.Full, RR(0, 0, 76, 76, 28, Solid("#FFFFFF"), Solid("#E6DCC8"), 3));

        /// <summary>Ô "Đang diện" 158×186 tại (22 + i·172, 72): ảnh + tên (2 dòng), căn giữa dọc.</summary>
        private static void Tile(RectTransform box, int i, string top, string bottom, float iw, float ih, out Image img, out TextMeshProUGUI name)
        {
            var tile = GS.Box(box, $"O_{i + 1}", 22 + i * 172, 72, 158, 186);
            Place(tile, Bake($"OnTile_{top.Substring(1)}", 158, 186, Slice.None, RR(0, 0, 158, 186, 22, V(top, bottom))), "Nen");
            img = GS.IconImage(tile, "Anh", (158 - iw) * 0.5f, 18, iw, ih, null);
            name = Text(tile, "Ten", 6, 18 + ih + 2, 146, 186 - 20 - ih - 2, 20, true, Navy, TextAlignmentOptions.Top, "");
            name.lineSpacing = -50f;   // 1,1 em
        }

        // ============================================================
        //  TRONG VÁN (TrongVan.dc.html)
        // ============================================================

        private static void BuildHud()
        {
            var root = CanvasRoot("OnlineMatchHud", HudSort);
            var hud = root.gameObject.AddComponent<OnlineMatchHud>();
            var frame = Frame(root);

            // Chỉ báo mạng: viên cao 52, đệm 12 / 18, viền 3 trắng 60%, độ dày 4 navy 40% — gắn vào bảng của mình lúc chạy.
            var chip = SB.Hug(frame, "ChiBaoMang", 494, 886, 52, Vector2.zero,
                              NavyPill("OnNetChip", 52, "#FFFFFF", 0.6f, 3, 4, 0.4f), 12, 18, 0, 0, 8);
            var net = chip.gameObject.AddComponent<NetStatusView>();
            net.good = Existing(MainMenuBuilder.MenuSpriteDir + "Icon_Wifi_Good.png", "Dựng màn hình chính");
            net.medium = Existing(MainMenuBuilder.MenuSpriteDir + "Icon_Wifi_Medium.png", "Dựng màn hình chính");
            net.weak = Existing(MainMenuBuilder.MenuSpriteDir + "Icon_Wifi_Weak.png", "Dựng màn hình chính");
            net.icon = SB.HIcon(chip, "Icon", net.good, 36);
            net.label = SB.HText(chip, "Chu", "45 ms", 24, true, Hex("#9BF5CB"), null);
            hud.net = net;

            // Người khác rớt mạng: viên giữa trên (top 148), đệm 14 / 28, bo 26, viền 3 #6EC6FF.
            var pill = SB.Hug(frame, "NguoiKhacRotMang", W * 0.5f, 148, 66, new Vector2(0.5f, 1f),
                              NavyPill("OnOtherPill", 66, "#6EC6FF", 1f, 3, 6), 28, 28, 0, 0, 0);
            Reanchor(pill, new Vector2(0.5f, 1f));
            hud.otherPill = pill.gameObject;
            hud.otherText = SB.HText(pill, "Chu", "<color=#FFD54A><b>Capy Xù</b></color> mất kết nối...", 26, false, White, null);
            hud.otherText.richText = true;

            hud.reconnect = Dialog(root, "Hop_KetNoiLai", 900, 0.55f, true, "Đang kết nối lại…", 52,
                                   "Đừng lo, ván vẫn chạy và capy của bạn đang được đánh hộ. Có mạng lại là bạn cầm lái ngay.", 28,
                                   null, 0, 36, 44);
            hud.leaveDialog = Dialog(root, "Hop_RoiVan", 800, 0.55f, false, "Rời bàn giữa chừng?", 52,
                                     "Rời rồi là không quay lại ván này được nữa, máy sẽ chơi thay bạn tới hết ván.", 28,
                                     new[] { ("Ở LẠI", Kind.Orange), ("RỜI VÁN", Kind.Gray) }, 32, 34, 40);
            SavePrefab<OnlineMatchHud>(root.gameObject, $"{PrefabDir}/OnlineMatchHud.prefab");
        }

        // ============================================================
        //  VÀO LẠI (VaoLai.dc.html): rộng 1300, cao vừa nội dung, giữa màn hình
        // ============================================================

        private static void BuildResume()
        {
            var root = CanvasRoot("ResumeMatch", ResumeSort);
            var v = root.gameObject.AddComponent<ResumeMatchView>();
            Dim(root, 0.7f, out _, false);

            var panel = GS.Box(root, "Panel", 0, 0, 1300, 600);
            panel.anchorMin = panel.anchorMax = panel.pivot = new Vector2(0.5f, 0.5f);
            panel.anchoredPosition = Vector2.zero;
            var bg = Place(panel, SP.CreamPanel("OnPanel44", 44f), "Nen", raycast: true);
            bg.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            var vl = panel.gameObject.AddComponent<VerticalLayoutGroup>();
            vl.padding = new RectOffset(40, 40, 34, 48);
            vl.childAlignment = TextAnchor.UpperCenter;
            vl.childControlWidth = vl.childControlHeight = true;
            vl.childForceExpandWidth = true;
            vl.childForceExpandHeight = false;
            panel.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            v.title = SB.HText(panel, "TieuDe", "ĐANG ĐƯA BẠN VỀ BÀN", 56, true, White, GS.NavyOutline);
            v.title.alignment = TextAlignmentOptions.Center;
            Gap(panel, 30 + 18);   // chừa nhãn Hạng nhô lên trên thẻ

            // 4 thẻ 250×270 cách 26, giữa hàng.
            var row = Row(panel, "HangThe", 270);
            var hl = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            hl.spacing = 26;
            hl.childAlignment = TextAnchor.UpperCenter;
            hl.childControlWidth = hl.childControlHeight = false;
            hl.childForceExpandWidth = hl.childForceExpandHeight = false;
            var me = Bake("OnResumeMe", 76, 270, Slice.Horizontal, RR(0, 0, 76, 270, 28, V("#FFE7C2", "#FFD08A"), Solid("#FF9F2E"), 4));
            var other = Bake("OnResumeOther", 76, 76, Slice.Full, RR(0, 0, 76, 76, 28, Solid("#FFFFFF"), Solid("#C9D4E2"), 4));
            v.cardMe = me.sprite;
            v.cardOther = other.sprite;
            v.rankFirst = Bake("OnRankBadge1", 44, 30, Slice.Horizontal, RR(0, 0, 44, 30, 14, Solid("#FF9F2E"))).sprite;
            v.rankOther = Bake("OnRankBadge", 44, 30, Slice.Horizontal, RR(0, 0, 44, 30, 14, Solid("#6E86A6"))).sprite;
            for (int i = 0; i < 4; i++)
            {
                var card = GS.Box(row, $"The_{i + 1}", 0, 0, 250, 270);
                var c = new ResumeMatchView.Card { root = card.gameObject };
                c.background = card.gameObject.AddComponent<Image>();
                c.background.sprite = i == 0 ? me.sprite : other.sprite;
                c.background.type = Image.Type.Sliced;
                c.background.pixelsPerUnitMultiplier = Scale;
                Avatar(card, "AnhDaiDien", 65, 26, 120, 10, out c.ring, out c.avatar, out _);
                c.nameText = Text(card, "Ten", 6, 152, 238, 48, 28, true, Navy, TextAlignmentOptions.Center, "Người chơi");
                c.nameText.enableWordWrapping = false;
                c.statText = Text(card, "SoLieu", 6, 200, 238, 36, 22, false, Ink, TextAlignmentOptions.Center, "0 bảo vật · 0 xu");
                c.statText.enableWordWrapping = false;
                var rank = SB.Hug(card, "Hang", 125, -18, 30, new Vector2(0.5f, 1f), null, 14, 14, 0, 0, 0);
                c.rankBackground = GS.Box(rank, "Nen", 0, 0, 10, 30).gameObject.AddComponent<Image>();
                c.rankBackground.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
                var rbr = c.rankBackground.rectTransform;
                rbr.anchorMin = Vector2.zero; rbr.anchorMax = Vector2.one; rbr.offsetMin = rbr.offsetMax = Vector2.zero;
                rbr.SetAsFirstSibling();
                c.rankBackground.sprite = v.rankOther;
                c.rankBackground.type = Image.Type.Sliced;
                c.rankBackground.pixelsPerUnitMultiplier = Scale;
                c.rankText = SB.HText(rank, "Chu", "Hạng 1", 20, true, White, null);
                c.rank = rank.gameObject;
                rank.gameObject.SetActive(false);
                v.cards[i] = c;
            }

            // Đang chạy: vòng xoay + bước tải, thanh 820×30, dòng nhỏ.
            var run = SB.HBox(panel, "DangTai", 820, 40 + 40 + 16 + 30 + 12 + 34);
            run.GetComponent<LayoutElement>().minWidth = 0f;
            v.running = run.gameObject;
            var step = SB.Hug(run, "Buoc", 610, 40, 44, new Vector2(0.5f, 1f), null, 0, 0, 0, 0, 14);
            var spin = SB.HIcon(step, "VongXoay", Stroke("spin", PathSpinner, 3f), 40);
            spin.color = Hex("#FF9F2E");
            spin.gameObject.AddComponent<SpinIcon>().secondsPerTurn = 1f;
            v.stepText = SB.HText(step, "Chu", "Đang nối lại máy chủ…", 32, true, Navy, null);
            var track = GS.Box(run, "Thanh", 200, 40 + 44 + 16, 820, 30);
            Place(track, Bake("OnResumeTrack", 40, 30, Slice.Horizontal, RR(0, 0, 40, 30, 15, Solid("#DCE5EF"), Solid("#C9D4E2"), 3)), "Nen");
            var fill = GS.Box(track, "Day", 3, 3, 814, 24);
            fill.anchorMin = Vector2.zero; fill.anchorMax = new Vector2(0.1f, 1f); fill.offsetMin = new Vector2(3, 3); fill.offsetMax = new Vector2(-3, -3);
            var fimg = fill.gameObject.AddComponent<Image>();
            fimg.sprite = Bake("OnResumeFill", 814, 24, Slice.Horizontal, RR(0, 0, 814, 24, 12, V("#FFD54A", "#FF9F2E")).Horizontal()).sprite;
            fimg.type = Image.Type.Sliced;
            fimg.pixelsPerUnitMultiplier = Scale;
            v.barFill = fill;
            Text(run, "GhiChu", 0, 40 + 44 + 16 + 30 + 8, 1220, 36, 22, false, Hex("#6E86A6"), TextAlignmentOptions.Center,
                 "Ván vẫn chạy trong lúc tải, bạn không lỡ lượt nào đâu.").enableWordWrapping = false;

            // Đã khép lại: VỀ MÀN HÌNH CHÍNH (xanh dương cao 88, đệm 70) — cách trên 40.
            var endRow = SB.HBox(panel, "HangNut", 10, 40 + 95);
            endRow.GetComponent<LayoutElement>().minWidth = 0f;
            v.homeButton = HugButton(endRow, "NutVeManHinhChinh", 610, 40, 88, new Vector2(0.5f, 1f), Btn(Kind.Blue, 88, 30, 7), 70, 0, out var home);
            SB.HText(home, "Chu", "VỀ MÀN HÌNH CHÍNH", 38, true, White, GS.NavyOutline);
            v.endedRow = endRow.gameObject;
            endRow.gameObject.SetActive(false);

            SavePrefab<ResumeMatchView>(root.gameObject, $"{PrefabDir}/ResumeMatch.prefab");
        }
    }
}
