using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using FMOD.Studio;
using FMODUnity;
using Coinpybara.Settings;
using STOP_MODE = FMOD.Studio.STOP_MODE;

namespace Coinpybara.Audio
{
    /// <summary>
    /// Âm thanh của game, phát bằng FMOD (Đợt 1 chuyển FMOD, 30/11/2026 — Docs/HANDOFF_Coinpybara_FMOD.md; trước đó Unity
    /// Audio, Phụ lục 32 + HANDOFF Âm thanh đợt 1). Sống suốt phiên chơi (DontDestroyOnLoad), tạo từ bước Loading
    /// (SettingsApplyStep).
    ///
    /// Gọi theo mã trong <see cref="SoundCatalog"/>: <c>AudioService.Play("card_draw")</c>, <c>AudioService.PlayMusic("mus_menu", 1f)</c>
    /// — tên hàm giữ nguyên như bản Unity Audio. Mỗi mã là một sự kiện FMOD (<see cref="FmodRoute.EventPath"/>), dựng bằng
    /// script trong FMOD Studio từ chính danh mục này (menu Coinpybara ▸ Âm thanh ▸ FMOD: nối dự án + xuất danh mục).
    ///
    /// Đợt 1 = "nghe y như cũ": FMOD lo phát, bus, VCA, bank; thông số từng âm vẫn đọc từ SoundCatalog và áp lúc phát —
    /// âm lượng (+ extraDb), lệch cao độ, cooldown, số bản chồng (bản cũ nhất bị thay), giọng đọc một kênh (câu mới dừng câu
    /// cũ), hạ nhạc 4 dB khi đọc, nhạc crossfade equal-power, bài hoàn chỉnh nối lại từ đầu lúc còn endCrossfade giây.
    /// Sự kiện trong FMOD để âm lượng 0 dB (chỉnh âm lượng vẫn ở SoundCatalog trong Inspector). Đợt 3 mới chuyển dần phần
    /// trộn sang FMOD (sidechain, snapshot…).
    ///
    /// Chưa có AudioService (bấm Play thẳng từ MainMenu / Gameplay, bỏ qua màn Loading) thì im lặng và cảnh báo một lần.
    /// Mọi chờ / fade theo thời gian thật (unscaled).
    /// </summary>
    public class AudioService : MonoBehaviour
    {
        /// <summary>Hạ nhạc khi giọng đọc đang phát: −4 dB, vào 0,1 s, trả lại trong 0,5 s sau khi câu kết thúc.</summary>
        private const float DuckDb = -4f, DuckIn = 0.1f, DuckOut = 0.5f;

        // Mixer Unity cũ — chỉ còn cho Editor/AudioMixerBuilder.cs (Đợt 4 chuyển FMOD xoá cả builder lẫn MainMixer.mixer).
        public const string MusicGroup = "Music";
        public const string SfxGroup = "SFX";
        public const string MusicParam = "MusicVol";
        public const string SfxParam = "SfxVol";

        public static AudioService Instance { get; private set; }

        private SoundCatalog catalog;
        /// <summary>Mã âm → sự kiện FMOD (tìm một lần lúc tạo). Mã thiếu sự kiện: không có trong đây, đã báo lỗi.</summary>
        private readonly Dictionary<string, EventDescription> events = new Dictionary<string, EventDescription>();
        private readonly HashSet<string> missingEvents = new HashSet<string>();
        private VCA musicVca, sfxVca;
        private bool hasMusicVca, hasSfxVca;

        private class Shot { public EventInstance inst; public float started; }
        /// <summary>Bản đang kêu của từng mã hiệu ứng — để giới hạn số bản chồng (maxInstances).</summary>
        private readonly Dictionary<string, List<Shot>> shots = new Dictionary<string, List<Shot>>();
        private EventInstance voice;
        private readonly Dictionary<string, float> lastPlayed = new Dictionary<string, float>();

