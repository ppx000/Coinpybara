using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using Coinpybara.Auction;
using Coinpybara.Cards;
using Coinpybara.Core;
using Coinpybara.Dice;
using Coinpybara.Player;
using Coinpybara.UI;

namespace Coinpybara.Tutorial
{
    /// <summary>
    /// Bộ điều phối chế độ Hướng dẫn. Đặt trên [GameCore], cạnh GameManager.
    ///
    /// Nguyên tắc: KHÔNG viết lại luật. Game chạy bằng đúng các manager của ván thường; chỗ nào
    /// cần can thiệp thì code ván thường hỏi một hàm static ở đây. Các hàm đó đều trả về giá trị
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

        /// <summary>Đã đi qua màn hình chính → bỏ qua "Test Level" (chỉ dùng khi Play thẳng scene ván đấu).</summary>
        public static bool LaunchedFromMenu;

        /// <summary>Về màn hình chính từ một màn hướng dẫn → màn hình chính mở sẵn bảng chọn màn.</summary>
        public static bool ReturnToLevelSelect;

        [Header("Du lieu")]
        [SerializeField] private TutorialCatalog catalog;

        [Tooltip("Keo asset man vao day de vao thang man do khi bam Play. De trong = van thuong")]
        [SerializeField] private TutorialLevelData testLevel;

        [Header("Nhip")]
        [Tooltip("Het man roi cho bao lau moi hien bang ket qua")]
        [SerializeField] private float resultDelay = 1.2f;
        [Tooltip("Tài khoản mới thắng màn Hướng dẫn bắt buộc cuối cùng: bảng HOÀN THÀNH đếm ngược ngần này giây " +
                 "rồi tự vào màn hình chính dù không bấm nút.")]
        [SerializeField] private int onboardingEnterSeconds = 12;

        private const string OnboardingEnterLabel = "XUẤT PHÁT";

        private TutorialLevelData level;
        private bool onboarding;             // tài khoản mới, đang ở màn bắt buộc (1..PlayerProfile.OnboardingLevels)
        private bool leaving;                // đã gọi chuyển scene — đếm ngược và nút không gọi lần nữa
        private TutorialOverlay overlay;
        private PlayerController human;

        private TutorialStep armedStep;      // bước đang nhận sự kiện (đã qua showAfter)
        private bool stepDisplayed;
        private bool stepDone;
        private int stepProgress;
        private TutorialTrigger pendingTrigger;
        private bool triggerFired;
        private bool levelOver;
        private bool suppressingTurnAudio;

        // ============================================================
        //  CỔNG STATIC CHO CODE VÁN THƯỜNG
        // ============================================================

        public static bool IsActive => Instance != null && Instance.level != null;
        public static TutorialLevelData Level => IsActive ? Instance.level : null;
        public static bool IsGuided => IsActive && Instance.level.IsGuided;
        /// <summary>Đang mở popup giới thiệu đầu màn → chưa phát âm "Tới lượt bạn".</summary>
        public static bool SuppressTurnAudio => IsActive && Instance.suppressingTurnAudio;

        /// <summary>Tài khoản mới đang ở màn Hướng dẫn bắt buộc → Cài đặt trong ván ẩn nút RỜI TRẬN.</summary>
        public static bool LeaveLocked => IsActive && Instance.onboarding;

        /// <summary>Đồng hồ đấu giá tắt hẳn, không hiện.</summary>
        public static bool BidTimerDisabled => IsActive && Instance.level.disableBidTimer;

        /// <summary>Màn Guided: đồng hồ vẫn hiện (để giới thiệu) nhưng đứng yên, không bao giờ tự bỏ cuộc.</summary>
        public static bool BidTimerFrozen => IsGuided;

        /// <summary>Màn Guided: thẻ không tự phóng to — việc đó là của người chơi ở bước "chạm vào lá".</summary>
        public static bool SuppressAutoPeek => IsGuided;

        /// <summary>Màn Guided: bảng tung xúc xắc chờ người chơi bấm, không tự tung sau 5 giây.</summary>
        public static bool UntimedDiceRoll => IsGuided;

