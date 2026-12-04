using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using Coinpybara.Account;
using Coinpybara.Core;
using Coinpybara.Login;
using Coinpybara.Net;
using Coinpybara.Online;
using Coinpybara.Tutorial;
using Coinpybara.UI;

namespace Coinpybara.Loading
{
    /// <summary>
    /// Điều phối màn Loading: chạy ngầm song song các <see cref="ILoadStep"/>, cho thanh chạy đều trong
    /// <see cref="fillSeconds"/> (không theo tiến độ thật, để capy chạy một nhịp không giật), đổi dòng trạng thái
    /// theo thời gian, đổi câu mẹo mỗi lần chạm màn hình, rồi chuyển thẳng sang scene kế tiếp (không lớp phủ).
    ///
    /// Xác thực (HANDOFF Đăng nhập mục 3.1): <see cref="AuthStep"/> hỏi phiên ngay từ đầu, thanh dừng ở
    /// <see cref="authAt"/> cho tới khi có kết quả. Có phiên → nạp màn hình chính (bắt đầu nạp ngay khi biết có phiên).
    /// Không có / hết hạn / chưa đặt tên → thanh chạy hết, ẩn thanh + chữ, logo trượt lên, hiện <see cref="LoginScreen"/>;
    /// đăng nhập xong mới nạp scene đích (màn hình chính, hoặc màn Hướng dẫn 1–3 đầu tiên chưa thắng).
    /// Mất mạng / bảo trì / cập nhật / bị khoá / không khởi động được Firebase → hộp <see cref="NoticeDialog"/>.
    /// Giờ máy chủ (<see cref="ServerClockStep"/>, Đợt 5): bắt buộc, chưa có thì thanh đứng ở mốc đăng nhập; lỗi thì hộp
    /// MẤT KẾT NỐI (chung một hộp với đăng nhập mất mạng), không vào game.
    /// Cấu hình game từ máy chủ (<see cref="ConfigStep"/>, Docs/KeHoach_CauHinhMayChu.md Đợt 3): cũng bắt buộc, chạy sau khi có giờ máy chủ
    /// và máy chủ không đang bảo trì / đòi cập nhật (không thì 503 / 426 của /v1/config sẽ nạp lại màn này mãi); lỗi cũng hộp MẤT KẾT NỐI.
    /// Vào ván online mới: load xong scene ván thì thanh dừng ở <see cref="waitOthersAt"/> chờ cả bàn load xong
    /// (IMatchService.ReportLoaded; máy chủ chờ tối đa 60 s rồi vào luôn). Chơi với máy cũng qua đây, thanh chạy thẳng 100%.
    /// Scene dựng bằng Coinpybara ▸ Dựng màn Loading + Đăng nhập (LoadingBuilder).
    /// </summary>
    public class LoadingScreenController : MonoBehaviour
    {
        [Header("Tham chiếu")]
        [SerializeField] private LoadingBarView bar;
        [Tooltip("Dòng trạng thái ngay dưới thanh.")]
        [SerializeField] private FadingText statusText;
        [Tooltip("Câu mẹo ở đáy màn hình.")]
        [SerializeField] private FadingText tipText;
        [SerializeField] private TextMeshProUGUI versionText;
        [SerializeField] private LoadingTips texts;
        [Tooltip("Logo màn Loading — trượt lên thành logo màn Đăng nhập.")]
        [SerializeField] private RectTransform logo;
        [Tooltip("Panel Đăng nhập (Canvas riêng trong scene này).")]
        [SerializeField] private LoginScreen login;

