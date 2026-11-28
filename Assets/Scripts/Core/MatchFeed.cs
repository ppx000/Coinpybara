using System;
using System.Collections.Generic;
using Coinpybara.Cards;
using Coinpybara.Enums;
using Coinpybara.Player;
using Coinpybara.Rules;

namespace Coinpybara.Core
{
    /// <summary>
    /// Dòng sự kiện chung của ván đấu. GameManager phát lại từng sự kiện của lõi luật (Coinpybara.Rules) ĐÚNG LÚC
    /// hoạt ảnh tới — mọi view chỉ nghe ở đây, không còn manager luật nào khác.
    ///
    /// Người chơi trong sự kiện là id ghế → <see cref="Player"/>; thẻ là mã thẻ → <see cref="Card"/>.
    /// Ngoài sự kiện của lõi còn vài "nhịp hiển thị" chỉ GameManager sinh ra (<see cref="PlayersReady"/>,
    /// <see cref="CoinRevealed"/>).
    ///
    /// Đăng ký bằng hàm có tên (không dùng lambda) và gỡ ở OnDestroy. GameManager bị huỷ (rời scene ván đấu)
    /// thì xoá sạch người nghe, nên các lớp static gắn mỗi ván (MatchAudio, Haptics, QuestGameTracker) không bị gắn chồng.
    /// </summary>
    public static class MatchFeed
    {
        public static event Action<MatchEvent> OnEvent;

        internal static void Publish(MatchEvent e) => OnEvent?.Invoke(e);

        internal static void Reset() => OnEvent = null;

        public static PlayerController Player(int id) => GameManager.Instance != null ? GameManager.Instance.GetPlayerById(id) : null;

        public static CardData Card(string id) => GameManager.Instance != null ? GameManager.Instance.Card(id) : null;
    }

    // ---------- Nhịp hiển thị (GameManager sinh, lõi không có) ----------

    /// <summary>Người chơi đã tạo xong (bản hiển thị), trước sự kiện đầu tiên của ván.</summary>
    public sealed class PlayersReady : MatchEvent { public List<PlayerController> players; }

    /// <summary>Đồng xu đã nằm phẳng — giờ mới được lộ SẤP / NGỬA (CoinFlipped đi trước, lúc đồng xu bắt đầu bay).</summary>
    public sealed class CoinRevealed : MatchEvent { public int player; public CoinSide side; public string context; }
}
