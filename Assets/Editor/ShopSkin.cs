using UnityEngine;
using static Coinpybara.EditorTools.FigmaSkin;

namespace Coinpybara.EditorTools
{
    /// <summary>
    /// Bộ hình của Cửa hàng theo Figma "Nguyễn Bảo Phú" ▸ trang "Coinpybara Shop UI" (bàn giao 11/11/2026).
    /// Mọi màu, bán kính, viền, bóng chép từ get_design_context của từng node (ghi tên layer trong chú thích).
    /// Gọi trong <c>using (FigmaSkin.Output(ShopSkin.OutDir))</c> để ảnh ra thư mục của Cửa hàng.
    ///
    /// Tiết kiệm bộ nhớ: khung to (panel, thẻ) vẽ cỡ nhỏ rồi 9-slice; nền ảnh có gradient dọc chỉ cắt ngang
    /// (Image phải cao đúng số đã vẽ); quầng sáng trong thẻ là một ảnh tròn trắng dùng chung, kéo giãn.
    /// </summary>
    internal static class ShopSkin
    {
        internal const string OutDir = "Assets/Sprites/UI/Shop/Generated";

        // ============================================================
        //  BẢNG MÀU
        // ============================================================

        /// <summary>Bộ màu nút / nhãn: gradient 3 điểm (0, 50%, 100%), viền, bóng trong đáy, bóng cứng.</summary>
        internal sealed class Pal
        {
            public string a, b, c, stroke, inset, hard;
            public float strokeA, insetA;
            public Grad Fill => V(a, b, c);
        }

        private static Pal P(string a, string b, string c, string stroke, float strokeA, string inset, float insetA, string hard)
            => new Pal { a = a, b = b, c = c, stroke = stroke, strokeA = strokeA, inset = inset, insetA = insetA, hard = hard };

        // Nút MUA, ruy băng, TRANG BỊ NGAY: #ffe36a → #ffb12e → #f08a12, viền rgba(194,94,0,.55)
        internal static readonly Pal Orange     = P("#FFE36A", "#FFB12E", "#F08A12", "#C25E00", 0.55f, "#C25E00", 0.35f, "#C25E00");
        // Tab Active, Shop/Giá Quýt: #ffc24a → #ff9f2e → #f08a12
        internal static readonly Pal OrangeSoft = P("#FFC24A", "#FF9F2E", "#F08A12", "#C25E00", 0.55f, "#C25E00", 0.35f, "#C25E00");
        // Nút NHẬN, Nút nạp (+): #c4f5df → #7ee0b5 → #4fc896
        internal static readonly Pal Green      = P("#C4F5DF", "#7EE0B5", "#4FC896", "#2F9C6C", 0.55f, "#2F9C6C", 0.35f, "#2F9C6C");
        // Giá kiểu thiếu tiền (Short): #a9b9cc, viền rgba(143,164,188,.55)
        internal static readonly Pal Gray       = P("#A9B9CC", "#A9B9CC", "#A9B9CC", "#8FA4BC", 0.55f, "#8FA4BC", 0.35f, "#8FA4BC");
        // Nút HUỶ, ĐỂ SAU: #fff → #f3f7fb → #e1e9f2
        internal static readonly Pal White      = P("#FFFFFF", "#F3F7FB", "#E1E9F2", "#8FA4BC", 0.55f, "#8FA4BC", 0.35f, "#8FA4BC");
        // Nút RUNG CÂY: #d6c0ff → #b58cff → #8c5bea
        internal static readonly Pal Purple     = P("#D6C0FF", "#B58CFF", "#8C5BEA", "#6B44C2", 0.55f, "#6B44C2", 0.35f, "#6B44C2");
        // Nút quay lại: #3a6aa3 → #24477a → #1e3a5f, viền rgba(15,36,64,.6)
        internal static readonly Pal Navy       = P("#3A6AA3", "#24477A", "#1E3A5F", "#0F2440", 0.6f, "#0F2440", 0.35f, "#0F2440");
        // Nút đóng (×): #ffc2ce → #ff8fa3 → #f06a84
        internal static readonly Pal Pink       = P("#FFC2CE", "#FF8FA3", "#F06A84", "#C2405E", 0.5f, "#C2405E", 0.3f, "#C2405E");
        // Tab Default: #fff → #fff8ec → #ffefd6, viền rgba(143,164,188,.55), bóng #a9b9cc
        internal static readonly Pal TabDefault = P("#FFFFFF", "#FFF8EC", "#FFEFD6", "#8FA4BC", 0.55f, "#A9B9CC", 0.35f, "#A9B9CC");
        // Ô số dư header: #24477a → #1e3a5f, viền rgba(20,38,63,.5)
        internal static readonly Pal Currency   = P("#24477A", "#21405C", "#1E3A5F", "#14263F", 0.5f, "#14263F", 0.3f, "#14263F");
        // Panel kem (Xem trước, Quà mỗi ngày, popup, thẻ): #fff → #fff9ef → #f5efe8, viền rgba(169,188,208,.5)
        internal static readonly Pal Cream      = P("#FFFFFF", "#FFF9EF", "#F5EFE8", "#A9BCD0", 0.5f, "#A9BCD0", 0.3f, "#A9BCD0");
        // Banner Bumblebara: #ffe680 → #ffc93c → #ffae2e, viền rgba(168,133,40,.5)
        internal static readonly Pal Banner     = P("#FFE680", "#FFC93C", "#FFAE2E", "#A88528", 0.5f, "#A88528", 0.3f, "#A88528");
        // Nút RUNG 1 LẦN: #a8e4ff → #5bbaf7 → #2f8fe0, viền rgba(31,111,181,.55)
        internal static readonly Pal Blue       = P("#A8E4FF", "#5BBAF7", "#2F8FE0", "#1F6FB5", 0.55f, "#1F6FB5", 0.35f, "#1F6FB5");
        // Tab popup Rung Cây đang chọn: #ffe680 → #ffd54a → #f2b92e, viền rgba(185,133,0,.5)
        internal static readonly Pal TabOn      = P("#FFE680", "#FFD54A", "#F2B92E", "#B98500", 0.5f, "#B98500", 0.3f, "#B98500");
        // Tab popup không chọn: #fff → #f3f7fb → #e1e9f2, viền rgba(143,164,188,.5)
        internal static readonly Pal TabOff     = P("#FFFFFF", "#F3F7FB", "#E1E9F2", "#8FA4BC", 0.5f, "#8FA4BC", 0.3f, "#8FA4BC");
        // Nhãn gói Ngọc: LẦN ĐẦU ×2 (hồng), LỢI NHẤT (xanh lá); PHỔ BIẾN dùng RarityTag[3]
        internal static readonly Pal TagPink    = P("#FFC1CC", "#FF8FA3", "#D17586", "#A85E6C", 0.6f, "#A85E6C", 0f, "#A85E6C");
        internal static readonly Pal TagGreen   = P("#B8EED6", "#7EE0B5", "#67B894", "#539477", 0.6f, "#539477", 0f, "#539477");

