// "Ảnh chụp hiện trạng" của một ván — để máy vừa mở lại game (bàn trống trơn) bày bàn đúng như lúc này rồi chơi tiếp,
// thay vì phát lại cả trăm sự kiện từ đầu ván (user chốt 29/11/2026, đợt 2). Gửi kèm tin 'state'.
import { DeckTop, MatchEngine, MatchEvent, PairRules, PlayerStatus, RelicPair } from '../rules';

export interface SnapshotPlayer {
  seat: number;
  coins: number;
  /** Bảo vật đang có, số 1..6. */
  relics: number[];
  status: PlayerStatus;
  /** Đã từng vào tù trong ván này (thành tựu "Ra Tù Làm Vua" — dựng lại bàn / vào lại ván không mất cờ: rà lỗi 02/12 #47). */
  everJailed: boolean;
  /** 3 cặp bảo vật (rỗng khi tắt) — máy vào lại ván dựng dải cặp từ đây, không hiện lại bảng công bố. */
  pairs: RelicPair[];
}

export interface MatchSnapshot {
  /** Ảnh chụp đã tính tới hết sự kiện số at−1 (= số sự kiện lúc chụp). Sự kiện từ số at trở đi thì phát như thường. */
  at: number;
  round: number;
  /** Ghế đang tới lượt rút bài (TurnStarted gần nhất); -1 = chưa có lượt nào. */
  turnPlayer: number;
  deck: { top: DeckTop; drawCount: number; scripted: boolean };
  /** Lá đang nằm giữa sân (vừa rút, đang đấu giá hoặc đang giải quyết); null = không có. */
  cardId: string | null;
  /** Đấu giá đang dở. */
  /** startBid: giá sàn lúc mở đấu giá (cao độ tiếng đặt giá tính từ đây — rà lỗi 02/12 #38). */
  auction: { cardId: string | null; currentBid: number; anyBid: boolean; highest: number; startBid: number } | null;
  players: SnapshotPlayer[];
  winner: number;
  /** Số xu Cặp bảo vật của ván (như PairsDealt); null = cơ chế tắt. */
  pairRules: PairRules | null;
}

/** Xu, bảo vật, trạng thái từng ghế lúc này. */
export function snapshotPlayers(engine: MatchEngine, jailed: ReadonlySet<number> = new Set()): SnapshotPlayer[] {
  return engine.State.players.map(p => {
    const status = p.status();
    return { seat: p.id, coins: p.coins, relics: p.ownedRelics(), status, everJailed: jailed.has(p.id) || status.inJail, pairs: p.pairs.map(x => ({ ...x })) };
  });
}

/** Chụp từ lõi luật + chuỗi sự kiện đã phát. */
export function takeSnapshot(engine: MatchEngine, events: readonly MatchEvent[]): MatchSnapshot {
  const s = engine.State;
  let turnPlayer = -1, cardId: string | null = null, startBid = 0;
  const jailed = new Set<number>();
  for (const e of events) {
    // Sự kiện mang trạng thái "đang ở tù" của một ghế = ghế đó đã từng vào tù (#47).
    const st = (e as { status?: { inJail?: unknown } }).status, who = (e as { player?: unknown }).player;
    if (st?.inJail === true && typeof who === 'number') jailed.add(who);
    if (e.type === 'AuctionStarted') startBid = e.startBid;
    switch (e.type) {
      case 'TurnStarted': turnPlayer = e.player; cardId = null; break;
      case 'CardDrawn': cardId = e.cardId; break;
      case 'CardDiscarded': if (!e.silent && e.cardId === cardId) cardId = null; break;
      case 'TurnEnded': cardId = null; break;
      default: break;
    }
  }
  const a = s.auction;
  return {
    at: events.length,
    round: s.round,
    turnPlayer,
    deck: { top: s.top(), drawCount: s.drawPile.length, scripted: s.scriptedDeck },
    cardId,
    auction: a ? { cardId: a.cardId, currentBid: a.currentBid, anyBid: a.anyBid, highest: a.highest, startBid } : null,
    players: snapshotPlayers(engine, jailed),
    winner: s.winner,
    pairRules: engine.Config.pairs != null ? { ...engine.Config.pairs } : null,
  };
}
