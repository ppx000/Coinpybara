using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Coinpybara.Cards;
using Coinpybara.Enums;
using Coinpybara.Player;
using Coinpybara.Rules;
using Coinpybara.Tutorial;
using Coinpybara.UI;

namespace Coinpybara.Core
{
    /// <summary>
    /// BỘ ĐIỀU PHỐI VÁN ĐẤU. Luật chạy trên máy chủ (bản TypeScript, Server/worker) cho MỌI ván: Chơi với máy, Hướng dẫn,
    /// online (29/11/2026 — Unity không còn lõi luật). Lớp này:
    /// 1. phát lại từng sự kiện máy chủ gửi về lên <see cref="MatchFeed"/>, chờ hoạt ảnh ở giữa (xúc xắc nằm yên, thẻ lật
    ///    xong…) và cập nhật bản hiển thị (PlayerController) đúng lúc;
    /// 2. tới chỗ máy chủ chờ mình quyết định thì mở bảng hỏi (đặt giá 18 s, tung 5 s, Chợ đen 12 s, chọn đối thủ / bảo
    ///    vật) rồi gửi lệnh lên; ván một người thì tự diễn cảnh bot nghĩ trước khi phát quyết định bot đã gửi;
    /// 3. giữ các chốt của màn Hướng dẫn (TutorialManager.WaitIfHeld).
    ///
    /// Giữ tên GameManager để scene ván đấu không mất liên kết.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [Header("Game Configuration")]
        [Range(2, 4)]
        [SerializeField] private int playerCount = 4;
        [SerializeField] private bool autoStartGame = true;

        [Header("Nhip do van dau")]
        [Tooltip("Cho bao lau sau khi bat dau luot moi rut bai")]
        [SerializeField] private float drawDelay = 0.8f;

        [Tooltip("Cho bao lau sau khi lat bai roi moi mo dau gia — de nguoi choi kip doc the")]
        [SerializeField] private float revealDelay = 2.2f;

        [Tooltip("Bot suy nghi it nhat bao nhieu giay truoc khi dat gia")]
        [SerializeField] private float botThinkMin = 3f;

        [Tooltip("Bot suy nghi nhieu nhat bao nhieu giay — moi luot bot random trong khoang nay")]
        [SerializeField] private float botThinkMax = 5f;

        [Tooltip("Cho hoat anh (xuc xac, phong to the) toi da bao nhieu giay roi di tiep du sao — chong treo van")]
        [SerializeField] private float maxPresentationWait = 20f;

        [Header("Dong ho dat gia")]
        [Tooltip("So giay toi da cho moi luot dat gia cua NGUOI CHOI THAT. Het gio thi tu dong Bo cuoc. 0 = tat.")]
        [SerializeField] private float bidTimeoutSeconds = 18f;

        [Header("Nhip xuc xac")]
        [Tooltip("Cho xuc xac nam phang TOI DA bay nhieu giay (ThrowSync). Binh thuong Dice3DView bao som hon nhieu.")]
        [SerializeField] private float diceShowSeconds = 2.3f;
        [Tooltip("Xuc xac vua nam phang thi doi them bay nhieu giay roi moi lo ket qua")]
        [SerializeField] private float revealBeatSeconds = 0.15f;
        [Tooltip("Cho toi da khi phai mo phong tai cho (khong co cu bake hop) — lau hon diceShowSeconds")]
        [SerializeField] private float maxThrowWaitSeconds = 4f;

        [Header("Nhip dong xu")]
        [SerializeField] private float coinRevealSeconds = 2.2f;
        [Tooltip("Dong xu vua nam phang thi doi them bay nhieu giay roi moi lo ket qua")]
        [SerializeField] private float coinRevealBeat = 0.15f;
        [Tooltip("Lo ket qua xong, cho bay nhieu giay cho nguoi choi doc SAP/NGUA roi hieu ung cua the moi chay")]
        [SerializeField] private float coinReadSeconds = 0.35f;
        [Tooltip("Cho toi da khi phai mo phong tai cho (khong co cu bake hop)")]
        [SerializeField] private float coinMaxWaitSeconds = 4f;

        // Cặp bảo vật — khớp Server/worker/src/game/pacing.ts (PAIRS_INTRO_MS / PAIR_HUMAN_MS / PAIR_BOT_MS).
        [Header("Nhip cap bao vat")]
        [Tooltip("Bang CAP BAO VAT dau van: van cho co dinh bay lau roi moi toi luot dau (user chot 06/12/2026)")]
        [SerializeField] private float pairsIntroSeconds = 5f;
        [Tooltip("Chinh minh kich hoat cap: bang kich hoat giua san")]
        [SerializeField] private float pairOwnSeconds = 2.4f;
        [Tooltip("Nguoi khac kich hoat cap: chi chip tren dai nay")]
        [SerializeField] private float pairOtherSeconds = 1.2f;
        [Tooltip("Bieu ngu VONG n luot qua giua san truoc khi phat luong (khop ROUND_BANNER_MS may chu)")]
        [SerializeField] private float roundBannerSeconds = 1.2f;

        [Header("Runtime State")]
        [SerializeField] private GamePhase currentPhase = GamePhase.Setup;
        [SerializeField] private CardData currentDrawnCard;

        public GamePhase CurrentPhase => currentPhase;
        public CardData CurrentDrawnCard => currentDrawnCard;

        // ---------- Bản hiển thị (khớp cái đang hiện trên bàn, có thể đi sau lõi vài sự kiện) ----------

        private readonly List<PlayerController> players = new List<PlayerController>();
        private Dictionary<string, CardData> cards = new Dictionary<string, CardData>();

        public List<PlayerController> Players => players;
        public int CurrentRound { get; private set; }
        /// <summary>Người đang tới lượt rút bài.</summary>
        public PlayerController CurrentPlayer { get; private set; }

        public PlayerController GetPlayerById(int id) => players.Find(p => p != null && p.playerId == id);
        public List<PlayerController> GetOpponents(PlayerController self) => players.FindAll(p => p != null && p != self);

        public CardData Card(string id) => id != null && cards.TryGetValue(id, out var c) ? c : null;

        // Đấu giá đang hiện
        public CardData AuctionCard { get; private set; }
        public bool IsAuctionActive => AuctionCard != null;
        public int CurrentBid { get; private set; }
        public int MinNextBid { get; private set; }
        public PlayerController CurrentBidder { get; private set; }
        public PlayerController HighestBidder { get; private set; }

        // Chồng bài đang hiện
        /// <summary>Mặt lưng lá trên cùng chồng rút (thẻ thường / Huyền Bí khác lưng).</summary>
        public DeckTop DeckTopBack { get; private set; } = DeckTop.Empty;
        public int DrawPileCount { get; private set; }
        public bool IsScriptedDeck { get; private set; }

        // Cặp bảo vật của ván (PairsDealt / ảnh chụp). Tắt (Hướng dẫn) thì PairsOn = false, mọi người không có cặp.
        public bool PairsOn { get; private set; }
        /// <summary>Số xu Cộng hưởng nhận / Xung khắc mất của ván (chỉnh trên trang quản trị) — giao diện ghi "+3" / "−3".</summary>
        public int PairResonanceCoins { get; private set; }
        public int PairConflictCoins { get; private set; }
        public float PairOwnSeconds => pairOwnSeconds;
        public float PairOtherSeconds => pairOtherSeconds;

        // ---------- Đồng hồ đặt giá ----------

        /// <summary>(người đang tới lượt, số giây còn lại). Bắn mỗi frame khi đồng hồ chạy.</summary>
        public event Action<PlayerController, float> OnBidTimerTick;
        /// <summary>Đồng hồ dừng (hết phiên đấu giá).</summary>
        public event Action OnBidTimerStopped;
        public bool IsBidTimerRunning => bidTimerRunning;
        /// <summary>Tổng thời gian một lượt đặt giá (viền thời gian tính tỉ lệ theo số này).</summary>
        public float BidTimeoutSeconds => bidTimeoutSeconds;

        private float bidTimeRemaining;
        private bool bidTimerRunning;
        private PlayerController bidTimerOwner;
        /// <summary>
        /// Hạn chót máy chủ của lượt đặt giá đang đếm (theo <see cref="Coinpybara.Online.OnlineRunner.Now"/>), &lt; 0 = không có.
        /// Có hạn chót thì mỗi khung hình tính lại số giây còn — không trừ dần theo khung hình, vì lúc app bị dừng
        /// (chuyển app, kéo thanh thông báo) không có khung hình nào và khung đầu sau đó bị Unity kẹp 0,33 s.
        /// </summary>
        private float bidDeadlineAt = -1f;

