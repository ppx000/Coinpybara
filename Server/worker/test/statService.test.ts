// StateService + thống kê (Docs/KeHoach_ThongKe.md Đợt 6): điểm đi ra qua đầu ra được tiêm vào, mốc phễu nằm trong CÙNG lần put, lệnh bị từ chối / không đổi gì
// không phát sinh điểm, số bản cấu hình lấy từ CHÍNH lần đọc cấu hình của thao tác, thống kê lỗi không làm hỏng thao tác.
import { test } from 'node:test';
import assert from 'node:assert/strict';
import { DAY_MS } from '../src/game/economy/clock';
import { StatsOut, StateService, STATE_KEY } from '../src/game/economy/stateService';
import { State } from '../src/game/economy/state';
import { SeatStats } from '../src/game/economy/matchStats';
import { StatClient, StatContext, StatPoint } from '../src/game/stats';
import { FakeKv, config } from './ecoHelpers';
import { T0, seededRand } from './helpers';

interface Got { points: StatPoint[]; ctx: StatContext; now: number }

function rig(version: number | null = 777) {
  const kv = new FakeKv();
  const got: Got[] = [];
  const out: StatsOut = (points, ctx, now) => { got.push({ points: [...points], ctx, now }); };
  const source = version == null ? config : async () => ({ cfg: config, version });
  const svc = new StateService(kv, seededRand(7), source, undefined, out);
  const events = () => got.flatMap(g => g.points.map(p => p.event));
  return { kv, svc, got, events };
}

const phone: StatClient = { test: false, platform: 'Android', app: '0.2.0' };
const stats = (over: Partial<SeatStats> = {}): SeatStats => ({
  played: true, won: false, rank: 2, auctionsWon: 0, mysteryBought: 0, relicDiceRolled: 0, relicsGained: 0, minigamesPlayed: 0,
  coinsHeldMax: 0, everJailed: false, jailWinner: false, ...over,
});
let n = 0;
const rid = () => `stat-req-${String(++n).padStart(6, '0')}`;
/** Sửa state đang cất trong kho giả (dựng tình huống). */
function patch(kv: FakeKv, p: Partial<State>): void { kv.data.set(STATE_KEY, { ...kv.state, ...p }); }

test('initState: acct_new + visit mang đúng máy và số bản cấu hình; gọi lại (không tạo mới) không ghi thêm điểm', async () => {
  const { svc, got, events } = rig();
  const r = await svc.initState(T0, 'Google', phone);
  assert.ok(r.ok && r.created === true);
  assert.deepEqual(events(), ['acct_new', 'visit']);
  assert.deepEqual(got[0].ctx, { client: phone, configVersion: 777 });
  assert.equal(got[0].points[0].d?.[0], 'Google');
  assert.equal(got[0].now, T0);
  await svc.initState(T0 + 1000, 'Google', phone);
  assert.equal(got.length, 1);
});

test('không có đầu ra thống kê (mặc định) hoặc nguồn cấu hình không kèm số bản: chạy bình thường, bản cấu hình = null / máy = không biết', async () => {
  const plain = new StateService(new FakeKv(), seededRand(7), config);
  assert.ok((await plain.initState(T0)).ok);
  const { svc, got } = rig(null);
  await svc.initState(T0);
  assert.deepEqual(got[0].ctx, { client: { test: false, platform: '', app: '' }, configVersion: null });
});

test('getState: lần vào đầu ngày mới → visit (ngày 0 không đếm lại sau init), lần sau trong ngày không điểm', async () => {
  const { svc, got, events } = rig();
  await svc.initState(T0, null, phone);
  got.length = 0;
  await svc.getState(T0 + 60_000, phone);   // cùng ngày tạo: init đã tính
  assert.deepEqual(events(), []);
  await svc.getState(T0 + DAY_MS, phone);   // sang ngày 1
  assert.deepEqual(got.map(g => g.points.map(p => [p.event, p.n])), [[['visit', [0, 0, 1]]]]);
  await svc.getState(T0 + DAY_MS + 5_000, phone);
  assert.equal(got.length, 1, 'cùng ngày: không ghi gì, không điểm');
});

