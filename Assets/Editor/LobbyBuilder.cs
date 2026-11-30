using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Coinpybara.Characters;
using Coinpybara.Lobby;
using Coinpybara.UI;
using static Coinpybara.EditorTools.FigmaSkin;
using static Coinpybara.EditorTools.OnlineKit;
using GS = Coinpybara.EditorTools.GameplaySkin;
using SB = Coinpybara.EditorTools.ShopBuilder;
using SP = Coinpybara.EditorTools.SettingsPopupBuilder;

namespace Coinpybara.EditorTools
{
    /// <summary>
    /// Dựng scene Phòng chờ (Assets/Scenes/Lobby.unity) — menu Coinpybara ▸ Dựng Phòng chờ. Theo
    /// Docs/HANDOFF_Coinpybara_ChoiOnline_v2.md mục 5.3 + 5.4 và mockup PhongCho / PhongBanBe (khung 2145×965).
    ///   • Nền: ảnh màn hình chính làm mờ (BG_Lobby_Blur, tự tạo từ BG_MainMenu) + phủ gradient xanh.
    ///   • Thanh trên, 4 vị trí (capy 3D qua CapyPortrait), khung chat, nút chính, hộp Mời ra, pop-up Nhập mã bạn bè, thông báo nhỏ.
    /// Dải 4 vị trí rộng 2000 tự thu nhỏ khi màn hẹp hơn 20:9 (FitToWidth). Phần bám mép nằm trong vùng an toàn.
    /// Cần có trước: Coinpybara ▸ Dựng giao diện online (prefab CapyRig), font, ảnh màn hình chính / Cài đặt.
    /// </summary>
    internal static class LobbyBuilder
    {
        private const string Who = "LobbyBuilder";
        internal const string ScenePath = "Assets/Scenes/Lobby.unity";
        private static readonly float[] SlotX = { 72f, 592f, 1112f, 1632f };