        /// <summary>Sự kiện dựng lại bàn khi vào lại ván (lá đang giữa sân, đấu giá dở) — phát trước sự kiện mới của máy chủ.</summary>
        private readonly Queue<MatchEvent> queue = new Queue<MatchEvent>();
        private Command? humanCommand;
        /// <summary>Chỗ máy chủ đang hỏi — nút Đặt giá / Bỏ cuộc kiểm theo đây.</summary>
        private Pending asking;
        private bool popSpotlightAfterThrow;

        /// <summary>Mã ván máy chủ đang chơi (Hướng dẫn: gửi kèm lệnh tutorialComplete). null = chưa có ván.</summary>
        public string ServerMatchId => net != null ? net.info.matchId : null;

        public void SetPhase(GamePhase phase) => currentPhase = phase;

        private void Awake()
        {
            if (Instance == null) Instance = this;
            else Destroy(gameObject);
        }

        private void Start()
        {
            // Nhiệm vụ / thành tựu / hạng: MÁY CHỦ tự tính lúc ván xong (Đợt 6) — app không còn đếm trong ván.
            // Rung nhẹ cho ghế 0 (tung xúc xắc, thắng đấu giá, tới lượt) — HANDOFF Cài đặt mục 5.1.
            Coinpybara.Settings.Haptics.AttachToMatch();
            // Nhạc ván + âm rút thẻ, tới lượt, đọc đồng xu — HANDOFF Âm thanh đợt 1.
            Coinpybara.Audio.MatchAudio.Attach();

            // Ván online đang chờ (vào từ ghép bàn / Phòng chờ, hoặc Loading đưa vào lại ván dở) xét TRƯỚC Hướng dẫn: trước đây
            // vào lại ván dở từ Loading bị "Màn thử" của Hướng dẫn chen ngang (30/11/2026).
            var online = autoStartGame ? Coinpybara.Online.OnlineSession.TakePendingMatch() : null;
            if (online != null)
            {
                StartOnlineMatch(online);
                return;
            }

            // Có màn hướng dẫn đang chờ (chọn từ danh sách, Thử lại, Màn tiếp) thì vào màn đó thay vì ván thường.
            if (TutorialManager.Instance != null && TutorialManager.Instance.TryBeginPendingLevel()) return;

            if (!autoStartGame) return;

            // Chơi với máy (luật chạy trên máy chủ, đợt 3 — 29/11/2026): số người chọn ở pop-up CHẾ ĐỘ (2–4),
            // mở thẳng scene này thì theo playerCount.
            StartSoloMatch(MatchSetup.OfflinePlayers ?? playerCount);
        }

        /// <summary>
        /// Ván một người trên máy chủ: Chơi với máy (<paramref name="tutorialLevel"/> = 0, có bốc thẻ chọn lượt) hoặc một màn
        /// Hướng dẫn (máy chủ giữ kịch bản màn, mình đi trước). Bot quyết ngay bên máy chủ; máy này tự diễn cảnh bot nghĩ.
        /// Người chơi (bản hiển thị) có khi máy chủ trả tin đầu tiên. Không mở được thì hiện hộp báo rõ lý do + THỬ LẠI.
        /// </summary>
        public void StartSoloMatch(int players, int tutorialLevel = 0)
        {
            ResetForNewMatch();
            var seats = MatchLayout.Seats(players);
            MatchLayout.HideUnusedSeats(seats);
            // Màn Hướng dẫn: thường đã mở sẵn ở màn Loading (SoloMatch.PrepareTutorial) — nhận luôn.
            Coinpybara.Net.SoloMatch.OpenOrTake(players, tutorialLevel, (session, error) =>
            {
                if (this == null) { if (session != null) { session.Leave(); session.Dispose(); } return; }   // đã rời scene
                if (session == null)
                {
                    // Máy chủ từ chối vì bị đẩy ra / bảo trì / bị khoá: app đang về màn Loading (rà lỗi 02/12 #24) — không báo lỗi ván.
                    if (Coinpybara.Account.SessionLostWatcher.Returning) return;
                    var box = NoticeDialog.Instance;
                    if (box != null && !InForcedTutorial) box.ShowServerDown(error, () => StartSoloMatch(players, tutorialLevel), GoHome);
                    else GoHome();
                    return;
                }
                StartServerMatch(session, session.info, seats, solo: true);
                Coinpybara.Online.OnlineMatchHud.SpawnSolo(session);   // "Đang kết nối lại…" lúc rớt mạng
            });
        }

        /// <summary>
        /// Ván online: người thứ i của ván ngồi ghế MatchLayout.Seats(n)[i] (mình ghế 0). Tên + nhân vật của từng người.
        /// Sự kiện tới từ máy chủ, Unity chỉ gửi lệnh của mình.
        /// </summary>
        private void StartOnlineMatch(Coinpybara.Online.MatchInfo match)
        {
            var seats = MatchLayout.Seats(match.players.Count);
            Coinpybara.Account.GameServices.Matches.Enter(match);
            var session = (Coinpybara.Account.GameServices.Matches as Coinpybara.Net.NetMatchService)?.Session;
            if (session == null)
            {
                Debug.LogError("[GameManager] Không có phiên ván máy chủ cho ván online — về màn hình chính.");
                GoHome();
                return;
            }
            StartServerMatch(session, match, seats, solo: false);
            MatchLayout.HideUnusedSeats(seats);
            Coinpybara.Online.OnlineMatchHud.Spawn(match, seats);
        }

        private void OnDestroy()
        {
            if (Instance != this) return;
            Instance = null;
            DetachServer();
            MatchFeed.Reset();   // rời scene ván đấu: không ai còn nghe ván cũ
        }

        /// <summary>Dọn trạng thái ván trước (chốt hoạt ảnh, đèn, đồng hồ, hàng đợi) trước khi mở ván mới.</summary>
        private void ResetForNewMatch()
        {
            StopAllCoroutines();
            currentPhase = GamePhase.Setup;
            PresentationGate.Reset();   // phong truong hop van truoc co chot bi ket
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (!Coinpybara.Online.MatchRebuild.InProgress) PacingProbe.Reset();   // số đo nhịp: dựng lại bàn giữa ván thì giữ số liệu
#endif
            ThrowSync.Reset();         // ... hoac con dem xuc xac / dong xu chua nam phang
            TurnSpotlight.Reset();      // ... hoac con ket den chieu o ai do
            PanelTimer.Hide();          // ... hoặc còn viền thời gian của ván / màn trước (PanelTimer static sống qua lần nạp scene)
            PlayerPalette.ClearAvatarOverrides();   // ván online trước đè mặt các ghế
            StopBidTimer();
            queue.Clear();
            humanCommand = null;
            AuctionCard = null;
            currentDrawnCard = null;
            asking = null;
            DetachServer();
            netNext = 0;
            netAsk = 0;
        }

        /// <summary>
        /// Thôi nghe phiên ván máy chủ cũ (mở ván mới / rời scene). Ván một người do GameManager tự mở: báo Rời ván (máy chủ
        /// xoá ván ngay — ván một người không vào lại) rồi đóng kết nối. Ván online thì NetMatchService giữ phiên.
        /// </summary>
        private void DetachServer()
        {
            if (net != null)
            {
                net.Rejected -= OnServerReject;
                net.Gone -= OnServerMatchGone;
                if (netSolo)
                {
                    net.Leave();
                    net.Dispose();
                }
            }
            net = null;
            netSolo = false;
        }

        // ============================================================
        //  VÁN TRÊN MÁY CHỦ
        // ============================================================

        /// <summary>Phiên ván trên máy chủ (null = chưa có ván).</summary>
        private Coinpybara.Net.MatchSession net;
        /// <summary>Sự kiện máy chủ kế tiếp cần phát (số thứ tự bên máy chủ).</summary>
        private int netNext;
        /// <summary>Ván một người (Chơi với máy / Hướng dẫn): GameManager tự mở phiên; bot quyết ngay nên máy này diễn nhịp bot.</summary>
        private bool netSolo;
        /// <summary>Lần bot quyết định kế tiếp cần diễn (chỉ số trong MatchSession.asks).</summary>
        private int netAsk;

