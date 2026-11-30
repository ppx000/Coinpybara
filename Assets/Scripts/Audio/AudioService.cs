using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.SceneManagement;
using Coinpybara.Settings;

namespace Coinpybara.Audio
{
    /// <summary>
    /// Âm thanh của game (Phụ lục 32 + HANDOFF Âm thanh đợt 1): sống suốt phiên chơi (DontDestroyOnLoad), tạo từ bước
    /// Loading (SettingsApplyStep). Mixer Assets/Audio/MainMixer.mixer: nhóm Music và SFX, âm lượng theo SettingsService.
    ///
    /// Gọi theo mã trong <see cref="SoundCatalog"/>: <c>AudioService.Play("card_draw")</c>,
    /// <c>AudioService.PlayMusic("mus_menu", 1f)</c>. Chưa có AudioService (bấm Play thẳng từ MainMenu / Gameplay,
    /// bỏ qua màn Loading) thì im lặng và cảnh báo một lần.
    ///
    /// Đúng thời điểm (mục 1b): mọi chờ / fade theo thời gian thật (unscaled), âm phát ngay trong khung gọi
    /// (không dồn sang khung sau), nhạc mới và giọng đọc có trễ đặt bằng PlayScheduled theo đồng hồ âm thanh.
    /// </summary>
    public class AudioService : MonoBehaviour
    {
        public const string MusicGroup = "Music";
        public const string SfxGroup = "SFX";
        public const string MusicParam = "MusicVol";
        public const string SfxParam = "SfxVol";

        private const int SfxPoolSize = 10;
        /// <summary>Hạ nhạc khi giọng đọc đang phát: −4 dB, vào 0,1 s, trả lại trong 0,5 s sau khi câu kết thúc.</summary>
        private const float DuckDb = -4f, DuckIn = 0.1f, DuckOut = 0.5f;

        public static AudioService Instance { get; private set; }

        private AudioMixer mixer;
        private SoundCatalog catalog;
        private AudioMixerGroup musicGroup, sfxGroup;

        private class Voice { public AudioSource src; public string id; public float started; }
        private readonly List<Voice> pool = new List<Voice>();
        private Voice voice;
        private readonly Dictionary<string, float> lastPlayed = new Dictionary<string, float>();

        // ---------- Nhạc: 2 nguồn luân phiên để crossfade ----------
        private class Track { public AudioSource src; public string id; public SoundDef def; public float baseGain = 1f, fade; }
        /// <summary>Bài hoàn chỉnh: lên lịch nguồn nối tiếp sớm hơn lúc crossfade bắt đầu ngần này giây (PlayScheduled cần báo trước).</summary>
        private const double SongLookAhead = 0.25d;
        private readonly Track[] tracks = new Track[2];
        private int current;
        private Coroutine fadeRoutine;
        private float duck = 1f;
        /// <summary>Nhạc ván lưu lại khi chuyển sang nhạc minigame (PushMusic / PopMusic).</summary>
        private string savedMusic;
        private int savedSamples;

        /// <summary>Tạo một lần (lần sau trả về cái đã có).</summary>
        public static AudioService Create(AudioMixer mixer, SoundCatalog catalog)
        {
            if (Instance != null) return Instance;
            if (mixer == null)
            {
                Debug.LogError("[AudioService] Chưa gán AudioMixer — chạy lại Coinpybara ▸ Dựng màn Loading + Đăng nhập.");
                return null;
            }
            if (catalog == null)
            {
                Debug.LogError("[AudioService] Chưa gán SoundCatalog — chạy Coinpybara ▸ Âm thanh ▸ Dựng danh mục âm thanh rồi Dựng màn Loading + Đăng nhập.");
                return null;
            }
            var go = new GameObject("[AudioService]");
            DontDestroyOnLoad(go);
            var service = go.AddComponent<AudioService>();
            service.Init(mixer, catalog);
            return service;
        }

        private void Init(AudioMixer m, SoundCatalog c)
        {
            Instance = this;
            mixer = m;
            catalog = c;
            musicGroup = Group(MusicGroup);
            sfxGroup = Group(SfxGroup);
            for (int i = 0; i < 2; i++)
            {
                var src = MakeSource("Music_" + (char)('A' + i), musicGroup);
                src.loop = true;
                tracks[i] = new Track { src = src };
            }
            for (int i = 0; i < SfxPoolSize; i++) pool.Add(new Voice { src = MakeSource("SFX_" + i, sfxGroup) });
            voice = new Voice { src = MakeSource("Voice", sfxGroup) };

            // Nạp sẵn dữ liệu SFX / giọng đọc để lần phát đầu không khựng (nhạc là Streaming, không nạp).
            foreach (var s in catalog.sounds)
                if (s != null && s.group != SoundGroup.Music && s.clips != null)
                    foreach (var clip in s.clips) if (clip != null) clip.LoadAudioData();

            SettingsService.Changed += ApplyVolumes;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        // AudioMixer.SetFloat gọi trong khung tạo ra mixer có thể bị bỏ qua → đặt lại ở Start.
        private void Start() => ApplyVolumes();

        private void OnDestroy()
        {
            SettingsService.Changed -= ApplyVolumes;
            SceneManager.sceneLoaded -= OnSceneLoaded;
            if (Instance == this) Instance = null;
        }

        private AudioMixerGroup Group(string name)
        {
            foreach (var g in mixer.FindMatchingGroups(name))
                if (g.name == name) return g;
            Debug.LogError($"[AudioService] AudioMixer \"{mixer.name}\" không có nhóm \"{name}\" — chạy lại Coinpybara ▸ Dựng màn Loading + Đăng nhập.");
            return null;
        }

        private AudioSource MakeSource(string name, AudioMixerGroup group)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var src = go.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.spatialBlend = 0f;
            src.outputAudioMixerGroup = group;
            return src;
        }

