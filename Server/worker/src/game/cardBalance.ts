// Cân bằng thẻ bài (Docs/KeHoach_ThongKe.md Đợt 6): từ chuỗi sự kiện của MỘT ván → mỗi thẻ từng ra đấu giá có bao nhiêu lần ra, bao nhiêu lần không ai mua,
// tổng giá thắng, người về nhất có mua thẻ đó không. MatchDO.recordHistory gọi lúc chốt ván (ván Hướng dẫn thì không); trang quản trị (Đợt 7)
// cộng các điểm `card` lại theo thẻ. Hàm THUẦN như economy/matchStats.ts.
//
// Sự kiện dùng (rules/matchEvents.ts): AuctionStarted {cardId} = một lần ra đấu giá; AuctionWon {player, cardId, price} = có người mua;
// AuctionCancelled {cardId} = không ai mua (huỷ). Một phiên đang dở lúc ván dừng (có người thắng giữa phiên) thì chỉ tính "ra", không thắng / huỷ.
// Lá Chợ đen bốc thêm và thẻ giải trực tiếp không qua đấu giá nên không có ở đây.
import type { MatchEvent } from '../rules/matchEvents';
import type { StatMode, StatPoint } from './stats';

/** Số liệu của một thẻ trong một ván. */
export interface CardRow {
  cardId: string;
  /** Số lần thẻ ra đấu giá (AuctionStarted). */
  offered: number;
  /** Số lần không ai mua (AuctionCancelled). */
  cancelled: number;
  /** Số lần có người thắng (AuctionWon). */
  wins: number;
  /** Tổng giá thắng (xu) của các lần có người thắng. */
  priceSum: number;
  /** Người về nhất (thắng ván) đã thắng đấu giá thẻ này ít nhất một lần. */
  winnerBought: boolean;
}

/**
 * Số liệu từng thẻ từng ra đấu giá, theo thứ tự lần ra đầu tiên. `winnerSeat` = ghế hạng 1 của ván (null = không có — ván không ra kết quả).
 */
export function cardBalance(events: readonly MatchEvent[], winnerSeat: number | null): CardRow[] {
  const rows = new Map<string, CardRow>();
  const row = (cardId: string): CardRow => {
    let r = rows.get(cardId);
    if (r == null) rows.set(cardId, r = { cardId, offered: 0, cancelled: 0, wins: 0, priceSum: 0, winnerBought: false });
    return r;
  };
  for (const e of events) {
    switch (e.type) {
      case 'AuctionStarted': row(e.cardId).offered++; break;
      case 'AuctionCancelled': row(e.cardId).cancelled++; break;
      case 'AuctionWon': {
        const r = row(e.cardId);
        r.wins++;
        r.priceSum += e.price;
        if (winnerSeat != null && e.player === winnerSeat) r.winnerBought = true;
        break;
      }
    }
  }
  return [...rows.values()];
}

/** Điểm `card` (stats.ts): d1 cardId · n1 ra · n2 huỷ · n3 tổng giá thắng · n4 số lần có người thắng · n5 1 = người về nhất có mua. */
export function cardPoints(rows: readonly CardRow[]): StatPoint[] {
  return rows.map(r => ({ event: 'card', d: [r.cardId], n: [r.offered, r.cancelled, r.priceSum, r.wins, r.winnerBought ? 1 : 0] }));
}

/** Dữ liệu một ván đã xong để dựng điểm `match` + `card` (MatchDO.statMatch đưa vào; hàm thuần nên test được không cần Durable Object). */
export interface MatchStatInput {
  mode: StatMode;
  /** Số ghế (cả người thật lẫn máy). */
  seats: number;
  /** Số người thật. */
  humans: number;
  /** Từ lúc tạo ván tới lúc chốt (ms). */
  durationMs: number;
  /** Số người bấm Rời ván giữa chừng. */
  left: number;
  events: readonly MatchEvent[];
  /** Ghế hạng 1 (người thắng ván). */
  winnerSeat: number | null;
}

/** Điểm cuối ván: `match` (kiểu, số ghế, người thật, máy, độ dài giây, người rời) + `card` từng thẻ (ván Hướng dẫn không có `card`). */
export function matchPoints(m: MatchStatInput): StatPoint[] {
  const points: StatPoint[] = [{
    event: 'match', d: [m.mode, String(m.seats)], n: [m.humans, m.seats - m.humans, Math.max(0, Math.round(m.durationMs / 1000)), m.left],
  }];
  if (m.mode !== 'tutorial') points.push(...cardPoints(cardBalance(m.events, m.winnerSeat)));
  return points;
}
