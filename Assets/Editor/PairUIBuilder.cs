using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Coinpybara.UI;
using static Coinpybara.EditorTools.FigmaSkin;
using static Coinpybara.EditorTools.GameplaySkin;

namespace Coinpybara.EditorTools
{
    /// <summary>
    /// Phần giao diện Cặp bảo vật (Xung khắc &amp; Cộng hưởng) + báo vòng mới của Canvas ván, gọi từ CanvasBuilder (menu Dựng Canvas UI):
    /// dải 3 cặp cạnh 4 khung người chơi, bảng chi tiết + số trên khay, bảng công bố đầu ván, bảng kích hoạt, ô "Vòng n", biểu ngữ VÒNG n.
    /// Số đo chép từ Docs/HANDOFF_Coinpybara_XungKhacCongHuong.md mục 3 và các board tĩnh Docs/xung-khac-mockup (khung 2145×965 ≈ 1 đơn vị Canvas).
    /// Màu loại cặp: Cộng hưởng / Xung khắc mất xu / Xung khắc đi tù (chỉ số = PairKind).
    /// </summary>
    internal static class PairUIBuilder
    {
        /// <summary>Lớp phủ tạm (bảng công bố, kích hoạt, chi tiết, biểu ngữ): trên nút cài đặt (600), dưới pop-up Cài đặt trong ván (610).</summary>
        private const int OverlaySort = 605;

        private static readonly string[] MainHex = { "#2E9E57", "#D93A55", "#7B55C9" };
        private static readonly string[] DarkHex = { "#1F7A40", "#A8243C", "#533694" };
        private static readonly string[] LightHex = { "#8BE8AE", "#FF9FB0", "#CDB8FF" };

        // ============================================================
        //  HÌNH
        // ============================================================

        private static Sprite Disc() => Bake("PairDisc", 64, 64, Slice.None, Circle(0, 0, 64, Solid("#FFFFFF"))).sprite;

        /// <summary>Vòng đứt 28 (viền 2): 10 đoạn, nhuộm màu lúc chạy.</summary>
        private static Sprite DashRing()
            => BakePixels("PairDashRing", 112, 112, "dash|v1", (x, y) =>
            {
                const float n = 112f, outer = 56f, inner = 48f;
                float dx = x + 0.5f - n * 0.5f, dy = y + 0.5f - n * 0.5f;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                float a = Mathf.Clamp01(outer - d + 0.5f) * Mathf.Clamp01(d - inner + 0.5f);
                float turn = (Mathf.Atan2(dy, dx) / (2f * Mathf.PI) + 1f) % 1f;
                bool on = (turn * 10f) % 1f < 0.58f;
                return new Color(1f, 1f, 1f, on ? a : 0f);
            }).sprite;

        // Hai ảnh nền chip (chưa đủ / đủ cặp) cùng lề bóng (thêm Drop trong suốt ở ảnh đầu) để đổi sprite lúc chạy không lệch cỡ.
        private static Baked ChipIdle(int k) =>
            Bake($"PairChipIdle_{k}", 112, 38, Slice.None,
                 RR(0, 0, 112, 38, 19, Solid("#FFFFFF", 0.95f), Solid(MainHex[k]), 3, Align.Inside,
                    Drop("#0A142E", 0.35f, 0, 4, 0), Drop(MainHex[k], 0f, 0, 0, 16, 3)));

        private static Baked ChipFull(int k) =>
            Bake($"PairChipFull_{k}", 112, 38, Slice.None,
                 RR(0, 0, 112, 38, 19, V(MainHex[k], DarkHex[k]), Solid("#FFFFFF"), 3, Align.Inside,
                    Drop("#0A142E", 0.35f, 0, 4, 0), Drop(MainHex[k], 0.6f, 0, 0, 16, 3)));

        private static Baked TileEmpty(int k) =>
            Bake($"PairTileEmpty_{k}", 46, 46, Slice.None,
                 RR(0, 0, 46, 46, 12, Solid("#FFFFFF"), Solid(MainHex[k]), 4, Align.Inside, Drop("#0A142E", 0.4f, 0, 4, 0)));

        private static Baked TileHave(int k) =>
            Bake($"PairTileHave_{k}", 46, 46, Slice.None,
                 RR(0, 0, 46, 46, 12, Solid(MainHex[k]), Solid(MainHex[k]), 4, Align.Inside, Drop("#0A142E", 0.4f, 0, 4, 0)));

