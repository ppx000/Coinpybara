using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Coinpybara.UI;
using Coinpybara.Player;
using static Coinpybara.EditorTools.FigmaSkin;
using static Coinpybara.EditorTools.GameplaySkin;

namespace Coinpybara.EditorTools
{
    /// <summary>
    /// Dựng lại toàn bộ `[Canvas_TabletopUI]` theo Figma "Coinpybara Gameplay UI" (gói bàn giao 04/11/2026)
    /// và kéo thả sẵn mọi tham chiếu cho các script UI. Toạ độ chép từ figma/spec/frames: (x, y) góc trên-trái,
    /// khung 1920×1080; phần nào neo cạnh/góc thì giữ đúng khoảng cách tới cạnh đó.
    ///
    /// Hình (nền bảng, nút, viên thuốc...) vẽ bằng FigmaSkin thành PNG trong Sprites/UI/Gameplay/Generated.
    /// Chạy lại được: Canvas cũ (nếu còn) bị xoá rồi dựng mới, nằm gọn trong một nhóm Undo.
    /// </summary>
    public static class CanvasBuilder
    {
        private const string CanvasName = "[Canvas_TabletopUI]";
        private const float W = 1920f, H = 1080f;
        private const float PanelW = 356f, PanelH = 125f, PanelMargin = 26f;

        private static readonly string[] PanelNames = { "Panel_Ban", "Panel_BotTrai", "Panel_BotTren", "Panel_BotPhai" };
        // Ghế 0 dưới-trái, 1 trên-trái, 2 trên-phải, 3 dưới-phải.
        private static readonly Vector2[] PanelCorner = { new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0) };

        // ============================================================

        [MenuItem("Coinpybara/Dựng Canvas UI", false, 11)]
        private static void Build()
        {
            if (!EditorUtility.DisplayDialog("Dựng Canvas UI Coinpybara",
                "Sẽ dựng lại toàn bộ [Canvas_TabletopUI] theo Figma: 4 bảng góc (6 trạng thái), bảng tin, nhật ký, " +
                "thanh đấu giá, bảng mời tung, kết quả đồng xu, phóng to thẻ, Chợ đen, chọn đối thủ, chọn bảo vật " +
                "trên khay, màn thắng — và kéo thả sẵn mọi tham chiếu. Phần bám mép nằm trong vùng an toàn (tránh tai thỏ).\n\n" +
                "Canvas cũ nếu còn sẽ bị XOÁ.\n\nCtrl+Z một lần là hoàn tác hết.",
                "Dựng", "Huỷ")) return;

            Undo.SetCurrentGroupName("Dựng Canvas UI Coinpybara");
            int group = Undo.GetCurrentGroup();

            var old = GameObject.Find(CanvasName);
            if (old != null) Undo.DestroyObjectImmediate(old);

            EnsureFont();
            EnsureEventSystem();
            var canvas = MakeCanvas();

            var slots = new List<PlayerSlotUI>();
            for (int seat = 0; seat < 4; seat++) slots.Add(BuildCornerPanel(canvas, seat));
            // Cặp bảo vật (HANDOFF_Coinpybara_XungKhacCongHuong): dải 3 cặp cạnh từng khung + bảng chi tiết, ô "Vòng n" (bám vùng an toàn).
            for (int seat = 0; seat < 4; seat++)
            {
                var strip = PairUIBuilder.BuildStrip(canvas, seat);
                var so = new SerializedObject(slots[seat]);
                so.FindProperty("pairStrip").objectReferenceValue = strip;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            PairUIBuilder.BuildDetail(canvas);
            PairUIBuilder.BuildRoundBadge(canvas);

            var feed = BuildFeed(canvas, out var pills);
            BuildChatLog(canvas);
            var auction = BuildAuctionBar(canvas);
            BuildRollPrompt(canvas, auction.panel);
            BuildCoinResult(canvas);
            // Mọi thứ bám mép (bảng góc, bảng tin, nhật ký, thanh đấu giá...) vào vùng an toàn — tránh tai thỏ.
            // Các bảng dựng sau phủ kín màn hình (lớp tối) với nội dung ở giữa → để ngoài.
            UIKit.WrapInSafeArea(canvas);
            BuildCardZoomPanel(canvas);
            BuildOfferPrompt(canvas, auction.panel);
            BuildTargetPanel(canvas);
            BuildTraySelect(canvas);
            // Lớp phủ cả màn của Cặp bảo vật + biểu ngữ vòng mới (sort 605: trên bánh răng 600, dưới pop-up Cài đặt 610). Xu bay vào khung lúc phát lương: CoinFlowView sẵn có.
            PairUIBuilder.BuildIntro(canvas);
            PairUIBuilder.BuildTrigger(canvas);
            PairUIBuilder.BuildRoundBanner(canvas);
            var victory = BuildVictory(canvas);
            Undo.AddComponent<BidTimerView>(canvas.gameObject);   // đồng hồ đặt giá → viền bảng góc

            WireManagers(canvas, slots, feed, pills, auction);
            WireDiceCube(canvas);
            WireCellNumbers();
            if (!PodiumBuilder.Wire(victory))
                Debug.LogWarning("[CanvasBuilder] Chưa có cảnh bục [Podium] — chạy Coinpybara ▸ Dựng màn thắng để nối màn thắng.");
            ApplyPacing();

            Undo.CollapseUndoOperations(group);
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            Selection.activeGameObject = canvas.gameObject;
            EditorGUIUtility.PingObject(canvas.gameObject);

            Debug.Log("<color=#6FC2B0>[CanvasBuilder] Dựng Canvas xong (Figma Gameplay UI).</color> " +
                      "Bấm Play — tới lượt bạn thì thanh đấu giá mở rộng và viền thời gian chạy quanh bảng góc.");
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
        //  4 BẢNG GÓC (component PlayerPanel)
        // ============================================================

        private static PlayerSlotUI BuildCornerPanel(RectTransform canvas, int seat)
        {
            var corner = PanelCorner[seat];
            bool right = corner.x > 0.5f, bottom = corner.y < 0.5f;
            Color seatColor = PlayerPalette.Get(seat);

            // Neo theo góc Canvas → tự đúng ở mọi tỉ lệ màn hình.
            var panel = Anchored(canvas, PanelNames[seat], corner, corner,
                                 new Vector2(right ? -PanelMargin : PanelMargin, bottom ? PanelMargin : -PanelMargin),
                                 new Vector2(PanelW, PanelH));

            // Bị đếm giờ thì PlayerSlotUI bật overrideSorting để nhấc bảng lên trên lớp phủ tối.
            var lift = Undo.AddComponent<Canvas>(panel.gameObject);
            lift.overrideSorting = false;

            // Spotlight: vòng sáng màu ghế, ra ngoài bảng 6px (Figma "Viền sáng" 368×137, r32, nét 6, toả 24).
            var glow = Inset(panel, "TurnGlow", -6f);
            var glowBar = Bar(glow, "Ring", 32f, 3f, 6f, 24f, seatColor, Fade(seatColor, 0.7f));
            glow.gameObject.SetActive(false);

            // Timed: rãnh tối kín vòng + vạch sáng giảm dần ("Rãnh thời gian" + "Viền thời gian").
            var timed = Inset(panel, "Timed", -6f);
            var track = Bar(timed, "Track", 32f, 3f, 6f, 26f, Hex("#14203E", 0.6f), Color.clear);
            var bar = Bar(timed, "Bar", 32f, 3f, 6f, 22f, SeatLightColor(seat), Fade(seatColor, 0.6f));
            timed.gameObject.SetActive(false);

            var bg = Place(panel, Panel(seat), "PanelBg");
            var jailBg = Place(panel, PanelJail(seat), "JailBg");
            jailBg.color = new Color(1f, 1f, 1f, 0f);

            // Warning: viền sọc cam/navy 7px phía trong mép bảng + biểu tượng cảnh báo ở góc trên phía trong màn hình.
            var warn = Inset(panel, "Warning", 0f);
            var stripes = Bar(warn, "Stripes", 26f, 3.5f, 7f, 0f, Hex("#FFB020"), Color.clear);
            stripes.SetDash(14f, Hex("#1E2A3A"));
            IconImage(warn, "Icon", right ? -10f : 318f, -14f, 48f, 48f, Icon("Icon_Warning.png"));
            warn.gameObject.SetActive(false);

            // Avatar luôn về phía mép màn hình (hai bảng bên phải soi gương).
            var av = Box(panel, "Avatar", right ? 257f : 21f, 24f, 78f, 78f);
            var avFill = Place(av, AvatarFill(), "Fill");
            avFill.color = seatColor;
            var portrait = IconImage(av, "Portrait", 4f, 4f, 70f, 70f, null);
            portrait.enabled = false;
            var ring = Place(av, AvatarRing(), "Ring");

            var align = right ? TextAlignmentOptions.MidlineRight : TextAlignmentOptions.MidlineLeft;
            var nameT = FText(panel, "NameText", right ? 16f : 105f, 23f, 235f, 44f, 30f, true, Color.white, align, NavyOutline, SeatName[seat]);
            nameT.enableWordWrapping = false;

            // Chip xu: viên thuốc co theo chữ, icon trước số (Figma "Số xu" / "Chip xu").
            var chip = Box(panel, "CoinChip", right ? 251f : 105f, 65f, 113f, 38f);
            if (right) { chip.pivot = new Vector2(1f, 1f); chip.anchoredPosition = new Vector2(251f, -65f); }
            var chipBg = Place(chip, Pill("CoinChip", 38f, "#14203E", 0.42f), "Bg");
            IgnoreLayout(chipBg.gameObject);
            Row(chip, 5, 14, 6);
            var coinIcon = IconImage(chip, "Icon", 0f, 0f, 30f, 30f, Icon("Icon_Xu.png", 128));
            Fixed(coinIcon.gameObject, 30f, 30f);
            var coinT = FText(chip, "CoinText", 0f, 0f, 60f, 42f, 26f, false, Color.white, TextAlignmentOptions.MidlineLeft, NavyOutline, "0 xu");
            coinT.enableWordWrapping = false;

            // Chữ +N bay lên phía trong màn hình của chip (Figma "+3 bay lên").
            var delta = Box(panel, "CoinDeltaAnchor", right ? 58f : 238f, 53f, 60f, 56f);

            // Nhãn trạng thái: dưới bảng ở hai ghế trên, trên bảng ở hai ghế dưới; cách bảng 8px.
            var status = Box(panel, "Status", right ? PanelW : 0f, bottom ? -50f : PanelH + 8f, 200f, 42f);
            if (right) { status.pivot = new Vector2(1f, 1f); status.anchoredPosition = new Vector2(PanelW, status.anchoredPosition.y); }
            var statusBg = Place(status, StatusPill(StatusKind.Jail), "Bg");
            IgnoreLayout(statusBg.gameObject);
            Row(status, 6, 18, 6);
            var statusIcon = IconImage(status, "Icon", 0f, 0f, 36f, 36f, Icon("Icon_Jail.png", 128));
            Fixed(statusIcon.gameObject, 36f, 36f);
            var statusT = FText(status, "StatusText", 0f, 0f, 160f, 35f, 22f, true, Color.white, TextAlignmentOptions.Midline, NavyOutline, "");
            statusT.enableWordWrapping = false;
            status.gameObject.SetActive(false);

            var comp = Undo.AddComponent<PlayerSlotUI>(panel.gameObject);
            var so = new SerializedObject(comp);
            so.FindProperty("playerNameText").objectReferenceValue = nameT;
            so.FindProperty("playerAvatarBg").objectReferenceValue = avFill;
            so.FindProperty("avatarRing").objectReferenceValue = ring;
            so.FindProperty("playerAvatar").objectReferenceValue = portrait;
            so.FindProperty("coinCountText").objectReferenceValue = coinT;
            so.FindProperty("coinChip").objectReferenceValue = chipBg;
            so.FindProperty("coinIcon").objectReferenceValue = coinIcon;
            so.FindProperty("slotBackground").objectReferenceValue = bg;
            so.FindProperty("jailBackground").objectReferenceValue = jailBg;
            so.FindProperty("statusRoot").objectReferenceValue = status.gameObject;
            so.FindProperty("statusPill").objectReferenceValue = statusBg;
            so.FindProperty("statusIcon").objectReferenceValue = statusIcon;
            so.FindProperty("statusBadgeText").objectReferenceValue = statusT;
            FillList(so.FindProperty("statusPills"), new List<Object>
            {
                StatusPill(StatusKind.Jail).sprite, StatusPill(StatusKind.Warning).sprite,
                StatusPill(StatusKind.Freeze).sprite, StatusPill(StatusKind.Bonus).sprite,
            });
            FillList(so.FindProperty("statusIcons"), new List<Object>
            {
                Icon("Icon_Jail.png", 128), Icon("Icon_Warning.png", 128), Icon("Icon_Freeze.png", 128), Icon("Icon_Bonus.png", 128),
            });
            so.FindProperty("jailTextMaterial").objectReferenceValue = GrayOutline;
            so.FindProperty("turnHighlight").objectReferenceValue = glow.gameObject;
            so.FindProperty("timedRoot").objectReferenceValue = timed.gameObject;
            so.FindProperty("timedTrack").objectReferenceValue = track;
            so.FindProperty("timedBar").objectReferenceValue = bar;
            so.FindProperty("liftCanvas").objectReferenceValue = lift;
            so.FindProperty("warningRoot").objectReferenceValue = warn.gameObject;
            so.FindProperty("deltaAnchor").objectReferenceValue = delta;
            so.ApplyModifiedPropertiesWithoutUndo();
            return comp;
        }

        // ============================================================
        //  BẢNG TIN (HUD Bảng tin sự kiện) — neo trên-giữa
        // ============================================================

        private static RectTransform BuildFeed(RectTransform canvas, out List<RectTransform> pills)
        {
            var feed = Anchored(canvas, "EventFeed", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -10f), new Vector2(1120f, 130f));
            var pillSkin = Bake("FeedPill", 92f, 42f, Slice.Full, RR(0, 0, 92, 42, 21, Solid("#14203E", 0.62f)));
            pills = new List<RectTransform>();
            for (int i = 0; i < 3; i++)
            {
                var p = Anchored(feed, $"Line_{i}", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -44f * i), new Vector2(600f, 42f));
                Undo.AddComponent<CanvasGroup>(p.gameObject).blocksRaycasts = false;
                Place(p, pillSkin, "Bg");
                var t = FText(p, "Text", 0, 0, 600, 42, 26f, true, Color.white, TextAlignmentOptions.Center, NavyOutline, "");
                StretchInside(t.rectTransform, 20f, 0f);
                p.gameObject.SetActive(false);
                pills.Add(p);
            }
            return feed;
        }

