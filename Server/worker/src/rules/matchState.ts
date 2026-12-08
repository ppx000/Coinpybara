// Bản TypeScript của Assets/Scripts/Rules/MatchState.cs.
import { CardCatalog } from './cardCatalog';
import { CoinSide } from './enums';
import { BuffInfo, DeckTop, PairKind, PlayerStatus } from './matchEvents';

/** Luật Cặp bảo vật của một ván (số xu chỉnh trên trang quản trị, chép vào bản ghi ván lúc tạo). */
export interface PairRules {
  /** Cộng hưởng: nhận bấy nhiêu xu từ ngân hàng. */
  resonanceCoins: number;
  /** Xung khắc – mất xu: mất bấy nhiêu xu (không đủ thì về 0). */
  conflictCoins: number;
}

/** Một cặp của một người; a < b. */
export interface RelicPair {
  kind: PairKind;
  a: number;
  b: number;
}

/** Cấu hình một ván. Ván thường chỉ cần seats + seed; màn Hướng dẫn đặt thêm phần kịch bản. */
export interface MatchConfig {
  seed: number;
  /** Id ghế của từng người theo thứ tự lượt. */
  seats: number[];
  startCoins: number;
  /** Lương đầu vòng (mặc định 2). */
  roundIncome: number;
  /** Đủ bấy nhiêu bảo vật là thắng (1–6). Ván thường 6. */
  winRelics: number;
  /** Bộ bài kịch bản: rút đúng thứ tự, không xáo, hết là hết. null = bộ 88 lá có xáo. */
  scriptedDeck: string[] | null;
  scriptedDice: number[] | null;
  scriptedCoins: CoinSide[] | null;
  /** Bảo vật mọi người có sẵn khi vào ván. */
  startRelics: number[] | null;
  /** Ghế bị bỏ lượt hẳn (Hướng dẫn dắt tay). */
  skipTurnSeats: number[] | null;
  /** Cặp bảo vật; null = tắt (màn Hướng dẫn, ván mẫu cũ). */
  pairs: PairRules | null;
}

/** Cấu hình với mặc định y như `new MatchConfig()` bên C#. */
export function matchConfig(c: Partial<MatchConfig> & { seed: number; seats: number[] }): MatchConfig {
  return {
    startCoins: 0,
    roundIncome: 2,
    winRelics: 6,
    scriptedDeck: null,
    scriptedDice: null,
    scriptedCoins: null,
    startRelics: null,
    skipTurnSeats: null,
    pairs: null,
    ...c,
  };
}

export class IncomeBuffState {
  perRound = 0;
  roundsLeft = 0;
}

export class PlayerState {
  id = 0;
  coins = 0;
  /** 0..5 = bảo vật 1..6 */
  readonly relics: boolean[] = [false, false, false, false, false, false];
  /** án đã tuyên, ngồi từ đầu vòng sau */
  pendingJail = 0;
  /** còn ngồi bao nhiêu vòng, kể cả vòng đang chạy */
  jailLeft = 0;
  inJail = false;
  /** không nhận lương đầu vòng sau */
  frozenNext = false;
  readonly buffs: IncomeBuffState[] = [];
  /** 3 cặp bảo vật (rỗng khi tắt), theo thứ tự Cộng hưởng → Xung khắc mất xu → Xung khắc đi tù. */
  readonly pairs: RelicPair[] = [];

  hasRelic(n: number): boolean {
    return n >= 1 && n <= 6 && this.relics[n - 1];
  }

  get relicCount(): number {
    let c = 0;
    for (const r of this.relics) if (r) c++;
    return c;
  }

  ownedRelics(): number[] {
    const l: number[] = [];
    for (let i = 0; i < 6; i++) if (this.relics[i]) l.push(i + 1);
    return l;
  }

  missingRelics(): number[] {
    const l: number[] = [];
    for (let i = 0; i < 6; i++) if (!this.relics[i]) l.push(i + 1);
    return l;
  }

  status(): PlayerStatus {
    const b: BuffInfo[] = this.buffs.map(x => ({ perRound: x.perRound, roundsLeft: x.roundsLeft }));
    return { inJail: this.inJail, jailLeft: this.jailLeft, pendingJail: this.pendingJail, frozenNext: this.frozenNext, buffs: b };
  }
}

/** Phiên đấu giá đang mở. */
export class AuctionState {
  cardId: string | null = null;
  currentBid = 0;
  anyBid = false;
  /** id ghế, -1 = chưa ai đặt */
  highest = -1;
  readonly bidders: number[] = [];
  index = 0;

  get minNextBid(): number {
    return this.anyBid ? this.currentBid + 1 : this.currentBid;
  }

  get current(): number {
    return this.index >= 0 && this.index < this.bidders.length ? this.bidders[this.index] : -1;
  }
}

export class MatchState {
  readonly players: PlayerState[] = [];
  round = 0;
  turnIndex = 0;
  readonly drawPile: string[] = [];
  readonly discardPile: string[] = [];
  scriptedDeck = false;
  auction: AuctionState | null = null;
  winner = -1;

  player(id: number): PlayerState | null {
    for (const p of this.players) if (p.id === id) return p;
    return null;
  }

  indexOf(id: number): number {
    for (let i = 0; i < this.players.length; i++) if (this.players[i].id === id) return i;
    return -1;
  }

  /** Mọi người trừ self, theo thứ tự lượt (kể cả người đang ở tù). */
  opponents(self: PlayerState): PlayerState[] {
    return this.players.filter(p => p.id !== self.id);
  }

  /** Mặt lưng lá trên cùng chồng rút — đúng như chồng bài úp thật (2 loại lưng). */
  top(): DeckTop {
    if (this.drawPile.length === 0) return 'Empty';
    const d = CardCatalog.get(this.drawPile[0]);
    return d != null && d.type === 'Mystery' ? 'Mystery' : 'Normal';
  }
}
