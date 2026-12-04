// Dòng Analytics Engine giả cho test mục Thống kê (statsReport / statsQuery / trang quản trị): cùng dạng cột như câu SQL ở src/game/statsQuery.ts.
// Số có khi là chuỗi — đúng như Cloudflare trả — để kiểm Number().
import { Row, StatsRows } from '../src/game/statsReport';

/** Một dòng theo ngày: ev, ngày, d1–d3, đếm c, n1–n5. */
export function dailyRow(ev: string, dy: string, d: [string?, string?, string?], c: number, n: number[] = []): Row {
  return { ev, dy, d1: d[0] ?? '', d2: d[1] ?? '', d3: d[2] ?? '', c: String(c), n1: n[0] ?? 0, n2: n[1] ?? 0, n3: n[2] ?? 0, n4: n[3] ?? 0, n5: n[4] ?? 0 };
}

/** Bộ dòng đủ cho cả 8 mục, trải trên `days` (mỗi ngày một ít, tăng dần). */
export function fakeRows(days: readonly string[]): StatsRows {
  const daily: Row[] = [];
  days.forEach((dy, i) => {
    const k = i + 1;
    daily.push(dailyRow('acct_new', dy, ['guest'], 3 * k), dailyRow('acct_new', dy, ['Google'], k));
    daily.push(dailyRow('visit', dy, [], 10 * k, [1000 * 10 * k, 5 * 10 * k, 2 * 10 * k]));
    daily.push(dailyRow('money', dy, ['quyt', 'in', 'tutorial'], 2 * k, [100 * k]));
    daily.push(dailyRow('money', dy, ['quyt', 'in', 'quest'], k, [50 * k]));
    daily.push(dailyRow('money', dy, ['quyt', 'in', 'moiNguon'], 1, [7]));
    daily.push(dailyRow('money', dy, ['quyt', 'out', 'shop'], k, [300 * k]));
    daily.push(dailyRow('money', dy, ['ngoc', 'in', 'ach'], k, [2 * k]));
    daily.push(dailyRow('money', dy, ['ngoc', 'out', 'gacha'], k, [10 * k]));
    daily.push(dailyRow('money', dy, ['xu', 'in', 'x'], 1, [999]));   // loại tiền lạ → bỏ
    daily.push(dailyRow('match', dy, ['quick', '4'], 4 * k, [4 * k * 3, 4 * k, 4 * k * 120, k]));
    daily.push(dailyRow('match', dy, ['bots', '4'], k, [k, k * 3, k * 60, 0]));
    daily.push(dailyRow('spin', dy, ['1'], 2 * k, [2 * k, 0, k, 0, 0]));
    daily.push(dailyRow('spin', dy, ['10'], k, [10 * k, 1, 0, 30 * k, 0]));
    daily.push(dailyRow('reconnect', dy, ['quick'], k));
    daily.push(dailyRow('disconnect', dy, ['quick'], 2 * k));
    daily.push(dailyRow('error', dy, ['/v1/state', '500'], k));
    daily.push(dailyRow('error', dy, ['/v1/mm', 'throw'], 1));
  });
  daily.push(dailyRow('visit', '2000-01-01', [], 99));   // ngoài khoảng → bỏ

  const totals: Row[] = [
    dailyRow('buy', '', ['itm_a'], 5, [500]), dailyRow('buy', '', ['itm_b'], 9, [1800]),
    dailyRow('topup', '', ['pack1'], 4, [400, 1]),
    dailyRow('quest_done', '', ['dq1'], 20), dailyRow('quest_done', '', ['dq2'], 5),
    dailyRow('ach_claim', '', ['ach1', '1'], 7, [14]), dailyRow('ach_claim', '', ['ach1', '2'], 3, [9]),
    dailyRow('daily_claim', '', ['1'], 30, [3000]), dailyRow('daily_claim', '', ['3'], 10, [2000]),
    dailyRow('tut_start', '', ['1'], 50), dailyRow('tut_end', '', ['1', 'won'], 30), dailyRow('tut_end', '', ['1', 'lost'], 10),
    dailyRow('tut_start', '', ['2'], 20), dailyRow('tut_end', '', ['2', 'won'], 12), dailyRow('tut_end', '', ['2', 'lost'], 9),   // thắng + thua > vào → bỏ = 0
  ];
  const cards: Row[] = [
    { d1: 'c_01', c: 40, n1: 60, n2: 6, n3: 1500, n4: 54, n5: 10 },
    { d1: 'c_02', c: 10, n1: 10, n2: 10, n3: 0, n4: 0, n5: 0 },   // không ai mua → giá TB null
    { d1: 'c_03', c: '20', n1: '25', n2: '5', n3: '800', n4: '20', n5: '5' },
  ];
  const lastDays = days.slice(-3);
  const funnel: Row[] = [];
  lastDays.forEach((cohort, i) => {
    funnel.push({ ev: 'acct_new', cohort, d1: 'guest', c: 10 * (i + 1), n1: 0, n2: 0, n3: 0, n4: 0, n5: 0 });
    funnel.push({ ev: 'milestone', cohort, d1: 'tut3', c: 5 * (i + 1) });
    funnel.push({ ev: 'milestone', cohort, d1: 'link', c: i + 1 });
  });
  funnel.push({ ev: 'acct_new', cohort: '2000-01-01', d1: 'guest', c: 500 });   // cohort ngoài khoảng → bỏ
  const wait: Row[] = days.map((dy, i) => ({ dy, c: 10, n1: 10 * (4000 + 100 * i), n2: 10, n3: 0, n4: 0, n5: 0, p90: 9000, withBots: 4 }));
  wait.pop();   // ngày cuối không có người chờ → null
  const visits: Row[] = [];
  days.forEach((dy, i) => {
    visits.push({ dy, app: '0.2.0', c: 8 * (i + 1) }, { dy, app: '0.10.1', c: i + 1 }, { dy, app: '', c: 1 });
  });
  const tutClear: Row[] = [{ d1: '1', c: 100 }, { d1: '2', c: '60' }, { d1: '3', c: 20 }];
  return { daily, totals, cards, funnel, wait, visits, tutClear };
}
