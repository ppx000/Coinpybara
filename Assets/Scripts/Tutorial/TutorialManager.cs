using System.Collections;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using Coinpybara.Account;
using Coinpybara.Cards;
using Coinpybara.Core;
using Coinpybara.Net;
using Coinpybara.Player;
using Coinpybara.Rules;
using Coinpybara.UI;

namespace Coinpybara.Tutorial
{
    /// <summary>
    /// Bộ điều phối chế độ Hướng dẫn. Đặt trên [GameCore], cạnh GameManager.
    ///
    /// Nguyên tắc: KHÔNG viết lại luật. Màn chạy bằng đúng lõi luật của ván thường, trên máy chủ (đợt 3, 29/11/2026);
    /// phần kịch bản (bộ bài, xúc xắc, đồng xu, bảo vật có sẵn, bot bỏ lượt, mức thắng, bot đặt giá theo kịch bản) nằm
    /// trên máy chủ — xuất từ asset màn bằng TutorialServerExport, máy này chỉ gửi số màn.
    /// Chỗ cần can thiệp lúc chạy thì GameManager / UI hỏi một hàm static ở đây. Các hàm đó đều trả về giá trị
    /// "như chưa có gì" khi <see cref="IsActive"/> = false, nên ván thường không đổi một li.
    ///
    /// Ván đấu chỉ bị GIỮ LẠI khi bước đang hiện là bước "bấm Tiếp" (hoặc đã hết màn). Giữ ở
    /// các chốt: trước khi rút bài, trước khi mở đấu giá, trước khi bot quyết định, trước mỗi
    /// lượt tung xúc xắc, và trước khi sang lượt — xem <see cref="WaitIfHeld"/>.
    /// </summary>
    public class TutorialManager : MonoBehaviour
    {
        public static TutorialManager Instance { get; private set; }

        /// <summary>
        /// Màn cần chạy sau khi tải lại scene (Thử lại, Màn tiếp, chọn từ danh sách).
        /// Static để sống qua SceneManager.LoadScene. -1 = không có.
        /// </summary>
        public static int PendingLevelIndex = -1;

        [Tooltip("Màn Loading — vào màn kế / chơi lại một màn đều qua đây (mở sẵn ván trên máy chủ).")]
        [SerializeField] private string loadingScene = "Loading";

        /// <summary>Về màn hình chính từ một màn hướng dẫn → màn hình chính mở sẵn bảng chọn màn.</summary>
        public static bool ReturnToLevelSelect;

        /// <summary>
        /// Người chơi vừa bấm BẮT ĐẦU trên bảng mở đầu màn ở màn chọn màn → vào sân thì KHÔNG hiện lại bảng đó (đọc một lần rồi hạ).
        /// Vào màn bằng đường khác (MÀN TIẾP, THỬ LẠI, màn bắt buộc, thẻ Màn tiếp ở màn hình chính) thì cờ tắt → bảng hiện trên sân.
        /// </summary>
        public static bool SkipIntroBoardOnce;

        [Header("Du lieu")]
        [SerializeField] private TutorialCatalog catalog;

        [Header("Nhip")]
        [Tooltip("Het man roi cho bao lau moi hien bang ket qua")]
        [SerializeField] private float resultDelay = 1.2f;
        [Tooltip("Thắng lần đầu màn Hướng dẫn bắt buộc cuối cùng: bảng HOÀN THÀNH đếm ngược ngần này giây " +
                 "rồi tự vào màn hình chính dù không bấm nút.")]
        [SerializeField] private int onboardingEnterSeconds = 12;

        private const string OnboardingEnterLabel = "XUẤT PHÁT";

        private TutorialLevelData level;
        private bool onboarding;             // chưa thắng hết màn bắt buộc, đang ở một trong số đó (1..PlayerProfile.OnboardingLevels)
        private bool leaving;                // đã gọi chuyển scene — đếm ngược và nút không gọi lần nữa
        private TutorialOverlay overlay;
        private LevelIntroBoard introBoard;  // bảng mở đầu màn trên sân; null khi đã tắt / không có
        private PlayerController human;

        private TutorialStep armedStep;      // bước đang nhận sự kiện (đã qua showAfter)
        private bool stepDisplayed;
        private bool stepDone;
        private int stepProgress;
        private bool levelOver;

        // Mốc của showAfter (30/11/2026). Trước đây bước chỉ nhận sự kiện xảy ra SAU khi nó bắt đầu chờ, nên sự kiện tới
        // trong lúc bước liền trước còn chờ đối tượng hiện ra (ván chưa bị giữ) là mất luôn — màn 3 bước 14 chạy đúng
        // chỉ nhờ sớm hơn 1 khung hình. Giờ đếm số lần mỗi loại đã xảy ra và so với mốc lúc bước liền trước BẮT ĐẦU.
        private static readonly int TriggerKinds = System.Enum.GetValues(typeof(TutorialTrigger)).Length;
        /// <summary>Số lần mỗi loại sự kiện mốc đã xảy ra trong màn.</summary>
        private readonly int[] triggerCounts = new int[TriggerKinds];
        /// <summary>Lần thứ mấy của mỗi loại đã được một bước dùng rồi — một sự kiện chỉ mở một bước.</summary>
        private readonly int[] triggerUsed = new int[TriggerKinds];
        /// <summary>Chụp số đếm NGAY lúc bước đang chạy xong (trong Signal / lúc nhận cú bấm Tiếp) — đó là lúc bước kế bắt đầu.</summary>
        private int[] doneMark = new int[TriggerKinds];

