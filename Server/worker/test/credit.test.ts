// Tính ván xong vào nhiệm vụ / thành tựu / hạng (Đợt 3 — economy/credit.ts, StateService.creditMatch, matchSettlements): không tính hai lần
// theo matchId, tài khoản chưa có state bị bỏ qua, Chơi với máy tính (quyết định 11), Hướng dẫn không tính, Rời ván tính tới lúc rời.
import { test } from 'node:test';
import assert from 'node:assert/strict';
import { CREDITED_MAX, MONEY_MAX, clampMoney } from '../src/game/economy/state';
import { creditMatch, matchSettlements } from '../src/game/economy/credit';
import { SeatStats } from '../src/game/economy/matchStats';
import { StateService } from '../src/game/economy/stateService';
import { MatchHost } from '../src/game/matchHost';
import { addDays, config, FakeKv, newService, stateWith, vnTime } from './ecoHelpers';
import { ME, onlineRecord, openSolo, playSolo, runOnline } from './playHelpers';
import { T0, seededRand } from './helpers';

const DAY = '2026-12-04';
const NOW = vnTime(DAY, 20);

const stats = (p: Partial<SeatStats> = {}): SeatStats => ({
  played: true, won: false, rank: 3, auctionsWon: 0, mysteryBought: 0, relicDiceRolled: 0, relicsGained: 0, minigamesPlayed: 0,
  coinsHeldMax: 0, everJailed: false, jailWinner: false, ...p,
});

test('creditMatch: cộng đủ bộ đếm Hằng ngày + tích luỹ, số liệu hồ sơ, xu lớn nhất, hạng, thắng-từng-tù', () => {
  const s = creditMatch(stateWith(), config, 'm_a', stats({
    won: true, rank: 1, auctionsWon: 4, mysteryBought: 1, relicDiceRolled: 7, relicsGained: 6, minigamesPlayed: 2, coinsHeldMax: 18, everJailed: true, jailWinner: true,
  }), NOW);
  const t = s.quest.total, d = s.quest.daily;
  assert.deepEqual(
    [t.NormalGamePlayed, t.NormalGameWon, t.JailWinner, t.AuctionWon, t.MysteryBought, t.RelicDiceRolled, t.RelicGained, t.MinigamePlayed],
    [1, 1, 1, 4, 1, 7, 6, 2]);
  assert.deepEqual([d.NormalGamePlayed, d.AuctionWon, d.RelicGained], [1, 4, 6]);
  assert.equal(s.quest.day, DAY);
  assert.equal(s.ach.coinsMax, 18);
  assert.deepEqual(s.stats, { played: 1, wins: 1, relics: 6, auctions: 4 });
  assert.deepEqual(s.recentRanks, [1]);
  assert.deepEqual(s.credited, ['m_a']);
  // Nhiệm vụ Hằng ngày xong ngay: d_bid (3 phiên), d_dice (6), d_relic (3), d_mys (1), d_mini (1) = 5 nhiệm vụ; d_play cần 2 ván.
  assert.equal(t.DailyQuestsDone, 5);
  assert.deepEqual([...s.quest.dailyCounted].sort(), ['d_bid', 'd_dice', 'd_mini', 'd_mys', 'd_relic']);
});

test('creditMatch: người thua không có thắng / jailWinner; ván không "played" (Rời sớm) không cộng gì ngoài sự kiện, không ghi hạng', () => {
  const s = creditMatch(stateWith(), config, 'm_a', stats({ won: false, rank: 4 }), NOW);
  assert.equal(s.quest.total.NormalGameWon, undefined);
  assert.equal(s.quest.total.JailWinner, undefined);
  assert.deepEqual(s.stats, { played: 1, wins: 0, relics: 0, auctions: 0 });
  const none = creditMatch(stateWith(), config, 'm_b', stats({ played: false, rank: 0 }), NOW);
  assert.equal(none.quest.total.NormalGamePlayed, undefined);
  assert.deepEqual(none.recentRanks, []);
  assert.deepEqual(none.stats, { played: 0, wins: 0, relics: 0, auctions: 0 });
});

