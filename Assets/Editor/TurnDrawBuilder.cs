using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Coinpybara.UI;
using static Coinpybara.EditorTools.FigmaSkin;
using static Coinpybara.EditorTools.OnlineKit;
using GS = Coinpybara.EditorTools.GameplaySkin;
using SB = Coinpybara.EditorTools.ShopBuilder;
using SP = Coinpybara.EditorTools.SettingsPopupBuilder;

namespace Coinpybara.EditorTools
{
    /// <summary>
    /// Menu Coinpybara ▸ Dựng pop-up Bốc thẻ — prefab Assets/Resources/Online/TurnDrawPopup.prefab
    /// (Docs/HANDOFF_Coinpybara_BocTheChonLuot.md mục 4, mockup Docs/boc-the-mockup/). Toạ độ theo khung 2145×965.
    /// Chỉ dựng pop-up này; hình nướng vào Assets/Sprites/UI/Online/Generated (OnDraw*). Cần font (Đặt font chữ).
    /// </summary>
    internal static class TurnDrawBuilder
    {
        private const string Who = "TurnDrawBuilder";
        private const string PrefabPath = OnlineBuilder.PrefabDir + "/TurnDrawPopup.prefab";
        private const string BackPath = "Assets/Resources/CardsRounded/BACK_Normal.png";
        private const int Sort = 630;   // trên HUD ván online (620), dưới Hồ sơ (650)

        // Mục 4: khối căn giữa dọc — tiêu đề (76 × 1,05) · 24 · thanh 18 · 50 · thẻ 416 · 22 · ô tên 66.
        private const float TitleH = 76f * 1.05f, BarH = 18f, BarW = 560f, CardW = 250f, CardH = 416f, PillH = 66f;
        private const float BlockH = TitleH + 24f + BarH + 50f + CardH + 22f + PillH;
        private const float Top = (H - BlockH) * 0.5f;
        private const float BarY = Top + TitleH + 24f, CardsY = BarY + BarH + 50f;

        [MenuItem("Coinpybara/Dựng pop-up Bốc thẻ", false, 15)]
        private static void Build()
        {
            if (GS.Font == null)
            {
                Debug.LogError($"[{Who}] Thiếu font {UIKit.FontPath} — chạy Coinpybara ▸ Công cụ lẻ ▸ Đặt font chữ trước.");
                return;
            }
            var back = AssetDatabase.LoadAssetAtPath<Sprite>(BackPath);
            if (back == null)
            {
                Debug.LogError($"[{Who}] Không thấy Sprite {BackPath} (lưng thẻ thường).");
                return;
            }
            UIKit.EnsureFolder(OnlineBuilder.PrefabDir);
            using (Output(OnlineKit.OutDir)) BuildPopup(back);
            AssetDatabase.SaveAssets();
            Debug.Log($"<color=#FFB347>[{Who}] Xong.</color> {PrefabPath}");
        }

        private static void BuildPopup(Sprite back)
        {
            var root = CanvasRoot("TurnDrawPopup", Sort);
            var popup = root.gameObject.AddComponent<TurnDrawPopup>();

            // Lớp tối rgba(10,20,46,0.64) phủ cả màn, chặn chạm xuống bàn.
            var dim = Dim(root, 0.64f, out _, false);
            popup.dimGroup = dim.gameObject.AddComponent<CanvasGroup>();

            var block = Frame(root, "Khoi");
            popup.block = block;
            popup.blockGroup = block.gameObject.AddComponent<CanvasGroup>();

            // Tiêu đề: Baloo 2 76 đậm 800, trắng viền navy 7, cách chữ 1.
            popup.title = Centered(block, "TieuDe", 0, Top + TitleH * 0.5f, W, 76, true, White, "BỐC THẺ CHỌN LƯỢT", outline: true);
            popup.title.characterSpacing = 100f / 76f;

            // Thanh thời gian 560×18 bo 9, rãnh trắng 22%; phần còn lại gradient ngang, co dần.
            var track = GS.Box(block, "ThanhThoiGian", (W - BarW) * 0.5f, BarY, BarW, BarH);
            Place(track, Bake("OnDrawTrack", 30, BarH, Slice.Horizontal, RR(0, 0, 30, BarH, 9, Solid("#FFFFFF", 0.22f))), "Ranh");
            var fill = GS.Box(track, "ConLai", 0, 0, BarW, BarH);
            var fillImg = Place(fill, Bake("OnDrawFill", 30, BarH, Slice.Horizontal, RR(0, 0, 30, BarH, 9, Solid("#FFFFFF"))), "Nen");
            popup.barGradient = fillImg.gameObject.AddComponent<HorizontalGradient>();
            popup.barGradient.left = Hex("#FFD54A");
            popup.barGradient.right = Hex("#FF9F2E");
            popup.barFill = fill;
            popup.bar = track.gameObject;
            popup.barWidth = BarW;

            var skins = new Skins(back);
            popup.cards = new TurnDrawCardView[4];
            for (int i = 0; i < 4; i++) popup.cards[i] = BuildCard(block, i, skins);
            popup.cardWidth = CardW;
            popup.cardGap = 60f;

            SavePrefab<TurnDrawPopup>(root.gameObject, PrefabPath);
        }