        /// <summary>
        /// Mở ván máy chủ: người chơi theo danh sách ván (mình ghế 0, người thứ i ngồi seats[i]); chờ tin 'state' đầu tiên.
        /// Có ảnh chụp hiện trạng (vào lại sau khi tắt game / ván đã chạy) → bày bàn theo ảnh chụp, phát tiếp sự kiện mới.
        /// Đang bốc thẻ → pop-up Bốc thẻ theo máy chủ, lật xong phát sự kiện mở ván.
        /// Ván một người (<paramref name="solo"/>): không bao giờ vào lại sau khi tắt game, nên luôn bày bàn theo lúc mở ván
        /// (tin 'state' trường start) rồi phát sự kiện từ đầu.
        /// </summary>
        private void StartServerMatch(Coinpybara.Net.MatchSession session, Coinpybara.Online.MatchInfo match, List<int> seats, bool solo)
        {
            ResetForNewMatch();
            net = session;
            netSolo = solo;
            netMatch = solo ? null : match;
            cards = CardDatabase.CreateMatchCards();
            session.Gone += OnServerMatchGone;
            Coinpybara.Analytics.GameAnalytics.Screen(TutorialManager.IsActive ? "match_tutorial" : "match");
            // Phiên mở sẵn (Loading: Hướng dẫn, vào lại ván dở) đã bị máy chủ báo không còn trước lúc GameManager kịp nghe.
            if (session.GoneCode != null) { OnServerMatchGone(session.GoneCode); return; }
            Debug.Log($"<color=cyan>[GameManager] Van may chu {match.matchId}, {seats.Count} nguoi, minh ghe may chu {match.serverYou}</color>");
            StartCoroutine(ServerMatchFlow(session, match, seats));
        }

        private IEnumerator ServerMatchFlow(Coinpybara.Net.MatchSession s, Coinpybara.Online.MatchInfo match, List<int> seats)
        {
            while (!s.HasState && s.GoneCode == null) yield return null;
            if (s.GoneCode != null) yield break;

            // Người chơi: ván online theo ảnh chụp (nếu có); ván một người theo lúc mở ván; chưa có lõi luật thì 0 xu, chưa có gì.
            bool solo = netSolo;
            var snap = solo ? null : s.snapshot;
            if (snap != null && s.result != null)
            {
                EndedWhileAway();
                yield break;
            }
            var rows = solo ? s.start : snap?["players"] as Newtonsoft.Json.Linq.JArray;
            foreach (var p in players) if (p != null) Destroy(p.gameObject);
            players.Clear();
            for (int k = 0; k < seats.Count; k++)
            {
                int id = seats[k];
                var who = k < match.players.Count ? match.players[k] : null;
                int coins = 0;
                var relics = new bool[6];
                PlayerStatus status = default;
                if (rows != null)
                    foreach (var row in rows)
                        if (Coinpybara.Net.NetJson.Int(row["seat"], -9) == id)
                        {
                            coins = Coinpybara.Net.NetJson.Int(row["coins"]);
                            if (row["relics"] is Newtonsoft.Json.Linq.JArray rel) foreach (var r in rel) if ((int)r >= 1 && (int)r <= 6) relics[(int)r - 1] = true;
                            status = row["status"]?.ToObject<PlayerStatus>(Coinpybara.Net.NetJson.Serializer) ?? default;
                        }
                string name = k == 0 ? Coinpybara.Account.GameServices.Account.DisplayName : who?.name ?? SeatName(id);
                var go = new GameObject($"Player_{id + 1}_{name}");
                go.transform.SetParent(transform);
                var pc = go.AddComponent<PlayerController>();
                // Mình ghế 0; người khác (người thật hay bot) do máy chủ quyết → coi như "không phải mình".
                pc.Initialize(id, name, PlayerPalette.Get(id), ai: k > 0, coins, relics, status);
                players.Add(pc);
                // Bot ván một người mặc như ván offline; người ván online mặc nhân vật thật của họ.
                if (!solo && k > 0 && who != null) Coinpybara.Online.OnlineSeats.ShowCharacter(id, who.characterId);
            }
            MatchFeed.Publish(new PlayersReady { players = players });
            yield return null;   // một frame cho các view đăng ký nghe trong Start

            if (snap != null)
            {
                // Cặp bảo vật theo ảnh chụp (vào lại ván giữa chừng: không hiện lại bảng công bố — PairsDealt nằm trước mốc `at`).
                if (snap["pairRules"] is Newtonsoft.Json.Linq.JObject pr && rows != null)
                {
                    var all = new List<PairInfo>();
                    foreach (var row in rows)
                        if (row["pairs"] is Newtonsoft.Json.Linq.JArray pa)
                            foreach (var x in pa)
                                all.Add(new PairInfo
                                {
                                    player = Coinpybara.Net.NetJson.Int(row["seat"], -9),
                                    kind = x["kind"].ToObject<PairKind>(Coinpybara.Net.NetJson.Serializer),
                                    a = Coinpybara.Net.NetJson.Int(x["a"]),
                                    b = Coinpybara.Net.NetJson.Int(x["b"]),
                                });
                    SetPairs(Coinpybara.Net.NetJson.Int(pr["resonanceCoins"]), Coinpybara.Net.NetJson.Int(pr["conflictCoins"]), all);
                }

                // Bày bàn theo ảnh chụp: chồng bài, vòng, người tới lượt; đấu giá đang dở thì dựng lại lá + thanh đấu giá.
                int at = Coinpybara.Net.NetJson.Int(snap["at"]);
                netNext = Mathf.Clamp(at, 0, s.events.Count);
                var deck = snap["deck"];
                SetDeck(Coinpybara.Net.NetParse.Enum(deck?["top"], DeckTop.Normal), Coinpybara.Net.NetJson.Int(deck?["drawCount"]));
                IsScriptedDeck = (bool?)deck?["scripted"] ?? false;
                CurrentRound = Coinpybara.Net.NetJson.Int(snap["round"]);
                CurrentPlayer = P(Coinpybara.Net.NetJson.Int(snap["turnPlayer"], -1));
                string cardId = (string)snap["cardId"];
                var auction = snap["auction"] as Newtonsoft.Json.Linq.JObject;
                // Chồng bài đã vẽ ở Start lúc chưa có ảnh chụp (mặt lưng rỗng) → vẽ lại theo ảnh chụp.
                var pile = FindObjectOfType<DeckPileView>();
                if (pile != null) pile.Refresh();
                else Debug.LogError("[GameManager] Khong thay DeckPileView trong scene van dau — chay lai Coinpybara ▸ Dựng sân đấu.");
                // Lá trong ảnh chụp đã có người mua (đang giải hiệu ứng, user chốt 30/11/2026): không dựng lại lá — giữa
                // bàn để trống như lúc chơi bình thường sau khi lá đã bay về tay người mua; chỉ dựng lại đèn chiếu của lượt
                // này (người mua / người đang tung tìm bảo vật). Không phát lại sự kiện nào
                // và không phát TurnStarted giả (không thêm dòng bảng tin, không rung).
                bool bought = cardId != null && RestoreSpotlight(s.events, netNext, cardId);
                if (cardId != null && !bought)
                {
                    var restore = new List<MatchEvent> { new CardDrawn { cardId = cardId, top = DeckTopBack, drawCount = DrawPileCount } };
                    var bidding = s.turn?.pending;
                    if (auction != null && bidding != null && bidding.kind == PendingKind.Bid)
                    {
                        int bid = Coinpybara.Net.NetJson.Int(auction["currentBid"]);
                        bool anyBid = (bool?)auction["anyBid"] ?? false;
                        restore.Add(new AuctionStarted { cardId = cardId, startBid = bid, firstBidder = bidding.player });
                        // Cao độ tiếng đặt giá tính từ GIÁ SÀN của phiên (ảnh chụp mang startBid — rà lỗi 02/12 #38), không từ giá
                        // đang cao nhất (trước đây tụt giọng giữa phiên sau khi dựng lại bàn). Máy chủ cũ không gửi → giá hiện tại.
                        Coinpybara.Audio.MatchAudio.RestoreAuctionFloor(Coinpybara.Net.NetJson.Int(auction["startBid"], bid));
                        // Đã có người trả giá: dựng lại giá đang cao nhất + người giữ giá (thanh đấu giá, đèn chiếu).
                        if (anyBid)
                            restore.Add(new BidderTurn
                            {
                                player = bidding.player, currentBid = bid, minBid = bidding.minBid,
                                highest = Coinpybara.Net.NetJson.Int(auction["highest"], -1),
                            });
                    }
                    // Sự kiện tự tạo để bày lại bàn: không phát lại tiếng rút thẻ / mở đấu giá (#38).
                    foreach (var e in restore) { Coinpybara.Audio.MatchAudio.Silence(e); queue.Enqueue(e); }
                }
                // Dựng lại bàn đúng lúc minigame đang chạy: nhạc minigame (nhớ nhạc ván để hết minigame quay về) — rà lỗi 02/12 #10.
                if (MinigameOpen(s.events, netNext)) Coinpybara.Audio.MatchAudio.ResumeMinigame();
                Debug.Log($"[GameManager] Vao lai van: bay ban theo anh chup (su kien {at}), vong {CurrentRound}");
            }
            else if (s.draw != null || s.events.Count == 0)
            {
                // Chơi với máy: báo máy chủ sân đã dựng xong — máy chủ mở bốc thẻ (5 s chọn) từ lúc này, không phải lúc tạo
                // ván (user báo 30/11/2026: gần như chưa lần nào chọn được thẻ). Ván online đã báo ở màn Loading.
                if (solo) s.SendLoaded();
                // Bốc thẻ chọn lượt theo máy chủ (chờ tin 'draw' nếu chưa tới).
                while (s.draw == null && s.GoneCode == null) yield return null;
                if (s.GoneCode != null) yield break;
                if (s.draw["revealedAt"] == null || s.draw["revealedAt"].Type == Newtonsoft.Json.Linq.JTokenType.Null)
                {
                    // Dựng lại bàn giữa lúc bốc thẻ (rời game ≥ 3 s giờ luôn dựng lại — 30/11/2026): gỡ lớp mờ trước khi mở
                    // pop-up, kẻo lớp mờ (Canvas 890) che pop-up suốt lúc chọn thẻ.
                    if (Coinpybara.Online.MatchRebuild.InProgress) Coinpybara.Online.MatchRebuild.End();
                    var popup = TurnDrawPopup.Create();
                    if (popup != null)
                    {
                        var draw = new Coinpybara.Net.ServerTurnDraw(s);
                        yield return popup.Play(draw, DrawPeople(seats));
                        draw.Dispose();
                    }
                }
                netNext = 0;
            }
            StartCoroutine(RunServerMatch());
            // Scene này nạp lại để dựng bàn theo ảnh chụp (MatchRebuild): bàn đã bày — gỡ lớp mờ.
            if (Coinpybara.Online.MatchRebuild.InProgress) Coinpybara.Online.MatchRebuild.End();
        }

