// Điểm thống kê của người chơi (economy/statDiff.ts, Docs/KeHoach_ThongKe.md Đợt 6): từng sự kiện, nguồn tiền theo lệnh (kể cả Rung Cây tách Quýt trúng / đổi trùng),
// bảo hiểm nổ, nhiệm vụ Hằng ngày, màn Hướng dẫn, mốc phễu chỉ ghi MỘT lần, State.statMarks (publicState bỏ, validateState kiểm).
import { test } from 'node:test';
import assert from 'node:assert/strict';
import { DAY_MS } from '../src/game/economy/clock';
import { gachaCost, gachaWindow } from '../src/game/economy/gacha';
import { State, publicState, validateState } from '../src/game/economy/state';
import { StatWhat, statDiff, withMarks } from '../src/game/economy/statDiff';
import { StatPoint } from '../src/game/stats';
import { applied, config, ctxAt, okReply, owning, run, sequence, stateWith, vnTime } from './ecoHelpers';
import { T0 } from './helpers';

const g = config.shop.gacha;
const OPEN = gachaWindow(config)!.start + 3_600_000;
const cohortDay = '2027-01-15';   // vnDay(T0) — stateWith dựng state lúc T0

const of = (points: StatPoint[], event: string) => points.filter(p => p.event === event);
const compact = (p: StatPoint) => ({ e: p.event, d: p.d ?? [], n: p.n ?? [] });

/** Chạy một lệnh thật (executeCommand) rồi tính điểm. */
function cmdDiff(prev: State, op: string, args: Record<string, unknown>, ctx = ctxAt(T0)) {
  const e = run(prev, op, args, ctx);
  const next = applied(e);
  return { next, diff: statDiff(prev, next, { kind: 'command', op, result: okReply(e.reply).result }, ctx.now, config) };
}

test('mọi điểm của người chơi mang createdAt = ngày tạo tài khoản', () => {
  const prev = stateWith({ quyt: 1000 });
  const { diff } = cmdDiff(prev, 'buy', { itemId: 'dice_bac_ha', expect: { currency: 'quyt', price: 400 } });
  assert.ok(diff.points.length >= 3);
  for (const p of diff.points) assert.equal(p.createdAt, T0, p.event);
});

// ---------------------------------------------------------------- Người chơi mới

test('init: acct_new (d1 = cách đăng nhập, khách = guest) + lượt vào game ngày 0 (n3 = 0)', () => {
  const fresh = stateWith();
  assert.deepEqual(statDiff(null, fresh, { kind: 'init', provider: null }, T0).points.map(compact), [
    { e: 'acct_new', d: ['guest'], n: [] },
    { e: 'visit', d: [], n: [0, 0, 0] },
  ]);
  assert.deepEqual(of(statDiff(null, fresh, { kind: 'init', provider: 'Google' }, T0).points, 'acct_new').map(p => p.d), [['Google']]);
  for (const prov of ['Facebook', 'Email', 'Apple']) assert.equal(statDiff(null, fresh, { kind: 'init', provider: prov }, T0).points[0].d?.[0], prov);
});

test('visit: lần vào game đầu ngày kèm số dư + số ngày từ lúc tạo; ngày 0 (đã tính ở init) không đếm hai lần', () => {
  const created = stateWith({ quyt: 50, ngoc: 7 });
  const day0 = { ...created, ach: { ...created.ach, lastDay: cohortDay } };
  // Cùng ngày tạo, lastDay còn '' → init đã tính rồi.
  assert.equal(of(statDiff(created, day0, { kind: 'visit' }, T0 + 1_000).points, 'visit').length, 0);
  // Ngày 3: lastDay đổi → một điểm, n3 = 3.
  const t3 = T0 + 3 * DAY_MS;
  const day3 = { ...day0, ach: { ...day0.ach, lastDay: '2027-01-18' } };
  assert.deepEqual(statDiff(day0, day3, { kind: 'visit' }, t3).points.map(compact), [{ e: 'visit', d: [], n: [50, 7, 3] }]);
  // Tài khoản tạo hôm qua mà chưa từng GET /v1/state (lastDay còn ''): hôm nay tính một lần.
  assert.equal(of(statDiff(created, day3, { kind: 'visit' }, t3).points, 'visit').length, 1);
  // Cùng ngày: lastDay không đổi → không có điểm.
  assert.equal(of(statDiff(day3, { ...day3, rev: 9 }, { kind: 'visit' }, t3 + 5_000).points, 'visit').length, 0);
});