        [MenuItem("Coinpybara/Dựng Phòng chờ", false, 33)]
        private static void Build()
        {
            if (GS.Font == null)
            {
                Debug.LogError($"[{Who}] Thiếu font {UIKit.FontPath} — chạy Coinpybara ▸ Công cụ lẻ ▸ Đặt font chữ trước.");
                return;
            }
            if (AssetDatabase.LoadAssetAtPath<GameObject>(OnlineBuilder.PrefabDir + "/CapyRig.prefab") == null)
            {
                Debug.LogError($"[{Who}] Chưa có {OnlineBuilder.PrefabDir}/CapyRig.prefab — chạy Coinpybara ▸ Dựng giao diện online trước.");
                return;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            var rebuild = SceneRebuild.Begin(ScenePath);
            if (rebuild == null) return;
            using (Output(OnlineKit.OutDir)) BuildScene(rebuild.Scene);
            rebuild.End();

            SceneOrder.Apply();
            AssetDatabase.SaveAssets();
            Debug.Log($"<color=#FFB347>[{Who}] Xong.</color> Scene {ScenePath}. Bấm thẻ Lập đội ở pop-up CHẾ ĐỘ để vào.");
        }

        // ============================================================

        private static void BuildScene(Scene scene)
        {
            // Máy quay chỉ để tô nền (capy 3D vẽ bằng máy quay riêng của CapyPortrait). Đèn riêng: đèn màn hình chính tắt khi phòng mở chồng lên.
            var camGo = new GameObject("Lobby Camera", typeof(Camera), typeof(AudioListener));
            var cam = camGo.GetComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Hex("#8FD3FF");
            cam.cullingMask = 0;
            SceneManager.MoveGameObjectToScene(camGo, scene);
            var lightGo = new GameObject("Directional Light", typeof(Light));
            var light = lightGo.GetComponent<Light>();
            light.type = LightType.Directional;
            light.color = new Color(1f, 0.95f, 0.86f);
            light.intensity = 1.1f;
            light.shadows = LightShadows.Soft;
            lightGo.transform.rotation = Quaternion.Euler(45f, 20f, 0f);
            SceneManager.MoveGameObjectToScene(lightGo, scene);

            var es = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            SceneManager.MoveGameObjectToScene(es, scene);

            var root = CanvasRoot("[Canvas_Lobby]", 10);
            SceneManager.MoveGameObjectToScene(root.gameObject, scene);
            var c = root.gameObject.AddComponent<LobbyController>();
            c.menuScene = SceneOrder.MenuSceneName;
            c.loadingScene = Path.GetFileNameWithoutExtension(LoadingBuilder.ScenePath);

            BuildBackground(root);
            var content = SB.Stretch(root, "NoiDung");
            BuildTopBar(content, c);
            BuildSeats(content, c);
            BuildChat(content, c);
            BuildMainButton(content, c);
            UIKit.WrapInSafeArea(root, content.GetSiblingIndex(), 1);

            c.kickDialog = Dialog(root, "Hop_MoiRa", 800, 0.55f, false, "Mời bạn ấy ra?", 46,
                                  "Bạn ấy sẽ rời phòng ngay và không vào lại phòng này được nữa.", 27,
                                  new[] { ("THÔI", Kind.Gray), ("MỜI RA", Kind.Pink) }, 30, 34, 40);
            c.joinPopup = BuildJoinPopup(root);
            // Thông báo nhỏ tự mờ (Đợt 3, 30/11/2026): "<tên> đã huỷ ghép bàn." khi về lại Phòng chờ từ màn ghép bàn.
            c.toast = Toast(Frame(root, "KhungThongBao"));
        }

        // ---------- Nền: ảnh màn hình chính làm mờ + phủ gradient ----------

        private static void BuildBackground(RectTransform root)
        {
            var holder = SB.Stretch(root, "Nen");
            var bg = Undo.AddComponent<Image>(GS.Box(holder, "Anh", 0, 0, 1920, 1080).gameObject);
            bg.rectTransform.anchorMin = bg.rectTransform.anchorMax = bg.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            bg.rectTransform.anchoredPosition = Vector2.zero;
            bg.sprite = BlurredMenu();
            bg.raycastTarget = false;
            var fit = bg.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fit.aspectRatio = bg.sprite != null ? bg.sprite.rect.width / bg.sprite.rect.height : 16f / 9f;

            var veil = GS.Dim(holder, "Phu", Color.white);
            veil.raycastTarget = false;
            veil.sprite = BakeVGradient("OnLobbyVeil", G(0f, "#6EC6FF", 0.35f, 0.45f, "#FFF9EF", 0.1f, 1f, "#1E3A5F", 0.5f)).sprite;
        }

        /// <summary>BG_MainMenu thu nhỏ + làm mờ (CSS blur 14, saturate 1.15) — tạo một lần; xoá file để tạo lại.</summary>
        private static Sprite BlurredMenu()
        {
            string src = MainMenuBuilder.MenuSpriteDir + "BG_MainMenu.png";
            string dst = OnlineKit.OutDir + "/BG_Lobby_Blur.png";
            if (!File.Exists(dst))
            {
                if (!File.Exists(src))
                {
                    Debug.LogError($"[{Who}] Không thấy {src} — nền Phòng chờ để trống (màu trời).");
                    return null;
                }
                var tex = new Texture2D(2, 2);
                tex.LoadImage(File.ReadAllBytes(src));
                const int w = 384, h = 216;
                var px = new Color[w * h];
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                        px[y * w + x] = tex.GetPixelBilinear((x + 0.5f) / w, (y + 0.5f) / h);
                Object.DestroyImmediate(tex);
                for (int pass = 0; pass < 3; pass++) px = BoxBlur(px, w, h, 3);
                for (int i = 0; i < px.Length; i++)
                {
                    float l = 0.2126f * px[i].r + 0.7152f * px[i].g + 0.0722f * px[i].b;
                    var c = Color.LerpUnclamped(new Color(l, l, l), px[i], 1.15f);
                    c.a = 1f;
                    px[i] = c;
                }
                var outTex = new Texture2D(w, h, TextureFormat.RGB24, false);
                outTex.SetPixels(px);
                outTex.Apply();
                Directory.CreateDirectory(OnlineKit.OutDir);
                File.WriteAllBytes(dst, outTex.EncodeToPNG());
                Object.DestroyImmediate(outTex);
                AssetDatabase.ImportAsset(dst, ImportAssetOptions.ForceSynchronousImport);
            }
            return UIKit.LoadSprite(dst);
        }

        private static Color[] BoxBlur(Color[] src, int w, int h, int r)
        {
            var tmp = new Color[src.Length];
            var dst = new Color[src.Length];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    var s = Color.clear;
                    for (int k = -r; k <= r; k++) s += src[y * w + Mathf.Clamp(x + k, 0, w - 1)];
                    tmp[y * w + x] = s / (2 * r + 1);
                }
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    var s = Color.clear;
                    for (int k = -r; k <= r; k++) s += tmp[Mathf.Clamp(y + k, 0, h - 1) * w + x];
                    dst[y * w + x] = s / (2 * r + 1);
                }
            return dst;
        }