        /// <summary>Chốt chờ: đứng yên chừng nào bước đang hiện còn đòi bấm Tiếp, hoặc màn đã kết thúc.</summary>
        public static IEnumerator WaitIfHeld()
        {
            while (IsActive && Instance.IsHolding) yield return null;
        }

        public static bool ShouldSkipTurn(PlayerController p)
            => IsGuided && Instance.level.skipBotTurns && p != null && p.isAI;

        /// <summary>Đủ bảo vật để thắng chưa — màn hướng dẫn có thể hạ mức 6 xuống.</summary>
        public static bool HasReachedGoal(PlayerController p)
        {
            if (p == null) return false;
            if (!IsActive) return p.HasWon();
            return p.RelicCount >= Mathf.Clamp(Instance.level.winRelicCount, 1, 6);
        }

        /// <summary>
        /// Màn Guided: bot làm theo kịch bản cho lá hiện tại, không có kịch bản thì bỏ qua.
        /// Trả về false ở mọi chế độ khác → GameManager dùng logic bot bình thường.
        /// bid = 0 nghĩa là Bỏ cuộc.
        /// </summary>
        public static bool TryGetScriptedBotBid(PlayerController bot, CardData card, int minBid, out int bid)
        {
            bid = 0;
            if (!IsGuided || bot == null || card == null) return false;

            var lvl = Instance.level;
            var entry = lvl.FindBotScript(card.cardId);
            BotAction action;
            int upTo = 0;
            if (entry != null) { action = entry.action; upTo = entry.upTo; }
            else
            {
                var role = lvl.FindRole(card.cardId);
                action = (role != null && role.role == CardRole.BotBuys) ? BotAction.BidMin : BotAction.Pass;
            }

            bool affordable = bot.Coins >= minBid;
            switch (action)
            {
                case BotAction.BidMin:  bid = affordable ? minBid : 0; break;
                case BotAction.BidUpTo: bid = (affordable && minBid <= upTo) ? minBid : 0; break;
                default:                bid = 0; break;
            }

            Debug.Log($"[Tutorial] Bot theo kich ban voi {card.cardId}: {action}" +
                      (action == BotAction.BidUpTo ? $" {upTo}" : "") + $" -> {(bid > 0 ? $"dat {bid} xu" : "bo cuoc")}");
            return true;
        }

        /// <summary>Nút Đặt giá của người chơi. false = thao tác sai, đã nhắc làm lại, KHÔNG được áp dụng.</summary>
        public static bool AllowHumanBid(int amount) => !IsGuided || Instance.CheckBid(amount);

        /// <summary>Nút Bỏ cuộc của người chơi. false = thao tác sai, đã nhắc làm lại.</summary>
        public static bool AllowHumanPass() => !IsGuided || Instance.CheckPass();

        /// <summary>
        /// Gọi lúc sắp sang lượt. Chồng bài kịch bản đã hết → màn tự lo phần kết, trả true để
        /// GameManager dừng vòng lặp lượt (không rút lá null rồi báo lỗi).
        /// </summary>
        public static bool TryHandleDeckExhausted()
        {
            if (!IsActive) return false;
            var deck = DeckManager.Instance;
            if (deck == null || !deck.IsScripted || deck.DrawPileCount > 0) return false;
            Instance.OnDeckExhausted();
            return true;
        }

        private bool IsHolding =>
            levelOver
            || (stepDisplayed && armedStep != null && armedStep.waitFor == TutorialWaitFor.NextButton)
            || (overlay != null && overlay.IsPopupOpen);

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
            TutorialLevelData lvl = null;
            if (PendingLevelIndex > 0 && catalog != null) lvl = catalog.GetLevel(PendingLevelIndex);
            if (PendingLevelIndex > 0 && lvl == null)
                Debug.LogError($"[Tutorial] Khong tim thay man {PendingLevelIndex} trong TutorialCatalog.");
            PendingLevelIndex = -1;

            if (lvl == null && !LaunchedFromMenu) lvl = testLevel;
            if (lvl == null) return false;