        [Header("Chuyển cảnh")]
        [SerializeField] private string nextScene = "MainMenu";
        [Tooltip("Tài khoản mới đặt tên xong → Hướng dẫn màn 1 trong scene ván đấu này.")]
        [SerializeField] private string gameplayScene = "Gameplay";
        [Tooltip("Thanh chạy đều từ 0 đến 100% trong ngần này giây, không theo tiến độ load thật — " +
                 "capy chạy một nhịp, không giật. Dưới 1/maxSpeed của LoadingBarView (~1.7s) thì thanh không theo kịp.")]
        [SerializeField] private float fillSeconds = 2.5f;
        [Tooltip("Load thật chưa xong khi thanh tới mức này thì thanh dừng lại chờ (capy chạy chậm tại chỗ).")]
        [Range(0f, 1f)]
        [SerializeField] private float holdAt = 0.99f;
        [Tooltip("Chưa có kết quả đăng nhập (hoặc mất mạng) thì thanh dừng ở mốc này.")]
        [Range(0f, 1f)]
        [SerializeField] private float authAt = 0.55f;
        [Tooltip("Vào ván online: load xong thì thanh dừng ở mốc này chờ những người khác load xong (máy chủ chờ tối đa 60 s).")]
        [Range(0f, 1f)]
        [SerializeField] private float waitOthersAt = 0.8f;
        [Tooltip("Vào màn Hướng dẫn: thanh dừng ở mốc waitOthersAt chờ máy chủ mở ván tối đa ngần này giây — quá thì vào sân luôn, " +
                 "sân tự chờ tiếp (và báo lỗi nếu mở hỏng).")]
        [SerializeField] private float tutorialWaitSeconds = 20f;
        [Tooltip("Giữ chữ \"Sẵn sàng!\" và 100% ngần này giây rồi mới chuyển scene.")]
        [SerializeField] private float readyHoldSeconds = 0.3f;

        [Header("Chữ")]
        [Tooltip("Cứ ngần này giây thì đổi dòng trạng thái dưới thanh.")]
        [SerializeField] private float statusIntervalSeconds = 1.2f;
        [SerializeField] private string readyLabel = "Sẵn sàng!";
        [SerializeField] private string signingInLabel = "Đang đăng nhập…";
        [SerializeField] private string offlineLabel = "Không kết nối được máy chủ";
        [SerializeField] private string enteringLabel = "Đang vào game…";
        [Tooltip("Vào ván online: phiên ván mất kết nối lúc thanh đứng chờ ở mốc waitOthersAt (mạng về thì tự vào ván).")]
        [SerializeField] private string lostLabel = "Mất kết nối — đang kết nối lại…";

        [Header("Giai đoạn load chạy ngầm — đang là step giả, thay bằng bản thật khi project có")]
        [Tooltip("Khởi tạo: config, save, SDK.")]
        [SerializeField] private float initSeconds = 0.6f;
        [Tooltip("Tải asset (Addressables / Resources).")]
        [SerializeField] private float assetSeconds = 1.2f;

        [Header("Cài đặt + âm thanh")]
        // Ô mixer Unity (MainMixer.mixer) đã bỏ — âm thanh chạy hẳn trên FMOD (rà lỗi 02/12, Đợt C / FMOD Đợt 4).
        [Tooltip("Assets/Data/SoundCatalog.asset — danh mục âm theo mã (FMOD).")]
        [SerializeField] private Coinpybara.Audio.SoundCatalog soundCatalog;

        private readonly List<ILoadStep> steps = new List<ILoadStep>();
        private int statusIndex = -1, tipIndex = -1;
        private float nextStatusTime;
        private bool statusLocked, leaving;

        private void Awake()
        {
            if (versionText != null) versionText.text = "v" + Application.version;
            if (texts == null) Debug.LogWarning("[Loading] Chưa gán LoadingTips — dòng trạng thái và mẹo sẽ để trống.");
            if (login == null) Debug.LogError("[Loading] Chưa gán LoginScreen — chạy lại Coinpybara ▸ Dựng màn Loading + Đăng nhập.");
            NextStatus(true);
            NextTip(true);
        }

