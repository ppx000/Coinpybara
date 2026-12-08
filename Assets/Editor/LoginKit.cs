using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Coinpybara.Login;
using static Coinpybara.EditorTools.FigmaSkin;
using GS = Coinpybara.EditorTools.GameplaySkin;
using SB = Coinpybara.EditorTools.ShopBuilder;
using SP = Coinpybara.EditorTools.SettingsPopupBuilder;

namespace Coinpybara.EditorTools
{
    /// <summary>
    /// Hình + widget dùng chung cho màn Đăng nhập, hộp báo, hộp Thêm email, Hộp thư (HANDOFF Đăng nhập +
    /// Docs/login-flow-mockup.dc.html). Các khối xếp bằng layout (panel cao theo nội dung) — hàm nào cũng gắn
    /// LayoutElement với chiều cao mockup. Ảnh nướng vào FigmaSkin.OutDir hiện tại (người gọi đặt bằng Output()).
    /// </summary>
    internal static class LoginKit
    {
        internal static readonly Color Navy = Hex("#1E3A5F");
        internal static readonly Color Ink = Hex("#3B5675");
        internal static readonly Color Muted = Hex("#5A7391");
        internal static readonly Color LinkBlue = Hex("#2A6FA8");
        internal static readonly Color Faint = Hex("#8FA4BC");
        internal static readonly Color Placeholder = Hex("#9FB0C3");

        /// <summary>Path icon khung 24 (hàm icons() của login-flow-mockup + thẻ svg của mockup).</summary>
        internal static readonly Dictionary<string, string> Paths = new Dictionary<string, string>
        {
            { "check",    "M5 12.5l4.5 4.5L19 7.5" },
            { "dot",      "M8 12h8" },
            { "eye",      "M2 12s3.5-7 10-7 10 7 10 7-3.5 7-10 7S2 12 2 12zM12 15a3 3 0 1 0 0-6a3 3 0 1 0 0 6" },
            { "eyeOff",   "M2 12s3.5-7 10-7 10 7 10 7-3.5 7-10 7S2 12 2 12zM12 15a3 3 0 1 0 0-6a3 3 0 1 0 0 6M3 3l18 18" },
            { "wifiOff",  "M2 8.5a15 15 0 0 1 20 0M5 12a10 10 0 0 1 14 0M8.5 15.5a5 5 0 0 1 7 0M12 19h.01M3 3l18 18" },
            { "wrench",   "M14.7 6.3a4 4 0 0 0-5.4 5.4L3 18l3 3 6.3-6.3a4 4 0 0 0 5.4-5.4l-2.6 2.6-2.4-.6-.6-2.4z" },
            { "download", "M12 3v12M7 10l5 5 5-5M4 20h16" },
            { "lock",     "M6 11h12v10H6zM8 11V7a4 4 0 0 1 8 0v4M12 15v2" },
            { "devices",  "M3 5h12v9H3zM6 18h6M9 14v4M17 8h4v12h-4z" },
            { "user",     "M19 21v-2a4 4 0 0 0-4-4H9a4 4 0 0 0-4 4v2M8 7a4 4 0 1 0 8 0a4 4 0 1 0-8 0" },
            { "cloud",    "M7 19h10a4 4 0 0 0 .6-8A6 6 0 0 0 6 10a4.5 4.5 0 0 0 1 9zM12 16v-5M9.5 13.5L12 11l2.5 2.5" },
            { "back",     "M19 12H5M11 6l-6 6 6 6" },
            { "mail",     "M3 6h18v12H3zM3 7l9 6 9-6" },
            { "dice",     "M5 3h14a2 2 0 0 1 2 2v14a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2V5a2 2 0 0 1 2-2zM8 8h.01M16 8h.01M12 12h.01M8 16h.01M16 16h.01" },
            { "key",      "M2.6 17.4A2 2 0 0 0 2 18.8V21a1 1 0 0 0 1 1h3a1 1 0 0 0 1-1v-1a1 1 0 0 1 1-1h1a1 1 0 0 0 1-1v-1a1 1 0 0 1 1-1h.2a2 2 0 0 0 1.4-.6l.8-.8a6.5 6.5 0 1 0-4-4zM16 7.5a.5.5 0 1 0 1 0a.5.5 0 1 0-1 0" },
        };

        /// <summary>Icon nét TRẮNG (tô màu bằng Image.color), khung 64 (ảnh 128×128), nét <paramref name="stroke"/> trên khung 24.</summary>
        internal static Sprite Icon(string key, float stroke)
        {
            const float size = 64f, k = size / 24f;
            return Bake($"LgIcon_{key}_{stroke:0.0}".Replace(',', '.'), size, size, Slice.None,
                        Lines(stroke * k, Solid("#FFFFFF"), SvgPath.Parse(Paths[key], k, Vector2.zero))).sprite;
        }

