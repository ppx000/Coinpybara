using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Coinpybara.Player;
using Coinpybara.Enums;
using Coinpybara.Dice;
using Coinpybara.Core;
using Coinpybara.Minigames;
using Coinpybara.UI;

namespace Coinpybara.Cards
{
    public class CardResolver : MonoBehaviour
    {
        public static CardResolver Instance { get; private set; }

        public event Action<string> OnEffectMessage;

        /// <summary>
        /// Một lá mua qua đấu giá đã giải XONG hẳn hiệu ứng (kể cả xúc xắc, chọn mục tiêu, Chợ đen).
        /// Chỉ bắn cho lá ngoài cùng — lá phụ Chợ đen bốc thêm không tính riêng.
        /// </summary>
        public event Action<PlayerController, CardData> OnCardResolved;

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

        public void ResolveCard(PlayerController winner, CardData card, int auctionPrice, Action onComplete)
        {
            StartCoroutine(ResolveWithSpotlight(winner, card, auctionPrice, () =>
            {
                OnCardResolved?.Invoke(winner, card);
                onComplete?.Invoke();
            }));
        }

        /// <summary>
        /// Suốt lúc giải thẻ, đèn chiếu vào NGƯỜI MUA — không phải người đang tới lượt rút bài.
        /// Hai người này thường khác nhau, và hiệu ứng thẻ thì luôn nổ ra cho người mua.
        /// </summary>
        private IEnumerator ResolveWithSpotlight(PlayerController winner, CardData card, int auctionPrice, Action onComplete)
        {
            TurnSpotlight.Push(winner);
            try { yield return ResolveCardRoutine(winner, card, auctionPrice, onComplete); }
            finally { TurnSpotlight.Pop(); }
        }

        /// <summary>
        /// Mời tung xúc xắc: chờ bấm nút (hoặc hết 5 giây thì tự tung), tung, rồi chờ cục
        /// xúc xắc lăn xong. Mọi hiệu ứng thẻ có tung xúc xắc đều phải đi qua đây — gọi thẳng
        /// RollD6For thì kết quả áp dụng ngay trong lúc xúc xắc còn đang lăn.
        /// </summary>
        private IEnumerator PromptRoll(PlayerController p, string context, Action<int> onValue)
        {
            TurnSpotlight.Push(p);
            try
            {
                yield return UI.DiceRollPrompt.WaitFor(p);
                int v = DiceManager.Instance.RollD6For(p, context);
                onValue?.Invoke(v);
                yield return DiceManager.Instance.WaitForDiceShown();
            }
            finally { TurnSpotlight.Pop(); }
        }

        private IEnumerator PromptFlip(PlayerController p, string context, Action<CoinSide> onSide)
        {
            TurnSpotlight.Push(p);
            try
            {
                yield return UI.DiceRollPrompt.WaitFor(p, "TUNG ĐỒNG XU");
                CoinSide s = CoinFlipManager.Instance.FlipCoinFor(p, context);
                onSide?.Invoke(s);
                yield return CoinFlipManager.Instance.WaitForCoinShown();
            }
            finally { TurnSpotlight.Pop(); }
        }