        // ---------- Thanh trên (y 24–108) ----------

        private static void BuildTopBar(RectTransform content, LobbyController c)
        {
            // RỜI PHÒNG (hồng, icon logout) — tên bắt đầu bằng NutQuayLai để phát âm "quay lại".
            c.leaveButton = HugButton(content, "NutQuayLai_RoiPhong", 40, 30, 72, new Vector2(0f, 1f), Btn(Kind.Pink, 72, 26, 6), 24, 10, out var leave);
            SB.HIcon(leave, "Icon", Existing("Assets/Sprites/UI/Settings/Generated/SetIcon_logout_3.0.png", "Dựng pop-up Cài đặt"), 30);
            SB.HText(leave, "Chu", "RỜI PHÒNG", 28, true, White, GS.NavyOutline);

            // Giữa: viên MÃ PHÒNG + CHÉP MÃ, cách 14, canh giữa dọc.
            var mid = SB.Hug(content, "MaPhong", W * 0.5f, 24, 84, new Vector2(0.5f, 1f), null, 0, 0, 0, 0, 14);
            Reanchor(mid, new Vector2(0.5f, 1f));
            var pill = SB.Hug(mid, "Vien", 0, 0, 84, new Vector2(0.5f, 1f), NavyPill("OnCodePill", 84, "#6EC6FF", 1f, 4, 6), 32, 32, 0, 0, 18, fit: false);
            SB.HText(pill, "Nhan", "MÃ PHÒNG", 24, false, Hex("#A9DEFF"), null);
            c.codeText = SB.HText(pill, "Ma", "000 000", 54, true, Gold, null);
            c.codeText.characterSpacing = 11f;   // letter-spacing 6px ở cỡ 54
            c.copyButton = HugButton(mid, "NutChep", 0, 0, 76, new Vector2(0.5f, 1f), Btn(Kind.Blue, 76, 26, 6), 22, 8, out var copy, fit: false);
            SB.HIcon(copy, "Icon", Existing("Assets/Sprites/UI/Settings/Generated/SetIcon_copy_2.4.png", "Dựng pop-up Cài đặt"), 30);
            c.copyLabel = SB.HText(copy, "Chu", "CHÉP MÃ", 26, true, White, GS.NavyOutline);

            // Phải: NHẬP MÃ BẠN BÈ (trắng viền xanh, icon bàn phím).
            c.joinCodeButton = HugButton(content, "NutNhapMa", W - 40, 30, 72, new Vector2(1f, 1f),
                                         WhiteBtn("OnOutlineBlue72", "#2A7FC0", 72, 26, 4, 6), 24, 10, out var join);
            Reanchor(join, new Vector2(1f, 1f));
            var kb = SB.HIcon(join, "Icon", Stroke("keyboard", PathKeyboard, 2.8f), 30);
            kb.color = Hex("#2A7FC0");
            SB.HText(join, "Chu", "NHẬP MÃ BẠN BÈ", 26, true, Hex("#2A7FC0"), null);
        }

        // ---------- 4 vị trí: x 72 / 592 / 1112 / 1632, rộng 440, top 118 ----------