            Begin(lvl);
            return true;
        }

        private void Begin(TutorialLevelData lvl)
        {
            level = lvl;
            levelOver = false;
            // Tính lúc vào màn (thắng màn cuối là InOnboarding thành false, mà bảng kết quả vẫn cần biết).
            onboarding = lvl.levelIndex <= PlayerProfile.OnboardingLevels
                         && PlayerProfile.InOnboarding(Coinpybara.Account.GameServices.Account.PlayerId);
            Debug.Log($"<color=#FFB347>[Tutorial] VAO MAN {lvl.levelIndex}: {lvl.title} ({lvl.levelType})" +
                      (onboarding ? " — man bat buoc cua tai khoan moi" : "") + "</color>");

            if (catalog != null && catalog.overlayPrefab != null) overlay = Instantiate(catalog.overlayPrefab);
            else Debug.LogError("[Tutorial] Thieu TutorialCatalog hoac prefab TutorialOverlay — " +
                                "chay menu Coinpybara ▸ Dung du lieu Huong dan.");

            if (lvl.IsGuided)
            {
                if (DiceManager.Instance != null) DiceManager.Instance.QueueScriptedRolls(lvl.scriptedDice);
                if (CoinFlipManager.Instance != null) CoinFlipManager.Instance.QueueScriptedFlips(lvl.scriptedCoins);
            }

            var seats = SeatsFor(lvl.botCount);
            List<CardData> deck = lvl.HasScriptedDeck ? BuildDeck(lvl.scriptedDeck) : null;

            Subscribe();
            // Chặn âm "Tới lượt bạn" phát khi popup mở đầu chưa bấm BẮT ĐẦU (StartNewMatch gọi StartGame ngay bên trong).
            bool hasIntro = overlay != null && !string.IsNullOrWhiteSpace(lvl.introText);
            suppressingTurnAudio = hasIntro;
            GameManager.Instance.StartNewMatch(seats, lvl.startCoins, deck, players =>
            {
                // Trao bảo vật có sẵn TRƯỚC khi các view gắn vào người chơi — lúc Bind chúng
                // tự đồng bộ theo HasRelic, nên tượng hiện sẵn chứ không nhảy lên từng cái.
                if (lvl.startRelics == null) return;
                foreach (var p in players)
                    foreach (int r in lvl.startRelics) p.AddRelic(r);
            });

            human = TurnManager.Instance.Players.Find(p => p != null && !p.isAI);
            if (human != null) human.OnRelicChanged += HandleHumanRelic;

            HideUnusedSeats(seats);

            // Popup mở đầu: màn này dạy gì, cần làm gì. Popup đang mở thì ván đấu đứng yên
            // (IsHolding), nên lá đầu tiên chỉ được rút sau khi bấm BẮT ĐẦU.
            if (hasIntro)
                overlay.ShowPopup($"MÀN {lvl.levelIndex} · {(lvl.title ?? string.Empty).ToUpper()}",
                                  Format(lvl.introText), "BẮT ĐẦU", () =>
                                  {
                                      suppressingTurnAudio = false;
                                      if (TurnManager.Instance != null && TurnManager.Instance.CurrentPlayer == human)
                                          Coinpybara.Audio.AudioService.Play("turn_you");
                                  });
            else suppressingTurnAudio = false;

            if (lvl.IsGuided && overlay != null) StartCoroutine(RunSteps());
        }

        /// <summary>
        /// Ghế theo số bot. Bot duy nhất ngồi ghế TRÊN (id 2) — đối diện người chơi, dễ nhìn;
        /// hai ghế trái/phải bị ẩn hẳn cả capybara lẫn khay.
        /// </summary>
        private static List<int> SeatsFor(int botCount)
        {
            switch (Mathf.Clamp(botCount, 1, 3))
            {
                case 1:  return new List<int> { 0, 2 };
                case 2:  return new List<int> { 0, 1, 3 };
                default: return new List<int> { 0, 1, 2, 3 };
            }
        }

        private static void HideUnusedSeats(List<int> seats)
        {
            foreach (var st in FindObjectsOfType<Player3DStation>(true))
            {
                if (seats.Contains(st.targetPlayerId)) continue;
                st.gameObject.SetActive(false);
                if (st.playerModel != null) st.playerModel.SetActive(false);
            }
        }

        private static List<CardData> BuildDeck(List<string> ids)
        {
            // Bộ 88 lá dựng một lần để tra mẫu theo mã — mỗi mã chỉ có một CardData dùng chung
            // cho mọi bản sao, y như bộ bài thường.
            var byId = new Dictionary<string, CardData>();
            foreach (var c in CardDatabase.CreateStandard88Deck())
                if (!byId.ContainsKey(c.cardId)) byId.Add(c.cardId, c);

            var deck = new List<CardData>();
            foreach (var id in ids)
            {
                if (byId.TryGetValue(id?.Trim() ?? string.Empty, out var card)) deck.Add(card);
                else Debug.LogError($"[Tutorial] Ma the khong ton tai: '{id}' — bo qua.");
            }
            return deck;
        }

        // ============================================================
        //  CÁC BƯỚC HƯỚNG DẪN (màn Guided)
        // ============================================================

        private IEnumerator RunSteps()
        {
            // Đọc xong popup mở đầu rồi mới bắt đầu dắt tay.
            while (overlay.IsPopupOpen) yield return null;

            var steps = level.steps;
            for (int i = 0; i < steps.Count; i++)
            {
                var s = steps[i];
                if (s == null) continue;

                stepDone = false;
                stepProgress = 0;
                stepDisplayed = false;
                armedStep = null;
                overlay.HideCoach();

                // 1. Chờ chuyện cần xảy ra trước (vd "Vòng 2 rồi!" thì phải đợi vòng 2 bắt đầu).
                pendingTrigger = s.showAfter;
                triggerFired = s.showAfter == TutorialTrigger.None;
                while (!triggerFired) yield return null;
                armedStep = s;

                // 2. Chờ đối tượng cần chỉ hiện ra. Trong lúc chờ, ván đấu vẫn chạy bình thường.
                if (s.highlightTarget != TutorialTarget.None)
                    while (!stepDone && !TutorialTargetResolver.TryGetScreenRect(s, out _)) yield return null;

                // Bước có dòng tin mẫu (màn 1 khoanh Bảng tin khi chưa có tin nào): đẩy vào đúng lúc khoanh.
                if (!stepDone && !string.IsNullOrEmpty(s.announcement))
                {
                    if (TabletopUIManager.Instance != null) TabletopUIManager.Instance.ShowAnnouncement(Format(s.announcement));
                    else Debug.LogError("[Tutorial] Buoc co dong tin mau nhung khong thay TabletopUIManager.");
                }

                // 3. Hiện bước và chờ nó xong.
                if (!stepDone)
                {
                    overlay.ShowStep(s, $"MÀN {level.levelIndex} · {(level.title ?? string.Empty).ToUpper()}", Format(s.text));
                    stepDisplayed = true;
                    Debug.Log($"[Tutorial] Buoc {i + 1}/{steps.Count}: cho {s.waitFor}");

                    if (s.waitFor == TutorialWaitFor.NextButton)
                        while (!overlay.ConsumeNextClicked()) yield return null;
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
            var bot = TurnManager.Instance.Players.Find(p => p != null && p.isAI);
            return text.Replace("{me}", human != null ? human.playerName : "Bạn")
                       .Replace("{bot}", bot != null ? bot.playerName : "Bot");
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
        }

        private void Trigger(TutorialTrigger t)
        {
            if (!triggerFired && pendingTrigger == t) triggerFired = true;
        }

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
            var card = (AuctionManager.Instance != null) ? AuctionManager.Instance.CurrentCard : null;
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
                levelOver = true;
                Debug.Log("[Tutorial] Het chong bai kich ban -> kham pha hoan tat.");
                if (overlay != null)
                    overlay.ShowPopup("KHÁM PHÁ HOÀN TẤT!",
                        "Bạn đã xem hết các lá bài của màn này.", "TIẾP TỤC", Win);
                else Win();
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

        private void Win()
        {
            if (resultShown) return;
            resultShown = true;
            levelOver = true;
            // Lưu NGAY lúc thắng, không đợi bảng kết quả — thoát game giữa chừng vẫn giữ tiến trình.
            string reward = GrantWinRewards();
            StartCoroutine(ShowResultAfterDelay(true, null, reward));
        }

        private void Lose(PlayerController winner)
        {
            if (resultShown) return;
            resultShown = true;
            levelOver = true;
            string note = RecordLoss();
            StartCoroutine(ShowResultAfterDelay(false, winner, note));
        }

        /// <summary>
        /// Đánh dấu màn đã xong và phát thưởng — CHỈ ở lần hoàn thành đầu tiên.
        /// Trả về dòng chữ cho bảng kết quả.
        /// </summary>
        private string GrantWinRewards()
        {
            bool first = PlayerProfile.MarkLevelCompleted(level.levelIndex);
            if (!first) return "Bạn đã nhận thưởng màn này ở lần hoàn thành trước.";

            var lines = new List<string>();
            var r = level.reward;
            if (r != null && r.quyt > 0)
            {
                PlayerProfile.AddQuyt(r.quyt);
                lines.Add($"+{r.quyt} Quýt");
            }
            if (r != null && PlayerProfile.UnlockItem(r.unlockItemId))
                lines.Add($"Mở khoá: {PlayerProfile.DisplayName(r.unlockItemId)}");
            if (level.unlocksOnWin != null)
                foreach (var f in level.unlocksOnWin)
                    if (PlayerProfile.UnlockFeature(f)) lines.Add($"Mở khoá tính năng: {PlayerProfile.DisplayName(f)}");

            Debug.Log($"[Tutorial] Phat thuong man {level.levelIndex}: {string.Join(" | ", lines)}");
            return lines.Count > 0 ? string.Join("\n", lines) : null;
        }

        /// <summary>
        /// Cộng một lần thua. Thua đủ số lần quy định thì vẫn mở khoá tính năng (Xếp hạng, Cửa hàng),
        /// còn phần thưởng Quýt / vật phẩm thì chỉ có khi thắng.
        /// </summary>
        private string RecordLoss()
        {
            int losses = PlayerProfile.RecordLoss(level.levelIndex);
            int need = level.unlockFeaturesAfterLosses;
            if (need <= 0 || level.unlocksOnWin == null || level.unlocksOnWin.Count == 0)
                return $"Lần thử thứ {losses}.";

            if (losses < need)
                return $"Lần thử thứ {losses}. Thua {need} lần thì vẫn mở khoá " +
                       $"{string.Join(" và ", level.unlocksOnWin.ConvertAll(PlayerProfile.DisplayName))}.";

            var opened = new List<string>();
            foreach (var f in level.unlocksOnWin)
                if (PlayerProfile.UnlockFeature(f)) opened.Add(PlayerProfile.DisplayName(f));
            return opened.Count > 0
                ? $"Lần thử thứ {losses} — đã mở khoá {string.Join(" và ", opened)}!\nThắng để nhận phần thưởng tốt nghiệp."
                : $"Lần thử thứ {losses}. Thắng để nhận phần thưởng tốt nghiệp.";
        }

        private IEnumerator ShowResultAfterDelay(bool won, PlayerController winner, string note)
        {
            Debug.Log($"<color=#FFB347>[Tutorial] MAN {level.levelIndex}: {(won ? "THANG" : "THUA")}</color>");
            if (overlay != null) overlay.HideCoach();
            yield return new WaitForSeconds(resultDelay);
            Coinpybara.Audio.AudioService.StopMusic(Coinpybara.Audio.MatchAudio.GameMusicFadeOut);   // bảng kết quả màn
            if (overlay == null) yield break;

            string subtitle = $"Màn {level.levelIndex} · {level.title}";
            var next = (catalog != null) ? catalog.GetLevel(level.levelIndex + 1) : null;

            if (won && onboarding)
            {
                // Tài khoản mới: không có lối về màn hình chính cho tới hết màn bắt buộc. Màn cuối thì vào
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

        /// <summary>Vào một màn: đặt màn chờ rồi tải lại scene ván đấu cho sạch trạng thái.</summary>
        public void LoadLevel(int levelIndex)
        {
            Time.timeScale = 1f;
            PendingLevelIndex = levelIndex;
            string scene = (catalog != null && !string.IsNullOrEmpty(catalog.gameplayScene))
                ? catalog.gameplayScene : SceneManager.GetActiveScene().name;
            SceneManager.LoadScene(scene);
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
            var am = AuctionManager.Instance;
            if (am != null)
            {
                am.OnAuctionStarted += HandleAuctionStarted;
                am.OnBidPlaced += HandleBidPlaced;
                am.OnPlayerPassed += HandlePassed;
                am.OnAuctionEnded += HandleAuctionEnded;
                am.OnAuctionCancelled += HandleAuctionCancelled;
            }
            if (TurnManager.Instance != null)
            {
                TurnManager.Instance.OnRoundStarted += HandleRoundStarted;
                TurnManager.Instance.OnGameWon += HandleGameWon;
            }
            if (DeckManager.Instance != null) DeckManager.Instance.OnCardDrawn += HandleCardDrawn;
            if (DiceManager.Instance != null)
            {
                DiceManager.Instance.OnSingleDiceResult += HandleRelicDice;
                DiceManager.Instance.OnUtilityDiceRolled += HandleUtilityDice;
            }
            if (CardResolver.Instance != null) CardResolver.Instance.OnCardResolved += HandleCardResolved;
            if (CardZoomView.Instance != null) CardZoomView.Instance.OnOpened += HandleZoomOpened;
        }

        private void Unsubscribe()
        {
            var am = AuctionManager.Instance;
            if (am != null)
            {
                am.OnAuctionStarted -= HandleAuctionStarted;
                am.OnBidPlaced -= HandleBidPlaced;
                am.OnPlayerPassed -= HandlePassed;
                am.OnAuctionEnded -= HandleAuctionEnded;
                am.OnAuctionCancelled -= HandleAuctionCancelled;
            }
            if (TurnManager.Instance != null)
            {
                TurnManager.Instance.OnRoundStarted -= HandleRoundStarted;
                TurnManager.Instance.OnGameWon -= HandleGameWon;
            }
            if (DeckManager.Instance != null) DeckManager.Instance.OnCardDrawn -= HandleCardDrawn;
            if (DiceManager.Instance != null)
            {
                DiceManager.Instance.OnSingleDiceResult -= HandleRelicDice;
                DiceManager.Instance.OnUtilityDiceRolled -= HandleUtilityDice;
            }
            if (CardResolver.Instance != null) CardResolver.Instance.OnCardResolved -= HandleCardResolved;
            if (CardZoomView.Instance != null) CardZoomView.Instance.OnOpened -= HandleZoomOpened;
            if (human != null) human.OnRelicChanged -= HandleHumanRelic;
        }

        private bool IsHuman(PlayerController p) => p != null && p == human;

        private void HandleAuctionStarted(CardData c, int price, PlayerController first) => Trigger(TutorialTrigger.AuctionOpened);
        private void HandleRoundStarted(int round) => Trigger(TutorialTrigger.RoundStarted);
        private void HandleCardDrawn(CardData c) => Trigger(TutorialTrigger.CardDrawn);
        private void HandleAuctionCancelled(CardData c) => Trigger(TutorialTrigger.AuctionClosed);

        private void HandleAuctionEnded(PlayerController winner, CardData card, int price)
        {
            Trigger(TutorialTrigger.AuctionClosed);
            if (IsHuman(winner)) Signal(TutorialWaitFor.AuctionWon, card != null ? card.cardId : null);
        }

        private void HandleBidPlaced(PlayerController p, int amount)
        {
            if (IsHuman(p)) Signal(TutorialWaitFor.BidPlaced, amount: amount);
        }

        private void HandlePassed(PlayerController p)
        {
            if (IsHuman(p)) Signal(TutorialWaitFor.Passed);
        }

        private void HandleRelicDice(PlayerController p, int value, bool isNew)
        {
            if (IsHuman(p)) Signal(TutorialWaitFor.DiceRolled);
        }

        private void HandleUtilityDice(PlayerController p, int value, string context)
        {
            if (IsHuman(p)) Signal(TutorialWaitFor.DiceRolled);
        }

        private void HandleHumanRelic(int relic, bool acquired)
        {
            if (acquired) Signal(TutorialWaitFor.RelicAcquired);
        }

        private void HandleCardResolved(PlayerController winner, CardData card)
            => Signal(TutorialWaitFor.CardResolved, card != null ? card.cardId : null);

        private void HandleZoomOpened() => Signal(TutorialWaitFor.CardZoomOpened);
    }
}