        // ============================================================
        //  CỔNG STATIC CHO CODE VÁN THƯỜNG
        // ============================================================

        public static bool IsActive => Instance != null && Instance.level != null;
        public static TutorialLevelData Level => IsActive ? Instance.level : null;
        public static bool IsGuided => IsActive && Instance.level.IsGuided;

        /// <summary>Bước đang hiện khoanh Bảng tin → Bảng tin giữ các dòng, không cho rụng (30/11/2026: tin tắt sau 5 s, khung trống).</summary>
        public static bool HoldingAnnouncements =>
            IsActive && Instance.stepDisplayed && Instance.armedStep != null
            && Instance.armedStep.highlightTarget == TutorialTarget.Announcements;

        /// <summary>Đang ở màn Hướng dẫn bắt buộc, chưa thắng hết → Cài đặt trong ván ẩn nút RỜI TRẬN.</summary>
        public static bool LeaveLocked => IsActive && Instance.onboarding;

        /// <summary>Đồng hồ đấu giá tắt hẳn, không hiện.</summary>
        public static bool BidTimerDisabled => IsActive && Instance.level.disableBidTimer;

        /// <summary>Màn Guided: đồng hồ vẫn hiện (để giới thiệu) nhưng đứng yên, không bao giờ tự bỏ cuộc.</summary>
        public static bool BidTimerFrozen => IsGuided || ClocksPaused;

        /// <summary>Đang mở Cài đặt giữa màn Hướng dẫn: mọi đồng hồ (đặt giá, mời tung, Chợ đen) đứng yên (user chốt 30/11/2026).</summary>
        public static bool ClocksPaused => IsActive && Coinpybara.Menu.InGameMenu.IsSettingsOpen;

        /// <summary>Màn Guided: thẻ không tự phóng to — việc đó là của người chơi ở bước "chạm vào lá".</summary>
        public static bool SuppressAutoPeek => IsGuided;

        /// <summary>Màn Guided: bảng tung xúc xắc chờ người chơi bấm, không tự tung sau 5 giây.</summary>
        public static bool UntimedDiceRoll => IsGuided;

        /// <summary>Chốt chờ: đứng yên chừng nào bước đang hiện còn đòi bấm Tiếp, hoặc màn đã kết thúc.</summary>
        public static IEnumerator WaitIfHeld()
        {
            while (IsActive && Instance.IsHolding) yield return null;
        }

        // Bot đặt giá theo kịch bản màn Guided: chạy trên máy chủ (Server/worker/src/game/tutorial.ts), đọc botScripts / roles
        // trong kịch bản màn mà Unity xuất ra (TutorialServerExport).

        /// <summary>Nút Đặt giá của người chơi. false = thao tác sai, đã nhắc làm lại, KHÔNG được áp dụng.</summary>
        public static bool AllowHumanBid(int amount) => !IsGuided || Instance.CheckBid(amount);

        /// <summary>Nút Bỏ cuộc của người chơi. false = thao tác sai, đã nhắc làm lại.</summary>
        public static bool AllowHumanPass() => !IsGuided || Instance.CheckPass();

        /// <summary>
        /// Chờ tới khi bảng giới thiệu đầu màn (BẮT ĐẦU) / popup đóng. Hẹp hơn <see cref="WaitIfHeld"/>: bước chờ bấm Tiếp
        /// KHÔNG giữ — có bước cần bảng đặt giá + đồng hồ đang hiện để khoanh (màn 1 giới thiệu đồng hồ).
        /// </summary>
        public static IEnumerator WaitWhilePopupOpen()
        {
            while (IsActive && Instance.PopupOpen) yield return null;
        }

        /// <summary>Bảng mở đầu màn đang hiện (kể cả đang mờ dần).</summary>
        private bool IntroBoardOpen => introBoard != null && introBoard.IsOpen;

        /// <summary>Có thứ che sân mà người chơi phải bấm mới đi tiếp: bảng mở đầu màn hoặc pop-up của lớp phủ.</summary>
        private bool PopupOpen => IntroBoardOpen || (overlay != null && overlay.IsPopupOpen);

        private bool IsHolding =>
            levelOver
            // Mở Cài đặt giữa màn: Hướng dẫn tạm dừng, đóng thì chạy tiếp đúng chỗ đó (user chốt 30/11/2026).
            || Coinpybara.Menu.InGameMenu.IsSettingsOpen
            || (stepDisplayed && armedStep != null && armedStep.waitFor == TutorialWaitFor.NextButton)
            || PopupOpen;

