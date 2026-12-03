// Nạp Ngọc thử (Đợt 2, quyết định 7): công tắc TOPUP_FREE, luật lần đầu ×2, sổ đơn cho K40 (orderId duy nhất).
import { test } from 'node:test';
import assert from 'node:assert/strict';
import { ERROR_STATUS } from '../src/game/economy/commands';
import { applyTopUp, creditPurchase } from '../src/game/economy/topup';
import { validateState } from '../src/game/economy/state';
import { applied, config, ctxAt, errCode, okReply, rid, run, stateWith } from './ecoHelpers';
import { T0 } from './helpers';

const on = ctxAt(T0, undefined, true);
const off = ctxAt(T0, undefined, false);
const packs = config.shop.topUps;
const doubled = packs.find(p => p.firstTimeDouble)!;
const plain = packs.find(p => !p.firstTimeDouble)!;

test('cờ tắt → 403 disabled, không cộng Ngọc, không ghi gì (mọi gói)', () => {
  assert.equal(ERROR_STATUS.disabled, 403);
  for (const p of packs) {
    const e = run(stateWith(), 'topup', { packId: p.id }, off);
    assert.equal(errCode(e.reply), 'disabled');
    assert.equal(e.next, null);
  }
  // cả khi thiếu packId: tắt thì tắt
  assert.equal(errCode(run(stateWith(), 'topup', {}, off).reply), 'disabled');
});

test('cờ bật: gói có ưu đãi lần đầu nhận ×2 MỘT lần, lần sau nhận đúng số Ngọc', () => {
  const e1 = run(stateWith(), 'topup', { packId: doubled.id }, on);
  const s1 = applied(e1);
  assert.equal(s1.ngoc, doubled.ngoc * 2);
  assert.deepEqual(s1.topUps, [doubled.id]);
  assert.deepEqual(okReply(e1.reply).result, { packId: doubled.id, ngoc: doubled.ngoc * 2, doubled: true });
  const s2 = applied(run(s1, 'topup', { packId: doubled.id }, on));
  assert.equal(s2.ngoc, doubled.ngoc * 3);
  assert.deepEqual(s2.topUps, [doubled.id], 'không thêm trùng');
  const s3 = applied(run(s2, 'topup', { packId: doubled.id }, on));
  assert.equal(s3.ngoc, doubled.ngoc * 4);
  assert.equal(validateState(s3, config), null);
});

test('gói không có ưu đãi: luôn đúng số Ngọc, nhưng vẫn được đánh dấu đã nạp (như MarkToppedUp)', () => {
  const s = applied(run(stateWith(), 'topup', { packId: plain.id }, on));
  assert.equal(s.ngoc, plain.ngoc);
  assert.deepEqual(s.topUps, [plain.id]);
});

test('mỗi gói tính lần đầu riêng', () => {
  const others = packs.filter(p => p.firstTimeDouble);
  let s = stateWith();
  for (const p of others) {
    const before = s.ngoc;
    s = applied(run(s, 'topup', { packId: p.id }, on));
    assert.equal(s.ngoc - before, p.ngoc * 2, p.id);
  }
});

test('gói lạ / thiếu packId → invalid', () => {
  for (const args of [{}, { packId: '' }, { packId: 7 }, { packId: 'ngoc_1' }]) {
    const e = run(stateWith(), 'topup', args, on);
    assert.equal(errCode(e.reply), 'invalid', JSON.stringify(args));
    assert.equal(e.next, null);
  }
});

test('gửi lại cùng reqId không tặng hai lần', () => {
  const id = rid();
  const first = run(stateWith(), 'topup', { packId: doubled.id }, on, id);
  const again = run(applied(first), 'topup', { packId: doubled.id }, on, id);
  assert.equal(again.next, null);
  assert.equal(okReply(again.reply).state.ngoc, doubled.ngoc * 2);
});

test('applyTopUp: gói lạ → null; không sửa state cũ', () => {
  const s = stateWith();
  assert.equal(applyTopUp(s, config, 'ngoc_1'), null);
  const r = applyTopUp(s, config, doubled.id)!;
  assert.equal(r.doubled, true);
  assert.equal(s.ngoc, 0);
  assert.deepEqual(s.topUps, []);
});

test('sổ đơn (K40): creditPurchase ghi orderId, đơn trùng → alreadyClaimed, gói lạ → invalid; sổ qua kiểm bất biến', () => {
  const s0 = stateWith();
  const a = creditPurchase(s0, config, { orderId: 'GPA.1111-2222', packId: doubled.id, ngoc: 0, at: T0 });
  assert.ok(!('error' in a));
  if ('error' in a) return;
  assert.equal(a.state.ngoc, doubled.ngoc * 2);
  assert.deepEqual(a.state.purchases, [{ orderId: 'GPA.1111-2222', packId: doubled.id, ngoc: doubled.ngoc * 2, at: T0 }]);
  assert.equal(validateState({ ...a.state, rev: 2 }, config), null);

  assert.deepEqual(creditPurchase(a.state, config, { orderId: 'GPA.1111-2222', packId: plain.id, ngoc: 0, at: T0 }), { error: 'alreadyClaimed' });
  assert.deepEqual(creditPurchase(a.state, config, { orderId: 'GPA.9', packId: 'ngoc_1', ngoc: 0, at: T0 }), { error: 'invalid' });
  const b = creditPurchase(a.state, config, { orderId: 'GPA.2222', packId: doubled.id, ngoc: 0, at: T0 });
  assert.ok(!('error' in b));
  if (!('error' in b)) assert.equal(b.state.ngoc, doubled.ngoc * 3, 'lần đầu ×2 chỉ một lần');
});

test('kiểm bất biến: sổ đơn trùng orderId / gói lạ bị bắt; vắng sổ là hợp lệ', () => {
  const base = stateWith();
  assert.equal(validateState(base, config), null);
  const entry = { orderId: 'A', packId: plain.id, ngoc: plain.ngoc, at: T0 };
  assert.equal(validateState({ ...base, purchases: [entry] }, config), null);
  assert.match(validateState({ ...base, purchases: [entry, entry] }, config)!, /purchases/);
  assert.match(validateState({ ...base, purchases: [{ ...entry, packId: 'x' }] }, config)!, /purchases/);
  assert.match(validateState({ ...base, purchases: [{ ...entry, orderId: '' }] }, config)!, /purchases/);
});
