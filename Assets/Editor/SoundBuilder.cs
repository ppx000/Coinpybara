using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using Coinpybara.Audio;

namespace Coinpybara.EditorTools
{
    /// <summary>
    /// Âm thanh đợt 1 (Docs/HANDOFF_Coinpybara_AmThanh_Dot1.md):
    ///   • Coinpybara ▸ Âm thanh ▸ Dựng danh mục âm thanh — thiết lập import (Music: Streaming + Vorbis 70;
    ///     SFX / Voice: Decompress On Load + ADPCM + Force To Mono + Preload), DSP Buffer = Best latency, kiểm tra
    ///     khoảng lặng đầu file, tạo Assets/Data/SoundCatalog.asset lần đầu (chạy lại KHÔNG ghi đè).
    ///   • Coinpybara ▸ Âm thanh ▸ Cắt khoảng lặng — cắt lặng đầu file SFX / Voice (trên 10 ms, chừa 3 ms). Không cắt nhạc.
    /// </summary>
    internal static class SoundBuilder
    {
        private const string Who = "SoundBuilder";
        internal const string CatalogPath = "Assets/Data/SoundCatalog.asset";
        private const string MusicDir = "Assets/Audio/Music";
        private const string SfxDir = "Assets/Audio/SFX";
        private const string VoiceDir = "Assets/Audio/Voice";

        /// <summary>Ngưỡng "có tiếng": −40 dB so với đỉnh của file (mục 1b.1).</summary>
        private const float ThresholdDb = -40f;
        private const float MaxLeadMs = 10f, KeepLeadMs = 3f;
        /// <summary>Project Settings ▸ Audio ▸ DSP Buffer Size: Best latency.</summary>
        private const int BestLatencyBuffer = 256;

        // ============================================================
        //  MENU
        // ============================================================

        [MenuItem("Coinpybara/Âm thanh/Dựng danh mục âm thanh", false, 29)]
        private static void BuildCatalogMenu()
        {
            ApplyImportSettings();
            SetBestLatency();
            ReportLeadSilence();
            var cat = EnsureCatalog();
            if (cat == null) return;
            Debug.Log($"<color=#FFB347>[{Who}] Xong.</color> Danh mục {CatalogPath} ({cat.sounds.Count} âm). " +
                      "Chạy tiếp Coinpybara ▸ Dựng màn Loading + Đăng nhập để AudioService nhận danh mục.");
        }

        [MenuItem("Coinpybara/Âm thanh/Cắt khoảng lặng", false, 30)]
        private static void TrimMenu()
        {
            int cut = 0, total = 0;
            foreach (var path in Wavs(SfxDir, VoiceDir))
            {
                total++;
                if (TrimLead(path)) cut++;
            }
            AssetDatabase.Refresh();
            Debug.Log($"[{Who}] Cắt khoảng lặng: {cut}/{total} file SFX / Voice đã cắt (lặng đầu > {MaxLeadMs} ms, chừa {KeepLeadMs} ms). Nhạc không cắt.");
        }

        // ============================================================
        //  IMPORT + ĐỘ TRỄ
        // ============================================================

        private static IEnumerable<string> Wavs(params string[] dirs)
        {
            foreach (var dir in dirs)
            {
                if (!Directory.Exists(dir)) continue;
                foreach (var f in Directory.GetFiles(dir, "*.wav")) yield return f.Replace('\\', '/');
            }
        }

        private static void ApplyImportSettings()
        {
            foreach (var path in Wavs(MusicDir)) SetImport(path, music: true);
            foreach (var path in Wavs(SfxDir, VoiceDir)) SetImport(path, music: false);
        }

        private static void SetImport(string path, bool music)
        {
            var ai = AssetImporter.GetAtPath(path) as AudioImporter;
            if (ai == null) { Debug.LogError($"[{Who}] {path} không phải file âm thanh Unity nhận được."); return; }
            var s = ai.defaultSampleSettings;
            if (music)
            {
                s.loadType = AudioClipLoadType.Streaming;
                s.compressionFormat = AudioCompressionFormat.Vorbis;
                s.quality = 0.7f;
                s.preloadAudioData = false;
            }
            else
            {
                s.loadType = AudioClipLoadType.DecompressOnLoad;
                s.compressionFormat = AudioCompressionFormat.ADPCM;
                s.preloadAudioData = true;   // lần phát đầu không khựng vì nạp
            }
            bool changed = !Same(ai.defaultSampleSettings, s) || ai.forceToMono != !music || ai.loadInBackground;
            if (!changed) return;
            ai.defaultSampleSettings = s;
            ai.forceToMono = !music;
            ai.loadInBackground = false;
            ai.SaveAndReimport();
        }