        private IEnumerator Start()
        {
            // Một lần mỗi máy: xoá khoá PlayerPrefs của thời dữ liệu nằm trên máy (Đợt 7).
            LegacyPrefsCleanup.RunOnce();
            Coinpybara.Analytics.GameAnalytics.Screen("loading");
            SessionLostWatcher.Arrived();
            SessionLostWatcher.InterruptLoading = Interrupt;
            // Vừa bị máy khác đẩy ra (rà lỗi 02/12 #4–#6): chỉ hiện hộp ĐĂNG NHẬP Ở MÁY KHÁC, không chạy luồng vào game. ĐĂNG NHẬP
            // LẠI → đăng xuất rồi nạp lại màn này → màn Đăng nhập.
            if (SessionLostWatcher.KickedPending)
            {
                SessionLostWatcher.ShowKickedAtLoading();
                yield break;
            }
            var auth = new AuthStep();
            // Giờ máy chủ (Đợt 5, user chốt 30/11/2026) — bắt buộc: chưa có thì thanh dừng ở mốc đăng nhập, lỗi thì hộp MẤT KẾT
            // NỐI (chung với đăng nhập mất mạng), không vào game.
            var clock = new ServerClockStep();
            steps.Add(new SettingsApplyStep(soundCatalog));   // âm lượng, chất lượng, khung hình trước khi vào màn hình chính
            steps.Add(new FakeTimedStep(initSeconds));
            steps.Add(new FakeTimedStep(assetSeconds));
            steps.Add(clock);
            steps.Add(auth);
            foreach (var step in steps) StartCoroutine(step.Run());

            bool handled = false, needLogin = false, waitingBox = false, retried = false;
            SceneLoadStep sceneStep = null;
            bool goTutorial = false;
            // Chơi online (HANDOFF Chơi online bản 2 mục 3.3, 5.8): vào trận từ màn ghép bàn / Phòng chờ, hoặc mở lại game
            // khi ván còn dở (rớt mạng / tắt game giữa ván) → hỏi máy chủ ván còn chạy hay đã khép lại.
            bool enteringMatch = OnlineSession.PendingMatch != null;
            // Ván online mới: load xong thì chờ cả bàn load xong (thanh dừng ở waitOthersAt, không ghi gì thêm).
            var waitFor = OnlineSession.PendingMatch;
            bool othersReady = waitFor == null, reported = false;
            // Chơi với máy: không chờ ai, thanh chạy thẳng 100%.
            bool enteringOffline = MatchSetup.OfflinePending;
            MatchSetup.OfflinePending = false;
            // Vào một màn Hướng dẫn đã chọn sẵn (MÀN TIẾP / THỬ LẠI / danh sách màn — TutorialManager.LoadLevel,
            // MainMenuController.PlayTutorial): ván mở sẵn trên máy chủ trong lúc nạp scene (StartTutorialPrep).
            bool enteringTutorial = !enteringMatch && !enteringOffline && TutorialManager.PendingLevelIndex > 0;
            tutorialReady = true;
            bool resumeAsked = false, resumeKnown = false;
            ResumeInfo resume = null;
            // Vào lại ván dở: báo 'loaded' sau hộp Vào lại (#39), không báo trong vòng lặp này.
            bool reportAfterResume = false;
            // State + hộp thư do máy chủ giữ (Đợt 5–6): có phiên (và đã xong màn Đặt tên) thì tải trước khi chọn scene đích.
            ServerStateStep cloud = null;
            // Cấu hình game (giá, mốc, thưởng) do máy chủ giữ: tải sau khi có giờ máy chủ + biết máy chủ không bảo trì / đòi cập nhật.
            ConfigStep config = null;

            float elapsed = 0f;
            nextStatusTime = Time.unscaledTime + statusIntervalSeconds;
            while (!(handled && AllDone() && bar.Shown >= 1f && (needLogin || (sceneStep != null && othersReady && TutorialReady()))))
            {
                if (config == null && clock.Done && ServerStatus.MaintenanceUntil == null && !ServerStatus.UpdateRequired)
                {
                    config = new ConfigStep();
                    steps.Add(config);
                    StartCoroutine(config.Run());
                }
                // Có phiên thì nạp cảnh đích ngay khi biết (song song với thanh).
                // Chưa thắng hết các màn Hướng dẫn bắt buộc (tài khoản nào cũng vậy)
                // → vào thẳng màn đầu tiên chưa thắng.
                if (sceneStep == null && auth.Done && auth.Result.Ok && !auth.Result.needsProfile && cloud == null)
                {
                    cloud = new ServerStateStep();
                    steps.Add(cloud);
                    StartCoroutine(cloud.Run());
                }
                if (sceneStep == null && cloud != null && cloud.Done)
                {
                    string target = null;
                    if (enteringMatch || enteringOffline) target = gameplayScene;
                    else if (enteringTutorial)
                    {
                        target = gameplayScene;
                        StartTutorialPrep(TutorialManager.PendingLevelIndex);
                    }
                    else
                    {
                        goTutorial = PlayerProfile.InOnboarding(GameServices.Account.PlayerId);
                        if (goTutorial)
                        {
                            TutorialManager.PendingLevelIndex = PlayerProfile.NextOnboardingLevel();
                            target = gameplayScene;
                            StartTutorialPrep(TutorialManager.PendingLevelIndex);
                        }
                        else if (!resumeAsked && GameServices.Matches.HasUnfinished)
                        {
                            resumeAsked = true;
                            GameServices.Matches.CheckUnfinished(r => { resume = r; resumeKnown = true; });
                        }
                        else if (!resumeAsked || resumeKnown)
                        {
                            bool back = resume != null && !resume.ended && !resume.gone;
                            if (back)
                            {
                                OnlineSession.PendingMatch = resume.match;
                                // Vào lại ván dở: mở kết nối ván + báo 'loaded' SAU hộp ĐANG ĐƯA BẠN VỀ BÀN (rà lỗi 02/12 #39 —
                                // báo trước thì máy chủ coi như đã có mặt: giờ bốc thẻ / giờ lượt chạy trong lúc hộp còn chạy
                                // ≥ 5,4 s). Chờ hiện trạng rồi mới vào sân (vào sân là có sẵn người chơi — user báo 30/11/2026).
                                waitFor = resume.match;
                                reportAfterResume = true;
                            }
                            target = back ? gameplayScene : nextScene;
                        }
                    }
                    if (target != null)
                    {
                        sceneStep = new SceneLoadStep(target, 0f);
                        pendingScene = sceneStep;
                        steps.Add(sceneStep);
                        StartCoroutine(sceneStep.Run());
                    }
                }

                // Mất mạng — giờ máy chủ chưa lấy được và / hoặc đăng nhập trả Offline: MỘT hộp MẤT KẾT NỐI, THỬ LẠI hỏi lại mọi
                // bước đang hỏng (Đợt 5: không có giờ máy chủ thì không vào game, kể cả khi chưa có phiên).
                bool authOffline = !handled && auth.Done && auth.Result.status == AuthStatus.Offline;
                bool cloudFailed = cloud != null && cloud.Failed;
                bool configFailed = config != null && config.Failed;
                if (!waitingBox && bar.Shown >= authAt - 0.001f && (clock.Failed || authOffline || cloudFailed || configFailed))
                {
                    LockStatus(offlineLabel);
                    waitingBox = true;
                    var box = NoticeDialog.Instance;
                    if (box != null)
                    {
                        box.ShowOffline(() =>
                        {
                            waitingBox = false;
                            retried = true;
                            if (clock.Failed) clock.Retry();
                            if (config != null && config.Failed) config.Retry();
                            if (cloud != null && cloud.Failed) cloud.Retry();
                            if (!handled && auth.Done && auth.Result.status == AuthStatus.Offline) auth.Retry();
                        });
                        if (retried) box.Toast("Vẫn chưa có mạng");
                    }
                }

                if (!handled && bar.Shown >= authAt - 0.001f)
                {
                    if (GameServices.Account.HasSession && !statusLocked) LockStatus(signingInLabel);
                    if (auth.Done && !waitingBox)
                    {
                        var r = auth.Result;
                        var box = NoticeDialog.Instance;
                        switch (r.status)
                        {
                            case AuthStatus.Ok:
                                handled = true;
                                needLogin = r.needsProfile;
                                break;
                            case AuthStatus.NoSession:
                            case AuthStatus.EmailUnverified:   // tài khoản Email chưa bấm link → màn Xác minh
                                handled = needLogin = true;
                                break;
                            case AuthStatus.SessionExpired:
                                handled = needLogin = true;
                                break;
                            case AuthStatus.Offline:
                                break;   // hộp MẤT KẾT NỐI chung ở trên
                            case AuthStatus.ServiceUnavailable:
                                // Không khởi động được Firebase (Đợt 4): hộp riêng, THỬ LẠI khởi động lại Firebase — không cần tắt game.
                                waitingBox = true;
                                if (box != null) box.ShowServiceUnavailable(() => { waitingBox = false; auth.Retry(); });
                                break;
                            case AuthStatus.Maintenance:
                                waitingBox = true;
                                if (box != null) box.ShowMaintenance(r.until, () => { waitingBox = false; auth.Retry(); });
                                break;
                            case AuthStatus.UpdateRequired:
                                waitingBox = true;   // hộp không đóng — không đi tiếp
                                if (box != null) box.ShowUpdate();
                                break;
                            case AuthStatus.Banned:
                                waitingBox = true;
                                if (box != null)
                                    box.ShowBanned(r.bannedWho, r.until, LoginScreen.SupportEmail(),
                                                   () => { waitingBox = false; handled = needLogin = true; });
                                break;
                            default:
                                Debug.LogError($"[Loading] ResumeSession trả {r.status} — chưa xử lý, coi như cần đăng nhập.");
                                handled = needLogin = true;
                                break;
                        }
                    }
                }

                // Ván online: chỉ báo 'loaded' khi thanh đã thật sự dừng ở mốc chờ (user chốt 30/11/2026) — máy chủ đếm 5 s bốc
                // thẻ từ lúc cả bàn báo, khúc thanh 80% → 100% + "Sẵn sàng!" + kích hoạt scene khi đó gần như cố định (máy chủ
                // cộng sẵn một khoảng đệm). Trước đây báo ngay lúc scene nạp xong, thanh có khi mới ~50%, pop-up mở ra đã mất giờ.
                if (!reported && !reportAfterResume && sceneStep != null && sceneStep.Done && !needLogin
                    && (waitFor == null || bar.Shown >= waitOthersAt - 0.001f))
                {
                    reported = true;
                    GameServices.Matches.ReportLoaded(waitFor, () =>
                    {
                        othersReady = true;
                        GameServices.Matches.ConnectionChanged -= OnMatchConnection;
                    });
                    if (waitFor != null && !othersReady)
                    {
                        // Phiên ván mất kết nối lúc thanh đứng chờ: đổi dòng chữ, mạng về thì trả chữ cũ và tự vào ván (không nút,
                        // không hẹn giờ — user chốt 30/11/2026). Đọc ngay trạng thái: lần nối đầu có thể hỏng trước lúc đăng ký.
                        GameServices.Matches.ConnectionChanged += OnMatchConnection;
                        if (GameServices.Matches.Lost) OnMatchConnection(false);
                    }
                }

                float timed = fillSeconds > 0f ? elapsed / fillSeconds : 1f;
                float cap = !handled || !clock.Done || config == null || !config.Done ? authAt : AllDone() ? 1f : holdAt;
                if ((!othersReady || !TutorialReady()) && !needLogin) cap = Mathf.Min(cap, waitOthersAt);
                bar.SetTarget(Mathf.Min(timed, cap));
                yield return null;
                if (!waitingBox) elapsed += LoadingClock.Delta;
            }

            if (needLogin)
            {
                OnlineSession.PendingMatch = null;   // mất phiên: vào trận lại từ đầu sau khi đăng nhập
                if (enteringTutorial) TutorialManager.PendingLevelIndex = -1;   // ... sau đăng nhập đi theo LoginDestination
                statusLocked = true;
                statusText.Set(readyLabel);
                yield return new WaitForSecondsRealtime(readyHoldSeconds);
                ShowLoading(false);
                leaving = true;
                login.Finished += dest => StartCoroutine(Enter(dest));
                login.Open(logo, auth.Result);
                yield break;
            }

            statusLocked = true;
            if (resume != null && resume.ended)
            {
                // Ván đã kết thúc lúc vắng (user chốt 30/11/2026): không hiện màn có hạng (ResumeMatchView.ShowEnded), không ghi
                // hạng gần đây — vào màn hình chính (scene đích đã là màn hình chính), ở đó hiện hộp "Ván đã kết thúc".
                Debug.Log($"[Loading] Ván {resume.match?.matchId} đã kết thúc lúc vắng — vào màn hình chính, báo \"Ván đã kết thúc\".");
                OnlineSession.MenuMatchEnded = true;
                resume = null;
            }
            if (resume != null && resume.gone)
            {
                // Ván dở đã bị máy chủ xoá (máy chủ vừa cập nhật — Đợt 3, 30/11/2026; /resume trả 404 nên không có lỗi 'outdated'
                // nào tới máy): báo ngay ở màn Loading bằng đúng hộp trong ván, bấm VỀ MÀN HÌNH CHÍNH rồi mới vào màn hình chính.
                Debug.Log("[Loading] Ván dở không còn trên máy chủ (máy chủ vừa cập nhật) — báo rồi vào màn hình chính.");
                resume = null;
                var box = NoticeDialog.Instance;
                if (box != null)
                {
                    bool home = false;
                    box.ShowMatchGone(Coinpybara.Net.MatchSession.OutdatedText, () => home = true);
                    while (!home) yield return null;
                }
            }
            if (resume != null)
            {
                // Ván dở dang: pop-up Vào lại đè lên màn Loading, không có nút khi ván còn chạy.
                statusText.Set(readyLabel);
                var view = ResumeMatchView.Create();
                var loading = sceneStep;
                if (view != null) yield return view.Run(resume, () => loading.Done);
                if (reportAfterResume)
                {
                    // Hộp xong mới mở phiên ván + báo 'loaded' (#39): máy chủ thôi đánh hộ / bắt đầu bốc thẻ từ lúc này, người chơi
                    // nhận đủ giờ. Chờ hiện trạng rồi mới vào sân; mất kết nối lúc chờ thì đổi dòng chữ như ván mới.
                    bool ready = false;
                    GameServices.Matches.ReportLoaded(waitFor, () =>
                    {
                        ready = true;
                        GameServices.Matches.ConnectionChanged -= OnMatchConnection;
                    });
                    if (!ready)
                    {
                        GameServices.Matches.ConnectionChanged += OnMatchConnection;
                        if (GameServices.Matches.Lost) OnMatchConnection(false);
                    }
                    while (!ready) yield return null;
                }
                Activate(sceneStep);
                yield break;
            }
            statusText.Set(enteringMatch || enteringOffline || enteringTutorial ? readyLabel : "Chào mừng trở lại, " + GameServices.Account.DisplayName + "!");
            yield return new WaitForSecondsRealtime(readyHoldSeconds);
            Activate(sceneStep);
        }

