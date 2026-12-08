// Bản TypeScript của Assets/Scripts/Rules/MatchEngine.cs + MatchEngine.Cards.cs + MatchEngine.Minigames.cs.
//
// DỊCH TỪNG DÒNG TỪ C#, giữ nguyên tên hàm, thứ tự bốc số ngẫu nhiên và thứ tự sự kiện. Sửa luật ở bên nào
// thì sửa đúng chỗ đó ở bên kia, sinh lại ván mẫu (Tools/RulesGolden/run.ps1 golden) rồi chạy `npm test`.
//
// Khác biệt cú pháp duy nhất: C# trả kết quả của một bước có chờ (IEnumerable<Pending>) qua callback
// (`r => t = r`); ở đây generator TRẢ VỀ kết quả (`const t = yield* this.chooseOpponent(...)`). Thứ tự xảy ra y hệt:
// callback C# được gọi đúng chỗ generator TS return.
import { CardCatalog, CardDef } from './cardCatalog';
import { CardActionType, CoinSide } from './enums';
import { MatchEvent, NoticeCode } from './matchEvents';
import { Command, Pending } from './matchIO';
import { AuctionState, IncomeBuffState, MatchConfig, MatchState, PlayerState, RelicPair } from './matchState';
import { dealPairs, pairOf, partnerOf } from './pairs';
import { Rng } from './rng';

type Flow<T = void> = Generator<Pending, T, void>;

/**
 * Lõi luật của một ván. Tạo bằng MatchConfig, gọi start(): lõi chạy tới chỗ đầu tiên cần ai đó quyết định rồi
 * dừng (pending). Bên ngoài lấy sự kiện (takeEvents), rồi gửi lệnh (submit) — lõi chạy tiếp tới chỗ dừng kế.
 * Không có đồng hồ, không có hoạt ảnh: hết giờ đặt giá là bên ngoài gửi Pass(timeout).
 */
export class MatchEngine {
  readonly State = new MatchState();
  readonly Config: MatchConfig;
  private pendingValue: Pending | null = null;

  private readonly log: Command[] = [];
  private outbox: MatchEvent[] = [];
  private readonly rng: Rng;
  private readonly scriptedDice: number[] = [];
  private readonly scriptedCoins: CoinSide[] = [];
  private readonly skipSeats = new Set<number>();
  private readonly flow: Flow;
  private input: Command = Command.none();
  /** Cặp vừa đủ, chờ phát sau sự kiện nhận bảo vật của bước hiện tại (firePairs). */
  private pairQueue: { p: PlayerState; pair: RelicPair }[] = [];

  constructor(config: MatchConfig) {
    this.Config = config;
    this.rng = new Rng(config.seed);

    for (const seat of config.seats) {
      const p = new PlayerState();
      p.id = seat;
      p.coins = config.startCoins;
      if (config.startRelics != null)
        for (const r of config.startRelics)
          if (r >= 1 && r <= 6) p.relics[r - 1] = true;
      // Bảo vật có sẵn đầu ván không kích hoạt cặp (chỉ Hướng dẫn có, mà Hướng dẫn tắt cơ chế).
      if (config.pairs != null) p.pairs.push(...dealPairs(config.seed, seat));
      this.State.players.push(p);
    }
    if (config.scriptedDice != null)
      for (const v of config.scriptedDice) this.scriptedDice.push(v < 1 ? 1 : v > 6 ? 6 : v);
    if (config.scriptedCoins != null)
      for (const s of config.scriptedCoins) this.scriptedCoins.push(s);
    if (config.skipTurnSeats != null)
      for (const s of config.skipTurnSeats) this.skipSeats.add(s);

    this.flow = this.Flow();
  }

  get Pending(): Pending | null {
    return this.pendingValue;
  }

  /** Mọi lệnh đã nhận, theo thứ tự. */
  get Log(): readonly Command[] {
    return this.log;
  }

  /** Bắt đầu ván: chạy tới chỗ dừng đầu tiên. */
  start(): void {
    if (this.pendingValue != null) return;
    this.advance();
  }

  /** Lấy hết sự kiện đang chờ (theo thứ tự xảy ra) và xoá khỏi hàng. */
  takeEvents(): MatchEvent[] {
    const l = this.outbox;
    this.outbox = [];
    return l;
  }

  /**
   * Gửi một lệnh. Sai người, sai loại, hoặc không hợp lệ thì bị từ chối: trả { ok: false, error },
   * lõi đứng nguyên chỗ cũ, không sinh sự kiện.
   */
  submit(c: Command): { ok: true; error: null } | { ok: false; error: string } {
    const error = this.validate(c);
    if (error != null) return { ok: false, error };
    this.log.push(c);
    this.input = c;
    this.advance();
    return { ok: true, error: null };
  }

