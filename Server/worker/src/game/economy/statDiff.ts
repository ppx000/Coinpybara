// Từ "state trước → state sau + chuyện vừa xảy ra" ra các điểm thống kê của người chơi (Docs/KeHoach_ThongKe.md Đợt 6, 04/12/2026).
// Hàm THUẦN: không đọc đồng hồ, không ghi gì. StateService gọi trên MỌI đường ghi state ngay trước lúc ghi:
//   getState (lần vào game đầu ngày) · initState · linked · command (cả lệnh thư) · creditMatch · tutorialResult.
// Lệnh bị từ chối / không đổi gì thì không có `next` nên không gọi tới đây — không phát sinh điểm nào.
//
// Kết quả: `marks` = mốc phễu MỚI (State.statMarks) — người gọi nhét vào chính state sắp ghi (withMarks) để cùng MỘT lần put; `points` = điểm
// ghi vào Analytics Engine SAU khi put xong. Danh mục + khuôn cột: src/game/stats.ts (STAT_EVENTS).
import { dayNumber, vnDay } from './clock';
import type { EconomyConfig } from './config';
import { MILESTONES, Milestone, StatPoint } from '../stats';
import type { State } from './state';

/** Chuyện vừa xảy ra ở lần ghi này. */
export type StatWhat =
  /** Tài khoản vừa tạo (initState created). `provider` = cách đăng nhập của vé (null = khách). */
  | { kind: 'init'; provider: string | null }
  /** GET /v1/state có ghi (lần vào game đầu ngày / làm mới nhiệm vụ / mở bù tính năng). */
  | { kind: 'visit' }
  /** Quà liên kết vừa tặng (linked given). */
  | { kind: 'linked'; provider: string }
  /** Lệnh thành công. `result` = result của lệnh (Handler trả). */
  | { kind: 'command'; op: string; result?: unknown }
  /** Ván Thường xong tính vào người này. `online` = ván online (không phải Chơi với máy). */
  | { kind: 'credit'; online: boolean }
  /** Kết quả ván Hướng dẫn vừa cất (MatchDO báo). */
  | { kind: 'tutorial'; level: number; won: boolean; lost: boolean };

export interface StatDiff {
  /** Mốc phễu mới (chưa có trong prev.statMarks) — nhét vào state bằng withMarks. */
  marks: Milestone[];
  points: StatPoint[];
}

/** Thêm mốc vào state (không trùng, đúng thứ tự khai báo). Không có mốc mới → trả nguyên state. */
export function withMarks(s: State, marks: readonly Milestone[]): State {
  const fresh = marks.filter(m => !(s.statMarks ?? []).includes(m));
  return fresh.length === 0 ? s : { ...s, statMarks: [...(s.statMarks ?? []), ...fresh] };
}

type Obj = Record<string, unknown>;
const asObj = (v: unknown): Obj | null => (typeof v === 'object' && v !== null && !Array.isArray(v) ? (v as Obj) : null);
const num = (v: unknown): number => (typeof v === 'number' && Number.isFinite(v) ? v : 0);
const str = (v: unknown): string => (typeof v === 'string' ? v : '');

/** Nguồn tiền theo lệnh (d3 của `money`); lệnh khác làm đổi tiền thì d3 = tên lệnh. */
const MONEY_SOURCE: Record<string, string> = {
  tutorialComplete: 'tutorial', questClaim: 'quest', questChest: 'chest', achClaim: 'ach', daily: 'daily', mailClaim: 'mail',
  topup: 'topup', buy: 'shop', spin: 'gacha',
};

function sourceOf(what: StatWhat): string {
  switch (what.kind) {
    case 'command': return MONEY_SOURCE[what.op] ?? what.op;
    case 'credit': return 'match';
    case 'tutorial': return 'tutorial';
    case 'linked': return 'link';
    case 'visit': return 'visit';
    case 'init': return 'init';
  }
}

/** Một lượt Rung Cây trong result.results (cùng dạng GachaResultEntry). */
interface Roll { kind: string; quyt: number }
const rollsOf = (result: unknown): Roll[] | null => {
  const list = asObj(result)?.results;
  if (!Array.isArray(list)) return null;
  return list.map(r => ({ kind: str(asObj(r)?.kind), quyt: num(asObj(r)?.quyt) }));
};