        // ---------- Nhạc: 2 bản luân phiên để crossfade ----------
        private class Track { public EventInstance inst; public bool on; public string id; public SoundDef def; public float fade; public int lengthMs; }
        private readonly Track[] tracks = { new Track(), new Track() };
        private int current;
        private Coroutine fadeRoutine;
        private float duck = 1f;
        /// <summary>Nhạc ván lưu lại khi chuyển sang nhạc minigame (PushMusic / PopMusic): mã + vị trí (ms).</summary>
        private string savedMusic;
        private int savedMs;

        /// <summary>Tạo một lần (lần sau trả về cái đã có).</summary>
        public static AudioService Create(SoundCatalog catalog)
        {
            if (Instance != null) return Instance;
            if (catalog == null)
            {
                Debug.LogError("[AudioService] Chưa gán SoundCatalog — chạy Coinpybara ▸ Âm thanh ▸ Dựng danh mục âm thanh rồi Dựng màn Loading + Đăng nhập.");
                return null;
            }
            var go = new GameObject("[AudioService]");
            DontDestroyOnLoad(go);
            // Âm của game đều 2D; có listener thì FMOD thôi cảnh báo "Please add an FMOD Studio Listener".
            go.AddComponent<StudioListener>();
            var service = go.AddComponent<AudioService>();
            service.Init(catalog);
            return service;
        }

        private void Init(SoundCatalog c)
        {
            Instance = this;
            catalog = c;
            var system = RuntimeManager.StudioSystem;
            foreach (var def in catalog.sounds)
            {
                if (def == null || string.IsNullOrEmpty(def.id)) continue;
                string path = FmodRoute.EventPath(def);
                if (system.getEvent(path, out var desc) != FMOD.RESULT.OK) { missingEvents.Add(def.id); continue; }
                events[def.id] = desc;
                // Nạp sẵn dữ liệu âm hiệu ứng / giọng đọc để lần phát đầu không khựng (nhạc phát thẳng từ đĩa — streaming).
                if (def.group != SoundGroup.Music) desc.loadSampleData();
            }
            if (missingEvents.Count > 0)
                Debug.LogError($"[AudioService] Bank FMOD thiếu {missingEvents.Count} sự kiện: {string.Join(", ", missingEvents)}. " +
                               "Bank vừa build lại thì trong Unity bấm FMOD ▸ Refresh Banks rồi chạy lại; chưa dựng thì: Coinpybara ▸ Âm thanh ▸ " +
                               "FMOD: nối dự án + xuất danh mục, rồi FMOD Studio ▸ Scripts ▸ Coinpybara ▸ Đồng bộ toàn bộ.");
            hasMusicVca = system.getVCA(FmodRoute.MusicVca, out musicVca) == FMOD.RESULT.OK;
            hasSfxVca = system.getVCA(FmodRoute.SfxVca, out sfxVca) == FMOD.RESULT.OK;
            if (!hasMusicVca || !hasSfxVca)
                Debug.LogError($"[AudioService] Bank FMOD thiếu VCA {FmodRoute.MusicVca} / {FmodRoute.SfxVca} — thanh âm lượng trong Cài đặt chưa có tác dụng " +
                               "(bank vừa build lại: FMOD ▸ Refresh Banks).");

            SettingsService.Changed += ApplyVolumes;
            SceneManager.sceneLoaded += OnSceneLoaded;
            ApplyVolumes();
        }

        /// <summary>Dữ liệu âm hiệu ứng / giọng đọc đã nạp xong (hoặc nạp hỏng — đã báo lỗi). Màn Loading chờ cái này.</summary>
        public static bool SamplesReady
        {
            get
            {
                var s = Instance;
                if (s == null) return true;
                foreach (var kv in s.events)
                {
                    if (kv.Value.getSampleLoadingState(out var st) != FMOD.RESULT.OK) continue;
                    if (st == LOADING_STATE.LOADING) return false;
                }
                return true;
            }
        }

