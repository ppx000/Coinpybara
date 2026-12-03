using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Coinpybara.Login;
using Coinpybara.Mail;
using Coinpybara.Settings;
using static Coinpybara.EditorTools.FigmaSkin;
using GS = Coinpybara.EditorTools.GameplaySkin;
using SB = Coinpybara.EditorTools.ShopBuilder;
using SK = Coinpybara.EditorTools.ShopSkin;
using SP = Coinpybara.EditorTools.SettingsPopupBuilder;
using LK = Coinpybara.EditorTools.LoginKit;

namespace Coinpybara.EditorTools
{
    /// <summary>
    /// Pop-up HỘP THƯ + pop-up QUÀ LIÊN KẾT trong scene MainMenu (HANDOFF Đăng nhập mục 9 + Docs/mail-gift-mockup.dc.html,
    /// login-flow-mockup.dc.html). MainMenuBuilder gọi <see cref="Build"/> khi dựng màn hình chính — không có menu riêng.
    /// Toạ độ Hộp thư là toạ độ mockup tính từ góc trên-trái pop-up 1500×800 (đặt giữa khung 1920×1080).
    /// Pop-up quà có Canvas riêng sort <see cref="GiftSortOrder"/> — đè lên pop-up Cài đặt (60).
    /// </summary>
    internal static class MailPopupBuilder
    {
        internal const int GiftSortOrder = 70;
        private const float W = 1500f, H = 800f;

        private static readonly Color Navy = Hex("#1E3A5F");
        private static readonly Color Ink = Hex("#3B5675");
        private static readonly Color Muted = Hex("#5A7391");

        internal static (MailPopup mail, GiftPopup gift) Build(RectTransform root)
        {
            using (Output(SK.OutDir))
            {
                var mail = BuildMail(root);
                var gift = BuildGift(root);
                return (mail, gift);
            }
        }

        // ============================================================
        //  HỘP THƯ
        // ============================================================

        private static MailPopup BuildMail(RectTransform root)
        {
            var host = SB.Stretch(root, "Popup_HopThu");
            var p = host.gameObject.AddComponent<MailPopup>();
            p.root = host.gameObject;
            GS.Dim(host, "PhuToi", Hex("#0A142E", 0.55f));

            var frame = SB.CenteredFrame(host, "Khung");
            var panel = GS.Box(frame, "Panel", (1920f - W) * 0.5f, (1080f - H) * 0.5f, W, H);
            Place(panel, SP.CreamPanel("SetPanel44", 44f), "Nen", raycast: true);

            // Đầu: icon Icon_Mail 68 + HỘP THƯ 54, giữa (450…1050, 20).
            var title = SB.Hug(panel, "TieuDe", 750, 20, 76, new Vector2(0.5f, 1f), null, 0, 0, 0, 0, 12);
            SB.HIcon(title, "Icon", AssetDatabase.LoadAssetAtPath<Sprite>(MainMenuBuilder.MenuSpriteDir + "Icon_Mail.png"), 68);
            SB.HText(title, "Chu", "HỘP THƯ", 54, true, Color.white, GS.NavyOutline);

            // Ô Ngọc (1080, 30) cao 56: nền #1E3A5F viền 3 #0F2440, Icon_Ngoc 44 + số 26 trắng.
            var ngoc = GS.Box(panel, "O_Ngoc", 1080, 30, 170, 56);
            Place(ngoc, Bake("MailNgoc56", 64, 56, Slice.Horizontal, RR(0, 0, 64, 56, 28, Solid("#1E3A5F"), Solid("#0F2440"), 3)), "Bg");
            var ngocIcon = GS.IconImage(ngoc, "Icon", 8, 6, 44, 44, SB.Icon("Icon_Ngoc")).rectTransform;
            p.ngocText = GS.FText(ngoc, "So", 60, 0, 90, 56, 26, true, Color.white, TextAlignmentOptions.MidlineRight, null, "0");
            p.ngocText.enableWordWrapping = false;

            var close = GS.Box(panel, "NutDong", 1400, 20, 76, 76);
            var closeBg = Place(close, SP.CloseButton76(), "Bg", raycast: true);
            p.closeButton = close.gameObject.AddComponent<Button>();
            p.closeButton.targetGraphic = closeBg;

            BuildList(panel, p);
            BuildDetail(panel, p);

            // Ngọc bay từ ô quà về ô Ngọc (như pop-up Nhiệm vụ) + thông báo nhanh "+300 Ngọc".
            var so = new SerializedObject(p);
            QuestPopupBuilder.BuildGemFly(host, so, ngocIcon, 170f, 56f);   // ô Ngọc 170×56
            so.ApplyModifiedPropertiesWithoutUndo();
            p.toast = host.gameObject.AddComponent<SettingsToast>();
            SP.BuildToast(host, p.toast);

            host.gameObject.SetActive(false);
            return p;
        }