        private static void BuildSeats(RectTransform content, LobbyController c)
        {
            var row = GS.Box(content, "DayViTri", 0, 118, W, 700);
            row.anchorMin = row.anchorMax = row.pivot = new Vector2(0.5f, 1f);
            row.anchoredPosition = new Vector2(0f, -118f);
            row.gameObject.AddComponent<FitToWidth>().designWidth = W;

            var podOn = Podium("OnPodium360", 360, 110, false);
            var podOff = Podium("OnPodium360_Dim", 360, 110, true);
            var glowLayer = Ellipse(0, 0, 380, 130, null, Drop("#FFD54A", 1f, 0, 0, 30));
            glowLayer.stroke = Solid("#FFD54A");
            glowLayer.strokeW = 6f;
            var glow = Bake("OnMeGlow", 380, 130, Slice.None, glowLayer);
            var crown = Crown("OnCrown", 76, 60).sprite;
            var ringBright = DashedRing("OnRing210", 210, 6, Hex("#FFFFFF", 0.85f), Hex("#FFFFFF", 0.14f)).sprite;
            var ringFaint = DashedRing("OnRing210_Faint", 210, 6, Hex("#FFFFFF", 0.45f), Hex("#FFFFFF", 0.06f)).sprite;
            var minus = Stroke("minus", PathMinus, 2.6f);
            var plus = Stroke("plus", PathPlus, 2.6f);
            Baked Bubble(string n, string fill, string border) =>
                Bake(n, 56, 54, Slice.Horizontal, SP.Raised(RR(0, 0, 56, 54, 22, Solid(fill), Solid(border), 4), border, 1f, 5));
            var bReady = Bubble("OnBubbleReady", "#7EE0B5", "#2F9C6C");
            var bWait = Bubble("OnBubbleWait", "#FFFFFF", "#A9BCD0");
            var bSay = Bubble("OnBubbleSay", "#FFFFFF", "#6EC6FF");
            var plateMe = Bake("OnPlateMe", 70, 58, Slice.Horizontal, RR(0, 0, 70, 58, 29, V("#FFB547", "#F28A12"), Solid("#FFFFFF"), 4));
            var plateOther = Bake("OnPlateOther", 70, 58, Slice.Horizontal, RR(0, 0, 70, 58, 29, V("#24477A", "#1E3A5F"), Solid("#FFFFFF", 0.5f), 4));
            var kick = Bake("OnKick44", 44, 44, Slice.Horizontal, RR(0, 0, 44, 44, 16, Solid("#FFE3E8"), Solid("#C2405E"), 3));
            var bot = Btn(Kind.Purple, 58, 22, 5);
            var info = Stroke("info", PathInfo, 2.8f);

            for (int i = 0; i < 4; i++)
            {
                var slot = GS.Box(row, $"ViTri_{i + 1}", SlotX[i], 0, 440, 700);
                var v = slot.gameObject.AddComponent<LobbySeatView>();

                var pod = GS.Box(slot, "Buc", 40, 430, 360, 110);
                v.podiumGroup = pod.gameObject.AddComponent<CanvasGroup>();
                v.podium = Place(pod, podOn, "Bg");
                v.podiumOn = podOn.sprite;
                v.podiumOff = podOff.sprite;

                var me = GS.Box(slot, "VongSang", 30, 420, 380, 130);
                Place(me, glow, "Bg");
                v.meGlow = me.gameObject;

                var bob = GS.Box(slot, "BongBenh", 0, 0, 440, 700);
                var bu = bob.gameObject.AddComponent<BobUI>();
                bu.height = 14f;
                bu.delay = i * 0.7f;
                v.filled = bob.gameObject;
                var capy = GS.Box(bob, "Capy", 30, 60, 380, 380);
                var raw = capy.gameObject.AddComponent<RawImage>();
                v.portrait = capy.gameObject.AddComponent<CapyPortrait>();
                v.capyButton = capy.gameObject.AddComponent<Button>();
                v.capyButton.targetGraphic = raw;
                v.capyButton.transition = Selectable.Transition.None;
                v.crown = GS.IconImage(bob, "VuongMien", 182, 34, 76, 60, crown).gameObject;

                var ring = GS.Box(slot, "Vong", 115, 200, 210, 210);
                v.ringImage = ring.gameObject.AddComponent<Image>();
                v.ringImage.sprite = ringBright;
                v.ringBright = ringBright;
                v.ringFaint = ringFaint;
                v.ringButton = ring.gameObject.AddComponent<Button>();
                v.ringButton.targetGraphic = v.ringImage;
                v.ringButton.transition = Selectable.Transition.None;
                v.minusSign = GS.IconImage(ring, "Tru", 67, 67, 76, 76, minus).gameObject;
                v.plusSign = GS.IconImage(ring, "Cong", 67, 67, 76, 76, plus).gameObject;

                var bubble = SB.Hug(slot, "BongBong", 220, 0, 54, new Vector2(0.5f, 1f), null, 22, 22, 0, 0, 0);
                var bbg = GS.Box(bubble, "Nen", 0, 0, 10, 54).gameObject.AddComponent<Image>();
                bbg.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
                var bbr = bbg.rectTransform;
                bbr.anchorMin = Vector2.zero; bbr.anchorMax = Vector2.one; bbr.offsetMin = new Vector2(-1, -6); bbr.offsetMax = new Vector2(1, 1);
                bbg.sprite = bWait.sprite;
                bbg.type = Image.Type.Sliced;
                bbg.pixelsPerUnitMultiplier = Scale;
                bbg.raycastTarget = false;
                v.bubble = bubble.gameObject;
                v.bubbleBackground = bbg;
                v.bubbleReady = bReady.sprite;
                v.bubbleWait = bWait.sprite;
                v.bubbleSay = bSay.sprite;
                v.bubbleText = SB.HText(bubble, "Chu", "Đợi xíu…", 26, true, Hex("#56677F"), null);

                var col = GS.Box(slot, "Duoi", 0, 560, 440, 140);
                var vl = col.gameObject.AddComponent<VerticalLayoutGroup>();
                vl.spacing = 8;
                vl.childAlignment = TextAnchor.UpperCenter;
                vl.childControlWidth = vl.childControlHeight = true;
                vl.childForceExpandWidth = vl.childForceExpandHeight = false;

                v.plateButton = HugButton(col, "BangTen", 0, 0, 58, new Vector2(0.5f, 1f), plateOther, 24, 10, out var plate, fit: false);
                v.plateBackground = plate.GetChild(0).GetComponent<Image>();
                v.plateMe = plateMe.sprite;
                v.plateOther = plateOther.sprite;
                v.plateText = SB.HText(plate, "Ten", "Người chơi", 30, true, White, null);
                v.infoIcon = SB.HIcon(plate, "Info", info, 26).gameObject;

                v.kickButton = HugButton(col, "NutMoiRa", 0, 0, 44, new Vector2(0.5f, 1f), kick, 16, 0, out var k, fit: false);
                v.kickLabel = SB.HText(k, "Chu", "Mời ra", 20, true, Hex("#C2405E"), null);

                v.addBotButton = HugButton(col, "NutThemBot", 0, 0, 58, new Vector2(0.5f, 1f), bot, 26, 0, out var b, fit: false);
                SB.HText(b, "Chu", "+ THÊM MÁY", 26, true, White, GS.NavyOutline);

                c.seats[i] = v;
            }
        }

