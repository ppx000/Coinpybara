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
    /// <summary>Cách mở một ván (màn Hướng dẫn đặt phần kịch bản; ván thường chỉ cần seats).</summary>
    public sealed class MatchOptions
    {
        /// <summary>
        /// Id ghế theo vòng bàn. Không bốc thẻ thì đây cũng là thứ tự lượt; có bốc thẻ (<see cref="turnDraw"/>) thì người
        /// bốc số 1 đi đầu, rồi tiếp theo vòng bàn. Ghế 0 là người chơi thật, các ghế khác là bot.
        /// </summary>
        public List<int> seats;
        /// <summary>Đầu ván hiện pop-up Bốc thẻ chọn lượt (ván online + Chơi với máy; màn Hướng dẫn thì không).</summary>
        public bool turnDraw;
        public int startCoins;
        public List<string> scriptedDeck;
        public List<int> scriptedDice;
        public List<CoinSide> scriptedCoins;
        public List<int> startRelics;
        public List<int> skipTurnSeats;
        public int winRelics = 6;
        /// <summary>Chạy sau khi tạo người chơi, trước khi các view gắn vào (đặt tên / nhân vật ván online).</summary>
        public Action<List<PlayerController>> beforeStart;
    }

    /// <summary>
    /// BỘ ĐIỀU PHỐI VÁN ĐẤU. Luật nằm ở lõi (<see cref="MatchEngine"/>, C# thuần); lớp này:
    /// 1. phát lại từng sự kiện của lõi lên <see cref="MatchFeed"/>, chờ hoạt ảnh ở giữa (xúc xắc nằm yên, thẻ lật xong…)
    ///    và cập nhật bản hiển thị (PlayerController) đúng lúc;
    /// 2. tới chỗ lõi chờ quyết định thì mở bảng hỏi cho người thật (đặt giá 18 s, tung 5 s, Chợ đen 12 s, chọn đối thủ /
    ///    bảo vật) hoặc cho bot nghĩ, rồi gửi lệnh vào lõi;
    /// 3. giữ các chốt của màn Hướng dẫn (TutorialManager.WaitIfHeld).
    ///
    /// Giữ tên GameManager để scene ván đấu không mất liên kết. Các manager luật cũ (TurnManager, AuctionManager,
    /// DeckManager, DiceManager, CoinFlipManager, MinigameManager, CardResolver) đã bỏ — 28/11/2026.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [Header("Game Configuration")]
        [Range(2, 4)]
        [SerializeField] private int playerCount = 4;
        [SerializeField] private bool autoStartGame = true;
        [SerializeField] private bool autoPlayBots = true;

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

        /// <summary>Lõi luật của ván đang chạy (đọc để gỡ lỗi; không gửi lệnh thẳng vào đây).</summary>
        public MatchEngine Engine => engine;

        // ---------- Đồng hồ đặt giá ----------

        /// <summary>(người đang tới lượt, số giây còn lại). Bắn mỗi frame khi đồng hồ chạy.</summary>
        public event Action<PlayerController, float> OnBidTimerTick;
        /// <summary>Đồng hồ dừng (hết phiên đấu giá).</summary>
        public event Action OnBidTimerStopped;
        public bool IsBidTimerRunning => bidTimerRunning;

        private float bidTimeRemaining;
        private bool bidTimerRunning;
        private PlayerController bidTimerOwner;

        private MatchEngine engine;
        private Rng botRng;
        private readonly Queue<MatchEvent> queue = new Queue<MatchEvent>();
        private Command? humanCommand;
        /// <summary>Chỗ đang hỏi (lõi trên máy hoặc máy chủ) — nút Đặt giá / Bỏ cuộc kiểm theo đây.</summary>
        private Pending asking;
        private bool popSpotlightAfterThrow;

        public void SetPhase(GamePhase phase) => currentPhase = phase;

        private void Awake()
        {
            if (Instance == null) Instance = this;
            else Destroy(gameObject);
        }

        private void Start()
        {
            // Bộ đếm nhiệm vụ (ghế 0, chế độ Thường) — gắn trước khi tạo người chơi.
            Coinpybara.Quests.QuestGameTracker.Attach();
            // Rung nhẹ cho ghế 0 (tung xúc xắc, thắng đấu giá, tới lượt) — HANDOFF Cài đặt mục 5.1.
            Coinpybara.Settings.Haptics.AttachToMatch();
            // Nhạc ván + âm rút thẻ, tới lượt, đọc đồng xu — HANDOFF Âm thanh đợt 1.
            Coinpybara.Audio.MatchAudio.Attach();

            // Có màn hướng dẫn đang chờ (chọn từ danh sách, Thử lại, Màn tiếp) thì vào màn đó thay vì ván thường.
            if (TutorialManager.Instance != null && TutorialManager.Instance.TryBeginPendingLevel()) return;

            if (!autoStartGame) return;

            // Ván online (bản giả: mọi ghế khác do AI đánh) — HANDOFF Chơi online bản 2 mục 5.7.
            var online = Coinpybara.Online.OnlineSession.TakePendingMatch();
            if (online != null)
            {
                StartOnlineMatch(online);
                return;
            }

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
            Coinpybara.Net.SoloMatch.Open(players, tutorialLevel, (session, error) =>
            {
                if (this == null) { if (session != null) { session.Leave(); session.Dispose(); } return; }   // đã rời scene
                if (session == null)
                {
                    var box = NoticeDialog.Instance;
                    if (box != null) box.ShowServerDown(error, () => StartSoloMatch(players, tutorialLevel), GoHome);
                    else GoHome();
                    return;
                }
                StartServerMatch(session, session.info, seats, solo: true);
            });
        }

        /// <summary>
        /// Ván online: người thứ i của ván ngồi ghế MatchLayout.Seats(n)[i] (mình ghế 0). Tên + nhân vật của từng người;
        /// các ghế khác là AI (bản giả chưa có máy chủ đồng bộ ván).
        /// </summary>
        private void StartOnlineMatch(Coinpybara.Online.MatchInfo match)
        {
            var seats = MatchLayout.Seats(match.players.Count);
            Coinpybara.Account.GameServices.Matches.Enter(match);
            // Ván thật trên máy chủ (đợt 2, 29/11/2026): sự kiện tới từ máy chủ, Unity chỉ gửi lệnh của mình.
            if (Coinpybara.Account.GameServices.Matches is Coinpybara.Net.NetMatchService nm && nm.Session != null)
            {
                StartServerMatch(nm.Session, match, seats, solo: false);
                MatchLayout.HideUnusedSeats(seats);
                Coinpybara.Online.OnlineMatchHud.Spawn(match, seats);
                return;
            }
            StartNewMatch(new MatchOptions
            {
                seats = seats,
                turnDraw = true,
                beforeStart = list =>
                {
                    // Ghép theo id ghế (không theo vị trí trong danh sách): người thứ i của ván ngồi ghế seats[i].
                    foreach (var pc in list)
                    {
                        int i = seats.IndexOf(pc.playerId);
                        if (i < 0 || i >= match.players.Count) continue;
                        var who = match.players[i];
                        pc.playerName = who.name;
                        if (i > 0) Coinpybara.Online.OnlineSeats.ShowCharacter(pc.playerId, who.characterId);
                    }
                },
            });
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

        public void StartNewMatch(int numPlayers)
        {
            var seats = MatchLayout.Seats(numPlayers);
            StartNewMatch(new MatchOptions { seats = seats });
            MatchLayout.HideUnusedSeats(seats);
        }

        /// <summary>Dọn trạng thái ván trước (chốt hoạt ảnh, đèn, đồng hồ, hàng đợi) trước khi mở ván mới.</summary>
        private void ResetForNewMatch()
        {
            StopAllCoroutines();
            currentPhase = GamePhase.Setup;
            PresentationGate.Reset();   // phong truong hop van truoc co chot bi ket
            ThrowSync.Reset();          // ... hoac con dem xuc xac / dong xu chua nam phang
            TurnSpotlight.Reset();      // ... hoac con ket den chieu o ai do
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

        /// <summary>
        /// Mở ván. Người chơi (bản hiển thị) có ngay khi hàm trả về; sự kiện đầu tiên của lõi phát từ frame sau,
        /// để mọi view kịp đăng ký nghe trong Start.
        /// </summary>
        public void StartNewMatch(MatchOptions o)
        {
            ResetForNewMatch();

            uint seed = NewSeed();
            var config = new MatchConfig
            {
                seed = seed,
                seats = new List<int>(o.seats),
                startCoins = o.startCoins,
                scriptedDeck = o.scriptedDeck,
                scriptedDice = o.scriptedDice,
                scriptedCoins = o.scriptedCoins,
                startRelics = o.startRelics,
                skipTurnSeats = o.skipTurnSeats,
                winRelics = o.winRelics,
            };
            engine = new MatchEngine(config);
            botRng = new Rng(Rng.Derive(seed, 0xB07u));
            cards = CardDatabase.CreateMatchCards();
            Debug.Log($"<color=cyan>[GameManager] Mo van {o.seats.Count} nguoi, hat giong {seed}</color>");

            foreach (var p in players) if (p != null) Destroy(p.gameObject);
            players.Clear();
            foreach (var st in engine.State.players)
            {
                int id = st.id;
                var go = new GameObject($"Player_{id + 1}_{GetCapyName(id)}");
                go.transform.SetParent(transform);
                var pc = go.AddComponent<PlayerController>();
                // Ghế 0 là người chơi thật, các ghế khác là bot.
                pc.Initialize(id, GetCapyName(id), PlayerPalette.Get(id), ai: id > 0, start: st);
                players.Add(pc);
            }

            o.beforeStart?.Invoke(players);
            MatchFeed.Publish(new PlayersReady { players = players });

            if (o.turnDraw)
            {
                StartCoroutine(DrawThenRun(config));
                return;
            }
            engine.Start();
            StartCoroutine(RunMatch());
        }

        /// <summary>
        /// Bốc thẻ chọn lượt (bàn + bảng tên đã hiện), rồi tạo lại lõi luật với thứ tự lượt bắt đầu từ người bốc số 1 và đi
        /// tiếp theo vòng bàn. Người chơi (bản hiển thị) giữ nguyên: lõi chưa chạy nên giá trị ban đầu không đổi.
        /// </summary>
        private IEnumerator DrawThenRun(MatchConfig config)
        {
            yield return null;   // một frame cho các view đăng ký nghe trong Start
            var popup = TurnDrawPopup.Create();
            if (popup == null) yield break;

            var seats = new List<int>(config.seats);
            var people = new List<TurnDrawPerson>(seats.Count);
            foreach (int id in seats)
            {
                var pc = GetPlayerById(id);
                bool mine = pc != null && !pc.isAI;
                people.Add(new TurnDrawPerson
                {
                    // Của mình: tên thật (không ghi "Bạn"); bot giấu kín hiện y như người.
                    name = pc != null ? pc.playerName : GetCapyName(id),
                    avatar = PlayerPalette.GetAvatar(id),
                    mine = mine,
                });
            }
            var draw = new LocalTurnDraw(config.seed, seats.Count, people.FindIndex(p => p.mine));
            yield return popup.Play(draw, people);

            config.seats = TurnDraw.Rotate(seats, draw.First);
            engine = new MatchEngine(config);
            Debug.Log($"<color=cyan>[GameManager] Boc the: {GetPlayerById(config.seats[0])?.playerName} di truoc, thu tu ghe {string.Join(",", config.seats)}</color>");
            engine.Start();
            StartCoroutine(RunMatch());
        }

        // ============================================================
        //  VÁN TRÊN MÁY CHỦ
        // ============================================================

        /// <summary>Phiên ván trên máy chủ (null = ván chạy lõi luật trên máy).</summary>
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
            engine = null;
            cards = CardDatabase.CreateMatchCards();
            session.Gone += OnServerMatchGone;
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
            var rows = solo ? s.start : snap?["players"] as Newtonsoft.Json.Linq.JArray;
            foreach (var p in players) if (p != null) Destroy(p.gameObject);
            players.Clear();
            for (int k = 0; k < seats.Count; k++)
            {
                int id = seats[k];
                var who = k < match.players.Count ? match.players[k] : null;
                var st = new PlayerState { id = id };
                if (rows != null)
                    foreach (var row in rows)
                        if (Coinpybara.Net.NetJson.Int(row["seat"], -9) == id)
                        {
                            st.coins = Coinpybara.Net.NetJson.Int(row["coins"]);
                            if (row["relics"] is Newtonsoft.Json.Linq.JArray rel) foreach (var r in rel) if ((int)r >= 1 && (int)r <= 6) st.relics[(int)r - 1] = true;
                            var status = row["status"]?.ToObject<PlayerStatus>(Coinpybara.Net.NetJson.Serializer) ?? default;
                            st.inJail = status.inJail;
                            st.jailLeft = status.jailLeft;
                            st.pendingJail = status.pendingJail;
                            st.frozenNext = status.frozenNext;
                            if (status.buffs != null)
                                foreach (var b in status.buffs) st.buffs.Add(new IncomeBuffState { perRound = b.perRound, roundsLeft = b.roundsLeft });
                        }
                string name = k == 0 ? Coinpybara.Account.GameServices.Account.DisplayName : who?.name ?? GetCapyName(id);
                var go = new GameObject($"Player_{id + 1}_{name}");
                go.transform.SetParent(transform);
                var pc = go.AddComponent<PlayerController>();
                // Mình ghế 0; người khác (người thật hay bot) do máy chủ quyết → coi như "không phải mình".
                pc.Initialize(id, name, PlayerPalette.Get(id), ai: k > 0, start: st);
                players.Add(pc);
                // Bot ván một người mặc như ván offline; người ván online mặc nhân vật thật của họ.
                if (!solo && k > 0 && who != null) Coinpybara.Online.OnlineSeats.ShowCharacter(id, who.characterId);
            }
            MatchFeed.Publish(new PlayersReady { players = players });
            yield return null;   // một frame cho các view đăng ký nghe trong Start

            if (snap != null)
            {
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
                if (cardId != null)
                {
                    var restore = new List<MatchEvent> { new CardDrawn { cardId = cardId, top = DeckTopBack, drawCount = DrawPileCount } };
                    var bidding = s.turn?.pending;
                    if (auction != null && bidding != null && bidding.kind == PendingKind.Bid)
                    {
                        int bid = Coinpybara.Net.NetJson.Int(auction["currentBid"]);
                        bool anyBid = (bool?)auction["anyBid"] ?? false;
                        restore.Add(new AuctionStarted { cardId = cardId, startBid = bid, firstBidder = bidding.player });
                        // Đã có người trả giá: dựng lại giá đang cao nhất + người giữ giá (thanh đấu giá, đèn chiếu).
                        if (anyBid)
                            restore.Add(new BidderTurn
                            {
                                player = bidding.player, currentBid = bid, minBid = bidding.minBid,
                                highest = Coinpybara.Net.NetJson.Int(auction["highest"], -1),
                            });
                    }
                    foreach (var e in restore) queue.Enqueue(e);
                }
                Debug.Log($"[GameManager] Vao lai van: bay ban theo anh chup (su kien {at}), vong {CurrentRound}");
            }
            else if (s.draw != null || s.events.Count == 0)
            {
                // Bốc thẻ chọn lượt theo máy chủ (chờ tin 'draw' nếu chưa tới).
                while (s.draw == null && s.GoneCode == null) yield return null;
                if (s.GoneCode != null) yield break;
                if (s.draw["revealedAt"] == null || s.draw["revealedAt"].Type == Newtonsoft.Json.Linq.JTokenType.Null)
                {
                    var popup = TurnDrawPopup.Create();
                    if (popup != null)
                    {
                        var draw = new Coinpybara.Net.ServerTurnDraw(s, botPacing: solo);
                        yield return popup.Play(draw, DrawPeople(seats));
                        draw.Dispose();
                    }
                }
                netNext = 0;
            }
            StartCoroutine(RunServerMatch());
        }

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
                    var step = Play(queue.Dequeue());
                    while (step.MoveNext()) yield return step.Current;
                }
                // Danh sách có thể dài thêm (hoặc được thay cả bằng tin 'state' lúc nối lại) ngay trong lúc phát.
                while (netNext < s.events.Count)
                {
                    // Ván một người: bot đã quyết ngay bên máy chủ — diễn lại lúc bot nghĩ trước sự kiện đầu tiên của nó.
                    while (netSolo && netAsk < s.asks.Count && s.asks[netAsk].at <= netNext)
                    {
                        var think = BotThinks(s.asks[netAsk++]);
                        while (think.MoveNext()) yield return think.Current;
                    }
                    var step = Play(s.events[netNext++]);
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
        /// đồng xu thì bảng "Lượt tung của …"; Chợ đen thì bảng chào mua (bot mua hay không theo lệnh bot đã gửi).
        /// Chọn đối thủ / bảo vật thì không dừng (ván trên máy cũng vậy).
        /// </summary>
        private IEnumerator BotThinks(Coinpybara.Net.NetAsk a)
        {
            var p = a.pending;
            var who = P(p.player);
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
            var p = t.pending;
            var who = P(p.player);
            bool mine = t.mine;
            bool serverClock = t.deadlineAt >= 0f;
            float seconds = serverClock ? Mathf.Max(0f, t.deadlineAt - Coinpybara.Online.OnlineRunner.Now) : -1f;

            switch (p.kind)
            {
                case PendingKind.Bid:
                {
                    RestartBidTimer(who, seconds);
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
                    yield return DiceRollPrompt.WaitFor(who, flip ? "TUNG ĐỒNG XU" : "TUNG XÚC XẮC", seconds, moved);
                    if (mine && !moved()) s.Submit(flip ? Command.Flip(p.player) : Command.Roll(p.player));
                    yield break;
                }

                case PendingKind.OfferBuy:
                {
                    bool buy = false;
                    yield return CardOfferPrompt.Ask(who, Card(p.cardId), p.price, () => false, r => buy = r, seconds, moved);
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
                    name = pc != null ? pc.playerName : GetCapyName(id),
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
            StopBidTimer();
            string text = code == "outdated" ? "Ván đã kết thúc do máy chủ vừa cập nhật." : "Ván này không còn trên máy chủ.";
            Debug.LogWarning($"[GameManager] {text} ({code})");
            var box = NoticeDialog.Instance;
            if (!netSolo) Coinpybara.Account.GameServices.Matches.Finish();
            if (box != null) box.ShowMatchGone(text, GoHome);
            else GoHome();
        }

        private static void GoHome()
        {
            if (TutorialManager.Instance != null) TutorialManager.Instance.GoToMenu();
            else UnityEngine.SceneManagement.SceneManager.LoadScene("MainMenu");
        }

        private static uint NewSeed()
        {
            unchecked
            {
                return (uint)DateTime.UtcNow.Ticks ^ (uint)Guid.NewGuid().GetHashCode();
            }
        }

        // ============================================================
        //  VÒNG CHẠY: phát sự kiện → hỏi quyết định → gửi lệnh
        // ============================================================

        private IEnumerator RunMatch()
        {
            yield return null;   // một frame cho các view đăng ký nghe trong Start

            while (true)
            {
                foreach (var e in engine.TakeEvents()) queue.Enqueue(e);
                while (queue.Count > 0)
                {
                    // Tự bơm thay vì "yield return Play(e)": sự kiện không phải chờ gì (xu, bảo vật, bảng tin…) phát
                    // NGAY trong cùng frame, không tốn một frame mỗi sự kiện — Cướp kho bạc cần báo + đổi chủ cùng frame.
                    var step = Play(queue.Dequeue());
                    while (step.MoveNext()) yield return step.Current;
                }

                var pending = engine.Pending;
                if (pending.IsOver) yield break;

                Command cmd = default;
                asking = pending;
                yield return Decide(pending, c => cmd = c);
                asking = null;
                if (!engine.Submit(cmd, out string error))
                    Debug.LogWarning($"[GameManager] Lenh {cmd} bi tu choi: {error}");
            }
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
                    break;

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

        private PlayerController P(int id) => id >= 0 ? GetPlayerById(id) : null;

        private void SetDeck(DeckTop top, int count)
        {
            DeckTopBack = top;
            DrawPileCount = count;
        }

        private void ClearAuction()
        {
            AuctionCard = null;
            CurrentBidder = null;
            HighestBidder = null;
        }

        // ============================================================
        //  QUYẾT ĐỊNH: người thật qua bảng hỏi, bot qua BotBrain
        // ============================================================

        private IEnumerator Decide(Pending p, Action<Command> done)
        {
            var who = P(p.player);
            bool bot = who == null || who.isAI;

            switch (p.kind)
            {
                case PendingKind.Bid:
                {
                    // Đồng hồ chạy cho cả bot (để bảng góc nào cũng có viền đếm giờ); hết giờ chỉ người thật bị Bỏ cuộc hộ.
                    RestartBidTimer(who);
                    if (bot && autoPlayBots)
                    {
                        // Bot nghĩ lâu bằng người thật — ván có nhịp thở thay vì bot bắn quyết định tức thì.
                        yield return new WaitForSeconds(UnityEngine.Random.Range(botThinkMin, botThinkMax));
                        if (TutorialManager.IsActive) yield return TutorialManager.WaitIfHeld();
                        // Màn hướng dẫn có dắt tay: bot làm theo kịch bản của lá này.
                        if (TutorialManager.TryGetScriptedBotBid(who, AuctionCard, p.minBid, out int scripted))
                            done(scripted > 0 ? Command.Bid(p.player, scripted) : Command.Pass(p.player));
                        else done(BotBrain.Bid(engine.State, p, botRng));
                        yield break;
                    }

                    humanCommand = null;
                    bidTimedOut = false;
                    while (humanCommand == null && !bidTimedOut) yield return null;
                    if (humanCommand != null) { done(humanCommand.Value); humanCommand = null; }
                    else
                    {
                        Debug.Log($"[Auction] {who?.playerName} het gio suy nghi -> tu dong BO CUOC.");
                        done(Command.Pass(p.player, timeout: true));
                    }
                    yield break;
                }

                case PendingKind.Roll:
                    // Tung cho hiệu ứng thẻ / minigame: đèn chạy theo người tung (chuỗi tìm bảo vật đã có đèn riêng).
                    if (p.purpose == RollPurpose.Effect) { TurnSpotlight.Push(who); popSpotlightAfterThrow = true; }
                    yield return DiceRollPrompt.WaitFor(who);
                    done(Command.Roll(p.player));
                    yield break;

                case PendingKind.Flip:
                    TurnSpotlight.Push(who);
                    popSpotlightAfterThrow = true;
                    yield return DiceRollPrompt.WaitFor(who, "TUNG ĐỒNG XU");
                    done(Command.Flip(p.player));
                    yield break;

                case PendingKind.ChooseOpponent:
                {
                    int fallback = BotBrain.Target(engine.State, p.options);
                    if (bot || TargetSelectionUI.Instance == null) { done(Command.Opponent(p.player, fallback)); yield break; }

                    var options = new List<PlayerController>();
                    foreach (int id in p.options) options.Add(P(id));
                    MatchText.TargetPrompt(p.action, p.amount, out string title, out string request);
                    int picked = -1;
                    currentPhase = GamePhase.TargetSelection;
                    yield return TargetSelectionUI.Instance.RequestPlayer(title, request, options, i => picked = i);
                    currentPhase = GamePhase.CardResolution;
                    done(Command.Opponent(p.player, picked >= 0 && picked < p.options.Length ? p.options[picked] : fallback));
                    yield break;
                }

                case PendingKind.ChooseRelic:
                {
                    if (bot) { done(Command.Relic(p.player, BotBrain.Relic(p.options, botRng))); yield break; }
                    if (TraySelectView.Instance == null)
                    {
                        Debug.LogError("[GameManager] Khong co TraySelectView trong scene — chay Coinpybara ▸ Dung Canvas UI. " +
                                       "Lan nay chon thay nguoi choi.");
                        done(Command.Relic(p.player, BotBrain.Relic(p.options, botRng)));
                        yield break;
                    }
                    var list = new List<int>(p.options);
                    int picked = -1;
                    currentPhase = GamePhase.TargetSelection;
                    yield return TraySelectView.Instance.RequestRelic(P(p.trayOwner), list, p.destroy,
                        MatchText.RelicHint(p.destroy, p.trayOwner), n => picked = n);
                    currentPhase = GamePhase.CardResolution;
                    done(Command.Relic(p.player, list.Contains(picked) ? picked : list[0]));
                    yield break;
                }

                case PendingKind.OfferBuy:
                {
                    bool buy = false;
                    var state = engine.State;
                    yield return CardOfferPrompt.Ask(who, Card(p.cardId), p.price,
                        () => BotBrain.WantsToBuy(state, p, botRng), r => buy = r);
                    done(Command.Offer(p.player, buy));
                    yield break;
                }
            }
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

            bidTimeRemaining -= Time.deltaTime;
            OnBidTimerTick?.Invoke(bidTimerOwner, Mathf.Max(0f, bidTimeRemaining));

            if (bidTimeRemaining <= 0f)
            {
                var who = bidTimerOwner;
                StopBidTimer();
                // Bot không bị Bỏ cuộc hộ: đồng hồ của bot chỉ để hiện viền, bot tự quyết theo nhịp riêng.
                if (who != null && !who.isAI) bidTimedOut = true;
            }
        }

        /// <summary><paramref name="seconds"/> &lt; 0 = đủ <see cref="bidTimeoutSeconds"/>; ván máy chủ truyền giờ còn lại tới hạn chót.</summary>
        private void RestartBidTimer(PlayerController who, float seconds = -1f)
        {
            if (bidTimeoutSeconds <= 0f || who == null || TutorialManager.BidTimerDisabled)
            {
                StopBidTimer();
                return;
            }
            bidTimerOwner = who;
            bidTimeRemaining = seconds >= 0f ? seconds : bidTimeoutSeconds;
            bidTimerRunning = true;
            OnBidTimerTick?.Invoke(who, bidTimeRemaining);
        }

        private void StopBidTimer()
        {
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

        /// <summary>Tên ghế: ghế 0 (mình) luôn là tên tài khoản (user chốt 29/11/2026: chỗ nào cũng tên thật); ghế bot theo bảng.</summary>
        private string GetCapyName(int index)
        {
            if (index == 0) return Coinpybara.Account.GameServices.Account.DisplayName;
            string[] names = { "Capy Cam", "Capy Xù", "Capy Quý Phái", "Capy Đại Gia" };
            return (index >= 0 && index < names.Length) ? names[index] : $"Capybara #{index + 1}";
        }
    }
}
