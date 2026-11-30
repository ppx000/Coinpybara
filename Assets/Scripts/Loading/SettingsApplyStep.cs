using System.Collections;
using UnityEngine.Audio;
using Coinpybara.Audio;
using Coinpybara.Settings;

namespace Coinpybara.Loading
{
    /// <summary>
    /// Bước Loading (HANDOFF Cài đặt mục 2): tạo AudioService (giữ qua các scene) rồi áp dụng mọi cài đặt đã lưu —
    /// chất lượng, khung hình, âm lượng — trước khi vào màn hình chính.
    /// </summary>
    public class SettingsApplyStep : ILoadStep
    {
        private readonly AudioMixer mixer;
        private readonly SoundCatalog catalog;

        public float Progress { get; private set; }
        public bool Done { get; private set; }

        public SettingsApplyStep(AudioMixer mixer, SoundCatalog catalog)
        {
            this.mixer = mixer;
            this.catalog = catalog;
        }

        public IEnumerator Run()
        {
            // FMOD (Đợt 1, 30/11/2026): mixer Unity không còn dùng — Đợt 4 dọn hẳn (ô mixer trên màn Loading, MainMixer.mixer).
            AudioService.Create(catalog);   // tìm sự kiện FMOD + nạp sẵn dữ liệu âm hiệu ứng / giọng đọc
            // Chờ nạp xong để lần phát đầu không khựng (nạp hỏng thì FMOD báo lỗi riêng, không chờ mãi).
            while (!AudioService.SamplesReady) yield return null;
            SettingsService.ApplyAll();
            // Nhạc menu vào ngay từ màn Loading (user 24/11). Sang màn hình chính cùng bài nên phát tiếp, không ngắt.
            AudioService.PlayMusic("mus_menu", 1f);
            Progress = 1f;
            Done = true;
            yield break;
        }
    }
}
