// "Ảnh chụp hiện trạng" của một ván — để máy vừa mở lại game (bàn trống trơn) bày bàn đúng như lúc này rồi chơi tiếp,
// thay vì phát lại cả trăm sự kiện từ đầu ván (user chốt 29/11/2026, đợt 2). Gửi kèm tin 'state'.
import { DeckTop, MatchEngine, MatchEvent, PlayerStatus } from '../rules';

export interface SnapshotPlayer {
  seat: number;
  coins: number;
  /** Bảo vật đang có, số 1..6. */
  relics: number[];
  status: PlayerStatus;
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
  auction: { cardId: string | null; currentBid: number; anyBid: boolean; highest: number } | null;
  players: SnapshotPlayer[];
  winner: number;
}

/** Xu, bảo vật, trạng thái từng ghế lúc này. */
export function snapshotPlayers(engine: MatchEngine): SnapshotPlayer[] {
  return engine.State.players.map(p => ({ seat: p.id, coins: p.coins, relics: p.ownedRelics(), status: p.status() }));
}

/** Chụp từ lõi luật + chuỗi sự kiện đã phát. */
export function takeSnapshot(engine: MatchEngine, events: readonly MatchEvent[]): MatchSnapshot {
  const s = engine.State;
  let turnPlayer = -1, cardId: string | null = null;
  for (const e of events) {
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
    auction: a ? { cardId: a.cardId, currentBid: a.currentBid, anyBid: a.anyBid, highest: a.highest } : null,
    players: snapshotPlayers(engine),
    winner: s.winner,
  };
}
