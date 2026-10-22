using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Coinpybara.UI;
using Coinpybara.Player;

namespace Coinpybara.EditorTools
{
    /// <summary>
    /// Dựng lại toàn bộ `[Canvas_TabletopUI]` từ đầu theo Phần 5 của Docs/walkthrough.md,
    /// và kéo thả sẵn mọi tham chiếu cho 5 script UI.
    ///
    /// Chạy lại được: Canvas cũ (nếu còn) bị xoá rồi dựng mới, nằm gọn trong một nhóm Undo.
    /// </summary>
    public static class CanvasBuilder
    {
        private const string CanvasName = "[Canvas_TabletopUI]";
        private const float W = 1920f, H = 1080f;

        // Panel góc — cùng bộ số với công cụ mockup (310 × 0.35, Cỡ bảng 1.15×)
        private const float PanelW = 356f, PanelH = 125f, PanelMargin = 26f;

        private static readonly Color ColInk    = new Color(0.949f, 0.918f, 0.855f);
        private static readonly Color ColGold   = new Color(0.910f, 0.769f, 0.353f);
        private static readonly Color ColDark   = new Color(0.071f, 0.063f, 0.043f, 0.82f);
        private static readonly Color ColDim    = new Color(0f, 0f, 0f, 0.72f);
        private static readonly Color ColBtnInk = new Color(0.15f, 0.12f, 0.06f);
        private static readonly Color ColGray   = new Color(0.42f, 0.40f, 0.36f);

        // Khung 9-slice lấy từ arrow_plus, đã đổi ruột tím sang nâu cho hợp tông vàng–tối.
        // Thiếu file nào thì phần đó quay về ô màu phẳng như cũ.
        private const string FrameDir = "Assets/Sprites/UI/Frames/";
        // Pixels Per Unit Multiplier: số càng lớn viền càng mảnh. Chỉnh ở đây chứ không sửa border.
        private const float PanelPPU = 1.5f, PillPPU = 2.3f, ButtonPPU = 1.7f;
        private static Sprite _framePanel, _frameGlow, _framePill, _btnGold, _btnGray;

        private struct SeatUI
        {
            public string panel, name;
            public int id;
            public Vector2 anchor;     // (0,1) TL · (1,1) TR · (0,0) BL · (1,0) BR
            public Color color;
        }

        private static readonly SeatUI[] Seats =
        {
            new SeatUI { panel="Panel_Ban",      name="Bạn",      id=0, anchor=new Vector2(0,0), color=PlayerPalette.Get(0) },
            new SeatUI { panel="Panel_BotTrai",  name="Bot Trái", id=1, anchor=new Vector2(0,1), color=PlayerPalette.Get(1) },
            new SeatUI { panel="Panel_BotTren",  name="Bot Trên", id=2, anchor=new Vector2(1,1), color=PlayerPalette.Get(2) },
            new SeatUI { panel="Panel_BotPhai",  name="Bot Phải", id=3, anchor=new Vector2(1,0), color=PlayerPalette.Get(3) },
        };

        // ============================================================

        [MenuItem("Coinpybara/Dựng Canvas UI", false, 11)]
        private static void Build()
        {
            if (!EditorUtility.DisplayDialog("Dựng Canvas UI Coinpybara",
                "Sẽ dựng lại toàn bộ [Canvas_TabletopUI]: 4 bảng góc, thanh đấu giá, đồng hồ đếm ngược, " +
                "DicePanel, TargetPanel, CardZoomPanel, VictoryPanel — và kéo thả sẵn mọi tham chiếu.\n\n" +
                "Canvas cũ nếu còn sẽ bị XOÁ.\n\nCtrl+Z một lần là hoàn tác hết.",
                "Dựng", "Huỷ")) return;

            Undo.SetCurrentGroupName("Dựng Canvas UI Coinpybara");
            int group = Undo.GetCurrentGroup();

            var old = GameObject.Find(CanvasName);
            if (old != null) Undo.DestroyObjectImmediate(old);

            EnsureEventSystem();
            LoadFrames();
            var canvas = MakeCanvas();

            var slots = new List<PlayerSlotUI>();
            foreach (var s in Seats) slots.Add(BuildCornerPanel(canvas, s));

            // Bảng tin nhiều dòng: ô cao gấp ba, neo mép trên và xếp chữ từ trên xuống,
            // để dòng mới đẩy xuống dưới chứ không làm cả cụm nhảy lên nhảy xuống.
            var ann = MakeText(canvas, "EventAnnouncementText", new Vector2(0.5f, 1f), new Vector2(0, -64),
                               new Vector2(1200, 132), 30, FontStyles.Bold, ColInk,
                               TextAlignmentOptions.Top, new Vector2(0.5f, 1f));
            ann.text = string.Empty;
            Outline(ann, 0.25f);

            var auction = BuildAuctionBar(canvas);
            var timer   = BuildBidTimer(canvas);
            var dice    = BuildDicePanel(canvas);
            var target  = BuildTargetPanel(canvas);
            var zoom    = BuildCardZoomPanel(canvas);
            var victory = BuildVictoryPanel(canvas);

            BuildRollPrompt(canvas, auction.panel);
            BuildOfferPrompt(canvas, auction.panel);
            BuildChatLog(canvas);

            WireManagers(canvas, slots, ann, auction, victory, dice, target, zoom, timer);
            WireDiceCube(canvas);
            ApplyPacing();

            Undo.CollapseUndoOperations(group);
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            Selection.activeGameObject = canvas.gameObject;
            EditorGUIUtility.PingObject(canvas.gameObject);

            Debug.Log("<color=#6FC2B0>[CanvasBuilder] Dựng Canvas xong.</color> " +
                      "Bấm Play — tới lượt bạn thì 2 nút Bid/Pass phải sáng lên.");
        }

        // ============================================================
        //  KHUNG
        // ============================================================

        private static void EnsureEventSystem()
        {
            if (Object.FindObjectOfType<EventSystem>() != null) return;
            var g = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            Undo.RegisterCreatedObjectUndo(g, "Tạo EventSystem");
        }

        private static void LoadFrames()
        {
            // border = (trái, dưới, phải, trên) tính bằng pixel ảnh
            _framePanel = LoadFrame("Frame_Panel.png", new Vector4(60, 60, 60, 68));
            _frameGlow  = LoadFrame("Frame_Glow.png",  new Vector4(60, 60, 60, 68));
            _framePill  = LoadFrame("Frame_Pill.png",  new Vector4(54, 50, 54, 50));
            _btnGold    = LoadFrame("Button_Gold.png", new Vector4(48, 52, 48, 52));
            _btnGray    = LoadFrame("Button_Gray.png", new Vector4(48, 52, 48, 52));
        }

