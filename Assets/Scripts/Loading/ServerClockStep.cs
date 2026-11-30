using System.Collections;
using Coinpybara.Net;
using Coinpybara.Shop;

namespace Coinpybara.Loading
{
    /// <summary>
    /// Bước BẮT BUỘC của màn Loading (Đợt 5, user chốt 30/11/2026): lấy giờ máy chủ cho <see cref="ShopClock"/> (quà ngày,
    /// nhiệm vụ ngày, chuỗi ngày, Rung Cây đều tính theo giờ máy chủ). Không có mạng thì không vào game:
    /// <see cref="Failed"/> → LoadingScreenController hiện hộp MẤT KẾT NỐI, THỬ LẠI gọi <see cref="Retry"/>.
    /// Đã có giờ máy chủ từ trước (lần Loading sau trong cùng lần mở game: vào ván, Chơi với máy…) thì xong ngay.
    /// </summary>
    public class ServerClockStep : ILoadStep
    {
        public float Progress { get; private set; }
        /// <summary>Đã có giờ máy chủ.</summary>
        public bool Done { get; private set; }
        /// <summary>Lần hỏi vừa rồi hỏng (mất mạng / máy chủ lỗi) — chờ THỬ LẠI.</summary>
        public bool Failed { get; private set; }

        public IEnumerator Run()
        {
            Ask();
            while (!Done) yield return null;
        }

        public void Retry()
        {
            if (Done) return;
            Ask();
        }

        private void Ask()
        {
            Failed = false;
            if (ShopClock.Synced) { Finish(); return; }
            ServerClock.Sync(ok =>
            {
                if (ok) Finish();
                else Failed = true;
            });
        }

        private void Finish()
        {
            Progress = 1f;
            Done = true;
        }
    }
}