test('creditMatch: hạng gần đây giữ 5 ván (cũ trước); mã ván đã tính thì trả nguyên state; danh sách mã giữ CREDITED_MAX', () => {
  let s = stateWith();
  for (let i = 1; i <= 7; i++) s = creditMatch(s, config, `m_${i}`, stats({ rank: 1 + (i % 4) }), NOW);
  assert.deepEqual(s.recentRanks, [4, 1, 2, 3, 4], 'hạng 7 ván là 2,3,4,1,2,3,4 → giữ 5 ván cuối');
  assert.equal(s.stats.played, 7);
  assert.equal(creditMatch(s, config, 'm_7', stats({ rank: 1, relicsGained: 99 }), NOW), s, 'cùng matchId: cùng tham chiếu, không cộng');
  for (let i = 8; i <= 30; i++) s = creditMatch(s, config, `m_${i}`, stats(), NOW);
  assert.equal(s.credited!.length, CREDITED_MAX);
  assert.equal(s.credited![CREDITED_MAX - 1], 'm_30');
});

test('creditMatch: qua 0 giờ VN thì bộ đếm Hằng ngày làm mới theo ngày của ván, tích luỹ giữ; DailyQuestsDone không tính lại', () => {
  let s = creditMatch(stateWith(), config, 'm_1', stats({ relicsGained: 3 }), NOW);   // d_relic xong
  assert.equal(s.quest.total.DailyQuestsDone, 1);
  s = creditMatch(s, config, 'm_2', stats({ relicsGained: 1 }), vnTime(addDays(DAY, 1), 0, 0, 1));
  assert.equal(s.quest.day, addDays(DAY, 1));
  assert.equal(s.quest.daily.RelicGained, 1, 'ngày mới: chỉ phần của ván mới');
  assert.equal(s.quest.total.RelicGained, 4);
  assert.equal(s.quest.total.DailyQuestsDone, 1, 'd_relic hôm nay chưa đủ 3');
  s = creditMatch(s, config, 'm_3', stats({ relicsGained: 2 }), vnTime(addDays(DAY, 1), 5));
  assert.equal(s.quest.total.DailyQuestsDone, 3, 'ngày mới: xong lại d_relic (3 bảo vật) và d_play (2 ván) → +2');
});

test('clampMoney: quá MONEY_MAX thì kẹp + ghi log (khoản máy chủ tự cộng), không quá thì trả nguyên', () => {
  const s = stateWith();
  assert.equal(clampMoney(s, 'x'), s);
  const warns: string[] = [];
  const old = console.warn;
  console.warn = (m: string) => { warns.push(String(m)); };
  try {
    const c = clampMoney({ ...s, quyt: MONEY_MAX + 500, ngoc: MONEY_MAX - 1 }, 'thử');
    assert.deepEqual([c.quyt, c.ngoc], [MONEY_MAX, MONEY_MAX - 1]);
  } finally { console.warn = old; }
  assert.equal(warns.length, 1);
  assert.match(warns[0], /thử/);
});

// ============================================================
//  PlayerDO ↔ StateService.creditMatch (kho giả)
// ============================================================

test('StateService.creditMatch: một lần đọc + một lần ghi (rev + 1); báo lại cùng matchId → duplicate, không ghi thêm', async () => {
  const { kv, svc } = await newService();
  kv.puts = 0;
  const rev0 = kv.state.rev;
  assert.equal(await svc.creditMatch('m_x', stats({ won: true, rank: 1, relicsGained: 6 }), NOW), 'credited');
  assert.equal(kv.puts, 1);
  assert.equal(kv.state.rev, rev0 + 1);
  assert.equal(kv.state.quest.total.NormalGameWon, 1);
  assert.equal(await svc.creditMatch('m_x', stats({ won: true, rank: 1, relicsGained: 6 }), NOW), 'duplicate');
  assert.equal(kv.puts, 1);
  assert.equal(kv.state.stats.wins, 1);
  assert.equal(kv.state.quest.total.RelicGained, 6, 'không cộng lần hai');
});

test('chuyển tiếp: tài khoản CHƯA có state (app cũ) bị bỏ qua, không lỗi, không tự tạo state', async () => {
  const kv = new FakeKv();
  const svc = new StateService(kv, seededRand(1), config);
  assert.equal(await svc.creditMatch('m_x', stats(), NOW), 'noState');
  assert.equal(await svc.tutorialResult({ matchId: 'm_t', level: 3, won: true, lost: false, at: NOW }, NOW), 'noState');
  assert.equal(kv.puts, 0);
  assert.equal(kv.data.size, 0);
});

test('tài khoản vừa xoá: bỏ qua, không ghi', async () => {
  const { kv, svc } = await newService();
  await svc.markDeleted(NOW);
  const before = kv.puts;
  assert.equal(await svc.creditMatch('m_x', stats(), NOW + 1000), 'deleted');
  assert.equal(kv.puts, before);
});

