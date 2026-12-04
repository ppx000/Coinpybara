// Dòng Analytics Engine → báo cáo Thống kê (src/game/statsReport.ts, Docs/KeHoach_ThongKe.md Đợt 7): từng mục của 8 mục + danh sách ngày.
import { test } from 'node:test';
import assert from 'node:assert/strict';
import { StatsReport, buildReport, daysList } from '../src/game/statsReport';
import { fakeRows } from './statsFixture';
import { T0 } from './helpers';

const days = daysList(T0, 7);
const mk = (over: Partial<Parameters<typeof buildReport>[0]> = {}): StatsReport =>
  buildReport({ rows: fakeRows(days), days, changes: [days[2]], now: T0, test: false, ...over });
const sum = (a: readonly (number | null)[]): number => a.reduce<number>((x, y) => x + (y ?? 0), 0);

test('daysList: đủ n ngày VN liên tiếp, cũ → mới, ngày cuối là hôm nay', () => {
  const d30 = daysList(T0, 30);
  assert.equal(d30.length, 30);
  assert.equal(new Set(d30).size, 30);
  assert.deepEqual([...d30].sort(), d30);
  assert.equal(daysList(T0, 7).at(-1), d30.at(-1));
  assert.match(d30[0], /^\d{4}-\d{2}-\d{2}$/);
});

test('khung báo cáo: generatedAt, test, windowDays, days, changes; mọi dãy dài đúng bằng số ngày', () => {
  const r = mk();
  assert.equal(r.generatedAt, T0);
  assert.equal(r.test, false);
  assert.equal(r.windowDays, 7);
  assert.deepEqual(r.days, days);
  assert.deepEqual(r.changes, [days[2]]);
  for (const s of [...r.newPlayers.byProvider, ...r.health.visitsByApp, ...r.matches.byMode, ...r.money.series]) assert.equal(s.values.length, 7);
  for (const a of [r.newPlayers.visits, r.money.avgQuyt, r.matches.leavers, r.matches.wait.avgSec, r.health.reconnect, r.engagement.spin.rolls]) assert.equal(a.length, 7);
  // JSON được (không NaN / Infinity / undefined lọt vào).
  assert.doesNotThrow(() => JSON.stringify(r));
});

test('Người chơi mới: tài khoản mới theo cách đăng nhập (xếp tổng giảm dần) + người vào game mỗi ngày; dòng ngoài khoảng bị bỏ', () => {
  const r = mk();
  assert.deepEqual(r.newPlayers.byProvider.map(s => s.key), ['guest', 'Google']);
  assert.deepEqual(r.newPlayers.byProvider[0].values, [3, 6, 9, 12, 15, 18, 21]);
  assert.deepEqual(r.newPlayers.visits, [10, 20, 30, 40, 50, 60, 70]);   // dòng visit 2000-01-01 (99) không vào
});

test('Tiền: dãy theo (loại tiền, chiều, nguồn); loại tiền lạ bỏ; số dư trung bình = Σn / Σc của điểm visit', () => {
  const r = mk();
  const find = (cur: string, dir: string, src: string) => r.money.series.find(m => m.cur === cur && m.dir === dir && m.src === src)!;
  assert.deepEqual(find('quyt', 'in', 'tutorial').values, [100, 200, 300, 400, 500, 600, 700].map((v, i) => v * 1 + 0 * i));
  assert.equal(find('quyt', 'in', 'tutorial').total, 2800);
  assert.equal(find('quyt', 'in', 'tutorial').count, 2 * 28);
  assert.equal(find('quyt', 'out', 'shop').total, 300 * 28);
  assert.equal(find('ngoc', 'out', 'gacha').total, 10 * 28);
  assert.equal(find('quyt', 'in', 'moiNguon').src, 'moiNguon');   // nguồn lạ vẫn giữ nguyên mã (trang gom vào "Khác")
  assert.equal(r.money.series.some(m => (m.cur as string) === 'xu'), false);
  assert.ok(r.money.series.every((m, i, a) => i === 0 || a[i - 1].total >= m.total), 'xếp theo tổng giảm dần');
  assert.deepEqual(r.money.avgQuyt, new Array(7).fill(1000));   // 1000·10k / 10k
  assert.deepEqual(r.money.avgNgoc, new Array(7).fill(5));
  assert.deepEqual(r.money.items.map(i => i.id), ['itm_b', 'itm_a']);
  assert.deepEqual(r.money.items[0], { id: 'itm_b', count: 9, quyt: 1800 });
  assert.deepEqual(r.money.topups, [{ id: 'pack1', count: 4, ngoc: 400, doubled: 1 }]);
});