        // ============================================================
        //  VÒNG ĐỜI
        // ============================================================

        private void Awake()
        {
            if (Instance == null) Instance = this;
            else { Destroy(this); return; }
        }

        private void Start()
        {
            // Nút MENU cho cả ván thường lẫn màn hướng dẫn — chỉ khi đã có scene màn hình chính.
            if (catalog != null && catalog.inGameMenuPrefab != null && MenuSceneAvailable())
            {
                var menu = Instantiate(catalog.inGameMenuPrefab);
                menu.Init(GoToMenu);
            }
        }

        private bool MenuSceneAvailable()
            => catalog != null && !string.IsNullOrEmpty(catalog.menuScene)
               && Application.CanStreamedLevelBeLoaded(catalog.menuScene);

        private void OnDestroy()
        {
            if (Instance != this) return;
            Unsubscribe();
            level = null;
            Instance = null;
        }

        /// <summary>
        /// GameManager.Start gọi trước khi tự mở ván thường. true = đã vào màn hướng dẫn,
        /// GameManager đừng mở ván thường nữa.
        /// </summary>
        public bool TryBeginPendingLevel()
        {
            // Cờ "đã bấm BẮT ĐẦU trên bảng ở màn chọn màn": đọc một lần rồi hạ, dù màn có vào được hay không.
            bool skipIntroBoard = SkipIntroBoardOnce;
            SkipIntroBoardOnce = false;

            TutorialLevelData lvl = null;
            if (PendingLevelIndex > 0 && catalog != null) lvl = catalog.GetLevel(PendingLevelIndex);
            if (PendingLevelIndex > 0 && lvl == null)
                Debug.LogError($"[Tutorial] Khong tim thay man {PendingLevelIndex} trong TutorialCatalog.");
            PendingLevelIndex = -1;

            if (lvl == null) return false;

            Begin(lvl, skipIntroBoard);
            return true;
        }

        /// <summary>
        /// Mở bảng mở đầu màn trên sân ván. BẮT ĐẦU → bảng mờ đi rồi bị huỷ, ván chạy (bảng vẫn tính là đang mở tới lúc mờ xong,
        /// nên ván chưa chạy dưới bảng đang tan). ← (chỉ ngoài màn bắt buộc) → về màn hình chính, mở sẵn màn chọn màn.
        /// Thiếu nội dung hoặc thiếu prefab → báo lỗi, ván chạy luôn không có bảng.
        /// </summary>
        private void OpenIntroBoard(TutorialLevelData lvl)
        {
            if (lvl.intro == null || string.IsNullOrWhiteSpace(lvl.intro.goal))
            {
                Debug.LogError($"[Tutorial] Màn {lvl.levelIndex} chưa có nội dung bảng mở đầu — chạy menu Coinpybara ▸ Dựng dữ liệu Hướng dẫn.");
                return;
            }
            var board = LevelIntroBoard.Spawn(gameObject.scene);
            if (board == null) return;
            introBoard = board;
            board.Show(lvl, showBack: !onboarding,
                       onStart: () => board.Hide(true, () =>
                       {
                           if (introBoard == board) introBoard = null;
                           if (board != null) Destroy(board.gameObject);
                       }),
                       onBack: GoToMenu, fadeIn: false);
        }

        private void Begin(TutorialLevelData lvl, bool skipIntroBoard)
        {
            level = lvl;
            levelOver = false;
            // Tính lúc vào màn (thắng màn cuối là InOnboarding thành false, mà bảng kết quả vẫn cần biết).
            onboarding = lvl.levelIndex <= PlayerProfile.OnboardingLevels
                         && PlayerProfile.InOnboarding(Coinpybara.Account.GameServices.Account.PlayerId);
            Debug.Log($"<color=#FFB347>[Tutorial] VAO MAN {lvl.levelIndex}: {lvl.title} ({lvl.levelType})" +
                      (onboarding ? " — man bat buoc, chua thang het" : "") + "</color>");

            if (catalog != null && catalog.overlayPrefab != null) overlay = Instantiate(catalog.overlayPrefab);
            else Debug.LogError("[Tutorial] Thieu TutorialCatalog hoac prefab TutorialOverlay — " +
                                "chay menu Coinpybara ▸ Dung du lieu Huong dan.");

            var seats = SeatsFor(lvl.botCount);

            Subscribe();
            // Bảng mở đầu màn: màn này dạy gì, cần làm gì (thay cho pop-up giới thiệu cũ — user chốt 08/12/2026: hiện MỌI lần vào màn).
            // Bảng đang mở thì ván đấu đứng yên (IsHolding / WaitWhilePopupOpen nhìn cả bảng), nên lá đầu tiên chỉ được rút sau khi
            // bấm BẮT ĐẦU — bảng đặt giá (và âm "Tới lượt bạn" đi kèm nó) không thể hiện dưới bảng.
            // Mở TRƯỚC khi nhận ván (rà lỗi 02/12 K8): ván đã mở sẵn ở màn Loading thì StartSoloMatch nhận ngay trong cùng lời
            // gọi, bảng hỏi + đồng hồ bắt đầu trước khi có bảng → WaitWhilePopupOpen không thấy bảng, thanh thời gian bị trừ
            // dưới bảng BẮT ĐẦU. Tên máy trên bảng được cập nhật khi máy chủ trả ván (xem chỗ ghi tên máy bên dưới).
            if (!skipIntroBoard) OpenIntroBoard(lvl);

            // Luật chạy trên máy chủ (đợt 3, 29/11/2026): máy chủ giữ phần luật của màn (bộ bài, xúc xắc, đồng xu, bảo vật
            // có sẵn, bot bỏ lượt, mức thắng, bot đặt giá theo kịch bản — xuất từ asset này bằng TutorialServerExport).
            // Máy này chỉ gửi số màn; lời thoại, bước dắt tay, chốt chờ vẫn chạy ở đây.
            GameManager.Instance.StartSoloMatch(seats.Count, lvl.levelIndex);
            // Người chơi có khi máy chủ trả tin đầu tiên.
            StartCoroutine(BindHumanWhenReady());

            HideUnusedSeats(seats);

            if (lvl.IsGuided && overlay != null) StartCoroutine(RunSteps());
        }