        private void ApplyVolumes()
        {
            if (mixer == null) return;
            if (!mixer.SetFloat(MusicParam, SettingsService.ToDecibel(SettingsService.MusicVolume, SettingsService.MusicMuted)))
                Debug.LogError($"[AudioService] AudioMixer chưa mở tham số \"{MusicParam}\".");
            if (!mixer.SetFloat(SfxParam, SettingsService.ToDecibel(SettingsService.SfxVolume, SettingsService.SfxMuted)))
                Debug.LogError($"[AudioService] AudioMixer chưa mở tham số \"{SfxParam}\".");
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

        // ============================================================
        //  HIỆU ỨNG + GIỌNG ĐỌC
        // ============================================================

        /// <summary>
        /// Phát âm theo mã. <paramref name="extraDb"/> cộng thêm vào âm lượng của mục (vd −6 dB cho ghế khác);
        /// <paramref name="delay"/> giây theo đồng hồ âm thanh (PlayScheduled); <paramref name="pitch"/> nhân vào cao độ (sau
        /// lệch ngẫu nhiên) — âm "cao dần" như đặt giá, Ngọc bay, bục trao giải (<see cref="Semitones"/>).
        /// </summary>
        public static void Play(string id, float extraDb = 0f, double delay = 0d, float pitch = 1f) => Get()?.PlayInternal(id, extraDb, delay, pitch);

        /// <summary>Hệ số cao độ của <paramref name="n"/> nửa cung (12 nửa cung = gấp đôi).</summary>
        public static float Semitones(float n) => Mathf.Pow(2f, n / 12f);

        private void PlayInternal(string id, float extraDb, double delay, float pitch)
        {
            var def = Def(id);
            if (def == null) return;
            var clip = def.Pick();
            if (clip == null)
            {
                Debug.LogError($"[AudioService] Âm \"{id}\" chưa có file.");
                return;
            }

            float now = Time.unscaledTime;
            if (def.cooldown > 0f && lastPlayed.TryGetValue(id, out float last) && now - last < def.cooldown) return;
            lastPlayed[id] = now;

            Voice v;
            if (def.voice) { v = voice; v.src.Stop(); }   // câu mới dừng câu đang đọc
            else v = PickSlot(id, Mathf.Max(1, def.maxInstances));

            var src = v.src;
            src.Stop();
            src.clip = clip;
            src.volume = Linear(def.volumeDb + extraDb);
            float j = def.pitchJitter / 100f;
            src.pitch = (j > 0f ? Random.Range(1f - j, 1f + j) : 1f) * pitch;
            v.id = id;
            v.started = now;
            if (delay > 0d) src.PlayScheduled(AudioSettings.dspTime + delay);
            else src.Play();
        }

        /// <summary>Nguồn rảnh; âm này đã đủ số bản chồng thì lấy bản cũ nhất của nó; hết nguồn thì lấy nguồn cũ nhất.</summary>
        private Voice PickSlot(string id, int max)
        {
            int count = 0;
            Voice oldestSame = null, oldest = null, free = null;
            foreach (var v in pool)
            {
                if (!v.src.isPlaying) { if (free == null) free = v; continue; }
                if (oldest == null || v.started < oldest.started) oldest = v;
                if (v.id != id) continue;
                count++;
                if (oldestSame == null || v.started < oldestSame.started) oldestSame = v;
            }
            if (count >= max) return oldestSame;
            return free ?? oldest;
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
            s.savedMusic = cur.src.isPlaying ? cur.id : null;
            s.savedSamples = cur.src.isPlaying ? cur.src.timeSamples : 0;
            s.SwitchMusic(id, fade, 0);
        }

        /// <summary>Quay về bài đã nhớ ở <see cref="PushMusic"/>, phát tiếp từ chỗ cũ.</summary>
        public static void PopMusic(float fade)
        {
            var s = Get();
            if (s == null) return;
            string id = s.savedMusic;
            int samples = s.savedSamples;
            s.savedMusic = null;
            s.SwitchMusic(id, fade, samples);
        }

        private void SwitchMusic(string id, float fade, int startSamples)
        {
            var cur = tracks[current];
            if (id != null && cur.id == id && cur.src.isPlaying) return;

            Track next = null;
            if (id != null)
            {
                var def = Def(id);
                var clip = def?.Pick();
                if (clip == null) { if (def != null) Debug.LogError($"[AudioService] Nhạc \"{id}\" chưa có file."); return; }
                current = 1 - current;
                next = tracks[current];
                next.src.Stop();
                next.src.clip = clip;
                if (startSamples <= 0) startSamples = OffsetSamples(def, clip);   // phát mới: bỏ đoạn đầu lặng
                next.src.timeSamples = Mathf.Clamp(startSamples, 0, Mathf.Max(0, clip.samples - 1));
                next.id = id;
                next.def = def;
                next.baseGain = Linear(def.volumeDb);
                next.fade = 0f;
                next.src.volume = 0f;
                // Đoạn lặp liền mạch (mus_minigame): loop. Bài hoàn chỉnh có đoạn kết: không loop, Update nối bài.
                next.src.loop = def.endCrossfade <= 0f;
                next.src.PlayScheduled(AudioSettings.dspTime);
            }
            // Tắt nhạc: bài đang tắt dần không còn mã bài — gọi lại đúng bài đó (ở trên, dòng `cur.id == id`) thì phát lại từ đầu
            // trên nguồn kia thay vì bị bỏ qua rồi im hẳn. Giữ cur.def để Crossfade dọn ở cuối.
            if (next == null) cur.id = null;
            if (fadeRoutine != null) StopCoroutine(fadeRoutine);
            fadeRoutine = StartCoroutine(Crossfade(cur, next, fade, 0d));
        }

        /// <summary>
        /// Bài hoàn chỉnh sắp hết (HANDOFF Âm thanh đợt 1, bản 18:04): nguồn thứ hai phát lại TỪ ĐẦU đúng lúc còn
        /// endCrossfade giây (PlayScheduled theo đồng hồ âm thanh), rồi crossfade endCrossfade giây — không khoảng lặng,
        /// không tiếng "tách".
        /// </summary>
        private void LoopSong(Track cur, double remaining)
        {
            double startDsp = AudioSettings.dspTime + System.Math.Max(0d, remaining - cur.def.endCrossfade);
            current = 1 - current;
            var next = tracks[current];
            next.src.Stop();
            next.src.clip = cur.src.clip;
            next.src.timeSamples = OffsetSamples(cur.def, cur.src.clip);
            next.src.loop = false;
            next.id = cur.id;
            next.def = cur.def;
            next.baseGain = cur.baseGain;
            next.fade = 0f;
            next.src.volume = 0f;
            next.src.PlayScheduled(startDsp);
            fadeRoutine = StartCoroutine(Crossfade(cur, next, cur.def.endCrossfade, startDsp));
        }

        private static int OffsetSamples(SoundDef def, AudioClip clip)
            => def != null && def.startOffset > 0f ? Mathf.Clamp(Mathf.RoundToInt(def.startOffset * clip.frequency), 0, clip.samples - 1) : 0;

        /// <summary>Equal-power: bài cũ cos, bài mới sin; thời gian thật. <paramref name="startDsp"/> &gt; 0: đợi tới mốc đồng hồ âm thanh đó mới fade.</summary>
        private IEnumerator Crossfade(Track from, Track to, float seconds, double startDsp)
        {
            while (startDsp > 0d && AudioSettings.dspTime < startDsp) yield return null;
            float fromStart = from.fade;
            for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
            {
                float k = t / seconds;
                from.fade = fromStart * Mathf.Cos(k * Mathf.PI * 0.5f);
                if (to != null) to.fade = Mathf.Sin(k * Mathf.PI * 0.5f);
                yield return null;
            }
            from.fade = 0f;
            if (from != to) { from.src.Stop(); from.id = null; from.def = null; }
            if (to != null) to.fade = 1f;
            fadeRoutine = null;
        }

        private void Update()
        {
            // Hạ nhạc khi đọc: vào nhanh, ra chậm.
            float target = voice.src.isPlaying ? Linear(DuckDb) : 1f;
            float speed = (1f - Linear(DuckDb)) / (target < duck ? DuckIn : DuckOut);
            duck = Mathf.MoveTowards(duck, target, speed * Time.unscaledDeltaTime);
            foreach (var t in tracks) t.src.volume = t.baseGain * t.fade * duck;

            // Bài hoàn chỉnh sắp hết → nối lại từ đầu (không đụng khi đang có crossfade khác).
            var cur = tracks[current];
            if (fadeRoutine == null && cur.def != null && cur.def.endCrossfade > 0f && cur.src.isPlaying && cur.src.clip != null)
            {
                double remaining = (cur.src.clip.samples - cur.src.timeSamples) / (double)cur.src.clip.frequency;
                if (remaining <= cur.def.endCrossfade + SongLookAhead) LoopSong(cur, remaining);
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