        /// <summary>
        /// Vào bàn theo ảnh chụp (dựng lại bàn / vào lại ván) mà ván đã có kết quả (user chốt 30/11/2026): không bày bàn, không
        /// chiếu bục thắng, không phát GameWon (nên không tính nhiệm vụ, không ghi hạng gần đây) — về thẳng màn hình chính, ở đó
        /// hiện hộp "Ván đã kết thúc" (OnlineSession.MenuMatchEnded). Ván đang chơi mà có người thắng thì RunServerMatch vẫn
        /// chiếu bục thắng như cũ. Lịch sử đấu user sẽ thiết kế sau.
        /// </summary>
        private void EndedWhileAway()
        {
            Debug.Log("[GameManager] Vào bàn theo ảnh chụp mà ván đã kết thúc — về màn hình chính, báo \"Ván đã kết thúc\".");
            StopBidTimer();
            Coinpybara.Account.GameServices.Matches.Finish();
            Coinpybara.Online.MatchRebuild.End();
            Coinpybara.Online.OnlineSession.MenuMatchEnded = true;
            GoHome();
        }

        // ============================================================
        //  BÀY LẠI BÀN (ván online — user chốt 29/11/2026)
        // ============================================================
        // Game bị dừng (chuyển app / mất focus) thì máy chủ vẫn chạy; quay lại máy này phải phát dần từng sự kiện cũ, tụt
        // xa ván thật. Giờ DỰNG LẠI BÀN từ ảnh chụp máy chủ (MatchRebuild: nạp lại scene ván theo đường "vào lại ván", lớp mờ
        // + vòng xoay chặn bấm, không chữ) khi:
        //   • rời game ≥ RebuildAwaySeconds rồi quay lại — LUÔN dựng lại, không xét có lỡ việc hay không (user chốt 30/11/2026:
        //     lúc quay lại, tin máy chủ còn nằm trong hộp thư / kết nối có thể đã chết nên không biết chắc đã lỡ gì; phiên
        //     mới lấy 'state' mới nên bàn và hạn chót đều đúng lại);
        //   • đang chơi mà trễ máy chủ quá RebuildLagSeconds: các sự kiện chưa phát cộng lại quá ngần đó giây hoạt ảnh, hoặc
        //     sự kiện kế tiếp đã về quá ngần đó giây mà vẫn còn hơn RebuildMinBacklogSeconds hoạt ảnh. Trễ ít thì để tự bắt kịp.
        // Bỏ cách tua nhanh (user chốt: làm cách ít rủi ro trước). Nhật ký không có các việc đã lỡ.
        // Ván một người không áp dụng (không có hạn chót, ván đứng chờ).

        private const float RebuildAwaySeconds = 3f;
        private const float RebuildLagSeconds = 10f;
        /// <summary>Sự kiện chờ quá lâu mà hoạt ảnh tồn ít hơn ngần này giây thì không dựng lại (phát tiếp là kịp).</summary>
        private const float RebuildMinBacklogSeconds = 3f;

        /// <summary>Ván online đang chơi (để dựng lại bàn).</summary>
        private Coinpybara.Online.MatchInfo netMatch;
        private float awaySince = -1f;

        private void OnApplicationPause(bool paused) => NoteAway(paused);
        private void OnApplicationFocus(bool focus) => NoteAway(!focus);

        private void NoteAway(bool away)
        {
            float now = Time.realtimeSinceStartup;
            if (away) { if (awaySince < 0f) awaySince = now; return; }
            float gone = awaySince < 0f ? 0f : now - awaySince;
            awaySince = -1f;
            if (net != null && !netSolo && gone >= RebuildAwaySeconds)
                Rebuild($"quay lại sau {gone:0.0} s");
        }

        /// <summary>
        /// Số giây hoạt ảnh của các sự kiện chưa phát — cùng nhịp với máy chủ (Server/worker/src/game/pacing.ts eventMs).
        /// </summary>
        private float BacklogSeconds()
        {
            float sec = 0f;
            for (int i = netNext; i < net.events.Count; i++)
            {
                switch (net.events[i])
                {
                    case TurnStarted _: sec += 0.8f; break;
                    case CardDrawn _: sec += 2.2f; break;
                    case AuctionWon _: sec += 2.5f; break;
                    case DiceRolled _: sec += 2.45f; break;
                    case CoinFlipped _: sec += 2.7f; break;
                    case TurnEnded _: sec += 0.3f; break;
                    case Beat b: sec += b.seconds; break;
                }
            }
            return sec;
        }

        /// <summary>Đang chơi mà trễ máy chủ quá RebuildLagSeconds (theo hoạt ảnh tồn, hoặc sự kiện kế tiếp chờ quá lâu).</summary>
        private bool TooFarBehind(Coinpybara.Net.MatchSession s)
        {
            if (netSolo || netNext >= s.events.Count) return false;
            float backlog = BacklogSeconds();
            if (backlog > RebuildLagSeconds) return true;
            // Sự kiện kế tiếp đã chờ quá lâu: chỉ tính là trễ khi còn đáng kể hoạt ảnh phải phát. Máy đứng hình (Editor biên dịch
            // lại giữa lúc Play, máy giật) rồi chạy lại mà chỉ còn vài việc ngắn thì cứ phát tiếp — 30/11/2026 từng dựng lại bàn
            // vì 2 sự kiện ~0 s sau lúc Editor biên dịch lại hơn 10 s.
            bool waitedLong = netNext < s.eventArrivedAt.Count
                              && Coinpybara.Online.OnlineRunner.Now - s.eventArrivedAt[netNext] > RebuildLagSeconds;
            return waitedLong && backlog > RebuildMinBacklogSeconds;
        }

