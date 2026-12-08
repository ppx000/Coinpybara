using UnityEngine;
using Coinpybara.Rules;

namespace Coinpybara.UI
{
    /// <summary>
    /// Màu + chữ chung của cơ chế Cặp bảo vật (HANDOFF_Coinpybara_XungKhacCongHuong mục 3.1). Chỉ số mảng = (int)PairKind
    /// (Cộng hưởng, Xung khắc mất xu, Xung khắc đi tù). Số xu lấy từ GameManager (chỉnh trên trang quản trị), không viết cứng.
    /// </summary>
    public static class PairStyle
    {
        public static readonly Color[] Main = { Hex(0x2E, 0x9E, 0x57), Hex(0xD9, 0x3A, 0x55), Hex(0x7B, 0x55, 0xC9) };
        public static readonly Color[] Dark = { Hex(0x1F, 0x7A, 0x40), Hex(0xA8, 0x24, 0x3C), Hex(0x53, 0x36, 0x94) };
        /// <summary>Chữ sáng trên nền navy.</summary>
        public static readonly Color[] Light = { Hex(0x8B, 0xE8, 0xAE), Hex(0xFF, 0x9F, 0xB0), Hex(0xCD, 0xB8, 0xFF) };

        public static readonly Color Navy = Hex(0x1E, 0x3A, 0x5F);
        public static readonly Color EmptyFill = Hex(0xEE, 0xF1, 0xF5);
        public static readonly Color EmptyDash = Hex(0x8E, 0x9B, 0xAD);
        public static readonly Color EmptyText = Hex(0x5D, 0x6A, 0x7D);
        public static readonly Color WarnPulse = Hex(0xD9, 0x3A, 0x55);

        private static Color Hex(int r, int g, int b) => new Color32((byte)r, (byte)g, (byte)b, 255);

        public static int Resonance => Coinpybara.Core.GameManager.Instance != null ? Coinpybara.Core.GameManager.Instance.PairResonanceCoins : 3;
        public static int Conflict => Coinpybara.Core.GameManager.Instance != null ? Coinpybara.Core.GameManager.Instance.PairConflictCoins : 3;

        /// <summary>"+3" / "−3" cho vòng icon trên chip; null = loại đi tù (dùng icon cửa ngục).</summary>
        public static string Symbol(PairKind k)
            => k == PairKind.Resonance ? $"+{Resonance}" : k == PairKind.ConflictCoins ? $"−{Conflict}" : null;

        /// <summary>"CỘNG HƯỞNG · +3 xu" / "XUNG KHẮC · −3 xu" / "XUNG KHẮC · Đi tù" (user chốt 06/12/2026: bỏ "1 vòng").</summary>
        public static string Label(PairKind k)
            => k == PairKind.Resonance ? $"CỘNG HƯỞNG · +{Resonance} xu"
             : k == PairKind.ConflictCoins ? $"XUNG KHẮC · −{Conflict} xu"
             : "XUNG KHẮC · Đi tù";

        /// <summary>Ghế → góc màn hình (cùng CanvasBuilder.PanelCorner): 0 dưới-trái, 1 trên-trái, 2 trên-phải, 3 dưới-phải.</summary>
        public static bool IsRight(int seat) => seat == 2 || seat == 3;
        public static bool IsBottom(int seat) => seat == 0 || seat == 3;

        /// <summary>Lề + khung người chơi + hở + dải + hở, tính từ mép an toàn tới mép trong của dải (HANDOFF 3.7).</summary>
        public const float SideReserve = 26f + 356f + 10f + 112f + 10f;
    }
}