        // ---------- Khung chat (40, 756) 640×162 — đáy thẳng đáy nút XUẤT PHÁT ----------

        private static void BuildChat(RectTransform content, LobbyController c)
        {
            var box = GS.Box(content, "Chat", 40, 756, 640, 162);
            Reanchor(box, Vector2.zero);
            Place(box, Bake("OnChatBox", 76, 76, Slice.Full, RR(0, 0, 76, 76, 26, Solid("#1E3A5F", 0.55f), Solid("#FFFFFF", 0.35f), 3)), "Nen");
            var view = box.gameObject.AddComponent<LobbyChatView>();

            var area = GS.Box(box, "Log", 19, 15, 602, 72);
            area.gameObject.AddComponent<RectMask2D>();
            var log = Text(area, "Chu", 0, 0, 602, 72, 22, false, White, TextAlignmentOptions.BottomLeft, "");
            var lrt = log.rectTransform;
            lrt.anchorMin = Vector2.zero; lrt.anchorMax = Vector2.one; lrt.offsetMin = lrt.offsetMax = Vector2.zero;
            log.enableWordWrapping = false;
            log.overflowMode = TextOverflowModes.Overflow;
            log.richText = true;
            log.lineSpacing = -30f;   // 1,3 em
            view.logText = log;

            var inputBg = Bake("OnChatInput", 48, 52, Slice.Horizontal, RR(0, 0, 48, 52, 18, Solid("#0A142E", 0.45f), Solid("#6EC6FF"), 3));
            view.input = SP.Input(box, "ONhap", 19, 95, 530, 52, inputBg, 22, false, new Vector4(16, 0, 16, 0), false, "Nhập tin nhắn…", out _);
            view.input.characterLimit = 120;
            view.input.caretColor = White;
            foreach (var t in view.input.GetComponentsInChildren<TextMeshProUGUI>(true)) t.color = White;
            if (view.input.placeholder is TextMeshProUGUI ph)
            {
                ph.color = new Color(1f, 1f, 1f, 0.55f);
                ph.fontStyle = FontStyles.Italic;
            }

            var send = GS.Box(box, "NutGui", 561, 93, 60, 56);
            var hit = send.gameObject.AddComponent<Image>();
            hit.color = new Color(1f, 1f, 1f, 0f);
            view.sendButton = send.gameObject.AddComponent<Button>();
            view.sendButton.targetGraphic = hit;
            GS.IconImage(send, "Icon", 0, -2, 60, 60, Existing(MainMenuBuilder.MenuSpriteDir + "Icon_Send.png", "Dựng màn hình chính"));
            c.chat = view;
        }