        // ============================================================
        //  HÌNH
        // ============================================================

        internal static Baked Panel44() => SP.CreamPanel("LgPanel44", 44f);
        internal static Baked Panel40() => SP.CreamPanel("LgPanel40", 40f);

        /// <summary>Nút chính cao 84 bo 28 viền 4 độ dày 7. off = bản xám (CSS grayscale) cả mặt lẫn độ dày.</summary>
        internal static Baked Big(string color, bool off)
        {
            string[] p = Palette(color);
            if (off) for (int i = 0; i < p.Length; i++) p[i] = SP.Gray(p[i]);
            return SP.Btn($"LgBtn{color}84{(off ? "_Off" : "")}", p[0], p[1], p[2], p[3], 84, 28, 7);
        }

        internal static Baked Mid(string color, bool off = false)
        {
            string[] p = Palette(color);
            if (off) for (int i = 0; i < p.Length; i++) p[i] = SP.Gray(p[i]);
            return SP.Btn($"LgBtn{color}76{(off ? "_Off" : "")}", p[0], p[1], p[2], p[3], 76, 26, 7);
        }

        private static string[] Palette(string color)
        {
            switch (color)
            {
                case "Green": return new[] { "#C4F5DF", "#7EE0B5", "#4FC896", "#2F9C6C" };
                case "Gray": return new[] { "#F4F7FA", "#DCE4EC", "#C9D3DE", "#8FA4BC" };
                case "Red": return new[] { "#FFB0A8", "#F25C5C", "#D93B3B", "#A82626" };
                default: return new[] { "#9ED8FF", "#5BBAF7", "#3A9BE0", "#2A6FA8" };
            }
        }

        internal static Baked InputSkin(float h, float r, bool error)
            => Bake($"LgInput{h}{(error ? "_Err" : "")}", 60, h, Slice.Horizontal,
                    RR(0, 0, 60, h, r, Solid("#FFFFFF"), Solid(error ? "#E5485F" : "#A9BCD0"), 3));

        internal static Baked RedDot(float d = 22f)
            => Bake($"LgRedDot{d}", d, d, Slice.None, Circle(0, 0, d, Solid("#F25C5C"), Solid("#FFFFFF"), 3));

        /// <summary>Vòng icon trắng (tô màu bằng Image.color), bóng trong dưới đáy như mockup.</summary>
        internal static Baked IconCircle(float d, float inset)
            => Bake($"LgCircle{d}", d, d, Slice.None,
                    Circle(0, 0, d, Solid("#FFFFFF"), null, 0, Align.Inside, Inner("#000000", 0.14f, 0, -inset, 0)));

        // ============================================================
        //  KHỐI LAYOUT
        // ============================================================

        /// <summary>Cột xếp dọc (màn trong panel). Con giãn hết bề ngang, cao theo LayoutElement.</summary>
        internal static RectTransform Column(RectTransform parent, string name, float spacing, bool withGroup = true)
        {
            var rt = SB.Stretch(parent, name);
            var vl = rt.gameObject.AddComponent<VerticalLayoutGroup>();
            vl.spacing = spacing;
            vl.childAlignment = TextAnchor.UpperCenter;
            vl.childControlWidth = vl.childControlHeight = true;
            vl.childForceExpandWidth = true;
            vl.childForceExpandHeight = false;
            if (withGroup) rt.gameObject.AddComponent<CanvasGroup>();
            return rt;
        }

        /// <summary>Ô cao cố định trong cột (con đặt toạ độ tuyệt đối bên trong).</summary>
        internal static RectTransform Fixed(RectTransform parent, string name, float h, float w = 0f)
        {
            var rt = GS.Box(parent, name, 0, 0, w, h);
            var le = rt.gameObject.AddComponent<LayoutElement>();
            le.minHeight = le.preferredHeight = h;
            if (w > 0f) le.minWidth = le.preferredWidth = w;
            return rt;
        }

        /// <summary>Hàng ngang canh giữa trong cột: con xếp ngang theo kích thước ưa thích.</summary>
        internal static RectTransform CenterRow(RectTransform parent, string name, float h, float spacing)
        {
            var rt = Fixed(parent, name, h);
            var hl = rt.gameObject.AddComponent<HorizontalLayoutGroup>();
            hl.spacing = spacing;
            hl.childAlignment = TextAnchor.MiddleCenter;
            hl.childControlWidth = hl.childControlHeight = true;
            hl.childForceExpandWidth = hl.childForceExpandHeight = false;
            return rt;
        }

