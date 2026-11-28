using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using static Coinpybara.EditorTools.FigmaSkin;

namespace Coinpybara.EditorTools
{
    /// <summary>
    /// Bộ hình của giao diện ván đấu theo Figma "Coinpybara Gameplay UI" (gói bàn giao 04/11/2026), dùng chung
    /// cho CanvasBuilder, nút cài đặt (MainMenuBuilder), lớp phủ Hướng dẫn (TutorialBuilder), màn thắng.
    /// Mọi số (màu, bán kính, viền, bóng) chép từ figma/spec — tên layer Figma ghi trong chú thích.
    /// Kèm vài hàm đặt UI theo toạ độ Figma: (x, y) là góc trên-trái tính theo cha, y hướng xuống.
    /// </summary>
    internal static class GameplaySkin
    {
        internal const string IconDir = "Assets/Sprites/UI/Gameplay/";

        // ---------- Màu chung (HANDOFF mục 3) ----------
        internal static readonly Color Navy     = Hex("#1E3A5F");
        internal static readonly Color Gold     = Hex("#FFD45E");   // tiêu đề, giá tiền
        internal static readonly Color Pale     = Hex("#BFE6FF");
        internal static readonly Color DimColor = Hex("#0A1430", 0.72f);

        // ---------- 4 ghế: tên, gradient nền bảng, viền sáng (PlayerPanel / Nền) ----------
        internal static readonly string[] SeatName = { "Capy Cam", "Capy Xù", "Capy Quý Phái", "Capy Đại Gia" };
        private static readonly string[][] SeatGrad =
        {
            new[] { "#F27377", "#E5484D", "#B92C32" },
            new[] { "#6CB0EE", "#3E8EDE", "#2463AE" },
            new[] { "#74D485", "#46B85A", "#2B8A40" },
            new[] { "#FADC6E", "#F2C230", "#C8950E" },
        };
        private static readonly string[] SeatLight = { "#FFD0D1", "#D2E8FF", "#D7F6DC", "#FFF3C4" };
        internal static Color SeatLightColor(int seat) => Hex(SeatLight[seat]);
        private static Grad SeatFill(int seat) => V(SeatGrad[seat][0], 0f, SeatGrad[seat][1], 0.45f, SeatGrad[seat][2], 1f);

        private static readonly Fx PanelDrop = Drop("#0A142E", 0.30f, 0, 4, 10);

        /// <summary>Bảng người chơi 356×125, nền theo màu ghế (Normal).</summary>
        internal static Baked Panel(int seat) =>
            Bake($"Panel_Seat{seat}", 356, 125, Slice.Horizontal,
                 RR(0, 0, 356, 125, 26, SeatFill(seat), Solid(SeatLight[seat]), 3, Align.Inside,
                    Inner("#FFFFFF", 0.28f, 0, 3, 3), PanelDrop));

        /// <summary>Bảng người chơi khi ở tù: xám, viền màu ghế mờ (State=Jail).</summary>
        internal static Baked PanelJail(int seat) =>
            Bake($"PanelJail_Seat{seat}", 356, 125, Slice.Horizontal,
                 RR(0, 0, 356, 125, 26, V("#5A616C", "#30343B"), Solid(SeatGrad[seat][1], 0.75f), 4, Align.Inside, PanelDrop));

        /// <summary>Nền avatar 78×78: phần tô trắng (nhuộm màu ghế lúc chơi) và vòng viền trắng 3px tách riêng.</summary>
        internal static Baked AvatarFill() =>
            Bake("AvatarFill", 78, 78, Slice.None, RR(0, 0, 78, 78, 20, Solid("#FFFFFF"), null, 0, Align.Inside, Drop("#0A142E", 0.3f, 0, 2, 5)));
        internal static Baked AvatarRing() =>
            Bake("AvatarRing", 78, 78, Slice.None, RR(0, 0, 78, 78, 20, null, Solid("#FFFFFF"), 3));

        /// <summary>Viên thuốc chữ nhật bo tròn hẳn, một màu (Chip xu, dòng bảng tin, gợi ý).</summary>
        internal static Baked Pill(string name, float h, string hex, float a, string strokeHex = null, float strokeA = 1f, float strokeW = 0f) =>
            Bake(name, h * 2f + 8f, h, Slice.Horizontal,
                 RR(0, 0, h * 2f + 8f, h, h * 0.5f, Solid(hex, a), strokeHex != null ? Solid(strokeHex, strokeA) : null, strokeW));