        // ============================================================
        //  NHẬT KÝ VÁN ĐẤU (HUD Nhật ký) — neo phải-giữa
        // ============================================================

        private static ChatLogView BuildChatLog(RectTransform canvas)
        {
            const float LogW = 356f, LogH = 520f;
            var p = Anchored(canvas, "ChatLogPanel", new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-PanelMargin, 0f), new Vector2(LogW, LogH));

            // Nền phải bắt được raycast: ScrollRect nằm trên panel, con trỏ chạm vào nền này — sự kiện kéo nổi bọt lên.
            var bg = Place(p, NavyPanel("LogPanel", LogH, 26f, 0.9f), "Bg", raycast: true);

            var title = FText(p, "ChatLogTitle", 12, 6, 332, 44, 27f, true, Color.white, TextAlignmentOptions.Center, NavyOutline, "NHẬT KÝ VÁN ĐẤU");
            Flat(p, "TitleRule", 18, 52, 320, 2, Hex("#8FD3FF", 0.55f));

            var viewport = Box(p, "ChatLogViewport", 16, 60, 314, 448);
            Undo.AddComponent<RectMask2D>(viewport.gameObject);

            // Content chính là ô chữ: neo mép trên, giãn ngang, chiều cao do ContentSizeFitter tính.
            // Pivot mép TRÊN thì ScrollRect mới hiểu verticalNormalizedPosition = 0 là đáy.
            var logText = FText(viewport, "ChatLogText", 0, 0, 314, 40, 20f, false, Color.white, TextAlignmentOptions.TopLeft, null, "");
            var lrt = logText.rectTransform;
            lrt.anchorMin = new Vector2(0f, 1f);
            lrt.anchorMax = new Vector2(1f, 1f);
            lrt.pivot = new Vector2(0.5f, 1f);
            lrt.anchoredPosition = Vector2.zero;
            lrt.sizeDelta = new Vector2(0, 40);
            logText.paragraphSpacing = 30f;   // Figma: mỗi dòng cách nhau 6px (cỡ chữ 20)
            var fitter = Undo.AddComponent<ContentSizeFitter>(logText.gameObject);
            fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var bar = BuildScrollbar(p);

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
            so.FindProperty("bodyColor").colorValue = Color.white;
            so.ApplyModifiedPropertiesWithoutUndo();