// ---------------------------------------------------------------- Tiền

/** State trước / sau với chênh lệch tiền cho trước + một lệnh `op`. */
function moneyOf(op: string, dq: number, dn: number, result?: unknown, base: Partial<State> = {}) {
  const prev = stateWith({ quyt: 500, ngoc: 500, ...base });
  const next = { ...prev, quyt: prev.quyt + dq, ngoc: prev.ngoc + dn };
  return of(statDiff(prev, next, { kind: 'command', op, result }, T0, config).points, 'money').map(compact);
}

test('money: nguồn theo lệnh — tutorial / quest / chest / ach / daily / mail / topup (vào), shop (ra), tên lệnh lạ → tên lệnh', () => {
  assert.deepEqual(moneyOf('tutorialComplete', 100, 0), [{ e: 'money', d: ['quyt', 'in', 'tutorial'], n: [100] }]);
  assert.deepEqual(moneyOf('questClaim', 0, 30), [{ e: 'money', d: ['ngoc', 'in', 'quest'], n: [30] }]);
  assert.deepEqual(moneyOf('questChest', 0, 5), [{ e: 'money', d: ['ngoc', 'in', 'chest'], n: [5] }]);
  assert.deepEqual(moneyOf('achClaim', 0, 10), [{ e: 'money', d: ['ngoc', 'in', 'ach'], n: [10] }]);
  assert.deepEqual(moneyOf('daily', 15, 0), [{ e: 'money', d: ['quyt', 'in', 'daily'], n: [15] }]);
  assert.deepEqual(moneyOf('mailClaim', 0, 50), [{ e: 'money', d: ['ngoc', 'in', 'mail'], n: [50] }]);
  assert.deepEqual(moneyOf('topup', 0, 600), [{ e: 'money', d: ['ngoc', 'in', 'topup'], n: [600] }]);
  assert.deepEqual(moneyOf('buy', -400, 0), [{ e: 'money', d: ['quyt', 'out', 'shop'], n: [400] }]);
  assert.deepEqual(moneyOf('someNewOp', 9, 0), [{ e: 'money', d: ['quyt', 'in', 'someNewOp'], n: [9] }]);
  assert.deepEqual(moneyOf('someNewOp', 0, -4), [{ e: 'money', d: ['ngoc', 'out', 'someNewOp'], n: [4] }]);
  assert.deepEqual(moneyOf('equip', 0, 0), [], 'không đổi tiền → không có điểm');
});

test('money: ván Thường → match, kết quả Hướng dẫn → tutorial, quà liên kết → link (chỉ khi thật sự đổi tiền)', () => {
  const prev = stateWith({ quyt: 10 });
  const next = { ...prev, quyt: 40 };
  assert.equal(of(statDiff(prev, next, { kind: 'credit', online: true }, T0).points, 'money')[0].d?.[2], 'match');
  assert.equal(of(statDiff(prev, next, { kind: 'tutorial', level: 1, won: true, lost: false }, T0).points, 'money')[0].d?.[2], 'tutorial');
  assert.equal(of(statDiff(prev, next, { kind: 'credit', online: false }, T0).points, 'money')[0].n?.[0], 30);
  assert.equal(of(statDiff(prev, { ...prev, rev: 2 }, { kind: 'credit', online: true }, T0).points, 'money').length, 0);
});

test('money: nhiều loại tiền cùng lệnh → mỗi loại một điểm (Quýt vào + Ngọc ra)', () => {
  const prev = stateWith({ quyt: 0, ngoc: 100 });
  const next = { ...prev, quyt: 8, ngoc: 40 };
  assert.deepEqual(of(statDiff(prev, next, { kind: 'command', op: 'other' }, T0).points, 'money').map(compact), [
    { e: 'money', d: ['quyt', 'in', 'other'], n: [8] },
    { e: 'money', d: ['ngoc', 'out', 'other'], n: [60] },
  ]);
});