        private void OnDestroy()
        {
            SettingsService.Changed -= ApplyVolumes;
            SceneManager.sceneLoaded -= OnSceneLoaded;
            foreach (var t in tracks) StopTrack(t);
            foreach (var list in shots.Values) foreach (var s in list) if (s.inst.isValid()) s.inst.stop(STOP_MODE.IMMEDIATE);
            if (voice.isValid()) voice.stop(STOP_MODE.IMMEDIATE);
            if (Instance == this) Instance = null;
        }

        /// <summary>Thanh âm lượng trong Cài đặt → VCA FMOD (tuyến tính 0–1; tắt tiếng = 0).</summary>
        private void ApplyVolumes()
        {
            if (hasMusicVca) musicVca.setVolume(VcaLevel(SettingsService.MusicVolume, SettingsService.MusicMuted));
            if (hasSfxVca) sfxVca.setVolume(VcaLevel(SettingsService.SfxVolume, SettingsService.SfxMuted));
        }

        /// <summary>Cùng đường cong dB như bản Unity Audio (SettingsService.ToDecibel), đổi sang tuyến tính; −80 dB = im hẳn.</summary>
        private static float VcaLevel(int volume, bool muted)
        {
            float db = SettingsService.ToDecibel(volume, muted);
            return db <= -80f ? 0f : Linear(db);
        }

        private static float Linear(float db) => Mathf.Pow(10f, db / 20f);

        private static bool warnedMissing;

        private static AudioService Get()
        {
            if (Instance == null && !warnedMissing)
            {
                warnedMissing = true;
                Debug.LogWarning("[AudioService] Chưa có AudioService — mở game từ màn Loading thì mới có âm thanh.");
            }
            return Instance;
        }

        private SoundDef Def(string id)
        {
            var def = catalog.Find(id);
            if (def == null) Debug.LogError($"[AudioService] SoundCatalog không có âm \"{id}\".");
            return def;
        }

        /// <summary>Sự kiện FMOD của mã; thiếu thì đã báo lỗi một lần lúc tạo — im lặng, không báo lại mỗi lần phát.</summary>
        private bool FindEvent(string id, out EventDescription desc) => events.TryGetValue(id, out desc);

        private static bool Playing(EventInstance inst)
        {
            if (!inst.isValid()) return false;
            inst.getPlaybackState(out var st);
            return st != PLAYBACK_STATE.STOPPED;
        }

        // ============================================================
        //  HIỆU ỨNG + GIỌNG ĐỌC
        // ============================================================

        /// <summary>
        /// Phát âm theo mã. <paramref name="extraDb"/> cộng thêm vào âm lượng của mục (vd −6 dB cho ghế khác);
        /// <paramref name="delay"/> giây (thời gian thật); <paramref name="pitch"/> nhân vào cao độ (sau lệch ngẫu nhiên) — âm
        /// "cao dần" như đặt giá, Ngọc bay, bục trao giải (<see cref="Semitones"/>).
        /// </summary>
        public static void Play(string id, float extraDb = 0f, double delay = 0d, float pitch = 1f) => Get()?.PlayInternal(id, extraDb, delay, pitch);

        /// <summary>Hệ số cao độ của <paramref name="n"/> nửa cung (12 nửa cung = gấp đôi).</summary>
        public static float Semitones(float n) => Mathf.Pow(2f, n / 12f);

        private void PlayInternal(string id, float extraDb, double delay, float pitch)
        {
            var def = Def(id);
            if (def == null || !FindEvent(id, out var desc)) return;

            float now = Time.unscaledTime;
            if (def.cooldown > 0f && lastPlayed.TryGetValue(id, out float last) && now - last < def.cooldown) return;
            lastPlayed[id] = now;

            float volume = Linear(def.volumeDb + extraDb);
            float j = def.pitchJitter / 100f;
            float p = (j > 0f ? Random.Range(1f - j, 1f + j) : 1f) * pitch;
            if (delay > 0d) StartCoroutine(PlayLater((float)delay, def, desc, volume, p));
            else Shoot(def, desc, volume, p);
        }

        private IEnumerator PlayLater(float seconds, SoundDef def, EventDescription desc, float volume, float pitch)
        {
            yield return new WaitForSecondsRealtime(seconds);
            Shoot(def, desc, volume, pitch);
        }