        /// <summary>Cột trái (36, 116) 420×644, nền #EAF2FA viền 2 #C9D8E8 bo 30, lề 16, thư cao 112 cách 12.</summary>
        private static void BuildList(RectTransform panel, MailPopup p)
        {
            var box = GS.Box(panel, "DanhSach", 36, 116, 420, 644);
            Place(box, Bake("MailList30", 76, 76, Slice.Full, RR(0, 0, 76, 76, 30, Solid("#EAF2FA"), Solid("#C9D8E8"), 2)), "Nen");
            var list = GS.Box(box, "Thu", 16, 16, 388, 612);
            var vl = list.gameObject.AddComponent<VerticalLayoutGroup>();
            vl.spacing = 12;
            vl.childAlignment = TextAnchor.UpperCenter;
            vl.childControlWidth = vl.childControlHeight = true;
            vl.childForceExpandWidth = true;
            vl.childForceExpandHeight = false;
            p.list = list;

            p.emptyText = GS.FText(box, "ChuaCoThu", 0, 0, 420, 644, 22, true, Muted, TextAlignmentOptions.Center, null, "Chưa có thư nào.").gameObject;

            // Dòng mẫu.
            var row = GS.Box(list, "ThuMau", 0, 0, 388, 112);
            var le = row.gameObject.AddComponent<LayoutElement>();
            le.minHeight = le.preferredHeight = 112;
            var r = row.gameObject.AddComponent<MailRow>();
            r.normalBackground = Place(row, Bake("MailRow", 64, 64, Slice.Full, RR(0, 0, 64, 64, 24, Solid("#FFFFFF"), Solid("#DCE5EF"), 2)), "Thuong", raycast: true);
            r.selectedBackground = Place(row, Bake("MailRow_On", 64, 64, Slice.Full,
                SP.Raised(RR(0, 0, 64, 64, 24, Solid("#FFFFFF"), Solid("#FFB12E"), 3), "#C25E00", 1f, 4)), "DangChon", raycast: true);
            r.button = row.gameObject.AddComponent<Button>();
            r.button.targetGraphic = r.normalBackground;

            var iconBox = GS.Box(row, "OAnh", 18, 20, 72, 72);
            Place(iconBox, Bake("MailIconBox", 72, 72, Slice.None, RR(0, 0, 72, 72, 20, Solid("#FFF4D6"))), "Bg");
            r.iconGroup = iconBox.gameObject.AddComponent<CanvasGroup>();
            r.packNormal = SB.Art("Pack_Ngoc_3");
            r.packGray = QuestPopupBuilder.GrayCopy(r.packNormal, "Pack_Ngoc_3_Gray", 1f);
            r.packIcon = GS.IconImage(iconBox, "Tui", 8, 8, 56, 56, r.packNormal);

            const float tx = 18 + 72 + 14, tw = 388 - tx - 30;
            r.subject = GS.FText(row, "TieuDe", tx, 12, tw, 34, 23, true, Navy, TextAlignmentOptions.MidlineLeft, null, "Quà liên kết tài khoản");
            r.subject.enableWordWrapping = false;
            r.subject.overflowMode = TextOverflowModes.Ellipsis;   // khung 34 < 1,6 em: dùng Ellipsis phải đủ cao
            r.subject.rectTransform.sizeDelta = new Vector2(tw, 40);
            r.meta = GS.FText(row, "Nguoi", tx, 46, tw, 26, 17, false, Muted, TextAlignmentOptions.MidlineLeft, null, "Nhóm Coinpybara · 24/11");
            r.meta.enableWordWrapping = false;
            r.tag = GS.FText(row, "Nhan", tx, 72, tw, 26, 16, true, Hex("#C25E00"), TextAlignmentOptions.MidlineLeft, null, "Có quà: 300 Ngọc");
            r.tag.enableWordWrapping = false;
            var dot = GS.Box(row, "ChuaDoc", 388 - 14 - 20, 12, 20, 20);
            Place(dot, LK.RedDot(20), "Bg");
            r.unreadDot = dot.gameObject;
            p.rowTemplate = r;
        }

