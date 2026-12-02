using System;
using UnityEngine;

namespace Coinpybara.Settings
{
    /// <summary>
    /// Cài đặt của MÁY (Docs/HANDOFF_Coinpybara_CaiDat.md mục 6): PlayerPrefs tiền tố <c>coinpybara.set.*</c>.
    /// Không thuộc tài khoản — PlayerProfile.ResetAll / Xoá tài khoản không đụng tới.
    ///
    /// Đổi một giá trị là ghi ngay vào PlayerPrefs (bộ nhớ) và báo <see cref="Changed"/>; đồ họa áp dụng luôn.
    /// Âm lượng do AudioService nghe <see cref="Changed"/> mà đặt. Ghi xuống đĩa (<see cref="Save"/>) ngay khi đổi,
    /// riêng thanh trượt chỉ ghi khi thả tay (SettingsSlider) — lúc kéo vẫn áp dụng liên tục.
    /// </summary>
    public static class SettingsService
    {
        private const string Prefix = "coinpybara.set.";
        private const string KMusicVol = Prefix + "musicVol";
        private const string KMusicMuted = Prefix + "musicMuted";
        private const string KSfxVol = Prefix + "sfxVol";
        private const string KSfxMuted = Prefix + "sfxMuted";
        private const string KVibrate = Prefix + "vibrate";
        private const string KQuality = Prefix + "quality";
        private const string KFps = Prefix + "fps";
        private const string KNotify = Prefix + "notify";
        private const string KLang = Prefix + "lang";

        /// <summary>Có giá trị nào đổi (âm lượng, đồ họa, rung, thông báo, ngôn ngữ).</summary>
        public static event Action Changed;

        // ============================================================
        //  ÂM THANH
        // ============================================================

        public static int MusicVolume
        {
            get => Mathf.Clamp(PlayerPrefs.GetInt(KMusicVol, 80), 0, 100);
            set => SetInt(KMusicVol, Mathf.Clamp(value, 0, 100), false);
        }

        public static bool MusicMuted
        {
            get => PlayerPrefs.GetInt(KMusicMuted, 0) == 1;
            set => SetInt(KMusicMuted, value ? 1 : 0, true);
        }

        public static int SfxVolume
        {
            get => Mathf.Clamp(PlayerPrefs.GetInt(KSfxVol, 100), 0, 100);
            set => SetInt(KSfxVol, Mathf.Clamp(value, 0, 100), false);
        }

        public static bool SfxMuted
        {
            get => PlayerPrefs.GetInt(KSfxMuted, 0) == 1;
            set => SetInt(KSfxMuted, value ? 1 : 0, true);
        }

        public static bool Vibrate
        {
            get => PlayerPrefs.GetInt(KVibrate, 1) == 1;
            set => SetInt(KVibrate, value ? 1 : 0, true);
        }

        /// <summary>Âm lượng 0–100 → dB (mục 5.1; AudioService đổi sang mức tuyến tính cho VCA FMOD): 0 hoặc tắt tiếng = −80.</summary>
        public static float ToDecibel(int volume, bool muted)
            => volume <= 0 || muted ? -80f : 20f * Mathf.Log10(volume / 100f);

        // ============================================================
        //  ĐỒ HỌA
        // ============================================================

        /// <summary>0 Thấp (Performant) · 1 Vừa (Balanced) · 2 Cao (High Fidelity) — thứ tự trong QualitySettings.</summary>
        public static int Quality
        {
            get
            {
                if (!PlayerPrefs.HasKey(KQuality)) PlayerPrefs.SetInt(KQuality, DeviceDefaultQuality());
                return Mathf.Clamp(PlayerPrefs.GetInt(KQuality), 0, 2);
            }
            set
            {
                SetInt(KQuality, Mathf.Clamp(value, 0, 2), true);
                ApplyGraphics();
            }
        }

        /// <summary>30 hoặc 60 hình/giây.</summary>
        public static int FrameRate
        {
            get => PlayerPrefs.GetInt(KFps, 60) == 30 ? 30 : 60;
            set
            {
                SetInt(KFps, value == 30 ? 30 : 60, true);
                ApplyGraphics();
            }
        }

        /// <summary>
        /// Chọn sẵn lần đầu (mục 4.2, chỗ tự quyết): RAM dưới 3 GB → Thấp, dưới 6 GB → Vừa, còn lại → Cao.
        /// Editor và PC luôn Cao.
        /// </summary>
        public static int DeviceDefaultQuality()
        {
            if (Application.isEditor || !Application.isMobilePlatform) return 2;
            int mb = SystemInfo.systemMemorySize;
            if (mb < 3 * 1024) return 0;
            if (mb < 6 * 1024) return 1;
            return 2;
        }

        public static void ApplyGraphics()
        {
            int level = Quality;
            if (level >= QualitySettings.names.Length)
                Debug.LogError($"[SettingsService] QualitySettings chỉ có {QualitySettings.names.Length} mức, không có mức {level}.");
            else
                QualitySettings.SetQualityLevel(level, true);
            // Đặt sau SetQualityLevel: đổi mức chất lượng có thể ghi đè vSyncCount của mức đó.
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = FrameRate;
        }

        // ============================================================
        //  CHUNG
        // ============================================================

        public static bool Notifications
        {
            get => PlayerPrefs.GetInt(KNotify, 1) == 1;
            set => SetInt(KNotify, value ? 1 : 0, true);
        }

        /// <summary>Ngôn ngữ có trong game. Thêm ngôn ngữ: thêm một dòng, đặt available = true khi đã có bản dịch.</summary>
        public static readonly LanguageOption[] Languages =
        {
            new LanguageOption("vi", "Tiếng Việt", true),
            new LanguageOption("en", "English", false),
        };

        public static string Language
        {
            get => PlayerPrefs.GetString(KLang, "vi");
            set
            {
                PlayerPrefs.SetString(KLang, value);
                Save();
                Changed?.Invoke();
            }
        }

        public static LanguageOption CurrentLanguage
        {
            get
            {
                string code = Language;
                foreach (var l in Languages) if (l.code == code) return l;
                return Languages[0];
            }
        }

        // ============================================================

        /// <summary>Áp dụng mọi cài đặt (bước Loading lúc mở game): đồ họa ngay, âm lượng qua Changed.</summary>
        public static void ApplyAll()
        {
            ApplyGraphics();
            Changed?.Invoke();
        }

        public static void Save() => PlayerPrefs.Save();

        private static void SetInt(string key, int value, bool save)
        {
            PlayerPrefs.SetInt(key, value);
            if (save) Save();
            Changed?.Invoke();
        }
    }

    public readonly struct LanguageOption
    {
        public readonly string code;
        public readonly string name;
        public readonly bool available;

        public LanguageOption(string code, string name, bool available)
        {
            this.code = code;
            this.name = name;
            this.available = available;
        }
    }
}