  private advance(): void {
    const r = this.flow.next();
    this.pendingValue = r.done ? new Pending('Halted') : r.value;
  }

  private validate(c: Command): string | null {
    const p = this.pendingValue;
    if (p == null) return 'Ván chưa bắt đầu (chưa gọi Start).';
    if (p.isOver) return 'Ván đã kết thúc.';
    if (c.player !== p.player) return `Chưa tới lượt ghế ${c.player} (đang chờ ghế ${p.player}).`;

    switch (p.kind) {
      case 'Bid':
        if (c.kind === 'Pass') return null;
        if (c.kind !== 'Bid') return 'Đang chờ Đặt giá / Bỏ cuộc.';
        if (c.amount < p.minBid) return `Giá ${c.amount} thấp hơn mức tối thiểu ${p.minBid}.`;
        if (this.State.player(c.player)!.coins < c.amount) return `Không đủ xu để đặt ${c.amount}.`;
        return null;
      case 'Roll':
        return c.kind === 'Roll' ? null : 'Đang chờ tung xúc xắc.';
      case 'Flip':
        return c.kind === 'Flip' ? null : 'Đang chờ tung đồng xu.';
      case 'ChooseOpponent':
        if (c.kind !== 'ChooseOpponent') return 'Đang chờ chọn đối thủ.';
        return contains(p.options, c.target) ? null : `Ghế ${c.target} không nằm trong danh sách chọn.`;
      case 'ChooseRelic':
        if (c.kind !== 'ChooseRelic') return 'Đang chờ chọn bảo vật.';
        return contains(p.options, c.relic) ? null : `Bảo vật ${c.relic} không nằm trong danh sách chọn.`;
      case 'OfferBuy':
        return c.kind === 'OfferBuy' ? null : 'Đang chờ trả lời Chợ đen.';
    }
    return 'Lệnh không hợp lệ.';
  }

  private emit(e: MatchEvent): void {
    this.outbox.push(e);
  }

  private beat(seconds: number): void {
    this.emit({ type: 'Beat', seconds });
  }

  private note(code: NoticeCode, o: { actor?: PlayerState | null; target?: PlayerState | null; a?: number; b?: number; cardId?: string | null } = {}): void {
    this.emit({
      type: 'Notice', code,
      actor: o.actor != null ? o.actor.id : -1,
      target: o.target != null ? o.target.id : -1,
      a: o.a ?? 0, b: o.b ?? 0, cardId: o.cardId ?? null,
    });
  }

  // ============================================================
  //  VÒNG + LƯỢT
  // ============================================================

  private *Flow(): Flow {
    const s = this.State;
    const pr = this.Config.pairs;
    if (pr != null) {
      this.emit({
        type: 'PairsDealt', resonanceCoins: pr.resonanceCoins, conflictCoins: pr.conflictCoins,
        pairs: s.players.flatMap(p => p.pairs.map(x => ({ player: p.id, kind: x.kind, a: x.a, b: x.b }))),
      });
    }
    if (this.Config.scriptedDeck != null) {
      s.scriptedDeck = true;
      for (const id of this.Config.scriptedDeck) s.drawPile.push(id);
      this.emit({ type: 'DeckScripted', top: s.top(), drawCount: s.drawPile.length });
    } else {
      s.drawPile.push(...CardCatalog.standardDeckIds());
      this.shuffle();
      this.emit({ type: 'DeckShuffled', initial: true, top: s.top(), drawCount: s.drawPile.length });
    }

    while (true) {
      s.round++;
      s.turnIndex = 0;
      // Báo vòng TRƯỚC rồi mới phát lương / ra tù / buff (user chốt 06/12/2026: biểu ngữ "VÒNG n" rồi xu bay vào khung).
      this.emit({ type: 'RoundStarted', round: s.round });
      for (const p of s.players) this.roundIncome(p);

      for (s.turnIndex = 0; s.turnIndex < s.players.length; s.turnIndex++) {
        const p = s.players[s.turnIndex];

        if (this.skipSeats.has(p.id)) { /* Hướng dẫn dắt tay: bot không rút bài */ }
        else if (p.inJail) this.emit({ type: 'TurnSkippedJail', player: p.id });
        else {
          const drew = yield* this.playTurn(p);
          if (!drew) {
            this.emit({ type: 'DrawFailed' });
            yield new Pending('Halted');
            return;
          }
          this.emit({ type: 'TurnEnded', player: p.id });

          // Bộ bài kịch bản hết: không xáo lại chồng bỏ như ván thường, màn tự kết thúc.
          if (s.scriptedDeck && s.drawPile.length === 0) {
            this.emit({ type: 'DeckExhausted' });
            yield new Pending('Halted');
            return;
          }
        }

        // Thắng = người đầu tiên (theo thứ tự lượt) đủ bảo vật, xét lúc sang lượt.
        for (const q of s.players) {
          if (!this.reachedGoal(q)) continue;
          s.winner = q.id;
          this.emit({ type: 'GameWon', player: q.id });
          yield new Pending('GameOver', { player: q.id });
          return;
        }
      }
    }
  }