        /// <summary>
        /// Ghế theo số bot (MatchLayout): bot duy nhất ngồi ghế TRÊN (id 2) — đối diện người chơi, dễ nhìn;
        /// hai ghế trái/phải bị ẩn hẳn cả capybara lẫn khay.
        /// </summary>
        private static List<int> SeatsFor(int botCount) => MatchLayout.Seats(Mathf.Clamp(botCount, 1, 3) + 1);

        private static void HideUnusedSeats(List<int> seats) => MatchLayout.HideUnusedSeats(seats);

        private IEnumerator BindHumanWhenReady()
        {
            while (human == null)
            {
                var gm = GameManager.Instance;
                if (gm == null) yield break;
                human = gm.Players.Find(p => p != null && !p.isAI);
                if (human == null) yield return null;
            }
            human.OnRelicChanged += HandleHumanRelic;
        }

        // ============================================================
        //  CÁC BƯỚC HƯỚNG DẪN (màn Guided)
        // ============================================================

        private IEnumerator RunSteps()
        {
            // Đọc xong bảng mở đầu màn rồi mới bắt đầu dắt tay.
            while (PopupOpen) yield return null;

            doneMark = (int[])triggerCounts.Clone();
            int[] prevStart = doneMark;   // mốc lúc bước liền trước bắt đầu (bước đầu: lúc vào dắt tay)
            var steps = level.steps;
            for (int i = 0; i < steps.Count; i++)
            {
                var s = steps[i];
                if (s == null) continue;

                int[] curStart = doneMark;   // bước này bắt đầu đúng lúc bước trước xong
                stepDone = false;
                stepProgress = 0;
                stepDisplayed = false;
                armedStep = null;
                overlay.HideCoach();

                // 1. Chờ chuyện cần xảy ra trước (vd "Vòng 2 rồi!" thì phải đợi vòng 2 bắt đầu): tính cả lần xảy ra từ lúc
                // bước liền trước bắt đầu, trừ lần đã mở một bước khác.
                if (s.showAfter != TutorialTrigger.None)
                {
                    int t = (int)s.showAfter;
                    int mark = Mathf.Max(prevStart[t], triggerUsed[t]);
                    while (triggerCounts[t] <= mark) yield return null;
                    triggerUsed[t] = mark + 1;
                }
                prevStart = curStart;
                armedStep = s;

                // 2. Chờ đối tượng cần chỉ hiện ra. Trong lúc chờ, ván đấu vẫn chạy bình thường.
                if (s.highlightTarget != TutorialTarget.None)
                    while (!stepDone && !TutorialTargetResolver.TryGetScreenRect(s, out _)) yield return null;

                // Bước có dòng tin mẫu (màn 1 khoanh Bảng tin khi chưa có tin nào): đẩy vào đúng lúc khoanh.
                if (!stepDone && !string.IsNullOrEmpty(s.announcement))
                {
                    // Dòng mẫu không phải sự kiện của ván → trong Nhật ký nằm trên cùng, không lẫn sau "[LƯỢT] …" (user chốt 29/11/2026).
                    if (TabletopUIManager.Instance != null) TabletopUIManager.Instance.ShowAnnouncement(Format(s.announcement), logAtTop: true);
                    else Debug.LogError("[Tutorial] Buoc co dong tin mau nhung khong thay TabletopUIManager.");
                }

                // 3. Hiện bước và chờ nó xong.
                if (!stepDone)
                {
                    overlay.ShowStep(s, $"MÀN {level.levelIndex} · {(level.title ?? string.Empty).ToUpper()}", Format(s.text));
                    stepDisplayed = true;
                    Coinpybara.Analytics.GameAnalytics.TutorialStep(level.levelIndex, i + 1);   // thống kê: bỏ ở bước nào trong màn
                    Debug.Log($"[Tutorial] Buoc {i + 1}/{steps.Count}: cho {s.waitFor}");

                    if (s.waitFor == TutorialWaitFor.NextButton)
                    {
                        while (!overlay.ConsumeNextClicked()) yield return null;
                        doneMark = (int[])triggerCounts.Clone();   // ván đứng yên tới cú bấm nên chụp ở đây là đúng lúc
                    }
                    else
                        while (!stepDone) yield return null;
                }

                stepDisplayed = false;
                armedStep = null;
            }

            overlay.HideCoach();
            Debug.Log("[Tutorial] Xong het cac buoc.");
            if (level.winCondition == TutorialWinCondition.AllStepsDone) Win();
        }