test('creditMatch qua dịch vụ: kết quả làm state hỏng thì KHÔNG ghi, trả internal (lỗi log, không ném)', async () => {
  const { kv, svc } = await newService();
  const errors: string[] = [];
  const old = console.error;
  console.error = (m: string) => { errors.push(String(m)); };
  try {
    kv.puts = 0;
    assert.equal(await svc.creditMatch('m_x', stats({ coinsHeldMax: 2_000_000 }), NOW), 'internal');   // coinsMax quá giới hạn kiểm bất biến
  } finally { console.error = old; }
  assert.equal(kv.puts, 0);
  assert.equal(errors.length, 1);
  assert.equal(kv.state.quest.total.NormalGamePlayed, undefined);
});

// ============================================================
//  Việc cuối ván: ai được tính gì
// ============================================================

test('Chơi với máy xong (quyết định 11): người chơi ghế 0 được tính, bot không; số liệu khớp ván', () => {
  const h = openSolo({ mode: 'bots', players: 3 }, 11);
  playSolo(h, 11);
  const result = h.getResult()!;
  const list = matchSettlements(h, result, config);
  assert.equal(list.length, 1);
  const c = list[0];
  assert.ok(c.kind === 'credit');
  assert.equal(c.uid, ME.uid);
  assert.equal(c.matchId, 'm_solo0000000');
  assert.equal(c.stats.played, true);
  assert.equal(c.stats.won, result.winner === 0);
  assert.equal(c.stats.rank, result.ranks.find(r => r.seat === 0)!.rank);
  assert.equal(c.stats.auctionsWon, h.events.filter(e => e.type === 'AuctionWon' && e.player === 0).length);
});

test('ván Hướng dẫn: KHÔNG tính nhiệm vụ; chỉ ghế 0 có kết quả Hướng dẫn', () => {
  const h = openSolo({ mode: 'tutorial', level: 10 }, 3);
  playSolo(h, 3);
  const list = matchSettlements(h, h.getResult()!, config);
  assert.equal(list.length, 1);
  assert.equal(list[0].kind, 'tutorial');
  assert.equal(list.filter(x => x.kind === 'credit').length, 0);
});

test('ván online: mọi người thật được tính (kể cả người đã Rời ván và người vắng), bot không; người Rời ván không thắng', () => {
  const h = MatchHost.create(onlineRecord(['u0', 'u1', null, 'u3'], 9), T0, seededRand(9));
  for (const u of ['u0', 'u1', 'u3']) h.connect(u, T0);
  let left = false;
  runOnline(h, () => { if (!left && h.events.length > 50) { left = true; h.leave('u1', T0 + 9_000); } });
  const result = h.getResult()!;
  const list = matchSettlements(h, result, config);
  assert.deepEqual(list.map(x => x.uid), ['u0', 'u1', 'u3']);
  const by = Object.fromEntries(list.map(x => [x.uid, x]));
  for (const x of list) assert.ok(x.kind === 'credit');
  assert.equal((by.u1 as { stats: SeatStats }).stats.won, false);
  assert.equal((by.u1 as { stats: SeatStats }).stats.played, true);
  for (const u of ['u0', 'u3']) {
    const seat = u === 'u0' ? 0 : 3;
    assert.equal((by[u] as { stats: SeatStats }).stats.won, result.winner === seat);
  }
});

test('Chơi với máy: kết quả → creditMatch → nhiệm vụ "chơi 2 ván" xong sau ván thứ hai (qua dịch vụ, mã ván khác nhau)', async () => {
  const { kv, svc } = await newService();
  for (const [i, id] of ['m_solo0000001', 'm_solo0000002'].entries()) {
    const h = openSolo({ mode: 'bots', players: 2 }, 20 + i, id);
    playSolo(h, 20 + i);
    for (const t of matchSettlements(h, h.getResult()!, config)) {
      if (t.kind === 'credit') assert.equal(await svc.creditMatch(t.matchId, t.stats, NOW + i), 'credited');
    }
  }
  assert.equal(kv.state.quest.total.NormalGamePlayed, 2);
  assert.ok(kv.state.quest.dailyCounted.includes('d_play'));
  assert.equal(kv.state.stats.played, 2);
  assert.equal(kv.state.recentRanks.length, 2);
});