        private static Sprite LoadFrame(string file, Vector4 border)
        {
            string path = FrameDir + file;
            var ti = AssetImporter.GetAtPath(path) as TextureImporter;
            if (ti == null)
            {
                Debug.LogWarning($"[CanvasBuilder] Không thấy {path} — phần này dùng ô màu phẳng.");
                return null;
            }
            if (ti.textureType != TextureImporterType.Sprite || ti.spriteBorder != border || ti.mipmapEnabled)
            {
                ti.textureType = TextureImporterType.Sprite;
                ti.spriteImportMode = SpriteImportMode.Single;
                ti.alphaIsTransparency = true;
                ti.mipmapEnabled = false;
                ti.spriteBorder = border;
                ti.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        /// <summary>Gắn khung 9-slice vào Image. Không có sprite thì giữ nguyên ô màu phẳng.</summary>
        private static bool Skin(Image img, Sprite frame, float ppu)
        {
            if (frame == null) return false;
            img.sprite = frame;
            img.type = Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = ppu;
            return true;
        }

        private static RectTransform MakeCanvas()
        {
            var g = new GameObject(CanvasName, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            Undo.RegisterCreatedObjectUndo(g, "Tạo Canvas");

            var c = g.GetComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;

            var sc = g.GetComponent<CanvasScaler>();
            sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            sc.referenceResolution = new Vector2(W, H);
            sc.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            sc.matchWidthOrHeight = 0.5f;

            return (RectTransform)g.transform;
        }

        // ============================================================
        //  4 BẢNG GÓC
        // ============================================================

        private static PlayerSlotUI BuildCornerPanel(RectTransform canvas, SeatUI s)
        {
            // Neo theo góc Canvas → tự đúng ở mọi tỉ lệ màn hình, không cần PlayerHudFollow.
            float px = s.anchor.x < 0.5f ? PanelMargin : -PanelMargin;
            float py = s.anchor.y < 0.5f ? PanelMargin : -PanelMargin;
            bool flip = s.anchor.x > 0.5f;   // hai bảng bên phải soi gương lại

            var panel = MakeRect(canvas, s.panel, s.anchor, s.anchor, s.anchor,
                                 new Vector2(px, py), new Vector2(PanelW, PanelH));

            // Viền sáng dùng bóng cùng hình với khung, để bo góc khớp nhau.
            var glow = MakeImage(panel, "TurnGlow", new Vector2(0.5f, 0.5f), Vector2.zero,
                                 new Vector2(PanelW + 12, PanelH + 12), Fade(s.color, 0.65f));
            Skin(glow, _frameGlow, PanelPPU);
            glow.gameObject.SetActive(false);

            // Có khung thì màu là tint nhân vào ảnh — trắng là giữ nguyên. PlayerSlotUI cũng theo quy ước này.
            var bg = MakeImage(panel, "PanelBg", new Vector2(0.5f, 0.5f), Vector2.zero,
                               new Vector2(PanelW, PanelH), ColDark);
            bool framed = Skin(bg, _framePanel, PanelPPU);
            if (framed) bg.color = Color.white;

            // Avatar luôn nằm về phía mép màn hình. Có khung thì dời vào trong cho khỏi đè viền vàng.
            float avatarSize = framed ? 78f : 85f;
            float inset = framed ? 60f : 50f;
            float ax = flip ? -inset : inset;
            var avatarAnchor = new Vector2(flip ? 1f : 0f, 0.5f);
            var avatar = MakeImage(panel, "Avatar", avatarAnchor, new Vector2(ax, 0),
                                   new Vector2(avatarSize, avatarSize), s.color);
            // Ảnh mặt capy đè lên ô màu; sprite gắn lúc chơi theo id người chơi (PlayerPalette.GetAvatar).
            var portrait = MakeImage(avatar, "Portrait", new Vector2(0.5f, 0.5f), Vector2.zero,
                                     new Vector2(avatarSize, avatarSize), Color.white);
            portrait.preserveAspect = true;
            portrait.raycastTarget = false;
            portrait.enabled = false;

            // Chữ neo theo CẠNH của nó (pivot 0 hoặc 1) chứ không phải tâm — nếu để pivot giữa
            // thì ô chữ rộng 235 sẽ thò ngược lại và đè lên avatar.
            float textEdge = 105f;                       // avatar hết ở 92.5 (có khung: 99), còn lại là khoảng thở
            float textW = PanelW - textEdge - 16f;       // 235
            var textPivot = new Vector2(flip ? 1f : 0f, 0.5f);
            var align = flip ? TextAlignmentOptions.Right : TextAlignmentOptions.Left;
            float tx = flip ? -textEdge : textEdge;

            var nameT = MakeText(panel, "NameText", avatarAnchor, new Vector2(tx, 16),
                                 new Vector2(textW, 40), 30, FontStyles.Bold, ColInk, align, textPivot);
            var coinT = MakeText(panel, "CoinText", avatarAnchor, new Vector2(tx, -22),
                                 new Vector2(textW, 36), 28, FontStyles.Bold, ColGold, align, textPivot);
            coinT.text = "0 xu";

            var comp = Undo.AddComponent<PlayerSlotUI>(panel.gameObject);
            var so = new SerializedObject(comp);
            so.FindProperty("playerNameText").objectReferenceValue = nameT;
            so.FindProperty("coinCountText").objectReferenceValue = coinT;
            so.FindProperty("playerAvatarBg").objectReferenceValue = avatar;
            so.FindProperty("playerAvatar").objectReferenceValue = portrait;
            // slotBackground = NỀN bảng (đổi màu theo tù/buff), turnHighlight = VIỀN SÁNG theo lượt.
            // Nối nhầm hai cái này thì màu trạng thái sẽ sơn đè lên viền sáng.
            so.FindProperty("slotBackground").objectReferenceValue = bg;
            so.FindProperty("turnHighlight").objectReferenceValue = glow.gameObject;
            // Màu tù là tint nhân vào khung: giá trị mặc định (gần đen) sẽ biến cả khung thành cục đen.
            if (framed) so.FindProperty("jailPanelColor").colorValue = new Color(0.55f, 0.55f, 0.58f, 1f);
            so.ApplyModifiedPropertiesWithoutUndo();

            nameT.text = s.name;
            return comp;
        }

        // ============================================================
        //  THANH ĐẤU GIÁ
        // ============================================================

        private class AuctionRefs
        {
            public GameObject panel, controls;
            public TextMeshProUGUI curBid, highest, turn, bidLabel, passLabel, sliderValue;
            public Button bid, pass;
            public Slider slider;
            public RectTransform lockedZone;
        }

        /// <summary>Cao thanh đấu giá: thông tin ở trên, cụm điều khiển (thanh kéo + 2 nút) ở dưới.</summary>
        private const float AuctionBarHeight = 220f;

        private static AuctionRefs BuildAuctionBar(RectTransform canvas)
        {
            var r = new AuctionRefs();
            var bar = MakeRect(canvas, "AuctionBar", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                               new Vector2(0.5f, 0f), new Vector2(0, 20), new Vector2(660, AuctionBarHeight));
            r.panel = bar.gameObject;

            r.turn = MakeText(bar, "CurBidderTurnText", new Vector2(0.5f, 1f), new Vector2(0, -16),
                              new Vector2(640, 32), 24, FontStyles.Normal, ColInk, TextAlignmentOptions.Center);
            Outline(r.turn);   // AuctionBar không có nền, chữ nằm thẳng trên gờ cát

            var pill = MakeImage(bar, "BidInfoPill", new Vector2(0.5f, 1f), new Vector2(0, -56),
                                 new Vector2(420, 44), new Color(0, 0, 0, 0.55f));
            if (Skin(pill, _framePill, PillPPU)) pill.color = Color.white;
            r.curBid  = MakeText(pill, "CurrentBidText", new Vector2(0f, 0.5f), new Vector2(120, 0),
                                 new Vector2(230, 34), 26, FontStyles.Bold, ColGold, TextAlignmentOptions.Left);
            r.highest = MakeText(pill, "HighestBidderText", new Vector2(1f, 0.5f), new Vector2(-120, 0),
                                 new Vector2(230, 34), 22, FontStyles.Normal, ColInk, TextAlignmentOptions.Right);

            // Cụm điều khiển của người chơi — TabletopUIManager chỉ bật nó khi tới lượt bạn.
            var controls = MakeRect(bar, "BidControls", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                                    new Vector2(0.5f, 0f), Vector2.zero, new Vector2(620, 140));
            r.controls = controls.gameObject;

            BuildBidSlider(controls, r);

            var row = MakeRect(controls, "ButtonRow", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                               new Vector2(0.5f, 0f), new Vector2(0, 14), new Vector2(560, 74));
            var hl = Undo.AddComponent<HorizontalLayoutGroup>(row.gameObject);
            hl.spacing = 24; hl.childAlignment = TextAnchor.MiddleCenter;
            hl.childControlWidth = false; hl.childControlHeight = false;
            hl.childForceExpandWidth = false; hl.childForceExpandHeight = false;

            r.bid  = MakeButton(row, "BidButton",  "ĐẶT GIÁ", true,  out r.bidLabel);
            r.pass = MakeButton(row, "PassButton", "BỎ CUỘC", false, out r.passLabel);

            r.controls.SetActive(false);
            return r;
        }

        /// <summary>
        /// Thanh kéo chọn mức giá (mỗi nấc 1 xu) + chữ "+N xu" bên phải. Dựng bằng DefaultControls
        /// với sprite có sẵn của Unity, nên núm kéo tròn thật chứ không phải ô vuông.
        /// </summary>
        private static void BuildBidSlider(RectTransform controls, AuctionRefs r)
        {
            var sliderRow = MakeRect(controls, "BidSliderRow", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                                     new Vector2(0.5f, 0.5f), new Vector2(0, 112), new Vector2(560, 36));

            var res = new DefaultControls.Resources
            {
                standard   = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd"),
                background = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Background.psd"),
                knob       = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd"),
            };
            var go = DefaultControls.CreateSlider(res);
            go.name = "BidSlider";
            Undo.RegisterCreatedObjectUndo(go, "Tạo BidSlider");

            var rt = (RectTransform)go.transform;
            rt.SetParent(sliderRow, false);
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(410, 26);

            var bg = go.transform.Find("Background")?.GetComponent<Image>();
            if (bg != null) bg.color = new Color(0f, 0f, 0f, 0.55f);
            var fill = go.transform.Find("Fill Area/Fill")?.GetComponent<Image>();
            if (fill != null) fill.color = ColGold;
            var knob = go.transform.Find("Handle Slide Area/Handle")?.GetComponent<Image>();
            if (knob != null) knob.color = Color.white;

            // Đoạn xám từ 0 tới giá hiện tại — phần không được chọn. Nằm TRONG Fill Area, đứng
            // sau Fill, nên cùng hệ toạ độ với phần tô vàng và vẽ đè lên nó: phần vàng còn lộ ra
            // chính là số xu đặt THÊM. TabletopUIManager kéo anchorMax.x mỗi lượt.
            if (fill != null)
            {
                var lockedImg = MakeImage((RectTransform)fill.transform.parent, "LockedZone",
                                          Vector2.zero, Vector2.zero, Vector2.zero, new Color(0.38f, 0.37f, 0.35f, 1f));
                var lz = lockedImg.rectTransform;
                lz.anchorMin = Vector2.zero;
                lz.anchorMax = new Vector2(0.4f, 1f);
                // Pivot, vị trí và đệm ngang lấy y hệt Fill, thì hai mép trái khớp nhau đúng pixel.
                lz.pivot = fill.rectTransform.pivot;
                lz.anchoredPosition = fill.rectTransform.anchoredPosition;
                lz.sizeDelta = fill.rectTransform.sizeDelta;
                lockedImg.sprite = fill.sprite;
                lockedImg.type = fill.type;
                lockedImg.raycastTarget = false;
                lz.SetSiblingIndex(fill.transform.GetSiblingIndex() + 1);
                r.lockedZone = lz;
            }

            var slider = go.GetComponent<Slider>();
            slider.wholeNumbers = true;
            // Thanh vẽ theo cả túi tiền (0 → số xu); giá trị thật do TabletopUIManager đặt mỗi lượt.
            slider.minValue = 0;
            slider.maxValue = 10;
            slider.value = 5;
            r.slider = slider;

            r.sliderValue = MakeText(sliderRow, "BidSliderValueText", new Vector2(1f, 0.5f), Vector2.zero,
                                     new Vector2(130, 34), 26, FontStyles.Bold, ColGold,
                                     TextAlignmentOptions.Right, new Vector2(1f, 0.5f));
            r.sliderValue.text = "+1 xu";
            Outline(r.sliderValue);   // nằm thẳng trên gờ cát, không có hộp nền
        }

        /// <summary>primary = nút vàng chữ nâu (hành động chính), còn lại là nút xám chữ kem.</summary>
        private static Button MakeButton(RectTransform parent, string name, string label,
                                         bool primary, out TextMeshProUGUI labelText)
        {
            var rt = MakeRect(parent, name, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                              new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(240, 68));
            var img = Undo.AddComponent<Image>(rt.gameObject);
            img.color = primary ? ColGold : ColGray;
            if (Skin(img, primary ? _btnGold : _btnGray, ButtonPPU)) img.color = Color.white;
            Color fg = primary ? ColBtnInk : ColInk;
            var btn = Undo.AddComponent<Button>(rt.gameObject);
            btn.targetGraphic = img;

            labelText = MakeText(rt, name + "Text", new Vector2(0.5f, 0.5f), Vector2.zero,
                                 new Vector2(230, 50), 28, FontStyles.Bold, fg, TextAlignmentOptions.Center);
            labelText.text = label;
            return btn;
        }

        // ============================================================
        //  ĐỒNG HỒ ĐẾM NGƯỢC
        // ============================================================

        private static BidTimerView BuildBidTimer(RectTransform canvas)
        {
            // Chỉ là CHỮ SỐ, không vòng không hộp. Image trong uGUI mà không gán sprite thì
            // Unity vẽ ra hình vuông — "vòng tròn" đếm ngược sẽ thành một cục vuông xoay vòng.
            // Muốn có vòng thật thì phải có sprite hình khuyên rồi mới dùng Filled/Radial360.
            // Ngay trên đỉnh thanh đấu giá (đáy 20 + cao AuctionBarHeight) — thanh cao thêm thì số đếm lên theo.
            var badge = MakeRect(canvas, "BidTimerBadge", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                                 new Vector2(0.5f, 0f), new Vector2(0, 20 + AuctionBarHeight + 18), new Vector2(240, 80));

            var secs = MakeText(badge, "SecondsText", new Vector2(0.5f, 0.5f), Vector2.zero,
                                new Vector2(240, 80), 60, FontStyles.Bold, Color.white, TextAlignmentOptions.Center);
            Outline(secs, 0.3f);

            badge.gameObject.SetActive(false);

            var view = Undo.AddComponent<BidTimerView>(canvas.gameObject);
            var so = new SerializedObject(view);
            so.FindProperty("panel").objectReferenceValue = badge.gameObject;
            so.FindProperty("secondsText").objectReferenceValue = secs;
            // BidTimerView ghi đè màu chữ mỗi frame, nên phải đặt màu Ở ĐÂY mới ăn.
            so.FindProperty("normalColor").colorValue = new Color(1.00f, 0.97f, 0.88f);
            so.FindProperty("urgentColor").colorValue = new Color(1.00f, 0.42f, 0.35f);
            // ringBackground / ringFill để trống — BidTimerView đã null-check cả hai.
            so.ApplyModifiedPropertiesWithoutUndo();
            return view;
        }

        // ============================================================
        //  DICE PANEL
        // ============================================================

        private static DiceResultView BuildDicePanel(RectTransform canvas)
        {
            // Cục xúc xắc 3D chiếm khoảng ±265px quanh tâm màn hình, nên bảng này phải xuống
            // dưới hẳn — nếu không hai thứ đè lên nhau đúng lúc cần nhìn nhất.
            var p = MakeRect(canvas, "DicePanel", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                             new Vector2(0.5f, 0.5f), new Vector2(0, -330), new Vector2(460, 170));
            var bg = MakeImage(p, "ValueBg", new Vector2(0f, 0.5f), new Vector2(60, 0),
                               new Vector2(92, 92), new Color(1f, 0.84f, 0.15f));
            var owner = MakeText(p, "DiceOwnerText", new Vector2(0.5f, 1f), new Vector2(0, -20),
                                 new Vector2(440, 38), 26, FontStyles.Normal, ColInk, TextAlignmentOptions.Center);
            var value = MakeText(bg, "DiceValueText", new Vector2(0.5f, 0.5f), Vector2.zero,
                                 new Vector2(88, 84), 54, FontStyles.Bold, new Color(0.13f, 0.10f, 0.04f), TextAlignmentOptions.Center);
            var result = MakeText(p, "DiceResultText", new Vector2(0.5f, 0f), new Vector2(26, 26),
                                  new Vector2(370, 44), 26, FontStyles.Bold, ColInk, TextAlignmentOptions.Center);
            Outline(owner);
            Outline(result);

            p.gameObject.SetActive(false);

            var view = Undo.AddComponent<DiceResultView>(canvas.gameObject);
            var so = new SerializedObject(view);
            so.FindProperty("panel").objectReferenceValue = p.gameObject;
            so.FindProperty("popTarget").objectReferenceValue = bg.rectTransform;
            so.FindProperty("valueBackground").objectReferenceValue = bg;
            so.FindProperty("ownerText").objectReferenceValue = owner;
            so.FindProperty("valueText").objectReferenceValue = value;
            so.FindProperty("resultText").objectReferenceValue = result;
            // Bảng kết quả giờ chỉ hiện SAU khi cục xúc xắc dừng, nên phải giữ lâu hơn —
            // 1.1s cũ là tắt trước cả lúc người chơi kịp đọc.
            so.FindProperty("holdSeconds").floatValue = 1.8f;
            so.ApplyModifiedPropertiesWithoutUndo();
            return view;
        }

        // ============================================================
        //  TARGET PANEL
        // ============================================================

        private static TargetSelectionUI BuildTargetPanel(RectTransform canvas)
        {
            var p = MakeFullScreen(canvas, "TargetPanel");
            MakeImage(p, "Dimmer", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(W, H), ColDim);

            var prompt = MakeText(p, "TargetPrompt", new Vector2(0.5f, 0.5f), new Vector2(0, 120),
                                  new Vector2(1000, 60), 34, FontStyles.Bold, ColInk, TextAlignmentOptions.Center);

            var row = MakeRect(p, "OptionRow", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                               new Vector2(0.5f, 0.5f), new Vector2(0, -30), new Vector2(960, 160));
            var hl = Undo.AddComponent<HorizontalLayoutGroup>(row.gameObject);
            hl.spacing = 16; hl.childAlignment = TextAnchor.MiddleCenter;
            hl.childControlWidth = false; hl.childControlHeight = false;
            hl.childForceExpandWidth = false; hl.childForceExpandHeight = false;

            var buttons = new List<Button>();
            var labels = new List<TextMeshProUGUI>();
            for (int i = 1; i <= 6; i++)
            {
                var rt = MakeRect(row, $"Option_{i}", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                                  new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(140, 150));
                var img = Undo.AddComponent<Image>(rt.gameObject);
                img.color = new Color(0.18f, 0.21f, 0.27f);
                var b = Undo.AddComponent<Button>(rt.gameObject);
                b.targetGraphic = img;
                var lab = MakeText(rt, $"Option_{i}_Label", new Vector2(0.5f, 0.5f), Vector2.zero,
                                   new Vector2(128, 138), 20, FontStyles.Normal, ColInk, TextAlignmentOptions.Center);
                buttons.Add(b); labels.Add(lab);
            }

            p.gameObject.SetActive(false);

            var view = Undo.AddComponent<TargetSelectionUI>(canvas.gameObject);
            var so = new SerializedObject(view);
            so.FindProperty("panel").objectReferenceValue = p.gameObject;
            so.FindProperty("promptText").objectReferenceValue = prompt;
            FillList(so.FindProperty("optionButtons"), buttons.ConvertAll(x => (Object)x));
            FillList(so.FindProperty("optionLabels"), labels.ConvertAll(x => (Object)x));
            so.ApplyModifiedPropertiesWithoutUndo();
            return view;
        }

        // ============================================================
        //  CARD ZOOM PANEL
        // ============================================================

        private static CardZoomView BuildCardZoomPanel(RectTransform canvas)
        {
            var p = MakeFullScreen(canvas, "CardZoomPanel");

            // Alpha 0: vẫn ăn click để bấm ra ngoài là đóng, nhưng KHÔNG làm tối màn hình.
            var dim = MakeImage(p, "ZoomDimmer", new Vector2(0.5f, 0.5f), Vector2.zero,
                                new Vector2(W, H), new Color(0, 0, 0, 0f));
            var dismiss = Undo.AddComponent<Button>(dim.gameObject);
            dismiss.targetGraphic = dim;
            dismiss.transition = Selectable.Transition.None;

            // Cụm chứa cả hai lớp thẻ, để hiệu ứng bung ra / thu về phóng ĐÚNG tấm thẻ —
            // phóng cả panel thì nút bấm-ra-ngoài phủ toàn màn hình cũng co lại theo,
            // và dòng chữ gợi ý dưới đáy nhảy vào giữa.
            var group = MakeRect(p, "ZoomCardGroup", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                                 new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(540, 900));

            // Lớp dự phòng cho thẻ chưa có ảnh (hiện chỉ còn MINI_07)
            var textCard = MakeImage(group, "ZoomCard", new Vector2(0.5f, 0.5f), Vector2.zero,
                                     new Vector2(540, 900), new Color(0.992f, 0.980f, 0.949f));
            var headerBg = MakeImage(textCard, "ZoomHeaderBg", new Vector2(0.5f, 1f), new Vector2(0, -66),
                                     new Vector2(540, 132), ColGold);
            var tType = MakeText(textCard, "ZoomCardType", new Vector2(0.5f, 0.5f), new Vector2(0, 384),
                                 new Vector2(480, 60), 44, FontStyles.Bold, Color.black, TextAlignmentOptions.Center);
            var tName = MakeText(textCard, "ZoomCardName", new Vector2(0.5f, 0.5f), new Vector2(0, 268),
                                 new Vector2(480, 70), 52, FontStyles.Bold, Color.black, TextAlignmentOptions.Center);
            var tDesc = MakeText(textCard, "ZoomCardDesc", new Vector2(0.5f, 0.5f), new Vector2(0, 118),
                                 new Vector2(460, 220), 32, FontStyles.Normal, Color.black, TextAlignmentOptions.Center);
            var tPrice = MakeText(textCard, "ZoomCardPrice", new Vector2(0.5f, 0.5f), new Vector2(0, -290),
                                  new Vector2(360, 60), 36, FontStyles.Bold, new Color(0.60f, 0.42f, 0.09f), TextAlignmentOptions.Center);

            var face = MakeImage(group, "ZoomCardFace", new Vector2(0.5f, 0.5f), Vector2.zero,
                                 new Vector2(540, 900), Color.white);
            face.preserveAspect = false;

            var hint = MakeText(p, "ZoomHint", new Vector2(0.5f, 0f), new Vector2(0, 52),
                                new Vector2(520, 40), 24, FontStyles.Normal,
                                new Color(0.847f, 0.804f, 0.706f), TextAlignmentOptions.Center);
            hint.text = "Bấm ra ngoài để đóng";
            Outline(hint);   // lớp mờ đã trong suốt nên chữ này cũng nằm thẳng trên cảnh

            p.gameObject.SetActive(false);

            var view = Undo.AddComponent<CardZoomView>(canvas.gameObject);
            var so = new SerializedObject(view);
            so.FindProperty("panel").objectReferenceValue = p.gameObject;
            so.FindProperty("dismissButton").objectReferenceValue = dismiss;
            so.FindProperty("cardFaceImage").objectReferenceValue = face;
            so.FindProperty("backMysterySprite").objectReferenceValue =
                AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/Cards/BACK_Mystery.png");
            so.FindProperty("portraitSize").vector2Value = new Vector2(540, 900);
            so.FindProperty("popTarget").objectReferenceValue = group;
            so.FindProperty("textCardRoot").objectReferenceValue = textCard.gameObject;
            so.FindProperty("headerBackground").objectReferenceValue = headerBg;
            so.FindProperty("cardTypeText").objectReferenceValue = tType;
            so.FindProperty("cardNameText").objectReferenceValue = tName;
            so.FindProperty("cardDescText").objectReferenceValue = tDesc;
            so.FindProperty("cardPriceText").objectReferenceValue = tPrice;
            so.ApplyModifiedPropertiesWithoutUndo();
            return view;
        }

        // ============================================================
        //  VICTORY PANEL
        // ============================================================

        private class VictoryRefs { public GameObject panel; public TextMeshProUGUI winner; public Button restart; }

        private static VictoryRefs BuildVictoryPanel(RectTransform canvas)
        {
            var p = MakeFullScreen(canvas, "VictoryPanel");
            MakeImage(p, "Dimmer", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(W, H),
                      new Color(0, 0, 0, 0.82f));
            var winner = MakeText(p, "WinnerText", new Vector2(0.5f, 0.5f), new Vector2(0, 60),
                                  new Vector2(1200, 120), 64, FontStyles.Bold, ColGold, TextAlignmentOptions.Center);
            var restart = MakeButton(p, "RestartButton", "CHƠI LẠI", true, out _);
            var rrt = (RectTransform)restart.transform;
            rrt.anchorMin = rrt.anchorMax = rrt.pivot = new Vector2(0.5f, 0.5f);
            rrt.anchoredPosition = new Vector2(0, -90);

            p.gameObject.SetActive(false);
            return new VictoryRefs { panel = p.gameObject, winner = winner, restart = restart };
        }

        // ============================================================
        //  KÉO THẢ TabletopUIManager
        // ============================================================

        private static void WireManagers(RectTransform canvas, List<PlayerSlotUI> slots,
            TextMeshProUGUI announce, AuctionRefs a, VictoryRefs v,
            DiceResultView dice, TargetSelectionUI target, CardZoomView zoom, BidTimerView timer)
        {
            var mgr = canvas.GetComponent<TabletopUIManager>();
            if (mgr == null) mgr = Undo.AddComponent<TabletopUIManager>(canvas.gameObject);

            var so = new SerializedObject(mgr);
            so.FindProperty("eventAnnouncementText").objectReferenceValue = announce;
            // roundText / turnStatusText: để trống — không còn thanh HUD trên đỉnh
            so.FindProperty("auctionPanel").objectReferenceValue = a.panel;
            so.FindProperty("currentBidText").objectReferenceValue = a.curBid;
            so.FindProperty("highestBidderText").objectReferenceValue = a.highest;
            so.FindProperty("currentTurnBidderText").objectReferenceValue = a.turn;
            so.FindProperty("bidButton").objectReferenceValue = a.bid;
            so.FindProperty("passButton").objectReferenceValue = a.pass;
            so.FindProperty("bidButtonText").objectReferenceValue = a.bidLabel;
            so.FindProperty("passButtonText").objectReferenceValue = a.passLabel;
            so.FindProperty("bidControls").objectReferenceValue = a.controls;
            so.FindProperty("bidSlider").objectReferenceValue = a.slider;
            so.FindProperty("bidSliderValueText").objectReferenceValue = a.sliderValue;
            so.FindProperty("bidSliderLockedZone").objectReferenceValue = a.lockedZone;
            so.FindProperty("victoryPanel").objectReferenceValue = v.panel;
            so.FindProperty("winnerText").objectReferenceValue = v.winner;
            so.FindProperty("restartButton").objectReferenceValue = v.restart;
            // Nhóm Card Center Area PHẢI để trống — thẻ bài do Card3DView lo, kéo vào là đá nhau.
            FillList(so.FindProperty("playerSlots"), slots.ConvertAll(x => (Object)x));
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // ============================================================
        //  TIỆN ÍCH
        // ============================================================

        // ============================================================
        //  BẢNG NHẮC TUNG XÚC XẮC
        // ============================================================

        private static DiceRollPrompt BuildRollPrompt(RectTransform canvas, GameObject auctionBar)
        {
            // Nằm cùng dải đáy với thanh đấu giá — hai cái thay phiên nhau, không bao giờ
            // cùng hiện, nên người chơi chỉ thấy đúng một nút tại một thời điểm.
            var p = MakeRect(canvas, "RollPromptPanel", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                             new Vector2(0.5f, 0f), new Vector2(0, 20), new Vector2(660, 200));

            var owner = MakeText(p, "RollOwnerText", new Vector2(0.5f, 1f), new Vector2(0, -22),
                                 new Vector2(640, 44), 30, FontStyles.Bold, ColInk, TextAlignmentOptions.Center);
            Outline(owner);

            var count = MakeText(p, "RollCountdownText", new Vector2(0.5f, 1f), new Vector2(0, -74),
                                 new Vector2(200, 60), 48, FontStyles.Bold, ColGold, TextAlignmentOptions.Center);
            Outline(count, 0.3f);

            var btn = MakeButton(p, "RollButton", "TUNG XÚC XẮC", true, out var btnLabel);
            var brt = (RectTransform)btn.transform;
            brt.anchorMin = brt.anchorMax = brt.pivot = new Vector2(0.5f, 0f);
            brt.anchoredPosition = new Vector2(0, 16);
            brt.sizeDelta = new Vector2(360, 76);

            p.gameObject.SetActive(false);

            var view = Undo.AddComponent<DiceRollPrompt>(canvas.gameObject);
            var so = new SerializedObject(view);
            so.FindProperty("panel").objectReferenceValue = p.gameObject;
            so.FindProperty("ownerText").objectReferenceValue = owner;
            so.FindProperty("countdownText").objectReferenceValue = count;
            so.FindProperty("rollButton").objectReferenceValue = btn;
            so.FindProperty("rollButtonText").objectReferenceValue = btnLabel;
            so.FindProperty("auctionBar").objectReferenceValue = auctionBar;
            so.FindProperty("humanSeconds").floatValue = 5f;
            so.ApplyModifiedPropertiesWithoutUndo();
            return view;
        }

        // ============================================================
        //  BẢNG CHÀO MUA (CHỢ ĐEN)
        // ============================================================

        private static CardOfferPrompt BuildOfferPrompt(RectTransform canvas, GameObject auctionBar)
        {
            // Phủ kín màn hình, nền tối — đây là một quyết định phải dừng lại mà cân nhắc,
            // khác hẳn nút tung xúc xắc chỉ nằm nép dưới đáy.
            var p = MakeFullScreen(canvas, "CardOfferPanel");
            var dim = MakeImage(p, "OfferDim", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(W, H), ColDim);
            dim.raycastTarget = true;   // chặn click xuyên xuống thẻ 3D phía sau

            var title = MakeText(p, "OfferTitleText", new Vector2(0.5f, 1f), new Vector2(0, -110),
                                 new Vector2(1200, 50), 36, FontStyles.Bold, ColGold, TextAlignmentOptions.Center);
            Outline(title, 0.25f);

            var face = MakeImage(p, "OfferCardFace", new Vector2(0.5f, 0.5f), new Vector2(0, 70),
                                 new Vector2(324, 540), Color.white);
            face.preserveAspect = true;
            face.raycastTarget = false;

            // Cụm chữ dự phòng nằm ĐÈ đúng chỗ ảnh, cho thẻ chưa có file ảnh.
            var fb = MakeRect(p, "OfferTextFallback", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                              new Vector2(0.5f, 0.5f), new Vector2(0, 70), new Vector2(324, 540));
            MakeImage(fb, "FallbackBg", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(324, 540), ColDark);
            var fbName = MakeText(fb, "FallbackNameText", new Vector2(0.5f, 1f), new Vector2(0, -40),
                                  new Vector2(292, 80), 32, FontStyles.Bold, ColInk, TextAlignmentOptions.Center);
            var fbDesc = MakeText(fb, "FallbackDescText", new Vector2(0.5f, 0.5f), new Vector2(0, -20),
                                  new Vector2(292, 320), 24, FontStyles.Normal, ColInk, TextAlignmentOptions.Top);

            var offer = MakeText(p, "OfferDetailText", new Vector2(0.5f, 0.5f), new Vector2(0, -240),
                                 new Vector2(1000, 44), 28, FontStyles.Bold, ColInk, TextAlignmentOptions.Center);
            Outline(offer, 0.2f);

            var count = MakeText(p, "OfferCountdownText", new Vector2(0.5f, 0.5f), new Vector2(0, -292),
                                 new Vector2(200, 56), 44, FontStyles.Bold, ColGold, TextAlignmentOptions.Center);
            Outline(count, 0.3f);

            var buy = MakeButton(p, "OfferBuyButton", "MUA", true, out var buyLabel);
            var brt = (RectTransform)buy.transform;
            brt.anchoredPosition = new Vector2(-150, -372);
            brt.sizeDelta = new Vector2(280, 74);

            var skip = MakeButton(p, "OfferSkipButton", "BỎ QUA", false, out _);
            var srt = (RectTransform)skip.transform;
            srt.anchoredPosition = new Vector2(150, -372);
            srt.sizeDelta = new Vector2(280, 74);

            p.gameObject.SetActive(false);

            var view = Undo.AddComponent<CardOfferPrompt>(canvas.gameObject);
            var so = new SerializedObject(view);
            so.FindProperty("panel").objectReferenceValue = p.gameObject;
            so.FindProperty("titleText").objectReferenceValue = title;
            so.FindProperty("offerText").objectReferenceValue = offer;
            so.FindProperty("countdownText").objectReferenceValue = count;
            so.FindProperty("cardFaceImage").objectReferenceValue = face;
            so.FindProperty("textFallbackRoot").objectReferenceValue = fb.gameObject;
            so.FindProperty("fallbackNameText").objectReferenceValue = fbName;
            so.FindProperty("fallbackDescText").objectReferenceValue = fbDesc;
            so.FindProperty("buyButton").objectReferenceValue = buy;
            so.FindProperty("buyButtonText").objectReferenceValue = buyLabel;
            so.FindProperty("skipButton").objectReferenceValue = skip;
            so.FindProperty("auctionBar").objectReferenceValue = auctionBar;
            so.FindProperty("humanSeconds").floatValue = 12f;
            // CardOfferPrompt ghi đè màu chữ đếm ngược mỗi frame, nên phải đặt màu Ở ĐÂY mới ăn.
            so.FindProperty("normalColor").colorValue = new Color(1.00f, 0.97f, 0.88f);
            so.FindProperty("urgentColor").colorValue = new Color(1.00f, 0.42f, 0.35f);
            so.ApplyModifiedPropertiesWithoutUndo();
            return view;
        }

        // ============================================================
        //  Ô THOẠI LỊCH SỬ (LỀ PHẢI)
        // ============================================================

        private static ChatLogView BuildChatLog(RectTransform canvas)
        {
            // Lề phải rộng ~394px vẫn đang bỏ trống. Ô này cao 520 nên nằm gọn giữa hai bảng
            // góc phải (mỗi bảng cao 125, cách mép 26) mà không chạm vào cái nào.
            const float LogW = 380f, LogH = 520f, TitleH = 34f;
            // Có khung thì lề trong rộng hơn, chữ và thanh cuộn mới nằm trong viền vàng.
            float Pad = _framePanel != null ? 26f : 14f;

            var p = MakeRect(canvas, "ChatLogPanel", new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                             new Vector2(1f, 0.5f), new Vector2(-PanelMargin, 0), new Vector2(LogW, LogH));

            // Nền phải bắt được raycast: ScrollRect nằm trên panel, nhưng con trỏ thì chạm vào
            // nền này — sự kiện kéo nổi bọt lên panel. Nền trong suốt là không kéo được.
            var bg = MakeImage(p, "ChatLogBg", new Vector2(0.5f, 0.5f), Vector2.zero,
                               new Vector2(LogW, LogH), new Color(0.06f, 0.055f, 0.04f, 0.88f));
            if (Skin(bg, _framePanel, PanelPPU)) bg.color = Color.white;
            bg.raycastTarget = true;

            var title = MakeText(p, "ChatLogTitle", new Vector2(0f, 1f), new Vector2(Pad, -Pad),
                                 new Vector2(LogW - Pad * 2f, TitleH), 22, FontStyles.Bold, ColGold,
                                 TextAlignmentOptions.Left, new Vector2(0f, 1f));
            title.text = "NHẬT KÝ VÁN ĐẤU";

            var viewport = MakeRect(p, "ChatLogViewport", Vector2.zero, Vector2.one,
                                    new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            viewport.offsetMin = new Vector2(Pad, Pad);
            viewport.offsetMax = new Vector2(-Pad - 10f, -(Pad + TitleH + 6f));   // chừa 10px cho thanh cuộn
            Undo.AddComponent<RectMask2D>(viewport.gameObject);

            // Content chính là ô chữ: neo dính mép trên và giãn ngang, chiều cao do
            // ContentSizeFitter tự tính. Pivot phải là mép TRÊN thì ScrollRect mới hiểu
            // verticalNormalizedPosition = 0 nghĩa là đáy.
            var logText = MakeText(viewport, "ChatLogText", new Vector2(0.5f, 1f), Vector2.zero,
                                   new Vector2(0, 40), 20, FontStyles.Normal, ColInk,
                                   TextAlignmentOptions.TopLeft, new Vector2(0.5f, 1f));
            var lrt = logText.rectTransform;
            lrt.anchorMin = new Vector2(0f, 1f);
            lrt.anchorMax = new Vector2(1f, 1f);
            lrt.pivot = new Vector2(0.5f, 1f);
            lrt.anchoredPosition = Vector2.zero;
            lrt.sizeDelta = new Vector2(0, 40);
            logText.text = string.Empty;
            logText.enableWordWrapping = true;
            logText.raycastTarget = false;
            logText.lineSpacing = 8f;

            var fitter = Undo.AddComponent<ContentSizeFitter>(logText.gameObject);
            fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var bar = BuildScrollbar(p, Pad, TitleH);

            var scroll = Undo.AddComponent<ScrollRect>(p.gameObject);
            scroll.viewport = viewport;
            scroll.content = lrt;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 30f;
            scroll.inertia = false;
            scroll.verticalScrollbar = bar;
            scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;

            var view = Undo.AddComponent<ChatLogView>(canvas.gameObject);
            var so = new SerializedObject(view);
            so.FindProperty("panel").objectReferenceValue = p.gameObject;
            so.FindProperty("scroll").objectReferenceValue = scroll;
            so.FindProperty("logText").objectReferenceValue = logText;
            so.ApplyModifiedPropertiesWithoutUndo();
            return view;
        }

        private static Scrollbar BuildScrollbar(RectTransform panel, float pad, float titleH)
        {
            var rt = MakeRect(panel, "ChatLogScrollbar", new Vector2(1f, 0f), new Vector2(1f, 1f),
                              new Vector2(1f, 0.5f), Vector2.zero, Vector2.zero);
            rt.offsetMin = new Vector2(-pad - 8f, pad);
            rt.offsetMax = new Vector2(-pad, -(pad + titleH + 6f));

            var track = Undo.AddComponent<Image>(rt.gameObject);
            track.color = new Color(1f, 1f, 1f, 0.06f);

            var area = MakeRect(rt, "SlidingArea", Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
                                Vector2.zero, Vector2.zero);
            area.offsetMin = Vector2.zero;
            area.offsetMax = Vector2.zero;

            var handle = MakeRect(area, "Handle", Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
                                  Vector2.zero, Vector2.zero);
            handle.offsetMin = Vector2.zero;
            handle.offsetMax = Vector2.zero;
            var handleImg = Undo.AddComponent<Image>(handle.gameObject);
            handleImg.color = new Color(0.91f, 0.77f, 0.35f, 0.55f);

            var bar = Undo.AddComponent<Scrollbar>(rt.gameObject);
            bar.targetGraphic = handleImg;
            bar.handleRect = handle;
            bar.direction = Scrollbar.Direction.BottomToTop;
            return bar;
        }

        // ============================================================
        //  XÚC XẮC 3D
        // ============================================================

        private static void WireDiceCube(RectTransform canvas)
        {
            var cam = Camera.main;
            var cube = (cam != null) ? cam.transform.Find("DiceCube") : null;
            if (cube == null)
            {
                Debug.LogWarning("[CanvasBuilder] Chưa thấy DiceCube dưới Main Camera — " +
                                 "chạy \"Coinpybara ▸ Dựng sân đấu\" trước rồi chạy lại menu này.");
                return;
            }

            var view = canvas.GetComponent<Dice3DView>();
            if (view == null) view = Undo.AddComponent<Dice3DView>(canvas.gameObject);

            var so = new SerializedObject(view);
            so.FindProperty("diceCube").objectReferenceValue = cube.gameObject;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // ============================================================
        //  NHỊP ĐỘ VÁN ĐẤU
        // ============================================================

        /// <summary>
        /// Scene đã lưu sẵn giá trị cũ cho các field serialize, nên sửa mặc định trong code là
        /// KHÔNG ăn vào scene. Phải ghi đè bằng SerializedObject thì mới có tác dụng.
        /// </summary>
        [MenuItem("Coinpybara/Công cụ lẻ/Áp dụng nhịp độ ván đấu", false, 102)]
        internal static void ApplyPacing()
        {
            var auction = Object.FindObjectOfType<Coinpybara.Auction.AuctionManager>();
            if (auction != null)
            {
                var so = new SerializedObject(auction);
                so.FindProperty("bidTimeoutSeconds").floatValue = 18f;
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(auction);
            }
            else Debug.LogWarning("[CanvasBuilder] Không thấy AuctionManager trong scene — chưa đặt được đồng hồ 18s.");

            var gm = Object.FindObjectOfType<Coinpybara.Core.GameManager>();
            if (gm != null)
            {
                var so = new SerializedObject(gm);
                so.FindProperty("drawDelay").floatValue = 0.8f;
                so.FindProperty("revealDelay").floatValue = 2.2f;
                so.FindProperty("botThinkMin").floatValue = 3f;
                so.FindProperty("botThinkMax").floatValue = 5f;
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(gm);
            }
            else Debug.LogWarning("[CanvasBuilder] Không thấy GameManager trong scene — chưa đặt được thời gian bot suy nghĩ.");

            // CardZoomView nằm trên chính Canvas — cũng là field serialize nên phải ghi đè.
            var zoom = Object.FindObjectOfType<CardZoomView>();
            if (zoom != null)
            {
                var so = new SerializedObject(zoom);
                so.FindProperty("autoPeekSeconds").floatValue = 3f;
                so.FindProperty("autoPeekWarmup").floatValue = 1.1f;
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(zoom);
            }

            Debug.Log("[CanvasBuilder] Nhịp độ: người chơi 18s mỗi lượt (hết giờ tự Bỏ cuộc), " +
                      "bot suy nghĩ 3–5s, thẻ lật lên tự phóng to 3s.");
        }

        // ============================================================
        //  FONT TIẾNG VIỆT
        // ============================================================

        private static TMP_FontAsset _font;

        /// <summary>
        /// Font asset stock của TMP (LiberationSans SDF) chỉ nướng sẵn ASCII — mọi dấu tiếng Việt
        /// sẽ ra ô vuông. Ở đây tạo một font asset chế độ **Dynamic**: TMP tự nạp glyph từ file
        /// .ttf gốc khi gặp ký tự mới, nên đủ dấu mà không phải nướng lại atlas bằng tay.
        /// </summary>
        private static TMP_FontAsset EnsureFont()
        {
            if (_font != null) return _font;

            const string outPath = "Assets/Fonts/Coinpybara SDF.asset";
            _font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(outPath);
            if (_font != null) return _font;

            // Ưu tiên font người dùng tự bỏ vào Assets/Fonts/ (Be Vietnam Pro, Baloo 2…),
            // không có thì dùng LiberationSans của TMP.
            Font src = null;
            foreach (var guid in AssetDatabase.FindAssets("t:Font", new[] { "Assets/Fonts" }))
            {
                src = AssetDatabase.LoadAssetAtPath<Font>(AssetDatabase.GUIDToAssetPath(guid));
                if (src != null) break;
            }
            if (src == null)
                src = AssetDatabase.LoadAssetAtPath<Font>("Assets/TextMesh Pro/Fonts/LiberationSans.ttf");

            if (src == null)
            {
                Debug.LogWarning("[CanvasBuilder] Không tìm thấy file font nào — dùng font mặc định của TMP. " +
                                 "Dấu tiếng Việt có thể ra ô vuông.");
                return null;
            }

            System.IO.Directory.CreateDirectory("Assets/Fonts");
            _font = TMP_FontAsset.CreateFontAsset(src);
            _font.name = "Coinpybara SDF";
            AssetDatabase.CreateAsset(_font, outPath);
            if (_font.atlasTextures != null && _font.atlasTextures.Length > 0)
            {
                _font.atlasTextures[0].name = "Atlas";
                AssetDatabase.AddObjectToAsset(_font.atlasTextures[0], _font);
            }
            if (_font.material != null)
            {
                _font.material.name = "Coinpybara SDF Material";
                AssetDatabase.AddObjectToAsset(_font.material, _font);
            }
            AssetDatabase.SaveAssets();

            Debug.Log($"[CanvasBuilder] Đã tạo font động <b>{outPath}</b> từ <b>{src.name}</b>. " +
                      "Nếu dấu tiếng Việt vẫn lỗi, bỏ một file .ttf có đủ dấu vào Assets/Fonts/ rồi xoá file này và chạy lại.");
            return _font;
        }

        private static void FillList(SerializedProperty list, List<Object> values)
        {
            list.ClearArray();
            list.arraySize = values.Count;
            for (int i = 0; i < values.Count; i++)
                list.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        }

        private static Color Fade(Color c, float a) { c.a = a; return c; }

        /// <summary>
        /// Viền đen cho chữ nằm THẲNG trên cảnh 3D (không có hộp nền phía sau).
        /// Mặt sân và gờ đều sáng màu nên chữ không viền là chìm nghỉm.
        /// </summary>
        private static void Outline(TextMeshProUGUI t, float width = 0.22f)
        {
            t.outlineWidth = width;
            t.outlineColor = Color.black;
        }

        private static RectTransform MakeFullScreen(RectTransform parent, string name)
        {
            var rt = MakeRect(parent, name, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f),
                              Vector2.zero, Vector2.zero);
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            return rt;
        }

        private static RectTransform MakeRect(RectTransform parent, string name, Vector2 aMin, Vector2 aMax,
                                              Vector2 pivot, Vector2 pos, Vector2 size)
        {
            var g = new GameObject(name, typeof(RectTransform));
            Undo.RegisterCreatedObjectUndo(g, "Tạo " + name);
            var rt = (RectTransform)g.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = aMin; rt.anchorMax = aMax; rt.pivot = pivot;
            rt.anchoredPosition = pos; rt.sizeDelta = size;
            rt.localScale = Vector3.one;
            return rt;
        }

        // Overload tiện tay: nhận thẳng Image làm cha thay vì phải .rectTransform mỗi lần.
        private static Image MakeImage(Image parent, string name, Vector2 anchor, Vector2 pos,
                                       Vector2 size, Color color)
            => MakeImage(parent.rectTransform, name, anchor, pos, size, color);

        private static TextMeshProUGUI MakeText(Image parent, string name, Vector2 anchor, Vector2 pos,
                                                Vector2 size, float fontSize, FontStyles style,
                                                Color color, TextAlignmentOptions align)
            => MakeText(parent.rectTransform, name, anchor, pos, size, fontSize, style, color, align);

        private static Image MakeImage(RectTransform parent, string name, Vector2 anchor, Vector2 pos,
                                       Vector2 size, Color color)
        {
            var rt = MakeRect(parent, name, anchor, anchor, new Vector2(0.5f, 0.5f), pos, size);
            var img = Undo.AddComponent<Image>(rt.gameObject);
            img.color = color;
            return img;
        }

        private static TextMeshProUGUI MakeText(RectTransform parent, string name, Vector2 anchor, Vector2 pos,
                                                Vector2 size, float fontSize, FontStyles style,
                                                Color color, TextAlignmentOptions align, Vector2? pivot = null)
        {
            var rt = MakeRect(parent, name, anchor, anchor, pivot ?? new Vector2(0.5f, 0.5f), pos, size);
            var t = Undo.AddComponent<TextMeshProUGUI>(rt.gameObject);
            var f = EnsureFont();
            if (f != null) t.font = f;
            t.fontSize = fontSize;
            t.fontStyle = style;
            t.color = color;
            t.alignment = align;
            t.enableWordWrapping = true;
            t.raycastTarget = false;
            t.text = name;
            return t;
        }
    }
}
