using System.Collections;
using UnityEngine;
using Coinpybara.Audio;
using Coinpybara.Settings;

namespace Coinpybara.Loading
{
    /// <summary>
    /// Bước Loading (HANDOFF Cài đặt mục 2): tạo AudioService (giữ qua các scene) rồi áp dụng mọi cài đặt đã lưu —
    /// chất lượng, khung hình, âm lượng — trước khi vào màn hình chính.
    ///
    /// FMOD khởi tạo lỗi (rà lỗi 02/12 #36, user chốt): thử 3 lần cách nhau 1 giây; vẫn hỏng thì chạy tiếp không có tiếng (đã
    /// log). Lần qua màn Loading sau và lúc quay lại app từ nền thì AudioService thử lại. Trước đây ngoại lệ làm bước này chết
    /// giữa chừng, màn Loading đứng ở 99% không có hộp báo.
    /// </summary>
    public class SettingsApplyStep : ILoadStep
    {
        private const int Attempts = 3;
        private const float RetrySeconds = 1f;

        private readonly SoundCatalog catalog;

        public float Progress { get; private set; }
        public bool Done { get; private set; }

        public SettingsApplyStep(SoundCatalog catalog)
        {
            this.catalog = catalog;
        }

        public IEnumerator Run()
        {
            // Tìm sự kiện FMOD + nạp sẵn dữ liệu âm hiệu ứng / giọng đọc.
            for (int i = 0; i < Attempts && !AudioService.TryCreate(catalog); i++)
                if (i < Attempts - 1) yield return new WaitForSecondsRealtime(RetrySeconds);
            // Chờ nạp xong để lần phát đầu không khựng (nạp hỏng thì FMOD báo lỗi riêng, không chờ mãi; không có FMOD thì xong ngay).
            while (!AudioService.SamplesReady) yield return null;
            SettingsService.ApplyAll();
            // Nhạc menu vào ngay từ màn Loading (user 24/11). Sang màn hình chính cùng bài nên phát tiếp, không ngắt.
            AudioService.PlayMusic("mus_menu", 1f);
            Progress = 1f;
            Done = true;
        }
    }
}