        private IEnumerator ResolveCardRoutine(PlayerController winner, CardData card, int auctionPrice, Action onComplete)
        {
            if (winner == null || card == null)
            {
                onComplete?.Invoke();
                yield break;
            }

            Debug.Log($"[CardResolver] Kich hoat '{card.cardName}' cho {winner.playerName} (Gia mua: {auctionPrice} xu)");
            var opponents = TurnManager.Instance.GetOpponents(winner);

            switch (card.actionType)
            {
                case CardActionType.RollDiceForRelic:
                {
                    int rolls = (card.diceRollCount > 0) ? card.diceRollCount : 1;
                    yield return StartCoroutine(DiceManager.Instance.RollDiceForRelicRoutine(winner, rolls));
                    break;
                }

                case CardActionType.SendTargetToJail:
                {
                    PlayerController jailTarget = null;
                    yield return StartCoroutine(ChooseOpponent(winner, opponents,
                        "CẢNH SÁT ĐÂY!\nChọn 1 đối thủ để bỏ tù ở vòng sau:", p => jailTarget = p));

                    if (jailTarget != null)
                    {
                        jailTarget.SendToJail(1);
                        Notify($"[CẢNH SÁT] {winner.playerName} đã bỏ tù {jailTarget.playerName} ở vòng sau!");
                    }
                    break;
                }

                case CardActionType.PenaltyCoinsPaidPlusExtra:
                {
                    PlayerController penaltyTarget = null;
                    int penalty = auctionPrice + 1;
                    yield return StartCoroutine(ChooseOpponent(winner, opponents,
                        $"MÃI LÀ BẠN \"TỐT\"\nChọn 1 đối thủ để trừ {penalty} xu:", p => penaltyTarget = p));

                    if (penaltyTarget != null)
                    {
                        int taken = penaltyTarget.PayOrDrain(penalty);
                        Notify($"[MÃI LÀ BẠN TỐT] {winner.playerName} đã trừ {taken}/{penalty} xu của {penaltyTarget.playerName}!");
                    }
                    break;
                }

                case CardActionType.GainCoinsEqualDiceRoll:
                {
                    int rollCoins = 0;
                    yield return PromptRoll(winner, "Liều ăn nhiều", v => rollCoins = v);
                    winner.AddCoins(rollCoins);
                    Notify($"[LIỀU ĂN NHIỀU] {winner.playerName} đổ xúc xắc được {rollCoins} → nhận +{rollCoins} xu!");
                    break;
                }

                case CardActionType.AddIncomeBuff:
                {
                    winner.AddIncomeBuff(card.paramInt1, card.paramInt2);
                    Notify($"[BUFF THU NHẬP] {winner.playerName} nhận +{card.paramInt1} xu/vòng trong {card.paramInt2} vòng!");
                    break;
                }

                case CardActionType.DrawExtraCardExclusive:
                {
                    // Rut IM LANG: chinh the Cho Den van dang nam giua san va dang duoc giai.
                    // Ban su kien rut bai ra thi la bai phu se giat cho cua no tren CardRoot.
                    var extraCard = DeckManager.Instance.DrawCard(announce: false);
                    if (extraCard != null)
                    {
                        if (extraCard.cardType == CardType.Minigame)
                        {
                            // The Minigame khong co gia san va khong the mua rieng -> ca ban cung choi.
                            Notify($"[CHỢ ĐEN] {winner.playerName} rút phải thẻ Minigame '{extraCard.cardName}' → cả bàn cùng chơi!");
                            bool minigameDone = false;
                            MinigameManager.Instance.ExecuteMinigame(extraCard, TurnManager.Instance.Players, () => minigameDone = true);
                            yield return new WaitUntil(() => minigameDone);
                        }
                        else
                        {
                            Notify($"[CHỢ ĐEN] {winner.playerName} rút được: {extraCard.cardName} (giá sàn {extraCard.basePrice} xu).");

                            // "Chi ban duoc QUYEN mua" — la mot cai quyen, khong phai nghia vu.
                            // Phai hoi, khong duoc tu tru tien roi kich hoat.
                            bool wantsToBuy = false;
                            yield return StartCoroutine(UI.CardOfferPrompt.Ask(
                                winner, extraCard, extraCard.basePrice, r => wantsToBuy = r));

                            if (!wantsToBuy)
                            {
                                Notify($"[CHỢ ĐEN] {winner.playerName} bỏ qua thẻ {extraCard.cardName}.");
                            }
                            else if (winner.TrySpendCoins(extraCard.basePrice))
                            {
                                yield return StartCoroutine(ResolveCardRoutine(winner, extraCard, extraCard.basePrice, null));
                            }
                            else
                            {
                                Notify($"[CHỢ ĐEN] {winner.playerName} không đủ {extraCard.basePrice} xu để mua thẻ!");
                            }
                        }

                        // Luon tra the ve discard pile, neu khong the se bien mat vinh vien khoi bo bai.
                        // Cung im lang: su kien bo the se tat luon phan phong to cua the Cho den.
                        DeckManager.Instance.Discard(extraCard, announce: false);
                    }
                    else
                    {
                        // Chỉ xảy ra khi chồng bài kịch bản của màn hướng dẫn đã hết — ván thường
                        // luôn xáo lại chồng bỏ nên không bao giờ rút ra null ở đây.
                        Notify($"[CHỢ ĐEN] Chồng bài đã hết — {winner.playerName} không rút được thẻ nào.");
                    }
                    break;
                }

                case CardActionType.DestroyTargetRelicByDice:
                {
                    PlayerController destTarget = null;
                    yield return StartCoroutine(ChooseOpponent(winner, opponents,
                        "PHÁ KÉT!\nChọn đối thủ để phá két (sau đó đổ xúc xắc):", p => destTarget = p));

                    if (destTarget != null)
                    {
                        int destRoll = 0;
                        yield return PromptRoll(winner, "Phá két", v => destRoll = v);
                        bool removed = destTarget.RemoveRelic(destRoll);
                        Notify(removed
                            ? $"[PHÁ KÉT] {winner.playerName} đổ được {destRoll} → đã huỷ Bảo Vật #{destRoll} của {destTarget.playerName}!"
                            : $"[PHÁ KÉT] {winner.playerName} đổ được {destRoll} → {destTarget.playerName} không có Bảo Vật #{destRoll}.");
                    }
                    break;
                }

                case CardActionType.StealTargetRelicByDice:
                {
                    PlayerController stealTarget = null;
                    yield return StartCoroutine(ChooseOpponent(winner, opponents,
                        "CƯỚP KHO BẠC!\nChọn đối thủ để cướp (sau đó đổ xúc xắc):", p => stealTarget = p));

                    if (stealTarget != null)
                    {
                        int stealRoll = 0;
                        yield return PromptRoll(winner, "Cướp kho bạc", v => stealRoll = v);
                        if (stealTarget.HasRelic(stealRoll))
                        {
                            // Báo trước để tượng mang nguyên mô hình sang tay người cướp.
                            Player3DStation.PrepareRelicTransfer(stealTarget.playerId, stealRoll);
                            stealTarget.RemoveRelic(stealRoll);
                            winner.AddRelic(stealRoll);
                            Notify($"[CƯỚP KHO BẠC] {winner.playerName} đổ được {stealRoll} → cướp thành công Bảo Vật #{stealRoll} từ {stealTarget.playerName}!");
                        }
                        else
                        {
                            Notify($"[CƯỚP KHO BẠC] {winner.playerName} đổ được {stealRoll} → {stealTarget.playerName} không có Bảo Vật #{stealRoll}.");
                        }
                    }
                    break;
                }

                case CardActionType.CapitalRaise:
                {
                    int totalRaised = 0;
                    foreach (var opp in opponents)
                    {
                        totalRaised += opp.PayOrDrain(1);
                    }
                    winner.AddCoins(totalRaised + 2);
                    Notify($"[GỌI VỐN] {winner.playerName} thu được +{totalRaised} xu từ đối thủ và +2 xu từ ngân hàng!");
                    break;
                }

                case CardActionType.DestroyTargetRelicAny:
                {
                    PlayerController pickTarget = null;
                    yield return StartCoroutine(ChooseOpponent(winner, opponents,
                        "HUỶ GIAO DỊCH!\nChọn đối thủ bị huỷ bảo vật:", p => pickTarget = p));

                    if (pickTarget != null)
                    {
                        var ownedRelics = pickTarget.GetOwnedRelics();
                        if (ownedRelics.Count == 0)
                        {
                            Notify($"[HUỶ GIAO DỊCH] {pickTarget.playerName} chưa có bảo vật nào để huỷ!");
                        }
                        else
                        {
                            int relicToDestroy = -1;
                            yield return StartCoroutine(ChooseRelicNumber(winner, pickTarget, ownedRelics, true,
                                $"Chọn 1 bảo vật của {pickTarget.playerName} để huỷ", n => relicToDestroy = n));

                            if (relicToDestroy > 0 && pickTarget.RemoveRelic(relicToDestroy))
                            {
                                Notify($"[HUỶ GIAO DỊCH] {winner.playerName} đã huỷ Bảo Vật #{relicToDestroy} của {pickTarget.playerName}!");
                            }
                        }
                    }
                    break;
                }

                case CardActionType.FreezeIncomeNextRound:
                {
                    if (card.targetType == EffectTargetType.SingleOpponent)
                    {
                        PlayerController freezeTarget = null;
                        yield return StartCoroutine(ChooseOpponent(winner, opponents,
                            "ĐÓNG BĂNG TÀI KHOẢN!\nChọn đối thủ bị chặn phát tiền vòng sau:", p => freezeTarget = p));

                        if (freezeTarget != null)
                        {
                            freezeTarget.SetIncomeFrozen(true);
                            Notify($"[ĐÓNG BĂNG] {freezeTarget.playerName} bị đóng băng tài khoản ở vòng sau!");
                        }
                    }
                    else
                    {
                        foreach (var opp in opponents)
                        {
                            opp.SetIncomeFrozen(true);
                        }
                        Notify($"[BÙNG LƯƠNG] Tất cả đối thủ sẽ không được phát tiền ở vòng sau!");
                    }
                    break;
                }

                case CardActionType.CoinFlipFortune:
                {
                    CoinSide flip = CoinSide.Heads;
                    yield return PromptFlip(winner, "Vận mệnh", v => flip = v);
                    if (flip == CoinSide.Heads)
                    {
                        int stolen = 0;
                        foreach (var opp in opponents)
                        {
                            stolen += opp.PayOrDrain(3);
                        }
                        winner.AddCoins(stolen);
                        Notify($"[VẬN MỆNH] Tung xu ra SẤP! {winner.playerName} cướp được tổng cộng +{stolen} xu từ tất cả đối thủ!");
                    }
                    else
                    {
                        winner.SendToJail(1);
                        Notify($"[VẬN MỆNH] Tung xu ra NGỬA! {winner.playerName} phải đi tù ở vòng sau!");
                    }
                    break;
                }

                case CardActionType.InvestCard:
                {
                    int investRolls = Mathf.Max(1, auctionPrice);
                    Notify($"[ĐẦU TƯ] {winner.playerName} đầu tư {auctionPrice} xu → nhận {investRolls} lượt tung xúc xắc!");
                    yield return StartCoroutine(DiceManager.Instance.RollDiceForRelicRoutine(winner, investRolls));
                    break;
                }

                case CardActionType.SendSelfToJail:
                {
                    winner.SendToJail(1);
                    Notify($"[NGHỈ DƯỠNG] {winner.playerName} tự đi 'nghỉ dưỡng' trong tù ở vòng sau!");
                    break;
                }

                case CardActionType.DistributeCoinsToAll:
                {
                    int allCoins = winner.Coins;
                    winner.SetCoins(0);
                    if (opponents.Count > 0 && allCoins > 0)
                    {
                        int share = allCoins / opponents.Count;
                        int rem = allCoins % opponents.Count;
                        foreach (var opp in opponents) opp.AddCoins(share);
                        if (rem > 0) opponents[0].AddCoins(rem);
                        Notify($"[TỪ THIỆN] {winner.playerName} chia đều toàn bộ {allCoins} xu cho mọi người!");
                    }
                    break;
                }

                case CardActionType.StealCoinsFromAll:
                {
                    int perPlayer = (card.paramInt1 > 0) ? card.paramInt1 : 2;
                    int stolenDonations = 0;
                    foreach (var opp in opponents)
                    {
                        stolenDonations += opp.PayOrDrain(perPlayer);
                    }
                    winner.AddCoins(stolenDonations);
                    Notify($"[ỦNG HỘ] {winner.playerName} nhận được +{stolenDonations} xu từ mọi người!");
                    break;
                }

                case CardActionType.SelfDestroyRelicByDice:
                {
                    int selfRoll = 0;
                    yield return PromptRoll(winner, "Cong tac tu huy", v => selfRoll = v);
                    bool selfRemoved = winner.RemoveRelic(selfRoll);
                    Notify(selfRemoved
                        ? $"[Tu Huy] Do trung {selfRoll} -> {winner.playerName} tu huy Bao Vat #{selfRoll} cua minh!"
                        : $"[Tu Huy] Do trung {selfRoll} -> May man {winner.playerName} khong co Bao Vat #{selfRoll}.");
                    break;
                }

                case CardActionType.ChooseAnyRelic:
                {
                    var missing = winner.GetMissingRelics();
                    if (missing.Count > 0)
                    {
                        int pickedRelic = -1;
                        yield return StartCoroutine(ChooseRelicNumber(winner, winner, missing, false,
                            "Chọn 1 bảo vật chưa có để nhận ngay", n => pickedRelic = n));

                        if (pickedRelic > 0)
                        {
                            winner.AddRelic(pickedRelic);
                            Notify($"[MAY GẶP BẢO VẬT] {winner.playerName} nhận ngay Bảo Vật #{pickedRelic}!");
                        }
                    }
                    else
                    {
                        Notify($"[MAY GẶP BẢO VẬT] {winner.playerName} đã có đủ 6 bảo vật!");
                    }
                    break;
                }

                case CardActionType.TransferAuctionCostToTarget:
                {
                    PlayerController debtTarget = null;
                    yield return StartCoroutine(ChooseOpponent(winner, opponents,
                        $"GÁN NỢ!\nChọn đối thủ phải trả {auctionPrice} xu thay bạn:", p => debtTarget = p));

                    if (debtTarget != null)
                    {
                        // Chi hoan lai dung so xu thuc su lay duoc, tranh tao xu tu hu khong.
                        int taken = debtTarget.PayOrDrain(auctionPrice);
                        winner.AddCoins(taken);
                        Notify(taken >= auctionPrice
                            ? $"[Gan No] {winner.playerName} ep {debtTarget.playerName} tra {taken} xu thay minh!"
                            : $"[Gan No] {debtTarget.playerName} chi tra duoc {taken}/{auctionPrice} xu cho {winner.playerName}!");
                    }
                    break;
                }

                case CardActionType.GainCoinsFromBank:
                {
                    int bankCoins = card.paramInt1 > 0 ? card.paramInt1 : 10;
                    winner.AddCoins(bankCoins);
                    Notify($"[MƯA TIỀN] {winner.playerName} nhận ngay +{bankCoins} xu từ ngân hàng!");
                    break;
                }

                case CardActionType.DestroyAllOpponentsRelic:
                {
                    foreach (var opp in opponents)
                    {
                        opp.RemoveRandomRelic(out _);
                    }
                    Notify($"[THAO TÚNG THỊ TRƯỜNG] Mỗi đối thủ đều bị huỷ 1 bảo vật!");
                    break;
                }
            }

            yield return new WaitForSeconds(0.5f);
            onComplete?.Invoke();
        }