  private reachedGoal(p: PlayerState): boolean {
    const w = this.Config.winRelics;
    const need = w < 1 ? 1 : w > 6 ? 6 : w;
    return p.relicCount >= need;
  }

  /** Trả false nếu không rút được lá nào. */
  private *playTurn(p: PlayerState): Flow<boolean> {
    this.emit({ type: 'TurnStarted', player: p.id, round: this.State.round });

    const cardId = this.draw(true);
    if (cardId == null) return false;
    const def = CardCatalog.get(cardId)!;

    if (def.type === 'Minigame') {
      yield* this.minigame(def);
    } else {
      const won = yield* this.auction(def, p);
      if (won != null) yield* this.resolve(won.winner, def, won.price, false);
    }
    this.discard(cardId, false);
    return true;
  }

  // ============================================================
  //  ĐẤU GIÁ
  // ============================================================

  private *auction(card: CardDef, starter: PlayerState): Flow<{ winner: PlayerState; price: number } | null> {
    const s = this.State;
    const a = new AuctionState();
    a.cardId = card.id;
    a.currentBid = card.type === 'Mystery' ? 1 : (card.basePrice < 1 ? 1 : card.basePrice);

    // Theo chiều kim đồng hồ từ người rút bài, bỏ người đang ở tù.
    let start = s.indexOf(starter.id);
    if (start < 0) start = 0;
    for (let i = 0; i < s.players.length; i++) {
      const q = s.players[(start + i) % s.players.length];
      if (!q.inJail) a.bidders.push(q.id);
    }
    s.auction = a;
    this.emit({ type: 'AuctionStarted', cardId: card.id, startBid: a.currentBid, firstBidder: a.current });

    if (a.bidders.length === 0) { this.cancel(); return null; }

    while (true) {
      const current = a.current;
      this.emit({ type: 'BidderTurn', player: current, currentBid: a.currentBid, minBid: a.minNextBid, highest: a.highest });
      yield new Pending('Bid', {
        player: current, currentBid: a.currentBid, minBid: a.minNextBid, highest: a.highest, cardId: card.id,
      });

      if (this.input.kind === 'Bid') {
        a.currentBid = this.input.amount;
        a.highest = current;
        a.anyBid = true;
        this.emit({ type: 'BidPlaced', player: current, amount: this.input.amount });

        if (a.bidders.length <= 1) return this.win();
        a.index = (a.index + 1) % a.bidders.length;
        if (a.current === a.highest && a.bidders.length === 1) return this.win();
      } else {
        this.emit({ type: 'Passed', player: current, timeout: this.input.timeout });
        a.bidders.splice(a.index, 1);

        if (a.anyBid && a.bidders.length <= 1) return this.win();
        if (a.bidders.length === 0) {
          if (a.highest >= 0) return this.win();
          this.cancel();
          return null;
        }
        if (a.index >= a.bidders.length) a.index = 0;
      }
    }
  }

  private win(): { winner: PlayerState; price: number } {
    const a = this.State.auction!;
    const winner = this.State.player(a.highest)!;
    this.spend(winner, a.currentBid);   // người thắng trả tiền vào ngân hàng
    this.State.auction = null;
    this.emit({ type: 'AuctionWon', player: winner.id, cardId: a.cardId!, price: a.currentBid });
    return { winner, price: a.currentBid };
  }

  private cancel(): void {
    const a = this.State.auction!;
    this.State.auction = null;
    this.emit({ type: 'AuctionCancelled', cardId: a.cardId! });
  }

  // ============================================================
  //  CHỒNG BÀI
  // ============================================================

  private shuffle(): void {
    const pile = this.State.drawPile;
    for (let i = pile.length - 1; i > 0; i--) {
      const j = this.rng.next(i + 1);
      const t = pile[i]; pile[i] = pile[j]; pile[j] = t;
    }
  }

  /** Rút lá trên cùng. Hết chồng rút thì xáo chồng bỏ lên (bộ kịch bản: hết là hết → null). */
  private draw(announce: boolean): string | null {
    const s = this.State;
    if (s.drawPile.length === 0) {
      if (s.scriptedDeck || s.discardPile.length === 0) return null;
      s.drawPile.push(...s.discardPile);
      s.discardPile.length = 0;
      this.shuffle();
      this.emit({ type: 'DeckShuffled', initial: false, top: s.top(), drawCount: s.drawPile.length });
    }

    const id = s.drawPile.shift()!;
    if (announce) this.emit({ type: 'CardDrawn', cardId: id, top: s.top(), drawCount: s.drawPile.length });
    else this.emit({ type: 'ExtraCardDrawn', cardId: id, top: s.top(), drawCount: s.drawPile.length });
    return id;
  }

