using System.Collections.Generic;
using UnityEngine;

namespace Coinpybara.Loading
{
    /// <summary>
    /// Hai bộ câu ngẫu nhiên của màn Loading:
    ///   statusLines — dòng trạng thái ngay dưới thanh, tự đổi sau mỗi khoảng thời gian.
    ///   tips        — câu "Mẹo:" ở đáy màn hình, đổi mỗi lần người chơi chạm màn hình.
    /// Sửa thẳng trong Inspector; builder chỉ điền câu mặc định khi danh sách đang trống.
    /// </summary>
    [CreateAssetMenu(fileName = "LoadingTips", menuName = "Coinpybara/Loading Tips")]
    public class LoadingTips : ScriptableObject
    {
        public static readonly string[] DefaultStatusLines =
        {
            "Đang xáo bài...",
            "Đang đếm xu...",
            "Đang mở phiên đấu giá...",
            "Đang lau bóng bảo vật...",
            "Đang gọt quýt...",
            "Đang đánh thức capy...",
            "Đang lắc xúc xắc...",
            "Đang tung đồng xu...",
            "Đang mài búa đấu giá...",
            "Đang pha nước ấm cho capy...",
            "Đang giấu thẻ Huyền Bí...",
            "Đang thổi phồng đám mây...",
            "Đang in tiền xu mới...",
            "Đang dựng sạp chợ đen...",
        };

        // Mỗi câu tối đa ~70 ký tự để vừa một dòng ở cỡ chữ 30. Chỉ nhắc cơ chế có thật trong game.
        public static readonly string[] DefaultTips =
        {
            "Mẹo: Trả giá vào phút chót có thể giúp bạn giật được món hời!",
            "Mẹo: Gom đủ 6 bảo vật là thành Coinpybara tối thượng!",
            "Mẹo: Đầu mỗi vòng ai cũng nhận 2 xu, đừng vung tay hết sạch nhé!",
            "Mẹo: Thẻ Huyền Bí úp mặt khi đấu giá, mua xong mới biết quà hay họa!",
            "Mẹo: Thẻ Minigame không cần đấu giá, cả bàn cùng chơi luôn!",
            "Mẹo: Mỗi lượt trả giá có 18 giây, hết giờ là tính bỏ cuộc đó!",
            "Mẹo: Đang ngồi tù thì không được đấu giá, coi chừng thẻ Cảnh sát!",
            "Mẹo: Chợ đen cho bạn bốc thêm một thẻ mà chỉ mình bạn được mua.",
            "Mẹo: Vận mệnh ra Sấp thì mỗi đối thủ nộp 3 xu, ra Ngửa thì đi tù!",
            "Mẹo: Giữ bảo vật cẩn thận, thẻ Cướp kho bạc có thể cuỗm mất đấy!",
            "Mẹo: Biết lúc nào nên bỏ cuộc cũng là một chiến thuật hay!",
            "Mẹo: Chưa rành luật? Vào Hướng dẫn để capy chỉ bài cho nhé!",
            "Mẹo: Hoàn thành Hướng dẫn để nhận Quýt và mở thêm chế độ mới!",
            "Mẹo: Capybara hiền với mọi loài, nhưng lên sàn đấu giá thì hết hiền!",
            "Mẹo: Capy ngâm nước ấm là đang nghĩ chiến thuật, không phải lười đâu!",
        };

        [Tooltip("Dòng trạng thái dưới thanh loading, tự đổi theo thời gian.")]
        public List<string> statusLines = new List<string>();

        [Tooltip("Câu mẹo ở đáy màn hình, đổi mỗi lần chạm màn hình.")]
        public List<string> tips = new List<string>();

        /// <summary>Unity gọi khi tạo asset từ menu Create hoặc bấm Reset trong Inspector.</summary>
        private void Reset() => FillDefaults();

        /// <summary>Điền câu mặc định vào danh sách nào đang trống. Trả về true nếu có điền.</summary>
        public bool FillDefaults()
        {
            bool changed = false;
            if (statusLines.Count == 0) { statusLines.AddRange(DefaultStatusLines); changed = true; }
            if (tips.Count == 0) { tips.AddRange(DefaultTips); changed = true; }
            return changed;
        }

        /// <summary>Chỉ số ngẫu nhiên trong [0, count), khác <paramref name="current"/> nếu có thể (current &lt; 0: chưa chọn câu nào).</summary>
        public static int PickOther(int count, int current)
        {
            if (count <= 1) return 0;
            if (current < 0 || current >= count) return Random.Range(0, count);
            int i = Random.Range(0, count - 1);
            return i >= current ? i + 1 : i;
        }
    }
}
