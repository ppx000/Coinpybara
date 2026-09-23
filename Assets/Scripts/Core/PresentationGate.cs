using UnityEngine;

namespace Coinpybara.Core
{
    /// <summary>
    /// Chốt chặn giữa LOGIC và HÌNH ẢNH.
    ///
    /// Logic game chạy gần như tức thời: `DiceManager` tung xong 3 lượt trong 1,5 giây rồi
    /// gọi sang lượt kế. Nhưng hoạt ảnh cục xúc xắc mất khoảng 3 giây MỖI lượt — nên người
    /// chơi thấy thẻ mới được rút ra trong lúc xúc xắc còn đang lăn.
    ///
    /// Bất kỳ view nào đang trình diễn một thứ người chơi CẦN xem xong thì giữ chốt này;
    /// `GameManager` đợi nhả hết chốt rồi mới sang lượt.
    ///
    /// Cố ý làm static thay vì singleton MonoBehaviour: tầng Core không phải biết tầng UI
    /// là gì, và view nào cũng giữ chốt được mà không cần kéo thả tham chiếu.
    /// </summary>
    public static class PresentationGate
    {
        private static int holds;

        /// <summary>Đang có hoạt ảnh cần xem cho xong.</summary>
        public static bool IsBusy => holds > 0;

        public static void Acquire()
        {
            holds++;
        }

        public static void Release()
        {
            holds = Mathf.Max(0, holds - 1);
        }

        /// <summary>Gọi khi bắt đầu ván mới — phòng trường hợp có chốt bị kẹt do coroutine bị huỷ giữa chừng.</summary>
        public static void Reset()
        {
            holds = 0;
        }
    }
}
