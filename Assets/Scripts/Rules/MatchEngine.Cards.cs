using System.Collections.Generic;
using Coinpybara.Enums;

namespace Coinpybara.Rules
{
    /// <summary>Giải hiệu ứng thẻ sau khi đấu giá xong (CardResolver cũ).</summary>
    public sealed partial class MatchEngine
    {
        private IEnumerable<Pending> Resolve(PlayerState w, CardDef card, int price, bool nested)
        {
            Emit(new ResolveStarted { player = w.id, cardId = card.id, price = price, nested = nested });
            var opponents = State.Opponents(w);

            switch (card.action)
            {
                case CardActionType.RollDiceForRelic:
                    foreach (var x in RelicRolls(w, card.diceRolls > 0 ? card.diceRolls : 1)) yield return x;
                    break;

                case CardActionType.SendTargetToJail:
                {
                    PlayerState t = null;
                    foreach (var x in ChooseOpponent(w, opponents, card.action, 0, r => t = r)) yield return x;
                    if (t != null)
                    {
                        SendToJail(t);
                        Note(NoticeCode.Police, w, t);
                    }
                    break;
                }

                case CardActionType.PenaltyCoinsPaidPlusExtra:
                {
                    int penalty = price + 1;
                    PlayerState t = null;
                    foreach (var x in ChooseOpponent(w, opponents, card.action, penalty, r => t = r)) yield return x;
                    if (t != null)
                    {
                        int taken = Drain(t, penalty);
                        Note(NoticeCode.Penalty, w, t, taken, penalty);
                    }
                    break;
                }

                case CardActionType.GainCoinsEqualDiceRoll:
                {
                    int v = 0;
                    foreach (var x in RollFor(w, "Liều ăn nhiều", r => v = r)) yield return x;
                    Gain(w, v);
                    Note(NoticeCode.GainDice, w, a: v);
                    break;
                }

                case CardActionType.AddIncomeBuff:
                    AddBuff(w, card.param1, card.param2);
                    Note(NoticeCode.IncomeBuff, w, a: card.param1, b: card.param2);
                    break;

                case CardActionType.DrawExtraCardExclusive:
                    foreach (var x in BlackMarket(w)) yield return x;
                    break;

                case CardActionType.DestroyTargetRelicByDice:
                {
                    PlayerState t = null;
                    foreach (var x in ChooseOpponent(w, opponents, card.action, 0, r => t = r)) yield return x;
                    if (t != null)
                    {
                        int v = 0;
                        foreach (var x in RollFor(w, "Phá két", r => v = r)) yield return x;
                        bool removed = RemoveRelic(t, v);
                        Note(removed ? NoticeCode.SafeBreakHit : NoticeCode.SafeBreakMiss, w, t, v);
                    }
                    break;
                }

                case CardActionType.StealTargetRelicByDice:
                {
                    PlayerState t = null;
                    foreach (var x in ChooseOpponent(w, opponents, card.action, 0, r => t = r)) yield return x;
                    if (t != null)
                    {
                        int v = 0;
                        foreach (var x in RollFor(w, "Cướp kho bạc", r => v = r)) yield return x;
                        if (t.HasRelic(v))
                        {
                            Emit(new RelicStolen { from = t.id, to = w.id, relic = v });
                            RemoveRelic(t, v);
                            AddRelic(w, v);
                            Note(NoticeCode.StealHit, w, t, v);
                        }
                        else Note(NoticeCode.StealMiss, w, t, v);
                    }
                    break;
                }

                case CardActionType.CapitalRaise:
                {
                    int total = 0;
                    foreach (var o in opponents) total += Drain(o, 1);
                    Gain(w, total + 2);
                    Note(NoticeCode.CapitalRaise, w, a: total);
                    break;
                }

                case CardActionType.DestroyTargetRelicAny:
                {
                    PlayerState t = null;
                    foreach (var x in ChooseOpponent(w, opponents, card.action, 0, r => t = r)) yield return x;
                    if (t != null)
                    {
                        var owned = t.OwnedRelics();
                        if (owned.Count == 0) Note(NoticeCode.CancelDealNone, target: t);
                        else
                        {
                            int n = -1;
                            foreach (var x in ChooseRelic(w, t, owned, true, r => n = r)) yield return x;
                            if (n > 0 && RemoveRelic(t, n)) Note(NoticeCode.CancelDealDone, w, t, n);
                        }
                    }
                    break;
                }

                case CardActionType.FreezeIncomeNextRound:
                    if (card.target == EffectTargetType.SingleOpponent)
                    {
                        PlayerState t = null;
                        foreach (var x in ChooseOpponent(w, opponents, card.action, 0, r => t = r)) yield return x;
                        if (t != null)
                        {
                            SetFrozen(t);
                            Note(NoticeCode.FreezeOne, target: t);
                        }
                    }
                    else
                    {
                        foreach (var o in opponents) SetFrozen(o);
                        Note(NoticeCode.FreezeAll);
                    }
                    break;

                case CardActionType.CoinFlipFortune:
                {
                    var side = CoinSide.Heads;
                    foreach (var x in FlipFor(w, "Vận mệnh", r => side = r)) yield return x;
                    if (side == CoinSide.Heads)
                    {
                        int stolen = 0;
                        foreach (var o in opponents) stolen += Drain(o, 3);
                        Gain(w, stolen);
                        Note(NoticeCode.FortuneHeads, w, a: stolen);
                    }
                    else
                    {
                        SendToJail(w);
                        Note(NoticeCode.FortuneTails, w);
                    }
                    break;
                }

                case CardActionType.InvestCard:
                {
                    int rolls = price < 1 ? 1 : price;
                    Note(NoticeCode.Invest, w, a: price, b: rolls);
                    foreach (var x in RelicRolls(w, rolls)) yield return x;
                    break;
                }

                case CardActionType.SendSelfToJail:
                    SendToJail(w);
                    Note(NoticeCode.SelfJail, w);
                    break;

                case CardActionType.DistributeCoinsToAll:
                {
                    int all = w.coins;
                    SetCoins(w, 0);
                    if (opponents.Count > 0 && all > 0)
                    {
                        int share = all / opponents.Count;
                        int rem = all % opponents.Count;
                        foreach (var o in opponents) Gain(o, share);
                        if (rem > 0) Gain(opponents[0], rem);
                        Note(NoticeCode.Charity, w, a: all);
                    }
                    break;
                }

                case CardActionType.StealCoinsFromAll:
                {
                    int per = card.param1 > 0 ? card.param1 : 2;
                    int total = 0;
                    foreach (var o in opponents) total += Drain(o, per);
                    Gain(w, total);
                    Note(NoticeCode.Donation, w, a: total);
                    break;
                }

                case CardActionType.SelfDestroyRelicByDice:
                {
                    int v = 0;
                    foreach (var x in RollFor(w, "Cong tac tu huy", r => v = r)) yield return x;
                    bool removed = RemoveRelic(w, v);
                    Note(removed ? NoticeCode.SelfDestructHit : NoticeCode.SelfDestructMiss, w, a: v);
                    break;
                }

                case CardActionType.ChooseAnyRelic:
                {
                    var missing = w.MissingRelics();
                    if (missing.Count > 0)
                    {
                        int n = -1;
                        foreach (var x in ChooseRelic(w, w, missing, false, r => n = r)) yield return x;
                        if (n > 0)
                        {
                            AddRelic(w, n);
                            Note(NoticeCode.ClawHit, w, a: n);
                        }
                    }
                    else Note(NoticeCode.ClawFull, w);
                    break;
                }

                case CardActionType.TransferAuctionCostToTarget:
                {
                    PlayerState t = null;
                    foreach (var x in ChooseOpponent(w, opponents, card.action, price, r => t = r)) yield return x;
                    if (t != null)
                    {
                        // Chỉ hoàn lại đúng số xu thực sự lấy được.
                        int taken = Drain(t, price);
                        Gain(w, taken);
                        Note(taken >= price ? NoticeCode.DebtFull : NoticeCode.DebtPartial, w, t, taken, price);
                    }
                    break;
                }

                case CardActionType.GainCoinsFromBank:
                {
                    int n = card.param1 > 0 ? card.param1 : 10;
                    Gain(w, n);
                    Note(NoticeCode.MoneyRain, w, a: n);
                    break;
                }

                case CardActionType.DestroyAllOpponentsRelic:
                    foreach (var o in opponents) RemoveRandomRelic(o);
                    Note(NoticeCode.Manipulate);
                    break;
            }

            Beat(0.5f);
            Emit(new ResolveFinished { player = w.id, cardId = card.id, nested = nested });
        }