        /// <summary>Chữ trong cột, cao <paramref name="h"/>, chữ tràn ra ngoài khung nếu cần (không cắt — Baloo cao 1,6 em).</summary>
        internal static TextMeshProUGUI Text(RectTransform parent, string name, string text, float size, bool bold, Color color,
                                             float h, TextAlignmentOptions align = TextAlignmentOptions.Center, bool wrap = false,
                                             Material outline = null)
        {
            var t = SB.HText(parent, name, text, size, bold, color, outline);
            t.alignment = align;
            t.enableWordWrapping = wrap;
            t.overflowMode = TextOverflowModes.Overflow;
            var le = t.gameObject.AddComponent<LayoutElement>();
            le.minHeight = le.preferredHeight = h;
            return t;
        }

        /// <summary>Tiêu đề chữ trắng viền navy. <paramref name="padX"/> chừa chỗ nút Quay lại.</summary>
        internal static TextMeshProUGUI Title(RectTransform parent, string text, float size, float h, float padX = 0f)
        {
            var t = Text(parent, "TieuDe", text, size, true, Color.white, h, TextAlignmentOptions.Center, false, GS.NavyOutline);
            t.margin = new Vector4(padX, 0f, padX, 0f);
            return t;
        }

        /// <summary>Dòng báo: 21 đậm, căn giữa, cao 34 (≥ 30).</summary>
        internal static TextMeshProUGUI Message(RectTransform parent, string name = "DongBao")
        {
            var t = Text(parent, name, string.Empty, 21, true, MessageColors.Error, 34, TextAlignmentOptions.Center, true);
            return t;
        }

        /// <summary>Chữ link gạch chân (một nút) trong một hàng ngang.</summary>
        internal static Button Link(RectTransform row, string name, string text, float size, Color? color = null)
        {
            var t = SB.HText(row, name, text, size, true, color ?? LinkBlue, null);
            t.fontStyle |= FontStyles.Underline;
            t.raycastTarget = true;
            var b = t.gameObject.AddComponent<Button>();
            b.targetGraphic = t;
            UIKit.PadHitArea(b, 48f, 8f);   // vùng bấm cao 48, rộng thêm 8 mỗi bên (G7, user duyệt 06/12/2026)
            b.transition = Selectable.Transition.None;
            return b;
        }

        /// <summary>"Chưa có tài khoản? <u>Đăng ký</u>" — chữ thường + link, căn giữa.</summary>
        internal static Button TextLinkRow(RectTransform parent, string name, string text, string link, float size, float h,
                                           Color? textColor = null)
        {
            var row = CenterRow(parent, name, h, 6);
            if (!string.IsNullOrEmpty(text)) SB.HText(row, "Chu", text, size, false, textColor ?? Ink, null);
            return Link(row, "Link", link, size);
        }

        /// <summary>Nút chính rộng hết cột, cao 84; on/off = bản màu / bản xám.</summary>
        internal static ActionButton Action(RectTransform parent, string name, string color, string label, float h = 84f)
        {
            var box = Fixed(parent, name, h);
            var on = h >= 84f ? Big(color, false) : Mid(color);
            var off = h >= 84f ? Big(color, true) : Mid(color, true);
            var bg = Place(box, on, "Bg", raycast: true);
            var btn = box.gameObject.AddComponent<Button>();
            btn.targetGraphic = bg;
            var ab = new ActionButton
            {
                button = btn, background = bg, on = on.sprite, off = off.sprite,
                group = box.gameObject.AddComponent<CanvasGroup>(),
            };
            ab.label = GS.FText(box, "Chu", 0, 0, 10, 10, h >= 84f ? 32 : 28, true, Color.white, TextAlignmentOptions.Center, GS.NavyOutline, label);
            ab.label.enableWordWrapping = false;
            StretchRT(ab.label.rectTransform);
            return ab;
        }

        /// <summary>Nút cỡ cố định (không trong layout) cho hộp có nút đáy.</summary>
        internal static Button FixedButton(RectTransform parent, string name, Baked bg, string label, float size, float w, float h,
                                           out TextMeshProUGUI text, out Image background)
        {
            var box = SB.HBox(parent, name, w, h);
            background = Place(box, bg, "Bg", raycast: true);
            var btn = box.gameObject.AddComponent<Button>();
            btn.targetGraphic = background;
            text = GS.FText(box, "Chu", 0, 0, w, h, size, true, Color.white, TextAlignmentOptions.Center, GS.NavyOutline, label);
            text.enableWordWrapping = false;
            StretchRT(text.rectTransform);
            return btn;
        }

        // ============================================================
        //  Ô NHẬP
        // ============================================================

        /// <summary>Ô nhập cao 72 bo 22 (mục 4.2), chữ 27 đậm navy, lề 24 / <paramref name="padR"/>.</summary>
        internal static InputBox Field(RectTransform parent, string name, string placeholder, float padR = 24f,
                                       float h = 72f, float r = 22f, float fontSize = 27f, TMP_InputField.ContentType type = TMP_InputField.ContentType.Standard)
        {
            var box = Fixed(parent, name, h);
            return FieldIn(box, placeholder, padR, h, r, fontSize, type);
        }