        /// <summary>Các hình nướng dùng chung cho 4 cột thẻ.</summary>
        private sealed class Skins
        {
            public readonly Sprite back;
            public readonly Baked backShadow, ring, glow, face, faceMine, faceWin, faceDim, faceMineDim;
            public readonly Baked badge, pillMine, pillOther, freePill;

            public Skins(Sprite back)
            {
                this.back = back;
                backShadow = Bake("OnDrawBackShadow", CardW, CardH, Slice.None, RR(0, 0, CardW, CardH, 22, Solid("#0A142E", 0.5f)));
                // box-shadow 0 0 0 7px → viền 7 ngoài thẻ, bo 22 + 7. Trắng, nhuộm màu lúc chạy.
                ring = Bake("OnDrawRing", CardW + 14, CardH + 14, Slice.None,
                            RR(0, 0, CardW + 14, CardH + 14, 29, Solid("#FFFFFF", 0f), Solid("#FFFFFF"), 7));
                // Quầng vàng của thẻ số 1: 0 0 60px 16px rgba(255,213,74,.7) (nằm dưới mặt số, mặt che phần giữa).
                glow = Bake("OnDrawGlow", CardW, CardH, Slice.None,
                            RR(0, 0, CardW, CardH, 22, Solid("#FFD54A"), null, 0, Align.Inside, Drop("#FFD54A", 0.7f, 0, 0, 60, 16)));
                face = Face("OnDrawFace", "#FFFFFF", 0f);
                faceMine = Face("OnDrawFaceMine", "#FFB547", 0f);
                faceWin = Face("OnDrawFaceWin", "#FFD54A", 0f);
                faceDim = Face("OnDrawFaceDim", "#FFFFFF", 0.5f);
                faceMineDim = Face("OnDrawFaceMineDim", "#FFB547", 0.5f);

                // ĐI TRƯỚC: viên #FFE27A → #FFC21A, viền 4 + độ dày 5 #C98400, bo 22.
                badge = Bake("OnDrawBadge", 56, 61, Slice.Horizontal,
                             SP.Raised(RR(0, 0, 56, 61, 22, V("#FFE27A", "#FFC21A"), Solid("#C98400"), 4), "#C98400", 1f, 5));
                // Ô tên đã chọn: cao 66, bo 33, viền 3, độ dày 0 5 0 rgba(10,20,46,.4).
                pillMine = Bake("OnDrawPillMine", 78, PillH, Slice.Horizontal,
                                SP.Raised(RR(0, 0, 78, PillH, 33, V("#FFD27A", 0f, "#FF9F2E", 0.55f, "#F28A12", 1f), Solid("#C96A0C"), 3), "#0A142E", 0.4f, 5));
                pillOther = Bake("OnDrawPillOther", 78, PillH, Slice.Horizontal,
                                 SP.Raised(RR(0, 0, 78, PillH, 33, V("#24477A", "#1E3A5F"), Solid("#6EC6FF"), 3), "#0A142E", 0.4f, 5));
                freePill = DashedPill("OnDrawFreePill", 230, PillH, 3, Hex("#FFFFFF", 0.45f));
            }

            /// <summary>
            /// Mặt số: gradient dọc #FFFFFF → #FFF4DE (60%) → #FFE7BD, viền 6, bo 22, bóng đặc 0 10 0 rgba(10,20,46,.5).
            /// <paramref name="gray"/> &gt; 0 = bản giảm bão hoà (thẻ bị mờ khi có kết quả).
            /// </summary>
            private static Baked Face(string name, string border, float gray)
            {
                string C(string hex) => gray > 0f ? MixGray(hex, gray) : hex;
                return Bake(name, CardW, CardH, Slice.None,
                            RR(0, 0, CardW, CardH, 22, V(C("#FFFFFF"), 0f, C("#FFF4DE"), 0.6f, C("#FFE7BD"), 1f), Solid(C(border)), 6,
                               Align.Inside, Drop(C("#0A142E"), 0.5f, 0, 10, 0)));
            }
        }

