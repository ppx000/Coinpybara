#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections.Generic;
using UnityEngine;
using Coinpybara.Rules;

namespace Coinpybara.Core
{
    /// <summary>
    /// ĐO NHỊP ván online (K29): đo thời gian máy này thật sự phát hoạt ảnh của từng sự kiện máy chủ (từ lúc GameManager.Play
    /// bắt đầu tới lúc xong, kể cả chờ PresentationGate) để chỉnh số ước tính ở Server/worker/src/game/pacing.ts (eventMs).
    /// Mỗi sự kiện một dòng "[Nhip] &lt;loại&gt; &lt;ms&gt; ms (pacing.ts: &lt;ước tính&gt; ms)"; hết ván một dòng tóm tắt cho mỗi loại
    /// (số lần, trung bình, lớn nhất). Sự kiện bị đánh dấu BỎ QUA (dựng lại bàn, Hướng dẫn, app mất tiêu điểm giữa chừng)
    /// vẫn có dòng nhưng không tính vào tóm tắt. Chỉ có trong Editor và bản development.
    /// </summary>
    public static class PacingProbe
    {
        private const string Prefix = "[Nhip]";

        private sealed class Stat { public int count; public float sum; public float max; }

        private static readonly Dictionary<string, Stat> stats = new Dictionary<string, Stat>();

        private static MatchEvent current;
        private static float startedAt;
        private static string skipWhy;
        private static int focusLosses, focusLossesAtStart;
        private static bool hooked;

        /// <summary>Sự kiện bắt đầu được phát. <paramref name="skip"/> khác null = lý do không tính vào tóm tắt.</summary>
        public static void Begin(MatchEvent e, string skip)
        {
            if (!hooked)
            {
                hooked = true;
                Application.focusChanged += hasFocus => { if (!hasFocus) focusLosses++; };
            }
            current = e;
            skipWhy = skip;
            focusLossesAtStart = focusLosses;
            startedAt = Time.realtimeSinceStartup;
        }

        /// <summary>Sự kiện phát xong (trước khi sự kiện kế tiếp bắt đầu).</summary>
        public static void End(MatchEvent e)
        {
            if (current == null || current != e) return;
            current = null;
            float ms = (Time.realtimeSinceStartup - startedAt) * 1000f;
            string why = skipWhy;
            if (why == null && focusLosses != focusLossesAtStart) why = "app mất tiêu điểm giữa chừng";
            string name = e.GetType().Name;
            float est = Estimate(e);
            Debug.Log($"{Prefix} {name} {ms:0} ms (pacing.ts: {est:0} ms){(why != null ? $" [BỎ QUA: {why}]" : "")}");
            if (why != null) return;
            if (!stats.TryGetValue(name, out var s)) stats[name] = s = new Stat();
            s.count++;
            s.sum += ms;
            s.max = Mathf.Max(s.max, ms);
        }

        /// <summary>Hết ván: in tóm tắt mỗi loại sự kiện rồi xoá số liệu.</summary>
        public static void Summary()
        {
            var names = new List<string>(stats.Keys);
            names.Sort();
            Debug.Log($"{Prefix} ===== TÓM TẮT VÁN: {names.Count} loại sự kiện =====");
            foreach (var n in names)
            {
                var s = stats[n];
                Debug.Log($"{Prefix} TÓM TẮT {n}: {s.count} lần, trung bình {s.sum / s.count:0} ms, lớn nhất {s.max:0} ms");
            }
            Reset();
        }

        /// <summary>Ván mới (không phải dựng lại bàn giữa ván): xoá số liệu ván trước.</summary>
        public static void Reset()
        {
            stats.Clear();
            current = null;
        }

        /// <summary>Số ước tính hiện có trong pacing.ts (eventMs) — sửa pacing.ts thì sửa theo cho dễ so.</summary>
        private static float Estimate(MatchEvent e)
        {
            switch (e)
            {
                case TurnStarted _: return 800f;
                case CardDrawn _: return 2200f;
                case AuctionWon _: return 2500f;
                case DiceRolled _: return 2450f;
                case CoinFlipped _: return 2700f;
                case TurnEnded _: return 300f;
                case Beat b: return Mathf.Round(b.seconds * 1000f);
                default: return 0f;
            }
        }
    }
}
#endif
