using System;
using System.Collections.Generic;

namespace Coinpybara.Core
{
    /// <summary>
    /// Một lượt bốc thẻ chọn lượt đầu ván (HANDOFF_Coinpybara_BocTheChonLuot): n thẻ úp số 1..n, mọi người chọn cùng lúc
    /// trong <see cref="TurnDraw.PickSeconds"/>, ai tới trước được thẻ; cả bàn chọn xong hoặc hết giờ thì lật tất cả.
    /// Người bốc số 1 đi đầu, sau đó theo vòng bàn.
    ///
    /// "Người" ở đây đánh số theo vòng bàn (người thứ i = ghế thứ i của danh sách ghế gốc); thẻ đánh số vị trí 0 = trái nhất.
    /// Số trên thẻ và lượt chọn của bot do máy chủ quyết; bản dùng: <see cref="Coinpybara.Net.ServerTurnDraw"/> (nghe tin
    /// draw / drawPick / drawReveal trong Server/worker/src/game/protocol.ts).
    /// </summary>
    public interface ITurnDraw
    {
        int Cards { get; }
        /// <summary>Người của máy này (chọn bằng <see cref="RequestPick"/>).</summary>
        int Me { get; }
        /// <summary>Picks[người] = vị trí thẻ đã chọn; -1 = chưa chọn. Chưa lật thì chỉ biết ai chọn thẻ nào, không biết số.</summary>
        IReadOnlyList<int> Picks { get; }
        /// <summary>Số giây chọn còn lại.</summary>
        float SecondsLeft { get; }
        bool Revealed { get; }
        /// <summary>Sau khi lật: Numbers[vị trí] = số trên thẻ. Trước đó null.</summary>
        IReadOnlyList<int> Numbers { get; }
        /// <summary>Sau khi lật: người bốc số 1. Trước đó -1.</summary>
        int First { get; }

        /// <summary>(người, vị trí thẻ) — đã được xác nhận (máy chủ nhận, hoặc bản trên máy).</summary>
        event Action<int, int> Picked;
        event Action OnRevealed;

        /// <summary>Mình chọn thẻ. Thẻ chỉ nhô lên khi có <see cref="Picked"/> của chính mình (chờ xác nhận).</summary>
        void RequestPick(int slot);
        /// <summary>Gọi mỗi frame: phát các lượt chọn máy chủ vừa báo, lật khi máy chủ lật.</summary>
        void Tick(float dt);
    }

    public static class TurnDraw
    {
        /// <summary>Giờ chọn, chung cho cả bàn (khớp Server/worker/src/game/pacing.ts DRAW_PICK_MS).</summary>
        public const float PickSeconds = 5f;
    }
}