        /// <summary>Nhãn trạng thái dưới/trên bảng góc (component Nhãn trạng thái), cao 42.</summary>
        internal enum StatusKind { Jail, Warning, Freeze, Bonus }
        internal static Baked StatusPill(StatusKind k)
        {
            string a, b, s;
            switch (k)
            {
                case StatusKind.Jail:    a = "#6A7382"; b = "#3A414E"; s = "#C2CAD6"; break;
                case StatusKind.Warning: a = "#FFB13B"; b = "#DD5F14"; s = "#FFE8BE"; break;
                case StatusKind.Freeze:  a = "#3FA9F5"; b = "#1565C0"; s = "#DDF6FF"; break;
                default:                 a = "#7EDB7E"; b = "#279F57"; s = "#DCFCD6"; break;
            }
            return Bake($"Status_{k}", 92, 42, Slice.Horizontal,
                        RR(0, 0, 92, 42, 21, V(a, b), Solid(s), 3, Align.Inside, Drop("#0A142E", 0.35f, 0, 3, 8)));
        }

        /// <summary>Panel xanh navy (Nhật ký, Thanh đấu giá, Bảng mời tung): nền #2A4E7F→#1E3A5F, viền #8FD3FF.</summary>
        internal static Baked NavyPanel(string name, float h, float radius, float fillAlpha = 1f, Slice slice = Slice.Horizontal) =>
            Bake(name, radius * 2f + 12f, h, slice,
                 RR(0, 0, radius * 2f + 12f, h, radius, Alpha(V("#2A4E7F", "#1E3A5F"), fillAlpha), Solid("#8FD3FF"), 3, Align.Inside, PanelDrop));

        /// <summary>Popup lớn (Cài đặt, Hỏi thoát, Popup Hướng dẫn, Kết quả màn): viền xanh nhạt 7px + ruột navy.</summary>
        internal static Baked PopupBox(string name, float h) =>
            Bake(name, 120, h, Slice.Horizontal,
                 RR(0, 0, 120, h, 44, V("#B4E2FB", "#8BCBF1"), null, 0, Align.Inside, Drop("#0A142E", 0.55f, 0, 14, 40)),
                 RR(7, 7, 106, h - 14, 37, V("#2F5B8E", 0f, "#1E3F70", 0.5f, "#14203E", 1f), null, 0, Align.Inside,
                    Inner("#FFFFFF", 0.30f, 0, 4, 4)));

        /// <summary>Ô chữ nhật một màu có viền (ô nội dung, ô thưởng).</summary>
        internal static Baked FlatBox(string name, float radius, string hex, float a, string strokeHex, float strokeA, float strokeW) =>
            Bake(name, radius * 2f + 12f, radius * 2f + 12f, Slice.Full,
                 RR(0, 0, radius * 2f + 12f, radius * 2f + 12f, radius, Solid(hex, a), Solid(strokeHex, strokeA), strokeW));

        /// <summary>
        /// Ô điều khiển cạnh nhật ký (HANDOFF_Coinpybara_NhatKyThuGon mục 3.2): kiểu NavyPanel — gradient dọc
        /// #2A4E7F → #1E3A5F alpha 0,92, viền trong 3px #8FD3FF, bóng đặc 0 shadowY 0 #0A142E 28%. Ảnh đúng cỡ, không 9-slice.
        /// Nút cài đặt 72×72 bo 22 bóng 6; dải NHẬT KÝ 72×264 bo 26 bóng 8.
        /// </summary>
        internal static Baked DrawerTile(string name, float w, float h, float r, float shadowY)
            => Bake(name, w, h, Slice.None,
                    RR(0, 0, w, h, r, Alpha(V("#2A4E7F", "#1E3A5F"), 0.92f), Solid("#8FD3FF"), 3, Align.Inside,
                       Drop("#0A142E", 0.28f, 0, shadowY, 0)));

        // ---------- Nút (component Button: Base tối + Face cao hơn 7px, chữ giữa Face) ----------
        internal enum Kind { Orange, Gray, Blue, Red }

        internal static Baked ButtonSkin(Kind k, float h, float radius = -1f)
        {
            string b0, b1, f0, f1, f2, s0, s1;
            switch (k)
            {
                case Kind.Orange: b0 = "#FCEA21"; b1 = "#BE4100"; f0 = "#FCEA21"; f1 = "#F79902"; f2 = "#FE9E00"; s0 = "#FEC703"; s1 = "#FA9202"; break;
                case Kind.Gray:   b0 = "#E3EBF5"; b1 = "#56657F"; f0 = "#E3EBF5"; f1 = "#9FB0C8"; f2 = "#A6B6CD"; s0 = "#C6D3E4"; s1 = "#93A4BF"; break;
                case Kind.Blue:   b0 = "#7EE5FE"; b1 = "#0A47B0"; f0 = "#7EE5FE"; f1 = "#2A93FE"; f2 = "#319BFF"; s0 = "#5EC4FE"; s1 = "#2B8CFE"; break;
                default:          b0 = "#FFA99C"; b1 = "#8E1320"; f0 = "#FFA99C"; f1 = "#E5393F"; f2 = "#EA4449"; s0 = "#FF8E80"; s1 = "#D92F36"; break;
            }
            float r = radius > 0f ? radius : h * 0.33f;   // Figma: 72 → 23,76; 78 → 25,74; 80 → 26,4
            float w = r * 2f + 12f;
            return Bake($"Btn_{k}_{h}" + (radius > 0f ? $"_r{radius}" : ""), w, h, Slice.Horizontal,
                        RR(0, 0, w, h, r, V(b0, b1)),
                        RR(0, 0, w, h - 7f, r, V(f0, 0f, f1, 0.57f, f2, 1f), V(s0, s1), 1, Align.Inside,
                           Inner("#FFFFFF", 0.25f, 0, 2, 2), Inner("#FFFFFF", 0.25f, 0, -2, 2)));
        }

