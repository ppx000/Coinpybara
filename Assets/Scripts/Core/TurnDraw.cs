using System;
using System.Collections.Generic;
using Coinpybara.Rules;

namespace Coinpybara.Core
{
    /// <summary>
    /// Một lượt bốc thẻ chọn lượt đầu ván (HANDOFF_Coinpybara_BocTheChonLuot): n thẻ úp số 1..n, mọi người chọn cùng lúc
    /// trong <see cref="TurnDraw.PickSeconds"/>, ai tới trước được thẻ; cả bàn chọn xong hoặc hết giờ thì lật tất cả.
    /// Người bốc số 1 đi đầu, sau đó theo vòng bàn.
    ///
    /// "Người" ở đây đánh số theo vòng bàn (người thứ i = ghế thứ i của danh sách ghế gốc); thẻ đánh số vị trí 0 = trái nhất.
    /// Bản trên máy: <see cref="LocalTurnDraw"/> (Chơi với máy, ván online bản giả). Đợt 4 thêm bản nghe máy chủ
    /// (tin draw / drawPick / drawReveal trong Server/worker/src/game/protocol.ts).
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
        /// <summary>Gọi mỗi frame (bản trên máy tự hẹn giờ; bản máy chủ chỉ đếm lùi).</summary>
        void Tick(float dt);
    }

    public static class TurnDraw
    {
        /// <summary>Giờ chọn, chung cho cả bàn (khớp Server/worker/src/game/pacing.ts DRAW_PICK_MS).</summary>
        public const float PickSeconds = 5f;
        /// <summary>Bot chọn lúc nào, tính từ lúc mở pop-up (user chốt 29/11/2026: ngẫu nhiên 0,5–2,5 s).</summary>
        public const float BotMinSeconds = 0.5f, BotMaxSeconds = 2.5f;

        /// <summary>
        /// Số trên n thẻ theo vị trí (1..n, không trùng): xáo Fisher–Yates bằng luồng ngẫu nhiên riêng của ván —
        /// y như drawNumbers phía máy chủ, cùng hạt giống ra cùng kết quả.
        /// </summary>
        public static int[] Numbers(uint seed, int n)
        {
            var nums = new int[n];
            for (int i = 0; i < n; i++) nums[i] = i + 1;
            var r = new Rng(Rng.Derive(seed, 0xD7Au));
            for (int i = n - 1; i > 0; i--)
            {
                int j = r.Next(i + 1);
                (nums[i], nums[j]) = (nums[j], nums[i]);
            }
            return nums;
        }

        /// <summary>Thứ tự lượt cả ván: bắt đầu từ người thứ <paramref name="first"/> của vòng bàn, rồi đi tiếp theo vòng bàn.</summary>
        public static List<int> Rotate(IReadOnlyList<int> seats, int first)
        {
            var order = new List<int>(seats.Count);
            for (int i = 0; i < seats.Count; i++) order.Add(seats[(first + i) % seats.Count]);
            return order;
        }
    }

    /// <summary>
    /// Bốc thẻ trên máy: người thứ <see cref="Me"/> tự chọn, những người khác là bot — chọn một thẻ còn trống ở thời điểm
    /// ngẫu nhiên trong 0,5–2,5 s. Hết giờ thì chọn hộ người chưa chọn rồi lật cùng lúc.
    /// </summary>
    public sealed class LocalTurnDraw : ITurnDraw
    {
        private readonly int[] picks;
        private readonly float[] botAt;
        private readonly int[] numbers;
        private readonly System.Random rand;
        private float elapsed;

        public int Cards => picks.Length;
        public int Me { get; }
        public IReadOnlyList<int> Picks => picks;
        public float SecondsLeft => Revealed ? 0f : Math.Max(0f, TurnDraw.PickSeconds - elapsed);
        public bool Revealed { get; private set; }
        public IReadOnlyList<int> Numbers => Revealed ? numbers : null;
        public int First { get; private set; } = -1;

        public event Action<int, int> Picked;
        public event Action OnRevealed;

        public LocalTurnDraw(uint seed, int people, int me)
        {
            Me = me;
            picks = new int[people];
            botAt = new float[people];
            numbers = TurnDraw.Numbers(seed, people);
            rand = new System.Random(unchecked((int)Rng.Derive(seed, 0xB07D7Au)));
            for (int i = 0; i < people; i++)
            {
                picks[i] = -1;
                botAt[i] = i == me ? -1f
                    : TurnDraw.BotMinSeconds + (float)rand.NextDouble() * (TurnDraw.BotMaxSeconds - TurnDraw.BotMinSeconds);
            }
        }

        public void RequestPick(int slot)
        {
            if (Revealed || picks[Me] >= 0 || slot < 0 || slot >= picks.Length || Array.IndexOf(picks, slot) >= 0) return;
            Apply(Me, slot);
        }

        public void Tick(float dt)
        {
            if (Revealed) return;
            elapsed += dt;
            if (elapsed >= TurnDraw.PickSeconds)
            {
                // Hết giờ: chọn hộ (không báo "chọn hộ"), rồi lật cùng lúc.
                for (int i = 0; i < picks.Length; i++) if (picks[i] < 0) picks[i] = FreeSlot();
                Reveal();
                return;
            }
            for (int i = 0; i < picks.Length && !Revealed; i++)
                if (picks[i] < 0 && botAt[i] >= 0f && elapsed >= botAt[i]) Apply(i, FreeSlot());
        }

        private void Apply(int who, int slot)
        {
            picks[who] = slot;
            Picked?.Invoke(who, slot);
            if (Array.IndexOf(picks, -1) < 0) Reveal();
        }

        private int FreeSlot()
        {
            var free = new List<int>();
            for (int s = 0; s < picks.Length; s++) if (Array.IndexOf(picks, s) < 0) free.Add(s);
            return free[rand.Next(free.Count)];
        }

        private void Reveal()
        {
            Revealed = true;
            First = Array.IndexOf(picks, Array.IndexOf(numbers, 1));
            OnRevealed?.Invoke();
        }
    }
}