        private void Shoot(SoundDef def, EventDescription desc, float volume, float pitch)
        {
            if (def.voice)
            {
                // Câu mới dừng câu đang đọc.
                if (voice.isValid()) voice.stop(STOP_MODE.IMMEDIATE);
            }
            else
            {
                if (!shots.TryGetValue(def.id, out var list)) shots[def.id] = list = new List<Shot>();
                list.RemoveAll(s => !Playing(s.inst));
                if (list.Count >= Mathf.Max(1, def.maxInstances))
                {
                    // Đủ số bản chồng: thay bản cũ nhất.
                    var oldest = list[0];
                    foreach (var s in list) if (s.started < oldest.started) oldest = s;
                    oldest.inst.stop(STOP_MODE.IMMEDIATE);
                    list.Remove(oldest);
                }
            }

            if (desc.createInstance(out var inst) != FMOD.RESULT.OK) return;
            inst.setVolume(volume);
            inst.setPitch(pitch);
            inst.start();
            inst.release();   // tự giải phóng khi kêu xong; handle vẫn dùng được (stop) tới lúc đó

            if (def.voice) voice = inst;
            else shots[def.id].Add(new Shot { inst = inst, started = Time.unscaledTime });
        }

        // ============================================================
        //  NHẠC
        // ============================================================

        /// <summary>
        /// Chuyển sang bài <paramref name="id"/> (crossfade equal-power <paramref name="fade"/> giây). Đang phát đúng bài đó thì để
        /// yên — trừ khi bài đó đang tắt dần (<see cref="StopMusic"/>): khi đó coi như đã tắt, phát lại từ đầu (bỏ đoạn đầu lặng
        /// theo startOffset) và lên dần, bản cũ tắt nốt (Đợt 7, 30/11/2026).
        /// </summary>
        public static void PlayMusic(string id, float fade) => Get()?.SwitchMusic(id, fade, 0);

        /// <summary>Tắt nhạc dần trong <paramref name="fade"/> giây (hết ván).</summary>
        public static void StopMusic(float fade) => Get()?.SwitchMusic(null, fade, 0);

        /// <summary>Nhớ bài đang phát + vị trí, chuyển sang <paramref name="id"/> (minigame).</summary>
        public static void PushMusic(string id, float fade)
        {
            var s = Get();
            if (s == null) return;
            var cur = s.tracks[s.current];
            bool playing = cur.id != null && Playing(cur.inst);
            s.savedMusic = playing ? cur.id : null;
            s.savedMs = 0;
            if (playing) cur.inst.getTimelinePosition(out s.savedMs);
            s.SwitchMusic(id, fade, 0);
        }

        /// <summary>Quay về bài đã nhớ ở <see cref="PushMusic"/>, phát tiếp từ chỗ cũ.</summary>
        public static void PopMusic(float fade)
        {
            var s = Get();
            if (s == null) return;
            string id = s.savedMusic;
            int ms = s.savedMs;
            s.savedMusic = null;
            s.SwitchMusic(id, fade, ms);
        }

        private void SwitchMusic(string id, float fade, int startMs)
        {
            var cur = tracks[current];
            if (id != null && cur.id == id && Playing(cur.inst)) return;

            Track next = null;
            if (id != null)
            {
                var def = Def(id);
                if (def == null || !FindEvent(id, out var desc)) return;
                current = 1 - current;
                next = tracks[current];
                if (startMs <= 0) startMs = OffsetMs(def);   // phát mới: bỏ đoạn đầu lặng
                StartTrack(next, def, desc, startMs);
            }
            // Tắt nhạc: bài đang tắt dần không còn mã bài — gọi lại đúng bài đó (ở trên, dòng `cur.id == id`) thì phát lại từ đầu
            // trên bản kia thay vì bị bỏ qua rồi im hẳn. Giữ cur.def để Crossfade dọn ở cuối.
            if (next == null) cur.id = null;
            if (fadeRoutine != null) StopCoroutine(fadeRoutine);
            fadeRoutine = StartCoroutine(Crossfade(cur, next, fade));
        }

