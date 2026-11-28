using UnityEngine;

namespace Coinpybara.Player
{
    /// <summary>
    /// Màu của 4 người chơi — NGUỒN DUY NHẤT. GameManager (lúc chơi), ArenaBuilder (material
    /// capybara) và CanvasBuilder (viền bảng góc) đều đọc từ đây, nên mỗi người có một màu xuyên
    /// suốt: capybara, ô khay có bảo vật, bảng góc màn hình, tên trong chat log.
    ///
    /// Đổi màu: sửa mảng dưới rồi chạy lại Coinpybara ▸ Dựng sân đấu và Dựng Canvas UI
    /// (material và Canvas là asset/scene đã lưu, không tự đổi theo code).
    /// </summary>
    public static class PlayerPalette
    {
        private static readonly Color[] colors =
        {
            Hex(0xE5, 0x48, 0x4D),   // 0 — Bạn:      đỏ
            Hex(0x3E, 0x8E, 0xDE),   // 1 — Bot Trái: xanh dương
            Hex(0x46, 0xB8, 0x5A),   // 2 — Bot Trên: xanh lá
            Hex(0xF2, 0xC2, 0x30),   // 3 — Bot Phải: vàng
        };

        public static int Count => colors.Length;

        public static Color Get(int playerId)
        {
            int n = colors.Length;
            return colors[((playerId % n) + n) % n];
        }

        private static readonly Sprite[] avatars = new Sprite[4];

        /// <summary>
        /// Ảnh mặt capy của người <paramref name="playerId"/> — Resources/Avatars/Avatar_&lt;id&gt;.png,
        /// do Coinpybara ▸ Dựng sân đấu chụp từ model (CapyModelBuilder). Chưa chụp thì trả null.
        /// </summary>
        private static readonly Sprite[] overrides = new Sprite[4];

        /// <summary>Ván online: ghế <paramref name="playerId"/> dùng mặt nhân vật của người ngồi đó. null = bỏ đè.</summary>
        public static void SetAvatarOverride(int playerId, Sprite sprite)
        {
            int i = ((playerId % overrides.Length) + overrides.Length) % overrides.Length;
            overrides[i] = sprite;
        }

        public static void ClearAvatarOverrides()
        {
            for (int i = 0; i < overrides.Length; i++) overrides[i] = null;
        }

        public static Sprite GetAvatar(int playerId)
        {
            int i = ((playerId % avatars.Length) + avatars.Length) % avatars.Length;
            if (overrides[i] != null) return overrides[i];
            // Người chơi (ghế 0) dùng mặt của nhân vật đang trang bị ở Cửa hàng, nếu không phải mặc định.
            if (i == 0 && Coinpybara.Shop.EquippedCharacter.Avatar is Sprite equipped) return equipped;
            if (avatars[i] == null) avatars[i] = Resources.Load<Sprite>($"Avatars/Avatar_{i}");
            return avatars[i];
        }

        private static Color Hex(byte r, byte g, byte b) => new Color32(r, g, b, 255);
    }
}