test('Tiền: ngày không có điểm visit → số dư trung bình null', () => {
  const rows = fakeRows(days);
  rows.daily = rows.daily.filter(r => !(r.ev === 'visit' && r.dy === days[3]));
  const r = mk({ rows });
  assert.equal(r.money.avgQuyt[3], null);
  assert.equal(r.money.avgQuyt[2], 1000);
});

test('Ván đấu: số ván theo kiểu, người thật / máy / độ dài trung bình theo ván, người rời; chờ ghép bàn trung bình + mức 90% + % thêm máy', () => {
  const r = mk();
  const m = r.matches;
  assert.deepEqual(m.byMode.map(s => s.key), ['quick', 'bots']);
  assert.deepEqual(m.byMode[0].values, [4, 8, 12, 16, 20, 24, 28]);
  // ngày 1: quick 4 ván (12 người, 4 máy, 480 s), bots 1 ván (1 người, 3 máy, 60 s) → 13/5 người, 7/5 máy, 540/5 s
  assert.equal(m.avgHumans[0], 13 / 5);
  assert.equal(m.avgBots[0], 7 / 5);
  assert.equal(m.avgDurationSec[0], 540 / 5);
  assert.deepEqual(m.leavers, [1, 2, 3, 4, 5, 6, 7]);
  // wait: n1 = tổng ms → giây, ngày cuối không có dòng
  assert.equal(m.wait.avgSec[0], 4);
  assert.equal(m.wait.p90Sec[0], 9);
  assert.equal(m.wait.withBotsPct[0], 40);
  assert.equal(m.wait.samples[0], 10);
  assert.equal(m.wait.avgSec[6], null);
  assert.equal(m.wait.p90Sec[6], null);
  assert.equal(m.wait.withBotsPct[6], null);
  assert.equal(m.wait.samples[6], 0);
});

test('Hướng dẫn: đủ màn 1–10; bỏ giữa chừng = vào − thắng − thua (không âm); Đã qua từ tut_clear', () => {
  const lv = mk().tutorial.levels;
  assert.equal(lv.length, 10);
  assert.deepEqual(lv[0], { level: 1, started: 50, won: 30, lost: 10, quit: 10, cleared: 100 });
  assert.deepEqual(lv[1], { level: 2, started: 20, won: 12, lost: 9, quit: 0, cleared: 60 });   // chuỗi '60' → 60
  assert.deepEqual(lv[2], { level: 3, started: 0, won: 0, lost: 0, quit: 0, cleared: 20 });
  assert.deepEqual(lv[9], { level: 10, started: 0, won: 0, lost: 0, quit: 0, cleared: 0 });
});

test('Cân bằng thẻ: không ai mua %, giá thắng TB, % người về nhất có mua; chia cho 0 → null; xếp theo số ván giảm dần', () => {
  const c = mk().cards;
  assert.deepEqual(c.map(x => x.id), ['c_01', 'c_03', 'c_02']);
  assert.deepEqual(c[0], { id: 'c_01', matches: 40, offered: 60, unsoldPct: 10, avgPrice: 1500 / 54, winnerBoughtPct: 25 });
  assert.equal(c[1].unsoldPct, 20);          // 5 / 25
  assert.equal(c[1].avgPrice, 40);           // 800 / 20
  assert.equal(c[1].winnerBoughtPct, 25);    // 5 / 20
  assert.equal(c[2].unsoldPct, 100);
  assert.equal(c[2].avgPrice, null);         // không ai thắng → không có giá
  assert.equal(c[2].winnerBoughtPct, 0);
});