test('lệnh mua: điểm đi sau khi put; mốc buy1 nằm trong state đã ghi và KHÔNG lộ ra app; mua lần hai không mốc', async () => {
  const { kv, svc, got } = rig();
  await svc.initState(T0, null, phone);
  patch(kv, { quyt: 2000 });
  got.length = 0;
  const putsBefore = kv.puts;
  const r = await svc.command('buy', { itemId: 'dice_bac_ha', expect: { currency: 'quyt', price: 400 } }, rid(), T0, 'u1', false, phone);
  assert.ok(r.ok);
  assert.equal(kv.puts - putsBefore, 1, 'MỘT lần ghi, mốc nằm trong đó');
  assert.deepEqual(kv.state.statMarks, ['buy1']);
  assert.equal('statMarks' in (r.ok ? r.state : {}), false);
  assert.deepEqual(got.flatMap(g => g.points.map(p => p.event)), ['money', 'buy', 'milestone']);
  assert.deepEqual(got[0].ctx.client, phone);

  got.length = 0;
  await svc.command('buy', { itemId: 'dice_bac_ha', expect: { currency: 'quyt', price: 400 } }, rid(), T0 + 1, 'u1', false, phone);   // đã có → owned
  assert.equal(got.length, 0, 'bị từ chối: không điểm');
  const other = config.shop.items.find(i => !i.ownedByDefault && !i.locked && !i.hidden && i.id !== 'dice_bac_ha' && i.price > 0 && i.price <= 1000)!;
  const r2 = await svc.command('buy', { itemId: other.id, expect: { currency: 'quyt', price: other.price } }, rid(), T0 + 2, 'u1', false, phone);
  assert.ok(r2.ok, JSON.stringify(r2));
  assert.ok(!got.some(g => g.points.some(p => p.event === 'milestone')), 'mốc buy1 chỉ một lần');
});

test('lệnh bị từ chối / không đổi gì / gửi lại cùng reqId: không điểm, không ghi', async () => {
  const { kv, svc, got } = rig();
  await svc.initState(T0, null, phone);
  got.length = 0;
  const puts0 = kv.puts;
  const poor = await svc.command('buy', { itemId: 'dice_bac_ha', expect: { currency: 'quyt', price: 400 } }, rid(), T0, 'u1', false, phone);
  assert.ok(!poor.ok && poor.code === 'insufficient');
  assert.ok(!(await svc.command('nopeOp', {}, rid(), T0, 'u1', false, phone)).ok);
  assert.ok(!(await svc.command('equip', { itemId: 'khong-co' }, rid(), T0, 'u1', false, phone)).ok);
  assert.equal(kv.puts, puts0, 'bị từ chối: không ghi');
  assert.equal(got.length, 0, 'bị từ chối: không điểm');
  const again = rid();
  patch(kv, { quyt: 2000 });
  await svc.command('buy', { itemId: 'dice_bac_ha', expect: { currency: 'quyt', price: 400 } }, again, T0, 'u1', false, phone);
  got.length = 0;
  const puts1 = kv.puts;
  const replay = await svc.command('buy', { itemId: 'dice_bac_ha', expect: { currency: 'quyt', price: 400 } }, again, T0 + 5, 'u1', false, phone);
  assert.ok(replay.ok);
  assert.equal(got.length, 0, 'gửi lại cùng reqId: trả kết quả cũ, không điểm');
  assert.equal(kv.puts, puts1, 'gửi lại cùng reqId: không ghi');
});

test('creditMatch: ván online → mốc online1 một lần; Chơi với máy → không; trùng matchId → không tính lại', async () => {
  const { kv, svc, got, events } = rig();
  await svc.initState(T0, null, phone);
  got.length = 0;
  assert.equal(await svc.creditMatch('m_a', stats(), T0, false, phone), 'credited');
  assert.ok(!events().includes('milestone'), 'ván với máy không phải ván online');
  assert.equal(await svc.creditMatch('m_b', stats(), T0 + 10, true, phone), 'credited');
  assert.equal(events().filter(e => e === 'milestone').length, 1);
  assert.deepEqual(kv.state.statMarks, ['online1']);
  const n0 = got.length;
  assert.equal(await svc.creditMatch('m_b', stats(), T0 + 20, true, phone), 'duplicate');
  assert.equal(await svc.creditMatch('m_c', stats(), T0 + 30, true, phone), 'credited');
  assert.equal(got.length, n0, 'ván online thứ hai: không còn mốc');
});

test('creditMatch: nhiệm vụ Hằng ngày vừa xong → quest_done (chỉ một lần mỗi ngày)', async () => {
  const { svc, got } = rig();
  await svc.initState(T0, null, phone);
  got.length = 0;
  await svc.creditMatch('m_1', stats(), T0, false, phone);   // 1 ván: d_play cần 2
  assert.ok(!got.some(g => g.points.some(p => p.event === 'quest_done')));
  await svc.creditMatch('m_2', stats(), T0 + 10, false, phone);
  const done = got.flatMap(g => g.points).filter(p => p.event === 'quest_done');
  assert.deepEqual(done.map(p => p.d), [['d_play']]);
  await svc.creditMatch('m_3', stats(), T0 + 20, false, phone);
  assert.equal(got.flatMap(g => g.points).filter(p => p.event === 'quest_done').length, 1);
});