        // ============================================================
        //  CHON MUC TIEU (GamePhase.TargetSelection)
        // ============================================================

        /// <summary>
        /// Để người chơi thật chọn 1 đối thủ. Bot (hoặc khi chưa gắn TargetSelectionUI vào scene)
        /// sẽ tự động chọn theo GetDefaultTarget.
        /// </summary>
        private IEnumerator ChooseOpponent(PlayerController chooser, List<PlayerController> opponents,
            string prompt, Action<PlayerController> result)
        {
            if (opponents == null || opponents.Count == 0)
            {
                result?.Invoke(null);
                yield break;
            }

            if (chooser == null || chooser.isAI || TargetSelectionUI.Instance == null)
            {
                result?.Invoke(GetDefaultTarget(opponents));
                yield break;
            }

            // Câu hỏi có dạng "TÊN THẺ!\nYêu cầu" — dòng đầu là tiêu đề lớn, phần sau là câu yêu cầu.
            int nl = prompt.IndexOf('\n');
            string title = nl >= 0 ? prompt.Substring(0, nl) : prompt;
            string request = nl >= 0 ? prompt.Substring(nl + 1) : string.Empty;

            int picked = -1;
            GameManager.Instance?.SetPhase(GamePhase.TargetSelection);
            yield return StartCoroutine(TargetSelectionUI.Instance.RequestPlayer(title, request, opponents, i => picked = i));
            GameManager.Instance?.SetPhase(GamePhase.CardResolution);

            result?.Invoke((picked >= 0 && picked < opponents.Count) ? opponents[picked] : GetDefaultTarget(opponents));
        }