/**
 * Chênh lệch tiền → điểm `money`: mỗi loại tiền + chiều (vào / ra) MỘT điểm, d3 = nguồn. Mỗi lệnh chỉ thấy chênh lệch RÒNG của từng loại
 * tiền (Quýt: vào hoặc ra; Ngọc: vào hoặc ra) — không lệnh nào hiện nay vừa thêm vừa bớt CÙNG một loại tiền. Rung Cây: Ngọc ra (gacha), Quýt vào
 * tách theo result.results: Quýt trúng (gachaQuyt) và đổi nhân vật trùng (gachaDup); lệch số thì gộp một điểm 'gacha'.
 */
function moneyPoints(prev: State, next: State, what: StatWhat): StatPoint[] {
  const out: StatPoint[] = [];
  const cohort = next.createdAt;
  const emit = (currency: 'quyt' | 'ngoc', dir: 'in' | 'out', source: string, amount: number): void => {
    if (amount > 0) out.push({ event: 'money', d: [currency, dir, source], n: [amount], createdAt: cohort });
  };
  const src = sourceOf(what);
  const qd = next.quyt - prev.quyt;
  const nd = next.ngoc - prev.ngoc;

  if (what.kind === 'command' && what.op === 'spin' && qd > 0) {
    const rolls = rollsOf(what.result);
    const fromQuyt = rolls?.filter(r => r.kind === 'Quyt').reduce((a, r) => a + r.quyt, 0) ?? 0;
    const fromDup = rolls?.filter(r => r.kind.endsWith('Converted')).reduce((a, r) => a + r.quyt, 0) ?? 0;
    if (rolls != null && fromQuyt + fromDup === qd) {
      emit('quyt', 'in', 'gachaQuyt', fromQuyt);
      emit('quyt', 'in', 'gachaDup', fromDup);
    } else emit('quyt', 'in', src, qd);
  } else emit('quyt', qd > 0 ? 'in' : 'out', src, Math.abs(qd));
  emit('ngoc', nd > 0 ? 'in' : 'out', src, Math.abs(nd));
  return out;
}

/** Lệnh thành công → các điểm riêng của lệnh đó (buy, topup, spin, ach_claim, daily_claim). */
function commandPoints(prev: State, next: State, op: string, result: unknown, cfg: Pick<EconomyConfig, 'shop'> | undefined): StatPoint[] {
  const r = asObj(result);
  const cohort = next.createdAt;
  switch (op) {
    case 'buy':
      return [{ event: 'buy', d: [str(r?.itemId), 'quyt'], n: [r != null && 'price' in r ? num(r.price) : prev.quyt - next.quyt], createdAt: cohort }];
    case 'topup':
      return [{ event: 'topup', d: [str(r?.packId)], n: [num(r?.ngoc), r?.doubled === true ? 1 : 0], createdAt: cohort }];
    case 'spin': {
      const rolls = rollsOf(result) ?? [];
      // Bảo hiểm nổ: lượt quay mà bộ đếm (đã +1) chạm ngưỡng → máy chủ ÉP ra nhân vật giới hạn (gacha.ts: rollGacha(forceLimited = pity >= ngưỡng)).
      // Dựng lại bộ đếm từ prev.gacha.pity qua từng lượt: ra giới hạn (kể cả bị đổi Quýt) thì về 0.
      const threshold = cfg?.shop.gacha.pity ?? 0;
      let pity = prev.gacha.pity;
      let bursts = 0;
      let limited = 0;
      for (const roll of rolls) {
        pity++;
        const hit = roll.kind === 'LimitedNew' || roll.kind === 'LimitedConverted';
        if (threshold > 0 && pity >= threshold) bursts++;
        if (hit) { pity = 0; limited++; }
      }
      return [{ event: 'spin', d: [String(num(r?.count) || rolls.length)], n: [rolls.length, bursts, limited, num(r?.cost)], createdAt: cohort }];
    }
    case 'achClaim':
      return [{ event: 'ach_claim', d: [str(r?.id), String(num(r?.tier))], n: [num(r?.ngoc)], createdAt: cohort }];
    case 'daily':
      // Lần sửa ngày lệch (corrected) không phải lần nhận: result.claimed = false.
      return r?.claimed === true ? [{ event: 'daily_claim', d: [String(next.daily.count)], n: [num(r.amount)], createdAt: cohort }] : [];
    default:
      return [];
  }
}