        private static bool Same(AudioImporterSampleSettings a, AudioImporterSampleSettings b)
            => a.loadType == b.loadType && a.compressionFormat == b.compressionFormat
               && Mathf.Approximately(a.quality, b.quality) && a.preloadAudioData == b.preloadAudioData;

        private static void SetBestLatency()
        {
            var objs = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/AudioManager.asset");
            if (objs == null || objs.Length == 0) { Debug.LogError($"[{Who}] Không mở được ProjectSettings/AudioManager.asset."); return; }
            var so = new SerializedObject(objs[0]);
            var p = so.FindProperty("m_DSPBufferSize");
            if (p == null) { Debug.LogError($"[{Who}] AudioManager không có m_DSPBufferSize."); return; }
            if (p.intValue == BestLatencyBuffer) return;
            p.intValue = BestLatencyBuffer;
            so.ApplyModifiedProperties();
            AssetDatabase.SaveAssets();
            Debug.Log($"[{Who}] Project Settings ▸ Audio ▸ DSP Buffer Size = Best latency ({BestLatencyBuffer}).");
        }

        // ============================================================
        //  DANH MỤC (mục 2 bàn giao)
        // ============================================================

        /// <summary>
        /// Bài hoàn chỉnh của user (~3 phút, có đoạn kết nhỏ dần — bàn giao bản 18:04): không loop, còn 2 s thì phát lại
        /// từ đầu trên nguồn thứ hai và crossfade 2 s.
        /// </summary>
        private static readonly string[] SongIds = { "mus_menu", "mus_game_base" };
        private const float SongEndCrossfade = 2f;

        /// <summary>
        /// mus_game_base: 0–6,6 s đầu file gần như lặng (−50 dB, rồi lặng hẳn 4,25–6,25 s; tiếng đầu tiên ở 6,608 s —
        /// đo 24/11) → bắt đầu / nối vòng từ 6,6 s, không cắt file của user.
        /// </summary>
        private const float GameMusicStart = 6.6f;
        /// <summary>
        /// mus_minigame (RMS −21,8 dBFS) nhỏ hơn hai bài của user (−14,2 dBFS) 7,6 dB → −8 + 7,6 = −0,4 dB cho to bằng
        /// (user báo "bgm minigame tiếng bị nhỏ", 24/11).
        /// </summary>
        private const float OldMusicDb = -8f, MinigameMusicDb = -0.4f;

        /// <summary>
        /// Danh mục đã có: chỉ điền ô còn ở giá trị mặc định cũ (endCrossfade / startOffset = 0, âm lượng minigame = −8),
        /// không đụng ô user đã chỉnh.
        /// </summary>
        private static void FillMissing(SoundCatalog cat)
        {
            int filled = 0;
            foreach (var s in cat.sounds)
            {
                if (s == null) continue;
                if (System.Array.IndexOf(SongIds, s.id) >= 0 && s.endCrossfade <= 0f) { s.endCrossfade = SongEndCrossfade; filled++; }
                if (s.id == "mus_game_base" && s.startOffset <= 0f) { s.startOffset = GameMusicStart; filled++; }
                if (s.id == "mus_minigame" && Mathf.Approximately(s.volumeDb, OldMusicDb)) { s.volumeDb = MinigameMusicDb; filled++; }
            }
            if (filled == 0) return;
            EditorUtility.SetDirty(cat);
            AssetDatabase.SaveAssets();
            Debug.Log($"[{Who}] {CatalogPath}: cập nhật {filled} ô nhạc (nối bài {SongEndCrossfade} s, nhạc ván bắt đầu ở {GameMusicStart} s, " +
                      $"nhạc minigame {MinigameMusicDb} dB).");
        }