        // ---------- Nút chính: phải 40, top 818, cao 100, rộng tối thiểu 340 ----------

        private static void BuildMainButton(RectTransform content, LobbyController c)
        {
            var orange = Btn(Kind.Orange, 100, 32, 8);
            c.mainButton = HugButton(content, "NutChinh", W - 40, 818, 100, new Vector2(1f, 1f), orange, 48, 0, out var hug);
            Reanchor(hug, new Vector2(1f, 0f));
            hug.gameObject.AddComponent<LayoutElement>().minWidth = 340f;
            hug.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.MiddleCenter;
            c.mainBackground = hug.GetChild(0).GetComponent<Image>();
            c.mainLabel = SB.HText(hug, "Chu", "XUẤT PHÁT", 40, true, White, GS.NavyOutline);
            c.mainButton.transition = Selectable.Transition.None;
            c.mainOrange = orange.sprite;
            c.mainGreen = Btn(Kind.Green, 100, 32, 8).sprite;
            c.mainGray = Btn(Kind.Gray, 100, 32, 8).sprite;
            c.mainOff = Btn(Kind.Done, 100, 32, 8).sprite;
        }

        // ============================================================
        //  VÀO PHÒNG BẠN BÈ (PhongBanBe.dc.html): 840×740 tại (652, 112)
        // ============================================================