        /// <summary>
        /// Nhãn / sân khấu theo độ hiếm. Figma chỉ có nhãn HIẾM (xanh) ở panel xem trước; ba mức còn lại lấy
        /// bộ màu có sẵn trong file: THƯỜNG = xanh bạc hà (ĐÃ TRANG BỊ), SỬ THI = tím (Huyền Bí),
        /// HUYỀN THOẠI = vàng (−20%).
        /// </summary>
        internal static readonly Pal[] RarityTag =
        {
            P("#C4F5DF", "#7EE0B5", "#4FC896", "#539477", 0.6f, "#539477", 0f, "#539477"),
            P("#AFE0FF", "#6EC6FF", "#5AA2D1", "#4983A8", 0.6f, "#4983A8", 0f, "#4983A8"),
            P("#D6C0FF", "#B58CFF", "#9473D1", "#775CA8", 0.6f, "#775CA8", 0f, "#775CA8"),
            P("#FFE89B", "#FFD54A", "#D1AF3D", "#A88D31", 0.6f, "#A88D31", 0f, "#A88D31"),
        };

        /// <summary>Nền ảnh thẻ theo độ hiếm (Figma "Nền ảnh": linear-gradient 180°).</summary>
        private static readonly string[][] PicGrad =
        {
            new[] { "#C4F5DF", "#7EE0B5" },
            new[] { "#BDE6FF", "#6EC6FF" },
            new[] { "#DCCBFF", "#B58CFF" },
            new[] { "#FFE680", "#FFB02E" },
        };

        internal static readonly string[] RarityName = { "Common", "Rare", "Epic", "Legendary" };

        // ============================================================
        //  BÓNG
        // ============================================================

        /// <summary>Bóng nút: bóng cứng màu đậm (0, hardY, 0) + bóng mềm navy (0, softY, softBlur) + 2 bóng trong.</summary>
        private static Fx[] Raised(Pal p, float hardY, float softY, float softBlur, float softA)
            => new[]
            {
                Drop(p.hard, 1f, 0, hardY, 0),
                Drop("#0F2440", softA, 0, softY, softBlur),
                Inner(p.inset, p.insetA, 0, -5, 2),
                Inner("#FFFFFF", 0.6f, 0, 4, 1),
            };

        /// <summary>Nhãn nhỏ: bóng cứng 3px + viền sáng trên (inset 0 3 1 trắng .6).</summary>
        private static Fx[] Chip(string hard, float topA = 0.6f, float hardY = 3f)
            => new[] { Drop(hard, 1f, 0, hardY, 0), Inner("#FFFFFF", topA, 0, 3, 1) };

        // ============================================================
        //  NÚT
        // ============================================================

        /// <summary>Nút / viên cao h, bo r, cắt ngang (rộng tuỳ ý, cao đúng h).</summary>
        internal static Baked Button(string name, Pal p, float h, float r, float hardY, float softY, float softBlur, float softA)
        {
            float w = r * 2f + 12f;
            return Bake(name, w, h, Slice.Horizontal,
                        RR(0, 0, w, h, r, p.Fill, Solid(p.stroke, p.strokeA), 2, Align.Inside, Raised(p, hardY, softY, softBlur, softA)));
        }