        /// <summary>Ô nhập lấp kín <paramref name="box"/>.</summary>
        internal static InputBox FieldIn(RectTransform box, string placeholder, float padR, float h, float r, float fontSize,
                                         TMP_InputField.ContentType type)
        {
            var normal = InputSkin(h, r, false);
            var error = InputSkin(h, r, true);
            var input = SP.Input(box, "ONhap", 0, 0, 10, h, normal, fontSize, true, new Vector4(24, 0, padR, 0), false, placeholder, out var bg);
            StretchRT((RectTransform)input.transform);
            input.contentType = type;
            input.shouldHideMobileInput = true;   // cách A: không dùng ô nhập toàn màn hình của Android (mục 4.5)
            if (input.placeholder is TextMeshProUGUI ph) { ph.color = Placeholder; ph.fontStyle = FontStyles.Bold; }
            return new InputBox { input = input, background = bg, normal = normal.sprite, error = error.sprite };
        }

        /// <summary>Ô mật khẩu có nút mắt 52×52 (phải 10, trên 10). <paramref name="eye"/> = false: không có nút mắt.</summary>
        internal static PasswordField Password(RectTransform parent, string name, bool eye = true)
        {
            var box = Fixed(parent, name, 72);
            var field = box.gameObject.AddComponent<PasswordField>();
            field.box = FieldIn(box, string.Empty, eye ? 80f : 24f, 72, 22, 27, TMP_InputField.ContentType.Password);
            if (!eye) return field;
            var btnRt = GS.Box(box, "NutMat", 0, 10, 52, 52);
            btnRt.anchorMin = btnRt.anchorMax = new Vector2(1f, 1f);
            btnRt.pivot = new Vector2(1f, 1f);
            btnRt.anchoredPosition = new Vector2(-10f, -10f);
            var bg = Place(btnRt, Bake("LgEyeBg", 52, 52, Slice.None, RR(0, 0, 52, 52, 16, Solid("#EAF2FA"))), "Bg", raycast: true);
            field.eyeButton = btnRt.gameObject.AddComponent<Button>();
            field.eyeButton.targetGraphic = bg;
            field.eyeShow = Icon("eye", 2.4f);
            field.eyeHide = Icon("eyeOff", 2.4f);
            field.eyeIcon = GS.IconImage(btnRt, "Icon", 12, 12, 28, 28, field.eyeShow);
            field.eyeIcon.color = Ink;
            return field;
        }

        /// <summary>Hai điều kiện mật khẩu cách 28: icon 24 + chữ 20 đậm.</summary>
        internal static PasswordChecks Checks(RectTransform parent)
        {
            var row = CenterRow(parent, "DieuKien", 30, 28);
            var c = row.gameObject.AddComponent<PasswordChecks>();
            c.passSprite = Icon("check", 3f);
            c.pendingSprite = Icon("dot", 3f);
            string[] labels = { "8 ký tự trở lên", "Có cả chữ và số" };
            for (int i = 0; i < 2; i++)
            {
                var item = SB.HGroup(row, "Muc" + (i + 1), 6);
                c.icons[i] = SB.HIcon(item, "Icon", c.pendingSprite, 24);
                c.icons[i].color = Faint;
                c.labels[i] = SB.HText(item, "Chu", labels[i], 20, true, Muted, null);
            }
            return c;
        }

        /// <summary>"Chưa nhận được thư? Gửi lại sau 0:59" + link "Gửi lại thư" (ẩn tới khi hết giờ).</summary>
        internal static ResendRow Resend(RectTransform parent, float size, Color textColor)
        {
            var row = CenterRow(parent, "GuiLai", 30, 6);
            var r = new ResendRow { text = SB.HText(row, "Chu", "Chưa nhận được thư? Gửi lại sau 1:00", size, false, textColor, null) };
            r.link = Link(row, "Link", "Gửi lại thư", size);
            r.link.gameObject.SetActive(false);
            return r;
        }

        // ============================================================
        //  NHỎ
        // ============================================================

        internal static void StretchRT(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }

        /// <summary>Nền (bỏ qua layout) cho một khối có layout group.</summary>
        internal static Image Background(RectTransform rt, Baked b, bool raycast = false)
        {
            var img = Place(rt, b, "Nen", raycast);
            img.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            img.transform.SetAsFirstSibling();
            return img;
        }

        internal static Sprite Logo(string file)
        {
            string path = LoginBuilder.LogoDir + file;
            var s = UIKit.LoadWholeSprite(path, "LoginKit");
            if (s == null) Debug.LogError($"[LoginKit] Không thấy {path} — chạy Coinpybara ▸ Dựng màn Loading + Đăng nhập (chép từ Docs/login-logos).");
            return s;
        }
    }
}