test('mua món qua lệnh thật: money shop ra + buy (món, giá) + mốc buy1; lần mua thứ hai không còn mốc', () => {
  const prev = stateWith({ quyt: 1000 });
  const { next, diff } = cmdDiff(prev, 'buy', { itemId: 'dice_bac_ha', expect: { currency: 'quyt', price: 400 } });
  assert.deepEqual(diff.points.map(compact), [
    { e: 'money', d: ['quyt', 'out', 'shop'], n: [400] },
    { e: 'buy', d: ['dice_bac_ha', 'quyt'], n: [400] },
    { e: 'milestone', d: ['buy1'], n: [] },
  ]);
  assert.deepEqual(diff.marks, ['buy1']);
  const second = withMarks(next, diff.marks);
  assert.deepEqual(second.statMarks, ['buy1']);
  const again = statDiff(second, { ...second, quyt: 0 }, { kind: 'command', op: 'buy', result: { itemId: 'x', price: 1 } }, T0, config);
  assert.deepEqual(again.marks, []);
  assert.equal(of(again.points, 'milestone').length, 0);
});

test('nạp Ngọc: money topup vào + topup (gói, Ngọc nhận, 1 = lần đầu ×2)', () => {
  const pack = config.shop.topUps.find(p => p.firstTimeDouble)!;
  const ctx = ctxAt(T0, undefined, true);
  const first = cmdDiff(stateWith(), 'topup', { packId: pack.id }, ctx);
  assert.deepEqual(first.diff.points.map(compact), [
    { e: 'money', d: ['ngoc', 'in', 'topup'], n: [pack.ngoc * 2] },
    { e: 'topup', d: [pack.id], n: [pack.ngoc * 2, 1] },
  ]);
  const second = cmdDiff(first.next, 'topup', { packId: pack.id }, ctx);
  assert.deepEqual(of(second.diff.points, 'topup').map(compact), [{ e: 'topup', d: [pack.id], n: [pack.ngoc, 0] }]);
});

test('Quà 7 ngày: daily_claim (ngày trong chuỗi, Quýt) + money daily; lần sửa ngày lệch (corrected) không tính', () => {
  const prev = stateWith();
  const a = cmdDiff(prev, 'daily', {});
  assert.deepEqual(a.diff.points.map(compact), [
    { e: 'money', d: ['quyt', 'in', 'daily'], n: [config.shop.dailyQuyt[0]] },
    { e: 'daily_claim', d: ['1'], n: [config.shop.dailyQuyt[0]] },
  ]);
  const b = cmdDiff(a.next, 'daily', {}, ctxAt(T0 + DAY_MS));
  assert.deepEqual(of(b.diff.points, 'daily_claim').map(compact), [{ e: 'daily_claim', d: ['2'], n: [config.shop.dailyQuyt[1]] }]);
  // Ngày đã lưu nằm SAU hôm nay → lệnh chỉ sửa ngày, không phát quà.
  const future = stateWith({ daily: { count: 3, last: '2027-02-01' } });
  const c = cmdDiff(future, 'daily', {});
  assert.deepEqual(c.diff.points, []);
});

test('Thành tựu: ach_claim (id, bậc 1-based, Ngọc) + money ach', () => {
  const def = [...config.achievementById.values()].find(a => a.counter === 'NormalGamePlayed' && !a.locked)!;
  const prev = stateWith();
  const ready = { ...prev, quest: { ...prev.quest, total: { NormalGamePlayed: def.targets[0] } } };
  const { diff } = cmdDiff(ready, 'achClaim', { id: def.id, tier: 1 });
  assert.deepEqual(diff.points.map(compact), [
    { e: 'money', d: ['ngoc', 'in', 'ach'], n: [def.rewards[0]] },
    { e: 'ach_claim', d: [def.id, '1'], n: [def.rewards[0]] },
  ]);
});

// ---------------------------------------------------------------- Rung Cây

const spinArgs = (count: number) => ({ count, expect: { price: gachaCost(config, count) } });