        /// <summary>Nút quay lại 84×84 bo 26 + mũi tên (icon 40, path M25 8.33 L13.33 20 L25 31.67, nét 5.33 trắng).</summary>
        internal static Baked BackButton()
            => Bake("BackButton", 84, 84, Slice.None,
                    RR(0, 0, 84, 84, 26, Navy.Fill, Solid(Navy.stroke, Navy.strokeA), 2, Align.Inside, Raised(Navy, 7, 13, 14, 0.22f)),
                    Lines(5.3333f, Solid("#FFFFFF"), Pts(22, 22, 25f, 8.3333f, 13.3333f, 20f, 25f, 31.6667f)));

        /// <summary>Nút nạp (+) tròn cỡ d (Figma 50; header dùng 42 — user thấy 50 hơi to, 23/11) + dấu cộng navy (icon 26/50, nét 4.33/50).</summary>
        internal static Baked PlusButton(float d = 50f)
        {
            float k = d / 50f, o = 12f * k;
            return Bake(d == 50f ? "PlusButton" : $"PlusButton_{d}", d, d, Slice.None,
                        RR(0, 0, d, d, d * 0.5f, Green.Fill, Solid(Green.stroke, 0.6f), 2, Align.Inside, Raised(Green, 4 * k, 10 * k, 14 * k, 0.22f)),
                        Lines(4.3333f * k, Solid("#1E3A5F"),
                              Pts(o, o, 13f * k, 5.4167f * k, 13f * k, 20.5833f * k), Pts(o, o, 5.4167f * k, 13f * k, 20.5833f * k, 13f * k)));
        }
        /// <summary>
        /// Dấu cộng trắng trơn cỡ d, không nền tròn (user chốt 06/12/2026: nền xanh ở nút nạp trông lạc quẻ) — trắng để nổi trên viên Ngọc navy.
        /// Tâm nét = o + 17 phải bằng d/2 (25k): o = 8k. Trước 08/12 là 4k → dấu lệch lên-trái 4k so với hộp.
        /// </summary>
        internal static Baked PlusGlyph(float d = 50f)
        {
            float k = d / 50f, o = 8f * k;
            return Bake($"PlusGlyph_{d}", d, d, Slice.None,
                        Lines(5.5f * k, Solid("#FFFFFF"),
                              Pts(o, o, 17f * k, 7f * k, 17f * k, 27f * k), Pts(o, o, 7f * k, 17f * k, 27f * k, 17f * k)));
        }


        /// <summary>Nút đóng (×) hồng 72×72 bo 36 (Popup xác nhận ▸ Nút đóng, icon 30 nét 5 trắng).</summary>
        internal static Baked CloseButton()
            => Bake("CloseButton", 72, 72, Slice.None,
                    RR(0, 0, 72, 72, 36, Pink.Fill, Solid(Pink.stroke, Pink.strokeA), 2, Align.Inside, Raised(Pink, 5, 11, 14, 0.2f)),
                    Lines(5f, Solid("#FFFFFF"), Pts(21, 21, 7.5f, 7.5f, 22.5f, 22.5f), Pts(21, 21, 22.5f, 7.5f, 7.5f, 22.5f)));

        /// <summary>Dấu tích navy 20×20 (ĐÃ TRANG BỊ, dòng mô tả banner): path M4.17 10.42 L7.92 14.17 L15.83 5.83, nét 3.33.</summary>
        internal static Baked Check()
            => Bake("Check", 20, 20, Slice.None,
                    Lines(3.3333f, Solid("#1E3A5F"), Pts(0, 0, 4.1667f, 10.4167f, 7.9167f, 14.1667f, 15.8333f, 5.8333f)));

        /// <summary>Huy hiệu tích xanh 34×34 trước mỗi dòng mô tả banner.</summary>
        internal static Baked CheckBadge()
            => Bake("CheckBadge", 34, 34, Slice.None,
                    RR(0, 0, 34, 34, 17, Solid("#7EE0B5"), Solid("#539477", 0.6f), 2, Align.Inside, Chip("#539477", 0.55f)),
                    Lines(3.3333f, Solid("#1E3A5F"), Pts(7, 7, 4.1667f, 10.4167f, 7.9167f, 14.1667f, 15.8333f, 5.8333f)));

        private static Vector2[] Pts(float ox, float oy, params float[] xy)
        {
            var p = new Vector2[xy.Length / 2];
            for (int i = 0; i < p.Length; i++) p[i] = new Vector2(ox + xy[i * 2], oy + xy[i * 2 + 1]);
            return p;
        }

        // ============================================================
        //  HEADER + TAB
        // ============================================================

        /// <summary>Ô số dư (Quýt / Ngọc) cao 68 bo 40.</summary>
        internal static Baked CurrencyPill() => Button("CurrencyPill", Currency, 68, 34, 6, 12, 14, 0.2f);

        internal static Baked Tab(bool active)
            => active ? Button("Tab_Active", OrangeSoft, 112, 28, 7, 13, 14, 0.22f)
                      : Button("Tab_Default", TabDefault, 112, 28, 7, 13, 14, 0.22f);

        // ============================================================
        //  VIÊN GIÁ + NHÃN
        // ============================================================