        /// <summary>Nạp lại scene ván, bày bàn theo ảnh chụp máy chủ như lúc mở lại game giữa ván.</summary>
        private void Rebuild(string why)
        {
            // Đã chiếu hết ván (bục thắng đang hiện, phiên ván đã đóng): không dựng lại — kẻo ra "Ván đã kết thúc" giữa màn thắng.
            if (Coinpybara.Online.MatchRebuild.InProgress || netMatch == null || currentPhase == GamePhase.GameOver) return;
            // Bị đẩy ra / máy chủ từ chối: app đang về màn Loading (rà lỗi 02/12 #4) — không nạp lại scene ván.
            if (Coinpybara.Account.SessionLostWatcher.Returning || Coinpybara.Account.SessionLostWatcher.KickedPending) return;
            // Máy chủ đã báo ván không còn (hộp "Ván này không còn" đang hiện): không dựng lại — kẻo nạp lại scene rồi hiện hộp
            // lần nữa (lỗi soát Đợt 1, A1).
            if (net == null || net.GoneCode != null) return;
            if (!(Coinpybara.Account.GameServices.Matches is Coinpybara.Net.NetMatchService service))
            {
                Debug.LogError("[GameManager] Không phải ván máy chủ — không dựng lại bàn được.");
                return;
            }
            // Đang chờ máy chủ xác nhận Rời ván: phiên mới của Dựng lại bàn không mang lệnh rời — không dựng lại.
            if (service.Leaving) return;
            Debug.Log($"[GameManager] Dựng lại bàn ({why}): {net.events.Count - netNext} sự kiện chưa phát (~{BacklogSeconds():0} s hoạt ảnh).");
            StopAllCoroutines();
            Coinpybara.Online.MatchRebuild.Begin(Coinpybara.Online.OnlineMatchHud.Instance);
            service.Reopen(netMatch);
            Coinpybara.Online.OnlineSession.PendingMatch = netMatch;
            UnityEngine.SceneManagement.SceneManager.LoadScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name);
        }

        /// <summary>
        /// Số ghế dùng để phá hoà ở bục thắng / hạng gần đây (VictoryPodiumView.Rank): ván online thì là số ghế MÁY CHỦ — máy
        /// chủ xếp hạng theo ghế của nó, còn mỗi máy xoay "mình" về ghế Unity 0 nên số ghế Unity khác nhau giữa các máy (lỗi
        /// soát Đợt 1, A4). Ván offline / một người: số ghế Unity như cũ.
        /// </summary>
        public int TieBreakSeat(int playerId)
            => net != null && !netSolo && net.map != null ? net.map.ToServer(playerId) : playerId;

        /// <summary>Số lần máy chủ từ chối lệnh của mình (đổi số = hỏi lại chỗ đang chờ).</summary>
        private int netRejects;

        private void OnServerReject(string error) => netRejects++;

        /// <summary>
        /// Vòng chạy ván máy chủ: phát hết sự kiện đã nhận, rồi xem máy chủ đang chờ gì. Chờ mình → mở bảng hỏi (đồng hồ theo
        /// hạn chót máy chủ), bấm xong gửi lệnh lên. Chờ người khác / bot → bảng ở chế độ chờ (không có nút) tới khi sự kiện
        /// của họ về. Lệnh không áp vào đâu ở máy này: mọi thay đổi trên bàn đi qua sự kiện máy chủ gửi về.
        /// </summary>
        private IEnumerator RunServerMatch()
        {
            var s = net;
            s.Rejected += OnServerReject;
            yield return null;   // một frame cho các view đăng ký nghe trong Start

            while (net == s && s.GoneCode == null)
            {
                while (queue.Count > 0)
                {
                    var step = PlayTimed(queue.Dequeue(), "dựng lại bàn");   // sự kiện tự tạo để bày lại bàn, không phải nhịp thật
                    while (step.MoveNext()) yield return step.Current;
                }
                // Danh sách có thể dài thêm (hoặc được thay cả bằng tin 'state' lúc nối lại) ngay trong lúc phát.
                while (netNext < s.events.Count)
                {
                    // Ván online: trễ máy chủ quá xa → dựng lại bàn theo ảnh chụp (nạp lại scene, vòng này dừng).
                    if (TooFarBehind(s)) { Rebuild($"phát trễ máy chủ hơn {RebuildLagSeconds:0} s"); yield break; }
                    // Ván một người: bot đã quyết ngay bên máy chủ — diễn lại lúc bot nghĩ trước sự kiện đầu tiên của nó.
                    while (netSolo && netAsk < s.asks.Count && s.asks[netAsk].at <= netNext)
                    {
                        var think = BotThinks(s.asks[netAsk++]);
                        while (think.MoveNext()) yield return think.Current;
                    }
                    var step = PlayTimed(s.events[netNext++], null);
                    while (step.MoveNext()) yield return step.Current;
                }
                // Hết ván (GameWon đã phát — bảng xếp hạng lo phần sau; phiên ván đóng ngay lúc đó).
                if (s.result != null || currentPhase == GamePhase.GameOver) yield break;

                var t = s.turn;
                if (t == null || t.pending == null) { yield return null; continue; }

                int seenEvents = s.events.Count, seenRejects = netRejects;
                bool Moved() => net != s || s.GoneCode != null || s.events.Count != seenEvents || s.turn != t;
                asking = t.pending;
                yield return DecideServer(s, t, Moved);
                asking = null;
                humanCommand = null;
                // Đã gửi lệnh / đang chờ người khác: đợi máy chủ trả sự kiện (hoặc từ chối thì hỏi lại).
                while (!Moved() && netRejects == seenRejects) yield return null;
            }
        }

        /// <summary>
        /// Ván một người: cảnh bot quyết định, như ván chạy trên máy — đặt giá thì đồng hồ chạy + nghĩ 3–5 s; tung xúc xắc /
        /// đồng xu thì bảng "Lượt của …"; Chợ đen thì bảng chào mua (bot mua hay không theo lệnh bot đã gửi).
        /// Chọn đối thủ / bảo vật thì không dừng (ván trên máy cũng vậy).
        /// </summary>
        private IEnumerator BotThinks(Coinpybara.Net.NetAsk a)
        {
            var p = a.pending;
            var who = P(p.player);
            // Hướng dẫn còn mở bảng BẮT ĐẦU: bot chưa "nghĩ", đồng hồ của bot chưa chạy — đóng rồi mới diễn đủ nhịp nghĩ.
            if (TutorialManager.IsActive) yield return TutorialManager.WaitWhilePopupOpen();
            switch (p.kind)
            {
                case PendingKind.Bid:
                    RestartBidTimer(who);
                    yield return new WaitForSeconds(UnityEngine.Random.Range(botThinkMin, botThinkMax));
                    if (TutorialManager.IsActive) yield return TutorialManager.WaitIfHeld();
                    yield break;

                case PendingKind.Roll:
                case PendingKind.Flip:
                {
                    bool flip = p.kind == PendingKind.Flip;
                    if ((flip || p.purpose == RollPurpose.Effect) && !popSpotlightAfterThrow) { TurnSpotlight.Push(who); popSpotlightAfterThrow = true; }
                    yield return DiceRollPrompt.WaitFor(who, flip ? "TUNG ĐỒNG XU" : "TUNG XÚC XẮC");
                    yield break;
                }

                case PendingKind.OfferBuy:
                    yield return CardOfferPrompt.Ask(who, Card(p.cardId), p.price, () => a.cmd.buy, _ => { });
                    yield break;
            }
        }

        /// <summary>
        /// Một chỗ chờ của ván máy chủ. <paramref name="moved"/> = máy chủ đã đi tiếp (có sự kiện mới / chỗ chờ đổi — kể cả
        /// máy chủ tự làm hộ mình lúc hết giờ) → đóng bảng hỏi, không gửi gì nữa.
        /// Ván online: hết giờ thì không gửi gì — máy chủ tự Bỏ cuộc / tung / bỏ qua hộ (hạn chót máy chủ tới trước đồng hồ
        /// máy này một chút, vì tin nhắn đi mất một đoạn đường). Ván không có hạn chót ở máy chủ (deadlineAt &lt; 0): hết
        /// giờ thì máy này gửi lệnh hết giờ.
        /// </summary>
        private IEnumerator DecideServer(Coinpybara.Net.MatchSession s, Coinpybara.Net.NetTurn t, Func<bool> moved)
        {
            // Màn Hướng dẫn còn mở bảng BẮT ĐẦU: chưa mở bảng hỏi, chưa chạy đồng hồ — trước đây thanh thời gian của mình
            // bị trừ dần dưới bảng BẮT ĐẦU (29/11/2026). Bước chờ bấm Tiếp thì không giữ (màn 1 khoanh đồng hồ đang hiện).
            if (TutorialManager.IsActive) yield return TutorialManager.WaitWhilePopupOpen();
            if (moved()) yield break;

            var p = t.pending;
            var who = P(p.player);
            bool mine = t.mine;
            // Hạn chót máy chủ (theo OnlineRunner.Now), &lt; 0 = không có. Các đồng hồ tự tính lại số giây còn mỗi khung hình.
            float deadlineAt = t.deadlineAt;
            bool serverClock = deadlineAt >= 0f;

            switch (p.kind)
            {
                case PendingKind.Bid:
                {
                    RestartBidTimer(who, deadlineAt);
                    if (!mine) { while (!moved()) yield return null; yield break; }

                    humanCommand = null;
                    bidTimedOut = false;
                    while (humanCommand == null && !bidTimedOut && !moved()) yield return null;
                    if (moved()) yield break;
                    if (humanCommand != null) s.Submit(humanCommand.Value);
                    else if (!serverClock)
                    {
                        Debug.Log($"[Auction] {who?.playerName} het gio suy nghi -> tu dong BO CUOC.");
                        s.Submit(Command.Pass(p.player, timeout: true));
                    }
                    yield break;
                }

                case PendingKind.Roll:
                case PendingKind.Flip:
                {
                    bool flip = p.kind == PendingKind.Flip;
                    // Đèn theo người tung như ván trên máy; nối lại giữa lúc hỏi thì không đẩy đèn thêm lần nữa.
                    if ((flip || p.purpose == RollPurpose.Effect) && !popSpotlightAfterThrow) { TurnSpotlight.Push(who); popSpotlightAfterThrow = true; }
                    yield return DiceRollPrompt.WaitFor(who, flip ? "TUNG ĐỒNG XU" : "TUNG XÚC XẮC", deadlineAt, moved);
                    if (mine && !moved()) s.Submit(flip ? Command.Flip(p.player) : Command.Roll(p.player));
                    yield break;
                }

                case PendingKind.OfferBuy:
                {
                    bool buy = false;
                    yield return CardOfferPrompt.Ask(who, Card(p.cardId), p.price, () => false, r => buy = r, deadlineAt, moved);
                    if (mine && !moved()) s.Submit(Command.Offer(p.player, buy));
                    yield break;
                }

                case PendingKind.ChooseOpponent:
                {
                    if (!mine) { while (!moved()) yield return null; yield break; }
                    if (TargetSelectionUI.Instance == null)
                    {
                        Debug.LogError("[GameManager] Khong co TargetSelectionUI trong scene — chay Coinpybara ▸ Dung Canvas UI. Lan nay chon nguoi dau danh sach.");
                        s.Submit(Command.Opponent(p.player, p.options[0]));
                        yield break;
                    }
                    var options = new List<PlayerController>();
                    foreach (int id in p.options) options.Add(P(id));
                    MatchText.TargetPrompt(p.action, p.amount, out string title, out string request);
                    int picked = -1;
                    currentPhase = GamePhase.TargetSelection;
                    yield return TargetSelectionUI.Instance.RequestPlayer(title, request, options, i => picked = i, moved);
                    currentPhase = GamePhase.CardResolution;
                    if (!moved() && picked >= 0 && picked < p.options.Length) s.Submit(Command.Opponent(p.player, p.options[picked]));
                    yield break;
                }

                case PendingKind.ChooseRelic:
                {
                    if (!mine) { while (!moved()) yield return null; yield break; }
                    var list = new List<int>(p.options);
                    if (TraySelectView.Instance == null)
                    {
                        Debug.LogError("[GameManager] Khong co TraySelectView trong scene — chay Coinpybara ▸ Dung Canvas UI. Lan nay chon bao vat dau danh sach.");
                        s.Submit(Command.Relic(p.player, list[0]));
                        yield break;
                    }
                    int picked = -1;
                    currentPhase = GamePhase.TargetSelection;
                    yield return TraySelectView.Instance.RequestRelic(P(p.trayOwner), list, p.destroy,
                        MatchText.RelicHint(p.destroy, p.trayOwner), n => picked = n, moved);
                    currentPhase = GamePhase.CardResolution;
                    if (!moved() && list.Contains(picked)) s.Submit(Command.Relic(p.player, picked));
                    yield break;
                }

                default:
                    while (!moved()) yield return null;
                    yield break;
            }
        }

        /// <summary>Người trong pop-up Bốc thẻ, theo thứ tự ghế (vòng bàn từ mình).</summary>
        private List<TurnDrawPerson> DrawPeople(List<int> seats)
        {
            var people = new List<TurnDrawPerson>(seats.Count);
            foreach (int id in seats)
            {
                var pc = GetPlayerById(id);
                people.Add(new TurnDrawPerson
                {
                    // Của mình: tên thật (không ghi "Bạn"); bot giấu kín hiện y như người.
                    name = pc != null ? pc.playerName : SeatName(id),
                    avatar = PlayerPalette.GetAvatar(id),
                    mine = pc != null && !pc.isAI,
                });
            }
            return people;
        }

        /// <summary>Máy chủ báo ván không còn (vừa cập nhật / đã xoá): báo người chơi rồi về màn hình chính.</summary>
        private void OnServerMatchGone(string code)
        {
            StopAllCoroutines();
            Coinpybara.Online.MatchRebuild.End();   // đang dựng lại bàn thì gỡ lớp mờ, kẻo đè hộp báo
            StopBidTimer();
            // Ván không còn: thôi coi là ván online đang chơi — rời app rồi quay lại không dựng lại bàn nữa (A1).
            netMatch = null;
            // Đang chờ xác nhận Rời ván: ván không còn = đã rời xong — không hiện hộp, Finish báo Rời ván xong (về màn hình chính).
            if (!netSolo && Coinpybara.Account.GameServices.Matches is Coinpybara.Net.NetMatchService leaving && leaving.Leaving)
            {
                Debug.Log($"[GameManager] Ván không còn ({code}) lúc đang Rời ván — coi như đã rời.");
                leaving.Finish();
                return;
            }
            string text = code == "outdated" ? Coinpybara.Net.MatchSession.OutdatedText : "Ván này không còn trên máy chủ.";
            Debug.LogWarning($"[GameManager] {text} ({code})");
            var box = NoticeDialog.Instance;
            if (!netSolo) Coinpybara.Account.GameServices.Matches.Finish();
            if (box != null && !InForcedTutorial) box.ShowMatchGone(text, GoHome);
            else GoHome();
        }

        /// <summary>Trong <paramref name="count"/> sự kiện đầu có minigame đã bắt đầu mà chưa xong (ảnh chụp chụp giữa minigame).</summary>
        private static bool MinigameOpen(List<MatchEvent> events, int count)
        {
            bool open = false;
            for (int i = 0; i < count && i < events.Count; i++)
            {
                if (events[i] is MinigameStarted) open = true;
                else if (events[i] is MinigameFinished) open = false;
            }
            return open;
        }

        /// <summary>
        /// Đang ở màn Hướng dẫn bắt buộc (1–3, tài khoản chưa xong Hướng dẫn) — không có lối về màn hình chính (user chốt Phụ lục 38).
        /// </summary>
        private static bool InForcedTutorial =>
            TutorialManager.IsActive && TutorialManager.Level.levelIndex <= PlayerProfile.OnboardingLevels
            && PlayerProfile.InOnboarding(Coinpybara.Account.GameServices.Account.PlayerId);

        /// <summary>Câu báo khi màn Hướng dẫn bắt buộc hỏng giữa chừng (máy chủ lỗi / ván không còn) — rà lỗi 02/12 #19.</summary>
        public const string ForcedTutorialErrorText = "Đang tải lại màn chơi…";

        /// <summary>
        /// Về màn hình chính (lỗi máy chủ, ván không còn…). Màn Hướng dẫn bắt buộc 1–3 thì KHÔNG về (rà lỗi 02/12 #19, user chốt):
        /// hộp "Có lỗi xảy ra" rồi tự qua Loading mở lại đúng màn đó.
        /// </summary>
        private static void GoHome()
        {
            if (InForcedTutorial)
            {
                int level = TutorialManager.Level.levelIndex;
                var tm = TutorialManager.Instance;
                var box = NoticeDialog.Instance;
                if (box != null) box.Show(NoticeDialog.Icon.Cloud, new Color32(0x8F, 0xA4, 0xBC, 255), "CÓ LỖI XẢY RA", ForcedTutorialErrorText);
                if (Instance != null) Instance.StartCoroutine(ReloadLevelSoon(tm, level));
                else tm.LoadLevel(level);
                return;
            }
            if (TutorialManager.Instance != null) TutorialManager.Instance.GoToMenu();
            else UnityEngine.SceneManagement.SceneManager.LoadScene("MainMenu");
        }

        private static System.Collections.IEnumerator ReloadLevelSoon(TutorialManager tm, int level)
        {
            yield return new WaitForSecondsRealtime(2f);
            if (tm != null) tm.LoadLevel(level);
        }

        // ============================================================
        //  PHÁT SỰ KIỆN MÁY CHỦ
        // ============================================================

        /// <summary>
        /// Play kèm đo nhịp (K29, PacingProbe — chỉ Editor / bản development; bản thường là Play trơn). <paramref name="skip"/> =
        /// lý do không tính vào số liệu (null = tính; màn Hướng dẫn luôn bị bỏ qua vì còn chờ người bấm).
        /// </summary>
        private IEnumerator PlayTimed(MatchEvent e, string skip)
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            PacingProbe.Begin(e, skip ?? (TutorialManager.IsActive ? "Hướng dẫn" : null));
#endif
            var step = Play(e);
            while (step.MoveNext()) yield return step.Current;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            PacingProbe.End(e);
            if (e is GameWon) PacingProbe.Summary();
