using System;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using Coinpybara.Core;
using Coinpybara.Online;

namespace Coinpybara.Net
{
    /// <summary>
    /// Bốc thẻ chọn lượt theo máy chủ (tin draw / drawPick / drawReveal), qua giao diện <see cref="ITurnDraw"/> của pop-up. Người đánh số theo vòng bàn từ mình (0 = mình), đã đổi sẵn trong MatchSession.
    /// Mình chọn thẻ thì chỉ gửi lên; thẻ nhô lên khi máy chủ xác nhận (drawPick của chính mình). Trùng thì máy chủ từ chối.
    /// <paramref name="botPacing"/> (ván một người): bot chọn ngay bên máy chủ — diễn lại cho có nhịp, mỗi bot chọn ở một
    /// thời điểm ngẫu nhiên 0,5–2,5 s; hết giờ mà mình chưa chọn thì tự gửi chọn hộ một thẻ trống.
    /// </summary>
    public sealed class ServerTurnDraw : ITurnDraw, IDisposable
    {
        private readonly MatchSession s;
        private readonly int[] picks;
        private readonly bool botPacing;
        private readonly float openedAt;
        private readonly Queue<(float at, int who, int slot)> delayed = new Queue<(float, int, int)>();
        private bool revealPending, revealed, autoPicked;
        private readonly Random rand = new Random();

        public int Cards => picks.Length;
        public int Me => 0;
        public IReadOnlyList<int> Picks => picks;
        public float SecondsLeft
        {
            get
            {
                if (revealed) return 0f;
                if (botPacing) return Math.Max(0f, TurnDraw.PickSeconds - (OnlineRunner.Now - openedAt));
                float at = s.draw != null && s.draw["deadlineAt"] != null ? (float)s.draw["deadlineAt"] : OnlineRunner.Now;
                return Math.Max(0f, at - OnlineRunner.Now);
            }
        }
        public bool Revealed => revealed;
        public IReadOnlyList<int> Numbers { get; private set; }
        public int First { get; private set; } = -1;

        public event Action<int, int> Picked;
        public event Action OnRevealed;

        public ServerTurnDraw(MatchSession session, bool botPacing)
        {
            s = session;
            this.botPacing = botPacing;
            openedAt = OnlineRunner.Now;
            int n = NetJson.Int(s.draw?["cards"], s.info.players.Count);
            picks = new int[n];
            for (int i = 0; i < n; i++) picks[i] = -1;
            if (s.draw?["picks"] is JArray arr)
                for (int k = 0; k < n && k < arr.Count; k++)
                    if (arr[k].Type == JTokenType.Integer) Queue(k, (int)arr[k]);
            s.DrawPicked += Queue;
            s.DrawRevealed += OnReveal;
            if (s.draw?["revealedAt"] != null && s.draw["revealedAt"].Type != JTokenType.Null) OnReveal();
        }

        private void Queue(int who, int slot)
        {
            if (who < 0 || who >= picks.Length || picks[who] >= 0) return;
            // Bot ván một người: diễn chọn lần lượt. Mình / ván online: hiện ngay khi máy chủ báo.
            float at = botPacing && who != Me
                ? openedAt + TurnDraw.BotMinSeconds + (float)rand.NextDouble() * (TurnDraw.BotMaxSeconds - TurnDraw.BotMinSeconds)
                : OnlineRunner.Now;
            delayed.Enqueue((at, who, slot));
        }

        private void OnReveal()
        {
            var d = s.draw;
            if (d?["picks"] is JArray arr)
                for (int k = 0; k < picks.Length && k < arr.Count; k++)
                    if (arr[k].Type == JTokenType.Integer && picks[k] < 0) delayed.Enqueue((OnlineRunner.Now, k, (int)arr[k]));
            revealPending = true;
        }

        public void RequestPick(int slot)
        {
            if (revealed || picks[Me] >= 0) return;
            s.Pick(slot);
        }

        public void Tick(float dt)
        {
            // Phát các lượt chọn tới giờ (theo thứ tự hàng đợi, bot ván một người thì theo giờ đã hẹn).
            int count = delayed.Count;
            for (int i = 0; i < count; i++)
            {
                var (at, who, slot) = delayed.Dequeue();
                if (OnlineRunner.Now < at && !revealPending) { delayed.Enqueue((at, who, slot)); continue; }
                if (picks[who] >= 0) continue;
                picks[who] = slot;
                Picked?.Invoke(who, slot);
            }
            // Ván một người: hết giờ mà mình chưa chọn → chọn hộ một thẻ trống (máy chủ không có hạn chót).
            if (botPacing && !autoPicked && picks[Me] < 0 && SecondsLeft <= 0f)
            {
                autoPicked = true;
                var free = new List<int>();
                for (int k = 0; k < picks.Length; k++) if (Array.IndexOf(picks, k) < 0 && !Taken(k)) free.Add(k);
                if (free.Count > 0) s.Pick(free[rand.Next(free.Count)]);
            }
            if (revealPending && delayed.Count == 0 && !revealed)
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

        /// <summary>Thẻ đã có người chọn bên máy chủ (kể cả bot chưa diễn tới).</summary>
        private bool Taken(int slot)
        {
            if (s.draw?["picks"] is JArray arr)
                foreach (var v in arr) if (v.Type == JTokenType.Integer && (int)v == slot) return true;
            return false;
        }

        public void Dispose()
        {
            s.DrawPicked -= Queue;
            s.DrawRevealed -= OnReveal;
        }
    }
}