        private static SoundCatalog EnsureCatalog()
        {
            var cat = AssetDatabase.LoadAssetAtPath<SoundCatalog>(CatalogPath);
            if (cat != null)
            {
                FillMissing(cat);
                return cat;
            }

            var list = new List<SoundDef>();
            var missing = new List<string>();
            void Add(string dir, string id, SoundGroup group, bool voice, float db, float jitter, float cooldown, int max)
            {
                string path = $"{dir}/{id}.wav";
                var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
                if (clip == null) missing.Add(path);
                list.Add(new SoundDef { id = id, clips = new[] { clip }, group = group, voice = voice, volumeDb = db,
                                        pitchJitter = jitter, cooldown = cooldown, maxInstances = max });
            }

            Add(MusicDir, "mus_menu", SoundGroup.Music, false, -8f, 0f, 0f, 1);
            Add(MusicDir, "mus_game_base", SoundGroup.Music, false, -8f, 0f, 0f, 1);
            Add(MusicDir, "mus_minigame", SoundGroup.Music, false, MinigameMusicDb, 0f, 0f, 1);   // đoạn lặp liền mạch: endCrossfade 0
            foreach (var s in list)
            {
                if (System.Array.IndexOf(SongIds, s.id) >= 0) s.endCrossfade = SongEndCrossfade;
                if (s.id == "mus_game_base") s.startOffset = GameMusicStart;
            }
            Add(SfxDir, "ui_tap", SoundGroup.SFX, false, -6f, 4f, 0.05f, 1);
            Add(SfxDir, "ui_back", SoundGroup.SFX, false, -6f, 3f, 0.05f, 1);
            Add(SfxDir, "card_draw", SoundGroup.SFX, false, -3f, 4f, 0.05f, 2);
            // "Tới lượt bạn!" là giọng đọc: đi nguồn giọng đọc (hạ nhạc khi đọc, câu mới dừng câu cũ).
            Add(VoiceDir, "turn_you", SoundGroup.SFX, true, 0f, 0f, 0.5f, 1);
            for (int n = 1; n <= 6; n++) Add(VoiceDir, "vo_dice_" + n, SoundGroup.SFX, true, 0f, 2f, 0f, 1);
            Add(VoiceDir, "vo_coin_sap", SoundGroup.SFX, true, 0f, 2f, 0f, 1);
            Add(VoiceDir, "vo_coin_ngua", SoundGroup.SFX, true, 0f, 2f, 0f, 1);

            if (missing.Count > 0)
            {
                Debug.LogError($"[{Who}] Thiếu file âm thanh, chưa tạo danh mục: {string.Join(", ", missing)}");
                return null;
            }

            Directory.CreateDirectory(Path.GetDirectoryName(CatalogPath));
            cat = ScriptableObject.CreateInstance<SoundCatalog>();
            cat.sounds = list;
            AssetDatabase.CreateAsset(cat, CatalogPath);
            AssetDatabase.SaveAssets();
            Debug.Log($"[{Who}] Tạo {CatalogPath} theo bàn giao — sửa âm lượng / cooldown trong Inspector.");
            return cat;
        }

        // ============================================================
        //  KHOẢNG LẶNG ĐẦU FILE (mục 1b.1) — đọc / ghi thẳng file WAV
        // ============================================================

        private static void ReportLeadSilence()
        {
            var bad = new List<string>();
            foreach (var path in Wavs(SfxDir, VoiceDir))
            {
                var wav = Wav.Read(path);
                if (wav == null) continue;
                float ms = wav.LeadFrames() * 1000f / wav.sampleRate;
                if (ms > MaxLeadMs) bad.Add($"{Path.GetFileName(path)} ({ms:0} ms)");
            }
            if (bad.Count > 0)
                Debug.LogWarning($"[{Who}] Còn lặng đầu file > {MaxLeadMs} ms: {string.Join(", ", bad)} — chạy Coinpybara ▸ Âm thanh ▸ Cắt khoảng lặng.");
            else
                Debug.Log($"[{Who}] Khoảng lặng đầu file SFX / Voice đều ≤ {MaxLeadMs} ms.");
        }

        private static bool TrimLead(string path)
        {
            var wav = Wav.Read(path);
            if (wav == null) return false;
            int lead = wav.LeadFrames();
            if (lead * 1000f / wav.sampleRate <= MaxLeadMs) return false;
            int keep = Mathf.RoundToInt(KeepLeadMs / 1000f * wav.sampleRate);
            int start = Mathf.Max(0, lead - keep);
            wav.WriteFrom(path, start);
            Debug.Log($"[{Who}] {Path.GetFileName(path)}: bỏ {start * 1000f / wav.sampleRate:0} ms lặng đầu.");
            return true;
        }