test('Rung Cây 1 lượt Quýt: spin (1 lượt, 0 nổ, 0 giới hạn, Ngọc tiêu) + Ngọc ra gacha + Quýt vào gachaQuyt', () => {
  const { diff } = cmdDiff(stateWith({ ngoc: 1000 }), 'spin', spinArgs(1), ctxAt(OPEN, () => 0.99));
  assert.deepEqual(diff.points.map(compact), [
    { e: 'money', d: ['quyt', 'in', 'gachaQuyt'], n: [50] },
    { e: 'money', d: ['ngoc', 'out', 'gacha'], n: [100] },
    { e: 'spin', d: ['1'], n: [1, 0, 0, 100] },
  ]);
});

test('Rung Cây 10 lượt: Quýt trúng và đổi nhân vật trùng tách hai điểm gachaQuyt / gachaDup', () => {
  const owned = g.common.ids[0];
  const prev = owning(stateWith({ ngoc: 5000 }), owned);
  // Mỗi chu kỳ 3 số: 0,99 = một lượt Quýt 50; 0,1 rồi 0 = nhân vật thường chỉ số 0 (đã có → đổi Quýt). 10 lượt = 5 + 5.
  const { diff } = cmdDiff(prev, 'spin', spinArgs(10), ctxAt(OPEN, sequence(0.99, 0.1, 0)));
  assert.deepEqual(of(diff.points, 'money').map(compact), [
    { e: 'money', d: ['quyt', 'in', 'gachaQuyt'], n: [5 * 50] },
    { e: 'money', d: ['quyt', 'in', 'gachaDup'], n: [5 * g.duplicateQuyt] },
    { e: 'money', d: ['ngoc', 'out', 'gacha'], n: [900] },
  ]);
  assert.deepEqual(of(diff.points, 'spin').map(compact), [{ e: 'spin', d: ['10'], n: [10, 0, 0, 900] }]);
});

test('Rung Cây: bảo hiểm nổ ĐÚNG lượt chạm ngưỡng, tính cả khi quay 10; trúng giới hạn (mới hoặc đổi Quýt) đếm vào n3', () => {
  // Bộ đếm 45 → quay 10: lượt 5 (bộ đếm 50) bị ép ra giới hạn; sau đó về 0, 5 lượt còn lại không nổ.
  const near = stateWith({ ngoc: 5000, gacha: { pity: g.pity - 5, spins: 0, history: [] } });
  const { diff, next } = cmdDiff(near, 'spin', spinArgs(10), ctxAt(OPEN, () => 0.99));
  assert.deepEqual(of(diff.points, 'spin').map(compact), [{ e: 'spin', d: ['10'], n: [10, 1, 1, 900] }]);
  assert.equal(next.gacha.pity, 5);
  // Bộ đếm 48, quay 1 → 49: chưa nổ.
  const { diff: d2 } = cmdDiff(stateWith({ ngoc: 500, gacha: { pity: 48, spins: 0, history: [] } }), 'spin', spinArgs(1), ctxAt(OPEN, () => 0.99));
  assert.deepEqual(of(d2.points, 'spin').map(compact), [{ e: 'spin', d: ['1'], n: [1, 0, 0, 100] }]);
  // Bộ đếm 49, quay 1 → 50: nổ. Đã có nhân vật giới hạn → đổi Quýt (limitedOwnedQuyt) vẫn tính trúng + nổ, Quýt vào là gachaDup.
  const hasLimited = owning(stateWith({ ngoc: 500, gacha: { pity: g.pity - 1, spins: 0, history: [] } }), g.limited.id);
  const { diff: d3 } = cmdDiff(hasLimited, 'spin', spinArgs(1), ctxAt(OPEN, () => 0.99));
  assert.deepEqual(of(d3.points, 'spin').map(compact), [{ e: 'spin', d: ['1'], n: [1, 1, 1, 100] }]);
  assert.deepEqual(of(d3.points, 'money').map(compact)[0], { e: 'money', d: ['quyt', 'in', 'gachaDup'], n: [g.limitedOwnedQuyt] });
});

test('Rung Cây: result lệch số với chênh lệch Quýt → một điểm gộp "gacha" (không đoán)', () => {
  const prev = stateWith({ quyt: 0 });
  const what: StatWhat = { kind: 'command', op: 'spin', result: { count: 1, cost: 100, results: [{ kind: 'Quyt', quyt: 50 }] } };
  assert.deepEqual(of(statDiff(prev, { ...prev, quyt: 70 }, what, T0, config).points, 'money').map(compact), [{ e: 'money', d: ['quyt', 'in', 'gacha'], n: [70] }]);
});

