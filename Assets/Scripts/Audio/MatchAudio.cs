using Coinpybara.Core;
using Coinpybara.Enums;
using Coinpybara.Player;
using Coinpybara.Rules;

namespace Coinpybara.Audio
{
    /// <summary>
    /// Âm trong ván (HANDOFF Âm thanh đợt 1 mục 3; âm user chọn 30/11/2026 — Docs/AmThanh_LuaChon_30-11.md). GameManager.Start
    /// gọi <see cref="Attach"/> một lần mỗi ván (ván thường lẫn màn Hướng dẫn); MatchFeed tự xoá người nghe khi rời scene ván.
    /// Mọi sự kiện dưới đây GameManager đã phát đúng lúc hoạt ảnh xong (đồng xu chờ ThrowSync.WaitSettled),
    /// hoặc đúng khung hoạt ảnh bắt đầu (thẻ bay khỏi chồng) — phát ngay, không chờ thêm.
    /// Âm gắn ở view (đúng khung hoạt ảnh): tung xúc xắc / đồng xu (<see cref="Thrown"/>), xu bay (<see cref="CoinsLeft"/>,
    /// <see cref="CoinArrived"/>), đồng hồ đặt giá (<see cref="BidTick"/>), lồng tù sập (<see cref="Jailed"/>), bục trao giải
    /// (<see cref="Podium"/>).
    /// Âm của người khác nhỏ hơn âm của mình (ghế 0): như giọng đọc −6 dB, riêng đặt giá −4 dB, đồng hồ −8 dB (trang Âm thanh).
    /// </summary>
    public static class MatchAudio
    {
        private const int HumanSeat = 0;
        /// <summary>Âm / giọng đọc của ghế khác ghế 0 nhỏ hơn 6 dB.</summary>
        private const float OtherSeatDb = -6f;
        /// <summary>Đặt giá của người khác nhỏ hơn 4 dB; giá càng cao càng cao giọng, tối đa +4 nửa cung.</summary>
        private const float OtherBidDb = -4f, MaxBidSemitones = 4f;
        /// <summary>
        /// Đồng hồ đặt giá chỉ kêu ở 5 giây cuối lượt đặt giá CỦA MÌNH — lượt đối thủ im (user chốt 30/11/2026); 3 giây cuối
        /// cao dần mỗi giây 1 nửa cung.
        /// </summary>
        private const float UrgentTickSeconds = 3f;
        private const int TickFromSeconds = 5;
        /// <summary>Trễ cố ý của giọng đọc sau âm kết quả. Đợt 1 chưa có âm "ting" kết quả → 0.</summary>
        private const double VoiceDelay = 0d;

        public const float GameMusicFadeIn = 1.5f;
        public const float GameMusicFadeOut = 0.6f;
        private const float MinigameFade = 0.5f;
        /// <summary>Bục trao giải: các bậc cách nhau bấy nhiêu giây (hạng thấp trước), mỗi bậc cao hơn 2 nửa cung.</summary>
        private const float PodiumGap = 0.12f, PodiumStepSemitones = 2f;

        /// <summary>Giá sàn của phiên đấu giá đang chạy (đặt giá cao hơn giá sàn bao nhiêu thì cao giọng bấy nhiêu nửa cung).</summary>
        private static int auctionStartBid;
        /// <summary>Xu + bảo vật của mình lúc minigame bắt đầu — hết minigame mà không hơn thì "thua" (mini_lose).</summary>
        private static int miniCoins, miniRelics;
        private static bool miniTracking;

        private static float SeatDb(PlayerController p) => p != null && p.playerId == HumanSeat ? 0f : OtherSeatDb;
        private static float SeatDb(int seat) => seat == HumanSeat ? 0f : OtherSeatDb;

        /// <summary>Đọc "Một!" … "Sáu!" — Dice3DView gọi lúc xúc xắc nằm yên. Ghế khác ghế 0 nhỏ hơn 6 dB.</summary>
        public static void ReadDice(PlayerController player, int value)
        {
            if (value >= 1 && value <= 6) AudioService.Play("vo_dice_" + value, SeatDb(player), VoiceDelay);
        }

        /// <summary>
        /// "Tới lượt bạn" — TabletopUIManager gọi mỗi lần bảng đặt giá của bạn hiện ra (mỗi lượt trả giá của bạn), không phải
        /// lúc bắt đầu lượt rút bài (user chốt 29/11/2026).
        /// </summary>
        public static void YourBidTurn() => AudioService.Play("turn_you");