        private static Baked TileHalo() =>
            Bake("PairTileHalo", 46, 46, Slice.None,
                 RR(0, 0, 46, 46, 12, Solid("#FFD54A"), null, 0, Align.Inside, Drop("#FFD54A", 1f, 0, 0, 0, 5), Drop("#FFD54A", 0.7f, 0, 0, 26, 8)));

        private static Baked TrigBox(int k) =>
            Bake($"PairTrigBox_{k}", 880, 390, Slice.Full,
                 RR(0, 0, 880, 390, 40, V(MainHex[k], DarkHex[k]), Solid("#FFFFFF"), 6, Align.Inside,
                    Drop("#0A142E", 0.45f, 0, 10, 0), Drop(MainHex[k], 0.533f, 0, 0, 80, 20)));

        private static Baked TrigTok(int k) =>
            Bake($"PairTrigTok_{k}", 112, 112, Slice.None,
                 Circle(0, 0, 112, Solid("#FFFFFF"), Solid(DarkHex[k]), 7, Align.Inside, Drop("#0A142E", 0.35f, 0, 6, 0)));

        private static Material OutlineMat(string suffix, string hex)
        {
            var font = GameplaySkin.Font;
            if (font == null || font.material == null) return null;
            string path = Path.ChangeExtension(UIKit.FontPath, null) + $" - {suffix}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(font.material);
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.mainTexture = font.material.mainTexture;
            mat.EnableKeyword("OUTLINE_ON");
            mat.SetFloat(ShaderUtilities.ID_OutlineWidth, 0.22f);   // cùng tỉ lệ với Navy Outline của tiêu đề lớn
            mat.SetColor(ShaderUtilities.ID_OutlineColor, Hex(hex));
            mat.SetFloat(ShaderUtilities.ID_FaceDilate, 0.1f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        // ============================================================
        //  TIỆN ÍCH
        // ============================================================

        private static Image Img(RectTransform parent, string name, float x, float y, float w, float h, Sprite s, Color c)
        {
            var img = IconImage(parent, name, x, y, w, h, s);
            img.color = c;
            img.preserveAspect = false;
            return img;
        }

        /// <summary>Ảnh cắt 9 mảnh (nền ô, viền) kéo giãn theo rect.</summary>
        private static Image Sliced(RectTransform parent, string name, float w, float h, Sprite s, Color c)
        {
            var img = Img(parent, name, 0, 0, w, h, s, c);
            img.type = Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = Scale;
            return img;
        }

        private static void Set(SerializedObject so, string path, Object v) => so.FindProperty(path).objectReferenceValue = v;

        private static void SetArray(SerializedObject so, string path, IList<Object> values)
        {
            var p = so.FindProperty(path);
            p.arraySize = values.Count;
            for (int i = 0; i < values.Count; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        }

        private static RectTransform OverlayRoot(RectTransform canvas, string name, bool raycaster)
        {
            var p = CanvasBuilder.Full(canvas, name);
            var c = Undo.AddComponent<Canvas>(p.gameObject);
            c.overrideSorting = true;
            c.sortingOrder = OverlaySort;
            if (raycaster) Undo.AddComponent<GraphicRaycaster>(p.gameObject);
            return p;
        }

        private static TextMeshProUGUI Txt(RectTransform parent, string name, float x, float y, float w, float h, float size, bool extra,
                                           Color color, TextAlignmentOptions align, Material outline, string text)
        {
            var t = FText(parent, name, x, y, w, h, size, extra, color, align, outline, text);
            t.enableWordWrapping = false;
            return t;
        }

        /// <summary>Hàng ngang căn GIỮA, co theo nội dung (nhãn cột bảng công bố, viên hiệu ứng, ô Vòng n).</summary>
        private static void CenterRow(RectTransform rt, int padX, float spacing, bool fit)
        {
            var hl = Undo.AddComponent<HorizontalLayoutGroup>(rt.gameObject);
            hl.padding = new RectOffset(padX, padX, 0, 0);
            hl.spacing = spacing;
            hl.childAlignment = TextAnchor.MiddleCenter;
            hl.childControlWidth = true;
            hl.childControlHeight = false;
            hl.childForceExpandWidth = false;
            hl.childForceExpandHeight = false;
            if (!fit) return;
            var f = Undo.AddComponent<ContentSizeFitter>(rt.gameObject);
            f.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            f.verticalFit = ContentSizeFitter.FitMode.Unconstrained;
        }

        // ============================================================
        //  Ô SỐ TRÒN + CHIP + DẢI
        // ============================================================

        private static PairToken BuildToken(RectTransform parent, string name, float x, float y, float d, float fontSize)
        {
            var root = Box(parent, name, x, y, d, d);
            var pulse = Img(root, "Pulse", 0, 0, d, d, Disc(), Color.clear);
            pulse.enabled = false;
            var fill = Img(root, "Fill", 0, 0, d, d, Disc(), PairStyle.EmptyFill);
            var dash = Img(root, "Dash", 0, 0, d, d, DashRing(), PairStyle.EmptyDash);
            var num = Txt(root, "Number", 0, 0, d, d, fontSize, true, Color.white, TextAlignmentOptions.Center, null, "0");

            var tok = Undo.AddComponent<PairToken>(root.gameObject);
            var so = new SerializedObject(tok);
            Set(so, "fill", fill);
            Set(so, "dash", dash);
            Set(so, "number", num);
            Set(so, "pulse", pulse);
            so.ApplyModifiedPropertiesWithoutUndo();
            return tok;
        }

        private static PairChip BuildChip(RectTransform parent, int k, float y)
        {
            var chip = Box(parent, $"Chip_{k}", 0, y, 112, 38);
            var bg = Place(chip, ChipIdle(k), "Bg");
            var disc = Img(chip, "Disc", 4, 4, 30, 30, Disc(), Hex(MainHex[k]));
            var symbol = Txt(disc.rectTransform, "Symbol", 0, 0, 30, 30, 16, true, Color.white, TextAlignmentOptions.Center, null, "+3");
            var jail = IconImage(disc.rectTransform, "Jail", 4, 4, 22, 22, Icon("Icon_TuCap.png", 128));
            jail.color = Color.white;
            jail.gameObject.SetActive(k == 2);
            symbol.gameObject.SetActive(k != 2);
            // Hai ô số dồn sát mép phải, cách nhau 3: B kết thúc ở 112 − 3 (viền) − 2 (lề phải) = 107.
            var a = BuildToken(chip, "TokenA", 48, 5, 28, 18);
            var b = BuildToken(chip, "TokenB", 79, 5, 28, 18);

            var comp = Undo.AddComponent<PairChip>(chip.gameObject);
            var so = new SerializedObject(comp);
            so.FindProperty("kind").intValue = k;
            Set(so, "background", bg);
            Set(so, "idleSprite", ChipIdle(k).sprite);
            Set(so, "fullSprite", ChipFull(k).sprite);
            Set(so, "iconDisc", disc);
            Set(so, "symbol", symbol);
            Set(so, "jailIcon", jail);
            Set(so, "tokenA", a);
            Set(so, "tokenB", b);
            so.ApplyModifiedPropertiesWithoutUndo();
            return comp;
        }

        /// <summary>Dải 112×125 sát cạnh phía trong màn hình của khung người chơi, mép trên/dưới trùng khung (HANDOFF 3.2).</summary>
        internal static PairStripView BuildStrip(RectTransform canvas, int seat)
        {
            bool right = PairStyle.IsRight(seat), bottom = PairStyle.IsBottom(seat);
            var corner = new Vector2(right ? 1f : 0f, bottom ? 0f : 1f);
            // Lề 26 + khung 356 + hở 10 = 392 tính từ mép (vùng an toàn); cao trùng khung (lề 26, cao 125).
            var holder = CanvasBuilder.Anchored(canvas, $"PairStrip_{seat}", corner, corner,
                                                new Vector2(right ? -392f : 392f, bottom ? 26f : -26f), new Vector2(112f, 125f));
            var visual = Box(holder, "Visual", 0, 0, 112, 125);
            CanvasBuilder.StretchInside(visual, 0f, 0f);
            var hit = Undo.AddComponent<Image>(visual.gameObject);
            hit.color = new Color(1f, 1f, 1f, 0f);
            var btn = Undo.AddComponent<Button>(visual.gameObject);
            btn.targetGraphic = hit;
            btn.transition = Selectable.Transition.None;

            // 3 chip cao 38 chia đều theo chiều dọc (space-between): hở (125 − 114) / 2 = 5,5.
            var chips = new List<Object>();
            for (int k = 0; k < 3; k++) chips.Add(BuildChip(visual, k, k * 43.5f));
            visual.gameObject.SetActive(false);

            var view = Undo.AddComponent<PairStripView>(holder.gameObject);
            var so = new SerializedObject(view);
            Set(so, "visual", visual.gameObject);
            Set(so, "button", btn);
            SetArray(so, "chips", chips);
            so.ApplyModifiedPropertiesWithoutUndo();
            return view;
        }

        // ============================================================
        //  BẢNG CHI TIẾT + SỐ TRÊN KHAY
        // ============================================================

        private class RowDef
        {
            public Image fill, ring, disc;
            public TextMeshProUGUI symbol, title, status;
            public GameObject jail;
            public PairToken a, b;
            public Button btn;
        }

        /// <summary>Dựng TRƯỚC UIKit.WrapInSafeArea để bám mép vùng an toàn (tránh tai thỏ).</summary>
        internal static PairDetailView BuildDetail(RectTransform canvas)
        {
            var root = OverlayRoot(canvas, "PairDetailPanel", true);

            // Đã bỏ 6 số trên khay 3D (user chốt 06/12/2026).
            // Bảng 580 × 330: viền 4 + lề 16/18; đầu bảng 52, 3 dòng cao 70 cách 8. Vị trí do PairDetailView đặt theo ghế.
            var box = CanvasBuilder.Anchored(root, "Box", Vector2.zero, Vector2.zero, new Vector2(26f, 215f), new Vector2(580f, 330f));
            Place(box, Bake("PairDetailBox", 580, 330, Slice.Full,
                            RR(0, 0, 580, 330, 26, V("#24477A", "#1E3A5F"), Solid("#6EC6FF"), 4, Align.Inside, Drop("#0A142E", 0.4f, 0, 8, 0))), "Bg", raycast: true);

            var avDisc = Img(box, "Avatar", 22, 20, 52, 52, Disc(), Color.white);
            var portrait = Img(avDisc.rectTransform, "Portrait", 3, 3, 46, 46, null, Color.white);
            portrait.preserveAspect = true;
            portrait.enabled = false;
            Img(avDisc.rectTransform, "Ring", 0, 0, 52, 52, Bake("PairAvatarRing52", 52, 52, Slice.None, Circle(0, 0, 52, null, Solid("#FFFFFF"), 3)).sprite, Color.white);
            var title = Txt(box, "Title", 86, 20, 414, 52, 28, true, Color.white, TextAlignmentOptions.MidlineLeft, null, "Cặp của …");

            var closeBg = Img(box, "Close", 512, 23, 46, 46, Disc(), new Color(1f, 1f, 1f, 0.14f));
            closeBg.raycastTarget = true;
            var closeBtn = Undo.AddComponent<Button>(closeBg.gameObject);
            closeBtn.targetGraphic = closeBg;
            closeBtn.transition = Selectable.Transition.None;
            Img(closeBg.rectTransform, "X", 12, 12, 22, 22,
                Bake("PairClose22", 22, 22, Slice.None,
                     Lines(2.75f, Solid("#FFFFFF"),
                           new[] { new Vector2(5.5f, 5.5f), new Vector2(16.5f, 16.5f) },
                           new[] { new Vector2(16.5f, 5.5f), new Vector2(5.5f, 16.5f) })).sprite, Color.white);

            var rowFill = Bake("PairRowFill", 536, 70, Slice.Full, RR(0, 0, 536, 70, 18, Solid("#FFFFFF"))).sprite;
            var rowRing = Bake("PairRowRing", 536, 70, Slice.Full, RR(0, 0, 536, 70, 18, null, Solid("#FFFFFF"), 3)).sprite;
            var defs = new List<RowDef>();
            for (int i = 0; i < 3; i++)
            {
                var d = new RowDef();
                var row = Box(box, $"Row_{i}", 22, 84 + i * 78, 536, 70);
                d.fill = Sliced(row, "Fill", 536, 70, rowFill, new Color(1f, 1f, 1f, 0.07f));
                d.fill.raycastTarget = true;
                d.ring = Sliced(row, "Ring", 536, 70, rowRing, Hex(MainHex[i]));
                d.ring.enabled = false;
                d.disc = Img(row, "Disc", 15, 13, 44, 44, Disc(), Hex(MainHex[i]));
                d.symbol = Txt(d.disc.rectTransform, "Symbol", 0, 0, 44, 44, 21, true, Color.white, TextAlignmentOptions.Center, null, "+3");
                var jail = IconImage(d.disc.rectTransform, "Jail", 7, 7, 30, 30, Icon("Icon_TuCap.png", 128));
                jail.color = Color.white;
                jail.gameObject.SetActive(i == 2);
                d.jail = jail.gameObject;
                d.symbol.gameObject.SetActive(i != 2);
                d.title = Txt(row, "Title", 69, 10, 376, 26, 22, true, Hex(LightHex[i]), TextAlignmentOptions.MidlineLeft, null, "");
                d.status = Txt(row, "Status", 69, 36, 376, 24, 20, false, Hex("#DCE6F2"), TextAlignmentOptions.MidlineLeft, null, "");
                d.a = BuildToken(row, "TokenA", 455, 21, 28, 18);
                d.b = BuildToken(row, "TokenB", 493, 21, 28, 18);
                d.btn = Undo.AddComponent<Button>(row.gameObject);
                d.btn.targetGraphic = d.fill;
                d.btn.transition = Selectable.Transition.None;
                defs.Add(d);
            }

            root.gameObject.SetActive(false);

            var view = Undo.AddComponent<PairDetailView>(canvas.gameObject);
            var so = new SerializedObject(view);
            Set(so, "panel", root.gameObject);
            Set(so, "box", box);
            Set(so, "avatarBg", avDisc);
            Set(so, "avatarPortrait", portrait);
            Set(so, "titleText", title);
            Set(so, "closeButton", closeBtn);
            so.FindProperty("rows").arraySize = 3;
            for (int i = 0; i < 3; i++)
            {
                var d = defs[i];
                string p = $"rows.Array.data[{i}].";
                Set(so, p + "button", d.btn);
                Set(so, p + "fill", d.fill);
                Set(so, p + "ring", d.ring);
                Set(so, p + "disc", d.disc);
                Set(so, p + "symbol", d.symbol);
                Set(so, p + "jailIcon", d.jail);
                Set(so, p + "title", d.title);
                Set(so, p + "status", d.status);
                Set(so, p + "tokenA", d.a);
                Set(so, p + "tokenB", d.b);
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            return view;
        }

        // ============================================================
        //  BẢNG CÔNG BỐ CẶP ĐẦU VÁN
        // ============================================================

        private class CellDef
        {
            public Image fill, ring;
            public RectTransform a, plus, b;
            public TextMeshProUGUI na, nb;
        }

        private class IntroRowDef
        {
            public RectTransform row, badge;
            public Image nameFill, nameRing, avatar, portrait;
            public TextMeshProUGUI nameText, youText;
            public CellDef[] cells = new CellDef[3];
        }

        internal static PairIntroView BuildIntro(RectTransform canvas)
        {
            var p = OverlayRoot(canvas, "PairIntroPanel", true);
            // rgba(10,20,46,0,74): Dim tự bù không gian màu Linear. Chạm bất kỳ đâu là đóng.
            var dim = Dim(p, "Dim", Hex("#0A142E", 0.74f));
            var tap = Undo.AddComponent<Button>(dim.gameObject);
            tap.targetGraphic = dim;
            tap.transition = Selectable.Transition.None;

            // Cột 1442 = 380 + 3 × 340 + 3 × 14; con đặt theo toạ độ từ đỉnh cột, PairIntroView dời cột cho căn giữa theo số hàng.
            var column = CanvasBuilder.Anchored(p, "Column", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(1442f, 600f));
            Txt(column, "Title", 0, 0, 1442, 76, 70, true, Color.white, TextAlignmentOptions.Center, NavyOutline, "CẶP BẢO VẬT");
            Txt(column, "Sub", 0, 80, 1442, 44, 28, false, new Color(1f, 1f, 1f, 0.92f), TextAlignmentOptions.Center, null, "Gom đủ cặp để kích hoạt");

            var cellFill = Bake("PairIntroCell", 340, 88, Slice.Full, RR(0, 0, 340, 88, 22, Solid("#FFFFFF"))).sprite;
            var cellRing = Bake("PairIntroCellRing", 340, 88, Slice.Full, RR(0, 0, 340, 88, 22, null, Solid("#FFFFFF"), 3)).sprite;

            // Hàng nhãn cao 58, chữ 24, viền trắng 3 (viền tính trong 340); nhãn đi tù có icon cửa ngục 30 trước chữ, không xuống dòng.
            var labels = new List<Object>();
            for (int k = 0; k < 3; k++)
            {
                var head = Box(column, $"Head_{k}", 394 + k * 354, 146, 340, 58);
                var headBg = Place(head, Bake($"PairIntroHead_{k}", 340, 58, Slice.Horizontal, RR(0, 0, 340, 58, 29, V(MainHex[k], DarkHex[k]), Solid("#FFFFFF"), 3)), "Bg");
                // Nền đứng ngoài hàng xếp, nếu không HorizontalLayoutGroup ép nó thành vạch cao 0 bên trái chữ.
                CanvasBuilder.IgnoreLayout(headBg.gameObject);
                CenterRow(head, 0, k == 2 ? 8f : 10f, false);
                if (k == 2)
                {
                    var ic = IconImage(head, "Jail", 0, 0, 30, 30, Icon("Icon_TuCap.png", 128));
                    ic.color = Color.white;
                    CanvasBuilder.Fixed(ic.gameObject, 30f, 30f);
                }
                labels.Add(Txt(head, "Label", 0, 0, 300, 52, 24, true, Color.white, TextAlignmentOptions.Center, null, ""));
            }

            var youBadgeSprite = Bake("PairYouBadge", 60, 32, Slice.Horizontal, RR(0, 0, 60, 32, 14, Solid("#FF9F2E"))).sprite;
            var avatarRing = Bake("PairAvatarRing64", 64, 64, Slice.None, Circle(0, 0, 64, null, Solid("#FFFFFF"), 3)).sprite;
            var defs = new List<IntroRowDef>();
            for (int i = 0; i < 4; i++)
            {
                var d = new IntroRowDef();
                d.row = Box(column, $"Row_{i}", 0, 146 + 58 + 10 + i * 98, 1442, 88);

                var name = Box(d.row, "Name", 0, 0, 380, 88);
                d.nameFill = Sliced(name, "Fill", 380, 88, cellFill, new Color(1f, 1f, 1f, 0.1f));
                d.nameRing = Sliced(name, "Ring", 380, 88, cellRing, Color.white);
                d.nameRing.enabled = false;
                d.avatar = Img(name, "Avatar", 19, 12, 64, 64, Disc(), Color.gray);
                d.portrait = Img(d.avatar.rectTransform, "Portrait", 4, 4, 56, 56, null, Color.white);
                d.portrait.preserveAspect = true;
                d.portrait.enabled = false;
                Img(d.avatar.rectTransform, "Ring", 0, 0, 64, 64, avatarRing, Color.white);
                d.nameText = Txt(name, "NameText", 97, 0, 264, 88, 32, true, Color.white, TextAlignmentOptions.MidlineLeft, null, "");
                d.badge = Box(name, "You", 200, 28, 66, 32);
                Sliced(d.badge, "Bg", 66, 32, youBadgeSprite, Color.white);
                d.youText = Txt(d.badge, "Text", 0, 0, 66, 32, 20, true, PairStyle.Navy, TextAlignmentOptions.Center, null, "BẠN");

                for (int k = 0; k < 3; k++)
                {
                    var c = new CellDef();
                    var cell = Box(d.row, $"Cell_{k}", 394 + k * 354, 0, 340, 88);
                    c.fill = Sliced(cell, "Fill", 340, 88, cellFill, new Color(1f, 1f, 1f, 0.1f));
                    c.ring = Sliced(cell, "Ring", 340, 88, cellRing, Color.white);
                    c.ring.enabled = false;
                    var tokSprite = Bake($"PairIntroTok_{k}", 60, 60, Slice.None, Circle(0, 0, 60, Solid("#FFFFFF"), Solid(MainHex[k]), 5)).sprite;
                    c.a = Box(cell, "A", 84, 14, 60, 60);
                    Img(c.a, "Bg", 0, 0, 60, 60, tokSprite, Color.white);
                    c.na = Txt(c.a, "Number", 0, 0, 60, 60, 36, true, PairStyle.Navy, TextAlignmentOptions.Center, null, "0");
                    c.plus = Txt(cell, "Plus", 160, 14, 19, 60, 34, true, Color.white, TextAlignmentOptions.Center, null, "+").rectTransform;
                    c.b = Box(cell, "B", 195, 14, 60, 60);
                    Img(c.b, "Bg", 0, 0, 60, 60, tokSprite, Color.white);
                    c.nb = Txt(c.b, "Number", 0, 0, 60, 60, 36, true, PairStyle.Navy, TextAlignmentOptions.Center, null, "0");
                    d.cells[k] = c;
                }
                d.row.gameObject.SetActive(false);
                defs.Add(d);
            }

            var hint = Txt(column, "Hint", 0, 0, 1442, 44, 28, false, Color.white, TextAlignmentOptions.Center, null, "Chạm để đóng");

            p.gameObject.SetActive(false);

            var view = Undo.AddComponent<PairIntroView>(canvas.gameObject);
            var so = new SerializedObject(view);
            Set(so, "panel", p.gameObject);
            Set(so, "tapButton", tap);
            Set(so, "column", column);
            Set(so, "hint", hint.rectTransform);
            SetArray(so, "headerLabels", labels);
            so.FindProperty("rows").arraySize = 4;
            for (int i = 0; i < 4; i++)
            {
                var d = defs[i];
                string b = $"rows.Array.data[{i}].";
                Set(so, b + "root", d.row.gameObject);
                Set(so, b + "nameFill", d.nameFill);
                Set(so, b + "nameRing", d.nameRing);
                Set(so, b + "avatarBg", d.avatar);
                Set(so, b + "portrait", d.portrait);
                Set(so, b + "nameText", d.nameText);
                Set(so, b + "youBadge", d.badge);
                Set(so, b + "youText", d.youText);
                so.FindProperty(b + "cells").arraySize = 3;
                for (int k = 0; k < 3; k++)
                {
                    string c = b + $"cells.Array.data[{k}].";
                    var cd = d.cells[k];
                    Set(so, c + "fill", cd.fill);
                    Set(so, c + "ring", cd.ring);
                    Set(so, c + "tokenA", cd.a);
                    Set(so, c + "plus", cd.plus);
                    Set(so, c + "tokenB", cd.b);
                    Set(so, c + "numberA", cd.na);
                    Set(so, c + "numberB", cd.nb);
                }
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            return view;
        }

        // ============================================================
        //  BẢNG KÍCH HOẠT (chỉ khi chính mình kích hoạt)
        // ============================================================

        internal static PairTriggerView BuildTrigger(RectTransform canvas)
        {
            var p = OverlayRoot(canvas, "PairTriggerPanel", true);
            var dim = Dim(p, "Dim", Hex("#0A142E", 0.42f));
            var tap = Undo.AddComponent<Button>(dim.gameObject);
            tap.targetGraphic = dim;
            tap.transition = Selectable.Transition.None;

            // Bảng 880 × 390 (viền 6, lề 30/40/30, bo 40). Tâm nằm trên tâm màn hình 60 (mockup: đỉnh y 228 trên khung 965).
            var box = CanvasBuilder.Anchored(p, "Box", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 60f), new Vector2(880f, 390f));
            var group = Undo.AddComponent<CanvasGroup>(box.gameObject);
            var boxSprites = new List<Object>();
            var tokSprites = new List<Object>();
            var mats = new List<Object>();
            string[] matNames = { "Pair Outline Green", "Pair Outline Red", "Pair Outline Purple" };
            for (int k = 0; k < 3; k++)
            {
                boxSprites.Add(TrigBox(k).sprite);
                tokSprites.Add(TrigTok(k).sprite);
                mats.Add(OutlineMat(matNames[k], DarkHex[k]));
            }
            var boxImg = Place(box, TrigBox(0), "Bg", raycast: true);

            // Tiêu đề 80 (line-height 1.3 → ô cao 104), cách chữ 2, viền chữ màu đậm; ô nằm trọn trong lề nên dấu Ắ Ộ Ở không chạm mép khung.
            var title = Txt(box, "Title", 46, 36, 788, 104, 80, true, Color.white, TextAlignmentOptions.Center, (Material)mats[0], "XUNG KHẮC!");
            title.characterSpacing = 2f / 80f * 100f;

            // Hai số tròn 112 (chữ 66) + biểu tượng 70 ở giữa, hở 26: 112 + 26 + 70 + 26 + 112 = 346 → bắt đầu x = (880 − 346) / 2.
            var ta = Box(box, "TokenA", 267, 150, 112, 112);
            var tokenA = Place(ta, TrigTok(0), "Bg");
            var numA = Txt(ta, "Number", 0, 0, 112, 112, 66, true, PairStyle.Navy, TextAlignmentOptions.Center, null, "0");
            var center = IconImage(box, "Icon", 405, 171, 70, 70, Icon("Icon_TiaSet.png", 128));
            center.color = Color.white;
            var tb = Box(box, "TokenB", 501, 150, 112, 112);
            var tokenB = Place(tb, TrigTok(0), "Bg");
            var numB = Txt(tb, "Number", 0, 0, 112, 112, 66, true, PairStyle.Navy, TextAlignmentOptions.Center, null, "0");

            // Viên hiệu ứng nền trắng cao 76, lề 34, chữ 46 màu đậm; co theo nội dung, canh giữa ngang.
            var pill = CanvasBuilder.Anchored(box, "Pill", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -278f), new Vector2(300f, 76f));
            var pillBg = Place(pill, Bake("PairTrigPill", 120, 76, Slice.Horizontal, RR(0, 0, 120, 76, 38, Solid("#FFFFFF"))), "Bg");
            CanvasBuilder.IgnoreLayout(pillBg.gameObject);
            CenterRow(pill, 34, 14, true);
            var pillIcon = IconImage(pill, "Icon", 0, 0, 40, 40, Icon("Icon_Xu.png", 128));
            CanvasBuilder.Fixed(pillIcon.gameObject, 40f, 40f);
            var pillText = Txt(pill, "Text", 0, 0, 200, 76, 46, true, Hex(DarkHex[1]), TextAlignmentOptions.Center, null, "−3 XU");

            p.gameObject.SetActive(false);

            var view = Undo.AddComponent<PairTriggerView>(canvas.gameObject);
            var so = new SerializedObject(view);
            Set(so, "panel", p.gameObject);
            Set(so, "tapButton", tap);
            Set(so, "box", box);
            Set(so, "boxGroup", group);
            Set(so, "boxImage", boxImg);
            SetArray(so, "boxSprites", boxSprites);
            Set(so, "title", title);
            SetArray(so, "titleMaterials", mats);
            Set(so, "tokenA", tokenA);
            Set(so, "tokenB", tokenB);
            SetArray(so, "tokenSprites", tokSprites);
            Set(so, "numberA", numA);
            Set(so, "numberB", numB);
            Set(so, "centerIcon", center);
            Set(so, "conflictIcon", Icon("Icon_TiaSet.png", 128));
            Set(so, "resonanceIcon", Icon("Icon_HaiVong.png", 128));
            Set(so, "pill", pill);
            Set(so, "pillIcon", pillIcon);
            Set(so, "coinSprite", Icon("Icon_Xu.png", 128));
            Set(so, "jailSprite", Icon("Icon_TuCap.png", 128));
            Set(so, "pillText", pillText);
            so.ApplyModifiedPropertiesWithoutUndo();
            return view;
        }

        // ============================================================
        //  BÁO VÒNG MỚI: Ô "Vòng n" + BIỂU NGỮ
        // ============================================================

        /// <summary>
        /// Ô "Vòng n" cố định: cột điều khiển bên phải, ngay trên nút cài đặt (đỉnh bánh răng ở tâm + 174, hở 12, pill cao 44 → tâm + 208).
        /// Dựng TRƯỚC UIKit.WrapInSafeArea để cùng vùng an toàn với bánh răng.
        /// </summary>
        internal static RoundBadgeView BuildRoundBadge(RectTransform canvas)
        {
            var pill = CanvasBuilder.Anchored(canvas, "RoundBadge", new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-394f, 208f), new Vector2(100f, 44f));
            var bg = Place(pill, Pill("InfoPill", 44f, "#14203E", 0.9f, "#8FD3FF", 1f, 2f), "Bg");
            CanvasBuilder.IgnoreLayout(bg.gameObject);
            CenterRow(pill, 16, 0, true);
            var text = Txt(pill, "Text", 0, 0, 76, 44, 22, true, Color.white, TextAlignmentOptions.Center, null, "Vòng 1");
            pill.gameObject.SetActive(false);

            var view = Undo.AddComponent<RoundBadgeView>(canvas.gameObject);
            var so = new SerializedObject(view);
            Set(so, "pill", pill);
            Set(so, "text", text);
            so.ApplyModifiedPropertiesWithoutUndo();
            return view;
        }

        /// <summary>Biểu ngữ "VÒNG n": dải nền mờ ngang màn cao 200 + chữ 120 trượt qua giữa sân. Không bắt chạm (không GraphicRaycaster).</summary>
        internal static RoundBannerView BuildRoundBanner(RectTransform canvas)
        {
            var p = OverlayRoot(canvas, "RoundBannerPanel", false);
            var band = CanvasBuilder.Anchored(p, "Band", new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(0f, 200f));
            band.anchorMax = new Vector2(1f, 0.5f);
            band.sizeDelta = new Vector2(0f, 200f);
            var bandImg = Undo.AddComponent<Image>(band.gameObject);
            bandImg.color = UIKit.DarkOverlay(Hex("#0A142E", 0.55f));
            bandImg.raycastTarget = false;
            var group = Undo.AddComponent<CanvasGroup>(band.gameObject);

            var slide = CanvasBuilder.Anchored(p, "Slide", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(900f, 200f));
            var text = Txt(slide, "Text", 0, 0, 900, 200, 120, true, Color.white, TextAlignmentOptions.Center, NavyOutline, "VÒNG 1");
            p.gameObject.SetActive(false);

            var view = Undo.AddComponent<RoundBannerView>(canvas.gameObject);
            var so = new SerializedObject(view);
            Set(so, "panel", p.gameObject);
            Set(so, "bandGroup", group);
            Set(so, "slide", slide);
            Set(so, "text", text);
            so.ApplyModifiedPropertiesWithoutUndo();
            return view;
        }
    }
}