        /// <summary>Sau màn Đăng nhập: hiện lại thanh với "Đang vào game…", nạp scene đích.</summary>
        private IEnumerator Enter(LoginDestination dest)
        {
            bar.ResetTo(0f);
            ShowLoading(true);
            if (logo != null) logo.gameObject.SetActive(false);
            statusText.Set(enteringLabel);

            // State + hộp thư của tài khoản vừa đăng nhập (đã xong màn Đặt tên; tài khoản mới thì tạo state ở đây) — trước khi chọn scene
            // (còn phải Hướng dẫn hay không).
            var cloud = new ServerStateStep();
            StartCoroutine(cloud.Run());
            float waited = 0f;
            bool waitingBox = false;
            while (!cloud.Done)
            {
                if (cloud.Failed && !waitingBox)
                {
                    waitingBox = true;
                    statusText.Set(offlineLabel);
                    var box = NoticeDialog.Instance;
                    if (box == null) Debug.LogError("[Loading] Không có NoticeDialog để báo mất kết nối khi tải hồ sơ.");
                    else box.ShowOffline(() =>
                    {
                        waitingBox = false;
                        statusText.Set(enteringLabel);
                        cloud.Retry();
                    });
                }
                bar.SetTarget(Mathf.Min(fillSeconds > 0f ? waited / fillSeconds : 1f, authAt));
                yield return null;
                if (!waitingBox) waited += LoadingClock.Delta;
            }

            string scene = nextScene;
            if (dest == LoginDestination.Tutorial)
            {
                // Như MainMenuController.PlayTutorial: vào thẳng Hướng dẫn màn 1.
                TutorialManager.PendingLevelIndex = 1;
                scene = gameplayScene;
            }
            else if (PlayerProfile.InOnboarding(GameServices.Account.PlayerId))
            {
                // Đăng nhập (phiên hết hạn, tài khoản cũ…) mà chưa xong các màn bắt buộc → về màn chưa thắng.
                TutorialManager.PendingLevelIndex = PlayerProfile.NextOnboardingLevel();
                scene = gameplayScene;
            }

            var sceneStep = new SceneLoadStep(scene, 0f);
            pendingScene = sceneStep;
            steps.Clear();
            steps.Add(sceneStep);
            StartCoroutine(sceneStep.Run());
            tutorialReady = true;
            if (scene == gameplayScene && TutorialManager.PendingLevelIndex > 0) StartTutorialPrep(TutorialManager.PendingLevelIndex);

            float elapsed = waited;   // thanh chạy tiếp từ chỗ đứng lúc tải hồ sơ
            while (!(AllDone() && bar.Shown >= 1f && TutorialReady()))
            {
                float timed = fillSeconds > 0f ? elapsed / fillSeconds : 1f;
                float cap = AllDone() ? 1f : holdAt;
                if (!TutorialReady()) cap = Mathf.Min(cap, waitOthersAt);
                bar.SetTarget(Mathf.Min(timed, cap));
                yield return null;
                elapsed += LoadingClock.Delta;
            }
            yield return new WaitForSecondsRealtime(readyHoldSeconds);
            Activate(sceneStep);
        }