#endif
        }

        private IEnumerator Play(MatchEvent e)
        {
            switch (e)
            {
                case DeckShuffled d: SetDeck(d.top, d.drawCount); IsScriptedDeck = false; break;
                case DeckScripted d:
                    SetDeck(d.top, d.drawCount);
                    IsScriptedDeck = true;
                    Debug.Log($"[GameManager] Bo bai kich ban {d.drawCount} la, khong xao.");
                    break;

                case RoundStarted r:
                    CurrentRound = r.round;
                    currentPhase = GamePhase.RoundStart;
                    Debug.Log($"<color=yellow>================= VONG {r.round} =================</color>");
                    // Biểu ngữ "VÒNG n" (RoundBannerView nghe MatchFeed) chạy hết rồi mới phát lương (máy chủ phát RoundStarted TRƯỚC
                    // các CoinsChanged lương, chờ ROUND_BANNER_MS — user chốt 06/12/2026).
                    Publish(e);
                    yield return new WaitForSeconds(roundBannerSeconds);
                    yield break;

                case PairsDealt d:
                    // Bảng CẶP BẢO VẬT (PairIntroView nghe MatchFeed) mở; ván chờ cố định pairsIntroSeconds rồi mới tới lượt đầu
                    // (máy chủ cũng chờ PAIRS_INTRO_MS) — ai chạm đóng sớm thì nhìn bàn chờ.
                    SetPairs(d.resonanceCoins, d.conflictCoins, d.pairs);
                    Publish(e);
                    yield return new WaitForSeconds(pairsIntroSeconds);
                    yield break;

                case PairTriggered t:
                    // Bảng tin + chip nảy (PairStripView) + bảng kích hoạt giữa sân nếu là chính mình (PairTriggerView). Hiệu ứng xu / tù
                    // là các sự kiện CoinsChanged / StatusChanged ngay sau — áp khi bảng đã đóng.
                    Publish(e);
                    var who = P(t.player);
                    yield return new WaitForSeconds(who != null && !who.isAI ? pairOwnSeconds : pairOtherSeconds);
                    yield break;

                case CoinsChanged c: P(c.player)?.ApplyCoins(c.total); break;
                case RelicChanged r: P(r.player)?.ApplyRelic(r.relic, r.gained); break;
                case StatusChanged s: P(s.player)?.ApplyStatus(s.status); break;
                case JailReleased j: P(j.player)?.ApplyJailReleased(j.status); break;
                case IncomeFrozenApplied f: P(f.player)?.ApplyIncomeFrozen(f.status); break;
                case IncomeBuffExpired b: P(b.player)?.ApplyBuffExpired(b.status, b.perRound); break;
                // Báo trước khi bảo vật đổi chủ để tượng mang nguyên mô hình sang tay người cướp (cùng frame).
                case RelicStolen s: Player3DStation.PrepareRelicTransfer(s.from, s.relic); break;

                case TurnStarted t:
                    CurrentPlayer = P(t.player);
                    currentPhase = GamePhase.TurnStart;
                    Publish(e);
                    yield return new WaitForSeconds(drawDelay);
                    if (TutorialManager.IsActive) yield return TutorialManager.WaitIfHeld();
                    yield break;

                case CardDrawn c:
                    SetDeck(c.top, c.drawCount);
                    currentDrawnCard = Card(c.cardId);
                    currentPhase = GamePhase.CardDrawn;
                    Debug.Log($"[GameManager] {CurrentPlayer?.playerName} rut: {currentDrawnCard?.cardName} [{currentDrawnCard?.cardType}]");
                    Publish(e);
                    yield return new WaitForSeconds(revealDelay);
                    if (TutorialManager.IsActive) yield return TutorialManager.WaitIfHeld();
                    yield break;

                case ExtraCardDrawn x: SetDeck(x.top, x.drawCount); break;
                case CardDiscarded d:
                    SetDeck(d.top, d.drawCount);
                    if (!d.silent) currentDrawnCard = null;
                    break;

                case AuctionStarted a:
                    currentPhase = GamePhase.Auction;
                    AuctionCard = Card(a.cardId);
                    CurrentBid = a.startBid;
                    MinNextBid = a.startBid;
                    HighestBidder = null;
                    CurrentBidder = P(a.firstBidder);
                    Debug.Log($"<color=orange>[Auction] Mo dau gia {AuctionCard?.cardName} | gia san {a.startBid} | {CurrentBidder?.playerName} dat truoc</color>");
                    break;

                case BidderTurn b:
                    CurrentBidder = P(b.player);
                    CurrentBid = b.currentBid;
                    MinNextBid = b.minBid;
                    HighestBidder = P(b.highest);
                    break;

                case BidPlaced b:
                    CurrentBid = b.amount;
                    MinNextBid = b.amount + 1;
                    HighestBidder = P(b.player);
                    Debug.Log($"[Auction] {P(b.player)?.playerName} dat {b.amount} xu");
                    break;

                case AuctionWon w:
                    StopBidTimer();
                    ClearAuction();
                    currentPhase = GamePhase.CardResolution;
                    Debug.Log($"<color=green>[Auction] {P(w.player)?.playerName} thang {Card(w.cardId)?.cardName} voi {w.price} xu</color>");
                    Publish(e);
                    // Đợi thẻ lật xong (Huyền Bí úp suốt phiên) và phóng to xem xong; rồi thẻ bay về tay người mua TRƯỚC,
                    // hiệu ứng nổ SAU — làm ngược lại thì xúc xắc lăn khi lá bài còn nằm giữa sân.
                    yield return WaitForPresentation();
                    if (Card3DView.Instance != null) Card3DView.Instance.FlyAway();
                    yield return WaitForPresentation();
                    yield break;

                case AuctionCancelled _:
                    StopBidTimer();
                    ClearAuction();
                    break;

                case ResolveStarted r:
                    // Suốt lúc giải thẻ, đèn chiếu vào NGƯỜI MUA — không phải người tới lượt rút bài.
                    if (!r.nested) TurnSpotlight.Push(P(r.player));
                    break;
                case ResolveFinished r:
                    if (!r.nested) TurnSpotlight.Pop();
                    break;

                case RelicRollsStarted r:
                    TurnSpotlight.Push(P(r.player));
                    Debug.Log($"[GameManager] {P(r.player)?.playerName} tung {r.count} lan tim bao vat");
                    break;
                case RelicRollsFinished _: TurnSpotlight.Pop(); break;

                case DiceRolled d:
                    Debug.Log($"[GameManager] {P(d.player)?.playerName} do 1d6 ({d.context}) -> {d.value}");
                    Publish(e);
                    yield return WaitForDiceShown();
                    if (popSpotlightAfterThrow) { popSpotlightAfterThrow = false; TurnSpotlight.Pop(); }
                    yield break;

                case CoinFlipped c:
                    Debug.Log($"[GameManager] {P(c.player)?.playerName} tung xu ({c.context}) -> {(c.side == CoinSide.Heads ? "Sap" : "Ngua")}");
                    Publish(e);
                    yield return ThrowSync.WaitSettled(ThrowSync.Kind.Coin, Mathf.Max(coinRevealSeconds, coinMaxWaitSeconds));
                    if (coinRevealBeat > 0f) yield return new WaitForSeconds(coinRevealBeat);
                    Publish(new CoinRevealed { player = c.player, side = c.side, context = c.context });
                    if (coinReadSeconds > 0f) yield return new WaitForSeconds(coinReadSeconds);
                    if (popSpotlightAfterThrow) { popSpotlightAfterThrow = false; TurnSpotlight.Pop(); }
                    yield break;

                case MinigameStarted m:
                    currentPhase = GamePhase.MinigameRunning;
                    Debug.Log($"[Minigame] BAT DAU: {Card(m.cardId)?.cardName}");
                    break;

                case Beat b:
                    if (b.seconds > 0f) yield return new WaitForSeconds(b.seconds);
                    yield break;

                case Notice n: Debug.Log($"[Bang tin] {MatchText.Notice(n)}"); break;

                case TurnEnded _:
                    currentPhase = GamePhase.TurnEnd;
                    Publish(e);
                    // Đợi mọi hoạt ảnh đang diễn xem xong rồi mới sang lượt (không thì thẻ mới rút ra khi xúc xắc còn lăn).
                    yield return WaitForPresentation();
                    if (TutorialManager.IsActive) yield return TutorialManager.WaitIfHeld();
                    yield break;

                case DeckExhausted _: Debug.Log("[GameManager] Chong bai kich ban da het — dung van."); break;
                case DrawFailed _: Debug.LogError("[GameManager] Khong rut duoc la nao (ca hai chong deu rong) — dung van."); break;

                case GameWon g:
                    currentPhase = GamePhase.GameOver;
                    Debug.Log($"<color=green>*** HET VAN! {P(g.player)?.playerName?.ToUpper()} THANG! ***</color>");
                    break;
            }
            Publish(e);
        }

        private static void Publish(MatchEvent e) => MatchFeed.Publish(e);

        /// <summary>
        /// Bày bàn theo ảnh chụp: xét các sự kiện của lượt đang dở (từ TurnStarted cuối cùng trước <paramref name="at"/>).
        /// Trả true nếu lá <paramref name="cardId"/> đã có người mua (AuctionWon). Khi đó dựng lại đèn chiếu theo đúng cách
        /// <see cref="Play"/> làm (người mua suốt lúc giải thẻ, người đang tung tìm bảo vật) — gọi thẳng TurnSpotlight,
        /// không phát lại sự kiện.
        /// </summary>
        private bool RestoreSpotlight(List<MatchEvent> events, int at, string cardId)
        {
            int from = 0;
            for (int i = at - 1; i >= 0; i--)
                if (events[i] is TurnStarted) { from = i; break; }

            bool bought = false;
            for (int i = from; i < at; i++)
                if (events[i] is AuctionWon w && w.cardId == cardId) { bought = true; break; }
            if (!bought) return false;

            for (int i = from; i < at; i++)
            {
                switch (events[i])
                {
                    case ResolveStarted r: if (!r.nested) TurnSpotlight.Push(P(r.player)); break;
                    case ResolveFinished r: if (!r.nested) TurnSpotlight.Pop(); break;
                    case RelicRollsStarted r: TurnSpotlight.Push(P(r.player)); break;
                    case RelicRollsFinished _: TurnSpotlight.Pop(); break;
                }
            }
            return true;
        }

        private PlayerController P(int id) => id >= 0 ? GetPlayerById(id) : null;

        private void SetDeck(DeckTop top, int count)
        {
            DeckTopBack = top;
            DrawPileCount = count;
        }

        /// <summary>Cặp bảo vật của ván: số xu + cặp từng ghế (PairsDealt lúc mở ván, hoặc ảnh chụp khi vào lại ván).</summary>
        private void SetPairs(int resonanceCoins, int conflictCoins, IEnumerable<PairInfo> all)
        {
            PairsOn = true;
            PairResonanceCoins = resonanceCoins;
            PairConflictCoins = conflictCoins;
            foreach (var p in players)
            {
                if (p == null) continue;
                var mine = new List<RelicPair>();
                if (all != null)
                    foreach (var x in all)
                        if (x != null && x.player == p.playerId) mine.Add(new RelicPair { kind = x.kind, a = x.a, b = x.b });
                if (mine.Count != 3) Debug.LogError($"[GameManager] Ghế {p.playerId} có {mine.Count} cặp bảo vật (cần 3).");
                p.ApplyPairs(mine);
            }
        }

        private void ClearAuction()
        {
            AuctionCard = null;
            CurrentBidder = null;
            HighestBidder = null;
        }

        // ---------- Nút của người chơi (TabletopUIManager gọi) ----------

        /// <summary>Người chơi bấm Đặt giá. false = không phải lúc (chưa tới lượt bạn / sai mức giá).</summary>
        public bool SubmitHumanBid(int amount)
        {
            var p = asking;
            if (p == null || p.kind != PendingKind.Bid || CurrentBidder == null || CurrentBidder.isAI) return false;
            if (amount < p.minBid || amount > CurrentBidder.Coins) return false;
            humanCommand = Command.Bid(p.player, amount);
            return true;
        }

        /// <summary>Người chơi bấm Bỏ cuộc.</summary>
        public bool SubmitHumanPass()
        {
            var p = asking;
            if (p == null || p.kind != PendingKind.Bid || CurrentBidder == null || CurrentBidder.isAI) return false;
            humanCommand = Command.Pass(p.player);
            return true;
        }

        // ============================================================
        //  ĐỒNG HỒ ĐẶT GIÁ
        // ============================================================

        private bool bidTimedOut;

        private void Update()
        {
            if (!bidTimerRunning) return;

            // Màn hướng dẫn có dắt tay: đồng hồ hiện để giới thiệu nhưng đứng yên.
            if (TutorialManager.BidTimerFrozen) return;

            if (bidDeadlineAt >= 0f) bidTimeRemaining = bidDeadlineAt - Coinpybara.Online.OnlineRunner.Now;   // ván online: theo hạn chót máy chủ
            else bidTimeRemaining -= Time.deltaTime;
            OnBidTimerTick?.Invoke(bidTimerOwner, Mathf.Max(0f, bidTimeRemaining));

            if (bidTimeRemaining <= 0f)
            {
                var who = bidTimerOwner;
                StopBidTimer();
                // Bot không bị Bỏ cuộc hộ: đồng hồ của bot chỉ để hiện viền, bot tự quyết theo nhịp riêng.
                if (who != null && !who.isAI) bidTimedOut = true;
            }
        }

        /// <summary>
        /// <paramref name="deadlineAt"/> = hạn chót máy chủ (theo OnlineRunner.Now); &lt; 0 = không có, đếm đủ
        /// <see cref="bidTimeoutSeconds"/> theo khung hình (ván một người, lượt máy của ván online).
        /// </summary>
        private void RestartBidTimer(PlayerController who, float deadlineAt = -1f)
        {
            if (bidTimeoutSeconds <= 0f || who == null || TutorialManager.BidTimerDisabled)
            {
                StopBidTimer();
                return;
            }
            bidTimerOwner = who;
            bidDeadlineAt = deadlineAt;
            bidTimeRemaining = deadlineAt >= 0f ? Mathf.Max(0f, deadlineAt - Coinpybara.Online.OnlineRunner.Now) : bidTimeoutSeconds;
            bidTimerRunning = true;
            OnBidTimerTick?.Invoke(who, bidTimeRemaining);
        }

        private void StopBidTimer()
        {
            bidDeadlineAt = -1f;
            if (!bidTimerRunning) return;
            bidTimerRunning = false;
            OnBidTimerStopped?.Invoke();
        }

        // ============================================================
        //  CHỜ HOẠT ẢNH
        // ============================================================

        /// <summary>Chờ cục xúc xắc vừa tung nằm phẳng (Dice3DView báo qua ThrowSync), thêm một nhịp ngắn.</summary>
        private IEnumerator WaitForDiceShown()
        {
            yield return ThrowSync.WaitSettled(ThrowSync.Kind.Dice, Mathf.Max(diceShowSeconds, maxThrowWaitSeconds));
            if (revealBeatSeconds > 0f) yield return new WaitForSeconds(revealBeatSeconds);
        }

        /// <summary>Chờ mọi hoạt ảnh "phải xem cho xong" nhả chốt, kèm giới hạn chống treo.</summary>
        private IEnumerator WaitForPresentation()
        {
            // Chờ một frame để view kịp giữ chốt — event và lời gọi này có thể cùng một frame.
            yield return null;

            float guard = 0f;
            while (PresentationGate.IsBusy && guard < maxPresentationWait)
            {
                guard += Time.deltaTime;
                yield return null;
            }

            if (guard >= maxPresentationWait)
            {
                Debug.LogWarning("[GameManager] Cho hoat anh qua lau — di tiep de khong treo van dau.");
                PresentationGate.Reset();
            }
        }

        /// <summary>
        /// Tên ghế: ghế 0 (mình) luôn là tên tài khoản (user chốt 29/11/2026: chỗ nào cũng tên thật); ghế máy theo bảng.
        /// Ván một người (Hướng dẫn, Chơi với máy) đặt tên theo đúng hàm này — tin 'state' của máy chủ không mang tên —
        /// nên TutorialManager dùng lại để ghi tên máy lên bảng BẮT ĐẦU trước khi máy chủ trả ván (30/11/2026).
        /// </summary>
        public static string SeatName(int index)
        {
            if (index == 0) return Coinpybara.Account.GameServices.Account.DisplayName;
            string[] names = { "Capy Cam", "Capy Xù", "Capy Quý Phái", "Capy Đại Gia" };
            return (index >= 0 && index < names.Length) ? names[index] : $"Capybara #{index + 1}";
        }
    }
}
