using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Coinpybara.Account;
using Coinpybara.Login;
using Coinpybara.Settings;
using Coinpybara.UI;
using static Coinpybara.EditorTools.FigmaSkin;
using GS = Coinpybara.EditorTools.GameplaySkin;
using SB = Coinpybara.EditorTools.ShopBuilder;
using LK = Coinpybara.EditorTools.LoginKit;

namespace Coinpybara.EditorTools
{
    /// <summary>
    /// Panel Đăng nhập trong scene Loading (HANDOFF Đăng nhập mục 4, 5 + Docs/login-flow-mockup.dc.html) — LoadingBuilder
    /// gọi <see cref="Build"/> khi dựng scene (menu Coinpybara ▸ Dựng màn Loading + Đăng nhập). Canvas riêng
    /// "[Canvas_Login]" co giãn 1920×1080 khớp 0,5 = khung 2145×965 của mockup trên màn 20:9.
    /// Cùng lúc: chép logo Docs/login-logos → <see cref="LogoDir"/>, tạo Assets/Data/FakeAuthConfig.asset lần đầu
    /// (chạy lại KHÔNG ghi đè) và Resources/FakeAuthConfigLink.asset.
    /// </summary>
    internal static class LoginBuilder
    {
        private const string Who = "LoginBuilder";
        internal const string LogoDir = "Assets/Sprites/UI/Login/";
        private const string LogoSource = "Docs/login-logos/";
        internal const string ConfigPath = "Assets/Data/FakeAuthConfig.asset";
        private const string ConfigLinkPath = "Assets/Resources/" + FakeAuthConfigLink.ResourcePath + ".asset";
        internal const int SortOrder = 10;

        private const float PanelW = 840f, ContentW = 840f - 104f;

        // ============================================================
        //  DỮ LIỆU
        // ============================================================

        /// <summary>Chép 4 logo nút đăng nhập (đã đổi sẵn sang PNG) vào Assets. Thiếu file thì báo lỗi.</summary>
        internal static void CopyLogos()
        {
            Directory.CreateDirectory(LogoDir);
            foreach (var f in new[] { "Logo_Google.png", "Logo_Facebook.png", "Logo_Apple_White.png", "Logo_Apple_Black.png" })
            {
                string src = LogoSource + f;
                if (!File.Exists(src)) { Debug.LogError($"[{Who}] Thiếu {src} — logo nút đăng nhập."); continue; }
                string dst = LogoDir + f;
                if (!File.Exists(dst) || new FileInfo(dst).Length != new FileInfo(src).Length)
                {
                    File.Copy(src, dst, true);
                    AssetDatabase.ImportAsset(dst);
                }
            }
        }