        // ---------- Mở sẵn ván Hướng dẫn (user chốt 29/11/2026) ----------

        private bool tutorialReady = true;
        private float tutorialSince;

        /// <summary>
        /// Vào màn Hướng dẫn: mở sẵn ván trên máy chủ (SoloMatch.PrepareTutorial) song song với nạp scene. Thanh dừng ở
        /// <see cref="waitOthersAt"/> tới khi máy chủ trả ván — vào sân là chơi ngay, không lộ bàn trống lúc mạng chậm.
        /// </summary>
        private void StartTutorialPrep(int level)
        {
            Coinpybara.Net.SoloMatch.PrepareTutorial(level);
            tutorialReady = false;
            tutorialSince = Time.realtimeSinceStartup;
        }

        /// <summary>Ván mở sẵn đã xong (có ván / mở hỏng) hoặc đã chờ quá <see cref="tutorialWaitSeconds"/>.</summary>
        private bool TutorialReady()
        {
            if (tutorialReady) return true;
            if (Coinpybara.Net.SoloMatch.PreparedReady) tutorialReady = true;
            else if (Time.realtimeSinceStartup - tutorialSince >= tutorialWaitSeconds)
            {
                Debug.LogWarning($"[Loading] Máy chủ chưa trả ván Hướng dẫn sau {tutorialWaitSeconds:0} s — vào sân, sân chờ tiếp.");
                tutorialReady = true;
            }
            return tutorialReady;
        }