  private discard(id: string | null, silent: boolean): void {
    if (id == null) return;
    this.State.discardPile.push(id);
    this.emit({ type: 'CardDiscarded', cardId: id, silent, top: this.State.top(), drawCount: this.State.drawPile.length });
  }

  // ============================================================
  //  XÚC XẮC / ĐỒNG XU
  // ============================================================

  private rollDie(): number {
    return this.scriptedDice.length > 0 ? this.scriptedDice.shift()! : 1 + this.rng.next(6);
  }

  private flipCoin(): CoinSide {
    return this.scriptedCoins.length > 0 ? this.scriptedCoins.shift()!
      : (this.rng.next(2) === 0 ? 'Heads' : 'Tails');
  }

  /** Mời tung một lần xúc xắc cho hiệu ứng (không phải tìm bảo vật). */
  private *rollFor(p: PlayerState, context: string): Flow<number> {
    yield new Pending('Roll', { player: p.id, purpose: 'Effect', context });
    const v = this.rollDie();
    this.emit({ type: 'DiceRolled', player: p.id, value: v, purpose: 'Effect', context });
    return v;
  }

  private *flipFor(p: PlayerState, context: string): Flow<CoinSide> {
    yield new Pending('Flip', { player: p.id, context });
    const r = this.flipCoin();
    this.emit({ type: 'CoinFlipped', player: p.id, side: r, context });
    return r;
  }

  /** Tung count lần tìm bảo vật: trúng số chưa có thì nhận, trùng thì hụt. */
  private *relicRolls(p: PlayerState, count: number): Flow {
    if (count <= 0) return;
    this.emit({ type: 'RelicRollsStarted', player: p.id, count });
    for (let i = 0; i < count; i++) {
      yield new Pending('Roll', { player: p.id, purpose: 'Relic', context: 'relic' });
      const v = this.rollDie();
      this.emit({ type: 'DiceRolled', player: p.id, value: v, purpose: 'Relic', context: 'relic' });
      const isNew = this.addRelic(p, v);
      this.emit({ type: 'RelicRollResult', player: p.id, value: v, isNew });
      this.firePairs();
      this.beat(0.9);
    }
    this.emit({ type: 'RelicRollsFinished', player: p.id });
    this.beat(0.5);
  }

  // ============================================================
  //  NGƯỜI CHƠI
  // ============================================================

  private coinsEvent(p: PlayerState, delta: number): void {
    this.emit({ type: 'CoinsChanged', player: p.id, total: p.coins, delta });
  }

  private gain(p: PlayerState, amount: number): void {
    if (amount <= 0) return;
    p.coins += amount;
    this.coinsEvent(p, amount);
  }

  /** Trả đủ hoặc không trả gì. */
  private spend(p: PlayerState, amount: number): boolean {
    if (amount < 0 || p.coins < amount) return false;
    p.coins -= amount;
    this.coinsEvent(p, -amount);
    return true;
  }

  /** Trừ xu, không đủ thì vét sạch. Trả số xu THỰC SỰ lấy được. */
  private drain(p: PlayerState, amount: number): number {
    if (amount <= 0) return 0;
    const taken = amount < p.coins ? amount : p.coins;
    if (taken <= 0) return 0;
    p.coins -= taken;
    this.coinsEvent(p, -taken);
    return taken;
  }

  private setCoins(p: PlayerState, value: number): void {
    const before = p.coins;
    p.coins = value < 0 ? 0 : value;
    this.coinsEvent(p, p.coins - before);
  }

  private addRelic(p: PlayerState, n: number): boolean {
    if (n < 1 || n > 6 || p.relics[n - 1]) return false;
    p.relics[n - 1] = true;
    this.emit({ type: 'RelicChanged', player: p.id, relic: n, gained: true });
    // Vừa đủ một cặp (kể cả gom lại sau khi mất) → kích hoạt; phát sau sự kiện nhận bảo vật của bước này (firePairs).
    const pair = pairOf(p.pairs, n);
    if (pair != null && p.hasRelic(partnerOf(pair, n))) this.pairQueue.push({ p, pair });
    return true;
  }