        /// <summary>Assets/Data/FakeAuthConfig.asset (giữ nguyên nếu đã có) + link trong Resources.</summary>
        internal static FakeAuthConfig EnsureConfig()
        {
            var cfg = AssetDatabase.LoadAssetAtPath<FakeAuthConfig>(ConfigPath);
            if (cfg == null)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(ConfigPath));
                cfg = ScriptableObject.CreateInstance<FakeAuthConfig>();
                AssetDatabase.CreateAsset(cfg, ConfigPath);
                Debug.Log($"[{Who}] Tạo {ConfigPath} — sửa trong Inspector để thử mất mạng, bảo trì, kết quả Google/Facebook…");
            }
            var link = AssetDatabase.LoadAssetAtPath<FakeAuthConfigLink>(ConfigLinkPath);
            if (link == null)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(ConfigLinkPath));
                link = ScriptableObject.CreateInstance<FakeAuthConfigLink>();
                AssetDatabase.CreateAsset(link, ConfigLinkPath);
            }
            link.config = cfg;
            EditorUtility.SetDirty(link);
            AssetDatabase.SaveAssets();
            return cfg;
        }

        // ============================================================
        //  CANVAS
        // ============================================================

        /// <summary>Dựng Canvas Đăng nhập (tắt sẵn). <paramref name="logoSprite"/> = logo màn Loading.</summary>
        internal static LoginScreen Build(Sprite logoSprite)
        {
            using (Output(NoticeDialogBuilder.OutDir))
            {
                var root = UIKit.MakeCanvasRoot("[Canvas_Login]", SortOrder);
                root.GetComponent<Canvas>().additionalShaderChannels =
                    AdditionalCanvasShaderChannels.TexCoord1 | AdditionalCanvasShaderChannels.Normal | AdditionalCanvasShaderChannels.Tangent;
                var s = root.gameObject.AddComponent<LoginScreen>();
                s.group = root.gameObject.AddComponent<CanvasGroup>();

                // Lớp tối 30% phủ nền Loading khi đang ở màn Đăng nhập.
                var scrim = SB.Stretch(root, "PhuToi");
                var scrimImg = scrim.gameObject.AddComponent<Image>();
                scrimImg.color = UIKit.DarkOverlay(Hex("#0A142E", 0.30f));   // bù cho không gian màu Linear
                scrimImg.raycastTarget = false;
                s.scrim = scrim.gameObject.AddComponent<CanvasGroup>();
                s.scrim.alpha = 0f;

                var safe = SB.Stretch(root, "SafeArea");
                safe.gameObject.AddComponent<SafeAreaFitter>();

                // Logo: con của SafeArea (pivot giữa) — LoginScreen đặt toạ độ lúc chạy.
                var logo = GS.Box(safe, "Logo", 0, 0, 420, 180);
                var logoImg = logo.gameObject.AddComponent<Image>();
                logoImg.sprite = logoSprite;
                logoImg.preserveAspect = true;
                logoImg.raycastTarget = false;
                logo.gameObject.AddComponent<CanvasGroup>();
                logo.gameObject.SetActive(false);
                s.logo = logo;

                // Vùng panel: rộng 840 giữa màn, từ y 196 tới y 952.
                var zone = SB.Stretch(safe, "VungPanel");
                zone.anchorMin = new Vector2(0.5f, 0f);
                zone.anchorMax = new Vector2(0.5f, 1f);
                zone.sizeDelta = new Vector2(PanelW, 0f);
                zone.offsetMin = new Vector2(-PanelW * 0.5f, 13f);
                zone.offsetMax = new Vector2(PanelW * 0.5f, -196f);
                s.zone = zone;

                var panel = GS.Box(zone, "Panel", 0, 0, PanelW, 600);
                panel.anchorMin = panel.anchorMax = panel.pivot = new Vector2(0.5f, 0.5f);
                panel.anchoredPosition = Vector2.zero;
                var vl = panel.gameObject.AddComponent<VerticalLayoutGroup>();
                vl.padding = new RectOffset(52, 52, 30, 36);
                vl.childAlignment = TextAnchor.UpperCenter;
                vl.childControlWidth = vl.childControlHeight = true;
                vl.childForceExpandWidth = true;
                vl.childForceExpandHeight = false;
                panel.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
                LK.Background(panel, LK.Panel44(), raycast: true);
                s.panel = panel;
                s.panelLayout = vl;

                // Nút Quay lại Ø72 ở (26, 26) của panel, ngoài layout.
                var back = GS.Box(panel, "NutQuayLai", 26, 26, 72, 72);
                back.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
                var backBg = Place(back, Bake("LgBack72", 72, 72, Slice.None,
                    SettingsPopupBuilder.Raised(Circle(0, 0, 72, V("#9ED8FF", "#5BBAF7", "#3A9BE0"), Solid("#2A6FA8"), 4), "#2A6FA8", 1f, 6)),
                    "Bg", raycast: true);
                GS.IconImage(back, "Icon", 19, 19, 34, 34, LK.Icon("back", 3.4f));
                s.backButton = back.gameObject.AddComponent<Button>();
                s.backButton.targetGraphic = backBg;
                s.backButtonGo = back.gameObject;

                s.hub = BuildHub(panel);
                s.email = BuildEmail(panel);
                s.register = BuildRegister(panel);
                s.verify = BuildVerify(panel);
                s.forgot = BuildForgot(panel);
                s.profile = BuildProfile(panel);
                back.SetAsLastSibling();   // vẽ trên nội dung

                // Giữa đáy: "Gặp sự cố khi đăng nhập?" chữ trắng gạch chân, bóng navy
                // (góc dưới-trái bị logo FMOD đè).
                var help = GS.Box(safe, "GapSuCo", 0, 0, 420, 40);
                help.anchorMin = help.anchorMax = help.pivot = new Vector2(0.5f, 0f);
                help.anchoredPosition = new Vector2(0f, 12f);
                var helpText = GS.FText(help, "Chu", 0, 0, 420, 40, 21, true, Color.white, TextAlignmentOptions.Bottom, GS.NavyOutline,
                                        "Gặp sự cố khi đăng nhập?");
                helpText.fontStyle |= FontStyles.Underline;
                helpText.raycastTarget = true;
                s.helpButton = help.gameObject.AddComponent<Button>();
                s.helpButton.targetGraphic = helpText;
                s.helpLink = help.gameObject;

                // Dải mất mạng (24, 24) cao 52.
                var strip = SB.Hug(safe, "DaiMatMang", 24, 24, 52, new Vector2(0f, 1f),
                    Bake("LgOffline52", 64, 52, Slice.Horizontal, RR(0, 0, 64, 52, 26, Solid("#14284A", 0.92f), Solid("#F25C5C"), 3)),
                    24, 24, 0, 0, 10);
                SB.HIcon(strip, "Icon", LK.Icon("wifiOff", 2.6f), 26).color = Hex("#FF9C9C");
                SB.HText(strip, "Chu", "Không có mạng. Kiểm tra Wi-Fi hoặc dữ liệu di động.", 21, true, Color.white, null);
                strip.gameObject.SetActive(false);
                s.offlineStrip = strip.gameObject;

                // Thông báo nhanh: dùng lại SettingsToast của pop-up Cài đặt.
                s.toast = root.gameObject.AddComponent<SettingsToast>();
                SettingsPopupBuilder.BuildToast(root, s.toast);

                root.gameObject.SetActive(false);
                return s;
            }
        }

        // ============================================================
        //  MÀN
        // ============================================================

        private static T View<T>(RectTransform panel, string name, float spacing, bool hasBack, out RectTransform col) where T : LoginView
        {
            col = LK.Column(panel, name, spacing);
            var v = col.gameObject.AddComponent<T>();
            v.hasBack = hasBack;
            return v;
        }

        private static TextMeshProUGUI Label(RectTransform col, string text)
            => LK.Text(col, "Nhan", text, 22, true, LK.Ink, 26, TextAlignmentOptions.BottomLeft);

        /// <summary>5.1 Chọn cách đăng nhập — các phần cách 13.</summary>
        private static LoginHubView BuildHub(RectTransform panel)
        {
            var v = View<LoginHubView>(panel, "Man_ChonCach", 13, false, out var col);
            var title = LK.Title(col, "ĐĂNG NHẬP", 52, 60);

            // Dải vàng phiên hết hạn.
            var banner = LK.Fixed(col, "DaiVang", 56);
            Place(banner, Bake("LgBanner", 48, 48, Slice.Full, RR(0, 0, 48, 48, 20, Solid("#FFF4D6"), Solid("#F0B429"), 2)), "Bg");
            v.bannerText = GS.FText(banner, "Chu", 20, 0, ContentW - 40, 56, 21, true, Hex("#7A4A00"), TextAlignmentOptions.Center, null, "");
            v.banner = banner.gameObject;

            v.appleRow = Provider(col, "Apple", "Tiếp tục với Apple", V("#3A3A3C", "#111111"), "#000000", "#000000", Color.white,
                                  LK.Logo("Logo_Apple_White.png"), 26, 15, 30, 36, false, out v.appleButton, out v.appleLabel).gameObject;
            Provider(col, "Google", "Tiếp tục với Google", V("#FFFFFF", "#F1F4F8"), "#C9D3DE", "#AEBBCA", LK.Navy,
                     LK.Logo("Logo_Google.png"), 22, 14, 38, 38, false, out v.googleButton, out v.googleLabel);
            Provider(col, "Facebook", "Tiếp tục với Facebook", V("#3D8EF7", "#1877F2"), "#0F5BC4", "#0F5BC4", Color.white,
                     LK.Logo("Logo_Facebook.png"), 20, 13, 40, 40, true, out v.facebookButton, out v.facebookLabel);

            // "hoặc" giữa hai vạch 2 #DCE5EF.
            var or = LK.Fixed(col, "Hoac", 28);
            var orHl = or.gameObject.AddComponent<HorizontalLayoutGroup>();
            orHl.spacing = 16;
            orHl.childAlignment = TextAnchor.MiddleCenter;
            orHl.childControlWidth = orHl.childControlHeight = true;
            orHl.childForceExpandWidth = false;
            orHl.childForceExpandHeight = false;
            for (int i = 0; i < 2; i++)
            {
                if (i == 1) SB.HText(or, "Chu", "hoặc", 20, true, LK.Muted, null);
                var line = SB.HBox(or, "Vach" + (i + 1), 10, 2);
                line.GetComponent<LayoutElement>().flexibleWidth = 1f;
                var img = line.gameObject.AddComponent<Image>();
                img.color = Hex("#DCE5EF");
                img.raycastTarget = false;
            }

            var email = LK.Action(col, "NutEmail", "Blue", "ĐĂNG NHẬP BẰNG EMAIL");
            email.label.fontSize = 30;
            v.emailButton = email.button;
            v.registerLink = LK.TextLinkRow(col, "DangKy", "Chưa có tài khoản?", "Đăng ký bằng email", 22, 34);

            var guest = LK.Fixed(col, "NutChoiNgay", 68);
            var gbg = Place(guest, SettingsPopupBuilder.Btn("LgBtnGuest68", "#F4F7FA", "#DCE4EC", "#C9D3DE", "#8FA4BC", 68, 24, 6), "Bg", raycast: true);
            v.guestButton = guest.gameObject.AddComponent<Button>();
            v.guestButton.targetGraphic = gbg;
            v.guestLabel = GS.FText(guest, "Chu", 0, 0, ContentW, 68, 26, true, Color.white, TextAlignmentOptions.Center, GS.NavyOutline, "CHƠI NGAY");
            LK.StretchRT(v.guestLabel.rectTransform);

            v.hideOnKeyboard = new[] { title.gameObject };
            return v;
        }

        /// <summary>Nút nhà cung cấp cao 72 bo 24 viền 3 độ dày 6, chữ 28 đậm căn giữa, logo ở mép trái.</summary>
        private static RectTransform Provider(RectTransform col, string name, string label, Grad fill, string border, string shadow, Color ink,
                                              Sprite logo, float lx, float ly, float lw, float lh, bool whiteDisc,
                                              out Button button, out TextMeshProUGUI text)
        {
            var box = LK.Fixed(col, "Nut" + name, 72);
            var bg = Place(box, Bake("LgProv" + name, 64, 72, Slice.Horizontal,
                SettingsPopupBuilder.Raised(RR(0, 0, 64, 72, 24, fill, Solid(border), 3), shadow, 1f, 6)), "Bg", raycast: true);
            button = box.gameObject.AddComponent<Button>();
            button.targetGraphic = bg;
            if (whiteDisc)
            {
                // Facebook: logo 40 trên vòng tròn trắng Ø44 ở (18, 11).
                var disc = GS.Box(box, "VongTrang", 18, 11, 44, 44);
                Place(disc, Bake("LgDisc44", 44, 44, Slice.None, Circle(0, 0, 44, Solid("#FFFFFF"))), "Bg");
                GS.IconImage(disc, "Logo", 2, 2, 40, 40, logo);
            }
            else GS.IconImage(box, "Logo", lx, ly, lw, lh, logo);
            text = GS.FText(box, "Chu", 0, 0, ContentW, 72, 28, true, ink, TextAlignmentOptions.Center, null, label);
            text.enableWordWrapping = false;
            LK.StretchRT(text.rectTransform);
            return box;
        }

        /// <summary>5.2 Đăng nhập Email — cách 14.</summary>
        private static EmailLoginView BuildEmail(RectTransform panel)
        {
            var v = View<EmailLoginView>(panel, "Man_Email", 14, true, out var col);
            var title = LK.Title(col, "ĐĂNG NHẬP", 50, 68, 80);
            Label(col, "Email");
            v.emailBox = LK.Field(col, "OEmail", "ten@gmail.com", type: TMP_InputField.ContentType.EmailAddress);

            // Hàng "Mật khẩu" ··· "Quên mật khẩu?"
            var row = LK.Fixed(col, "HangMatKhau", 30);
            GS.FText(row, "Nhan", 0, 0, 300, 30, 22, true, LK.Ink, TextAlignmentOptions.BottomLeft, null, "Mật khẩu");
            var forgot = GS.Box(row, "QuenMatKhau", ContentW - 220, 0, 220, 30);
            var ft = GS.FText(forgot, "Chu", 0, 0, 220, 30, 21, true, LK.LinkBlue, TextAlignmentOptions.BottomRight, null, "Quên mật khẩu?");
            ft.fontStyle |= FontStyles.Underline;
            ft.raycastTarget = true;
            v.forgotLink = forgot.gameObject.AddComponent<Button>();
            v.forgotLink.targetGraphic = ft;

            v.password = LK.Password(col, "OMatKhau");
            v.message = LK.Message(col);
            v.loginButton = LK.Action(col, "NutDangNhap", "Green", "ĐĂNG NHẬP");
            v.loginButton.SetDim(true);
            var reg = LK.TextLinkRow(col, "DangKy", "Chưa có tài khoản?", "Đăng ký", 22, 34);
            v.registerLink = reg;
            v.hideOnKeyboard = new[] { title.gameObject, reg.transform.parent.gameObject };
            return v;
        }

        /// <summary>5.3 Đăng ký — cách 14.</summary>
        private static RegisterView BuildRegister(RectTransform panel)
        {
            var v = View<RegisterView>(panel, "Man_DangKy", 14, true, out var col);
            var title = LK.Title(col, "ĐĂNG KÝ", 50, 68, 80);
            Label(col, "Email");
            v.emailBox = LK.Field(col, "OEmail", "ten@gmail.com", type: TMP_InputField.ContentType.EmailAddress);
            Label(col, "Mật khẩu");
            v.password = LK.Password(col, "OMatKhau");
            v.checks = LK.Checks(col);

            // Dòng báo + link "Đăng nhập bằng email này".
            var msgRow = LK.CenterRow(col, "DongBao", 34, 6);
            v.message = SB.HText(msgRow, "Chu", "", 21, true, MessageColors.Error, null);
            v.useEmailLink = LK.Link(msgRow, "Link", "Đăng nhập bằng email này", 21);
            v.useEmailLink.gameObject.SetActive(false);

            v.createButton = LK.Action(col, "NutTao", "Green", "TẠO TÀI KHOẢN");
            v.createButton.SetDim(true);
            var login = LK.TextLinkRow(col, "DangNhap", "Đã có tài khoản?", "Đăng nhập", 22, 34);
            v.loginLink = login;
            v.hideOnKeyboard = new[] { title.gameObject, login.transform.parent.gameObject };
            return v;
        }

        /// <summary>
        /// Xác minh email bằng link (Firebase) — căn giữa, cách 16: tiêu đề, vòng thư, "Mở thư gửi tới … và bấm link",
        /// dòng báo, TÔI ĐÃ XÁC MINH, Gửi lại thư, "Không thấy thư? … · Đổi email".
        /// </summary>
        private static VerifyView BuildVerify(RectTransform panel)
        {
            var v = View<VerifyView>(panel, "Man_XacMinh", 16, true, out var col);
            var title = LK.Title(col, "XÁC MINH EMAIL", 50, 62, 80);
            var circleRow = LK.CenterRow(col, "VongThu", 92, 0);
            var circle = SB.HBox(circleRow, "Vong", 92, 92);
            var ci = circle.gameObject.AddComponent<Image>();
            Apply(ci, LK.IconCircle(92, 6));
            ci.color = Hex("#5BBAF7");
            ci.raycastTarget = false;
            GS.IconImage(circle, "Hinh", 22, 22, 48, 48, LK.Icon("mail", 2.4f));

            v.description = LK.Text(col, "MoTa", "Mở thư gửi tới …\nvà bấm link xác minh, rồi quay lại đây.", 23, false, LK.Ink, 70,
                                    TextAlignmentOptions.Center, true);
            v.description.lineSpacing = -18f;
            v.message = LK.Message(col);
            v.verifyButton = LK.Action(col, "NutXacMinh", "Green", "TÔI ĐÃ XÁC MINH");
            v.resend = LK.Resend(col, 21, LK.Ink);
            var spam = LK.TextLinkRow(col, "ThuRac", "Không thấy thư? Xem cả mục Thư rác (Spam). ·", "Đổi email", 20, 28, LK.Muted);
            v.changeEmailLink = spam;
            v.hideOnKeyboard = new[] { title.gameObject, circleRow.gameObject };
            return v;
        }

        /// <summary>Quên mật khẩu 1 bước (Firebase gửi link) — cách 14: tiêu đề, mô tả, Email, dòng báo, GỬI LINK.</summary>
        private static ForgotView BuildForgot(RectTransform panel)
        {
            var v = View<ForgotView>(panel, "Man_QuenMatKhau", 14, true, out var col);
            var title = LK.Title(col, "QUÊN MẬT KHẨU", 50, 68, 80);
            var desc = LK.Text(col, "MoTa", "Nhập email bạn dùng để đăng ký. Coinpybara sẽ gửi link để bạn đặt mật khẩu mới.", 22, false, LK.Ink, 66,
                               TextAlignmentOptions.Center, true);
            desc.lineSpacing = -18f;
            Label(col, "Email");
            v.emailBox = LK.Field(col, "OEmail", "ten@gmail.com", type: TMP_InputField.ContentType.EmailAddress);
            v.message = LK.Message(col);
            v.sendButton = LK.Action(col, "NutGuiLink", "Blue", "GỬI LINK");
            v.sendButton.SetDim(true);
            v.hideOnKeyboard = new[] { title.gameObject, desc.gameObject };
            return v;
        }

        /// <summary>5.6 Đặt tên lần đầu — cách 16.</summary>
        private static ProfileView BuildProfile(RectTransform panel)
        {
            var v = View<ProfileView>(panel, "Man_DatTen", 16, false, out var col);
            var title = LK.Title(col, "CHÀO MỪNG!", 52, 60);

            // Pill trắng cao 44: ✓ xanh + "Đã đăng nhập bằng…".
            var pillRow = LK.CenterRow(col, "DongDangNhap", 44, 0);
            var pill = SB.Hug(pillRow, "Pill", 0, 0, 44, new Vector2(0.5f, 1f),
                Bake("LgPill44", 56, 44, Slice.Horizontal, RR(0, 0, 56, 44, 22, Solid("#FFFFFF"), Solid("#C9D8E8"), 2)), 20, 20, 0, 0, 8, fit: false);
            SB.HIcon(pill, "Tich", LK.Icon("check", 3f), 22).color = Hex("#2F9C6C");
            v.providerText = SB.HText(pill, "Chu", "Tài khoản khách · chỉ lưu trên máy này", 19, true, LK.Ink, null);

            // Ảnh đại diện Ø112 viền 5 trắng + cột chữ.
            var who = LK.Fixed(col, "HangAnh", 112);
            var avatar = GS.Box(who, "AnhDaiDien", 0, 0, 112, 112);
            var mask = avatar.gameObject.AddComponent<Image>();
            Apply(mask, Bake("LgCircle112", 112, 112, Slice.None, Circle(0, 0, 112, Solid("#FFE3C2"))));
            mask.raycastTarget = false;
            avatar.gameObject.AddComponent<Mask>().showMaskGraphic = true;
            var face = UIKit.LoadSprite(MainMenuBuilder.MenuSpriteDir + "Icon_Character.png")
                       ?? AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/Avatars/Avatar_0.png");
            GS.IconImage(avatar, "Anh", 0, 0, 112, 112, face);
            Place(GS.Box(who, "Vien", 0, 0, 112, 112), Bake("LgRing112", 112, 112, Slice.None, Circle(0, 0, 112, null, Solid("#FFFFFF"), 5)), "Bg");
            GS.FText(who, "Nhan", 134, 8, ContentW - 134, 40, 28, true, LK.Navy, TextAlignmentOptions.MidlineLeft, null, "Đặt tên cho bạn");
            var desc = GS.FText(who, "MoTa", 134, 48, ContentW - 134, 60, 20, false, LK.Muted, TextAlignmentOptions.TopLeft, null,
                                "Tên hiện ở hồ sơ, màn hình chính và trong ván. Đổi lại được trong Cài đặt.");
            desc.lineSpacing = -22f;

            // Ô tên (cao 76, bo 24, chữ 32, đếm n/12) + nút xúc xắc vuông 76.
            var nameRow = LK.Fixed(col, "HangTen", 76);
            var nameBox = GS.Box(nameRow, "OTen", 0, 0, ContentW - 90, 76);
            v.nameBox = LK.FieldIn(nameBox, "Tên của bạn", 92, 76, 24, 32, TMP_InputField.ContentType.Standard);
            v.counter = GS.FText(nameBox, "Dem", ContentW - 90 - 22 - 80, 0, 80, 76, 22, true, LK.Faint, TextAlignmentOptions.MidlineRight, null, "0/12");
            v.counter.enableWordWrapping = false;
            var dice = GS.Box(nameRow, "NutXucXac", ContentW - 76, 0, 76, 76);
            var dbg = Place(dice, Bake("LgDice76", 76, 76, Slice.None,
                SettingsPopupBuilder.Raised(RR(0, 0, 76, 76, 24, V("#9ED8FF", "#5BBAF7", "#3A9BE0"), Solid("#2A6FA8"), 4), "#2A6FA8", 1f, 6)), "Bg", raycast: true);
            GS.IconImage(dice, "Icon", 19, 19, 38, 38, LK.Icon("dice", 2.4f));
            v.diceButton = dice.gameObject.AddComponent<Button>();
            v.diceButton.targetGraphic = dbg;

            // Dòng gợi ý: [✓] + chữ.
            var hintRow = LK.CenterRow(col, "DongGoiY", 34, 6);
            var check = SB.HIcon(hintRow, "Tich", LK.Icon("check", 3f), 22);
            check.color = Hex("#2F9C6C");
            v.hintCheck = check.gameObject;
            v.hint = SB.HText(hintRow, "Chu", NameRules.HintEmpty, 21, true, MessageColors.Neutral, null);
            check.gameObject.SetActive(false);

            // Ô tích 44 + "Tôi đồng ý với Điều khoản dịch vụ và Chính sách bảo mật".
            var agree = LK.CenterRow(col, "DongY", 44, 14);
            var boxRt = SB.HBox(agree, "OTich", 44, 44);
            var on = Bake("LgAgree_On", 44, 44, Slice.None, RR(0, 0, 44, 44, 12, Solid("#4FC896"), Solid("#2F9C6C"), 3));
            var off = Bake("LgAgree_Off", 44, 44, Slice.None, RR(0, 0, 44, 44, 12, Solid("#FFFFFF"), Solid("#A9BCD0"), 3));
            v.agreeBox = boxRt.gameObject.AddComponent<Image>();
            Apply(v.agreeBox, off);
            v.agreeOn = on.sprite;
            v.agreeOff = off.sprite;
            v.agreeButton = boxRt.gameObject.AddComponent<Button>();
            v.agreeButton.targetGraphic = v.agreeBox;
            v.agreeCheck = GS.IconImage(boxRt, "Tich", 9, 9, 26, 26, LK.Icon("check", 3.6f)).gameObject;
            v.agreeCheck.SetActive(false);
            var words = SB.HGroup(agree, "Chu", 6);
            SB.HText(words, "A", "Tôi đồng ý với", 21, false, LK.Ink, null);
            v.termsLink = LK.Link(words, "DieuKhoan", "Điều khoản dịch vụ", 21);
            SB.HText(words, "B", "và", 21, false, LK.Ink, null);
            v.privacyLink = LK.Link(words, "BaoMat", "Chính sách bảo mật", 21);

            v.startButton = LK.Action(col, "NutBatDau", "Green", "BẮT ĐẦU CHƠI");
            v.startButton.SetDim(true);
            var sw = LK.TextLinkRow(col, "DungTaiKhoanKhac", null, "Dùng tài khoản khác", 21, 30);
            v.switchLink = sw;

            v.hideOnKeyboard = new[] { title.gameObject, pillRow.gameObject, who.gameObject, agree.gameObject, sw.transform.parent.gameObject };
            return v;
        }
    }
}
