using System.Collections;
using Coinpybara.Net;

namespace Coinpybara.Loading
{
    /// <summary>
    /// Bước BẮT BUỘC của màn Loading (Docs/KeHoach_CauHinhMayChu.md Đợt 3): tải cấu hình game từ máy chủ (<see cref="GameConfig"/> — giá món,
    /// ưu đãi, Rung Cây, mốc + thưởng nhiệm vụ / thành tựu…). Chưa có cấu hình thì không vào màn hình chính; <see cref="Failed"/> → hộp
    /// MẤT KẾT NỐI (chung với giờ máy chủ / state), THỬ LẠI gọi <see cref="Retry"/>. Lời từ chối chung (bảo trì, bắt cập nhật…):
    /// ServerRefusal đã đưa về màn Loading — bước chỉ dừng im.
    /// Đã có cấu hình từ lần Loading trước trong cùng lần mở game (vào ván, về menu sau ván…) thì xong ngay, và hỏi lại ngầm
    /// (If-None-Match: không đổi thì máy chủ trả 304).
    /// </summary>
    public class ConfigStep : ILoadStep
    {
        public float Progress { get; private set; }
        public bool Done { get; private set; }
        /// <summary>Lần tải vừa rồi hỏng (mất mạng / máy chủ lỗi / trả sai dạng) — chờ THỬ LẠI.</summary>
        public bool Failed { get; private set; }

        public IEnumerator Run()
        {
            Ask();
            while (!Done) yield return null;
        }

        public void Retry()
        {
            if (Done || !Failed) return;
            Ask();
        }

        private void Ask()
        {
            Failed = false;
            if (GameConfig.Loaded)
            {
                GameConfig.Refresh();   // ngầm: màn nào mở sau sẽ thấy bản mới
                Finish();
                return;
            }
            GameConfig.Refresh(status =>
            {
                switch (status)
                {
                    case GameConfig.Status.Ok: Finish(); break;
                    case GameConfig.Status.Failed: Failed = true; break;
                    // Refused: scene đang được nạp lại — dừng im.
                }
            });
        }

        private void Finish()
        {
            Progress = 1f;
            Done = true;
        }
    }
}
