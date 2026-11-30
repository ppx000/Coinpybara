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
    ///   • Coinpybara ▸ Âm thanh ▸ Dựng danh mục âm thanh — đổi .ogg / .mp3 trong SFX / Voice sang .wav (30/11/2026), thiết lập
    ///     import (Music: Streaming + Vorbis 70; SFX / Voice: Decompress On Load + ADPCM + Force To Mono + Preload), DSP Buffer =
    ///     Best latency, kiểm tra khoảng lặng đầu file, tạo Assets/Data/SoundCatalog.asset lần đầu. Chạy lại KHÔNG ghi đè mục
    ///     đã có (âm lượng user chỉnh tay giữ nguyên); chỉ THÊM mục còn thiếu trong <see cref="UserPicks"/> (âm user chọn
    ///     30/11/2026 — Docs/AmThanh_LuaChon_30-11.md).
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
            int converted = ConvertToWav();
            if (converted > 0) Debug.Log($"[{Who}] Đổi {converted} file .ogg / .mp3 sang .wav (SFX / Voice).");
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

        /// <summary>
        /// Đổi .ogg / .mp3 trong SFX / Voice sang .wav PCM 16 bit cùng tên (giải mã bằng Unity — máy không có ffmpeg), rồi xoá
        /// file gốc. Để mọi âm hiệu ứng đi chung một đường: cắt khoảng lặng đầu file, đặt import, đo độ to. Trả số file đã đổi.
        /// Đã có .wav cùng tên thì không đổi (báo lỗi). Nhạc không đổi (Streaming + Vorbis đọc thẳng .ogg / .mp3 được).
        /// </summary>
        private static int ConvertToWav()
        {
            int n = 0;
            foreach (var dir in new[] { SfxDir, VoiceDir })
            {
                if (!Directory.Exists(dir)) continue;
                var files = new List<string>();
                files.AddRange(Directory.GetFiles(dir, "*.ogg"));
                files.AddRange(Directory.GetFiles(dir, "*.mp3"));
                foreach (var f in files)
                {
                    string src = f.Replace('\\', '/');
                    string dst = Path.ChangeExtension(src, ".wav").Replace('\\', '/');
                    if (File.Exists(dst)) { Debug.LogError($"[{Who}] Đã có {dst} — không đổi {src}. Xoá một trong hai file."); continue; }
                    var ai = AssetImporter.GetAtPath(src) as AudioImporter;
                    if (ai == null) { Debug.LogError($"[{Who}] {src} không phải file âm thanh Unity nhận được."); continue; }
                    // Giải mã nguyên vẹn: PCM, giữ số kênh (Force To Mono đặt sau, ở file .wav).
                    var s = ai.defaultSampleSettings;
                    s.loadType = AudioClipLoadType.DecompressOnLoad;
                    s.compressionFormat = AudioCompressionFormat.PCM;
                    s.preloadAudioData = true;
                    ai.defaultSampleSettings = s;
                    ai.forceToMono = false;
                    ai.loadInBackground = false;
                    ai.SaveAndReimport();
                    var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(src);
                    var data = clip != null && clip.LoadAudioData() ? new float[clip.samples * clip.channels] : null;
                    if (data == null || !clip.GetData(data, 0))
                    {
                        Debug.LogError($"[{Who}] Không giải mã được {src} — đổi tay sang .wav rồi chạy lại.");
                        continue;
                    }
                    // Đọc thông số TRƯỚC khi xoá file gốc: xoá xong thì clip bị huỷ (MissingReferenceException — lần chạy
                    // đầu 30/11/2026 dừng cả menu sau file đầu tiên).
                    string info = $"{clip.length:0.00} s, {clip.channels} kênh, {clip.frequency} Hz";
                    WriteWav16(dst, data, clip.channels, clip.frequency);
                    AssetDatabase.ImportAsset(dst);
                    AssetDatabase.DeleteAsset(src);
                    Debug.Log($"[{Who}] {Path.GetFileName(src)} → {Path.GetFileName(dst)} ({info}).");
                    n++;
                }
            }
            return n;
        }

        /// <summary>Ghi WAV PCM 16 bit từ mẫu float (−1…1, xen kẽ các kênh).</summary>
        private static void WriteWav16(string path, float[] samples, int channels, int rate)
        {
            int len = samples.Length * 2;
            using (var fs = new FileStream(path, FileMode.Create))
            using (var bw = new BinaryWriter(fs))
            {
                bw.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));
                bw.Write(36 + len);
                bw.Write(System.Text.Encoding.ASCII.GetBytes("WAVE"));
                bw.Write(System.Text.Encoding.ASCII.GetBytes("fmt "));
                bw.Write(16);
                bw.Write((short)1);
                bw.Write((short)channels);
                bw.Write(rate);
                bw.Write(rate * channels * 2);
                bw.Write((short)(channels * 2));
                bw.Write((short)16);
                bw.Write(System.Text.Encoding.ASCII.GetBytes("data"));
                bw.Write(len);
                foreach (float v in samples) bw.Write((short)Mathf.RoundToInt(Mathf.Clamp(v, -1f, 1f) * 32767f));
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

        // ------------------------------------------------------------
        //  ÂM USER CHỌN 30/11/2026 (Docs/AmThanh_LuaChon_30-11.md)
        // ------------------------------------------------------------

        /// <summary>Một âm hiệu ứng thêm vào danh mục.</summary>
        private sealed class Pick
        {
            public string id, file;
            /// <summary>
            /// Độ to mong muốn so với tiếng rút thẻ (card_draw, dB). null = dùng lại file của âm khác: lấy luôn
            /// <see cref="db"/>, không đo.
            /// </summary>
            public float? rel;
            public float db, jitter, cooldown;
            public int max;
        }

        private static Pick P(string id, float rel, float jitter, float cooldown, int max)
            => new Pick { id = id, file = id, rel = rel, jitter = jitter, cooldown = cooldown, max = max };

        private static Pick Reuse(string id, string file, float db, float jitter, float cooldown, int max)
            => new Pick { id = id, file = file, rel = null, db = db, jitter = jitter, cooldown = cooldown, max = max };

        /// <summary>
        /// Độ to tương đối, lệch cao độ (±%), cooldown, số bản chồng — mặc định ban đầu, user chỉnh tiếp trong Inspector
        /// (chạy lại menu không ghi đè). Khoảnh khắc lớn (thắng, Huyền thoại) bằng tiếng rút thẻ; âm lặp nhiều (xu, Ngọc,
        /// tích tắc) nhỏ hơn. Số bản chồng: xu 4, Ngọc 6 (LIMIT trên trang Âm thanh), bục trao giải 4 bậc.
        /// </summary>
        private static readonly Pick[] UserPicks =
        {
            P("quyt_gain", -3f, 4f, 0.05f, 2),
            P("gem_fly", -6f, 0f, 0f, 6),
            P("shop_buy", -2f, 0f, 0.2f, 1),
            P("gacha_shake", -4f, 0f, 0f, 1),
            P("gacha_drop", -5f, 5f, 0.03f, 4),
            P("gacha_rare", -1f, 0f, 0f, 1),
            P("gacha_legend", 0f, 0f, 0f, 1),
            P("chest_open", -2f, 0f, 0.2f, 1),
            P("medal", -2f, 0f, 0.1f, 2),
            P("dice_throw", -4f, 5f, 0.05f, 2),
            P("coin_flip", -4f, 4f, 0.05f, 2),
            P("auction_open", -3f, 0f, 0.2f, 1),
            P("bid_place", -4f, 0f, 0.05f, 2),
            P("bid_tick", -9f, 0f, 0.3f, 1),
            P("coin_gain", -6f, 4f, 0.03f, 4),
            P("coin_lose", -5f, 4f, 0.1f, 2),
            P("relic_gain", -2f, 0f, 0.1f, 2),
            P("relic_lose", -2f, 0f, 0.2f, 1),
            P("claw", -4f, 0f, 0.3f, 1),
            P("freeze", -3f, 0f, 0.1f, 2),
            P("jail_in", -2f, 0f, 0.1f, 2),
            P("mini_lose", -3f, 0f, 0.5f, 1),
            P("game_win", 0f, 0f, 1f, 1),
            P("podium_step", -4f, 0f, 0f, 4),
            // Dùng lại file sẵn có (user chọn): tab, công tắc (tạm) = tiếng bấm nút; không ai mua = tiếng rút thẻ.
            Reuse("ui_tab", "ui_tap", -6f, 4f, 0.05f, 1),
            Reuse("ui_toggle", "ui_tap", -6f, 4f, 0.05f, 1),
            Reuse("auction_none", "card_draw", -3f, 4f, 0.05f, 2),
        };

        /// <summary>Âm lượng nhỏ nhất builder tự đặt (file quá to so với tiếng rút thẻ).</summary>
        private const float MinAutoDb = -24f;
        /// <summary>Cửa sổ đo độ to: RMS lớn nhất trên mỗi 50 ms (âm hiệu ứng ngắn — đo cả file thì đuôi dài kéo số xuống).</summary>
        private const float LoudWindow = 0.05f;

        /// <summary>
        /// Thêm vào danh mục các âm trong <see cref="UserPicks"/> chưa có (mục đã có giữ nguyên). Âm lượng ban đầu = độ to của
        /// tiếng rút thẻ (đo + âm lượng của mục card_draw) + rel − độ to đo được của file, kẹp trong [−24, 0] dB.
        /// </summary>
        private static void AddUserPicks(SoundCatalog cat)
        {
            float? cardLoud = Loudness($"{SfxDir}/card_draw.wav");
            var card = cat.Find("card_draw");
            float? reference = cardLoud.HasValue ? cardLoud.Value + (card != null ? card.volumeDb : -3f) : (float?)null;
            if (reference == null) Debug.LogError($"[{Who}] Không đo được {SfxDir}/card_draw.wav — âm mới để 0 dB, chỉnh tay trong Inspector.");

            var added = new List<string>();
            var missing = new List<string>();
            foreach (var p in UserPicks)
            {
                if (cat.Find(p.id) != null) continue;
                string path = $"{SfxDir}/{p.file}.wav";
                var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
                if (clip == null) { missing.Add(path); continue; }
                float db = p.db;
                if (p.rel.HasValue)
                {
                    float? loud = Loudness(path);
                    if (reference.HasValue && loud.HasValue)
                    {
                        float want = reference.Value + p.rel.Value - loud.Value;
                        // Âm lượng trong danh mục tối đa 0 dB: file nhỏ quá thì khuếch đại thẳng vào file (một lần, lúc thêm
                        // mục), giữ đỉnh ≤ −1 dBFS cho khỏi vỡ tiếng.
                        if (want > 0f && Boost(path, want, out float got))
                        {
                            want -= got;
                            clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
                            if (want > 0.5f) Debug.LogWarning($"[{Who}] {p.id}: đã khuếch đại hết mức ({got:0.0} dB), vẫn nhỏ hơn mong muốn {want:0.0} dB.");
                        }
                        db = Mathf.Clamp(Mathf.Round(want * 2f) / 2f, MinAutoDb, 0f);
                    }
                    else db = 0f;
                }
                cat.sounds.Add(new SoundDef { id = p.id, clips = new[] { clip }, group = SoundGroup.SFX, voice = false, volumeDb = db,
                                              pitchJitter = p.jitter, cooldown = p.cooldown, maxInstances = p.max });
                added.Add($"{p.id} ({db:0.#} dB)");
            }
            if (missing.Count > 0) Debug.LogError($"[{Who}] Thiếu file, chưa thêm vào danh mục: {string.Join(", ", missing)}");
            if (added.Count == 0) return;
            EditorUtility.SetDirty(cat);
            AssetDatabase.SaveAssets();
            Debug.Log($"[{Who}] {CatalogPath}: thêm {added.Count} âm — {string.Join(", ", added)}. Chỉnh âm lượng trong Inspector nếu cần.");
        }

        /// <summary>Đỉnh tối đa sau khi khuếch đại (dBFS).</summary>
        private const float BoostCeilingDb = -1f;

        /// <summary>
        /// Khuếch đại file WAV thêm tối đa <paramref name="wantDb"/> dB, không để đỉnh vượt −1 dBFS; ghi đè file rồi nạp lại.
        /// <paramref name="gotDb"/> = số dB đã tăng. false = không đọc được hoặc không còn chỗ tăng.
        /// </summary>
        private static bool Boost(string path, float wantDb, out float gotDb)
        {
            gotDb = 0f;
            var w = Wav.Read(path);
            if (w == null) return false;
            gotDb = Mathf.Min(wantDb, BoostCeilingDb - w.PeakDb());
            if (gotDb < 0.1f) { gotDb = 0f; return false; }
            w.Gain(gotDb);
            w.WriteFrom(path, 0);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            Debug.Log($"[{Who}] {Path.GetFileName(path)}: khuếch đại {gotDb:0.0} dB (đỉnh ≤ {BoostCeilingDb} dBFS).");
            return true;
        }

        /// <summary>Độ to của file WAV (dBFS): RMS lớn nhất trên cửa sổ 50 ms, trộn các kênh. null = không đọc được.</summary>
        private static float? Loudness(string path)
        {
            if (!File.Exists(path)) return null;
            var w = Wav.Read(path);
            return w?.PeakRmsDb(LoudWindow);
        }

        private static SoundCatalog EnsureCatalog()
        {
            var cat = AssetDatabase.LoadAssetAtPath<SoundCatalog>(CatalogPath);
            if (cat != null)
            {
                FillMissing(cat);
                AddUserPicks(cat);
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
            AddUserPicks(cat);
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

            /// <summary>Đỉnh tuyệt đối của mọi mẫu (dBFS).</summary>
            public float PeakDb()
            {
                int n = Frames * channels;
                float peak = 0f;
                for (int i = 0; i < n; i++) peak = Mathf.Max(peak, Mathf.Abs(Sample(i)));
                return peak <= 0f ? -96f : 20f * Mathf.Log10(peak);
            }

            /// <summary>Nhân mọi mẫu với <paramref name="db"/> dB (giữ định dạng; kẹp ở ±1).</summary>
            public void Gain(float db)
            {
                float g = Mathf.Pow(10f, db / 20f);
                int n = Frames * channels;
                for (int i = 0; i < n; i++)
                {
                    float v = Mathf.Clamp(Sample(i) * g, -1f, 1f);
                    int o = i * bits / 8;
                    switch (bits)
                    {
                        case 16:
                            short s16 = (short)Mathf.RoundToInt(v * 32767f);
                            data[o] = (byte)s16; data[o + 1] = (byte)(s16 >> 8);
                            break;
                        case 24:
                            int s24 = Mathf.RoundToInt(v * 8388607f);
                            data[o] = (byte)s24; data[o + 1] = (byte)(s24 >> 8); data[o + 2] = (byte)(s24 >> 16);
                            break;
                        default:
                            var f = BitConverter.GetBytes(v);
                            Array.Copy(f, 0, data, o, 4);
                            break;
                    }
                }
            }

            /// <summary>RMS lớn nhất (dBFS) trên các cửa sổ <paramref name="windowSeconds"/> giây, trộn các kênh về một.</summary>
            public float PeakRmsDb(float windowSeconds)
            {
                int frames = Frames;
                if (frames <= 0) return -96f;
                int win = Mathf.Clamp(Mathf.RoundToInt(windowSeconds * sampleRate), 1, frames);
                var sq = new double[frames + 1];   // tổng cộng dồn bình phương
                for (int f = 0; f < frames; f++)
                {
                    float m = 0f;
                    for (int c = 0; c < channels; c++) m += Sample(f * channels + c);
                    m /= channels;
                    sq[f + 1] = sq[f] + (double)m * m;
                }
                double best = 0d;
                for (int f = win; f <= frames; f++) best = Math.Max(best, (sq[f] - sq[f - win]) / win);
                return best <= 1e-10 ? -96f : 10f * (float)Math.Log10(best);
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