        private static TurnDrawCardView BuildCard(RectTransform block, int index, Skins s)
        {
            // Cột: thẻ 250×416 + 22 + ô tên 66. Neo giữa-trên; TurnDrawPopup đặt x theo số thẻ.
            var col = GS.Box(block, $"The{index + 1}", 0, CardsY, CardW, CardH + 22f + PillH);
            col.anchorMin = col.anchorMax = col.pivot = new Vector2(0.5f, 1f);
            col.anchoredPosition = new Vector2(-405f + index * 310f, -CardsY);
            var v = col.gameObject.AddComponent<TurnDrawCardView>();

            // Thân thẻ (nhô lên khi có người chọn).
            var lift = GS.Box(col, "Than", 0, 0, CardW, CardH);
            v.lift = lift;
            v.ring = GS.IconImage(lift, "Vien", -7, -7, CardW + 14, CardH + 14, s.ring.sprite);
            v.ring.preserveAspect = false;

            var body = GS.Box(lift, "Khoi", 0, 0, CardW, CardH);
            v.bodyGroup = body.gameObject.AddComponent<CanvasGroup>();
            var flip = Centre(GS.Box(body, "Lat", 0, 0, CardW, CardH));
            v.flip = flip;

            // Mặt lưng (lưng thẻ đang diện thay lúc chạy) + bóng đặc 0 10 0.
            var backRoot = GS.Box(flip, "MatLung", 0, 0, CardW, CardH);
            GS.IconImage(backRoot, "Bong", 0, 10, CardW, CardH, s.backShadow.sprite).preserveAspect = false;
            v.backImage = GS.IconImage(backRoot, "Anh", 0, 0, CardW, CardH, s.back);
            v.backImage.preserveAspect = false;
            v.backImage.raycastTarget = true;
            v.back = backRoot.gameObject;

            // Mặt số (xoay sẵn 180° như CSS rotateY(180deg) + backface-visibility).
            var faceRoot = Centre(GS.Box(flip, "MatSo", 0, 0, CardW, CardH));
            faceRoot.localRotation = Quaternion.Euler(0f, 180f, 0f);
            var glowHost = GS.Box(faceRoot, "QuangSang", 0, 0, CardW, CardH);
            Place(glowHost, s.glow, "Anh");
            v.glow = glowHost.gameObject;
            var faceHost = GS.Box(faceRoot, "Nen", 0, 0, CardW, CardH);
            v.faceImage = Place(faceHost, s.face, "Anh");
            v.faceDim = Place(faceHost, s.faceDim, "Mo");
            v.faceDim.color = new Color(1f, 1f, 1f, 0f);
            v.faceNormal = s.face.sprite;
            v.faceMine = s.faceMine.sprite;
            v.faceWin = s.faceWin.sprite;
            v.faceNormalDim = s.faceDim.sprite;
            v.faceMineDim = s.faceMineDim.sprite;
            // Số nhỏ 44 đậm navy: góc trên trái (cách 20, 10) và góc dưới phải xoay 180°.
            v.cornerTop = Text(faceRoot, "SoGocTren", 20, 10, 110, 72, 44, true, Navy, TextAlignmentOptions.MidlineLeft, "1");
            v.cornerBottom = Text(faceRoot, "SoGocDuoi", CardW - 20 - 110, CardH - 10 - 72, 110, 72, 44, true, Navy, TextAlignmentOptions.MidlineLeft, "1");
            var cb = Centre(v.cornerBottom.rectTransform);
            cb.localRotation = Quaternion.Euler(0f, 0f, 180f);
            // Số giữa 220 đậm #FF9F2E viền navy 12.
            float bigH = Mathf.Ceil(220f * 1.7f);
            v.bigNumber = GS.FText(faceRoot, "SoGiua", -40, (CardH - bigH) * 0.5f, CardW + 80, bigH, 220, true, Hex("#FF9F2E"),
                                   TextAlignmentOptions.Center, GS.NavyOutlineThin, "1");
            v.bigNumber.enableWordWrapping = false;
            v.bigNumber.overflowMode = TextOverflowModes.Overflow;
            foreach (var t in new[] { v.cornerTop, v.cornerBottom })
            {
                t.enableWordWrapping = false;
                t.overflowMode = TextOverflowModes.Overflow;
            }
            v.face = faceRoot.gameObject;

            var btn = lift.gameObject.AddComponent<Button>();
            btn.targetGraphic = v.backImage;
            btn.transition = Selectable.Transition.None;
            v.button = btn;

            // Nhãn ĐI TRƯỚC đè mép trên thẻ (top −34), chữ 28 đậm navy, đệm 4 × 26.
            var badge = SB.Hug(col, "DiTruoc", CardW * 0.5f, -34, 61, new Vector2(0.5f, 1f), s.badge, 30, 30, 0, 0, 0);
            SB.HText(badge, "Chu", "ĐI TRƯỚC", 28, true, Navy, null);
            v.badge = badge.gameObject.AddComponent<CanvasGroup>();

            // Ô tên: chưa ai chọn — viên 230×66 viền đứt 3 trắng 45%, chữ 24 đậm 700 trắng 75%.
            float pillY = CardH + 22f;
            var free = GS.Box(col, "ChuaAiChon", (CardW - 230f) * 0.5f, pillY, 230, PillH);
            Place(free, s.freePill, "Nen");
            Text(free, "Chu", 0, (PillH - 41f) * 0.5f, 230, 41, 24, false, Hex("#FFFFFF", 0.75f), TextAlignmentOptions.Center, "Chưa ai chọn")
                .enableWordWrapping = false;
            v.freePill = free.gameObject;

            // Đã có người chọn: avatar tròn 54 viền trắng 3 + tên 26 đậm trắng; đệm trái 6 phải 22 (cộng viền 3).
            var picked = SB.Hug(col, "DaChon", CardW * 0.5f, pillY, PillH, new Vector2(0.5f, 1f), s.pillMine, 9, 25, 0, 0, 10);
            v.pillMine = picked.Find("Bg").gameObject;
            var other = Place(picked, s.pillOther, "NenKhac");
            other.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            other.transform.SetSiblingIndex(1);
            v.pillOther = other.gameObject;
            var av = SB.HBox(picked, "Avatar", 60, 60);
            var ringImg = GS.IconImage(av, "Vong", 0, 0, 60, 60, Disc(60));
            ringImg.preserveAspect = false;
            var disc = GS.IconImage(av, "Dia", 3, 3, 54, 54, Disc(54));
            disc.preserveAspect = false;
            disc.color = Hex("#F5EFE8");
            disc.gameObject.AddComponent<Mask>().showMaskGraphic = true;
            v.avatar = GS.IconImage(disc.rectTransform, "Anh", 0, 0, 54, 54, null);
            v.nameText = SB.HText(picked, "Ten", "Capy Cam", 26, true, White, null);
            v.pickedPill = picked.gameObject.AddComponent<CanvasGroup>();
            picked.gameObject.SetActive(false);
            badge.gameObject.SetActive(false);
            return v;
        }

