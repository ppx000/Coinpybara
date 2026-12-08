using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Coinpybara.EditorTools
{
    /// <summary>
    /// Bộ hàm dựng UI dùng chung cho các builder chế độ Hướng dẫn và màn hình chính.
    /// Dựng object thường (không qua Undo) — dùng để dựng prefab hoặc scene mới rồi lưu lại.
    /// Gọi bằng <c>using static Coinpybara.EditorTools.UIKit;</c>.
    /// </summary>
    internal static class UIKit
    {
        internal const string FontPath = "Assets/Fonts/Coinpybara SDF.asset";

        internal static readonly Color ColInk    = new Color(0.949f, 0.918f, 0.855f);
        internal static readonly Color ColGold   = new Color(0.910f, 0.769f, 0.353f);
        internal static readonly Color ColDark   = new Color(0.071f, 0.063f, 0.043f, 0.95f);
        internal static readonly Color ColBtnInk = new Color(0.15f, 0.12f, 0.06f);
        internal static readonly Color ColGray   = new Color(0.42f, 0.40f, 0.36f);
        internal static readonly Color ColHint   = new Color(1.00f, 0.47f, 0.38f);

        /// <summary>Font tiếng Việt do CanvasBuilder tạo. Chưa có thì trả null (dùng font mặc định của TMP).</summary>
        internal static TMP_FontAsset LoadFont(string who)
        {
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
            if (font == null) Debug.LogWarning($"[{who}] Không thấy {FontPath} — chữ dùng font mặc định, dấu có thể lỗi. " +
                                               "Chạy Coinpybara ▸ Dựng Canvas UI một lần để tạo font.");
            return font;
        }

        /// <summary>Canvas Screen Space Overlay 1920×1080, co giãn theo màn hình như Canvas ván đấu.</summary>
        internal static RectTransform MakeCanvasRoot(string name, int sortingOrder)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Canvas),
                                    typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortingOrder;
            var sc = go.GetComponent<CanvasScaler>();
            sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            sc.referenceResolution = new Vector2(1920, 1080);
            sc.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            sc.matchWidthOrHeight = 0.5f;
            return (RectTransform)go.transform;
        }

        // ---------- Khung 9-slice (cùng bộ ảnh và border với CanvasBuilder, xem Phụ lục 15) ----------

        internal const string FrameDir = "Assets/Sprites/UI/Frames/";
        internal const float PanelPPU = 1.5f, PillPPU = 2.3f, ButtonPPU = 1.7f;

        /// <summary>Nạp khung 9-slice, tự đặt import setting nếu chưa đúng. Không có file thì trả null.</summary>
        internal static Sprite LoadFrame(string file, Vector4 border, string who) => LoadFrameAt(FrameDir + file, border, who);

        /// <summary>Như <see cref="LoadFrame"/> nhưng nhận đường dẫn đầy đủ.</summary>
        internal static Sprite LoadFrameAt(string path, Vector4 border, string who)
        {
            var ti = AssetImporter.GetAtPath(path) as TextureImporter;
            if (ti == null)
            {
                Debug.LogWarning($"[{who}] Không thấy {path} — phần này dùng ô màu phẳng.");
                return null;
            }
            if (ti.textureType != TextureImporterType.Sprite || ti.spriteBorder != border || ti.mipmapEnabled
                || ti.textureCompression != UiCompression(ti))
            {
                ti.textureCompression = UiCompression(ti);
                ti.textureType = TextureImporterType.Sprite;
                ti.spriteImportMode = SpriteImportMode.Single;
                ti.alphaIsTransparency = true;
                ti.mipmapEnabled = false;
                ti.spriteBorder = border;
                ti.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        internal static Sprite FramePanel(string who) => LoadFrame("Frame_Panel.png", new Vector4(60, 60, 60, 68), who);
        internal static Sprite FramePill(string who)  => LoadFrame("Frame_Pill.png",  new Vector4(54, 50, 54, 50), who);
        internal static Sprite ButtonGold(string who) => LoadFrame("Button_Gold.png", new Vector4(48, 52, 48, 52), who);
        internal static Sprite ButtonGray(string who) => LoadFrame("Button_Gray.png", new Vector4(48, 52, 48, 52), who);

        /// <summary>
        /// Nạp khung 9-slice có lề trong suốt quanh hình: cắt bỏ lề bằng sprite rect, để khung nhìn thấy
        /// khít đúng bằng ô. <paramref name="border"/> và <paramref name="margin"/> là (trái, dưới, phải, trên)
        /// đo trên ảnh gốc; border tính từ mép ảnh nên sau khi cắt còn border − margin.
        /// Không có file thì trả null.
        /// </summary>
        internal static Sprite LoadCroppedFrame(string path, Vector4 border, Vector4 margin, string who)
        {
            var ti = AssetImporter.GetAtPath(path) as TextureImporter;
            if (ti == null)
            {
                Debug.LogWarning($"[{who}] Không thấy {path} — phần này dùng ô màu phẳng.");
                return null;
            }

            ti.GetSourceTextureWidthAndHeight(out int w, out int h);
            string name = Path.GetFileNameWithoutExtension(path);
            var meta = new SpriteMetaData
            {
                name = name,
                rect = new Rect(margin.x, margin.y, w - margin.x - margin.z, h - margin.y - margin.w),
                border = border - margin,
                alignment = (int)SpriteAlignment.Center,
                pivot = new Vector2(0.5f, 0.5f),
            };

            var current = ti.spritesheet;
            bool same = ti.textureType == TextureImporterType.Sprite && ti.spriteImportMode == SpriteImportMode.Multiple
                        && !ti.mipmapEnabled && current.Length == 1
                        && current[0].rect == meta.rect && current[0].border == meta.border
                        && ti.textureCompression == UiCompression(ti);
            if (!same)
            {
                ti.textureCompression = UiCompression(ti);
                ti.textureType = TextureImporterType.Sprite;
                ti.spriteImportMode = SpriteImportMode.Multiple;
                ti.alphaIsTransparency = true;
                ti.mipmapEnabled = false;
                ti.spritesheet = new[] { meta };
                ti.SaveAndReimport();
            }
            foreach (var a in AssetDatabase.LoadAllAssetsAtPath(path))
                if (a is Sprite s) return s;
            return null;
        }

        /// <summary>
        /// Ảnh UI để không nén: nén làm vỡ mép bo góc và dải màu chuyển sắc thành từng khối. Ảnh lớn (hình nền)
        /// thì nén chất lượng cao cho nhẹ bộ nhớ.
        /// </summary>
        private static TextureImporterCompression UiCompression(TextureImporter ti)
        {
            ti.GetSourceTextureWidthAndHeight(out int w, out int h);
            return Mathf.Max(w, h) > 1024 ? TextureImporterCompression.CompressedHQ : TextureImporterCompression.Uncompressed;
        }

        /// <summary>Gắn khung 9-slice vào Image (màu về trắng để giữ nguyên màu khung). Không có sprite thì giữ ô màu phẳng.</summary>
        internal static bool Skin(Image img, Sprite frame, float ppu)
        {
            if (frame == null) return false;
            img.sprite = frame;
            img.type = Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = ppu;
            img.color = Color.white;
            return true;
        }

        /// <summary>
        /// Nạp ảnh PNG thường (icon, hình nền) làm Sprite, tự đặt import setting. Không có file thì trả null
        /// để builder dùng phương án thay thế — bỏ ảnh vào sau rồi chạy lại menu là ảnh hiện lên.
        /// </summary>
        internal static Sprite LoadSprite(string path)
        {
            var ti = AssetImporter.GetAtPath(path) as TextureImporter;
            if (ti == null) return null;
            if (ti.textureType != TextureImporterType.Sprite || ti.mipmapEnabled || !ti.alphaIsTransparency
                || ti.textureCompression != UiCompression(ti))
            {
                ti.textureCompression = UiCompression(ti);
                ti.textureType = TextureImporterType.Sprite;
                ti.spriteImportMode = SpriteImportMode.Single;
                ti.alphaIsTransparency = true;
                ti.mipmapEnabled = false;
                ti.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        /// <summary>
        /// Nạp ảnh export nguyên khung (nút, pill — hiển thị Simple, không 9-slice): Sprite Mode Single, border 0.
        /// Khác <see cref="LoadSprite"/> ở chỗ đặt lại cả ảnh đang là Multiple (từng nạp bằng
        /// <see cref="LoadCroppedFrame"/>), nếu không Unity vẫn cắt ảnh mới theo sprite rect cũ.
        /// Không có file thì báo lỗi và trả null.
        /// </summary>
        internal static Sprite LoadWholeSprite(string path, string who) => LoadWholeSprite(path, who, Vector4.zero);

        /// <param name="border">Viền 9-slice (trái, dưới, phải, trên) — vd chỉ trái/phải để viên dài kéo ngang được mà giữ
        /// nguyên hai đầu bo tròn và chiều cao gốc. Vector4.zero = ảnh nguyên khung.</param>
        internal static Sprite LoadWholeSprite(string path, string who, Vector4 border)
        {
            var ti = AssetImporter.GetAtPath(path) as TextureImporter;
            if (ti == null)
            {
                Debug.LogError($"[{who}] Không thấy {path}.");
                return null;
            }
            if (ti.textureType != TextureImporterType.Sprite || ti.spriteImportMode != SpriteImportMode.Single
                || ti.spriteBorder != border || ti.mipmapEnabled || !ti.alphaIsTransparency
                || ti.textureCompression != UiCompression(ti))
            {
                ti.textureCompression = UiCompression(ti);
                ti.textureType = TextureImporterType.Sprite;
                ti.spriteImportMode = SpriteImportMode.Single;
                ti.spritesheet = new SpriteMetaData[0];
                ti.spriteBorder = border;
                ti.alphaIsTransparency = true;
                ti.mipmapEnabled = false;
                ti.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        internal static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }

        internal static RectTransform Stretch(RectTransform parent, string name)
        {
            var rt = MakeRect(parent, name, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            return rt;
        }

        /// <summary>Mảnh nền tối / khung: neo giữa Canvas, pivot góc dưới-trái — TutorialOverlay đặt bằng toạ độ.</summary>
        internal static Image Piece(RectTransform parent, string name, Color color, bool raycast)
        {
            var img = Img(parent, name, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, color);
            img.rectTransform.pivot = Vector2.zero;
            img.raycastTarget = raycast;
            return img;
        }

        /// <summary>
        /// Gom <paramref name="count"/> con của <paramref name="parent"/> tính từ vị trí <paramref name="first"/>
        /// (count &lt; 0 = tới hết) vào khung "SafeArea" co theo vùng an toàn (tránh tai thỏ). Khung đứng đúng chỗ
        /// các con cũ nên thứ tự vẽ giữ nguyên. Nền / lớp phủ tối phải nằm NGOÀI khoảng gom để còn phủ kín màn hình.
        /// Có Undo (CanvasBuilder dựng trong scene đang mở, Ctrl+Z được).
        /// </summary>
        internal static RectTransform WrapInSafeArea(RectTransform parent, int first = 0, int count = -1)
        {
            int end = count < 0 ? parent.childCount : Mathf.Min(parent.childCount, first + count);
            var moving = new System.Collections.Generic.List<Transform>();
            for (int i = first; i < end; i++) moving.Add(parent.GetChild(i));

            var safe = Stretch(parent, "SafeArea");
            Undo.RegisterCreatedObjectUndo(safe.gameObject, "Tạo SafeArea");
            safe.SetSiblingIndex(first);
            safe.gameObject.AddComponent<Coinpybara.UI.SafeAreaFitter>();
            // Lúc dựng khung trùng khít cha → giữ nguyên toạ độ local của từng con.
            foreach (var t in moving) Undo.SetTransformParent(t, safe, false, "Gom vào SafeArea");
            return safe;
        }

        /// <summary>
        /// Bù độ tối cho lớp phủ (user chốt 29/11/2026). Mockup (CSS) trộn màu theo sRGB, dự án dùng Linear: cùng độ đục
        /// thì lớp phủ tối trông nhạt hơn hẳn (rgba navy 0,64 chỉ tối như ~0,38). Đổi độ đục mockup <c>a</c> thành
        /// <c>1 − (1 − a)^2,2</c> để nền phía sau tối đi đúng như mockup. Chỉ áp cho lớp phủ TỐI và trong suốt (màu gần đen,
        /// 0 &lt; a &lt; 1); ảnh nền / lớp phủ sáng giữ nguyên.
        /// </summary>
        internal static Color DarkOverlay(Color c)
        {
            if (PlayerSettings.colorSpace != ColorSpace.Linear || c.a <= 0f || c.a >= 1f || c.maxColorComponent > 0.3f) return c;
            c.a = 1f - Mathf.Pow(1f - c.a, 2.2f);
            return c;
        }

        internal static Image FullDim(RectTransform parent, Color color)
        {
            var img = Stretch(parent, "Dim").gameObject.AddComponent<Image>();
            img.color = DarkOverlay(color);
            img.raycastTarget = true;
            return img;
        }

        internal static RectTransform MakeRect(RectTransform parent, string name, Vector2 aMin, Vector2 aMax,
                                          Vector2 pivot, Vector2 pos, Vector2 size)
        {
            var g = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)g.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = aMin; rt.anchorMax = aMax; rt.pivot = pivot;
            rt.anchoredPosition = pos; rt.sizeDelta = size;
            return rt;
        }

        internal static Image Img(RectTransform parent, string name, Vector2 anchor, Vector2 pos, Vector2 size, Color color)
        {
            var rt = MakeRect(parent, name, anchor, anchor, new Vector2(0.5f, 0.5f), pos, size);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = color;
            return img;
        }

        internal static TextMeshProUGUI Txt(RectTransform parent, string name, Vector2 anchor, Vector2 pos, Vector2 size,
                                           float fontSize, FontStyles style, Color color, TextAlignmentOptions align,
                                           TMP_FontAsset font, Vector2? pivot = null)
        {
            var rt = MakeRect(parent, name, anchor, anchor, pivot ?? new Vector2(0.5f, 0.5f), pos, size);
            var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
            if (font != null) t.font = font;
            t.fontSize = fontSize;
            t.fontStyle = style;
            t.color = color;
            t.alignment = align;
            t.enableWordWrapping = true;
            t.raycastTarget = false;
            t.text = name;
            return t;
        }

        /// <summary>
        /// Nới VÙNG BẤM của nút nhỏ (user duyệt 06/12/2026, nhóm G7): thêm con "VungBam" Image trong suốt (alpha 0, raycastTarget)
        /// căn giữa nút; hình cũ và hiệu ứng bấm giữ nguyên (targetGraphic không đổi, sự kiện chạm nổi lên Button cha).
        /// <paramref name="padX"/> &gt; 0: bề ngang bám theo nút + padX mỗi bên (link chữ co giãn); bằng 0: ô vuông cỡ max(nút, <paramref name="minSize"/>).
        /// </summary>
        internal static RectTransform PadHitArea(Button b, float minSize = 48f, float padX = 0f)
        {
            var host = (RectTransform)b.transform;
            var go = new GameObject("VungBam", typeof(RectTransform), typeof(Image));
            var rt = (RectTransform)go.transform;
            rt.SetParent(host, false);
            if (padX > 0f)
            {
                rt.anchorMin = new Vector2(0f, 0.5f);
                rt.anchorMax = new Vector2(1f, 0.5f);
                rt.sizeDelta = new Vector2(2f * padX, Mathf.Max(minSize, host.rect.height));
            }
            else
            {
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.sizeDelta = new Vector2(Mathf.Max(minSize, host.rect.width), Mathf.Max(minSize, host.rect.height));
            }
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            var img = go.GetComponent<Image>();
            img.color = new Color(1f, 1f, 1f, 0f);
            img.raycastTarget = true;
            return rt;
        }

        internal static Button Btn(RectTransform parent, string name, string label, Color bg, Color fg,
                                  TMP_FontAsset font, out TextMeshProUGUI labelText)
        {
            var img = Img(parent, name, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(240, 68), bg);
            var btn = img.gameObject.AddComponent<Button>();
            btn.targetGraphic = img;
            labelText = Txt(img.rectTransform, name + "Text", new Vector2(0.5f, 0.5f), Vector2.zero,
                            new Vector2(280, 50), 28, FontStyles.Bold, fg, TextAlignmentOptions.Center, font);
            labelText.text = label;
            return btn;
        }
    }
}