        /// <summary>Shop/Giá Quýt cao 52 bo 18 (cam) hoặc kiểu thiếu tiền (xám).</summary>
        internal static Baked PricePill(bool shortOfMoney)
            => shortOfMoney ? Button("Price_Short", Gray, 52, 18, 4, 10, 14, 0.22f)
                            : Button("Price_Buy", OrangeSoft, 52, 18, 4, 10, 14, 0.22f);

        /// <summary>Nhãn trắng độ hiếm trên thẻ lưới: cao 26 bo 16, viền rgba(143,164,188,.6).</summary>
        internal static Baked RarityChip()
            => Pill("RarityChip", 26, 13, Solid("#FFFFFF"), "#8FA4BC", 0.6f, Chip("#8FA4BC"));

        /// <summary>Nhãn trắng ngả xám (#fff → #fff → #d1d1d1) bo 24 — độ hiếm ở ô ưu đãi, bộ lưng, popup; "Thường"; "Mở khi sở hữu nhân vật".</summary>
        internal static Baked WhiteTag(float h)
            => Pill($"WhiteTag_{h}", h, h * 0.5f, V("#FFFFFF", "#FFFFFF", "#D1D1D1"), "#8FA4BC", 0.6f, Chip("#8FA4BC"));

        /// <summary>Nhãn màu theo bộ màu (độ hiếm ở panel xem trước, Huyền Bí, sự kiện, −20%).</summary>
        internal static Baked ColorTag(string name, Pal p, float h)
            => Pill($"{name}_{h}", h, h * 0.5f, p.Fill, p.stroke, p.strokeA, Chip(p.hard));

        /// <summary>Nhãn MỚI hồng: #ffc1cc → #ff8fa3 → #d17586.</summary>
        internal static Baked NewTag()
            => Pill("NewTag", 30, 15, V("#FFC1CC", "#FF8FA3", "#D17586"), "#A85E6C", 0.6f, Chip("#A85E6C"));

        /// <summary>Trạng thái ĐÃ TRANG BỊ (#7ee0b5) / ĐÃ CÓ (#dff3ff) cao 38 bo 18.</summary>
        internal static Baked StatusPill(bool equipped)
            => equipped ? Pill("Status_Equipped", 38, 18, Solid("#7EE0B5"), "#539477", 0.6f, Chip("#539477"))
                        : Pill("Status_Owned", 38, 18, Solid("#DFF3FF"), "#8FA4BC", 0.6f, Chip("#8FA4BC"));

        /// <summary>Viên navy phẳng (điều kiện khoá, đồng hồ ưu đãi, thông báo).</summary>
        internal static Baked NavyPill(float h, float a = 1f)
            => Bake($"NavyPill_{h}_{a}", h + 12f, h, Slice.Horizontal, RR(0, 0, h + 12f, h, h * 0.5f, Solid("#1E3A5F", a)));

        private static Baked Pill(string name, float h, float r, Grad fill, string stroke, float strokeA, Fx[] fx)
        {
            float w = r * 2f + 12f;
            return Bake(name, w, h, Slice.Horizontal, RR(0, 0, w, h, r, fill, Solid(stroke, strokeA), 2, Align.Inside, fx));
        }

        // ============================================================
        //  THẺ VẬT PHẨM (thẻ lưới, ô bộ lưng, ô ưu đãi)
        // ============================================================

        /// <summary>Nền thẻ kem + bóng (0 hardY 0 #a9bcd0, 0 softY 14 .2), 9-slice đủ 4 phía.</summary>
        internal static Baked CardBase(float r, float hardY, float softY)
        {
            float s = r * 2f + 16f;
            return Bake($"CardBase_r{r}_{hardY}", s, s, Slice.Full,
                        RR(0, 0, s, s, r, Cream.Fill, null, 0, Align.Inside,
                           Drop(Cream.hard, 1f, 0, hardY, 0), Drop("#0F2440", 0.2f, 0, softY, 14)));
        }

        /// <summary>Lớp phủ trên cùng của thẻ: viền 2px rgba(169,188,208,.5) + bóng trong (đáy .3, đỉnh trắng .6).</summary>
        internal static Baked CardOverlay(float r)
        {
            float s = r * 2f + 16f;
            return Bake($"CardOverlay_r{r}", s, s, Slice.Full,
                        RR(0, 0, s, s, r, null, Solid(Cream.stroke, Cream.strokeA), 2, Align.Inside,
                           Inner(Cream.inset, Cream.insetA, 0, -5, 2), Inner("#FFFFFF", 0.6f, 0, 4, 1)));
        }

        /// <summary>
        /// Nền ảnh trong thẻ (cao h, nằm trong viền 2px): gradient theo độ hiếm, hai góc trên bo theo lòng thẻ
        /// (bo − 2), bóng trong đáy (inset 0 −10 18 rgba(30,58,95,.14)). Cắt ngang — Image cao đúng h.
        /// </summary>
        internal static Baked PictureArea(int rarity, float h, float innerR)
        {
            float w = innerR * 2f + 12f;
            var g = PicGrad[rarity];
            return Bake($"PicArea_{RarityName[rarity]}_{h}_r{innerR}", w, h, Slice.Horizontal,
                        RR(0, 0, w, h, 0, V(g[0], g[1]), null, 0, Align.Inside, Inner("#1E3A5F", 0.14f, 0, -10, 18))
                            .Clip(0, 0, w, h + innerR * 2f + 4f, innerR));
        }