  /** Phát + áp các cặp vừa đủ: PairTriggered trước, rồi CoinsChanged / StatusChanged. */
  private firePairs(): void {
    const q = this.pairQueue;
    this.pairQueue = [];
    const rules = this.Config.pairs;
    if (rules == null) return;
    for (const { p, pair } of q) {
      const at = { player: p.id, kind: pair.kind, a: pair.a, b: pair.b };
      switch (pair.kind) {
        case 'Resonance':
          this.emit({ type: 'PairTriggered', ...at, coins: rules.resonanceCoins > 0 ? rules.resonanceCoins : 0 });
          this.gain(p, rules.resonanceCoins);
          break;
        case 'ConflictCoins': {
          const taken = Math.min(Math.max(rules.conflictCoins, 0), p.coins);
          this.emit({ type: 'PairTriggered', ...at, coins: taken > 0 ? -taken : 0 });   // không ra -0
          this.drain(p, rules.conflictCoins);
          break;
        }
        case 'ConflictJail':
          // Đã có án vòng sau thì không cộng thêm (sendToJail lấy án nặng hơn) — bảng tin vẫn ghi câu thường (user chốt 06/12/2026).
          this.emit({ type: 'PairTriggered', ...at, coins: 0 });
          this.sendToJail(p, 1);
          break;
      }
    }
  }

  private removeRelic(p: PlayerState, n: number): boolean {
    if (n < 1 || n > 6 || !p.relics[n - 1]) return false;
    p.relics[n - 1] = false;
    this.emit({ type: 'RelicChanged', player: p.id, relic: n, gained: false });
    return true;
  }

  private removeRandomRelic(p: PlayerState): void {
    const owned = p.ownedRelics();
    if (owned.length > 0) this.removeRelic(p, owned[this.rng.next(owned.length)]);
  }

  private statusOf(p: PlayerState): void {
    this.emit({ type: 'StatusChanged', player: p.id, status: p.status() });
  }

  /** Tuyên án tù, ngồi từ đầu vòng sau. Đang có án thì lấy án NẶNG hơn, không cộng dồn. */
  private sendToJail(p: PlayerState, rounds = 1): void {
    const sentence = rounds < 1 ? 1 : rounds;
    if (sentence > p.pendingJail) p.pendingJail = sentence;
    this.statusOf(p);
  }

  private setFrozen(p: PlayerState): void {
    if (p.frozenNext) return;
    p.frozenNext = true;
    this.statusOf(p);
  }

  private addBuff(p: PlayerState, perRound: number, rounds: number): void {
    const b = new IncomeBuffState();
    b.perRound = perRound;
    b.roundsLeft = rounds;
    p.buffs.push(b);
    this.statusOf(p);
  }

  /** Đầu vòng: tính lại án tù, phát lương (trừ khi ở tù / bị đóng băng), chạy buff. */
  private roundIncome(p: PlayerState): void {
    const wasInJail = p.inJail;
    if (p.jailLeft > 0) p.jailLeft--;
    if (p.pendingJail > 0) {
      p.jailLeft += p.pendingJail;
      p.pendingJail = 0;
    }
    p.inJail = p.jailLeft > 0;
    if (wasInJail && !p.inJail) this.emit({ type: 'JailReleased', player: p.id, status: p.status() });

    // Án đóng băng LUÔN bị tiêu ở đây, kể cả khi đang ở tù.
    const frozen = p.frozenNext;
    p.frozenNext = false;

    if (p.inJail) { /* ở tù: không lương */ }
    else if (frozen) this.emit({ type: 'IncomeFrozenApplied', player: p.id, status: p.status() });
    else this.gain(p, this.Config.roundIncome);

    if (!p.inJail) {
      for (let i = p.buffs.length - 1; i >= 0; i--) {
        const b = p.buffs[i];
        this.gain(p, b.perRound);
        b.roundsLeft--;
        if (b.roundsLeft <= 0) {
          p.buffs.splice(i, 1);
          this.emit({ type: 'IncomeBuffExpired', player: p.id, perRound: b.perRound, status: p.status() });
        }
      }
    }
    this.statusOf(p);
  }

  // ============================================================
  //  GIẢI THẺ (MatchEngine.Cards.cs)
  // ============================================================