        /// <summary>Đổi pivot sang giữa, giữ nguyên chỗ (để xoay / phóng quanh tâm).</summary>
        private static RectTransform Centre(RectTransform rt)
        {
            var size = rt.sizeDelta;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition += new Vector2(size.x * 0.5f, -size.y * 0.5f);
            return rt;
        }

        /// <summary>
        /// Viên bo tròn hai đầu viền nét đứt (CSS border dashed) <paramref name="w"/>×<paramref name="h"/>, viền
        /// <paramref name="stroke"/> — nét 3 phần, hở 2 phần như OnlineKit.DashedRing. Không tô bên trong.
        /// </summary>
        private static Baked DashedPill(string name, float w, float h, float stroke, Color color)
        {
            int tw = Mathf.CeilToInt(w * Scale), th = Mathf.CeilToInt(h * Scale);
            float r = th * 0.5f, band = stroke * Scale;
            float c0 = r, c1 = tw - r, straight = c1 - c0, mid = r - band * 0.5f;
            float per = 2f * straight + 2f * Mathf.PI * mid;
            float dash = stroke * 3f * Scale, gap = stroke * 2f * Scale;
            int count = Mathf.Max(4, Mathf.RoundToInt(per / (dash + gap)));
            float period = per / count, on = period * dash / (dash + gap);
            string key = System.FormattableString.Invariant($"dashpill|{w}|{h}|{stroke}|{ColorUtility.ToHtmlStringRGBA(color)}");
            return BakePixels(name, tw, th, key, (x, y) =>
            {
                float px = x + 0.5f, py = y + 0.5f;
                float inside, s;
                if (px < c0 || px > c1)
                {
                    bool left = px < c0;
                    var v = new Vector2(px - (left ? c0 : c1), py - r);
                    inside = r - v.magnitude;
                    // Cung phải: từ trên xuống theo chiều kim đồng hồ; cung trái: từ dưới lên.
                    float phi = left ? Mathf.Atan2(-v.x, v.y) : Mathf.Atan2(v.x, -v.y);
                    if (phi < 0f) phi += 2f * Mathf.PI;
                    s = left ? 2f * straight + Mathf.PI * mid + phi * mid : straight + phi * mid;
                }
                else
                {
                    inside = r - Mathf.Abs(py - r);
                    s = py < r ? px - c0 : straight + Mathf.PI * mid + (c1 - px);
                }
                float outer = Mathf.Clamp01(inside + 0.5f);
                float inner = Mathf.Clamp01(inside - band + 0.5f);
                float ring = outer - inner;
                if (ring <= 0f) return new Color(0, 0, 0, 0);
                float m = Mathf.Repeat(s, period);
                float cov = Mathf.Clamp01(Mathf.Min(m, on - m) + 0.5f);
                return new Color(color.r, color.g, color.b, color.a * ring * cov);
            });
        }
    }
}