        /// <summary>Quầng sáng trong nền ảnh (radial trắng .5 → .16 ở 55% → 0). Kéo giãn theo khung ảnh.</summary>
        internal static Baked Glow()
        {
            var g = G(0f, "#FFFFFF", 0.5f, 0.55f, "#FFFFFF", 0.16f, 1f, "#FFFFFF", 0f);
            const int n = 128;
            return BakePixels("Glow", n, n, $"glow|{g}", (x, y) =>
            {
                float u = (x + 0.5f) / n * 2f - 1f, v = (y + 0.5f) / n * 2f - 1f;
                return g.At(Mathf.Sqrt(u * u + v * v));
            });
        }

        /// <summary>Viền chọn vàng 7px (#ffd54a) bo 30 quanh thẻ đang xem trước.</summary>
        internal static Baked Selection(float r)
        {
            float s = r * 2f + 16f;
            return Bake($"Selection_r{r}", s, s, Slice.Full, RR(0, 0, s, s, r, null, Solid("#FFD54A"), 7));
        }

        // ============================================================
        //  PANEL + SÂN KHẤU
        // ============================================================

        /// <summary>Panel kem (Xem trước, Quà mỗi ngày, Popup xác nhận): bóng 0 10 0 #a9bcd0 + 0 16 14 .2, 9-slice.</summary>
        internal static Baked Panel(float r)
        {
            float s = r * 2f + 16f;
            return Bake($"Panel_r{r}", s, s, Slice.Full,
                        RR(0, 0, s, s, r, Cream.Fill, Solid(Cream.stroke, Cream.strokeA), 2, Align.Inside,
                           Drop(Cream.hard, 1f, 0, 10, 0), Drop("#0F2440", 0.2f, 0, 16, 14),
                           Inner(Cream.inset, Cream.insetA, 0, -5, 2), Inner("#FFFFFF", 0.6f, 0, 4, 1)));
        }

        /// <summary>Banner Bumblebara vàng bo 36, 9-slice.</summary>
        internal static Baked BannerPanel()
        {
            const float r = 36f, s = r * 2f + 16f;
            return Bake("Banner", s, s, Slice.Full,
                        RR(0, 0, s, s, r, Banner.Fill, Solid(Banner.stroke, Banner.strokeA), 2, Align.Inside,
                           Drop(Banner.hard, 1f, 0, 10, 0), Drop("#0F2440", 0.2f, 0, 16, 14),
                           Inner(Banner.inset, Banner.insetA, 0, -5, 2), Inner("#FFFFFF", 0.6f, 0, 4, 1)));
        }

        /// <summary>Sân khấu xem trước cao h bo 30: nền ảnh theo độ hiếm, viền 3px màu đậm .6, bóng cứng 5px. Cắt ngang.</summary>
        internal static Baked Stage(int rarity, float h)
        {
            const float r = 30f, w = r * 2f + 12f;
            var g = PicGrad[rarity];
            var p = RarityTag[rarity];
            return Bake($"Stage_{RarityName[rarity]}_{h}", w, h, Slice.Horizontal,
                        RR(0, 0, w, h, r, V(g[0], g[1]), Solid(p.stroke, 0.6f), 3, Align.Inside,
                           Drop(p.hard, 1f, 0, 5, 0), Inner("#FFFFFF", 0.55f, 0, 3, 1)));
        }

        /// <summary>Khung trắng viền 3px rgba(143,164,188,.6), bóng cứng 5px (Popup xác nhận ▸ Bảng giá), 9-slice.</summary>
        internal static Baked WhiteBox(float r)
        {
            float s = r * 2f + 16f;
            return Bake($"WhiteBox_r{r}", s, s, Slice.Full,
                        RR(0, 0, s, s, r, Solid("#FFFFFF"), Solid("#8FA4BC", 0.6f), 3, Align.Inside,
                           Drop("#8FA4BC", 1f, 0, 5, 0), Inner("#FFFFFF", 0.55f, 0, 3, 1)));
        }

        /// <summary>Thanh tiến độ Bộ sưu tập 220×24: nền trắng viền 3px, bóng 5px; phần đầy #7ee0b5.</summary>
        internal static Baked ProgressTrack()
            => Bake("ProgressTrack", 36, 24, Slice.Horizontal,
                    RR(0, 0, 36, 24, 12, Solid("#FFFFFF"), Solid("#8FA4BC", 0.6f), 3, Align.Inside,
                       Drop("#8FA4BC", 1f, 0, 5, 0), Inner("#FFFFFF", 0.55f, 0, 3, 1)));

        internal static Baked ProgressFill()
            => Bake("ProgressFill", 36, 24, Slice.Horizontal, RR(0, 0, 36, 24, 12, Solid("#7EE0B5")));