/** Các mốc phễu nên có sau lần ghi này mà state chưa ghi (State.statMarks). d2 của mốc `link` = cách đăng nhập. */
function milestones(next: State, what: StatWhat): { marks: Milestone[]; extra: Partial<Record<Milestone, string>> } {
  const have = new Set(next.statMarks ?? []);
  const want: Record<Milestone, boolean> = {
    tut3: next.tutorial.completed.includes(3),
    tut10: next.tutorial.completed.includes(10),
    online1: what.kind === 'credit' && what.online,
    buy1: what.kind === 'command' && what.op === 'buy',
    link: what.kind === 'linked',
  };
  const marks = MILESTONES.filter(m => want[m] && !have.has(m));
  return { marks, extra: what.kind === 'linked' ? { link: what.provider } : {} };
}

/**
 * Điểm thống kê của một lần ghi state. `prev` null = chưa có state (chỉ initState). `cfg` chỉ cần cho `spin` (ngưỡng bảo hiểm).
 * Mọi điểm của người chơi mang `createdAt` = ngày tạo tài khoản (nhóm theo ngày tạo để tính phễu / giữ chân).
 */
export function statDiff(prev: State | null, next: State, what: StatWhat, now: number, cfg?: Pick<EconomyConfig, 'shop'>): StatDiff {
  const cohort = next.createdAt;
  const points: StatPoint[] = [];

  if (what.kind === 'init') {
    // Tài khoản mới: ghi luôn một lượt vào game ngày 0 (app KHÔNG gọi GET /v1/state ngay sau init, nên nếu không thì ngày 0 mất khỏi "người vào game mỗi ngày").
    // Lần GET /v1/state đầu tiên cùng ngày (ach.lastDay còn '') bị bỏ qua dưới đây để không đếm hai lần.
    points.push({ event: 'acct_new', d: [what.provider ?? 'guest'], createdAt: cohort });
    points.push({ event: 'visit', n: [next.quyt, next.ngoc, 0], createdAt: cohort });
  }

  if (prev != null) {
    if (prev.ach.lastDay !== next.ach.lastDay) {
      const countedAtInit = prev.ach.lastDay === '' && vnDay(prev.createdAt) === vnDay(now);
      if (!countedAtInit) {
        points.push({ event: 'visit', n: [next.quyt, next.ngoc, dayNumber(vnDay(now)) - dayNumber(vnDay(next.createdAt))], createdAt: cohort });
      }
    }

    points.push(...moneyPoints(prev, next, what));
    if (what.kind === 'command') points.push(...commandPoints(prev, next, what.op, what.result, cfg));

    // Nhiệm vụ Hằng ngày vừa xong: id mới trong dailyCounted. Sang ngày mới thì danh sách cũ coi như trống (prepareQuest đã làm mới).
    const before = prev.quest.day === next.quest.day ? prev.quest.dailyCounted : [];
    for (const id of next.quest.dailyCounted) if (!before.includes(id)) points.push({ event: 'quest_done', d: [id], createdAt: cohort });

    // Màn Hướng dẫn qua lần đầu.
    for (const level of next.tutorial.completed) {
      if (!prev.tutorial.completed.includes(level)) points.push({ event: 'tut_clear', d: [String(level)], createdAt: cohort });
    }
  }

  // Ván Hướng dẫn xong ở máy chủ. 'quit' (bỏ giữa chừng) KHÔNG bao giờ tới đây: Rời ván ở ván một người huỷ ván, không có kết quả báo PlayerDO.
  // Xong mà không thắng cũng không "thua màn 10" (màn 4–9 hết bài mà chưa mua lá bắt buộc, màn 1–3 chưa đủ bước) tính 'lost'.
  if (what.kind === 'tutorial') {
    points.push({ event: 'tut_end', d: [String(what.level), what.won ? 'won' : 'lost'], createdAt: cohort });
  }

  const { marks, extra } = milestones(next, what);
  for (const m of marks) points.push({ event: 'milestone', d: m === 'link' ? [m, extra.link ?? ''] : [m], createdAt: cohort });
  return { marks, points };
}