        private void Activate(SceneLoadStep sceneStep)
        {
            leaving = true;
            var op = sceneStep != null ? sceneStep.Operation : null;
            if (op == null) return;   // scene không có trong Build Settings — đã báo lỗi ở SceneLoadStep
            // Chuyển thẳng, không lớp phủ: màn Loading đứng ở 100% cho tới khi scene kế hiện ra.
            op.allowSceneActivation = true;
        }

        private void ShowLoading(bool on)
        {
            bar.gameObject.SetActive(on);
            statusText.gameObject.SetActive(on);
            tipText.gameObject.SetActive(on);
        }

        private void LockStatus(string text)
        {
            statusLocked = true;
            lockedText = text;
            statusText.Swap(text);
        }

        /// <summary>Chữ đang khoá ở dòng trạng thái (LockStatus) — để trả lại sau khi hết báo mất kết nối.</summary>
        private string lockedText;
        private bool showingLost, lostWasLocked;
        private string beforeLost;

        /// <summary>Ván online đang chờ ở mốc 80%: phiên ván mất / có lại kết nối.</summary>
        private void OnMatchConnection(bool connected)
        {
            if (!connected)
            {
                if (showingLost) return;
                showingLost = true;
                lostWasLocked = statusLocked;
                beforeLost = lockedText;
                LockStatus(lostLabel);
                return;
            }
            if (!showingLost) return;
            showingLost = false;
            if (lostWasLocked && beforeLost != null) LockStatus(beforeLost);
            else
            {
                statusLocked = false;
                NextStatus(false);
            }
        }

