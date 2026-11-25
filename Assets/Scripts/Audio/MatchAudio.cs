using Coinpybara.Cards;
using Coinpybara.Core;
using Coinpybara.Dice;
using Coinpybara.Enums;
using Coinpybara.Minigames;
using Coinpybara.Player;

namespace Coinpybara.Audio
{
    /// <summary>
    /// Âm trong ván (HANDOFF Âm thanh đợt 1 mục 3). GameManager.Start gọi <see cref="Attach"/> một lần mỗi ván
    /// (ván thường lẫn màn Hướng dẫn); manager chết cùng scene nên không gỡ đăng ký.
    /// Mọi sự kiện dưới đây đã bắn đúng lúc hoạt ảnh xong (xúc xắc / đồng xu chờ ThrowSync.WaitSettled),
    /// hoặc đúng khung hoạt ảnh bắt đầu (thẻ bay khỏi chồng) — phát ngay, không chờ thêm.
    /// </summary>
    public static class MatchAudio
    {
        private const int HumanSeat = 0;
        /// <summary>Giọng đọc của ghế khác ghế 0 nhỏ hơn 6 dB.</summary>
        private const float OtherSeatDb = -6f;
        /// <summary>Trễ cố ý của giọng đọc sau âm kết quả. Đợt 1 chưa có âm "ting" kết quả → 0.</summary>
        private const double VoiceDelay = 0d;

        public const float GameMusicFadeIn = 1.5f;
        public const float GameMusicFadeOut = 0.6f;
        private const float MinigameFade = 0.5f;

        private static float SeatDb(PlayerController p) => p != null && p.playerId == HumanSeat ? 0f : OtherSeatDb;

        /// <summary>Đọc "Một!" … "Sáu!" — Dice3DView gọi lúc xúc xắc nằm yên. Ghế khác ghế 0 nhỏ hơn 6 dB.</summary>
        public static void ReadDice(PlayerController player, int value)
        {
            if (value >= 1 && value <= 6) AudioService.Play("vo_dice_" + value, SeatDb(player), VoiceDelay);
        }

        public static void Attach()
        {
            AudioService.PlayMusic("mus_game_base", GameMusicFadeIn);   // crossfade từ nhạc menu

            if (DeckManager.Instance != null)
                DeckManager.Instance.OnCardDrawn += card => AudioService.Play("card_draw");   // cùng khung thẻ bắt đầu bay (Card3DView)

            if (TurnManager.Instance != null)
            {
                TurnManager.Instance.OnTurnStarted += p =>
                {
                    if (p != null && p.playerId == HumanSeat && !Tutorial.TutorialManager.SuppressTurnAudio)
                        AudioService.Play("turn_you");
                };
                TurnManager.Instance.OnGameWon += winner => AudioService.StopMusic(GameMusicFadeOut);   // màn thắng
            }

            // Đọc số xúc xắc: không nghe sự kiện DiceManager (xúc xắc thẻ Cơ hội / Minigame chỉ có sự kiện lúc BẮT ĐẦU tung)
            // mà Dice3DView gọi ReadDice ngay khung xúc xắc nằm phẳng — mọi lần tung đều đọc.

            // Đồng xu nằm phẳng (CoinFlipManager.RevealWhenSettled). Heads = Sấp, Tails = Ngửa.
            if (CoinFlipManager.Instance != null)
                CoinFlipManager.Instance.OnCoinFlipResult += (p, side) =>
                    AudioService.Play(side == CoinSide.Heads ? "vo_coin_sap" : "vo_coin_ngua", SeatDb(p), VoiceDelay);

            if (MinigameManager.Instance != null)
            {
                MinigameManager.Instance.OnMinigameStarted += (type, name) => AudioService.PushMusic("mus_minigame", MinigameFade);
                MinigameManager.Instance.OnMinigameFinished += () => AudioService.PopMusic(MinigameFade);
            }
        }
    }
}