        private string Format(string text)
        {
            if (string.IsNullOrEmpty(text)) return string.Empty;
            // Tên tính trên máy theo ghế, đúng như GameManager đặt cho ván một người (tin 'state' không mang tên) — bảng
            // BẮT ĐẦU mở trước khi máy chủ trả ván (chậm > 20 s, mở hỏng rồi THỬ LẠI) vẫn đúng tên (30/11/2026).
            var seats = SeatsFor(level.botCount);
            return text.Replace("{me}", Coinpybara.Account.GameServices.Account.DisplayName)
                       .Replace("{bot}", GameManager.SeatName(seats[1]));
        }

        /// <summary>Một sự kiện xảy ra. Chỉ tính cho bước đang nhận sự kiện và đúng loại nó chờ.</summary>
        private void Signal(TutorialWaitFor kind, string cardId = null, int amount = 0)
        {
            var s = armedStep;
            if (s == null || stepDone || s.waitFor != kind) return;

            switch (kind)
            {
                case TutorialWaitFor.BidPlaced:
                    if (amount < s.amount) return;
                    break;

                case TutorialWaitFor.AuctionWon:
                case TutorialWaitFor.CardResolved:
                    if (!string.IsNullOrEmpty(s.cardId) && s.cardId != cardId) return;
                    break;

                case TutorialWaitFor.DiceRolled:
                case TutorialWaitFor.RelicAcquired:
                    stepProgress++;
                    if (stepProgress < Mathf.Max(1, s.amount)) return;
                    break;
            }

            stepDone = true;
            // Chụp mốc ngay trong sự kiện, không đợi coroutine chạy lại (sự kiện kế có thể tới cùng khung hình).
            doneMark = (int[])triggerCounts.Clone();
        }

        /// <summary>Một sự kiện mốc của showAfter vừa xảy ra.</summary>
        private void Count(TutorialTrigger t) => triggerCounts[(int)t]++;

        // ============================================================
        //  KIỂM TRA THAO TÁC CỦA NGƯỜI CHƠI
        // ============================================================

        private bool CheckBid(int amount)
        {
            var s = armedStep;
            if (s != null && s.waitFor == TutorialWaitFor.Passed)
                return Reject("Ở bước này hãy bấm BỎ CUỘC nhé.");
            if (s != null && s.waitFor == TutorialWaitFor.BidPlaced && amount < s.amount)
                return Reject($"Chưa đúng rồi — kéo thanh lên {s.amount} xu rồi bấm Đặt giá.");

            var role = level.FindRole(CurrentAuctionCardId());
            if (role != null && role.role == CardRole.BotBuys)
                return Reject("Lá này hãy nhường cho đối thủ — bấm BỎ CUỘC.");
            return true;
        }

        private bool CheckPass()
        {
            var s = armedStep;
            if (s != null && s.waitFor == TutorialWaitFor.BidPlaced)
                return Reject("Ở bước này cần ĐẶT GIÁ, đừng bỏ cuộc nhé.");

            var role = level.FindRole(CurrentAuctionCardId());
            if (role != null && role.role == CardRole.PlayerMustBuy)
                return Reject("Lá này bạn cần mua — hãy đặt giá.");
            return true;
        }

        private bool Reject(string message)
        {
            Debug.Log($"[Tutorial] Thao tac sai -> lam lai: {message}");
            if (overlay != null && overlay.IsCoachVisible) overlay.FlashHint(message);
            else if (TabletopUIManager.Instance != null) TabletopUIManager.Instance.ShowAnnouncement("[HƯỚNG DẪN] " + message);
            return false;
        }

        private static string CurrentAuctionCardId()
        {
            var card = (GameManager.Instance != null) ? GameManager.Instance.AuctionCard : null;
            return (card != null) ? card.cardId : null;
        }

        // ============================================================
        //  KẾT THÚC MÀN
        // ============================================================