        private void OnDestroy()
        {
            if (GameServices.Matches != null) GameServices.Matches.ConnectionChanged -= OnMatchConnection;
            if (SessionLostWatcher.InterruptLoading == (System.Func<bool>)Interrupt) SessionLostWatcher.InterruptLoading = null;
        }

        // ---------- Bị đẩy ra / máy chủ từ chối giữa lúc đang ở màn Loading (rà lỗi 02/12 #5) ----------

        /// <summary>Scene đích đang nạp dở (LoadSceneAsync chờ kích hoạt) — không huỷ được, phải cho hiện rồi bật về.</summary>
        private SceneLoadStep pendingScene;

        /// <summary>
        /// SessionLostWatcher.BackToLoading khi đang ở chính màn này: dừng luồng (không vào scene đích như bình thường nữa). Chưa
        /// nạp scene đích → false (nạp lại màn Loading như thường). Đã nạp dở → cho scene đích hiện lên, SessionLostWatcher bật
        /// về màn Loading ngay (một lần nạp dở chặn mọi lần nạp scene khác cho tới khi nó được kích hoạt).
        /// </summary>
        private bool Interrupt()
        {
            StopAllCoroutines();
            leaving = true;
            var op = pendingScene != null ? pendingScene.Operation : null;
            if (op == null) return false;
            StartCoroutine(ActivateThenReturn(op));
            return true;
        }