test('Nhiệm vụ / Thành tựu / Quà / Rung Cây', () => {
  const e = mk().engagement;
  assert.equal(e.visitsTotal, 280);
  assert.deepEqual(e.quests[0], { id: 'dq1', count: 20, pctVisits: (20 * 100) / 280 });
  assert.deepEqual(e.achievements, [{ id: 'ach1', tier: '1', count: 7, ngoc: 14 }, { id: 'ach1', tier: '2', count: 3, ngoc: 9 }]);
  assert.equal(e.daily.length, 7);
  assert.deepEqual(e.daily[0], { day: 1, count: 30, quyt: 3000 });
  assert.deepEqual(e.daily[1], { day: 2, count: 0, quyt: 0 });
  assert.deepEqual(e.daily[2], { day: 3, count: 10, quyt: 2000 });
  // spin: '1' → 2k bấm, 2k lượt, k trúng giới hạn; '10' → k bấm, 10k lượt, 1 nổ, 30k Ngọc (k = 1..7, Σk = 28)
  assert.equal(e.spin.presses1, 56);
  assert.equal(e.spin.presses10, 28);
  assert.equal(e.spin.rolls1, 56);
  assert.equal(e.spin.rolls10, 280);
  assert.equal(e.spin.pity, 7);
  assert.equal(e.spin.limited, 28);
  assert.equal(e.spin.ngocSpent, 840);
  assert.deepEqual(e.spin.rolls, [12, 24, 36, 48, 60, 72, 84]);
});

test('Phễu người mới: theo ngày tạo tài khoản (chỉ ngày trong khoảng) + dòng tổng', () => {
  const f = mk().funnel;
  assert.equal(f.cohorts.length, 7);
  assert.deepEqual(f.cohorts[4], { cohort: days[4], accounts: 10, tut3: 5, tut10: 0, online1: 0, buy1: 0, link: 1 });
  assert.deepEqual(f.cohorts[6], { cohort: days[6], accounts: 30, tut3: 15, tut10: 0, online1: 0, buy1: 0, link: 3 });
  assert.equal(f.cohorts[0].accounts, 0);
  assert.deepEqual(f.total, { cohort: '', accounts: 60, tut3: 30, tut10: 0, online1: 0, buy1: 0, link: 6 });   // cohort 2000-01-01 (500) không tính
});

test('Sức khoẻ kỹ thuật: bản app theo ngày, mất kết nối / vào lại, lỗi theo ngày + theo đường gọi', () => {
  const h = mk().health;
  assert.deepEqual(h.visitsByApp.map(s => s.key), ['0.2.0', '0.10.1', '?']);   // xếp theo tổng ('?' = bản app không rõ); trang tự sắp theo bản
  assert.deepEqual(h.visitsByApp[0].values, [8, 16, 24, 32, 40, 48, 56]);
  assert.deepEqual(h.reconnect, [1, 2, 3, 4, 5, 6, 7]);
  assert.deepEqual(h.disconnect, [2, 4, 6, 8, 10, 12, 14]);
  assert.deepEqual(h.errorsPerDay, [2, 3, 4, 5, 6, 7, 8]);
  assert.deepEqual(h.errors, [{ route: '/v1/state', status: '500', count: 28 }, { route: '/v1/mm', status: 'throw', count: 7 }]);
});

test('báo cáo rỗng: không dòng nào → mọi dãy 0 / null, không ném', () => {
  const empty = { daily: [], totals: [], cards: [], funnel: [], wait: [], visits: [], tutClear: [] };
  const r = buildReport({ rows: empty, days, changes: [], now: T0, test: true });
  assert.equal(r.test, true);
  assert.equal(sum(r.newPlayers.visits), 0);
  assert.equal(r.money.series.length, 0);
  assert.deepEqual(r.money.avgQuyt, new Array(7).fill(null));
  assert.equal(r.cards.length, 0);
  assert.equal(r.tutorial.levels.length, 10);
  assert.equal(r.funnel.total.accounts, 0);
  assert.equal(r.engagement.quests.length, 0);
  assert.deepEqual(r.health.errors, []);
});
