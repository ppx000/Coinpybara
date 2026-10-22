using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Coinpybara.Enums;
using Coinpybara.Player;
using Coinpybara.Dice;
using Coinpybara.Cards;

namespace Coinpybara.Minigames
{
    public class MinigameManager : MonoBehaviour
    {
        public static MinigameManager Instance { get; private set; }

        public event Action<MinigameType, string> OnMinigameStarted;
        public event Action<string> OnMinigameAnnouncement;
        public event Action OnMinigameFinished;

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
            }
            else
            {
                Destroy(gameObject);
            }
        }

        public void ExecuteMinigame(CardData card, List<PlayerController> allPlayers, Action onComplete)
        {
            StartCoroutine(RunMinigameRoutine(card, allPlayers, onComplete));
        }

        private IEnumerator RunMinigameRoutine(CardData card, List<PlayerController> allPlayers, Action onComplete)
        {
            MinigameType type = card.minigameType;
            Debug.Log($"[Minigame] STARTING MINIGAME: {card.cardName}");
            OnMinigameStarted?.Invoke(type, card.cardName);

            yield return new WaitForSeconds(1.0f);

            // Người đang ngồi tù đứng ngoài HOÀN TOÀN: không tung, không thưởng, không phạt, và
            // không phải trả xu cho người thắng (Số bé thưởng to) — vì chỉ những người trong danh
            // sách này mới được truyền vào từng minigame. Người mới bị kết án "đi tù vòng sau"
            // (willBeInJailNextRound) thì vòng này chưa vào tù, vẫn chơi bình thường.
            var players = new List<PlayerController>();
            foreach (var p in allPlayers)
            {
                if (p == null) continue;
                if (p.IsInJail) Announce($"[Ở TÙ] {p.playerName} đang ở tù → không tham gia minigame.");
                else players.Add(p);
            }

            if (players.Count == 0)
            {
                Announce($"[{card.cardName}] Cả bàn đều đang ở tù → minigame bị bỏ qua.");
            }
            else
            {
                switch (type)
                {
                    case MinigameType.SoGiDay:
                        yield return StartCoroutine(PlaySoGiDay(players));
                        break;

                    case MinigameType.SoBeThuongTo:
                        yield return StartCoroutine(PlaySoBeThuongTo(players));
                        break;

                    case MinigameType.TaiPhuVoBien:
                        yield return StartCoroutine(PlayTaiPhuVoBien(players));
                        break;

                    case MinigameType.SapHayNgua:
                        yield return StartCoroutine(PlaySapHayNgua(players));
                        break;

                    case MinigameType.SaoKe:
                        yield return StartCoroutine(PlaySaoKe(players));
                        break;

                    case MinigameType.ConSoMayMan:
                        yield return StartCoroutine(PlayConSoMayMan(players));
                        break;

                    case MinigameType.RanhGioiDinhMenh:
                        yield return StartCoroutine(PlayRanhGioiDinhMenh(players));
                        break;
                }
            }

            yield return new WaitForSeconds(1.0f);
            OnMinigameFinished?.Invoke();
            onComplete?.Invoke();
        }

        // 1. So gi day
        /// <summary>
        /// Mời một người tung xúc xắc: chờ họ bấm nút (hoặc hết 5 giây thì tự tung), tung,
        /// rồi chờ cục xúc xắc lăn xong. Mọi minigame đều đi qua đây để bốn người tung
        /// lần lượt chứ không tung chồng lên nhau.
        /// </summary>
        private IEnumerator PromptRoll(PlayerController p, string context, Action<int> onValue)
        {
            // Minigame chạy lần lượt từng người, nên đèn phải chạy theo — không thì suốt cả
            // minigame màn hình vẫn đang sáng ở người rút được thẻ.
            Coinpybara.Core.TurnSpotlight.Push(p);
            try
            {
                yield return UI.DiceRollPrompt.WaitFor(p);
                int v = DiceManager.Instance.RollD6For(p, context);
                onValue?.Invoke(v);
                yield return new WaitForSeconds(DiceManager.Instance.DiceShowSeconds);
            }
            finally { Coinpybara.Core.TurnSpotlight.Pop(); }
        }

        private IEnumerator PromptFlip(PlayerController p, string context, Action<CoinSide> onSide)
        {
            Coinpybara.Core.TurnSpotlight.Push(p);
            try
            {
                yield return UI.DiceRollPrompt.WaitFor(p, "TUNG ĐỒNG XU");
                CoinSide s = CoinFlipManager.Instance.FlipCoinFor(p, context);
                onSide?.Invoke(s);
                yield return new WaitForSeconds(DiceManager.Instance.DiceShowSeconds);
            }
            finally { Coinpybara.Core.TurnSpotlight.Pop(); }
        }

        private IEnumerator PlaySoGiDay(List<PlayerController> players)
        {
            foreach (var p in players)
            {
                int roll = 0;
                yield return PromptRoll(p, "Số gì đây", v => roll = v);
                int currentCoins = p.Coins;
                if (roll < currentCoins)
                {
                    p.SetCoins(roll);
                    Announce($"[SỐ GÌ ĐÂY] {p.playerName} đổ được {roll} (< {currentCoins} xu) → xu giảm về {roll} xu.");
                }
                else if (roll > currentCoins)
                {
                    p.AddCoins(roll);
                    Announce($"[SỐ GÌ ĐÂY] {p.playerName} đổ được {roll} (> {currentCoins} xu) → được cộng thêm +{roll} xu.");
                }
                else
                {
                    Announce($"[SỐ GÌ ĐÂY] {p.playerName} đổ được {roll} (= {currentCoins} xu) → giữ nguyên số xu.");
                }
                yield return new WaitForSeconds(0.6f);
            }
        }

        // 2. So be thuong to
        private IEnumerator PlaySoBeThuongTo(List<PlayerController> players)
        {
            Dictionary<PlayerController, int> rolls = new Dictionary<PlayerController, int>();
            foreach (var p in players)
            {
                int r = 0;
                yield return PromptRoll(p, "Số bé thưởng to", v => r = v);
                rolls[p] = r;
                Announce($"[ĐỔ XÚC XẮC] {p.playerName} đổ được: {r}");
                yield return new WaitForSeconds(0.4f);
            }

            int minVal = rolls.Values.Min();
            var winners = rolls.Where(kv => kv.Value == minVal).Select(kv => kv.Key).ToList();

            foreach (var winner in winners)
            {
                int totalPrize = 0;
                foreach (var other in players.Where(p => p != winner))
                {
                    totalPrize += other.PayOrDrain(minVal);
                }
                winner.AddCoins(totalPrize);
                Announce($"[THẮNG CUỘC] {winner.playerName} đổ số nhỏ nhất ({minVal}) → nhận +{totalPrize} xu từ mọi người!");
            }
        }

        // 3. Tai phu vo bien
        private IEnumerator PlayTaiPhuVoBien(List<PlayerController> players)
        {
            foreach (var p in players)
            {
                int r = 0;
                yield return PromptRoll(p, "Tài phú vô biên", v => r = v);
                p.AddCoins(r);
                Announce($"[TÀI PHÚ] {p.playerName} đổ được {r} → nhận +{r} xu từ ngân hàng!");
                yield return new WaitForSeconds(0.5f);
            }
        }

        // 4. Sap hay ngua
        private IEnumerator PlaySapHayNgua(List<PlayerController> players)
        {
            foreach (var p in players)
            {
                CoinSide side = CoinSide.Heads;
                yield return PromptFlip(p, "Sấp hay ngửa", v => side = v);
                if (side == CoinSide.Heads)
                {
                    p.AddCoins(3);
                    Announce($"[TUNG XU] {p.playerName} tung được SẤP → nhận +3 xu từ ngân hàng!");
                }
                else
                {
                    Announce($"[TUNG XU] {p.playerName} tung được NGỬA → nhận 1 lượt đổ xúc xắc tìm bảo vật!");
                    yield return StartCoroutine(DiceManager.Instance.RollDiceForRelicRoutine(p, 1));
                }
                yield return new WaitForSeconds(0.6f);
            }
        }

        // 5. Sao ke
        private IEnumerator PlaySaoKe(List<PlayerController> players)
        {
            foreach (var p in players)
            {
                CoinSide side = CoinSide.Heads;
                yield return PromptFlip(p, "Sao kê", v => side = v);
                if (side == CoinSide.Heads)
                {
                    p.SendToJail(1);
                    Announce($"[SAO KÊ] {p.playerName} tung được SẤP → đi tù ('nghỉ dưỡng') ở vòng sau!");
                }
                else
                {
                    p.SetCoins(0);
                    Announce($"[SAO KÊ] {p.playerName} tung được NGỬA → mất toàn bộ số xu hiện có!");
                }
                yield return new WaitForSeconds(0.6f);
            }
        }

        // 6. Con so may man
        private IEnumerator PlayConSoMayMan(List<PlayerController> players)
        {
            foreach (var p in players)
            {
                int r = 0;
                yield return PromptRoll(p, "Con số may mắn", v => r = v);
                if (r == 1 || r == 6)
                {
                    Announce($"[MAY MẮN] {p.playerName} đổ trúng {r} → nhận 3 lượt đổ xúc xắc tìm bảo vật!");
                    yield return StartCoroutine(DiceManager.Instance.RollDiceForRelicRoutine(p, 3));
                }
                else
                {
                    p.SetCoins(0);
                    Announce($"[CON SỐ MAY MẮN] {p.playerName} đổ trúng {r} → mất toàn bộ số xu hiện có!");
                }
                yield return new WaitForSeconds(0.6f);
            }
        }

        // 7. Ranh gioi dinh menh
        private IEnumerator PlayRanhGioiDinhMenh(List<PlayerController> players)
        {
            foreach (var p in players)
            {
                int r = 0;
                yield return PromptRoll(p, "Ranh giới định mệnh", v => r = v);
                if (r <= 3)
                {
                    Announce($"[ĐỊNH MỆNH] {p.playerName} đổ được {r} (≤ 3) → nhận {r} lượt đổ xúc xắc!");
                    yield return StartCoroutine(DiceManager.Instance.RollDiceForRelicRoutine(p, r));
                }
                else
                {
                    p.SendToJail(1);
                    Announce($"[ĐỊNH MỆNH] {p.playerName} đổ được {r} (> 3) → đi tù ('nghỉ dưỡng') ở vòng sau!");
                }
                yield return new WaitForSeconds(0.6f);
            }
        }

        private void Announce(string msg)
        {
            Debug.Log($"[Minigame] {msg}");
            OnMinigameAnnouncement?.Invoke(msg);
        }
    }
}