        /// <summary>Ô ngày quà 56×56 bo 16: đã nhận (cam), hôm nay (vàng), chưa tới (xám xanh).</summary>
        internal static Baked DayTile(int kind)
        {
            string fill, stroke;
            switch (kind)
            {
                case 0:  fill = "#FF9F2E"; stroke = "#A8691E"; break;
                case 1:  fill = "#FFD54A"; stroke = "#A88D31"; break;
                default: fill = "#E3EEF7"; stroke = "#8FA4BC"; break;
            }
            return Bake($"DayTile_{kind}", 56, 56, Slice.None,
                        RR(0, 0, 56, 56, 16, Solid(fill), Solid(stroke, 0.6f), 2, Align.Inside, Chip(stroke, 0.55f)));
        }

        // ============================================================
        //  LƯNG THẺ (khung navy bo góc quanh ảnh lưng)
        // ============================================================

        /// <summary>Nền dưới ảnh lưng: navy + bóng cứng #0f2440 (dy).</summary>
        internal static Baked BackBase(float r, float dy)
        {
            float s = r * 2f + 12f;
            return Bake($"BackBase_r{r}_{dy}", s, s, Slice.Full,
                        RR(0, 0, s, s, r, Solid("#1E3A5F"), null, 0, Align.Inside, Drop("#0F2440", 1f, 0, dy, 0)));
        }

        /// <summary>Mặt nạ bo góc cho ảnh lưng (Mask, không hiện).</summary>
        internal static Baked BackMask(float r)
        {
            float s = r * 2f + 12f;
            return Bake($"BackMask_r{r}", s, s, Slice.Full, RR(0, 0, s, s, r, Solid("#FFFFFF")));
        }

        /// <summary>Viền navy đè lên ảnh lưng.</summary>
        internal static Baked BackBorder(float r, float w)
        {
            float s = r * 2f + 12f;
            return Bake($"BackBorder_r{r}_{w}", s, s, Slice.Full, RR(0, 0, s, s, r, null, Solid("#1E3A5F"), w));
        }

        // ============================================================
        //  HÌNH TRANG TRÍ
        // ============================================================

        /// <summary>Ellipse trắng (bệ sân khấu). Image nhuộm alpha theo Figma (.6 / .35) và kéo theo cỡ.</summary>
        internal static Baked WhiteEllipse() => Bake("Ellipse", 320, 56, Slice.None, Ellipse(0, 0, 320, 56, Solid("#FFFFFF")));

        /// <summary>Hình tròn trắng (vòng sáng sau Bumblebara ở banner, alpha .3).</summary>
        internal static Baked WhiteCircle() => Bake("Circle", 256, 256, Slice.None, Circle(0, 0, 256, Solid("#FFFFFF")));

        /// <summary>Quầng sáng sau vật phẩm ở NHẬN ĐƯỢC: radial #BDE6FF .95 → #6EC7FF .5 (50%) → 0.</summary>
        internal static Baked Halo()
        {
            var g = G(0f, "#BDE6FF", 0.95f, 0.5f, "#6EC7FF", 0.5f, 1f, "#6EC7FF", 0f);
            const int n = 256;
            return BakePixels("Halo", n, n, $"halo|{g}", (x, y) =>
            {
                float u = (x + 0.5f) / n * 2f - 1f, v = (y + 0.5f) / n * 2f - 1f;
                return g.At(Mathf.Sqrt(u * u + v * v));
            });
        }

        // ============================================================
        //  RUNG CÂY (tab Giới hạn, Thông tin, Lịch sử, Kết quả)
        // ============================================================

        /// <summary>Khung sự kiện bo 40: nền trắng + bóng cứng 0 10 0 #0f2440 (nằm dưới ảnh nền đã cắt bo).</summary>
        internal static Baked EventBase()
        {
            const float r = 40f, s = r * 2f + 16f;
            return Bake("EventBase", s, s, Slice.Full, RR(0, 0, s, s, r, Solid("#FFFFFF"), null, 0, Align.Inside, Drop("#0F2440", 1f, 0, 10, 0)));
        }

        /// <summary>Viền trắng 5px của khung sự kiện, đè lên trên nội dung.</summary>
        internal static Baked EventBorder()
        {
            const float r = 40f, s = r * 2f + 16f;
            return Bake("EventBorder", s, s, Slice.Full, RR(0, 0, s, s, r, null, Solid("#FFFFFF"), 5));
        }

        /// <summary>Hào quang sau cây (820×820): radial #FFF5B3 .95 → #FFD64A .45 (45%) → 0.</summary>
        internal static Baked TreeHalo()
        {
            var g = G(0f, "#FFF5B3", 0.95f, 0.45f, "#FFD64A", 0.45f, 1f, "#FFD64A", 0f);
            const int n = 256;
            return BakePixels("TreeHalo", n, n, $"treehalo|{g}", (x, y) =>
            {
                float u = (x + 0.5f) / n * 2f - 1f, v = (y + 0.5f) / n * 2f - 1f;
                return g.At(Mathf.Sqrt(u * u + v * v));
            });
        }