        private void StartTrack(Track t, SoundDef def, EventDescription desc, int startMs)
        {
            StopTrack(t);
            if (desc.createInstance(out t.inst) != FMOD.RESULT.OK) return;
            desc.getLength(out t.lengthMs);
            t.inst.setTimelinePosition(Mathf.Clamp(startMs, 0, Mathf.Max(0, t.lengthMs - 1)));
            t.inst.setVolume(0f);
            t.inst.start();
            t.on = true;
            t.id = def.id;
            t.def = def;
            t.fade = 0f;
        }

        private static void StopTrack(Track t)
        {
            if (t.inst.isValid())
            {
                t.inst.stop(STOP_MODE.IMMEDIATE);
                t.inst.release();
            }
            t.inst.clearHandle();
            t.on = false;
            t.id = null;
            t.def = null;
            t.fade = 0f;
        }

        /// <summary>
        /// Bài hoàn chỉnh sắp hết (HANDOFF Âm thanh đợt 1, bản 18:04): bản thứ hai phát lại TỪ ĐẦU (bỏ đoạn đầu lặng) đúng lúc
        /// còn endCrossfade giây, rồi crossfade endCrossfade giây — không khoảng lặng, không tiếng "tách".
        /// </summary>
        private void LoopSong(Track cur)
        {
            if (!FindEvent(cur.def.id, out var desc)) return;
            var def = cur.def;
            current = 1 - current;
            var next = tracks[current];
            StartTrack(next, def, desc, OffsetMs(def));
            fadeRoutine = StartCoroutine(Crossfade(cur, next, def.endCrossfade));
        }

        private static int OffsetMs(SoundDef def) => def != null && def.startOffset > 0f ? Mathf.RoundToInt(def.startOffset * 1000f) : 0;

        /// <summary>Equal-power: bài cũ cos, bài mới sin; thời gian thật.</summary>
        private IEnumerator Crossfade(Track from, Track to, float seconds)
        {
            float fromStart = from.fade;
            for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
            {
                float k = t / seconds;
                from.fade = fromStart * Mathf.Cos(k * Mathf.PI * 0.5f);
                if (to != null) to.fade = Mathf.Sin(k * Mathf.PI * 0.5f);
                yield return null;
            }
            if (from != to) StopTrack(from);
            if (to != null) to.fade = 1f;
            fadeRoutine = null;
        }

        private void Update()
        {
            // Hạ nhạc khi đọc: vào nhanh, ra chậm.
            float target = Playing(voice) ? Linear(DuckDb) : 1f;
            float speed = (1f - Linear(DuckDb)) / (target < duck ? DuckIn : DuckOut);
            duck = Mathf.MoveTowards(duck, target, speed * Time.unscaledDeltaTime);
            foreach (var t in tracks)
                if (t.on && t.def != null && t.inst.isValid()) t.inst.setVolume(Linear(t.def.volumeDb) * t.fade * duck);

            // Bài hoàn chỉnh sắp hết → nối lại từ đầu (không đụng khi đang có crossfade khác).
            var cur = tracks[current];
            if (fadeRoutine == null && cur.def != null && cur.def.endCrossfade > 0f && cur.lengthMs > 0 && Playing(cur.inst))
            {
                cur.inst.getTimelinePosition(out int pos);
                if ((cur.lengthMs - pos) / 1000f <= cur.def.endCrossfade) LoopSong(cur);
            }

            // Gắn âm bấm nút cho Canvas sinh ra lúc chạy (prefab nút cài đặt trong ván, lớp phủ Hướng dẫn…).
            scanTimer -= Time.unscaledDeltaTime;
            if (scanTimer <= 0f)
            {
                scanTimer = 1f;
                UiClickSound.AttachToRootCanvases();
            }
        }

        private float scanTimer;

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode) => UiClickSound.AttachToRootCanvases();
    }
}
