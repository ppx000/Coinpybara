using System.Collections;
using UnityEngine;

namespace Coinpybara.Core
{
    /// <summary>
    /// Nối giữa LOGIC tung (GameManager phát lại DiceRolled / CoinFlipped của lõi) và HÌNH ẢNH ném (Dice3DView, CoinFlip3DView): bên
    /// hình ảnh báo "bắt đầu ném" và "đã nằm phẳng", bên logic chờ tới lúc nằm phẳng rồi mới lộ kết quả.
    ///
    /// Trước 28/10/2026 bên logic chờ một mốc cố định (xúc xắc 2,3s, đồng xu 2,2s): khối nằm yên sớm thì vẫn
    /// phải ngồi đợi. Giờ lộ kết quả đúng lúc khối dừng — mỗi lần tung nhanh hơn khoảng một giây.
    ///
    /// Không có view nào (scene thiếu [GameFX]...) thì không ai báo "bắt đầu", nên bên chờ đi tiếp ngay.
    /// Static như PresentationGate: tầng Core không phải biết tầng UI.
    /// </summary>
    public static class ThrowSync
    {
        public enum Kind { Dice, Coin }

        private static readonly int[] unsettled = new int[2];

        /// <summary>View nhận một cú ném vào hàng đợi.</summary>
        public static void Begin(Kind k) => unsettled[(int)k]++;

        /// <summary>Cú ném đó đã nằm phẳng (hoặc bị bỏ giữa chừng).</summary>
        public static void Settled(Kind k) => unsettled[(int)k] = Mathf.Max(0, unsettled[(int)k] - 1);

        public static bool AnyMoving(Kind k) => unsettled[(int)k] > 0;

        /// <summary>Đầu ván — phòng còn kẹt đếm từ ván trước.</summary>
        public static void Reset()
        {
            unsettled[0] = 0;
            unsettled[1] = 0;
        }

        /// <summary>Chờ mọi cú ném loại <paramref name="k"/> nằm phẳng, tối đa <paramref name="maxSeconds"/>.</summary>
        public static IEnumerator WaitSettled(Kind k, float maxSeconds)
        {
            float t = 0f;
            while (AnyMoving(k) && t < maxSeconds)
            {
                t += Time.deltaTime;
                yield return null;
            }
        }
    }
}