        /// <summary>
        /// Nút thông tin (i) tròn cỡ d navy + chữ i trắng. Figma 80 (icon 40 ở 18,18: nét 5.33 + chấm r 2.67);
        /// tab Giới hạn dùng 60 — user thấy 80 hơi to (23/11). Mọi số thu theo tỉ lệ d/80.
        /// </summary>
        internal static Baked InfoButton(float d = 80f)
        {
            float k = d / 80f;
            return Bake(d == 80f ? "InfoButton" : $"InfoButton_{d}", d, d, Slice.None,
                        Circle(0, 0, d, Navy.Fill, Solid("#0F2440", 0.5f), 2, Align.Inside,
                               Drop("#0F2440", 1f, 0, 6 * k, 0), Drop("#0F2440", 0.2f, 0, 12 * k, 14 * k),
                               Inner("#0F2440", 0.3f, 0, -5 * k, 2 * k), Inner("#FFFFFF", 0.6f, 0, 4 * k, 1 * k)),
                        Lines(5.3333f * k, Solid("#FFFFFF"), Pts(18 * k, 18 * k, 20f * k, 18.3333f * k, 20f * k, 30f * k)),
                        Circle(35.3333f * k, 26.1667f * k, 5.3333f * k, Solid("#FFFFFF")));
        }

        /// <summary>Viên navy phẳng cao h bo r (giá Ngọc trong nút RUNG: 56, bo 20).</summary>
        internal static Baked DarkChip(float h, float r)
        {
            float w = r * 2f + 12f;
            return Bake($"DarkChip_{h}_r{r}", w, h, Slice.Horizontal, RR(0, 0, w, h, r, Solid("#1E3A5F")));
        }

        /// <summary>Tab trong popup Rung Cây cao 72 bo 24 (vàng = đang chọn, trắng = không).</summary>
        internal static Baked PopupTab(bool on)
            => on ? Button("PopupTab_On", TabOn, 72, 24, 6, 12, 14, 0.2f)
                  : Button("PopupTab_Off", TabOff, 72, 24, 6, 12, 14, 0.2f);

        /// <summary>Dòng tỉ lệ cao 76 bo 20, nền phẳng, viền 2px rgba(30,58,95,.25).</summary>
        internal static Baked RateRow(string name, string fill)
        {
            const float r = 20f, w = r * 2f + 12f;
            return Bake($"RateRow_{name}", w, 76, Slice.Horizontal, RR(0, 0, w, 76, r, Solid(fill), Solid("#1E3A5F", 0.25f), 2));
        }

        /// <summary>Khung Bảo hiểm bo 22: #eadfff, viền 3px rgba(143,164,188,.6), bóng 0 5 0 #8fa4bc.</summary>
        internal static Baked PityBox()
        {
            const float r = 22f, s = r * 2f + 16f;
            return Bake("PityBox", s, s, Slice.Full,
                        RR(0, 0, s, s, r, Solid("#EADFFF"), Solid("#8FA4BC", 0.6f), 3, Align.Inside,
                           Drop("#8FA4BC", 1f, 0, 5, 0), Inner("#FFFFFF", 0.55f, 0, 3, 1)));
        }

        /// <summary>Thanh bảo hiểm cao 28 bo 14 — nền trắng + bóng (dưới phần đầy).</summary>
        internal static Baked PityTrack()
            => Bake("PityTrack", 40, 28, Slice.Horizontal, RR(0, 0, 40, 28, 14, Solid("#FFFFFF"), null, 0, Align.Inside, Drop("#8FA4BC", 1f, 0, 5, 0)));

        /// <summary>Viền 3px + bóng trong của thanh bảo hiểm (đè lên phần đầy).</summary>
        internal static Baked PityTrackOver()
            => Bake("PityTrackOver", 40, 28, Slice.Horizontal,
                    RR(0, 0, 40, 28, 14, null, Solid("#8FA4BC", 0.6f), 3, Align.Inside, Inner("#FFFFFF", 0.55f, 0, 3, 1)));

        /// <summary>Phần đầy tím #d6c0ff → #b58cff, đúng cỡ thanh (Image Filled cắt ngang, mép phải thẳng như Figma).</summary>
        internal static Baked PityFill(float w)
            => Bake($"PityFill_{w}", w, 28, Slice.None, RR(0, 0, w, 28, 14, V("#D6C0FF", "#B58CFF")));

        /// <summary>Bảng lịch sử bo 22: nền trắng + bóng 0 5 0 #8fa4bc.</summary>
        internal static Baked TableBase()
        {
            const float r = 22f, s = r * 2f + 16f;
            return Bake("TableBase", s, s, Slice.Full, RR(0, 0, s, s, r, Solid("#FFFFFF"), null, 0, Align.Inside, Drop("#8FA4BC", 1f, 0, 5, 0)));
        }

        /// <summary>Viền 3px rgba(143,164,188,.6) + bóng trong của bảng (đè lên các dòng).</summary>
        internal static Baked TableOver()
        {
            const float r = 22f, s = r * 2f + 16f;
            return Bake("TableOver", s, s, Slice.Full,
                        RR(0, 0, s, s, r, null, Solid("#8FA4BC", 0.6f), 3, Align.Inside, Inner("#FFFFFF", 0.55f, 0, 3, 1)));
        }