        private void OnDeckExhausted()
        {
            if (levelOver) return;

            if (level.winCondition == TutorialWinCondition.ScriptedDeckExhausted)
            {
                Debug.Log("[Tutorial] Het chong bai kich ban -> kham pha hoan tat.");
                // Báo máy chủ NGAY lúc hết bài, không đợi bấm TIẾP TỤC (tutorialComplete — máy chủ kiểm ván rồi mới ghi màn xong + thưởng).
                // Nút TIẾP TỤC chỉ còn mở bảng kết quả.
                BeginWin(reward =>
                {
                    if (overlay != null)
                        overlay.ShowPopup("KHÁM PHÁ HOÀN TẤT!",
                            "Bạn đã xem hết các lá bài của màn này.", "TIẾP TỤC",
                            () => StartCoroutine(ShowResultAfterDelay(true, null, reward)));
                    else StartCoroutine(ShowResultAfterDelay(true, null, reward));
                });
            }
            else
            {
                // Màn Guided: ván đứng lại ở đây, các bước còn lại (nếu có) vẫn chạy tiếp.
                Debug.Log("[Tutorial] Chong bai kich ban da het — dung vong lap luot.");
            }
        }

        private void HandleGameWon(PlayerController winner)
        {
            if (levelOver || level.winCondition != TutorialWinCondition.FinishFirst) return;
            if (winner == human) Win();
            else Lose(winner);
        }

        private bool resultShown;
        /// <summary>Lần thắng này có thưởng Quýt (lần đầu qua màn) — bảng kết quả hiện thì kêu quyt_gain.</summary>
        private bool quytRewarded;

        private void Win() => BeginWin(reward => StartCoroutine(ShowResultAfterDelay(true, null, reward)));

        /// <summary>
        /// Chốt thắng màn (một lần): dừng ván rồi báo máy chủ (lệnh <c>tutorialComplete {level, matchId}</c>, vòng chờ). Máy chủ tự kiểm ván
        /// Hướng dẫn đó (chồng bài kịch bản chạy hết + lá bắt buộc đã mua / người thắng là ghế 0), ghi màn xong và phát thưởng MỘT lần
        /// (Quýt, đồ, tính năng). Máy chủ chưa kịp có kết quả ván (notReady) thì hỏi lại tới ~5 giây (CommandRunner), rồi coi như mất
        /// mạng (hộp MẤT KẾT NỐI, THỬ LẠI). Không công nhận thắng (invalid notVerified) → báo "Có lỗi xảy ra…", không phát thưởng.
        /// <paramref name="withReward"/> nhận dòng chữ thưởng cho bảng kết quả (null = không có gì để báo). false = đã chốt kết quả rồi.
        /// </summary>
        private bool BeginWin(System.Action<string> withReward)
        {
            if (resultShown) return false;
            resultShown = true;
            levelOver = true;
            string matchId = GameManager.Instance != null ? GameManager.Instance.ServerMatchId : null;
            if (string.IsNullOrEmpty(matchId))
            {
                Debug.LogError("[Tutorial] Không có mã ván máy chủ để báo xong màn — không phát thưởng.");
                withReward(null);
                return true;
            }
            int levelIndex = level.levelIndex;
            CommandRunner.Run("tutorialComplete", new JObject { ["level"] = levelIndex, ["matchId"] = matchId }, r =>
            {
                if (this == null) return;
                if (r.Ok) { withReward(RewardLines(r.Result)); return; }
                // Lỗi thật (invalid notVerified…): CommandRunner đã báo nhanh "Có lỗi xảy ra, thử lại sau nhé" (mã lạ → MessageFor mặc định).
                // Lời từ chối chung (bảo trì / cập nhật), mất mạng, màn chồng đổi tài khoản: CommandRunner không gọi lại đây.
                Debug.LogError($"[Tutorial] Máy chủ không công nhận thắng màn {levelIndex} (mã {r.Code}) — hiện bảng thua, không phát thưởng.");
                if (r.Code == "busy") NoticeDialog.Instance?.Toast(AuthText.FailedText);   // chưa gửi được lệnh nên CommandRunner chưa báo gì
                StartCoroutine(ShowResultAfterDelay(false, null, null));   // bảng thua có sẵn (user chốt 04/12), báo nhanh ở trên là đủ
            }, retryNotReady: true);
            return true;
        }

        /// <summary>
        /// Dòng chữ thưởng cho bảng kết quả, theo <c>result</c> của tutorialComplete ({granted, quyt, itemId, features[]}) — thưởng do máy chủ
        /// phát, state đã là bản mới. Màn đã xong từ trước (granted = false) thì báo "đã nhận thưởng ở lần trước".
        /// </summary>
        private string RewardLines(JToken result)
        {
            if (result == null || (bool?)result["granted"] != true) return "Bạn đã nhận thưởng màn này ở lần hoàn thành trước.";

            var lines = new List<string>();
            int quyt = (int)result["quyt"];
            if (quyt > 0)
            {
                lines.Add($"+{quyt} Quýt");
                quytRewarded = true;   // tiếng nhận Quýt phát lúc bảng kết quả hiện (ShowResultAfterDelay)
            }
            // Món + tính năng mở khoá gộp MỘT dòng (user báo 06/12/2026: màn 10 có 2 dòng mở khoá đè lên dòng Quýt trong ô thưởng).
            var unlocked = new List<string>();
            string itemId = (string)result["itemId"];
            if (!string.IsNullOrEmpty(itemId)) unlocked.Add(PlayerProfile.DisplayName(itemId));
            if (result["features"] is JArray features)
                foreach (var f in features) unlocked.Add(PlayerProfile.DisplayName((string)f));
            if (unlocked.Count > 0) lines.Add("Mở khoá: " + string.Join(" · ", unlocked));

            Debug.Log($"[Tutorial] Phat thuong man {level.levelIndex}: {string.Join(" | ", lines)}");
            return lines.Count > 0 ? string.Join("\n", lines) : null;
        }