        /// <summary>
        /// Để người chơi thật chọn 1 số bảo vật trong danh sách cho trước bằng cách bấm thẳng lên khay của
        /// <paramref name="trayOwner"/> (TraySelectView): Máy gắp bảo vật thì khay mình, Huỷ giao dịch thì khay
        /// đối thủ (destroy = true, ô tô đỏ). Bot chọn ngẫu nhiên. Trả về số bảo vật 1-6, hoặc -1 nếu danh sách rỗng.
        /// </summary>
        private IEnumerator ChooseRelicNumber(PlayerController chooser, PlayerController trayOwner, List<int> relicNumbers,
            bool destroy, string hint, Action<int> result)
        {
            if (relicNumbers == null || relicNumbers.Count == 0)
            {
                result?.Invoke(-1);
                yield break;
            }

            if (chooser == null || chooser.isAI)
            {
                result?.Invoke(relicNumbers[UnityEngine.Random.Range(0, relicNumbers.Count)]);
                yield break;
            }

            if (TraySelectView.Instance == null)
            {
                Debug.LogError("[CardResolver] Khong co TraySelectView trong scene — chay Coinpybara ▸ Dung Canvas UI. " +
                               "Lan nay chon thay nguoi choi.");
                result?.Invoke(relicNumbers[UnityEngine.Random.Range(0, relicNumbers.Count)]);
                yield break;
            }

            int picked = -1;
            GameManager.Instance?.SetPhase(GamePhase.TargetSelection);
            yield return StartCoroutine(TraySelectView.Instance.RequestRelic(trayOwner, relicNumbers, destroy, hint, n => picked = n));
            GameManager.Instance?.SetPhase(GamePhase.CardResolution);

            result?.Invoke(relicNumbers.Contains(picked) ? picked : relicNumbers[0]);
        }

        private PlayerController GetDefaultTarget(List<PlayerController> opponents)
        {
            if (opponents == null || opponents.Count == 0) return null;
            return opponents.OrderByDescending(p => p.RelicCount).ThenByDescending(p => p.Coins).FirstOrDefault();
        }

        private void Notify(string message)
        {
            Debug.Log($"[CardEffect] {message}");
            OnEffectMessage?.Invoke(message);
        }
    }
}
