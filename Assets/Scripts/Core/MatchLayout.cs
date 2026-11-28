using System.Collections.Generic;
using UnityEngine;
using Coinpybara.Player;

namespace Coinpybara.Core
{
    /// <summary>
    /// Ghế ngồi theo số người trong bàn (2–4), dùng chung cho màn Hướng dẫn, Chơi với máy và ván online:
    /// 2 người → người chơi ghế 0 + một người ghế TRÊN (id 2) cho dễ nhìn; 3 người → ghế 0, 1, 3; 4 người → đủ 4 ghế.
    /// Ghế không dùng thì ẩn hẳn cả capybara lẫn khay.
    /// </summary>
    public static class MatchLayout
    {
        public static List<int> Seats(int players)
        {
            switch (Mathf.Clamp(players, 2, 4))
            {
                case 2:  return new List<int> { 0, 2 };
                case 3:  return new List<int> { 0, 1, 3 };
                default: return new List<int> { 0, 1, 2, 3 };
            }
        }

        public static void HideUnusedSeats(List<int> seats)
        {
            foreach (var st in Object.FindObjectsOfType<Player3DStation>(true))
            {
                if (seats.Contains(st.targetPlayerId)) continue;
                st.gameObject.SetActive(false);
                if (st.playerModel != null) st.playerModel.SetActive(false);
            }
        }
    }

    /// <summary>Số người của ván Chơi với máy chọn ở pop-up CHẾ ĐỘ (HANDOFF Chơi online bản 2 mục 5.1). Null = theo GameManager.</summary>
    public static class MatchSetup
    {
        public static int? OfflinePlayers;
        /// <summary>Chơi với máy vừa bấm ở màn hình chính: màn Loading nạp thẳng scene ván đấu (thanh chạy một mạch tới 100%).</summary>
        public static bool OfflinePending;
    }
}