        /// <summary>Cột phải (480, 116) 984×644, nền trắng viền 2 #C9D8E8 bo 30, lề 30 / 40.</summary>
        private static void BuildDetail(RectTransform panel, MailPopup p)
        {
            var box = GS.Box(panel, "NoiDungThu", 480, 116, 984, 644);
            Place(box, Bake("MailDetail30", 76, 76, Slice.Full, RR(0, 0, 76, 76, 30, Solid("#FFFFFF"), Solid("#C9D8E8"), 2)), "Nen");
            p.detail = box.gameObject;
            const float x = 40, w = 984 - 80;

            // Người gửi: capy Ø60 viền 3 trắng + "Nhóm Coinpybara" 21 / ngày 17.
            var avatar = GS.Box(box, "AnhNguoiGui", x, 30, 60, 60);
            var mask = avatar.gameObject.AddComponent<Image>();
            Apply(mask, Bake("MailCircle60", 60, 60, Slice.None, Circle(0, 0, 60, Solid("#FFE3C2"))));
            mask.raycastTarget = false;
            avatar.gameObject.AddComponent<Mask>().showMaskGraphic = true;
            var face = UIKit.LoadSprite(MainMenuBuilder.MenuSpriteDir + "Icon_Character.png")
                       ?? AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/Avatars/Avatar_0.png");
            GS.IconImage(avatar, "Anh", 0, 0, 60, 60, face);
            Place(GS.Box(box, "Vien", x, 30, 60, 60), Bake("MailRing60", 60, 60, Slice.None, Circle(0, 0, 60, null, Solid("#FFFFFF"), 3)), "Bg");
            GS.FText(box, "NguoiGui", x + 74, 30, 500, 30, 21, true, Navy, TextAlignmentOptions.MidlineLeft, null, Coinpybara.Mail.ServerMailService.DefaultSender);
            p.dateText = GS.FText(box, "Ngay", x + 74, 60, 600, 28, 17, false, Muted, TextAlignmentOptions.MidlineLeft, null, "24/11/2026 · Quà không hết hạn");
            p.dateText.enableWordWrapping = false;

            // XOÁ (K32, user chốt 04/12/2026): góc trên phải cột nội dung, cạnh ngày. Chỉ hiện khi thư không có quà hoặc quà đã nhận
            // (MailPopup lo). Bấm → hộp xác nhận "Xoá thư này?".
            var delRt = GS.Box(box, "NutXoa", x + w - 170, 22, 170, 76);
            var delBg = Place(delRt, LK.Mid("Red"), "Bg", raycast: true);
            p.deleteButton = delRt.gameObject.AddComponent<Button>();
            p.deleteButton.targetGraphic = delBg;
            GS.FText(delRt, "Chu", 0, 0, 170, 76, 28, true, Color.white, TextAlignmentOptions.Center, GS.NavyOutline, "XOÁ").enableWordWrapping = false;

            p.subjectText = GS.FText(box, "TieuDe", x, 104, w, 50, 36, true, Navy, TextAlignmentOptions.MidlineLeft, null, "Quà liên kết tài khoản");
            p.subjectText.enableWordWrapping = false;

            // Thân thư 23, dòng cao 1,5, đoạn cách 10.
            p.bodyText = GS.FText(box, "ThanThu", x, 164, w, 300, 23, false, Ink, TextAlignmentOptions.TopLeft, null, "Chào …,");
            p.bodyText.lineSpacing = -8f;
            p.bodyText.paragraphSpacing = 10f;
            p.bodyText.richText = true;

            // Ô quà đính kèm dính đáy: nền #FFF8E6 viền 2 #F0B429 bo 24, lề 16 / 22.
            // (Mockup viền nét đứt — ảnh nướng chỉ vẽ nét liền.)
            const float gh = 76 + 32;
            var gift = GS.Box(box, "QuaDinhKem", x, 644 - 30 - gh, w, gh);
            Place(gift, Bake("MailGiftBox", 64, 64, Slice.Full, RR(0, 0, 64, 64, 24, Solid("#FFF8E6"), Solid("#F0B429"), 2)), "Nen");
            p.giftBox = gift.gameObject;
            GS.FText(gift, "Nhan", 22, 0, 160, gh, 20, true, Hex("#7A4A00"), TextAlignmentOptions.MidlineLeft, null, "Quà đính kèm").enableWordWrapping = false;

            var tile = SB.Hug(gift, "OQua", 22 + 160 + 18, 16, 76, Vector2.up, null, 12, 20, 0, 0, 10);
            var pending = Bake("MailGiftTile", 48, 76, Slice.Horizontal, RR(0, 0, 48, 76, 20, Solid("#FFFFFF"), Solid("#F0B429"), 3));
            var claimed = Bake("MailGiftTile_On", 48, 76, Slice.Horizontal, RR(0, 0, 48, 76, 20, Solid("#FFFFFF"), Solid("#4FC896"), 3));
            p.giftTile = LK.Background(tile, pending);
            p.giftTilePending = pending.sprite;
            p.giftTileClaimed = claimed.sprite;
            p.giftIcon = SB.HIcon(tile, "Icon", SB.Icon("Icon_Ngoc"), 52).rectTransform;
            p.giftAmount = SB.HText(tile, "So", "300 Ngọc", 26, true, Navy, null);
            var mark = SB.HGroup(tile, "DaNhan", 4);
            SB.HIcon(mark, "Tich", LK.Icon("check", 3.4f), 18).color = Hex("#2F9C6C");
            SB.HText(mark, "Chu", "Đã nhận", 18, true, Hex("#2F9C6C"), null);
            mark.gameObject.SetActive(false);
            p.claimedMark = mark.gameObject;

            // NHẬN QUÀ (xanh lá, rộng 240) ở mép phải; đã nhận thì "ĐÃ NHẬN" xám mờ.
            var on = LK.Mid("Green");
            var btnRt = GS.Box(gift, "NutNhan", w - 22 - 240, 16, 240, 76);
            var bg = Place(btnRt, on, "Bg", raycast: true);
            var btn = btnRt.gameObject.AddComponent<Button>();
            btn.targetGraphic = bg;
            var label = GS.FText(btnRt, "Chu", 0, 0, 240, 76, 28, true, Color.white, TextAlignmentOptions.Center, GS.NavyOutline, "NHẬN QUÀ");
            label.enableWordWrapping = false;
            p.claimButton = new ActionButton
            {
                button = btn, background = bg, on = on.sprite, off = LK.Mid("Green", true).sprite,
                group = btnRt.gameObject.AddComponent<CanvasGroup>(), label = label,
            };
        }

