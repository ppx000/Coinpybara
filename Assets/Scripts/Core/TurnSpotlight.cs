using System;
using System.Collections.Generic;
using Coinpybara.Player;

namespace Coinpybara.Core
{
    /// <summary>
    /// Ai đang được "chiếu đèn" ngay lúc này — dùng cho cả viền sáng bảng góc màn hình
    /// (<c>PlayerSlotUI</c>) lẫn mô hình + khay 3D (<c>Player3DStation</c>).
    ///
    /// Lý do phải có: lượt đi và tiêu điểm KHÔNG phải một thứ. Người rút bài là A, nhưng
    /// người thắng đấu giá và ngồi tung xúc xắc lại là B. Trước đây hai view chỉ nghe
    /// <c>OnTurnStarted</c> / <c>OnNextBidderTurn</c>, nên suốt cả chuỗi tung xúc xắc của B
    /// thì màn hình vẫn đang sáng ở A — sai người.
    ///
    /// Dùng kiểu chồng (stack) vì các khoảnh khắc có thể lồng nhau: giải thẻ của B, trong đó
    /// có minigame bắt C tung xúc xắc. Đẩy vào lúc bắt đầu, lấy ra lúc kết thúc, và luôn để
    /// trong <c>finally</c> để coroutine bị huỷ giữa chừng không làm kẹt đèn.
    /// </summary>
    public static class TurnSpotlight
    {
        /// <summary>Bắn mỗi khi tiêu điểm đổi. View tự đọc lại <see cref="CurrentId"/>.</summary>
        public static event Action OnChanged;

        private static readonly List<int> stack = new List<int>();

        /// <summary>Id người đang được chiếu đèn, hoặc -1 nếu đang không ai cả (theo lượt bình thường).</summary>
        public static int CurrentId => (stack.Count > 0) ? stack[stack.Count - 1] : -1;

        /// <summary>Đang có khoảnh khắc riêng đè lên lượt đi hay không.</summary>
        public static bool HasFocus => stack.Count > 0;

        public static void Push(PlayerController player)
        {
            if (player == null) return;
            stack.Add(player.playerId);
            OnChanged?.Invoke();
        }

        public static void Pop()
        {
            if (stack.Count == 0) return;
            stack.RemoveAt(stack.Count - 1);
            OnChanged?.Invoke();
        }

        /// <summary>Gọi khi bắt đầu ván mới — phòng trường hợp ván trước có coroutine chết giữa chừng.</summary>
        public static void Reset()
        {
            if (stack.Count == 0) return;
            stack.Clear();
            OnChanged?.Invoke();
        }
    }
}