            BuildLogDrawer(canvas, p, scroll);
            return view;
        }

        /// <summary>
        /// Nhật ký thu gọn (HANDOFF_Coinpybara_NhatKyThuGon, bản B): CanvasGroup + vuốt-đóng cho bảng, dải NHẬT KÝ
        /// 72×264 (vùng bấm 112: thêm 40 về phía sân) với mũi tên, vạch, chữ dọc, chấm đếm chưa đọc; ChatLogDrawer
        /// trên Canvas điều khiển cả bảng, dải và nút cài đặt (prefab InGameMenu).
        /// Cột điều khiển cao 348 = cài đặt 72 + hở 12 + dải 264, tâm trùng tâm dọc → dải ở y −42, cài đặt ở y +138.
        /// </summary>
        private static void BuildLogDrawer(RectTransform canvas, RectTransform panel, ScrollRect scroll)
        {
            var group = Undo.AddComponent<CanvasGroup>(panel.gameObject);

            var strip = Anchored(canvas, "ChatLogStrip", new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                                 new Vector2(-26f - 356f - 12f, -42f), new Vector2(112f, 264f));
            var hit = Undo.AddComponent<Image>(strip.gameObject);
            hit.color = new Color(1f, 1f, 1f, 0f);
            var face = Box(strip, "Face", 40, 0, 72, 264);
            var faceBg = Place(face, DrawerTile("LogStripTile", 72, 264, 26, 8), "Bg");
            var btn = Undo.AddComponent<Button>(strip.gameObject);
            btn.targetGraphic = faceBg;

            // 1. Ô mũi tên cao 92: chevron trắng nét 3,4 khung 30×40 (path M5 4 L12 12 L5 20 trên khung 16×24).
            const float k = 40f / 24f, ox = (30f - 16f * k) * 0.5f;
            var chev = IconImage(face, "MuiTen", (72f - 30f) * 0.5f, (92f - 40f) * 0.5f, 30, 40,
                Bake("LogChevron", 30, 40, Slice.None, Lines(3.4f * k, Solid("#FFFFFF"),
                    new[] { new Vector2(ox + 5 * k, 4 * k), new Vector2(ox + 12 * k, 12 * k), new Vector2(ox + 5 * k, 20 * k) })).sprite);
            var crt = chev.rectTransform;
            crt.pivot = new Vector2(0.5f, 0.5f);   // xoay quanh tâm
            crt.anchoredPosition += new Vector2(15f, -20f);

            // 2. Vạch 44×2 #8FD3FF 55%.
            Flat(face, "Vach", 14, 92, 44, 2, Hex("#8FD3FF", 0.55f));

            // 3. Chữ dọc "NHẬT KÝ" (writing-mode vertical-rl = cả dòng xoay 90° chiều kim đồng hồ), cách vạch 16.
            var label = FText(face, "Chu", 0, 0, 130, 30, 22f, true, Color.white, TextAlignmentOptions.MidlineLeft, null, "NHẬT KÝ");
            label.enableWordWrapping = false;
            label.characterSpacing = 3f / 22f * 100f;   // giãn chữ 3px
            var lrt = label.rectTransform;
            lrt.pivot = new Vector2(0f, 0.5f);
            lrt.anchoredPosition = new Vector2(36f, -(92f + 2f + 16f));   // đầu dòng ở tâm ngang dải, ngay dưới vạch
            lrt.localRotation = Quaternion.Euler(0f, 0f, -90f);

            // Chấm đếm chưa đọc: viên thuốc cao 40, rộng ≥ 40, lệch (−20, +8) so với góc trên-trái dải.
            var badge = ShopBuilder.Hug(face, "ChuaDoc", -20, 8, 40, Vector2.up,
                Bake("LogUnreadBadge", 52, 40, Slice.Horizontal,
                     RR(0, 0, 52, 40, 20, V("#FF8FA3", "#E5485F"), Solid("#FFFFFF"), 3, Align.Inside, Drop("#0A142E", 0.3f, 0, 3, 0))),
                8, 8, 0, 0, 0);
            Undo.AddComponent<LayoutElement>(badge.gameObject).minWidth = 40;
            // Hug neo trái → nội dung canh trái; số 1 chữ số (rộng < 40) bị dồn sang trái chấm (ảnh chụp 24/11). Canh giữa.
            badge.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.MiddleCenter;
            var badgeText = ShopBuilder.HText(badge, "So", "1", 21, true, Color.white, null);
            badgeText.alignment = TextAlignmentOptions.Center;
            badge.gameObject.SetActive(false);

            var drawer = Undo.AddComponent<ChatLogDrawer>(canvas.gameObject);
            var so = new SerializedObject(drawer);
            so.FindProperty("panel").objectReferenceValue = panel;
            so.FindProperty("panelGroup").objectReferenceValue = group;
            so.FindProperty("scroll").objectReferenceValue = scroll;
            so.FindProperty("strip").objectReferenceValue = strip;
            so.FindProperty("stripButton").objectReferenceValue = btn;
            so.FindProperty("chevron").objectReferenceValue = crt;
            so.FindProperty("badge").objectReferenceValue = badge.gameObject;
            so.FindProperty("badgeText").objectReferenceValue = badgeText;
            so.ApplyModifiedPropertiesWithoutUndo();

            var swipe = Undo.AddComponent<ChatLogSwipe>(panel.gameObject);
            var sso = new SerializedObject(swipe);
            sso.FindProperty("drawer").objectReferenceValue = drawer;
            sso.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>Rãnh 6px #FFF@0.14, thanh #8FD3FF@0.85 (Figma "Rãnh cuộn" / "Thanh cuộn").</summary>
        private static Scrollbar BuildScrollbar(RectTransform panel)
        {
            var round = Bake("RoundBar6", 6f, 14f, Slice.Full, RR(0, 0, 6, 14, 3, Solid("#FFFFFF")));
            var rt = Box(panel, "ChatLogScrollbar", 336, 64, 6, 440);
            var track = Undo.AddComponent<Image>(rt.gameObject);
            Apply(track, round);
            track.color = new Color(1f, 1f, 1f, 0.14f);

            var area = Box(rt, "SlidingArea", 0, 0, 6, 440);
            StretchInside(area, 0f, 0f);
            var handle = Box(area, "Handle", 0, 0, 6, 160);
            StretchInside(handle, 0f, 0f);
            var handleImg = Undo.AddComponent<Image>(handle.gameObject);
            Apply(handleImg, round);
            handleImg.color = Hex("#8FD3FF", 0.85f);

            var bar = Undo.AddComponent<Scrollbar>(rt.gameObject);
            bar.targetGraphic = handleImg;
            bar.handleRect = handle;
            bar.direction = Scrollbar.Direction.BottomToTop;
            return bar;
        }

        // ============================================================
        //  THANH ĐẤU GIÁ — neo dưới-giữa, cao 106 / 186 / 142 tuỳ lượt (TabletopUIManager xếp lại)
        // ============================================================

        private class AuctionRefs
        {
            public GameObject panel, controls;
            public RectTransform infoPill, lockedZone, fill;
            public TextMeshProUGUI curBid, highest, turn, bidLabel, passLabel, sliderValue;
            public Button bid, pass;
            public Slider slider;
        }

        private static AuctionRefs BuildAuctionBar(RectTransform canvas)
        {
            var r = new AuctionRefs();
            // Đáy thanh ngang đáy bảng góc (PanelMargin 26 — user chốt 06/12/2026: các bảng đáy cùng một đường, không sát mép màn).
            var bar = Anchored(canvas, "AuctionBar", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, PanelMargin), new Vector2(900f, 186f));
            r.panel = bar.gameObject;
            Place(bar, NavyPanel("AuctionPanel", 186f, 28f, 1f, Slice.Full), "Bg");

            r.turn = FText(bar, "CurBidderTurnText", 22, 6, 330, 44, 26f, true, Gold, TextAlignmentOptions.MidlineLeft, NavyOutline, "");
            r.turn.enableWordWrapping = false;

            // Ô thông tin giá: "Giá hiện tại: 5 xu" | "Trả cao nhất: Capy Xù".
            r.infoPill = Box(bar, "BidInfoPill", 360, 6, 520, 44);
            Place(r.infoPill, Pill("InfoPill", 44f, "#14203E", 0.9f, "#8FD3FF", 1f, 2f), "Bg");
            r.curBid = FText(r.infoPill, "CurrentBidText", 10, 0, 190, 44, 24f, false, Color.white, TextAlignmentOptions.Center, null, "");
            Flat(r.infoPill, "Divider", 204, 9, 2, 26, Hex("#8FD3FF", 0.6f));
            r.highest = FText(r.infoPill, "HighestBidderText", 208, 0, 304, 44, 24f, false, Color.white, TextAlignmentOptions.Center, null, "");

            // Cụm điều khiển của người chơi — TabletopUIManager chỉ bật nó khi tới lượt bạn.
            var controls = Box(bar, "BidControls", 0, 52, 900, 134);
            r.controls = controls.gameObject;
            BuildBidSlider(controls, r);

            r.sliderValue = FText(controls, "BidSliderValueText", 750, 2, 124, 44, 28f, true, Hex("#FFE27A"), TextAlignmentOptions.MidlineRight, NavyOutline, "+1 xu");
            // Bỏ cuộc (lựa chọn tiêu cực) bên trái, Đặt giá bên phải (user chốt 06/12/2026; TabletopUIManager xếp lại theo bề ngang).
            r.pass = MakeButton(controls, "PassButton", 158, 52, 280, 72, Kind.Gray, "Bỏ cuộc", 32f, out r.passLabel);
            r.bid = MakeButton(controls, "BidButton", 462, 52, 280, 72, Kind.Orange, "Đặt giá", 32f, out r.bidLabel);

            r.controls.SetActive(false);
            return r;
        }

        /// <summary>
        /// Thanh kéo chọn giá theo cả túi tiền (Figma "Thanh kéo chọn giá"): rãnh navy viền xanh, đoạn khoá xám
        /// có ổ khoá từ 0 tới giá hiện tại, đoạn đã chọn cam tới núm đồng xu. TabletopUIManager kéo đoạn khoá mỗi lượt.
        /// </summary>
        private static void BuildBidSlider(RectTransform controls, AuctionRefs r)
        {
            var root = Box(controls, "BidSlider", 26, 2, 714, 44);
            var slider = Undo.AddComponent<Slider>(root.gameObject);

            var trackRt = Box(root, "Background", 0, 11, 714, 22);
            Place(trackRt, Bake("SliderTrack", 44f, 22f, Slice.Horizontal, RR(0, 0, 44, 22, 11, Solid("#14203E"), Solid("#8FD3FF"), 2)), "Bg");

            // Fill Area thụt vào 2px như Figma ("Đoạn khoá" bắt đầu ở x 538 trong rãnh 536).
            // Hai viên tách nhau như Figma: "Đoạn khoá" 0 → giá hiện tại, "Đoạn đã chọn" từ đó tới núm.
            // Slider của Unity luôn tô fillRect từ 0 nên KHÔNG giao fillRect; TabletopUIManager đặt neo đoạn cam.
            var fillArea = Box(root, "Fill Area", 2, 13, 710, 18);
            var fill = Box(fillArea, "Fill", 0, 0, 0, 18);
            fill.anchorMin = new Vector2(0.4f, 0f);
            fill.anchorMax = new Vector2(0.5f, 1f);
            fill.pivot = new Vector2(0f, 0.5f);
            fill.offsetMin = fill.offsetMax = Vector2.zero;
            var fillImg = Undo.AddComponent<Image>(fill.gameObject);
            Apply(fillImg, Bake("SliderFill", 40f, 18f, Slice.Horizontal, RR(0, 0, 40, 18, 9, V("#FFE27A", "#F79902"))));
            fillImg.raycastTarget = false;

            var locked = Box(fillArea, "LockedZone", 0, 0, 0, 18);
            locked.anchorMin = Vector2.zero;
            locked.anchorMax = new Vector2(0.4f, 1f);
            locked.pivot = new Vector2(0f, 0.5f);
            locked.offsetMin = locked.offsetMax = Vector2.zero;
            var lockedImg = Undo.AddComponent<Image>(locked.gameObject);
            Apply(lockedImg, Bake("SliderLocked", 40f, 18f, Slice.Horizontal, RR(0, 0, 40, 18, 9, V("#7A8798", "#5A6676"))));
            lockedImg.raycastTarget = false;
            var lockIcon = IconImage(locked, "Lock", 0, 0, 34, 34, Icon("Icon_Lock.png", 128));
            var lrt = lockIcon.rectTransform;
            lrt.anchorMin = lrt.anchorMax = lrt.pivot = new Vector2(0.5f, 0.5f);
            lrt.anchoredPosition = Vector2.zero;
            r.lockedZone = locked;

            var handleArea = Box(root, "Handle Slide Area", 2, 0, 710, 44);
            var handle = Box(handleArea, "Handle", 0, 0, 46, 46);
            handle.anchorMin = new Vector2(0.5f, 0.5f);
            handle.anchorMax = new Vector2(0.5f, 0.5f);
            handle.pivot = new Vector2(0.5f, 0.5f);
            handle.anchoredPosition = Vector2.zero;
            // Slider kéo dãn Handle theo chiều dọc (neo y 0..1) nên núm nằm trong khung cố định 46×46 giữa Handle.
            var knobBox = Box(handle, "Knob", 0, 0, 46, 46);
            knobBox.anchorMin = knobBox.anchorMax = knobBox.pivot = new Vector2(0.5f, 0.5f);
            knobBox.anchoredPosition = Vector2.zero;
            // Bóng đổ của "Núm" (Figma: mờ 6, lệch xuống 3, #0A142E 45%) theo đĩa xu: Icon_Xu kín 888/1024
            // ô ảnh → đĩa Ø40 giữa ô 46. Vẽ trước để nằm dưới đồng xu.
            Place(knobBox, Bake("SliderKnobShadow", 46f, 46f, Slice.None,
                  Circle(3, 3, 40, Solid("#0A142E", 0f), null, 0f, Align.Inside, Drop("#0A142E", 0.45f, 0, 3, 6))), "Shadow");
            var knob = IconImage(knobBox, "Coin", 0, 0, 46, 46, Icon("Icon_Xu.png", 128));
            var krt = knob.rectTransform;
            krt.anchorMin = Vector2.zero;
            krt.anchorMax = Vector2.one;
            krt.pivot = new Vector2(0.5f, 0.5f);
            krt.offsetMin = krt.offsetMax = Vector2.zero;

            // Ô bắt chạm phủ cả thanh — kéo ở đâu trên rãnh cũng được.
            var hit = Undo.AddComponent<Image>(root.gameObject);
            hit.color = new Color(0f, 0f, 0f, 0f);

            r.fill = fill;
            slider.fillRect = null;
            slider.handleRect = handle;
            slider.targetGraphic = knob;
            slider.direction = Slider.Direction.LeftToRight;
            slider.wholeNumbers = true;
            // Thanh vẽ theo cả túi tiền (0 → số xu); giá trị thật do TabletopUIManager đặt mỗi lượt.
            slider.minValue = 0;
            slider.maxValue = 10;
            slider.value = 5;
            r.slider = slider;
        }

        // ============================================================
        //  BẢNG MỜI TUNG (Gameplay_RollPrompt / _Bot) — cùng dải đáy với thanh đấu giá
        // ============================================================

        private static DiceRollPrompt BuildRollPrompt(RectTransform canvas, GameObject auctionBar)
        {
            var p = Anchored(canvas, "RollPromptPanel", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, PanelMargin), new Vector2(660f, 150f));   // đáy ngang đáy bảng góc
            Place(p, NavyPanel("AuctionPanel", 186f, 28f, 1f, Slice.Full), "Bg");

            var owner = FText(p, "RollOwnerText", 10, 6, 640, 46, 30f, true, Color.white, TextAlignmentOptions.Center, NavyOutline, "");
            var ort = owner.rectTransform;
            ort.anchorMin = new Vector2(0f, 1f);
            ort.anchorMax = new Vector2(1f, 1f);
            ort.pivot = new Vector2(0.5f, 1f);
            ort.offsetMin = new Vector2(10f, ort.offsetMin.y);
            ort.offsetMax = new Vector2(-10f, ort.offsetMax.y);
            ort.anchoredPosition = new Vector2(0f, -6f);
            ort.sizeDelta = new Vector2(-20f, 46f);

            // Nút tung 360×80: icon 70×70 ở đầu nút, chữ nằm trong 280px còn lại.
            var btn = MakeButton(p, "RollButton", 150, 58, 360, 80, Kind.Orange, "TUNG XÚC XẮC", 32f, out var label);
            var brt = (RectTransform)btn.transform;
            brt.anchorMin = brt.anchorMax = brt.pivot = new Vector2(0.5f, 1f);
            brt.anchoredPosition = new Vector2(0f, -58f);
            // Chữ giãn theo nút (MakeButton neo 0→1) → đặt bằng lề: chừa icon bên trái (8 + 70), gờ đáy 7.
            var lrt = label.rectTransform;
            lrt.offsetMin = new Vector2(78f, 7f);
            lrt.offsetMax = new Vector2(-2f, 0f);
            var icon = IconImage(brt, "Icon", 8, 0, 70, 70, Icon("Icon_Dice.png"));

            p.gameObject.SetActive(false);

            var view = Undo.AddComponent<DiceRollPrompt>(canvas.gameObject);
            var so = new SerializedObject(view);
            so.FindProperty("panel").objectReferenceValue = p.gameObject;
            so.FindProperty("ownerText").objectReferenceValue = owner;
            so.FindProperty("rollButton").objectReferenceValue = btn;
            so.FindProperty("rollButtonText").objectReferenceValue = label;
            so.FindProperty("rollIcon").objectReferenceValue = icon;
            so.FindProperty("diceIcon").objectReferenceValue = Icon("Icon_Dice.png");
            so.FindProperty("coinIcon").objectReferenceValue = Icon("Icon_Xu.png", 128);
            so.FindProperty("auctionBar").objectReferenceValue = auctionBar;
            so.FindProperty("humanSeconds").floatValue = 5f;
            so.FindProperty("humanPanelSize").vector2Value = new Vector2(660f, 150f);
            so.FindProperty("botPanelSize").vector2Value = new Vector2(520f, 68f);
            so.ApplyModifiedPropertiesWithoutUndo();
            return view;
        }

        // ============================================================
        //  KẾT QUẢ ĐỒNG XU (Gameplay_CoinResult) — dưới-giữa
        // ============================================================

        private static DiceResultView BuildCoinResult(RectTransform canvas)
        {
            var p = Anchored(canvas, "DicePanel", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, PanelMargin), new Vector2(460f, 170f));   // đáy ngang đáy bảng góc
            p.pivot = new Vector2(0.5f, 0.5f);   // nảy quanh tâm
            p.anchoredPosition = new Vector2(0f, PanelMargin + 85f);   // tâm cách đáy 26 + nửa cao 85 → đáy ngang đáy bảng góc
            Place(p, Bake("CoinResultPanel", 460f, 170f, Slice.Horizontal,
                          RR(0, 0, 460, 170, 30, V("#2A4E7F", "#1E3A5F"), Solid("#FFD45E"), 4, Align.Inside,
                             Drop("#FFD45E", 0.6f, 0, 0, 18), Drop("#0A142E", 0.35f, 0, 6, 14))), "Bg");

            var faceRt = Box(p, "CoinFace", 20, 23, 124, 124);
            var face = Undo.AddComponent<RawImage>(faceRt.gameObject);
            face.raycastTarget = false;

            var owner = FText(p, "DiceOwnerText", 150, 8, 296, 44, 30f, true, Color.white, TextAlignmentOptions.Center, NavyOutline, "");
            var value = FText(p, "DiceValueText", 150, 44, 296, 76, 60f, true, Gold, TextAlignmentOptions.Center, NavyOutline, "");
            var result = FText(p, "DiceResultText", 150, 116, 296, 40, 26f, false, Color.white, TextAlignmentOptions.Center, NavyOutline, "");

            p.gameObject.SetActive(false);

            var view = Undo.AddComponent<DiceResultView>(canvas.gameObject);
            var so = new SerializedObject(view);
            so.FindProperty("panel").objectReferenceValue = p.gameObject;
            so.FindProperty("popTarget").objectReferenceValue = p;
            so.FindProperty("ownerText").objectReferenceValue = owner;
            so.FindProperty("valueText").objectReferenceValue = value;
            so.FindProperty("resultText").objectReferenceValue = result;
            so.FindProperty("coinFace").objectReferenceValue = face;
            // Cùng ảnh với đồng xu 3D: Coin_Heads là mặt capy (NGỬA), Coin_Tails là quả quýt (SẤP).
            so.FindProperty("sapFace").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/Coin/Coin_Tails.png");
            so.FindProperty("nguaFace").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/Coin/Coin_Heads.png");
            so.FindProperty("coinFlipColor").colorValue = Gold;
            // Bảng chỉ hiện SAU khi đồng xu dừng, nên phải giữ đủ lâu để đọc.
            so.FindProperty("holdSeconds").floatValue = 1.8f;
            so.ApplyModifiedPropertiesWithoutUndo();
            return view;
        }

        // ============================================================
        //  PHÓNG TO THẺ (Gameplay_CardZoom)
        // ============================================================

        private static Baked CardShadow() =>
            Bake("CardShadow", 200f, 300f, Slice.Full, RR(0, 0, 200, 300, 32, null, null, 0, Align.Inside, Drop("#0A142E", 0.5f, 0, 14, 36)));

        private static Baked CreamCard() =>
            Bake("CreamCard", 200f, 300f, Slice.Full, RR(0, 0, 200, 300, 32, V("#FFFBF1", "#F4E4C6"), Solid("#E0AE4E"), 7.56f));

        private static CardZoomView BuildCardZoomPanel(RectTransform canvas)
        {
            var p = Full(canvas, "CardZoomPanel");

            // Trong suốt: vẫn ăn click để bấm ra ngoài là đóng, nhưng KHÔNG làm tối màn hình.
            var dim = Dim(p, "ZoomDimmer", new Color(0, 0, 0, 0f));
            var dismiss = Undo.AddComponent<Button>(dim.gameObject);
            dismiss.targetGraphic = dim;
            dismiss.transition = Selectable.Transition.None;

            // Cụm chứa cả hai lớp thẻ, để hiệu ứng bung ra / thu về phóng ĐÚNG tấm thẻ.
            var group = Anchored(p, "ZoomCardGroup", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(540f, 900f));
            var zoomShadow = Place(group, CardShadow(), "Shadow");

            // Lớp dự phòng cho thẻ chưa có ảnh (hiện chỉ còn MINI_07)
            var textCard = Box(group, "ZoomCard", 0, 0, 540, 900);
            var tcImg = Place(textCard, CreamCard(), "Bg");
            var headerBg = Flat(textCard, "ZoomHeaderBg", 26, 26, 488, 120, Gold);
            var ink = Hex("#7A5A33");
            var tType = FText(textCard, "ZoomCardType", 30, 36, 480, 60, 40f, true, Color.white, TextAlignmentOptions.Center, NavyOutline, "");
            var tName = FText(textCard, "ZoomCardName", 30, 170, 480, 120, 48f, true, ink, TextAlignmentOptions.Center, null, "");
            var tDesc = FText(textCard, "ZoomCardDesc", 40, 300, 460, 360, 32f, false, ink, TextAlignmentOptions.Top, null, "");
            var tPrice = FText(textCard, "ZoomCardPrice", 90, 760, 360, 60, 36f, true, Hex("#B9781A"), TextAlignmentOptions.Center, null, "");

            // Neo + pivot GIỮA: thẻ Minigame được CardZoomView xoay −90° quanh pivot — pivot góc thì cả tấm văng ra ngoài.
            var faceRt = Box(group, "ZoomCardFace", 0, 0, 540, 900);
            faceRt.anchorMin = faceRt.anchorMax = faceRt.pivot = new Vector2(0.5f, 0.5f);
            faceRt.anchoredPosition = Vector2.zero;
            var face = Undo.AddComponent<Image>(faceRt.gameObject);
            face.preserveAspect = false;

            // Bỏ viên nhắc "Bấm ra ngoài để đóng" (V03, user chốt 06/12/2026).

            p.gameObject.SetActive(false);

            var view = Undo.AddComponent<CardZoomView>(canvas.gameObject);
            var so = new SerializedObject(view);
            so.FindProperty("panel").objectReferenceValue = p.gameObject;
            so.FindProperty("dismissButton").objectReferenceValue = dismiss;
            so.FindProperty("cardFaceImage").objectReferenceValue = face;
            so.FindProperty("backMysterySprite").objectReferenceValue =
                AssetDatabase.LoadAssetAtPath<Sprite>($"{CardRounding.RoundedDir}/BACK_Mystery.png");   // bản bo góc
            so.FindProperty("portraitSize").vector2Value = new Vector2(540, 900);
            so.FindProperty("cardShadow").objectReferenceValue = zoomShadow.rectTransform;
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
        //  CHỢ ĐEN (Gameplay_BlackMarket)
        // ============================================================

        private static CardOfferPrompt BuildOfferPrompt(RectTransform canvas, GameObject auctionBar)
        {
            // Phủ kín màn hình, nền tối — một quyết định phải dừng lại mà cân nhắc.
            var p = Full(canvas, "CardOfferPanel");
            Dim(p, "OfferDim", Hex("#0A1430", 0.80f));   // chặn click xuyên xuống thẻ 3D phía sau
            var f = CenterFrame(p);

            var title = FText(f, "OfferTitleText", 360, 78, 1200, 90, 48f, true, Gold, TextAlignmentOptions.Center, NavyOutline, "");

            var cardRt = Box(f, "OfferCard", 798, 200, 324, 540);
            Place(cardRt, CardShadow(), "Shadow");
            // Neo + pivot GIỮA: CardOfferPrompt xoay thẻ Minigame −90° quanh pivot (như ZoomCardFace).
            var faceRt = Box(cardRt, "OfferCardFace", 0, 0, 324, 540);
            faceRt.anchorMin = faceRt.anchorMax = faceRt.pivot = new Vector2(0.5f, 0.5f);
            faceRt.anchoredPosition = Vector2.zero;
            var face = Undo.AddComponent<Image>(faceRt.gameObject);
            face.preserveAspect = true;
            face.raycastTarget = false;

            // Cụm chữ dự phòng nằm ĐÈ đúng chỗ ảnh, cho thẻ chưa có file ảnh.
            var fb = Box(cardRt, "OfferTextFallback", 0, 0, 324, 540);
            Place(fb, CreamCard(), "Bg");
            var ink = Hex("#7A5A33");
            var fbName = FText(fb, "FallbackNameText", 16, 40, 292, 80, 30f, true, ink, TextAlignmentOptions.Center, null, "");
            var fbDesc = FText(fb, "FallbackDescText", 16, 140, 292, 320, 22f, false, ink, TextAlignmentOptions.Top, null, "");

            // BỎ QUA (tiêu cực) bên trái, MUA bên phải (user chốt 06/12/2026).
            var skip = MakeButton(f, "OfferSkipButton", 670, 816, 280, 74, Kind.Gray, "BỎ QUA", 32f, out _);
            var buy = MakeButton(f, "OfferBuyButton", 970, 816, 280, 74, Kind.Orange, "MUA", 32f, out var buyLabel);

            p.gameObject.SetActive(false);

            var view = Undo.AddComponent<CardOfferPrompt>(canvas.gameObject);
            var so = new SerializedObject(view);
            so.FindProperty("panel").objectReferenceValue = p.gameObject;
            so.FindProperty("titleText").objectReferenceValue = title;
            so.FindProperty("cardFaceImage").objectReferenceValue = face;
            so.FindProperty("textFallbackRoot").objectReferenceValue = fb.gameObject;
            so.FindProperty("fallbackNameText").objectReferenceValue = fbName;
            so.FindProperty("fallbackDescText").objectReferenceValue = fbDesc;
            so.FindProperty("buyButton").objectReferenceValue = buy;
            so.FindProperty("buyButtonText").objectReferenceValue = buyLabel;
            so.FindProperty("skipButton").objectReferenceValue = skip;
            so.FindProperty("auctionBar").objectReferenceValue = auctionBar;
            so.FindProperty("humanSeconds").floatValue = 12f;
            so.ApplyModifiedPropertiesWithoutUndo();
            return view;
        }

        // ============================================================
        //  CHỌN ĐỐI THỦ (Gameplay_TargetOpponent)
        // ============================================================

        private static TargetSelectionUI BuildTargetPanel(RectTransform canvas)
        {
            var p = Full(canvas, "TargetPanel");
            Dim(p, "Dimmer", DimColor);
            var f = CenterFrame(p);

            var title = FText(f, "TargetTitle", 360, 310, 1200, 90, 64f, true, Gold, TextAlignmentOptions.Center, NavyOutline, "");
            var prompt = FText(f, "TargetPrompt", 360, 398, 1200, 56, 36f, false, Color.white, TextAlignmentOptions.Center, NavyOutline, "");

            // Tối đa 3 đối thủ, thẻ 280×224 cách nhau 24, căn giữa hàng (thẻ ẩn thì hàng tự co).
            var row = Box(f, "OptionRow", 360, 476, 1200, 224);
            var hl = Undo.AddComponent<HorizontalLayoutGroup>(row.gameObject);
            hl.spacing = 24; hl.childAlignment = TextAnchor.UpperCenter;
            hl.childControlWidth = false; hl.childControlHeight = false;
            hl.childForceExpandWidth = false; hl.childForceExpandHeight = false;

            var buttons = new List<Object>();
            var names = new List<Object>();
            var subs = new List<Object>();
            var avBgs = new List<Object>();
            var avs = new List<Object>();
            for (int i = 0; i < 3; i++)
            {
                var b = MakeButton(row, $"Option_{i + 1}", 0, 0, 280, 224, Kind.Blue, "", 94f, out var hidden, 44f);
                hidden.gameObject.SetActive(false);   // Figma: Label của nút ẩn, dùng chữ riêng bên dưới
                var brt = (RectTransform)b.transform;
                var av = Box(brt, "Avatar", 92, 14, 96, 96);
                var fill = Place(av, AvatarFill(), "Fill");
                var face = IconImage(av, "Portrait", 4, 4, 88, 88, null);
                Place(av, AvatarRing(), "Ring");
                var nm = FText(brt, "Name", 6, 108, 268, 50, 32f, true, Color.white, TextAlignmentOptions.Center, NavyOutline, "");
                var sub = FText(brt, "Sub", 6, 152, 268, 44, 24f, false, Color.white, TextAlignmentOptions.Center, NavyOutline, "");
                buttons.Add(b); names.Add(nm); subs.Add(sub); avBgs.Add(fill); avs.Add(face);
            }

            p.gameObject.SetActive(false);

            var view = Undo.AddComponent<TargetSelectionUI>(canvas.gameObject);
            var so = new SerializedObject(view);
            so.FindProperty("panel").objectReferenceValue = p.gameObject;
            so.FindProperty("titleText").objectReferenceValue = title;
            so.FindProperty("promptText").objectReferenceValue = prompt;
            FillList(so.FindProperty("optionButtons"), buttons);
            FillList(so.FindProperty("optionLabels"), names);
            FillList(so.FindProperty("optionSubLabels"), subs);
            FillList(so.FindProperty("optionAvatarBgs"), avBgs);
            FillList(so.FindProperty("optionAvatars"), avs);
            so.ApplyModifiedPropertiesWithoutUndo();
            return view;
        }

        // ============================================================
        //  CHỌN BẢO VẬT TRÊN KHAY (Gameplay_TargetRelic)
        // ============================================================

        private static TraySelectView BuildTraySelect(RectTransform canvas)
        {
            var p = Full(canvas, "TraySelectPanel");
            // Canvas riêng, sort 620: trên nút cài đặt (InGameMenu, 600) để lớp tối phủ cả bánh răng + dải NHẬT KÝ và chặn bấm
            // (user chốt 06/12/2026, ảnh 644); vẫn dưới lớp Hướng dẫn (640) nên bong bóng chỉ dẫn không bị che.
            var trayCanvas = Undo.AddComponent<Canvas>(p.gameObject);
            trayCanvas.overrideSorting = true;
            trayCanvas.sortingOrder = 620;
            Undo.AddComponent<GraphicRaycaster>(p.gameObject);
            var mask = BuildHoleMask(p, Hex("#0A1430", 0.66f), 24f,
                                     Bake("TrayFrame", 140f, 127f, Slice.Full,
                                          RR(0, 0, 140, 127, 30, null, Solid("#FFD45E"), 5, Align.Inside, Drop("#FFD45E", 1f, 0, 0, 18, 2))));

            var pick = Bake("TilePick", 62f, 48f, Slice.None,
                            RR(0, 0, 62, 48, 9, V("#FFE27A", "#F7A81E"), Solid("#FFF6CF"), 3, Align.Inside, Drop("#FFD45E", 1f, 0, 0, 20, 3)));
            // Huỷ giao dịch: cùng kiểu ô, tông đỏ để khỏi lẫn với "nhận".
            var destroy = Bake("TileDestroy", 62f, 48f, Slice.None,
                               RR(0, 0, 62, 48, 9, V("#FF9A8A", "#E5393F"), Solid("#FFE0DC"), 3, Align.Inside, Drop("#FF5A5F", 1f, 0, 0, 20, 3)));

            var badges = new List<Object>();
            for (int i = 0; i < 6; i++)
            {
                var b = Anchored(p, $"Relic_{i + 1}", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(76f, 104f));
                var hit = Undo.AddComponent<Image>(b.gameObject);
                hit.color = new Color(0f, 0f, 0f, 0f);   // vùng bấm trong suốt
                var btn = Undo.AddComponent<Button>(b.gameObject);
                btn.targetGraphic = hit;
                var tile = Anchored(b, "Tile", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(62f, 48f));
                Place(tile, pick, "Bg");
                badges.Add(btn);
            }

            // Gợi ý dưới khay (Figma Gợi ý 620×56, cách đáy 134).
            var hint = Anchored(p, "Hint", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, PanelMargin), new Vector2(620f, 56f));   // đáy ngang đáy bảng góc
            Place(hint, Pill("HintPill56", 56f, "#14203E", 0.85f, "#8FD3FF", 1f, 2f), "Bg");
            var hintT = FText(hint, "Text", 0, 0, 620, 56, 30f, false, Color.white, TextAlignmentOptions.Center, NavyOutline, "");

            p.gameObject.SetActive(false);

            var view = Undo.AddComponent<TraySelectView>(canvas.gameObject);
            var so = new SerializedObject(view);
            so.FindProperty("panel").objectReferenceValue = p.gameObject;
            so.FindProperty("mask").objectReferenceValue = mask;
            so.FindProperty("hintText").objectReferenceValue = hintT;
            FillList(so.FindProperty("badges"), badges);
            so.FindProperty("pickTile").objectReferenceValue = pick.sprite;
            so.FindProperty("destroyTile").objectReferenceValue = destroy.sprite;
            so.ApplyModifiedPropertiesWithoutUndo();
            return view;
        }

        /// <summary>
        /// Nền tối khoét sáng: 4 tấm bao + 4 mảnh góc bo + khung sáng. Mọi mảnh neo giữa <paramref name="p"/>
        /// (cùng hệ toạ độ với canvas), HoleMask đặt bằng toạ độ. Dùng chung cho lớp phủ Hướng dẫn (TutorialBuilder).
        /// </summary>
        internal static HoleMask BuildHoleMask(RectTransform p, Color dim, float radius, Baked frameSkin)
        {
            var mask = Undo.AddComponent<HoleMask>(p.gameObject);
            dim = UIKit.DarkOverlay(dim);   // lớp phủ tối: bù cho không gian màu Linear (cả 4 tấm bao lẫn 4 góc bo)
            var dims = new List<Object>();
            foreach (var n in new[] { "DimTop", "DimBottom", "DimLeft", "DimRight" })
            {
                var img = Flat(p, n, 0, 0, 0, 0, dim, raycast: true);
                Center(img.rectTransform);
                dims.Add(img.rectTransform);
            }
            var cornerSkin = BakeHoleCorner($"HoleCorner_{radius}", radius);
            var corners = new List<Object>();
            foreach (var n in new[] { "CornerTL", "CornerTR", "CornerBR", "CornerBL" })
            {
                var img = Flat(p, n, 0, 0, 0, 0, dim, raycast: true);
                img.sprite = cornerSkin.sprite;
                Center(img.rectTransform);
                img.gameObject.SetActive(false);
                corners.Add(img.rectTransform);
            }
            Image frame = null;
            if (frameSkin != null)
            {
                frame = Flat(p, "HoleFrame", 0, 0, 0, 0, Color.white);
                Apply(frame, frameSkin);
                Center(frame.rectTransform);
                frame.gameObject.SetActive(false);
            }

            var so = new SerializedObject(mask);
            so.FindProperty("canvasRect").objectReferenceValue = p;
            FillList(so.FindProperty("dims"), dims);
            FillList(so.FindProperty("corners"), corners);
            so.FindProperty("frame").objectReferenceValue = frame;
            so.FindProperty("radius").floatValue = radius;
            // Nét khung dày 5 (cả hai chỗ gọi): mép trong nét trùng mép ô sáng.
            so.FindProperty("frameOutset").floatValue = 5f;
            if (frameSkin != null) so.FindProperty("framePad").vector4Value = frameSkin.pad;
            so.ApplyModifiedPropertiesWithoutUndo();
            return mask;
        }

        // ============================================================
        //  MÀN THẮNG (Gameplay_Victory)
        // ============================================================

        private static VictoryPodiumView BuildVictory(RectTransform canvas)
        {
            var p = Full(canvas, "VictoryPanel");
            // Canvas riêng, sort 650: phủ lên cả nút cài đặt (InGameMenu, 600) — ở màn kết quả nút nằm dưới lớp phủ.
            var c = Undo.AddComponent<Canvas>(p.gameObject);
            c.overrideSorting = true;
            c.sortingOrder = 650;
            Undo.AddComponent<GraphicRaycaster>(p.gameObject);

            var overlay = Dim(p, "Overlay", Color.white);
            Apply(overlay, BakeVGradient("VictoryOverlay", Alpha(V("#0D1834", 0f, "#1A2C57", 0.6f, "#0D1834", 1f), 0.97f)));
            overlay.type = Image.Type.Simple;

            var f = CenterFrame(p);
            var light = Box(f, "StageLight", 125, -285, 1300, 1200);
            var lightImg = Undo.AddComponent<Image>(light.gameObject);
            Apply(lightImg, BakeRadial("RadialGlow"));
            lightImg.color = Hex("#FFD173", 0.42f);
            lightImg.raycastTarget = false;

            // Ảnh cảnh bục 3D (camera bục vẽ vào RenderTexture), phủ kín màn hình.
            var podiumRt = Box(p, "Podium3D", 0, 0, W, H);
            StretchInside(podiumRt, 0f, 0f);
            var podium = Undo.AddComponent<RawImage>(podiumRt.gameObject);
            podium.raycastTarget = false;

            // Số hạng: gradient vàng, viền nâu đậm; cỡ theo bục (Figma 140 / 115 / 105 / 82,5).
            float[] rankSize = { 140f, 115f, 105f, 82.5f };
            var ranks = new List<Object>();
            for (int r = 0; r < 4; r++)
            {
                var t = FText(p, $"Rank_{r + 1}", 0, 0, 337.5f, rankSize[r] * 1.25f, rankSize[r], true, Color.white,
                              TextAlignmentOptions.Center, BrownOutline, $"{r + 1}");
                t.rectTransform.anchorMin = t.rectTransform.anchorMax = t.rectTransform.pivot = new Vector2(0.5f, 0.5f);
                t.enableVertexGradient = true;
                t.colorGradient = new VertexGradient(Hex("#FFF0A8"), Hex("#FFF0A8"), Hex("#E9A91E"), Hex("#E9A91E"));
                ranks.Add(t.rectTransform);
            }

            // Bảng tên theo màu ghế, viền vàng nhạt (Figma "Biển tên" 312,5×52,5).
            var plateSkins = new List<Object>();
            for (int s = 0; s < 4; s++) plateSkins.Add(NamePlate(s).sprite);
            var plates = new List<Object>();
            for (int r = 0; r < 4; r++)
            {
                var pl = Box(p, $"NamePlate_{r + 1}", 0, 0, 312.5f, 52.5f);
                pl.anchorMin = pl.anchorMax = new Vector2(0.5f, 0.5f);
                pl.pivot = new Vector2(0.5f, 0.5f);
                var img = Undo.AddComponent<Image>(pl.gameObject);
                Apply(img, NamePlate(0));
                img.raycastTarget = false;
                FText(pl, "Name", 5, 0, 302.5f, 52.5f, 31.25f, true, Color.white, TextAlignmentOptions.Center, NavyOutline, "");
                plates.Add(pl);
            }

            var hint = Anchored(p, "Hint", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, PanelMargin), new Vector2(500f, 56f));   // đáy ngang đáy bảng góc
            Place(hint, Pill("HintPill56Dark", 56f, "#14203E", 0.72f), "Bg");
            FText(hint, "Text", 0, 0, 500, 56, 30f, false, Color.white, TextAlignmentOptions.Center, NavyOutline, "Bấm để trở về màn hình chính");

            // Chạm bất kỳ đâu: về màn hình chính.
            var tap = Dim(p, "TapAnywhere", new Color(0f, 0f, 0f, 0f));
            var tapBtn = Undo.AddComponent<Button>(tap.gameObject);
            tapBtn.targetGraphic = tap;
            tapBtn.transition = Selectable.Transition.None;

            p.gameObject.SetActive(false);

            var view = Undo.AddComponent<VictoryPodiumView>(canvas.gameObject);
            var so = new SerializedObject(view);
            so.FindProperty("panel").objectReferenceValue = p.gameObject;
            so.FindProperty("podiumImage").objectReferenceValue = podium;
            so.FindProperty("tapAnywhere").objectReferenceValue = tapBtn;
            FillList(so.FindProperty("rankLabels"), ranks);
            FillList(so.FindProperty("namePlates"), plates);
            FillList(so.FindProperty("plateBySeat"), plateSkins);
            so.ApplyModifiedPropertiesWithoutUndo();
            return view;
        }

        private static readonly string[][] PlateGrad =
        {
            new[] { "#F27377", "#E5484D", "#B92C32" },
            new[] { "#6CB0EE", "#3E8EDE", "#2463AE" },
            new[] { "#74D485", "#46B85A", "#2B8A40" },
            new[] { "#FADC6E", "#F2C230", "#C8950E" },
        };

        private static Baked NamePlate(int seat) =>
            Bake($"NamePlate_Seat{seat}", 312.5f, 52.5f, Slice.Horizontal,
                 RR(0, 0, 312.5f, 52.5f, 26.25f, V(PlateGrad[seat][0], 0f, PlateGrad[seat][1], 0.45f, PlateGrad[seat][2], 1f),
                    Solid("#FFD27A"), 3.13f, Align.Inside, Inner("#FFFFFF", 0.3f, 0, 2.5f, 2.5f)));

        // ============================================================
        //  KÉO THẢ TabletopUIManager
        // ============================================================

        private static void WireManagers(RectTransform canvas, List<PlayerSlotUI> slots, RectTransform feed,
                                         List<RectTransform> pills, AuctionRefs a)
        {
            var mgr = canvas.GetComponent<TabletopUIManager>();
            if (mgr == null) mgr = Undo.AddComponent<TabletopUIManager>(canvas.gameObject);

            var so = new SerializedObject(mgr);
            so.FindProperty("announcementRoot").objectReferenceValue = feed;
            FillList(so.FindProperty("announcementPills"), pills.ConvertAll(x => (Object)x));
            so.FindProperty("auctionPanel").objectReferenceValue = a.panel;
            so.FindProperty("bidInfoPill").objectReferenceValue = a.infoPill;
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
            so.FindProperty("bidSliderFill").objectReferenceValue = a.fill;
            // Nhóm Card Center Area PHẢI để trống — thẻ bài do Card3DView lo, kéo vào là đá nhau.
            FillList(so.FindProperty("playerSlots"), slots.ConvertAll(x => (Object)x));
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // ============================================================
        //  XÚC XẮC 3D
        // ============================================================

        /// <summary>Font số 1–6 trên ô khay trống của 4 trạm (Player3DStation tự tạo chữ lúc chạy — user chốt 06/12/2026).</summary>
        private static void WireCellNumbers()
        {
            var font = GameplaySkin.Font;
            var stations = Object.FindObjectsOfType<Player3DStation>(true);
            if (stations.Length == 0) { Debug.LogWarning("[CanvasBuilder] Chưa thấy trạm người chơi (Player3DStation) — chạy \"Coinpybara ▸ Dựng sân đấu\" trước."); return; }
            if (font == null) { Debug.LogError("[CanvasBuilder] Không nạp được font Coinpybara SDF — số trên ô khay sẽ không hiện."); return; }
            foreach (var st in stations)
            {
                var so = new SerializedObject(st);
                so.FindProperty("cellNumberFont").objectReferenceValue = font;
                so.ApplyModifiedProperties();
            }
        }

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
            // Sân khung đá: ném từ độ cao 4 thì xúc xắc ở hai góc gần đâm vào cột đá (bake 1/30 và 0/30 cú).
            // Từ độ cao 6 thì đủ cả 4 góc (thống kê PhysX 04/11/2026); user chọn cách này thay vì dời chỗ đáp.
            // Đồng xu tung vòng lên cao nên vẫn để 4 (GameFxBuilder).
            so.FindProperty("startHeight").floatValue = DiceStartHeight;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private const float DiceStartHeight = 6f;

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
            // Đồng hồ đặt giá 18 s nằm trên GameManager từ khi bỏ AuctionManager (28/11/2026).
            var gm = Object.FindObjectOfType<Coinpybara.Core.GameManager>();
            if (gm != null)
            {
                var so = new SerializedObject(gm);
                so.FindProperty("bidTimeoutSeconds").floatValue = 18f;
                so.FindProperty("drawDelay").floatValue = 0.8f;
                so.FindProperty("revealDelay").floatValue = 2.2f;
                so.FindProperty("botThinkMin").floatValue = 3f;
                so.FindProperty("botThinkMax").floatValue = 5f;
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(gm);
            }
            else Debug.LogWarning("[CanvasBuilder] Không thấy GameManager trong scene — chưa đặt được đồng hồ 18s và thời gian bot suy nghĩ.");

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

        /// <summary>
        /// Font asset stock của TMP (LiberationSans SDF) chỉ nướng sẵn ASCII — mọi dấu tiếng Việt
        /// sẽ ra ô vuông. Chưa có font của dự án thì tạo một font asset chế độ **Dynamic** từ file
        /// .ttf trong Assets/Fonts. Font Baloo 2 thật do Công cụ lẻ ▸ Đặt font chữ lắp vào.
        /// </summary>
        private static void EnsureFont()
        {
            if (AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(UIKit.FontPath) != null) return;

            Font src = null;
            foreach (var guid in AssetDatabase.FindAssets("t:Font", new[] { "Assets/Fonts" }))
            {
                src = AssetDatabase.LoadAssetAtPath<Font>(AssetDatabase.GUIDToAssetPath(guid));
                if (src != null) break;
            }
            if (src == null)
            {
                Debug.LogWarning("[CanvasBuilder] Không tìm thấy file font nào trong Assets/Fonts — dấu tiếng Việt có thể ra ô vuông.");
                return;
            }

            var font = TMP_FontAsset.CreateFontAsset(src);
            font.name = "Coinpybara SDF";
            AssetDatabase.CreateAsset(font, UIKit.FontPath);
            if (font.atlasTextures != null && font.atlasTextures.Length > 0)
            {
                font.atlasTextures[0].name = "Atlas";
                AssetDatabase.AddObjectToAsset(font.atlasTextures[0], font);
            }
            if (font.material != null)
            {
                font.material.name = "Coinpybara SDF Material";
                AssetDatabase.AddObjectToAsset(font.material, font);
            }
            AssetDatabase.SaveAssets();
            Debug.Log($"[CanvasBuilder] Đã tạo font động <b>{UIKit.FontPath}</b> từ <b>{src.name}</b>.");
        }

        // ============================================================
        //  TIỆN ÍCH
        // ============================================================

        internal static void FillList(SerializedProperty list, List<Object> values)
        {
            list.ClearArray();
            list.arraySize = values.Count;
            for (int i = 0; i < values.Count; i++)
                list.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        }

        private static Color Fade(Color c, float a) { c.a = a; return c; }

        /// <summary>RectTransform neo theo anchor/pivot cho trước (bảng góc, dải đáy...).</summary>
        internal static RectTransform Anchored(RectTransform parent, string name, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            var rt = Box(parent, name, 0, 0, size.x, size.y);
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            return rt;
        }

        /// <summary>Kín cha.</summary>
        internal static RectTransform Full(RectTransform parent, string name)
        {
            var rt = Box(parent, name, 0, 0, 0, 0);
            StretchInside(rt, 0f, 0f);
            return rt;
        }

        /// <summary>Khung 1920×1080 giữa màn hình — con đặt thẳng bằng toạ độ frame Figma.</summary>
        private static RectTransform CenterFrame(RectTransform parent)
        {
            var rt = Box(parent, "Frame", 0, 0, W, H);
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            return rt;
        }

        /// <summary>Con kín cha, nới ra (âm) hoặc thụt vào (dương) <paramref name="inset"/> mỗi phía.</summary>
        private static RectTransform Inset(RectTransform parent, string name, float inset)
        {
            var rt = Box(parent, name, 0, 0, 0, 0);
            StretchInside(rt, inset, inset);
            return rt;
        }

        internal static void StretchInside(RectTransform rt, float padX, float padY)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = new Vector2(padX, padY);
            rt.offsetMax = new Vector2(-padX, -padY);
        }

        /// <summary>Neo giữa cha, pivot góc dưới-trái — HoleMask đặt bằng toạ độ.</summary>
        private static void Center(RectTransform rt)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = Vector2.zero;
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = Vector2.zero;
        }

        private static PerimeterBar Bar(RectTransform parent, string name, float radius, float inset, float line, float glow,
                                        Color color, Color glowColor)
        {
            var rt = Inset(parent, name, 0f);
            var b = Undo.AddComponent<PerimeterBar>(rt.gameObject);
            b.Configure(radius, inset, line, glow);
            b.color = color;
            b.GlowColor = glowColor;
            b.raycastTarget = false;
            return b;
        }

        /// <summary>Hàng ngang co theo nội dung (chip xu, nhãn trạng thái): đệm trái/phải, khoảng cách, căn giữa dọc.</summary>
        private static void Row(RectTransform rt, int padLeft, int padRight, float spacing)
        {
            var hl = Undo.AddComponent<HorizontalLayoutGroup>(rt.gameObject);
            hl.padding = new RectOffset(padLeft, padRight, 0, 0);
            hl.spacing = spacing;
            hl.childAlignment = TextAnchor.MiddleLeft;
            hl.childControlWidth = true;
            hl.childControlHeight = false;
            hl.childForceExpandWidth = false;
            hl.childForceExpandHeight = false;
            var fit = Undo.AddComponent<ContentSizeFitter>(rt.gameObject);
            fit.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            fit.verticalFit = ContentSizeFitter.FitMode.Unconstrained;
        }

        internal static void IgnoreLayout(GameObject g) => Undo.AddComponent<LayoutElement>(g).ignoreLayout = true;

        internal static void Fixed(GameObject g, float w, float h)
        {
            var le = Undo.AddComponent<LayoutElement>(g);
            le.minWidth = le.preferredWidth = w;
            le.minHeight = le.preferredHeight = h;
        }
    }
}