        // ============================================================
        //  QUÀ LIÊN KẾT
        // ============================================================

        /// <summary>Panel kem rộng 800, lề 34 / 48 / 44, cách 14, trên nền tối 0,55; Canvas riêng sort 70.</summary>
        private static GiftPopup BuildGift(RectTransform root)
        {
            var host = SB.Stretch(root, "Popup_QuaLienKet");
            var canvas = host.gameObject.AddComponent<Canvas>();
            canvas.overrideSorting = true;
            canvas.sortingOrder = GiftSortOrder;
            canvas.additionalShaderChannels = AdditionalCanvasShaderChannels.TexCoord1 | AdditionalCanvasShaderChannels.Normal | AdditionalCanvasShaderChannels.Tangent;
            host.gameObject.AddComponent<GraphicRaycaster>();
            var g = host.gameObject.AddComponent<GiftPopup>();
            g.root = host.gameObject;
            GS.Dim(host, "PhuToi", Hex("#0A142E", 0.55f));

            var panel = GS.Box(host, "Panel", 0, 0, 800, 600);
            panel.anchorMin = panel.anchorMax = panel.pivot = new Vector2(0.5f, 0.5f);
            panel.anchoredPosition = Vector2.zero;
            var vl = panel.gameObject.AddComponent<VerticalLayoutGroup>();
            vl.padding = new RectOffset(48, 48, 34, 44);
            vl.spacing = 14;
            vl.childAlignment = TextAnchor.UpperCenter;
            vl.childControlWidth = vl.childControlHeight = true;
            vl.childForceExpandWidth = true;
            vl.childForceExpandHeight = false;
            panel.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            LK.Background(panel, LK.Panel40(), raycast: true);
            g.panel = panel;

            LK.Title(panel, "QUÀ LIÊN KẾT", 50, 60);

            // Vùng hình 300×256: đốm sáng Ø260, túi Ngọc 220, nhãn cam "300 Ngọc" ở mép dưới.
            var picRow = LK.CenterRow(panel, "Hinh", 256, 0);
            var pic = SB.HBox(picRow, "Khung", 300, 256);
            var glow = GS.IconImage(pic, "DomSang", 20, -10, 260, 260, BakeRadial("MailGlow").sprite);
            glow.color = Hex("#FFF1B8");
            GS.IconImage(pic, "TuiNgoc", 40, 0, 220, 220, SB.Art("Pack_Ngoc_3"));
            var tag = SB.Hug(pic, "Nhan", 150, 256 - 58, 58, new Vector2(0.5f, 1f),
                Bake("MailGiftTag58", 64, 58, Slice.Horizontal,
                     SP.Raised(RR(0, 0, 64, 58, 29, V("#FFE36A", "#FFB12E", "#F08A12"), Solid("#C25E00"), 3), "#C25E00", 1f, 4)),
                10, 22, 0, 0, 6);
            SB.HIcon(tag, "Icon", SB.Icon("Icon_Ngoc"), 42);
            SB.HText(tag, "Chu", "300 Ngọc", 32, true, Color.white, GS.OrangeOutline);

            g.body = SB.HText(panel, "NoiDung", "Cảm ơn bạn đã tạo tài khoản bằng Google. Nhóm gửi bạn 300 Ngọc, quà đang chờ trong Hộp thư.",
                              24, false, Ink, null);
            g.body.alignment = TextAlignmentOptions.Top;
            g.body.enableWordWrapping = true;
            g.body.lineSpacing = -20f;

            var row = LK.CenterRow(panel, "HangNut", 90, 28);
            row.GetComponent<HorizontalLayoutGroup>().padding = new RectOffset(0, 0, 8, 0);
            g.laterButton = MidButton(row, "NutDeSau", LK.Mid("Gray"), "ĐỂ SAU");
            g.openButton = MidButton(row, "NutMoHopThu", LK.Mid("Green"), "MỞ HỘP THƯ");

            host.gameObject.SetActive(false);
            return g;
        }

        /// <summary>Nút cao 76, rộng tối thiểu 260, lề ngang 26, chữ 28.</summary>
        private static Button MidButton(RectTransform row, string name, Baked bg, string label)
        {
            var hug = SB.Hug(row, name, 0, 0, 76, new Vector2(0.5f, 1f), bg, 26, 26, 0, 0, 0, fit: false);
            hug.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.MiddleCenter;
            hug.GetComponent<LayoutElement>().minWidth = 260f;
            SB.HText(hug, "Chu", label, 28, true, Color.white, GS.NavyOutline);
            return SP.HugButton(hug);
        }
    }
}