        private static JoinCodePopup BuildJoinPopup(RectTransform root)
        {
            var host = SB.Stretch(root, "Hop_NhapMa");
            Dim(host, 0.6f, out _, false);
            var p = host.gameObject.AddComponent<JoinCodePopup>();
            p.root = host.gameObject;
            var frame = Frame(host);
            var panel = GS.Box(frame, "Panel", 652, 112, 840, 740);
            Place(panel, SP.CreamPanel("OnPanel44", 44f), "Nen", raycast: true);

            Centered(panel, "TieuDe", 0, 28 + 26, 840, 52, true, White, "VÀO PHÒNG BẠN BÈ", true);
            var close = GS.Box(panel, "NutDong", 738, 18, 76, 76);
            var closeBg = Place(close, SP.CloseButton76(), "Bg", raycast: true);
            p.closeButton = close.gameObject.AddComponent<Button>();
            p.closeButton.targetGraphic = closeBg;

            Text(panel, "Nhan", 81, 118, 400, 52, 30, true, Navy, TextAlignmentOptions.MidlineLeft, "Mã phòng 6 số").enableWordWrapping = false;
            p.pasteButton = HugButton(panel, "NutDan", 81 + 670, 118, 52, new Vector2(1f, 1f),
                                      WhiteBtn("OnOutlineBlue52", "#2A7FC0", 52, 18, 3, 0), 20, 0, out var paste);
            SB.HText(paste, "Chu", "DÁN MÃ", 24, true, Hex("#2A7FC0"), null);

            // 6 ô 100×108 cách 14 (y 184): viền 5 theo trạng thái, độ dày 5.
            Baked Box(string n, string border, string shadow) =>
                Bake(n, 100, 108, Slice.None, SP.Raised(RR(0, 0, 100, 108, 24, Solid("#FFFFFF"), Solid(border), 5), shadow, 1f, 5));
            var empty = Box("OnCodeEmpty", "#C9D4E2", "#DCE5EF");
            p.boxEmpty = empty.sprite;
            p.boxCurrent = Box("OnCodeCurrent", "#FF9F2E", "#DCE5EF").sprite;
            p.boxFilled = Box("OnCodeFilled", "#6EC6FF", "#DCE5EF").sprite;
            p.boxError = Box("OnCodeError", "#E5485F", "#F7B5C0").sprite;
            for (int i = 0; i < 6; i++)
            {
                var b = GS.Box(panel, $"O_{i + 1}", 81 + i * 114, 184, 100, 108);
                p.boxes[i] = Place(b, empty, "Bg");
                p.digits[i] = Text(b, "So", 0, 0, 100, 108, 62, true, Navy, TextAlignmentOptions.Center, "");
                p.digits[i].enableWordWrapping = false;
            }

            p.message = Text(panel, "Bao", 81, 302, 670, 44, 23, false, Ink, TextAlignmentOptions.Center, "");
            p.message.enableWordWrapping = false;

            // Bàn phím 3×4 (y 354): phím 215×70 cách 12.
            var digit = Bake("OnKey", 60, 70, Slice.Horizontal, SP.Raised(RR(0, 0, 60, 70, 22, Solid("#FFFFFF"), Solid("#A9BCD0"), 3), "#A9BCD0", 1f, 6));
            var del = Bake("OnKeyDel", 60, 70, Slice.Horizontal, SP.Raised(RR(0, 0, 60, 70, 22, Solid("#FFE3E8"), Solid("#C2405E"), 3), "#E8A2B0", 1f, 6));
            var enterOn = Btn(Kind.Green, 70, 22, 6);
            var enterOff = Bake("OnKeyOff", 60, 70, Slice.Horizontal, SP.Raised(RR(0, 0, 60, 70, 22, Solid("#EEF2F6"), Solid("#C9D4E2"), 3), "#C9D4E2", 1f, 6));
            const float kw = (670f - 24f) / 3f;
            string[] labels = { "1", "2", "3", "4", "5", "6", "7", "8", "9", "XOÁ", "0", "VÀO" };
            for (int k = 0; k < 12; k++)
            {
                float x = 81 + (k % 3) * (kw + 12f), y = 354 + (k / 3) * 82f;
                string label = labels[k];
                bool isDel = k == 9, isEnter = k == 11;
                var bg = isDel ? del : isEnter ? enterOff : digit;
                var color = isDel ? Hex("#C2405E") : isEnter ? Hex("#A9BCD0") : Navy;
                var btn = Button(panel, isDel ? "PhimXoa" : isEnter ? "PhimVao" : "Phim_" + label, x, y, kw, 70, bg, label, isDel ? 26 : 36, color, out var t);
                btn.transition = Selectable.Transition.None;
                if (isDel) p.deleteKey = btn;
                else if (isEnter)
                {
                    p.enterKey = btn;
                    p.enterBackground = (Image)btn.targetGraphic;
                    p.enterOn = enterOn.sprite;
                    p.enterOff = enterOff.sprite;
                    p.enterLabel = t;
                    p.enterOnMaterial = GS.NavyOutline;
                    p.enterOffMaterial = GS.Font.material;
                }
                else
                {
                    int d = int.Parse(label);
                    p.digitKeys[d] = btn;
                    p.digitGroups[d] = btn.gameObject.AddComponent<CanvasGroup>();
                }
            }

            host.gameObject.SetActive(false);
            return p;
        }
    }
}
