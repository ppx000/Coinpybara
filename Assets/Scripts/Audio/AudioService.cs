using System;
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
    /// Âm thanh của game, phát bằng FMOD (Docs/HANDOFF_Coinpybara_FMOD.md). Sống suốt phiên chơi (DontDestroyOnLoad), tạo từ
    /// bước Loading (SettingsApplyStep).
    ///
    /// Gọi theo mã trong <see cref="SoundCatalog"/>: <c>AudioService.Play("card_draw")</c>, <c>AudioService.PlayMusic("mus_menu", 1f)</c>.
    /// Mỗi mã là một sự kiện FMOD (<see cref="FmodRoute.EventPath"/>), dựng bằng script FMOD Studio từ chính danh mục này
    /// (Coinpybara ▸ Âm thanh ▸ FMOD: đồng bộ + build).
    ///
    /// Rà lỗi 02/12, Đợt C (user chốt "dời hẳn phần trộn sang FMOD"): âm lượng, lệch cao độ, cooldown, số bản chồng NẰM TRONG
    /// SỰ KIỆN FMOD — ở đây không áp nữa. Nhạc lên / tắt dần bằng AHDSR của sự kiện: đổi bài = bản cũ stop(ALLOWFADEOUT), bản
    /// mới start — FMOD tự lo từng bản, không bản nào bị bỏ quên (#9; trước đây crossfade bằng coroutine, ngắt giữa chừng thì
    /// bản đang nhỏ dần không ai tắt). Hạ nhạc khi đọc = sidechain trong FMOD (#37). Code chỉ còn: âm lượng thêm theo từng lần
    /// phát (ghế khác −6 dB), cao độ thêm (âm cao dần), giọng đọc một kênh (câu mới dừng câu cũ — các câu là sự kiện khác nhau),
    /// bài hoàn chỉnh nối lại từ đầu lúc còn endCrossfade giây, nhớ / trả nhạc ván khi vào minigame, tham số Tension.
    ///
    /// FMOD khởi tạo lỗi: <see cref="TryCreate"/> trả false (bước Loading thử lại vài lần), game chạy không tiếng; quay lại app
    /// từ nền thì thử lại (#36 — trước đây ngoại lệ làm màn Loading treo ở 99%).
    /// Chưa có AudioService (bấm Play thẳng từ MainMenu / Gameplay) thì im lặng và cảnh báo một lần.
    /// </summary>
    public class AudioService : MonoBehaviour
    {
        /// <summary>Tham số của nhạc ván (5 giây cuối lượt đặt giá của mình — <see cref="SetTension"/>).</summary>
        public const string TensionParam = "Tension";

        public static AudioService Instance { get; private set; }

        private SoundCatalog catalog;
        /// <summary>Mã âm → sự kiện FMOD (tìm một lần lúc tạo). Mã thiếu sự kiện: không có trong đây, đã báo lỗi.</summary>
        private readonly Dictionary<string, EventDescription> events = new Dictionary<string, EventDescription>();
        private readonly HashSet<string> missingEvents = new HashSet<string>();
        private VCA musicVca, sfxVca;
        private bool hasMusicVca, hasSfxVca;
        private EventInstance voice;

        // ---------- Nhạc: một bản đang phát; bản cũ stop(ALLOWFADEOUT) rồi bỏ — FMOD tự tắt dần và giải phóng ----------
        private EventInstance music;
        private SoundDef musicDef;
        private int musicLengthMs;
        private float tension;
        /// <summary>Nhạc ván lưu lại khi chuyển sang nhạc minigame (PushMusic / PopMusic): mã + vị trí (ms).</summary>
        private string savedMusic;
        private int savedMs;

        // ============================================================
        //  TẠO / KHỞI TẠO LẠI
        // ============================================================

        private static SoundCatalog retryCatalog;

        /// <summary>
        /// Tạo một lần (lần sau trả true ngay). FMOD khởi tạo lỗi (máy lạ, thiết bị âm thanh bận…) → log, gỡ RuntimeManager hỏng
        /// để lần sau khởi tạo lại từ đầu, trả false — game chạy tiếp không tiếng. Đã hỏng thì tự thử lại lúc quay lại app.
        /// </summary>
        public static bool TryCreate(SoundCatalog catalog)
        {
            if (Instance != null) return true;
            if (catalog == null)
            {
                Debug.LogError("[AudioService] Chưa gán SoundCatalog — chạy Coinpybara ▸ Âm thanh ▸ Dựng danh mục âm thanh rồi Dựng màn Loading + Đăng nhập.");
                return false;
            }
            var go = new GameObject("[AudioService]");
            try
            {
                DontDestroyOnLoad(go);
                // Âm của game đều 2D; có listener thì FMOD thôi cảnh báo "Please add an FMOD Studio Listener".
                go.AddComponent<StudioListener>();
                go.AddComponent<AudioService>().Init(catalog);
                Application.focusChanged -= RetryOnFocus;
                return true;
            }
            catch (Exception e)
            {
                Debug.LogError($"[AudioService] FMOD khởi tạo lỗi — chạy tiếp không có tiếng: {e.GetBaseException().Message}");
                Instance = null;
                Destroy(go);
                // RuntimeManager giữ lỗi cũ và ném lại mãi; gỡ nó thì lần truy cập sau khởi tạo lại từ đầu.
                foreach (var rm in Resources.FindObjectsOfTypeAll<RuntimeManager>()) if (rm != null) Destroy(rm.gameObject);
                retryCatalog = catalog;
                Application.focusChanged -= RetryOnFocus;
                Application.focusChanged += RetryOnFocus;
                return false;
            }
        }

        private static void RetryOnFocus(bool focused)
        {
            if (!focused || Instance != null || retryCatalog == null) return;
            if (TryCreate(retryCatalog))
            {
                Debug.Log("[AudioService] Quay lại app: FMOD đã khởi tạo được — có tiếng từ giờ.");
                SettingsService.ApplyAll();
            }
        }

        private void Init(SoundCatalog c)
        {
            var system = RuntimeManager.StudioSystem;   // ném lỗi nếu FMOD không khởi tạo được (TryCreate bắt)
            Instance = this;
            catalog = c;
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
                               "Chạy Coinpybara ▸ Âm thanh ▸ FMOD: đồng bộ + build (hoặc FMOD ▸ Refresh Banks nếu bank vừa build).");
            hasMusicVca = system.getVCA(FmodRoute.MusicVca, out musicVca) == FMOD.RESULT.OK;
            hasSfxVca = system.getVCA(FmodRoute.SfxVca, out sfxVca) == FMOD.RESULT.OK;
            if (!hasMusicVca || !hasSfxVca)
                Debug.LogError($"[AudioService] Bank FMOD thiếu VCA {FmodRoute.MusicVca} / {FmodRoute.SfxVca} — thanh âm lượng trong Cài đặt chưa có tác dụng.");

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
            if (music.isValid()) { music.stop(STOP_MODE.IMMEDIATE); music.release(); }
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
            return st != PLAYBACK_STATE.STOPPED && st != PLAYBACK_STATE.STOPPING;
        }

        // ============================================================
        //  HIỆU ỨNG + GIỌNG ĐỌC
        // ============================================================

        /// <summary>
        /// Phát âm theo mã. <paramref name="extraDb"/> cộng thêm vào âm lượng của sự kiện (vd −6 dB cho ghế khác);
        /// <paramref name="delay"/> giây (thời gian thật); <paramref name="pitch"/> nhân vào cao độ của sự kiện (sau lệch ngẫu
        /// nhiên của FMOD) — âm "cao dần" như đặt giá, Ngọc / xu bay, bục trao giải (<see cref="Semitones"/>).
        /// </summary>
        public static void Play(string id, float extraDb = 0f, double delay = 0d, float pitch = 1f) => Get()?.PlayInternal(id, extraDb, delay, pitch);

        /// <summary>Hệ số cao độ của <paramref name="n"/> nửa cung (12 nửa cung = gấp đôi).</summary>
        public static float Semitones(float n) => Mathf.Pow(2f, n / 12f);

        private void PlayInternal(string id, float extraDb, double delay, float pitch)
        {
            var def = Def(id);
            if (def == null || !FindEvent(id, out var desc)) return;
            if (delay > 0d) StartCoroutine(PlayLater((float)delay, def, desc, extraDb, pitch));
            else Shoot(def, desc, extraDb, pitch);
        }

        private IEnumerator PlayLater(float seconds, SoundDef def, EventDescription desc, float extraDb, float pitch)
        {
            yield return new WaitForSecondsRealtime(seconds);
            Shoot(def, desc, extraDb, pitch);
        }

        private void Shoot(SoundDef def, EventDescription desc, float extraDb, float pitch)
        {
            // Câu mới dừng câu đang đọc (các câu là sự kiện khác nhau — giới hạn số bản của từng sự kiện không lo được).
            if (def.voice && voice.isValid()) voice.stop(STOP_MODE.IMMEDIATE);
            if (desc.createInstance(out var inst) != FMOD.RESULT.OK) return;
            if (extraDb != 0f) inst.setVolume(Linear(extraDb));
            if (pitch != 1f) inst.setPitch(pitch);
            inst.start();
            inst.release();   // tự giải phóng khi kêu xong; handle vẫn dùng được (stop) tới lúc đó
            if (def.voice) voice = inst;
        }

        // ============================================================
        //  NHẠC
        // ============================================================

        /// <summary>
        /// Chuyển sang bài <paramref name="id"/>: bản đang phát tắt dần, bài mới lên dần — thời gian lên / tắt dần theo sự kiện
        /// FMOD (AHDSR; <paramref name="fade"/> không còn dùng, giữ cho chỗ gọi cũ). Đang phát đúng bài đó thì để yên — trừ khi
        /// bài đó đang tắt dần (<see cref="StopMusic"/>): khi đó phát lại từ đầu (lỗi 7.1).
        /// </summary>
        public static void PlayMusic(string id, float fade) => Get()?.SwitchMusic(id, 0);

        /// <summary>Tắt nhạc dần (thời gian theo sự kiện FMOD; <paramref name="fade"/> giữ cho chỗ gọi cũ).</summary>
        public static void StopMusic(float fade) => Get()?.SwitchMusic(null, 0);

        /// <summary>Nhớ bài đang phát + vị trí, chuyển sang <paramref name="id"/> (minigame).</summary>
        public static void PushMusic(string id, float fade)
        {
            var s = Get();
            if (s == null) return;
            bool playing = s.musicDef != null && Playing(s.music);
            s.savedMusic = playing ? s.musicDef.id : null;
            s.savedMs = 0;
            if (playing) s.music.getTimelinePosition(out s.savedMs);
            s.SwitchMusic(id, 0);
        }

        /// <summary>
        /// Quay về bài đã nhớ ở <see cref="PushMusic"/>, phát tiếp từ chỗ cũ. Chưa nhớ bài nào (dựng lại bàn giữa minigame…) thì
        /// phát <paramref name="fallbackId"/> từ đầu thay vì tắt nhạc (rà lỗi 02/12 #10).
        /// </summary>
        public static void PopMusic(float fade, string fallbackId = null)
        {
            var s = Get();
            if (s == null) return;
            string id = s.savedMusic ?? fallbackId;
            int ms = s.savedMusic != null ? s.savedMs : 0;
            s.savedMusic = null;
            s.SwitchMusic(id, ms);
        }

        /// <summary>
        /// Nhạc ván căng lên (0–1): lọc bớt âm trầm + to hơn một chút — tham số Tension của sự kiện nhạc ván (user chốt: 5 giây
        /// cuối lượt đặt giá của mình). Bài đang phát không có tham số này thì không có tác dụng.
        /// </summary>
        public static void SetTension(float value)
        {
            var s = Get();
            if (s != null) s.tensionTarget = Mathf.Clamp01(value);
        }

        /// <summary>Tension đi tới giá trị đích trong khoảng 0,4 giây (không bật / tắt đột ngột bộ lọc).</summary>
        private const float TensionPerSecond = 2.5f;
        private float tensionTarget;

        private void SwitchMusic(string id, int startMs)
        {
            if (id != null && musicDef != null && musicDef.id == id && Playing(music)) return;
            FadeOutCurrent();
            if (id == null) return;
            var def = Def(id);
            if (def == null || !FindEvent(id, out var desc)) return;
            StartMusic(def, desc, startMs > 0 ? startMs : OffsetMs(def));   // phát mới: bỏ đoạn đầu lặng
        }

        /// <summary>Bản đang phát tắt dần theo AHDSR của sự kiện rồi tự giải phóng — từ giờ không ai giữ nó nữa.</summary>
        private void FadeOutCurrent()
        {
            if (music.isValid())
            {
                music.stop(STOP_MODE.ALLOWFADEOUT);
                music.release();
            }
            music.clearHandle();
            musicDef = null;
            musicLengthMs = 0;
        }

        private void StartMusic(SoundDef def, EventDescription desc, int startMs)
        {
            if (desc.createInstance(out music) != FMOD.RESULT.OK) { music.clearHandle(); return; }
            desc.getLength(out musicLengthMs);
            music.setTimelinePosition(Mathf.Clamp(startMs, 0, Mathf.Max(0, musicLengthMs - 1)));
            music.setParameterByName(TensionParam, tension);   // bài không có tham số này: FMOD trả lỗi, bỏ qua
            music.start();
            musicDef = def;
        }

        private static int OffsetMs(SoundDef def) => def != null && def.startOffset > 0f ? Mathf.RoundToInt(def.startOffset * 1000f) : 0;

        private void Update()
        {
            if (!Mathf.Approximately(tension, tensionTarget))
            {
                tension = Mathf.MoveTowards(tension, tensionTarget, TensionPerSecond * Time.unscaledDeltaTime);
                if (music.isValid()) music.setParameterByName(TensionParam, tension);
            }

            // Bài hoàn chỉnh sắp hết (còn endCrossfade giây) → phát lại từ đầu (bỏ đoạn đầu lặng), bản cũ tắt dần — FMOD
            // crossfade bằng AHDSR (lên / tắt dần đúng endCrossfade giây — script FMOD đặt theo danh mục).
            if (musicDef != null && musicDef.endCrossfade > 0f && musicLengthMs > 0 && Playing(music))
            {
                music.getTimelinePosition(out int pos);
                if ((musicLengthMs - pos) / 1000f <= musicDef.endCrossfade && FindEvent(musicDef.id, out var desc))
                {
                    var def = musicDef;
                    FadeOutCurrent();
                    StartMusic(def, desc, OffsetMs(def));
                }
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
