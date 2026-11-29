using UnityEngine;

namespace Coinpybara.Online
{
    /// <summary>
    /// Khoá ghép trận khi từ chối ghép (không bấm Sẵn sàng) — HANDOFF Chơi online bản 2 mục 2. Mức khoá (5 / 10 / 20 / 30
    /// phút, 6 tiếng không vi phạm thì về lại mốc đầu) do MÁY CHỦ tính (Server/worker/src/game/bans.ts); máy chỉ hiển thị.
    /// </summary>
    public static class MatchBanRules
    {
        /// <summary>"4:59" — phút:giây còn lại (làm tròn lên giây).</summary>
        public static string FormatLeft(MatchBan ban)
        {
            if (ban == null) return "0:00";
            int s = Mathf.Max(0, Mathf.CeilToInt((float)ban.Left.TotalSeconds));
            return $"{s / 60}:{s % 60:00}";
        }
    }
}
