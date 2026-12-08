using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Coinpybara.UI;
using static Coinpybara.EditorTools.FigmaSkin;
using GS = Coinpybara.EditorTools.GameplaySkin;
using SB = Coinpybara.EditorTools.ShopBuilder;
using LK = Coinpybara.EditorTools.LoginKit;

namespace Coinpybara.EditorTools
{
    /// <summary>
    /// Prefab hộp báo dùng chung (HANDOFF Đăng nhập mục 4.4 + 6) — menu Coinpybara ▸ Dựng hộp báo.
    /// Assets/Resources/UI/NoticeDialog.prefab: Canvas riêng (sort 900, co giãn như Canvas gốc), nền tối 55%,
    /// panel kem rộng 760 lề 34 / 44 / 44 bo 40: vòng icon Ø92, tiêu đề 44, nội dung 24, hàng nút (76, rộng ≥ 260, cách 28).
    /// Màn Đăng nhập, màn hình chính và ván đấu tự tạo một bản từ Resources khi cần. Chạy trước Dựng màn Loading + Đăng nhập.
    /// </summary>
    internal static class NoticeDialogBuilder
    {
        private const string Who = "NoticeDialogBuilder";
        internal const string PrefabPath = "Assets/Resources/" + NoticeDialog.ResourcePath + ".prefab";
        internal const string OutDir = "Assets/Sprites/UI/Login/Generated";

        [MenuItem("Coinpybara/Dựng hộp báo", false, 27)]
        private static void BuildMenu()
        {
            if (Build() != null)
                Debug.Log($"<color=#FFB347>[{Who}] Xong.</color> Prefab {PrefabPath} (mất mạng, bảo trì, cập nhật, bị khoá, máy khác, " +
                          "tài khoản khách, nhắc liên kết, xoá thư).");
            if (BuildWaitCover() != null)
                Debug.Log($"<color=#FFB347>[{Who}] Xong.</color> Prefab {WaitPath} (lớp phủ chờ máy chủ: mờ + vòng xoay, chặn bấm).");
        }

        internal const string WaitPath = "Assets/Resources/" + WaitCover.ResourcePath + ".prefab";