// ---------------------------------------------------------------- Nhiệm vụ + Hướng dẫn

test('quest_done: id mới trong dailyCounted; cùng ngày so với danh sách cũ, sang ngày mới coi danh sách cũ là trống', () => {
  const id0 = config.quests.daily[0].id;
  const id1 = config.quests.daily[1].id;
  const prev = stateWith({ quest: { day: cohortDay, daily: {}, total: {}, chests: [], dailyCounted: [id0], claimed: [] } });
  const next = { ...prev, quest: { ...prev.quest, dailyCounted: [id0, id1] } };
  assert.deepEqual(of(statDiff(prev, next, { kind: 'credit', online: false }, T0).points, 'quest_done').map(compact), [{ e: 'quest_done', d: [id1], n: [] }]);
  // Sang ngày mới: id0 xong lại hôm nay vẫn được tính (danh sách hôm qua không tính).
  const newDay = { ...prev, quest: { ...prev.quest, day: '2027-01-16', dailyCounted: [id0] } };
  assert.deepEqual(of(statDiff(prev, newDay, { kind: 'credit', online: false }, T0 + DAY_MS).points, 'quest_done').map(p => p.d), [[id0]]);
  // Không có gì mới → không điểm.
  assert.equal(of(statDiff(prev, { ...prev, rev: 5 }, { kind: 'credit', online: false }, T0).points, 'quest_done').length, 0);
});

/** Màn `level` đã có kết quả thắng để lệnh tutorialComplete tra. */
function withResult(s: State, level: number): State {
  return { ...s, tutorialResults: [{ matchId: `m_lv${level}`, level, won: true, at: T0 }] };
}

test('tutorialComplete: tut_clear + money tutorial (Quýt thưởng); qua màn 3 → mốc tut3, màn 10 → tut10; màn đã qua thì không tut_clear lại', () => {
  const l1 = cmdDiff(withResult(stateWith(), 1), 'tutorialComplete', { level: 1, matchId: 'm_lv1' });
  assert.deepEqual(l1.diff.points.map(compact), [
    { e: 'money', d: ['quyt', 'in', 'tutorial'], n: [100] },
    { e: 'tut_clear', d: ['1'], n: [] },
  ]);
  assert.deepEqual(l1.diff.marks, []);

  const before3 = stateWith({ tutorial: { completed: [1, 2], losses: {} } });
  const l3 = cmdDiff(withResult(before3, 3), 'tutorialComplete', { level: 3, matchId: 'm_lv3' });
  assert.deepEqual(l3.diff.marks, ['tut3']);
  assert.deepEqual(of(l3.diff.points, 'milestone').map(compact), [{ e: 'milestone', d: ['tut3'], n: [] }]);
  assert.deepEqual(of(l3.diff.points, 'tut_clear').map(p => p.d), [['3']]);

  const before10 = stateWith({ tutorial: { completed: [1, 2, 3, 4, 5, 6, 7, 8, 9], losses: {} }, statMarks: ['tut3'] });
  const l10 = cmdDiff(withResult(before10, 10), 'tutorialComplete', { level: 10, matchId: 'm_lv10' });
  assert.deepEqual(l10.diff.marks, ['tut10'], 'tut3 đã có nên không ghi lại');

  // Làm lại màn đã qua: lệnh ok nhưng không đổi state → không có `next`, tức không gọi tới statDiff; xác nhận ở test StateService.
});

test('tut_end: thắng → won; không thắng → lost (kể cả không đủ điều kiện mà không "thua màn 10")', () => {
  const s = stateWith();
  assert.deepEqual(of(statDiff(s, { ...s, rev: 2 }, { kind: 'tutorial', level: 4, won: true, lost: false }, T0).points, 'tut_end').map(compact), [{ e: 'tut_end', d: ['4', 'won'], n: [] }]);
  assert.deepEqual(of(statDiff(s, { ...s, rev: 2 }, { kind: 'tutorial', level: 10, won: false, lost: true }, T0).points, 'tut_end').map(p => p.d), [['10', 'lost']]);
  assert.deepEqual(of(statDiff(s, { ...s, rev: 2 }, { kind: 'tutorial', level: 5, won: false, lost: false }, T0).points, 'tut_end').map(p => p.d), [['5', 'lost']]);
});