        /// <summary>Xúc xắc / đồng xu rời tay (Dice3DView / CoinFlip3DView, khung khối bắt đầu bay).</summary>
        public static void Thrown(PlayerController player, bool coin) => AudioService.Play(coin ? "coin_flip" : "dice_throw", SeatDb(player));

        /// <summary>Một luồng xu rời bảng góc của ghế <paramref name="seat"/> (CoinFlowView, lúc đồng đầu bay đi).</summary>
        public static void CoinsLeft(int seat) => AudioService.Play("coin_lose", SeatDb(seat));

        /// <summary>
        /// Đồng xu thứ <paramref name="index"/> (0, 1, 2…) của một luồng bay tới bảng góc của ghế <paramref name="seat"/>
        /// (CoinFlowView — mỗi đồng một tiếng). Đồng sau cao hơn nửa cung, tối đa 7 — như Ngọc bay (rà lỗi 02/12 K14).
        /// </summary>
        public static void CoinArrived(int seat, int index = 0) =>
            AudioService.Play("coin_gain", SeatDb(seat), 0d, AudioService.Semitones(UnityEngine.Mathf.Clamp(index, 0, MaxCoinSemitones)));

        private const int MaxCoinSemitones = 7;

        /// <summary>
        /// Đồng hồ đặt giá vừa sang giây mới (BidTimerView): còn <paramref name="secondsLeft"/> giây. Chỉ kêu ở 5 giây cuối lượt
        /// của mình (user chốt 30/11/2026); 3 giây cuối cao dần. Cùng lúc nhạc ván căng lên (Tension — user chốt "hiệu ứng trên
        /// nhạc ván"); hết lượt / có người đặt giá thì về bình thường (<see cref="Handle"/>).
        /// </summary>
        public static void BidTick(PlayerController bidder, int secondsLeft)
        {
            if (bidder == null || bidder.playerId != HumanSeat || secondsLeft > TickFromSeconds) return;
            float semis = secondsLeft <= UrgentTickSeconds ? UrgentTickSeconds + 1 - secondsLeft : 0f;
            AudioService.Play("bid_tick", 0f, 0d, AudioService.Semitones(semis));
            AudioService.SetTension(secondsLeft > 0 ? 1f : 0f);
        }

        // ---------- Dựng lại bàn / vào lại ván (rà lỗi 02/12 #10, #38) ----------

        /// <summary>Sự kiện GameManager tự tạo để bày lại bàn theo ảnh chụp — không phát tiếng, không đổi trạng thái âm (#38).</summary>
        private static readonly System.Collections.Generic.HashSet<MatchEvent> silenced = new System.Collections.Generic.HashSet<MatchEvent>();

        public static void Silence(MatchEvent e) { if (e != null) silenced.Add(e); }

        /// <summary>Giá sàn của phiên đấu giá đang dở lúc dựng lại bàn (ảnh chụp — #38).</summary>
        public static void RestoreAuctionFloor(int startBid) => auctionStartBid = startBid;

        /// <summary>Dựng lại bàn giữa minigame: nhạc minigame, nhớ nhạc ván để hết minigame quay về (#10).</summary>
        public static void ResumeMinigame()
        {
            AudioService.PushMusic("mus_minigame", MinigameFade);
            StartMinigameCheck();
        }

        /// <summary>Lồng tù sập xuống capy (JailCageView, cùng khung bụi tung).</summary>
        public static void Jailed(PlayerController player) => AudioService.Play("jail_in", SeatDb(player));

        /// <summary>
        /// Bục trao giải hiện <paramref name="ranks"/> bậc (VictoryPodiumView): mỗi bậc một tiếng, hạng thấp trước, cao dần.
        /// Mình về nhất thì tiếng thắng (game_win) theo sau — xem GameWon ở <see cref="Handle"/>.
        /// </summary>
        public static void Podium(int ranks)
        {
            for (int i = 0; i < ranks; i++)
            {
                float pitch = AudioService.Semitones(i * PodiumStepSemitones);
                Later(i * PodiumGap, () => AudioService.Play("podium_step", 0f, 0d, pitch));
            }
        }

