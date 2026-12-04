// Dòng kết quả của Analytics Engine → MỘT báo cáo JSON cho mục Thống kê của trang quản trị (Docs/KeHoach_ThongKe.md Đợt 7). Hàm thuần.
// Các câu hỏi nằm ở statsQuery.ts; cột (ev, dy, d1…d3, c, n1…n5…) là bí danh trong câu SQL ở đó. Số có thể về dạng chuỗi → Number().
//
// Quy ước báo cáo: mọi dãy theo ngày (`values`) dài đúng bằng `days` (có cả ngày không có dữ liệu = 0); trung bình / phần trăm của một ngày
// không có mẫu số là null (biểu đồ để hở). Phần trăm là 0–100.
import { DAY_MS, vnDay } from './economy/clock';

export type Row = Record<string, unknown>;

/** Kết quả thô của 7 câu hỏi (cùng tên với StatsQueries). */
export interface StatsRows { daily: Row[]; totals: Row[]; cards: Row[]; funnel: Row[]; wait: Row[]; visits: Row[]; tutClear: Row[] }

/** Một dãy theo ngày: `key` là mã thô (trang đổi thành chữ Việt + chọn màu). */
export interface Series { key: string; values: number[] }
/** Dãy trung bình / phần trăm: null = ngày không có mẫu. */
export type Line = (number | null)[];

export interface MoneySeries { cur: 'quyt' | 'ngoc'; dir: 'in' | 'out'; src: string; values: number[]; /** tổng tiền cả khoảng */ total: number; /** số lệnh */ count: number }

export interface StatsReport {
  /** Lúc tính báo cáo (ms) — trang ghi "Dữ liệu lúc HH:MM". */
  generatedAt: number;
  test: boolean;
  windowDays: number;
  /** Mọi ngày VN trong khoảng, cũ → mới (yyyy-MM-dd). */
  days: string[];
  /** Ngày (trong khoảng) có lưu cấu hình. */
  changes: string[];

  newPlayers: { byProvider: Series[]; visits: number[] };
  money: {
    series: MoneySeries[];
    /** Số dư trung bình của người vào game hôm đó (từ điểm visit). */
    avgQuyt: Line;
    avgNgoc: Line;
    items: { id: string; count: number; quyt: number }[];
    topups: { id: string; count: number; ngoc: number; doubled: number }[];
  };
  matches: {
    byMode: Series[];
    avgHumans: Line;
    avgBots: Line;
    avgDurationSec: Line;
    leavers: number[];
    wait: { avgSec: Line; p90Sec: Line; withBotsPct: Line; samples: number[] };
  };
  tutorial: { levels: { level: number; started: number; won: number; lost: number; quit: number; cleared: number }[] };
  cards: { id: string; matches: number; offered: number; unsoldPct: number | null; avgPrice: number | null; winnerBoughtPct: number | null }[];
  engagement: {
    visitsTotal: number;
    quests: { id: string; count: number; pctVisits: number | null }[];
    achievements: { id: string; tier: string; count: number; ngoc: number }[];
    daily: { day: number; count: number; quyt: number }[];
    spin: { rolls: number[]; presses1: number; presses10: number; rolls1: number; rolls10: number; pity: number; limited: number; ngocSpent: number };
  };
  funnel: { cohorts: FunnelRow[]; total: FunnelRow };
  health: {
    visitsByApp: Series[];
    reconnect: number[];
    disconnect: number[];
    errorsPerDay: number[];
    errors: { route: string; status: string; count: number }[];
  };
}

export interface FunnelRow { cohort: string; accounts: number; tut3: number; tut10: number; online1: number; buy1: number; link: number }

// ------------------------------------------------------------------ tiện ích

const num = (v: unknown): number => {
  const x = Number(v);
  return Number.isFinite(x) ? x : 0;
};
const str = (v: unknown): string => (v == null ? '' : String(v));
const sumOf = (a: readonly number[]): number => a.reduce((x, y) => x + y, 0);
const ratio = (a: number, b: number): number | null => (b > 0 ? a / b : null);
const pct = (a: number, b: number): number | null => (b > 0 ? (a * 100) / b : null);

/** Mọi ngày VN của khoảng `n` ngày kết thúc ở hôm nay (theo `now`), cũ → mới. */
export function daysList(now: number, n: number): string[] {
  const out: string[] = [];
  for (let k = n - 1; k >= 0; k--) out.push(vnDay(now - k * DAY_MS));
  return out;
}

const zeros = (n: number): number[] => new Array<number>(n).fill(0);

