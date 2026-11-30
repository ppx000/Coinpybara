namespace Coinpybara.Audio
{
    /// <summary>
    /// Mã âm → chỗ trong dự án FMOD (Docs/HANDOFF_Coinpybara_FMOD.md mục 4; Đợt 1, 30/11/2026). NGUỒN DUY NHẤT: AudioService
    /// dùng để tìm sự kiện lúc chạy, FmodBridge ghi vào danh mục JSON để script FMOD Studio (Fmod/Coinpybara/Scripts/
    /// coinpybara.js) dựng đúng chỗ. Đổi luật ở đây thì chạy lại menu xuất danh mục + script đồng bộ trong FMOD Studio.
    ///   • nhạc        → thư mục / bus Music, bank Music
    ///   • giọng đọc   → thư mục / bus Voice, bank Voice_vi (tách để sau thêm ngôn ngữ)
    ///   • ui_*        → thư mục / bus UI,    bank SFX
    ///   • còn lại     → thư mục / bus SFX,   bank SFX
    /// VCA (thanh trong Cài đặt): Music = bus Music + Ambience; SFX = bus SFX + UI + Voice.
    /// </summary>
    public static class FmodRoute
    {
        public const string MusicVca = "vca:/Music";
        public const string SfxVca = "vca:/SFX";

        public static string Folder(SoundDef d)
        {
            if (d.group == SoundGroup.Music) return "Music";
            if (d.voice) return "Voice";
            return d.id != null && d.id.StartsWith("ui_", System.StringComparison.Ordinal) ? "UI" : "SFX";
        }

        public static string Bus(SoundDef d) => Folder(d);

        public static string Bank(SoundDef d)
        {
            if (d.group == SoundGroup.Music) return "Music";
            return d.voice ? "Voice_vi" : "SFX";
        }

        public static string EventPath(SoundDef d) => $"event:/{Folder(d)}/{d.id}";
    }
}