        /// <summary>
        /// Lớp phủ chờ máy chủ (user chốt 04/12/2026): Canvas riêng sort 890 (dưới hộp báo 900); nền #0A142E 35% chặn bấm +
        /// vòng xoay trắng Ø120 giữa màn. WaitCover bật lớp chặn bấm ngay, hiện mờ + vòng xoay sau 0,4 s.
        /// </summary>
        internal static WaitCover BuildWaitCover()
        {
            using (Output(OutDir))
            {
                Directory.CreateDirectory(Path.GetDirectoryName(WaitPath));
                var go = new GameObject("WaitCover", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
                var canvas = go.GetComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder = WaitCover.SortOrder;
                canvas.additionalShaderChannels = AdditionalCanvasShaderChannels.TexCoord1 | AdditionalCanvasShaderChannels.Normal | AdditionalCanvasShaderChannels.Tangent;
                var sc = go.GetComponent<CanvasScaler>();
                sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                sc.referenceResolution = new Vector2(1920, 1080);
                sc.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
                sc.matchWidthOrHeight = 0.5f;
                var w = go.AddComponent<WaitCover>();
                var host = SB.Stretch((RectTransform)go.transform, "Phu");
                w.root = host.gameObject;
                w.group = host.gameObject.AddComponent<CanvasGroup>();
                var dim = GS.Dim(host, "PhuMo", Hex("#0A142E", 0.35f));
                dim.raycastTarget = true;
                var box = GS.Box(host, "Khung", 0, 0, 120, 120);
                box.anchorMin = box.anchorMax = box.pivot = new Vector2(0.5f, 0.5f);
                box.anchoredPosition = Vector2.zero;
                OnlineKit.Spinner(box, "VongXoay", 0, 0, 120, 4f, "#FFFFFF", 1.1f);
                host.gameObject.SetActive(false);

                var saved = PrefabUtility.SaveAsPrefabAsset(go, WaitPath);
                Object.DestroyImmediate(go);
                AssetDatabase.SaveAssets();
                return saved != null ? saved.GetComponent<WaitCover>() : null;
            }
        }

        internal static bool Exists => AssetDatabase.LoadAssetAtPath<NoticeDialog>(PrefabPath) != null;

        internal static NoticeDialog Build()
        {
            using (Output(OutDir))
            {
                Directory.CreateDirectory(Path.GetDirectoryName(PrefabPath));
                var go = new GameObject("NoticeDialog", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
                var canvas = go.GetComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder = NoticeDialog.SortOrder;
                canvas.additionalShaderChannels = AdditionalCanvasShaderChannels.TexCoord1 | AdditionalCanvasShaderChannels.Normal | AdditionalCanvasShaderChannels.Tangent;
                var sc = go.GetComponent<CanvasScaler>();
                sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                sc.referenceResolution = new Vector2(1920, 1080);
                sc.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
                sc.matchWidthOrHeight = 0.5f;
                var d = go.AddComponent<NoticeDialog>();
                BuildContent((RectTransform)go.transform, d);

                var saved = PrefabUtility.SaveAsPrefabAsset(go, PrefabPath);
                Object.DestroyImmediate(go);
                AssetDatabase.SaveAssets();
                return saved != null ? saved.GetComponent<NoticeDialog>() : null;
            }
        }

        private static void BuildContent(RectTransform root, NoticeDialog d)
        {
            var host = SB.Stretch(root, "Hop");
            d.root = host.gameObject;
            GS.Dim(host, "PhuToi", Hex("#0A142E", 0.55f));

            // Panel giữa màn, cao theo nội dung.
            var panel = GS.Box(host, "Panel", 0, 0, 760, 400);
            panel.anchorMin = panel.anchorMax = panel.pivot = new Vector2(0.5f, 0.5f);
            panel.anchoredPosition = Vector2.zero;
            d.panel = panel;
            var vl = panel.gameObject.AddComponent<VerticalLayoutGroup>();
            vl.padding = new RectOffset(44, 44, 34, 44);
            vl.spacing = 16;
            vl.childAlignment = TextAnchor.UpperCenter;
            vl.childControlWidth = vl.childControlHeight = true;
            vl.childForceExpandWidth = true;
            vl.childForceExpandHeight = false;
            panel.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            LK.Background(panel, LK.Panel40(), raycast: true);

            // Vòng icon Ø92, icon trắng 46.
            var circleRow = LK.CenterRow(panel, "VongIcon", 92, 0);
            var circle = SB.HBox(circleRow, "Vong", 92, 92);
            d.iconCircle = circle.gameObject.AddComponent<Image>();
            Apply(d.iconCircle, LK.IconCircle(92, 6));
            d.iconCircle.raycastTarget = false;
            string[] keys = { "wifiOff", "wrench", "download", "lock", "devices", "user", "cloud" };
            for (int i = 0; i < keys.Length; i++) d.icons[i] = LK.Icon(keys[i], 2.4f);
            d.iconGlyph = GS.IconImage(circle, "Hinh", 23, 23, 46, 46, d.icons[0]);

            d.title = LK.Text(panel, "TieuDe", "MẤT KẾT NỐI", 44, true, Color.white, 58, TextAlignmentOptions.Center, true, GS.NavyOutline);
            // Nội dung nhiều dòng: cao theo chữ (bỏ chiều cao cố định của LK.Text).
            d.body = SB.HText(panel, "NoiDung", "Vui lòng kiểm tra kết nối mạng rồi thử lại.", 24, false, LK.Ink, null);
            d.body.alignment = TextAlignmentOptions.Top;
            d.body.enableWordWrapping = true;
            d.body.lineSpacing = -20f;   // Baloo 1,6 em → gần 1,4 của mockup

            // Hàng nút: cách 28, thêm 8 phía trên (margin-top 8).
            var row = LK.CenterRow(panel, "HangNut", 84, 28);
            row.GetComponent<HorizontalLayoutGroup>().padding = new RectOffset(0, 0, 8, 0);
            var skins = new[] { LK.Mid("Blue"), LK.Mid("Green"), LK.Mid("Gray"), LK.Mid("Red") };
            for (int i = 0; i < 4; i++) d.buttonSprites[i] = skins[i].sprite;
            for (int i = 0; i < 2; i++)
            {
                var hug = SB.Hug(row, "Nut" + (i + 1), 0, 0, 76, new Vector2(0.5f, 1f), skins[0], 26, 26, 0, 0, 0, fit: false);
                hug.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.MiddleCenter;
                var le = hug.GetComponent<LayoutElement>();
                le.minWidth = 260f;
                d.buttonLabels[i] = SB.HText(hug, "Chu", "THỬ LẠI", 28, true, Color.white, GS.NavyOutline);
                d.buttons[i] = SettingsPopupBuilder.HugButton(hug);
                d.buttonBackgrounds[i] = hug.GetChild(0).GetComponent<Image>();
            }

            // Thông báo nhanh của hộp (Vẫn chưa có mạng) — pill navy viền vàng ở đầu màn hình.
            // Neo mép trên-giữa của canvas (như thông báo của Cài đặt) — khung 1920×1080 giữa màn bị cắt mất mép trên ở máy 20:9.
            var pill = GS.Box(root, "Pill", 0, 24, 780, 64);
            pill.anchorMin = pill.anchorMax = new Vector2(0.5f, 1f);
            pill.pivot = new Vector2(0.5f, 1f);
            pill.anchoredPosition = new Vector2(0f, -24f);
            Place(pill, Bake("LgToast", 76, 76, Slice.Full, RR(0, 0, 76, 76, 32, Solid("#14284A", 0.95f), Solid("#FFD54A"), 3)), "Bg");
            d.toastText = GS.FText(pill, "Chu", 28, 0, 724, 64, 24, true, Color.white, TextAlignmentOptions.Center, null, "");
            d.toastPill = pill.gameObject;
            pill.gameObject.SetActive(false);

            host.gameObject.SetActive(false);
        }
    }
}