  private *resolve(w: PlayerState, card: CardDef, price: number, nested: boolean): Flow {
    this.emit({ type: 'ResolveStarted', player: w.id, cardId: card.id, price, nested });
    const opponents = this.State.opponents(w);

    switch (card.action) {
      case 'RollDiceForRelic':
        yield* this.relicRolls(w, card.diceRolls > 0 ? card.diceRolls : 1);
        break;

      case 'SendTargetToJail': {
        const t = yield* this.chooseOpponent(w, opponents, card.action, 0);
        if (t != null) {
          this.sendToJail(t);
          this.note('Police', { actor: w, target: t });
        }
        break;
      }

      case 'PenaltyCoinsPaidPlusExtra': {
        const penalty = price + 1;
        const t = yield* this.chooseOpponent(w, opponents, card.action, penalty);
        if (t != null) {
          const taken = this.drain(t, penalty);
          this.note('Penalty', { actor: w, target: t, a: taken, b: penalty });
        }
        break;
      }

      case 'GainCoinsEqualDiceRoll': {
        const v = yield* this.rollFor(w, 'Liều ăn nhiều');
        this.gain(w, v);
        this.note('GainDice', { actor: w, a: v });
        break;
      }

      case 'AddIncomeBuff':
        this.addBuff(w, card.param1, card.param2);
        this.note('IncomeBuff', { actor: w, a: card.param1, b: card.param2 });
        break;

      case 'DrawExtraCardExclusive':
        yield* this.blackMarket(w);
        break;

      case 'DestroyTargetRelicByDice': {
        const t = yield* this.chooseOpponent(w, opponents, card.action, 0);
        if (t != null) {
          const v = yield* this.rollFor(w, 'Phá két');
          const removed = this.removeRelic(t, v);
          this.note(removed ? 'SafeBreakHit' : 'SafeBreakMiss', { actor: w, target: t, a: v });
        }
        break;
      }

      case 'StealTargetRelicByDice': {
        const t = yield* this.chooseOpponent(w, opponents, card.action, 0);
        if (t != null) {
          const v = yield* this.rollFor(w, 'Cướp kho bạc');
          if (t.hasRelic(v)) {
            this.emit({ type: 'RelicStolen', from: t.id, to: w.id, relic: v });
            this.removeRelic(t, v);
            this.addRelic(w, v);
            this.note('StealHit', { actor: w, target: t, a: v });
            this.firePairs();
          } else this.note('StealMiss', { actor: w, target: t, a: v });
        }
        break;
      }

      case 'CapitalRaise': {
        let total = 0;
        for (const o of opponents) total += this.drain(o, 1);
        this.gain(w, total + 2);
        this.note('CapitalRaise', { actor: w, a: total });
        break;
      }

      case 'DestroyTargetRelicAny': {
        const t = yield* this.chooseOpponent(w, opponents, card.action, 0);
        if (t != null) {
          const owned = t.ownedRelics();
          if (owned.length === 0) this.note('CancelDealNone', { target: t });
          else {
            const n = yield* this.chooseRelic(w, t, owned, true);
            if (n > 0 && this.removeRelic(t, n)) this.note('CancelDealDone', { actor: w, target: t, a: n });
          }
        }
        break;
      }

      case 'FreezeIncomeNextRound':
        if (card.target === 'SingleOpponent') {
          const t = yield* this.chooseOpponent(w, opponents, card.action, 0);
          if (t != null) {
            this.setFrozen(t);
            this.note('FreezeOne', { target: t });
          }
        } else {
          for (const o of opponents) this.setFrozen(o);
          this.note('FreezeAll');
        }
        break;

      case 'CoinFlipFortune': {
        const side = yield* this.flipFor(w, 'Vận mệnh');
        if (side === 'Heads') {
          let stolen = 0;
          for (const o of opponents) stolen += this.drain(o, 3);
          this.gain(w, stolen);
          this.note('FortuneHeads', { actor: w, a: stolen });
        } else {
          this.sendToJail(w);
          this.note('FortuneTails', { actor: w });
        }
        break;
      }

      case 'InvestCard': {
        const rolls = price < 1 ? 1 : price;
        this.note('Invest', { actor: w, a: price, b: rolls });
        yield* this.relicRolls(w, rolls);
        break;
      }

      case 'SendSelfToJail':
        this.sendToJail(w);
        this.note('SelfJail', { actor: w });
        break;

      case 'DistributeCoinsToAll': {
        const all = w.coins;
        this.setCoins(w, 0);
        if (opponents.length > 0 && all > 0) {
          const share = Math.trunc(all / opponents.length);
          const rem = all % opponents.length;
          for (const o of opponents) this.gain(o, share);
          if (rem > 0) this.gain(opponents[0], rem);
          this.note('Charity', { actor: w, a: all });
        }
        break;
      }

      case 'StealCoinsFromAll': {
        const per = card.param1 > 0 ? card.param1 : 2;
        let total = 0;
        for (const o of opponents) total += this.drain(o, per);
        this.gain(w, total);
        this.note('Donation', { actor: w, a: total });
        break;
      }

      case 'SelfDestroyRelicByDice': {
        // Chữ không dấu chép nguyên văn từ C# (context hiện trên bảng mời tung).
        const v = yield* this.rollFor(w, 'Cong tac tu huy');
        const removed = this.removeRelic(w, v);
        this.note(removed ? 'SelfDestructHit' : 'SelfDestructMiss', { actor: w, a: v });
        break;
      }

      case 'ChooseAnyRelic': {
        const missing = w.missingRelics();
        if (missing.length > 0) {
          const n = yield* this.chooseRelic(w, w, missing, false);
          if (n > 0) {
            this.addRelic(w, n);
            this.note('ClawHit', { actor: w, a: n });
            this.firePairs();
          }
        } else this.note('ClawFull', { actor: w });
        break;
      }

      case 'TransferAuctionCostToTarget': {
        const t = yield* this.chooseOpponent(w, opponents, card.action, price);
        if (t != null) {
          // Chỉ hoàn lại đúng số xu thực sự lấy được.
          const taken = this.drain(t, price);
          this.gain(w, taken);
          this.note(taken >= price ? 'DebtFull' : 'DebtPartial', { actor: w, target: t, a: taken, b: price });
        }
        break;
      }

      case 'GainCoinsFromBank': {
        const n = card.param1 > 0 ? card.param1 : 10;
        this.gain(w, n);
        this.note('MoneyRain', { actor: w, a: n });
        break;
      }

      case 'DestroyAllOpponentsRelic':
        for (const o of opponents) this.removeRandomRelic(o);
        this.note('Manipulate');
        break;
    }

    this.beat(0.5);
    this.emit({ type: 'ResolveFinished', player: w.id, cardId: card.id, nested });
  }