        /// <summary>
        /// Chợ đen: bốc im lặng 1 lá. Minigame thì cả bàn chơi; lá khác thì chỉ người mua được QUYỀN mua theo
        /// giá sàn (hỏi, không tự trừ tiền). Lá bốc thêm luôn trả về chồng bỏ (im lặng).
        /// </summary>
        private IEnumerable<Pending> BlackMarket(PlayerState w)
        {
            string id = Draw(announce: false);
            if (id == null)
            {
                Note(NoticeCode.BlackMarketEmpty, w);
                yield break;
            }

            var extra = CardCatalog.Get(id);
            if (extra.type == CardType.Minigame)
            {
                Note(NoticeCode.BlackMarketMinigame, w, cardId: id);
                foreach (var x in Minigame(extra)) yield return x;
            }
            else
            {
                Note(NoticeCode.BlackMarketDrew, w, a: extra.basePrice, cardId: id);
                yield return new Pending { kind = PendingKind.OfferBuy, player = w.id, cardId = id, price = extra.basePrice };
                bool buy = input.buy;
                Emit(new OfferAnswered { player = w.id, cardId = id, buy = buy });

                if (!buy) Note(NoticeCode.BlackMarketSkip, w, cardId: id);
                else if (Spend(w, extra.basePrice))
                    foreach (var x in Resolve(w, extra, extra.basePrice, nested: true)) yield return x;
                else Note(NoticeCode.BlackMarketBroke, w, a: extra.basePrice, cardId: id);
            }
            Discard(id, silent: true);
        }

        private IEnumerable<Pending> ChooseOpponent(PlayerState chooser, List<PlayerState> opponents,
            CardActionType action, int amount, System.Action<PlayerState> result)
        {
            if (opponents.Count == 0) { result(null); yield break; }
            yield return new Pending
            {
                kind = PendingKind.ChooseOpponent, player = chooser.id, options = Ids(opponents), action = action, amount = amount,
            };
            result(State.Player(input.target));
        }

        private IEnumerable<Pending> ChooseRelic(PlayerState chooser, PlayerState trayOwner, List<int> relics, bool destroy,
            System.Action<int> result)
        {
            if (relics.Count == 0) { result(-1); yield break; }
            yield return new Pending
            {
                kind = PendingKind.ChooseRelic, player = chooser.id, options = relics.ToArray(),
                trayOwner = trayOwner.id, destroy = destroy,
            };
            result(input.relic);
        }
    }
}
