using System;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using Coinpybara.Core;
using Coinpybara.Online;

namespace Coinpybara.Net
{
    /// <summary>
    /// Bốc thẻ chọn lượt theo máy chủ (tin draw / drawPick / drawReveal), qua giao diện <see cref="ITurnDraw"/> của pop-up.
    /// Người đánh số theo vòng bàn từ mình (0 = mình), đã đổi sẵn trong MatchSession.
    /// Mình chọn thẻ thì chỉ gửi lên; thẻ nhô lên khi máy chủ xác nhận (drawPick của chính mình). Trùng thì máy chủ từ chối.
    /// Mọi lượt chọn hiện ĐÚNG lúc máy chủ báo — ván online lẫn Chơi với máy: bot chọn thật bên máy chủ ở 0,5–2,5 s, hết
    /// hạn chót thì máy chủ chọn hộ người chưa chọn (user chốt 29/11/2026: bot chọn như người thật, không diễn lại).
    /// Nghe cả tin 'state' (nối lại giữa lúc bốc thẻ): máy chủ không gửi lại drawPick / drawReveal đã lỡ, nên đọc
    /// picks + revealedAt trong 'state' mới (30/11/2026) — kẻo pop-up đứng mãi ở 0 giây.
    /// </summary>
    public sealed class ServerTurnDraw : ITurnDraw, IDisposable
    {
        private readonly MatchSession s;
        private readonly int[] picks;
        private readonly Queue<(int who, int slot)> arrived = new Queue<(int, int)>();
        private bool revealPending, revealed;

        public int Cards => picks.Length;
        public int Me => 0;
        public IReadOnlyList<int> Picks => picks;
        public float SecondsLeft
        {
            get
            {
                if (revealed) return 0f;
                float at = s.draw != null && s.draw["deadlineAt"] != null ? (float)s.draw["deadlineAt"] : OnlineRunner.Now;
                return Math.Max(0f, at - OnlineRunner.Now);
            }
        }
        public bool Revealed => revealed;
        public IReadOnlyList<int> Numbers { get; private set; }
        public int First { get; private set; } = -1;

        public event Action<int, int> Picked;
        public event Action OnRevealed;

        public ServerTurnDraw(MatchSession session)
        {
            s = session;
            int n = NetJson.Int(s.draw?["cards"], s.info.players.Count);
            picks = new int[n];
            for (int i = 0; i < n; i++) picks[i] = -1;
            Sync();
            s.DrawPicked += Arrive;
            s.DrawRevealed += OnReveal;
            s.StateReceived += Sync;
        }

        /// <summary>
        /// Đồng bộ theo s.draw hiện có: lượt chọn đã có (Tick bỏ qua người đã có thẻ nên gọi lại nhiều lần không sao),
        /// và lật nếu máy chủ đã lật. Chạy lúc dựng và mỗi lần nhận 'state' (nối lại).
        /// </summary>
        private void Sync()
        {
            if (s.draw?["picks"] is JArray arr)
                for (int k = 0; k < picks.Length && k < arr.Count; k++)
                    if (arr[k].Type == JTokenType.Integer) Arrive(k, (int)arr[k]);
            if (s.draw?["revealedAt"] != null && s.draw["revealedAt"].Type != JTokenType.Null) OnReveal();
        }

        /// <summary>Tin drawPick tới từ luồng mạng — để Tick phát trên luồng chính, theo đúng thứ tự.</summary>
        private void Arrive(int who, int slot)
        {
            if (who < 0 || who >= picks.Length) return;
            arrived.Enqueue((who, slot));
        }

        private void OnReveal()
        {
            // Người chưa chọn lúc hết giờ được máy chủ chọn hộ: lấy từ bảng picks lúc lật.
            if (s.draw?["picks"] is JArray arr)
                for (int k = 0; k < picks.Length && k < arr.Count; k++)
                    if (arr[k].Type == JTokenType.Integer) arrived.Enqueue((k, (int)arr[k]));
            revealPending = true;
        }

        public void RequestPick(int slot)
        {
            if (revealed || picks[Me] >= 0) return;
            s.Pick(slot);
        }

        public void Tick(float dt)
        {
            while (arrived.Count > 0)
            {
                var (who, slot) = arrived.Dequeue();
                if (picks[who] >= 0) continue;
                picks[who] = slot;
                Picked?.Invoke(who, slot);
            }
            if (revealPending && !revealed)
            {
                var d = s.draw;
                if (d?["numbers"] is JArray nums)
                {
                    var list = new List<int>();
                    foreach (var v in nums) list.Add((int)v);
                    Numbers = list;
                }
                First = NetJson.Int(d?["first"], 0);
                revealed = true;
                OnRevealed?.Invoke();
            }
        }

        public void Dispose()
        {
            s.DrawPicked -= Arrive;
            s.DrawRevealed -= OnReveal;
            s.StateReceived -= Sync;
        }
    }
}