        private void Lose(PlayerController winner)
        {
            if (resultShown) return;
            resultShown = true;
            levelOver = true;
            string note = LossNote();
            StartCoroutine(ShowResultAfterDelay(false, winner, note));
        }

        /// <summary>
        /// Chữ cho bảng "CHƯA VỀ NHẤT". Máy chủ TỰ ghi lần thua (và mở tính năng khi đủ số lần) lúc ván xong — app không gửi gì; chữ ở đây
        /// tính theo luật đó từ state hiện có (+1 lần thua này). Lát sau tải lại state để màn hình chính thấy đúng.
        /// </summary>
        private string LossNote()
        {
            ServiceRunner.After(2.5f, () => ServerState.RefreshQuiet(null));
            // User chốt 06/12/2026: bỏ "Lần thử thứ N" (không đếm lần thử nữa); màn không mở gì khi thua thì không có ô ghi chú.
            int losses = PlayerProfile.GetLosses(level.levelIndex) + 1;
            int need = level.unlockFeaturesAfterLosses;
            if (need <= 0 || level.unlocksOnWin == null || level.unlocksOnWin.Count == 0) return null;

            if (losses < need)
                return $"Thua thêm {need - losses} ván nữa là mở khoá " +
                       $"{string.Join(" và ", level.unlocksOnWin.ConvertAll(PlayerProfile.DisplayName))}.";

            var opened = new List<string>();
            foreach (var f in level.unlocksOnWin)
                if (!PlayerProfile.IsFeatureUnlocked(f)) opened.Add(PlayerProfile.DisplayName(f));
            return opened.Count > 0
                ? $"Đã mở khoá {string.Join(" và ", opened)}!\nThắng để nhận thưởng tốt nghiệp."
                : "Thắng để nhận thưởng tốt nghiệp.";
        }

        private IEnumerator ShowResultAfterDelay(bool won, PlayerController winner, string note)
        {
            Debug.Log($"<color=#FFB347>[Tutorial] MAN {level.levelIndex}: {(won ? "THANG" : "THUA")}</color>");
            if (overlay != null) overlay.HideCoach();
            yield return new WaitForSeconds(resultDelay);
            Coinpybara.Audio.AudioService.StopMusic(Coinpybara.Audio.MatchAudio.GameMusicFadeOut);   // bảng kết quả màn
            if (won && quytRewarded) Coinpybara.Audio.AudioService.Play("quyt_gain");   // user chọn âm 30/11/2026
            if (overlay == null) yield break;

            string subtitle = $"Màn {level.levelIndex} · {level.title}";
            var next = (catalog != null) ? catalog.GetLevel(level.levelIndex + 1) : null;

            if (won && onboarding)
            {
                // Chưa thắng hết màn bắt buộc: không có lối về màn hình chính. Màn cuối thì vào
                // thẳng màn hình chính (không mở bảng chọn màn), tự vào sau onboardingEnterSeconds giây.
                if (level.levelIndex < PlayerProfile.OnboardingLevels)
                {
                    if (next == null) Debug.LogError($"[Tutorial] Thieu man {level.levelIndex + 1} trong TutorialCatalog.");
                    else overlay.ShowResult(true, "HOÀN THÀNH!", subtitle, note,
                                            "MÀN TIẾP", () => LoadLevel(next.levelIndex), null, null);
                }
                else
                {
                    overlay.ShowResult(true, "HOÀN THÀNH!", subtitle, note,
                                       $"{OnboardingEnterLabel} ({onboardingEnterSeconds})", EnterMainScreen, null, null);
                    StartCoroutine(OnboardingCountdown());
                }
            }
            else if (won)
            {
                string primary = (next != null) ? "MÀN TIẾP" : "VỀ DANH SÁCH";
                System.Action onPrimary = (next != null) ? () => LoadLevel(next.levelIndex) : (System.Action)GoToMenu;
                overlay.ShowResult(true, "HOÀN THÀNH!", subtitle, note,
                                   primary, onPrimary,
                                   (next != null) ? "VỀ DANH SÁCH" : null, GoToMenu);
            }
            else
            {
                string who = (winner != null) ? $"{winner.playerName} đã về nhất." : string.Empty;
                overlay.ShowResult(false, "CHƯA VỀ NHẤT", subtitle + "\n" + who, note,
                                   "THỬ LẠI", () => LoadLevel(level.levelIndex),
                                   "VỀ DANH SÁCH", GoToMenu);
            }
        }