class Grid {
  private readonly idx = new Map<string, number>();
  constructor(readonly days: readonly string[]) {
    days.forEach((d, i) => this.idx.set(d, i));
  }
  at(r: Row): number | undefined {
    return this.idx.get(str(r.dy));
  }
  /** Tổng `val(r)` theo ngày, chỉ các dòng `keep`. */
  perDay(rows: readonly Row[], keep: (r: Row) => boolean, val: (r: Row) => number): number[] {
    const out = zeros(this.days.length);
    for (const r of rows) {
      const i = this.at(r);
      if (i !== undefined && keep(r)) out[i] += val(r);
    }
    return out;
  }
  /** Một dãy cho mỗi giá trị `keyOf`, xếp theo tổng giảm dần. */
  series(rows: readonly Row[], keyOf: (r: Row) => string, val: (r: Row) => number): Series[] {
    const map = new Map<string, number[]>();
    for (const r of rows) {
      const i = this.at(r);
      if (i === undefined) continue;
      const key = keyOf(r);
      let arr = map.get(key);
      if (arr === undefined) map.set(key, (arr = zeros(this.days.length)));
      arr[i] += val(r);
    }
    return [...map].map(([key, values]) => ({ key, values })).sort((a, b) => sumOf(b.values) - sumOf(a.values) || (a.key < b.key ? -1 : 1));
  }
  /** Trung bình theo ngày = Σnum / Σden. */
  avg(rows: readonly Row[], keep: (r: Row) => boolean, numer: (r: Row) => number, denom: (r: Row) => number): Line {
    const n = this.perDay(rows, keep, numer);
    const d = this.perDay(rows, keep, denom);
    return n.map((x, i) => ratio(x, d[i]));
  }
}

const isEv = (ev: string) => (r: Row): boolean => str(r.ev) === ev;
const count = (r: Row): number => num(r.c);

// ------------------------------------------------------------------ báo cáo