        /// <summary>
        /// Ô kết quả 224×300 bo 28 (cắt ngang, Image cao đúng 300). Kiểu theo GachaResultCard.Style:
        /// 0 Quýt #fff9ef → #ffe3b8 · 1 Trùng #e3eef7 → #b9cce0 · 2 Mới #bde6ff → #6ec6ff ·
        /// 3 Giới hạn #ffe680 → #ffb02e, viền 5px #fff2b0, quầng 0 0 44 10 rgba(255,214,74,.95).
        /// </summary>
        internal static Baked ResultCard(int style)
        {
            string a, b, hard;
            switch (style)
            {
                case 1:  a = "#E3EEF7"; b = "#B9CCE0"; hard = "#7A8794"; break;
                case 2:  a = "#BDE6FF"; b = "#6EC6FF"; hard = "#4983A8"; break;
                case 3:  a = "#FFE680"; b = "#FFB02E"; hard = "#A8741E"; break;
                default: a = "#FFF9EF"; b = "#FFE3B8"; hard = "#A9BCD0"; break;
            }
            const float r = 28f, w = r * 2f + 12f, h = 300f;
            bool limited = style == 3;
            var fx = new System.Collections.Generic.List<Fx>();
            if (limited) fx.Add(Drop("#FFD64A", 0.95f, 0, 0, 44, 10));
            fx.Add(Drop(hard, 1f, 0, 8, 0));
            fx.Add(Drop("#0F2440", 0.2f, 0, 14, 14));
            fx.Add(Inner(hard, 0.3f, 0, -5, 2));
            fx.Add(Inner("#FFFFFF", 0.6f, 0, 4, 1));
            var stroke = limited ? Solid("#FFF2B0") : Solid(hard, 0.5f);
            return Bake($"ResultCard_{style}", w, h, Slice.Horizontal,
                        RR(0, 0, w, h, r, V(a, b), stroke, limited ? 5 : 2, Align.Inside, fx.ToArray()));
        }

        /// <summary>Nhãn trắng trên ô kết quả cao 24 (viền rgba(143,164,188,.6), bóng 0 3 0 #8fa4bc).</summary>
        internal static Baked ResultTag() => Pill("ResultTag", 24, 12, Solid("#FFFFFF"), "#8FA4BC", 0.6f, Chip("#8FA4BC"));

        // ============================================================
        //  NẠP NGỌC
        // ============================================================

        /// <summary>Nền ảnh gói Ngọc (Figma "Nền ảnh": linear-gradient 180°), trái sang phải, trên xuống.</summary>
        private static readonly string[][] PackGrad =
        {
            new[] { "#F4EFFF", "#E2D4FF" },
            new[] { "#EFE6FF", "#D6C2FF" },
            new[] { "#E9DEFF", "#C9AEFF" },
            new[] { "#E6DAFF", "#B58CFF" },
            new[] { "#F3E6FF", "#C99BFF", "#FFC93C" },
            new[] { "#FFF1B8", "#FFC93C", "#FF9F2E" },
        };

        /// <summary>Nền ảnh gói cao h trong viền 2px: gradient, hai góc trên bo theo lòng thẻ, bóng trong đáy. Cắt ngang.</summary>
        internal static Baked PackArea(int index, float h, float innerR)
        {
            float w = innerR * 2f + 12f;
            object[] stops = PackGrad[index];
            return Bake($"PackArea_{index}_{h}_r{innerR}", w, h, Slice.Horizontal,
                        RR(0, 0, w, h, 0, V(stops), null, 0, Align.Inside, Inner("#1E3A5F", 0.14f, 0, -10, 18))
                            .Clip(0, 0, w, h + innerR * 2f + 4f, innerR));
        }

        /// <summary>
        /// Tia sáng (Figma "Tia sáng" 1520×1520): 18 nan cách đều 20°, mỗi nan rộng ~8,4°, tô radial
        /// #FFF3B0 .85 → #FFD54A .45 (35%) → 0. Vẽ lại đủ vòng tròn để xoay được — bản PNG xuất từ Figma bị cắt
        /// theo chiều cao màn hình.
        /// </summary>
        internal static Baked Rays()
        {
            var g = G(0f, "#FFF3B0", 0.85f, 0.35f, "#FFD54A", 0.45f, 1f, "#FFD54A", 0f);
            const int n = 1024;
            const float step = 20f, width = 8.4f;
            return BakePixels("Rays", n, n, System.FormattableString.Invariant($"rays|{g}|{step}|{width}"), (x, y) =>
            {
                float u = (x + 0.5f) / n * 2f - 1f, v = (y + 0.5f) / n * 2f - 1f;
                float rad = Mathf.Sqrt(u * u + v * v);
                if (rad >= 1f) return Color.clear;
                float ang = Mathf.Repeat(Mathf.Atan2(-v, u) * Mathf.Rad2Deg, step);   // y ảnh hướng lên → đảo để khớp chiều Figma
                if (ang > (step + width) * 0.5f) ang -= step;                           // ngay trước mép 0° → góc âm nhỏ
                float px = 0.5f * n * rad * Mathf.Deg2Rad;                              // độ → px ở bán kính này
                float edge = Mathf.Min(ang, width - ang) * px;                          // > 0 = trong nan
                float cov = Mathf.Clamp01(edge + 0.5f);
                var c = g.At(rad);
                c.a *= cov;
                return c;
            });
        }
    }
}