        /// <summary>
        /// Vào một màn (MÀN TIẾP / THỬ LẠI): đặt màn chờ rồi qua màn Loading — màn Loading mở sẵn ván trên máy chủ trong lúc nạp
        /// lại scene ván đấu, vào sân là chơi ngay (user chốt 29/11/2026: trước đây nạp thẳng, mạng chậm thì lộ bàn trống như treo).
        /// </summary>
        public void LoadLevel(int levelIndex)
        {
            Time.timeScale = 1f;
            PendingLevelIndex = levelIndex;
            SceneManager.LoadScene(loadingScene);
        }

        /// <summary>Đếm ngược trên nút của bảng HOÀN THÀNH màn bắt buộc cuối, hết giờ thì tự vào màn hình chính.</summary>
        private IEnumerator OnboardingCountdown()
        {
            for (int s = onboardingEnterSeconds; s > 0 && !leaving; s--)
            {
                overlay.SetResultPrimaryLabel($"{OnboardingEnterLabel} ({s})");
                yield return new WaitForSecondsRealtime(1f);
            }
            EnterMainScreen();
        }

        /// <summary>Xong màn bắt buộc cuối: vào màn hình chính (không mở bảng chọn màn).</summary>
        private void EnterMainScreen()
        {
            if (leaving) return;
            leaving = true;
            Time.timeScale = 1f;
            PendingLevelIndex = -1;
            ReturnToLevelSelect = false;
            if (MenuSceneAvailable()) SceneManager.LoadScene(catalog.menuScene);
            else Debug.LogError("[Tutorial] Chua co scene man hinh chinh trong Build Settings — khong vao duoc man hinh chinh.");
        }

        /// <summary>Về màn hình chính. Đang trong màn hướng dẫn thì màn hình chính mở sẵn bảng chọn màn.</summary>
        public void GoToMenu()
        {
            Time.timeScale = 1f;
            PendingLevelIndex = -1;
            ReturnToLevelSelect = IsActive;

            if (MenuSceneAvailable())
                SceneManager.LoadScene(catalog.menuScene);
            else
            {
                Debug.LogWarning($"[Tutorial] Chua co scene man hinh chinh trong Build Settings — tai lai scene van dau.");
                SceneManager.LoadScene(SceneManager.GetActiveScene().name);
            }
        }

        // ============================================================
        //  SỰ KIỆN
        // ============================================================

        private void Subscribe()
        {
            MatchFeed.OnEvent -= HandleMatchEvent;
            MatchFeed.OnEvent += HandleMatchEvent;
            if (CardZoomView.Instance != null) CardZoomView.Instance.OnOpened += HandleZoomOpened;
        }

        private void Unsubscribe()
        {
            MatchFeed.OnEvent -= HandleMatchEvent;
            if (CardZoomView.Instance != null) CardZoomView.Instance.OnOpened -= HandleZoomOpened;
            if (human != null) human.OnRelicChanged -= HandleHumanRelic;
        }

        private bool IsHuman(int playerId) => human != null && human.playerId == playerId;

        private void HandleMatchEvent(MatchEvent e)
        {
            switch (e)
            {
                case AuctionStarted _: Count(TutorialTrigger.AuctionOpened); break;
                case RoundStarted _:   Count(TutorialTrigger.RoundStarted); break;
                case CardDrawn _:      Count(TutorialTrigger.CardDrawn); break;
                case AuctionCancelled _: Count(TutorialTrigger.AuctionClosed); break;

                case AuctionWon w:
                    Count(TutorialTrigger.AuctionClosed);   // đếm TRƯỚC Signal: lần đóng này không mở bước sau
                    if (IsHuman(w.player)) Signal(TutorialWaitFor.AuctionWon, w.cardId);
                    break;

                case BidPlaced b:
                    if (IsHuman(b.player)) Signal(TutorialWaitFor.BidPlaced, amount: b.amount);
                    break;

                case Passed p:
                    if (IsHuman(p.player)) Signal(TutorialWaitFor.Passed);
                    break;

                // Tung tìm bảo vật đếm theo kết quả (RelicRollResult); tung cho hiệu ứng thẻ đếm theo DiceRolled.
                case RelicRollResult r:
                    if (IsHuman(r.player)) Signal(TutorialWaitFor.DiceRolled);
                    break;
                case DiceRolled d when d.purpose == RollPurpose.Effect:
                    if (IsHuman(d.player)) Signal(TutorialWaitFor.DiceRolled);
                    break;

                case ResolveFinished r when !r.nested:
                    Signal(TutorialWaitFor.CardResolved, r.cardId);
                    break;

                case DeckExhausted _: OnDeckExhausted(); break;
                case GameWon g:       HandleGameWon(MatchFeed.Player(g.player)); break;
            }
        }

        private void HandleHumanRelic(int relic, bool acquired)
        {
            if (acquired) Signal(TutorialWaitFor.RelicAcquired);
        }

        private void HandleZoomOpened() => Signal(TutorialWaitFor.CardZoomOpened);
    }
}