export function buildReport(input: { rows: StatsRows; days: readonly string[]; changes: readonly string[]; now: number; test: boolean }): StatsReport {
  const { rows, days } = input;
  const g = new Grid(days);
  const inWindow = (r: Row): boolean => g.at(r) !== undefined;
  const daily = rows.daily.filter(inWindow);

  const visits = g.perDay(daily, isEv('visit'), count);
  const visitsTotal = sumOf(visits);

  // --- Người chơi mới
  const newPlayers = { byProvider: g.series(daily.filter(isEv('acct_new')), r => str(r.d1) || '?', count), visits };

  // --- Tiền: mỗi (loại tiền, chiều, nguồn) một dãy; trang gom nhóm + chọn màu.
  const moneyMap = new Map<string, MoneySeries>();
  for (const r of daily.filter(isEv('money'))) {
    const cur = str(r.d1), dir = str(r.d2);
    if ((cur !== 'quyt' && cur !== 'ngoc') || (dir !== 'in' && dir !== 'out')) continue;
    const src = str(r.d3) || '?';
    const k = `${cur}|${dir}|${src}`;
    let m = moneyMap.get(k);
    if (m === undefined) moneyMap.set(k, (m = { cur, dir, src, values: zeros(days.length), total: 0, count: 0 }));
    const i = g.at(r)!;
    m.values[i] += num(r.n1);
    m.total += num(r.n1);
    m.count += count(r);
  }
  const money = {
    series: [...moneyMap.values()].sort((a, b) => b.total - a.total || (a.src < b.src ? -1 : 1)),
    avgQuyt: g.avg(daily, isEv('visit'), r => num(r.n1), count),
    avgNgoc: g.avg(daily, isEv('visit'), r => num(r.n2), count),
    items: rows.totals.filter(isEv('buy')).map(r => ({ id: str(r.d1), count: count(r), quyt: num(r.n1) })).sort((a, b) => b.count - a.count || (a.id < b.id ? -1 : 1)),
    topups: rows.totals.filter(isEv('topup')).map(r => ({ id: str(r.d1), count: count(r), ngoc: num(r.n1), doubled: num(r.n2) })).sort((a, b) => b.count - a.count || (a.id < b.id ? -1 : 1)),
  };

  // --- Ván đấu
  const match = daily.filter(isEv('match'));
  const w = rows.wait.filter(inWindow);
  const waitN = g.perDay(w, () => true, count);
  const matches = {
    byMode: g.series(match, r => str(r.d1) || '?', count),
    avgHumans: g.avg(match, () => true, r => num(r.n1), count),
    avgBots: g.avg(match, () => true, r => num(r.n2), count),
    avgDurationSec: g.avg(match, () => true, r => num(r.n3), count),
    leavers: g.perDay(match, () => true, r => num(r.n4)),
    wait: {
      avgSec: g.avg(w, () => true, r => num(r.n1) / 1000, count),
      p90Sec: days.map((d, i) => {
        const r = w.find(x => str(x.dy) === d);
        return r !== undefined && waitN[i] > 0 ? num(r.p90) / 1000 : null;
      }),
      withBotsPct: days.map((d, i) => {
        const r = w.find(x => str(x.dy) === d);
        return r === undefined ? null : pct(num(r.withBots), waitN[i]);
      }),
      samples: waitN,
    },
  };

  // --- Hướng dẫn: màn 1–10 (luôn đủ 10 dòng).
  const tutorial = { levels: [] as StatsReport['tutorial']['levels'] };
  const lvl = (r: Row): number => num(r.d1);
  for (let level = 1; level <= 10; level++) {
    const started = sumOf(rows.totals.filter(r => str(r.ev) === 'tut_start' && lvl(r) === level).map(count));
    const won = sumOf(rows.totals.filter(r => str(r.ev) === 'tut_end' && lvl(r) === level && str(r.d2) === 'won').map(count));
    const lost = sumOf(rows.totals.filter(r => str(r.ev) === 'tut_end' && lvl(r) === level && str(r.d2) === 'lost').map(count));
    const cleared = sumOf(rows.tutClear.filter(r => lvl(r) === level).map(count));
    // Không có điểm "bỏ": bỏ giữa chừng = vào − (thắng + thua).
    tutorial.levels.push({ level, started, won, lost, quit: Math.max(0, started - won - lost), cleared });
  }

  // --- Cân bằng thẻ
  const cards = rows.cards.map(r => ({
    id: str(r.d1),
    matches: count(r),
    offered: num(r.n1),
    unsoldPct: pct(num(r.n2), num(r.n1)),
    avgPrice: ratio(num(r.n3), num(r.n4)),
    winnerBoughtPct: pct(num(r.n5), count(r)),
  })).sort((a, b) => b.matches - a.matches || (a.id < b.id ? -1 : 1));

  // --- Nhiệm vụ / Thành tựu / Quà / Rung Cây
  const dailyClaims = [] as StatsReport['engagement']['daily'];
  for (let day = 1; day <= 7; day++) {
    const rs = rows.totals.filter(r => str(r.ev) === 'daily_claim' && num(r.d1) === day);
    dailyClaims.push({ day, count: sumOf(rs.map(count)), quyt: sumOf(rs.map(r => num(r.n1))) });
  }
  const spin = daily.filter(isEv('spin'));
  const spinOf = (mode: string): Row[] => spin.filter(r => str(r.d1) === mode);
  const engagement = {
    visitsTotal,
    quests: rows.totals.filter(isEv('quest_done')).map(r => ({ id: str(r.d1), count: count(r), pctVisits: pct(count(r), visitsTotal) })).sort((a, b) => b.count - a.count || (a.id < b.id ? -1 : 1)),
    achievements: rows.totals.filter(isEv('ach_claim')).map(r => ({ id: str(r.d1), tier: str(r.d2), count: count(r), ngoc: num(r.n1) }))
      .sort((a, b) => b.count - a.count || (a.id < b.id ? -1 : 1) || (a.tier < b.tier ? -1 : 1)),
    daily: dailyClaims,
    spin: {
      rolls: g.perDay(spin, () => true, r => num(r.n1)),
      presses1: sumOf(spinOf('1').map(count)),
      presses10: sumOf(spinOf('10').map(count)),
      rolls1: sumOf(spinOf('1').map(r => num(r.n1))),
      rolls10: sumOf(spinOf('10').map(r => num(r.n1))),
      pity: sumOf(spin.map(r => num(r.n2))),
      limited: sumOf(spin.map(r => num(r.n3))),
      ngocSpent: sumOf(spin.map(r => num(r.n4))),
    },
  };

  // --- Phễu người mới: theo ngày tạo tài khoản (chỉ các ngày trong khoảng).
  const cohortSet = new Set(days);
  const fr = rows.funnel.filter(r => cohortSet.has(str(r.cohort)));
  const cohorts: FunnelRow[] = days.map(day => {
    const mine = fr.filter(r => str(r.cohort) === day);
    const ms = (name: string): number => sumOf(mine.filter(r => str(r.ev) === 'milestone' && str(r.d1) === name).map(count));
    return { cohort: day, accounts: sumOf(mine.filter(isEv('acct_new')).map(count)), tut3: ms('tut3'), tut10: ms('tut10'), online1: ms('online1'), buy1: ms('buy1'), link: ms('link') };
  });
  const total: FunnelRow = { cohort: '', accounts: 0, tut3: 0, tut10: 0, online1: 0, buy1: 0, link: 0 };
  for (const c of cohorts) {
    total.accounts += c.accounts; total.tut3 += c.tut3; total.tut10 += c.tut10; total.online1 += c.online1; total.buy1 += c.buy1; total.link += c.link;
  }

  // --- Sức khoẻ kỹ thuật
  const err = daily.filter(isEv('error'));
  const errMap = new Map<string, { route: string; status: string; count: number }>();
  for (const r of err) {
    const route = str(r.d1), status = str(r.d2);
    const k = `${route}|${status}`;
    const e = errMap.get(k) ?? { route, status, count: 0 };
    e.count += count(r);
    errMap.set(k, e);
  }
  const health = {
    visitsByApp: g.series(rows.visits, r => str(r.app) || '?', count),
    reconnect: g.perDay(daily, isEv('reconnect'), count),
    disconnect: g.perDay(daily, isEv('disconnect'), count),
    errorsPerDay: g.perDay(err, () => true, count),
    errors: [...errMap.values()].sort((a, b) => b.count - a.count || (a.route < b.route ? -1 : 1)),
  };

  return {
    generatedAt: input.now,
    test: input.test,
    windowDays: days.length,
    days: [...days],
    changes: [...input.changes],
    newPlayers, money, matches, tutorial, cards, engagement,
    funnel: { cohorts, total },
    health,
  };
}
