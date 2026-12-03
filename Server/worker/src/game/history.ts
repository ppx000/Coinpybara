// Lịch sử đấu (K33, user chốt 03/12/2026): mỗi ván online / Chơi với máy xong thì máy chủ ghi một dòng vào PlayerDO của TỪNG
// người thật trong ván (kể cả người vắng lúc ván xong), giữ HISTORY_MAX ván mới nhất. Ván Hướng dẫn không ghi.
// GET /v1/history trả danh sách mới → cũ. TypeScript thuần — test trực tiếp.
import { MatchRecord } from './matchHost';
import { MatchResult } from './protocol';

/** Mỗi người giữ tối đa bấy nhiêu ván gần nhất. */
export const HISTORY_MAX = 20;

export interface HistoryPlayer {
  seat: number;
  name: string;
  /** Hạng 1..n (xếp y hệt bục thắng). */
  rank: number;
  coins: number;
  // Không có cờ bot: bot giấu kín của Ghép nhanh phải trông như người thật, kể cả trong dữ liệu gửi về app.
}

export interface HistoryEntry {
  matchId: string;
  /** Lúc ván xong — giờ máy chủ, mili giây. */
  endedAt: number;
  mode: 'online' | 'solo';
  /** Theo hạng 1..n. */
  players: HistoryPlayer[];
  /** Ghế của người xem lịch sử (rank của họ nằm trong players). */
  you: number;
}

/**
 * Dòng lịch sử cho người ngồi ghế `you`. Ván Hướng dẫn → null (không ghi). Ghế nào result không có dòng thì bỏ (không xảy ra:
 * mỗi ghế đúng một dòng).
 */
export function buildHistoryEntry(rec: MatchRecord, result: MatchResult, endedAt: number, you: number): HistoryEntry | null {
  if (rec.tutorial != null) return null;
  const players: HistoryPlayer[] = [];
  for (const r of result.ranks) {
    const s = rec.seats.find(x => x.seat === r.seat);
    if (s == null) continue;
    players.push({ seat: r.seat, name: s.player.name, rank: r.rank, coins: r.coins });
  }
  return { matchId: rec.matchId, endedAt, mode: rec.mode === 'solo' ? 'solo' : 'online', players, you };
}

/**
 * Thêm `entry` vào đầu danh sách (mới nhất trước), giữ HISTORY_MAX dòng. Cùng matchId đã có (ghi lặp) thì không thêm — trả
 * nguyên danh sách.
 */
export function appendHistory(list: HistoryEntry[] | undefined, entry: HistoryEntry): HistoryEntry[] {
  const cur = list ?? [];
  if (cur.some(e => e.matchId === entry.matchId)) return cur;
  return [entry, ...cur].slice(0, HISTORY_MAX);
}
