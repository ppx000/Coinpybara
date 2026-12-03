// Tính một ván đã xong vào nhiệm vụ / thành tựu / hạng / số liệu hồ sơ của một người (Docs/KeHoach_MayChuGiuDuLieu.md Đợt 3,
// quyết định 3 + 11). MatchDO.recordHistory gọi cho MỌI người thật trong ván (kể cả người vắng / người đã Rời ván) → PlayerDO.creditMatch
// → hàm này. Ván Hướng dẫn không đi đường này (tutorialProgress.ts). Hàm THUẦN.
//
// Không tính hai lần: mã ván nằm trong `state.credited` (CREDITED_MAX mã gần nhất) thì trả nguyên state. Mỗi bộ đếm cộng MỘT lần với tổng
// của ván (QuestEvents.Report cộng từng sự kiện — kết quả cuối giống nhau, nhiệm vụ Hằng ngày xét lại sau mỗi lần cộng).
import { CardCatalog } from '../../rules';
import type { MatchHost } from '../matchHost';
import type { MatchResult } from '../protocol';
import { EconomyConfig, QuestStat } from './config';
import { reportCoinsHeld } from './achievements';
import { SeatStats, computeSeatStats } from './matchStats';
import { bumpQuestStat } from './questStat';
import { CREDITED_MAX, RECENT_RANKS_MAX, State, clampMoney } from './state';
import { tutorialVerdict } from './tutorialProgress';

/** Ván này đã được tính cho người này chưa. */
export const alreadyCredited = (state: State, matchId: string): boolean => (state.credited ?? []).includes(matchId);

/**
 * Cộng số liệu của một ván. Trả state MỚI (chưa đổi rev — PlayerDO làm), hoặc nguyên state nếu `matchId` đã tính rồi.
 * `now` = lúc ván xong (sang ngày VN thì bộ đếm Hằng ngày làm mới theo ngày đó).
 */
export function creditMatch(state: State, cfg: EconomyConfig, matchId: string, stats: SeatStats, now: number): State {
  if (alreadyCredited(state, matchId)) return state;

  let s = state;
  const bump = (stat: QuestStat, n: number): void => { if (n > 0) s = bumpQuestStat(s, cfg, stat, n, now); };
  bump('NormalGamePlayed', stats.played ? 1 : 0);
  bump('NormalGameWon', stats.won ? 1 : 0);
  bump('JailWinner', stats.jailWinner ? 1 : 0);
  bump('AuctionWon', stats.auctionsWon);
  bump('MysteryBought', stats.mysteryBought);
  bump('RelicDiceRolled', stats.relicDiceRolled);
  bump('RelicGained', stats.relicsGained);
  bump('MinigamePlayed', stats.minigamesPlayed);
  s = reportCoinsHeld(s, stats.coinsHeldMax);

  // Hạng 5 ván Thường gần đây (PlayerProfile.RecordRecentRank), cũ trước.
  const recentRanks = stats.rank > 0 ? [...s.recentRanks, stats.rank].slice(-RECENT_RANKS_MAX) : s.recentRanks;
  const st = s.stats;
  s = {
    ...s,
    recentRanks,
    stats: {
      played: st.played + (stats.played ? 1 : 0),
      wins: st.wins + (stats.won ? 1 : 0),
      relics: st.relics + stats.relicsGained,
      auctions: st.auctions + stats.auctionsWon,
    },
    credited: [...(s.credited ?? []), matchId].slice(-CREDITED_MAX),
  };
  // Chưa có tiền nào do ván phát, nhưng mọi khoản MÁY CHỦ tự cộng đều đi qua đây: quá trần thì kẹp + log (không làm hỏng lần ghi).
  return clampMoney(s, `creditMatch ${matchId}`);
}

/** Việc cần làm cho MỘT người thật khi ván xong (MatchDO.recordHistory thực hiện). */
export type Settlement =
  | { kind: 'credit'; uid: string; matchId: string; stats: SeatStats }
  | { kind: 'tutorial'; uid: string; matchId: string; level: number; won: boolean; lost: boolean };

/**
 * Ván vừa xong → việc cần làm cho từng người thật (ghế có uid — bot không có), kể cả người vắng / đã Rời ván:
 *   • ván Thường (online, Chơi với máy — quyết định 11): tính nhiệm vụ / thành tựu / hạng; người Rời ván chỉ tính tới lúc rời;
 *   • ván Hướng dẫn: không tính nhiệm vụ; chỉ người ở ghế 0 có kết quả Hướng dẫn (máy chủ phán thắng / thua).
 * Hàm thuần (nhận ván đã xong) để test không cần Durable Object.
 */
export function matchSettlements(h: Pick<MatchHost, 'rec' | 'events' | 'leftAtOf'>, result: MatchResult, cfg: EconomyConfig): Settlement[] {
  const out: Settlement[] = [];
  const tutorialLevel = h.rec.tutorial ?? null;
  for (const s of h.rec.seats) {
    if (!s.uid) continue;
    if (tutorialLevel == null) {
      const rank = result.ranks.find(r => r.seat === s.seat)?.rank ?? 0;
      out.push({ kind: 'credit', uid: s.uid, matchId: h.rec.matchId, stats: computeSeatStats(h.events, s.seat, CardCatalog, h.leftAtOf(s.seat), rank) });
    } else if (s.seat === 0) {
      const rules = cfg.tutorial.find(l => l.level === tutorialLevel);
      if (rules == null) throw new Error(`không có màn Hướng dẫn ${tutorialLevel} trong cấu hình`);
      out.push({ kind: 'tutorial', uid: s.uid, matchId: h.rec.matchId, level: tutorialLevel, ...tutorialVerdict(rules, h.events) });
    }
  }
  return out;
}