        // ---------- Chữ ----------
        private static TMP_FontAsset _font;
        private static Material _navy, _gray, _brown;

        internal static TMP_FontAsset Font => _font != null ? _font : (_font = UIKit.LoadFont("GameplaySkin"));

        /// <summary>Viền navy dùng chung với màn hình chính (Figma: chữ trắng, viền ngoài #1E3A5F).</summary>
        internal static Material NavyOutline => _navy != null ? _navy : (_navy = MainMenuBuilder.GetOrCreateOutlineMaterial(Font));

        /// <summary>Viền xám than cho chữ trên bảng đang ở tù (Figma State=Jail: viền #23262B).</summary>
        internal static Material GrayOutline => _gray != null ? _gray : (_gray = OutlineVariant("Gray Outline", Hex("#23262B"), 0.22f, 0.1f));

        /// <summary>Viền nâu đậm cho số hạng trên bục (Figma: Hạng, viền #3A2110).</summary>
        internal static Material BrownOutline => _brown != null ? _brown : (_brown = OutlineVariant("Brown Outline", Hex("#3A2110"), 0.3f, 0.15f));

        /// <summary>Viền cam đậm cho chữ trên tab đang chọn của màn Nhân vật (mockup: chữ trắng, viền #A34E00).</summary>
        internal static Material OrangeOutline => _orange != null ? _orange : (_orange = OutlineVariant("Orange Outline", Hex("#A34E00"), 0.25f, 0.1f));
        private static Material _orange;

        /// <summary>Viền trắng cho chữ "+N" tím khi nhận Ngọc (pop-up Nhiệm vụ).</summary>
        internal static Material WhiteOutline => _white != null ? _white : (_white = OutlineVariant("White Outline", Color.white, 0.25f, 0.1f));
        private static Material _white;

        /// <summary>Viền tím đậm cho tên người chơi trên thẻ hồ sơ pop-up Cài đặt (mockup: viền #3A1F7A).</summary>
        internal static Material PurpleOutline => _purple != null ? _purple : (_purple = OutlineVariant("Purple Outline", Hex("#3A1F7A"), 0.25f, 0.1f));
        private static Material _purple;

        /// <summary>Viền navy mảnh hơn cho chữ rất to (số giữa thẻ Bốc thẻ: 220px, viền 12 — mockup).</summary>
        internal static Material NavyOutlineThin => _navyThin != null ? _navyThin : (_navyThin = OutlineVariant("Navy Outline Thin", Hex("#1E3A5F"), 0.13f, 0.06f));
        private static Material _navyThin;