  /**
   * Chợ đen: bốc im lặng 1 lá. Minigame thì cả bàn chơi; lá khác thì chỉ người mua được QUYỀN mua theo
   * giá sàn (hỏi, không tự trừ tiền). Lá bốc thêm luôn trả về chồng bỏ (im lặng).
   */
  private *blackMarket(w: PlayerState): Flow {
    const id = this.draw(false);
    if (id == null) {
      this.note('BlackMarketEmpty', { actor: w });
      return;
    }

    const extra = CardCatalog.get(id)!;
    if (extra.type === 'Minigame') {
      this.note('BlackMarketMinigame', { actor: w, cardId: id });
      yield* this.minigame(extra);
    } else {
      this.note('BlackMarketDrew', { actor: w, a: extra.basePrice, cardId: id });
      yield new Pending('OfferBuy', { player: w.id, cardId: id, price: extra.basePrice });
      const buy = this.input.buy;
      this.emit({ type: 'OfferAnswered', player: w.id, cardId: id, buy });

      if (!buy) this.note('BlackMarketSkip', { actor: w, cardId: id });
      else if (this.spend(w, extra.basePrice)) yield* this.resolve(w, extra, extra.basePrice, true);
      else this.note('BlackMarketBroke', { actor: w, a: extra.basePrice, cardId: id });
    }
    this.discard(id, true);
  }

  private *chooseOpponent(chooser: PlayerState, opponents: PlayerState[], action: CardActionType, amount: number): Flow<PlayerState | null> {
    if (opponents.length === 0) return null;
    yield new Pending('ChooseOpponent', { player: chooser.id, options: ids(opponents), action, amount });
    return this.State.player(this.input.target);
  }

  private *chooseRelic(chooser: PlayerState, trayOwner: PlayerState, relics: number[], destroy: boolean): Flow<number> {
    if (relics.length === 0) return -1;
    yield new Pending('ChooseRelic', { player: chooser.id, options: relics.slice(), trayOwner: trayOwner.id, destroy });
    return this.input.relic;
  }

  // ============================================================
  //  MINIGAME (MatchEngine.Minigames.cs). Người đang ngồi tù đứng ngoài hoàn toàn.
  // ============================================================

  private *minigame(card: CardDef): Flow {
    this.emit({ type: 'MinigameStarted', cardId: card.id, minigameType: card.minigame });
    this.beat(1);

    // Người ĐANG ở tù không tung, không thưởng, không phạt. Người mới bị kết án "vòng sau" thì vòng này vẫn chơi.
    const players: PlayerState[] = [];
    for (const p of this.State.players) {
      if (p.inJail) this.note('MiniJailOut', { actor: p });
      else players.push(p);
    }

    if (players.length === 0) this.note('MiniAllJailed', { cardId: card.id });
    else {
      switch (card.minigame) {
        case 'SoGiDay': yield* this.soGiDay(players); break;
        case 'SoBeThuongTo': yield* this.soBeThuongTo(players); break;
        case 'TaiPhuVoBien': yield* this.taiPhuVoBien(players); break;
        case 'SapHayNgua': yield* this.sapHayNgua(players); break;
        case 'SaoKe': yield* this.saoKe(players); break;
        case 'ConSoMayMan': yield* this.conSoMayMan(players); break;
        case 'RanhGioiDinhMenh': yield* this.ranhGioiDinhMenh(players); break;
      }
    }

    this.beat(1);
    this.emit({ type: 'MinigameFinished', cardId: card.id });
  }