        private static IEnumerator ActivateThenReturn(AsyncOperation op)
        {
            while (op.progress < 0.9f) yield return null;
            op.allowSceneActivation = true;
        }

        private void Update()
        {
            if (!statusLocked && statusIntervalSeconds > 0f && Time.unscaledTime >= nextStatusTime && nextStatusTime > 0f)
            {
                nextStatusTime += statusIntervalSeconds;
                NextStatus(false);
            }
            if (!leaving && Input.GetMouseButtonDown(0)) NextTip(false);
        }

        private bool AllDone()
        {
            foreach (var s in steps)
                if (!s.Done) return false;
            return true;
        }

        private void NextStatus(bool instant)
        {
            if (texts == null || texts.statusLines.Count == 0 || statusText == null) return;
            statusIndex = LoadingTips.PickOther(texts.statusLines.Count, statusIndex);
            if (instant) statusText.Set(texts.statusLines[statusIndex]);
            else statusText.Swap(texts.statusLines[statusIndex]);
        }

        private void NextTip(bool instant)
        {
            if (texts == null || texts.tips.Count == 0 || tipText == null) return;
            tipIndex = LoadingTips.PickOther(texts.tips.Count, tipIndex);
            if (instant) tipText.Set(texts.tips[tipIndex]);
            else tipText.Swap(texts.tips[tipIndex]);
        }
    }
}