        /// <summary>WAV PCM 16 / 24 bit hoặc float 32 bit. Định dạng khác thì báo lỗi.</summary>
        private sealed class Wav
        {
            public byte[] fmt;
            public int format, channels, sampleRate, bits;
            public byte[] data;

            private int FrameBytes => channels * bits / 8;
            private int Frames => data.Length / FrameBytes;

            public static Wav Read(string path)
            {
                var b = File.ReadAllBytes(path);
                if (b.Length < 12 || Tag(b, 0) != "RIFF" || Tag(b, 8) != "WAVE")
                {
                    Debug.LogError($"[{Who}] {path} không phải WAV.");
                    return null;
                }
                var w = new Wav();
                for (int o = 12; o + 8 <= b.Length;)
                {
                    string id = Tag(b, o);
                    int size = BitConverter.ToInt32(b, o + 4);
                    int body = o + 8;
                    size = Mathf.Min(size, b.Length - body);
                    if (id == "fmt ")
                    {
                        w.fmt = new byte[size];
                        Array.Copy(b, body, w.fmt, 0, size);
                        w.format = BitConverter.ToUInt16(b, body);
                        w.channels = BitConverter.ToUInt16(b, body + 2);
                        w.sampleRate = BitConverter.ToInt32(b, body + 4);
                        w.bits = BitConverter.ToUInt16(b, body + 14);
                        if (w.format == 0xFFFE && size >= 26) w.format = BitConverter.ToUInt16(b, body + 24);   // WAVE_FORMAT_EXTENSIBLE
                    }
                    else if (id == "data")
                    {
                        w.data = new byte[size];
                        Array.Copy(b, body, w.data, 0, size);
                    }
                    o = body + size + (size & 1);
                }
                bool ok = w.fmt != null && w.data != null && w.channels > 0 &&
                          ((w.format == 1 && (w.bits == 16 || w.bits == 24)) || (w.format == 3 && w.bits == 32));
                if (!ok)
                {
                    Debug.LogError($"[{Who}] {path}: chỉ đọc được WAV PCM 16/24 bit hoặc float 32 bit (file này format {w.format}, {w.bits} bit).");
                    return null;
                }
                return w;
            }

            private static string Tag(byte[] b, int o) => System.Text.Encoding.ASCII.GetString(b, o, 4);

            private float Sample(int i)
            {
                int o = i * bits / 8;
                switch (bits)
                {
                    case 16: return BitConverter.ToInt16(data, o) / 32768f;
                    case 24: return ((data[o] << 8 | data[o + 1] << 16 | data[o + 2] << 24) >> 8) / 8388608f;
                    default: return BitConverter.ToSingle(data, o);
                }
            }

            /// <summary>Số khung đầu file còn dưới ngưỡng −40 dB so với đỉnh.</summary>
            public int LeadFrames()
            {
                int n = Frames * channels;
                float peak = 0f;
                for (int i = 0; i < n; i++) peak = Mathf.Max(peak, Mathf.Abs(Sample(i)));
                if (peak <= 0f) return 0;
                float th = peak * Mathf.Pow(10f, ThresholdDb / 20f);
                for (int i = 0; i < n; i++)
                    if (Mathf.Abs(Sample(i)) >= th) return i / channels;
                return 0;
            }

            /// <summary>Ghi lại file từ khung <paramref name="startFrame"/> (giữ nguyên định dạng, bỏ các chunk phụ).</summary>
            public void WriteFrom(string path, int startFrame)
            {
                int off = startFrame * FrameBytes;
                int len = data.Length - off;
                using (var fs = new FileStream(path, FileMode.Create))
                using (var bw = new BinaryWriter(fs))
                {
                    bw.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));
                    bw.Write(4 + 8 + fmt.Length + (fmt.Length & 1) + 8 + len + (len & 1));
                    bw.Write(System.Text.Encoding.ASCII.GetBytes("WAVE"));
                    bw.Write(System.Text.Encoding.ASCII.GetBytes("fmt "));
                    bw.Write(fmt.Length);
                    bw.Write(fmt);
                    if ((fmt.Length & 1) == 1) bw.Write((byte)0);
                    bw.Write(System.Text.Encoding.ASCII.GetBytes("data"));
                    bw.Write(len);
                    bw.Write(data, off, len);
                    if ((len & 1) == 1) bw.Write((byte)0);
                }
            }
        }
    }
}