// ---------------------------------------------------------------- Mốc phễu

test('mốc online1: chỉ ván online (không phải Chơi với máy), và chỉ một lần', () => {
  const s = stateWith();
  const next = { ...s, rev: 2 };
  assert.deepEqual(statDiff(s, next, { kind: 'credit', online: true }, T0).marks, ['online1']);
  assert.deepEqual(statDiff(s, next, { kind: 'credit', online: false }, T0).marks, []);
  const marked = withMarks(s, ['online1']);
  assert.deepEqual(statDiff(marked, { ...marked, rev: 3 }, { kind: 'credit', online: true }, T0).marks, []);
});

test('mốc link: quà liên kết tặng → milestone d1 link, d2 cách đăng nhập; một lần', () => {
  const s = stateWith();
  const d = statDiff(s, { ...s, giftGiven: true, rev: 2 }, { kind: 'linked', provider: 'Google' }, T0);
  assert.deepEqual(d.points.map(compact), [{ e: 'milestone', d: ['link', 'Google'], n: [] }]);
  assert.deepEqual(d.marks, ['link']);
  const marked = withMarks(s, ['link']);
  assert.deepEqual(statDiff(marked, { ...marked, rev: 3 }, { kind: 'linked', provider: 'Google' }, T0).marks, []);
});

test('mốc tut3 / tut10 của tài khoản cũ (chưa có mốc) ghi muộn MỘT lần ở lần ghi kế tiếp, kể cả lệnh không liên quan', () => {
  const old = stateWith({ tutorial: { completed: [1, 2, 3, 4, 5, 6, 7, 8, 9, 10], losses: {} } });
  const first = statDiff(old, { ...old, rev: 2 }, { kind: 'command', op: 'equip' }, T0);
  assert.deepEqual(first.marks, ['tut3', 'tut10']);
  const next = withMarks({ ...old, rev: 2 }, first.marks);
  assert.deepEqual(statDiff(next, { ...next, rev: 3 }, { kind: 'command', op: 'equip' }, T0).marks, []);
});

test('withMarks: thêm mốc mới, không trùng, không mốc mới thì trả nguyên state', () => {
  const s = stateWith();
  assert.equal(withMarks(s, []), s);
  const a = withMarks(s, ['tut3']);
  assert.deepEqual(a.statMarks, ['tut3']);
  assert.equal(withMarks(a, ['tut3']), a);
  assert.deepEqual(withMarks(a, ['tut3', 'buy1']).statMarks, ['tut3', 'buy1']);
  assert.equal(s.statMarks, undefined, 'không sửa state cũ');
});

test('State.statMarks: publicState bỏ khỏi bản gửi app; validateState nhận mốc đúng, từ chối mốc lạ / trùng / không phải mảng', () => {
  const s = withMarks(stateWith(), ['tut3', 'online1']);
  assert.equal(validateState(s, config), null);
  assert.equal(validateState(stateWith(), config), null, 'vắng cũng hợp lệ');
  assert.equal('statMarks' in publicState(s), false);
  assert.equal('credited' in publicState(s), false);
  assert.equal(validateState({ ...s, statMarks: ['tut3', 'tut3'] }, config), 'statMarks');
  assert.equal(validateState({ ...s, statMarks: ['khong-co'] }, config), 'statMarks');
  assert.equal(validateState({ ...s, statMarks: 'tut3' }, config), 'statMarks');
  assert.equal(validateState({ ...s, statMarks: [] }, config), null);
  assert.equal(validateState({ ...s, statMarks: ['tut3', 'tut10', 'online1', 'buy1', 'link'] }, config), null);
  assert.equal(validateState({ ...s, statMarks: ['tut3', 'tut10', 'online1', 'buy1', 'link', 'tut3'] }, config), 'statMarks');
});

test('vnTime / T0 khớp ngày dùng trong test này', () => {
  assert.equal(vnTime(cohortDay), vnTime(cohortDay, 0));
  assert.ok(vnTime(cohortDay) <= T0 && T0 < vnTime(cohortDay) + DAY_MS);
});
