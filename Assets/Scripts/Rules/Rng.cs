namespace Coinpybara.Rules
{
    /// <summary>
    /// Máy ngẫu nhiên có hạt giống (mulberry32): cùng hạt giống → cùng một dãy số, trên mọi máy.
    /// Chỉ dùng số nguyên 32-bit không dấu nên chép sang TypeScript (máy chủ đợt 2) được nguyên văn:
    /// <code>
    /// s = (s + 0x6D2B79F5) | 0;
    /// let t = Math.imul(s ^ (s >>> 15), s | 1);
    /// t = (t + Math.imul(t ^ (t >>> 7), t | 61)) ^ t;
    /// return (t ^ (t >>> 14)) >>> 0;
    /// </code>
    /// <see cref="Next"/> lấy phần dư (x % n) — bên TypeScript cũng phải làm đúng như vậy.
    /// </summary>
    public sealed class Rng
    {
        private uint state;

        public Rng(uint seed) { state = seed; }

        /// <summary>Trạng thái hiện tại — đủ để lưu và dựng lại máy ở đúng chỗ.</summary>
        public uint State => state;

        public uint NextUInt()
        {
            unchecked
            {
                state += 0x6D2B79F5u;
                uint t = state;
                t = (t ^ (t >> 15)) * (t | 1u);
                t = (t + ((t ^ (t >> 7)) * (t | 61u))) ^ t;
                return t ^ (t >> 14);
            }
        }

        /// <summary>Số nguyên trong [0, n). n ≤ 0 trả 0.</summary>
        public int Next(int n) => n <= 0 ? 0 : (int)(NextUInt() % (uint)n);

        /// <summary>Trộn hai số thành một hạt giống khác (luồng ngẫu nhiên riêng cho bot).</summary>
        public static uint Derive(uint seed, uint salt)
        {
            unchecked
            {
                var r = new Rng(seed ^ (salt * 0x9E3779B9u));
                return r.NextUInt();
            }
        }
    }
}