  // 1. Số gì đây: điểm < xu → xu giảm về điểm; điểm > xu → cộng thêm bằng điểm.
  private *soGiDay(players: PlayerState[]): Flow {
    for (const p of players) {
      const r = yield* this.rollFor(p, 'Số gì đây');
      const coins = p.coins;
      if (r < coins) { this.setCoins(p, r); this.note('SoGiDayLess', { actor: p, a: r, b: coins }); }
      else if (r > coins) { this.gain(p, r); this.note('SoGiDayMore', { actor: p, a: r, b: coins }); }
      else this.note('SoGiDayEqual', { actor: p, a: r, b: coins });
      this.beat(0.6);
    }
  }

  // 2. Số bé thưởng to: ai tung nhỏ nhất nhận bấy nhiêu xu từ MỖI người khác (hoà thì mỗi người hoà đều nhận).
  private *soBeThuongTo(players: PlayerState[]): Flow {
    const rolls: number[] = [];
    for (const p of players) {
      const r = yield* this.rollFor(p, 'Số bé thưởng to');
      rolls.push(r);
      this.note('SoBeRoll', { actor: p, a: r });
      this.beat(0.4);
    }

    let min = Number.MAX_SAFE_INTEGER;
    for (const r of rolls) if (r < min) min = r;

    for (let i = 0; i < players.length; i++) {
      if (rolls[i] !== min) continue;
      const winner = players[i];
      let total = 0;
      for (const other of players)
        if (other !== winner) total += this.drain(other, min);
      this.gain(winner, total);
      this.note('SoBeWin', { actor: winner, a: min, b: total });
    }
  }

  // 3. Tài phú vô biên: ai cũng nhận bằng điểm tung được.
  private *taiPhuVoBien(players: PlayerState[]): Flow {
    for (const p of players) {
      const r = yield* this.rollFor(p, 'Tài phú vô biên');
      this.gain(p, r);
      this.note('TaiPhu', { actor: p, a: r });
      this.beat(0.5);
    }
  }

  // 4. Sấp hay ngửa: Sấp +3 xu; Ngửa 1 lượt tìm bảo vật.
  private *sapHayNgua(players: PlayerState[]): Flow {
    for (const p of players) {
      const side = yield* this.flipFor(p, 'Sấp hay ngửa');
      if (side === 'Heads') {
        this.gain(p, 3);
        this.note('SapHayNguaHeads', { actor: p });
      } else {
        this.note('SapHayNguaTails', { actor: p });
        yield* this.relicRolls(p, 1);
      }
      this.beat(0.6);
    }
  }

  // 5. Sao kê: Sấp đi tù vòng sau; Ngửa mất hết xu.
  private *saoKe(players: PlayerState[]): Flow {
    for (const p of players) {
      const side = yield* this.flipFor(p, 'Sao kê');
      if (side === 'Heads') {
        this.sendToJail(p);
        this.note('SaoKeHeads', { actor: p });
      } else {
        this.setCoins(p, 0);
        this.note('SaoKeTails', { actor: p });
      }
      this.beat(0.6);
    }
  }

  // 6. Con số may mắn: 1 hoặc 6 → 3 lượt tìm bảo vật; 2..5 → mất hết xu.
  private *conSoMayMan(players: PlayerState[]): Flow {
    for (const p of players) {
      const r = yield* this.rollFor(p, 'Con số may mắn');
      if (r === 1 || r === 6) {
        this.note('ConSoHit', { actor: p, a: r });
        yield* this.relicRolls(p, 3);
      } else {
        this.setCoins(p, 0);
        this.note('ConSoMiss', { actor: p, a: r });
      }
      this.beat(0.6);
    }
  }

  // 7. Ranh giới định mệnh: ≤ 3 → bấy nhiêu lượt tìm bảo vật; > 3 → đi tù vòng sau.
  private *ranhGioiDinhMenh(players: PlayerState[]): Flow {
    for (const p of players) {
      const r = yield* this.rollFor(p, 'Ranh giới định mệnh');
      if (r <= 3) {
        this.note('RanhGioiLow', { actor: p, a: r });
        yield* this.relicRolls(p, r);
      } else {
        this.sendToJail(p);
        this.note('RanhGioiHigh', { actor: p, a: r });
      }
      this.beat(0.6);
    }
  }
}

function contains(arr: number[] | null, v: number): boolean {
  if (arr == null) return false;
  for (const x of arr) if (x === v) return true;
  return false;
}

function ids(l: PlayerState[]): number[] {
  return l.map(p => p.id);
}