        /// <summary>
        /// Phát sau <paramref name="seconds"/> giây. Không dùng PlayScheduled: nguồn đã hẹn mà chưa kêu có thể bị âm khác lấy
        /// mất (PickSlot coi nguồn chưa phát là rảnh) — hẹn giờ thì mất luôn tiếng.
        /// </summary>
        private static void Later(float seconds, System.Action play)
        {
            if (seconds <= 0f) play();
            else Coinpybara.Online.OnlineRunner.After(seconds, play);
        }

        public static void Attach()
        {
            AudioService.PlayMusic(GameMusic, GameMusicFadeIn);   // crossfade từ nhạc menu
            AudioService.SetTension(0f);
            miniTracking = false;
            silenced.Clear();
            MatchFeed.OnEvent -= Handle;
            MatchFeed.OnEvent += Handle;
        }

        private const string GameMusic = "mus_game_base";

        private static void Handle(MatchEvent e)
        {
            if (silenced.Remove(e)) return;
            // Hết 5 giây cuối lượt đặt giá của mình (có người đặt giá, phiên xong / huỷ, hết lượt, hết ván): nhạc ván về bình thường.
            if (e is BidPlaced || e is AuctionWon || e is AuctionCancelled || e is TurnEnded || e is GameWon) AudioService.SetTension(0f);
            switch (e)
            {
                case CardDrawn _: AudioService.Play("card_draw"); break;   // cùng khung thẻ bắt đầu bay (Card3DView)
                // "Tới lượt bạn": không phát ở TurnStarted nữa — xem YourBidTurn.
                case GameWon w:
                    AudioService.StopMusic(GameMusicFadeOut);   // màn thắng
                    // Mình về nhất: tiếng thắng ngay khi nhạc ván tắt xong (sau các tiếng bục trao giải).
                    if (w.player == HumanSeat) Later(GameMusicFadeOut, () => AudioService.Play("game_win"));
                    break;
                // Đọc số xúc xắc: Dice3DView gọi ReadDice ngay khung xúc xắc nằm phẳng — mọi lần tung đều đọc.
                // Đồng xu nằm phẳng (GameManager phát CoinRevealed). Heads = Sấp, Tails = Ngửa.
                case CoinRevealed c:
                    AudioService.Play(c.side == CoinSide.Heads ? "vo_coin_sap" : "vo_coin_ngua", SeatDb(MatchFeed.Player(c.player)), VoiceDelay);
                    break;
                case MinigameStarted _:
                    AudioService.PushMusic("mus_minigame", MinigameFade);
                    StartMinigameCheck();
                    break;
                case MinigameFinished _:
                    // Chưa nhớ nhạc ván (dựng lại bàn giữa minigame ở bản cũ…) thì phát nhạc ván, không tắt nhạc (#10).
                    AudioService.PopMusic(MinigameFade, GameMusic);
                    EndMinigameCheck();
                    break;

                // Đấu giá
                case AuctionStarted a:
                    auctionStartBid = a.startBid;
                    AudioService.Play("auction_open");
                    break;
                case BidPlaced b:
                {
                    float semis = UnityEngine.Mathf.Clamp(b.amount - auctionStartBid, 0, MaxBidSemitones);
                    AudioService.Play("bid_place", b.player == HumanSeat ? 0f : OtherBidDb, 0d, AudioService.Semitones(semis));
                    break;
                }
                case AuctionCancelled _: AudioService.Play("auction_none"); break;

                // Bảo vật, đóng băng, máy gắp
                case RelicChanged r when r.gained: AudioService.Play("relic_gain", SeatDb(r.player)); break;
                case RelicStolen s when s.from == HumanSeat: AudioService.Play("relic_lose"); break;
                case IncomeFrozenApplied f: AudioService.Play("freeze", SeatDb(f.player)); break;
                case Notice n when n.code == NoticeCode.ClawHit || n.code == NoticeCode.ClawFull: AudioService.Play("claw"); break;
            }
        }

        // ---------- Thua minigame: hết minigame mà xu và bảo vật của mình không tăng ----------

        private static void StartMinigameCheck()
        {
            var me = MatchFeed.Player(HumanSeat);
            miniTracking = me != null;
            if (!miniTracking) return;
            miniCoins = me.Coins;
            miniRelics = me.RelicCount;
        }

        private static void EndMinigameCheck()
        {
            if (!miniTracking) return;
            miniTracking = false;
            var me = MatchFeed.Player(HumanSeat);
            if (me != null && me.Coins <= miniCoins && me.RelicCount <= miniRelics) AudioService.Play("mini_lose");
        }
    }
}
