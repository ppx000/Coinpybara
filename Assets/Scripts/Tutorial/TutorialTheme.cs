using UnityEngine;

namespace Coinpybara.Tutorial
{
    /// <summary>
    /// Bộ màu của một màn Hướng dẫn — dùng chung cho thẻ ở màn chọn màn và bảng mở đầu màn (bàn giao Màn chọn màn mục 3.2 + 10.2:
    /// thẻ và bảng của cùng một màn phải cùng tông). Màu gắn với LOẠI nội dung của màn, không gắn số thứ tự.
    /// </summary>
    public readonly struct TutorialTheme
    {
        /// <summary>Ba chặng gradient: thẻ dùng ở 0% / 45% / 100% (dọc), bảng mở đầu dùng 0% / 40% / 100% (toả tròn).</summary>
        public readonly Color top, mid, bottom;
        /// <summary>Màu đậm: bóng khối 0 4–5px 0 và viền chữ.</summary>
        public readonly Color dark;
        /// <summary>Chữ nút BẮT ĐẦU và icon trên nền trắng.</summary>
        public readonly Color accent;
        /// <summary>Tên nhóm (để ghi log / tên object).</summary>
        public readonly string name;

        private TutorialTheme(string name, string top, string mid, string bottom, string dark, string accent)
        {
            this.name = name;
            this.top = Hex(top);
            this.mid = Hex(mid);
            this.bottom = Hex(bottom);
            this.dark = Hex(dark);
            this.accent = Hex(accent);
        }

        public static readonly TutorialTheme RelicLow  = new TutorialTheme("BaoVatThap", "#FFC062", "#FF9F2E", "#E37A0C", "#9E4A00", "#D46A00");
        public static readonly TutorialTheme RelicHigh = new TutorialTheme("BaoVatCao",  "#FF9DB0", "#F06A84", "#D14467", "#93284A", "#D14467");
        public static readonly TutorialTheme Chance    = new TutorialTheme("CoHoi",      "#72E2AC", "#3FBF86", "#28996A", "#17654A", "#22875C");
        public static readonly TutorialTheme Mystery   = new TutorialTheme("HuyenBi",    "#BC98FF", "#9A6CF2", "#784BD8", "#4E2C99", "#784BD8");
        public static readonly TutorialTheme Minigame  = new TutorialTheme("Minigame",   "#86CFFF", "#3FA9F0", "#2A82CC", "#174F87", "#2A7AC0");
        public static readonly TutorialTheme Graduate  = new TutorialTheme("TotNghiep",  "#FFE47A", "#F7C21A", "#DE9E00", "#8F5F00", "#A86E00");

        /// <summary>Màn 1–2 Bảo vật mở đầu · 3 Thẻ Bảo Vật · 4–5 Cơ Hội · 6–7 Huyền Bí · 8–9 Minigame · 10 Tốt nghiệp.</summary>
        public static TutorialTheme For(int levelIndex)
        {
            switch (levelIndex)
            {
                case 1: case 2: return RelicLow;
                case 3: return RelicHigh;
                case 4: case 5: return Chance;
                case 6: case 7: return Mystery;
                case 8: case 9: return Minigame;
                case 10: return Graduate;
                default:
                    throw new System.ArgumentOutOfRangeException(nameof(levelIndex), $"[TutorialTheme] Không có bộ màu cho màn {levelIndex}.");
            }
        }

        /// <summary>Mọi bộ màu, theo thứ tự trên (builder nướng ảnh nền thẻ cho từng bộ).</summary>
        public static readonly TutorialTheme[] All = { RelicLow, RelicHigh, Chance, Mystery, Minigame, Graduate };

        private static Color Hex(string hex)
        {
            ColorUtility.TryParseHtmlString(hex, out var c);
            return c;
        }
    }
}