        private static Material OutlineVariant(string suffix, Color color, float width, float dilate)
        {
            var font = Font;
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
            mat.SetFloat(ShaderUtilities.ID_OutlineWidth, width);
            mat.SetColor(ShaderUtilities.ID_OutlineColor, color);
            mat.SetFloat(ShaderUtilities.ID_FaceDilate, dilate);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        /// <summary>
        /// Ô chữ theo toạ độ Figma. extraBold = "Baloo 2 ExtraBold" (FontStyles.Bold, xem FontBuilder),
        /// ngược lại là "Baloo 2 Bold". outline null = không viền.
        /// </summary>
        internal static TextMeshProUGUI FText(RectTransform parent, string name, float x, float y, float w, float h,
                                            float size, bool extraBold, Color color, TextAlignmentOptions align,
                                            Material outline, string text = "")
        {
            var rt = Box(parent, name, x, y, w, h);
            var t = Undo.AddComponent<TextMeshProUGUI>(rt.gameObject);
            if (Font != null) t.font = Font;
            if (outline != null) t.fontSharedMaterial = outline;
            t.fontSize = size;
            t.fontStyle = extraBold ? FontStyles.Bold : FontStyles.Normal;
            t.color = color;
            t.alignment = align;
            t.enableWordWrapping = true;
            t.raycastTarget = false;
            t.text = text;
            return t;
        }

        /// <summary>RectTransform theo toạ độ Figma trong cha: neo + pivot góc trên-trái.</summary>
        internal static RectTransform Box(RectTransform parent, string name, float x, float y, float w, float h)
        {
            var g = new GameObject(name, typeof(RectTransform));
            Undo.RegisterCreatedObjectUndo(g, "Tạo " + name);
            var rt = (RectTransform)g.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(x, -y);
            rt.sizeDelta = new Vector2(w, h);
            rt.localScale = Vector3.one;
            return rt;
        }

        /// <summary>Khung có ảnh nền (đã nới lề bóng) theo toạ độ Figma.</summary>
        internal static RectTransform Framed(RectTransform parent, string name, float x, float y, float w, float h, Baked skin)
        {
            var rt = Box(parent, name, x, y, w, h);
            if (skin != null) Place(rt, skin);
            return rt;
        }

        /// <summary>Nút Figma: khung + nền nút + chữ giữa phần Face (cao h−7). Trả về Button, chữ qua out.</summary>
        internal static UnityEngine.UI.Button MakeButton(RectTransform parent, string name, float x, float y, float w, float h, Kind kind,
                                          string label, float fontSize, out TextMeshProUGUI labelText, float radius = -1f)
        {
            var rt = Box(parent, name, x, y, w, h);
            var bg = Place(rt, ButtonSkin(kind, h, radius), "Bg", raycast: true);
            var btn = Undo.AddComponent<UnityEngine.UI.Button>(rt.gameObject);
            btn.targetGraphic = bg;
            labelText = FText(rt, name + "Text", 0, 0, w, h - 7f, fontSize, true, Color.white, TextAlignmentOptions.Center, NavyOutline, label);
            // Chữ giãn theo nút như Bg (chừa 7px đáy nút): code đổi cỡ nút lúc chạy (Bỏ cuộc 280 → 240 khi
            // không đủ xu) thì chữ vẫn nằm giữa. Neo góc trên-trái với bề ngang cố định thì chữ lệch sang phải.
            var lrt = labelText.rectTransform;
            lrt.anchorMin = Vector2.zero;
            lrt.anchorMax = Vector2.one;
            lrt.pivot = new Vector2(0.5f, 0.5f);
            lrt.offsetMin = new Vector2(0f, 7f);
            lrt.offsetMax = Vector2.zero;
            return btn;
        }

        /// <summary>Ảnh icon trong Sprites/UI/Gameplay, nạp làm Sprite cỡ tối đa maxSize. Thiếu file thì báo lỗi.</summary>
        internal static Sprite Icon(string file, int maxSize = 256)
        {
            string path = IconDir + file;
            var ti = AssetImporter.GetAtPath(path) as TextureImporter;
            if (ti == null)
            {
                Debug.LogError($"[GameplaySkin] Không thấy {path} — chép ảnh từ figma/images của gói bàn giao.");
                return null;
            }
            if (ti.textureType != TextureImporterType.Sprite || ti.maxTextureSize != maxSize || !ti.mipmapEnabled
                || !ti.alphaIsTransparency)
            {
                ti.textureType = TextureImporterType.Sprite;
                ti.spriteImportMode = SpriteImportMode.Single;
                ti.alphaIsTransparency = true;
                // Ảnh gốc 1024 hiện ở cỡ 30–200px: thu nhỏ khi nhập, có mip để không rỗ.
                ti.mipmapEnabled = true;
                ti.maxTextureSize = maxSize;
                ti.textureCompression = TextureImporterCompression.CompressedHQ;
                ti.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        /// <summary>Image hiện icon theo toạ độ Figma.</summary>
        internal static Image IconImage(RectTransform parent, string name, float x, float y, float w, float h, Sprite sprite)
        {
            var rt = Box(parent, name, x, y, w, h);
            var img = Undo.AddComponent<Image>(rt.gameObject);
            img.sprite = sprite;
            img.preserveAspect = true;
            img.raycastTarget = false;
            return img;
        }

        /// <summary>Ô màu phẳng (lớp phủ tối, vạch chia) theo toạ độ Figma.</summary>
        internal static Image Flat(RectTransform parent, string name, float x, float y, float w, float h, Color c, bool raycast = false)
        {
            var rt = Box(parent, name, x, y, w, h);
            var img = Undo.AddComponent<Image>(rt.gameObject);
            img.color = c;
            img.raycastTarget = raycast;
            return img;
        }

        /// <summary>Lớp phủ tối kín cha, chặn chạm.</summary>
        internal static Image Dim(RectTransform parent, string name, Color c)
        {
            var g = new GameObject(name, typeof(RectTransform), typeof(Image));
            Undo.RegisterCreatedObjectUndo(g, "Tạo " + name);
            var rt = (RectTransform)g.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            var img = g.GetComponent<Image>();
            img.color = UIKit.DarkOverlay(c);   // lớp phủ tối: bù cho không gian màu Linear
            img.raycastTarget = true;
            return img;
        }
    }
}