test('tutorialResult + tutorialComplete: tut_end rồi tut_clear / tiền / mốc tut3; báo lại cùng ván không điểm', async () => {
  const { kv, svc, got } = rig();
  await svc.initState(T0, null, phone);
  patch(kv, { tutorial: { completed: [1, 2], losses: {} } });
  got.length = 0;
  assert.equal(await svc.tutorialResult({ matchId: 'm_t3', level: 3, won: true, lost: false, at: T0 }, T0, phone), 'recorded');
  assert.deepEqual(got.flatMap(g => g.points.map(p => [p.event, ...(p.d ?? [])])), [['tut_end', '3', 'won']]);
  assert.equal(await svc.tutorialResult({ matchId: 'm_t3', level: 3, won: true, lost: false, at: T0 }, T0 + 1, phone), 'duplicate');
  assert.equal(got.length, 1);

  got.length = 0;
  const r = await svc.command('tutorialComplete', { level: 3, matchId: 'm_t3' }, rid(), T0 + 2, 'u1', false, phone);
  assert.ok(r.ok);
  const evs = got.flatMap(g => g.points.map(p => `${p.event}:${(p.d ?? []).join('/')}`));
  assert.ok(evs.includes('tut_clear:3') && evs.includes('milestone:tut3'), evs.join(' '));
  assert.deepEqual(kv.state.statMarks, ['tut3']);

  // Màn đã xong từ trước: lệnh ok nhưng không đổi state → không điểm.
  got.length = 0;
  const again = await svc.command('tutorialComplete', { level: 3, matchId: 'm_t3' }, rid(), T0 + 3, 'u1', false, phone);
  assert.ok(again.ok);
  assert.equal(got.length, 0);
});

test('linked: quà liên kết → milestone link (d2 = cách đăng nhập), một lần; khách / gọi lại không điểm', async () => {
  const { kv, svc, got } = rig();
  await svc.initState(T0, null, phone);   // khách
  got.length = 0;
  assert.ok((await svc.linked(T0, null, phone)).ok);
  assert.equal(got.length, 0, 'còn là khách');
  const r = await svc.linked(T0 + 10, 'Google', phone);
  assert.ok(r.ok && r.given);
  assert.deepEqual(got.flatMap(g => g.points.map(p => [p.event, ...(p.d ?? [])])), [['milestone', 'link', 'Google']]);
  assert.deepEqual(kv.state.statMarks, ['link']);
  assert.equal(kv.mail?.items.length, 1);
  const again = await svc.linked(T0 + 20, 'Google', phone);
  assert.ok(again.ok && !again.given);
  assert.equal(got.length, 1);
});

test('lệnh thư: mailClaim → money ngoc in mail (cùng một put hai khoá); mailRead không đổi tiền → không điểm money', async () => {
  const { kv, svc, got } = rig();
  await svc.initState(T0, 'Email', phone);   // đăng ký thẳng → thư Quà chào mừng
  const mailId = kv.mail!.items[0].id;
  const gift = kv.mail!.items[0].ngoc;
  got.length = 0;
  assert.ok((await svc.command('mailRead', { id: mailId }, rid(), T0 + 1, 'u1', false, phone)).ok);
  assert.equal(got.flatMap(g => g.points).filter(p => p.event === 'money').length, 0);
  const puts = kv.puts;
  assert.ok((await svc.command('mailClaim', { id: mailId }, rid(), T0 + 2, 'u1', false, phone)).ok);
  assert.equal(kv.puts - puts, 1);
  const money = got.flatMap(g => g.points).filter(p => p.event === 'money');
  assert.deepEqual(money.map(p => [p.d, p.n]), [[['ngoc', 'in', 'mail'], [gift]]]);
});

test('thống kê ném lỗi (đầu ra hỏng) không làm hỏng thao tác: state vẫn ghi, trả lời vẫn ok', async () => {
  const kv = new FakeKv();
  const svc = new StateService(kv, seededRand(7), config, undefined, () => { throw new Error('AE hỏng'); });
  const orig = console.error;
  console.error = () => {};
  try {
    const r = await svc.initState(T0, null, phone);
    assert.ok(r.ok && r.created);
    patch(kv, { quyt: 2000 });
    const b = await svc.command('buy', { itemId: 'dice_bac_ha', expect: { currency: 'quyt', price: 400 } }, rid(), T0, 'u1', false, phone);
    assert.ok(b.ok);
    assert.deepEqual(kv.state.statMarks, ['buy1']);
    assert.equal(kv.state.quyt, 1600);
  } finally { console.error = orig; }
});

test('số bản cấu hình lấy từ cùng lần đọc với thao tác: nguồn đổi bản giữa hai lệnh thì điểm mang bản mới', async () => {
  const kv = new FakeKv();
  let version = 100;
  const got: Got[] = [];
  const svc = new StateService(kv, seededRand(7), async () => ({ cfg: config, version }), undefined, (points, ctx, now) => got.push({ points: [...points], ctx, now }));
  await svc.initState(T0, null, phone);
  version = 200;
  patch(kv, { quyt: 2000 });
  await svc.command('buy', { itemId: 'dice_bac_ha', expect: { currency: 'quyt', price: 400 } }, rid(), T0, 'u1', false, phone);
  assert.deepEqual(got.map(g => g.ctx.configVersion), [100, 200]);
});
