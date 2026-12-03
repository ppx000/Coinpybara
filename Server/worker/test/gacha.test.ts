// Rung Cây Quýt (Đợt 2): tỉ lệ (hạt giống cố định), bảo hiểm ĐÚNG lượt 50, quay 10, nhân vật trùng đổi Quýt, lịch sử, gửi lại cùng
// reqId ra y hệt, sự kiện chưa mở / đã đóng, giá lệch / thiếu Ngọc.
import { test } from 'node:test';
import assert from 'node:assert/strict';
import { DAY_MS } from '../src/game/economy/clock';
import { Handler } from '../src/game/economy/commands';
import { GachaResultEntry, gachaCost, gachaWindow, rollGacha, spinHandler } from '../src/game/economy/gacha';
import { GachaHistoryEntry, State, validateState } from '../src/game/economy/state';
import { applied, config, ctxAt, errCode, okReply, owning, rid, run, sequence, stateWith } from './ecoHelpers';
import { seededRand } from './helpers';

const g = config.shop.gacha;
const win = gachaWindow(config)!;
const OPEN = win.start + 3_600_000;   // 1 giờ sau khi mở
const spin = (count: number, price = gachaCost(config, count)) => ({ count, expect: { price } });
const rich = (extra: Partial<State> = {}) => stateWith({ ngoc: 1_000_000, ...extra });
/** Mọi lượt rơi vào mức Quýt thấp nhất (+50), không bao giờ ra nhân vật — dùng để cô lập bảo hiểm. */
const always50 = () => 0.99;

test('cấu hình: tổng trọng số 100, bảo hiểm 50, giá 100 / 900', () => {
  const total = g.limited.weight + g.common.weight + g.quyt.reduce((s, t) => s + t.weight, 0);
  assert.equal(total, 100);
  assert.equal(g.pity, 50);
  assert.equal(gachaCost(config, 1), 100);
  assert.equal(gachaCost(config, 10), 900);
});

test('tỉ lệ: 200 000 lượt hạt giống cố định ≈ 2% giới hạn / 13% thường / 8% + 22% + 55% Quýt; nhân vật thường chia đều', () => {
  const rng = seededRand(20261203);
  const n = 200_000;
  const kinds: Record<string, number> = {};
  const ids: Record<string, number> = {};
  for (let i = 0; i < n; i++) {
    const r = rollGacha(config, rng, false);
    const key = r.kind === 'Quyt' ? `Quyt${r.quyt}` : r.kind;
    kinds[key] = (kinds[key] ?? 0) + 1;
    if (r.kind === 'CharacterNew') ids[r.itemId] = (ids[r.itemId] ?? 0) + 1;
    if (r.kind !== 'Quyt') assert.equal(r.tier, -1);
  }
  const pct = (k: string) => ((kinds[k] ?? 0) / n) * 100;
  const near = (k: string, expected: number) => assert.ok(Math.abs(pct(k) - expected) < 0.6, `${k}: ${pct(k).toFixed(2)}% (mong ${expected}%)`);
  near('LimitedNew', 2); near('CharacterNew', 13); near('Quyt300', 8); near('Quyt100', 22); near('Quyt50', 55);
  assert.equal(Object.keys(ids).length, g.common.ids.length);
  for (const id of g.common.ids) assert.ok(Math.abs(ids[id] / (kinds.CharacterNew) - 1 / g.common.ids.length) < 0.02, id);
});

test('rollGacha: ép giới hạn thì luôn ra nhân vật giới hạn', () => {
  const r = rollGacha(config, always50, true);
  assert.deepEqual(r, { kind: 'LimitedNew', itemId: g.limited.id, quyt: 0, tier: -1 });
});

test('bảo hiểm: 49 lượt đầu không ra giới hạn, lượt thứ 50 CHẮC CHẮN ra, rồi đếm lại từ 0', () => {
  let s = rich();
  const ctx = ctxAt(OPEN, always50);
  for (let i = 1; i <= 49; i++) {
    s = applied(run(s, 'spin', spin(1), ctx));
    assert.equal(s.gacha.history[0].kind, 'Quyt', `lượt ${i}`);
    assert.equal(s.gacha.pity, i);
  }
  const e50 = run(s, 'spin', spin(1), ctx);
  s = applied(e50);
  const hit = s.gacha.history[0];
  assert.equal(hit.n, 50);
  assert.equal(hit.kind, 'LimitedNew');
  assert.equal(hit.itemId, g.limited.id);
  assert.equal(s.gacha.pity, 0);
  assert.ok(s.items.includes(g.limited.id));
  assert.ok(s.unseen.includes(g.limited.id));
  // lượt 51: lại là Quýt, bộ đếm 1
  s = applied(run(s, 'spin', spin(1), ctx));
  assert.equal(s.gacha.history[0].kind, 'Quyt');
  assert.equal(s.gacha.pity, 1);
  assert.equal(validateState(s, config), null);
});

test('bảo hiểm trong một lần quay 10: đang 45 → lượt thứ 5 ép ra, 5 lượt sau đếm lại 1..5', () => {
  const s0 = rich({ gacha: { pity: 45, spins: 45, history: [] } });
  const e = run(s0, 'spin', spin(10), ctxAt(OPEN, always50));
  const s = applied(e);
  const results = (okReply(e.reply).result as { results: GachaResultEntry[] }).results;
  assert.equal(results.length, 10);
  assert.deepEqual(results.map(r => r.kind), ['Quyt', 'Quyt', 'Quyt', 'Quyt', 'LimitedNew', 'Quyt', 'Quyt', 'Quyt', 'Quyt', 'Quyt']);
  assert.equal(s.gacha.pity, 5);
  assert.equal(s.gacha.spins, 55);
});

test('quay 10: giá gói 900 (không phải 10 × 100), 10 dòng lịch sử đánh số liên tiếp, mới nhất ở đầu, trả đủ trong result', () => {
  const s0 = rich({ ngoc: 1000 });
  const e = run(s0, 'spin', spin(10), ctxAt(OPEN, seededRand(5)));
  const s = applied(e);
  assert.equal(s.ngoc - 0, 1000 - 900 + 0);   // không cộng Ngọc nào từ gacha
  const { results, cost, count } = okReply(e.reply).result as { results: GachaResultEntry[]; cost: number; count: number };
  assert.equal(cost, 900);
  assert.equal(count, 10);
  assert.deepEqual(results.map(r => r.n), [1, 2, 3, 4, 5, 6, 7, 8, 9, 10]);
  assert.deepEqual(s.gacha.history.map(h => h.n), [10, 9, 8, 7, 6, 5, 4, 3, 2, 1]);
  assert.ok(s.gacha.history.every(h => h.at === OPEN));
  assert.equal(s.gacha.spins, 10);
  // Quýt kiếm được cộng đúng vào ví
  const gained = results.reduce((sum, r) => sum + r.quyt, 0);
  assert.equal(s.quyt, gained);
});

test('nhân vật thường chưa có → vào kho + MỚI; đã có → đổi 300 Quýt', () => {
  // rng: lần 1 chọn nhóm "thường" (r = 5 trong [2, 15)), lần 2 chọn chỉ số nhân vật.
  const idxOf = (id: string) => (g.common.ids.indexOf(id) + 0.5) / g.common.ids.length;
  const fresh = 'char_capy_ca_sau';   // nhóm thường hiện chỉ có một nhân vật
  assert.ok(g.common.ids.includes(fresh));
  const e1 = run(rich(), 'spin', spin(1), ctxAt(OPEN, sequence(0.05, idxOf(fresh))));
  const s1 = applied(e1);
  assert.equal(s1.gacha.history[0].kind, 'CharacterNew');
  assert.equal(s1.gacha.history[0].itemId, fresh);
  assert.equal(s1.gacha.history[0].quyt, 0);
  assert.ok(s1.items.includes(fresh) && s1.unseen.includes(fresh));
  assert.equal(s1.quyt, 0);
  // lại ra đúng nhân vật đó → trùng
  const s2 = applied(run(s1, 'spin', spin(1), ctxAt(OPEN, sequence(0.05, idxOf(fresh)))));
  assert.equal(s2.gacha.history[0].kind, 'CharacterConverted');
  assert.equal(s2.gacha.history[0].quyt, g.duplicateQuyt);
  assert.equal(s2.quyt, g.duplicateQuyt);
  assert.equal(s2.items.filter(i => i === fresh).length, 1);
  // nhân vật có từ việc MUA ở Cửa hàng cũng là "đã có"
  const s3 = applied(run(owning(rich(), fresh), 'spin', spin(1), ctxAt(OPEN, sequence(0.05, idxOf(fresh)))));
  assert.equal(s3.gacha.history[0].kind, 'CharacterConverted');
});

test('nhân vật giới hạn đã có → LimitedConverted 1000 Quýt, và bộ đếm bảo hiểm vẫn về 0', () => {
  const s0 = owning(rich({ gacha: { pity: 49, spins: 49, history: [] } }), g.limited.id);
  const s = applied(run(s0, 'spin', spin(1), ctxAt(OPEN, always50)));
  const h = s.gacha.history[0];
  assert.equal(h.kind, 'LimitedConverted');
  assert.equal(h.itemId, g.limited.id);
  assert.equal(h.quyt, g.limitedOwnedQuyt);
  assert.equal(s.quyt, g.limitedOwnedQuyt);
  assert.equal(s.gacha.pity, 0);
  assert.equal(s.items.filter(i => i === g.limited.id).length, 1);
  // ra giới hạn tự nhiên (không ép) cũng về 0: r = 1 ∈ [0, 2)
  const s2 = applied(run(rich({ gacha: { pity: 20, spins: 20, history: [] } }), 'spin', spin(1), ctxAt(OPEN, () => 0.01)));
  assert.equal(s2.gacha.history[0].kind, 'LimitedNew');
  assert.equal(s2.gacha.pity, 0);
});

test('trong một lần quay 10 ra hai lần cùng nhân vật: lần đầu vào kho, lần sau đổi Quýt', () => {
  const idx = (g.common.ids.indexOf('char_capy_ca_sau') + 0.5) / g.common.ids.length;
  const e = run(rich(), 'spin', spin(10), ctxAt(OPEN, sequence(0.05, idx)));
  const results = (okReply(e.reply).result as { results: GachaResultEntry[] }).results;
  assert.equal(results.filter(r => r.kind === 'CharacterNew').length, 1);
  assert.equal(results.filter(r => r.kind === 'CharacterConverted').length, 9);
  assert.equal(applied(e).quyt, 9 * g.duplicateQuyt);
});

test('gửi lại cùng reqId: kết quả y hệt, không trừ Ngọc / quay lần hai, kể cả khi máy chủ đã đổi hạt ngẫu nhiên', () => {
  const id = rid();
  const first = run(rich({ ngoc: 2000 }), 'spin', spin(10), ctxAt(OPEN, seededRand(11)), id);
  const after = applied(first);
  const again = run(after, 'spin', spin(10), ctxAt(OPEN + 7000, seededRand(99999)), id);
  assert.equal(again.next, null);
  const a = okReply(first.reply), b = okReply(again.reply);
  assert.deepEqual(b.result, a.result);
  assert.equal(b.state.ngoc, 2000 - 900);
  assert.equal(b.state.gacha.spins, 10);
  assert.equal(b.rev, a.rev);
});

test('sự kiện chưa mở / đã đóng → notActive (không trừ Ngọc, không ghi); đúng giây mở thì quay được, đúng giây đóng thì không', () => {
  const s = rich();
  for (const t of [win.start - 1, win.end, win.end + 5 * DAY_MS, win.start - 30 * DAY_MS]) {
    const e = run(s, 'spin', spin(1), ctxAt(t));
    assert.equal(errCode(e.reply), 'notActive', String(t));
    assert.equal(e.next, null);
  }
  for (const t of [win.start, win.end - 1]) applied(run(s, 'spin', spin(1), ctxAt(t)));
  // cửa sổ = days ngày từ 0 giờ VN ngày bắt đầu
  assert.equal(win.end - win.start, g.days * DAY_MS);
  assert.equal(win.start, Date.parse(`${g.start}T00:00:00+07:00`));
});

test('giá app hiện lệch → priceChanged; thiếu Ngọc → insufficient; tham số sai → invalid', () => {
  assert.equal(errCode(run(rich(), 'spin', spin(1, 90), ctxAt(OPEN)).reply), 'priceChanged');
  assert.equal(errCode(run(rich(), 'spin', spin(10, 1000), ctxAt(OPEN)).reply), 'priceChanged');
  assert.equal(errCode(run(stateWith({ ngoc: 99 }), 'spin', spin(1), ctxAt(OPEN)).reply), 'insufficient');
  assert.equal(errCode(run(stateWith({ ngoc: 899 }), 'spin', spin(10), ctxAt(OPEN)).reply), 'insufficient');
  applied(run(stateWith({ ngoc: 900 }), 'spin', spin(10), ctxAt(OPEN)));
  for (const args of [{}, { count: 2, expect: { price: 200 } }, { count: 0, expect: { price: 0 } }, { count: '1', expect: { price: 100 } },
    { count: 11, expect: { price: 900 } }, { count: 1 }, { count: 1, expect: { price: '100' } }]) {
    assert.equal(errCode(run(rich(), 'spin', args as Record<string, unknown>, ctxAt(OPEN)).reply), 'invalid', JSON.stringify(args));
  }
});

test('lịch sử giữ tối đa historyMax dòng, mới nhất ở đầu', () => {
  const old: GachaHistoryEntry[] = Array.from({ length: g.historyMax }, (_, i) => ({
    n: g.historyMax - i, kind: 'Quyt', itemId: '', quyt: 50, tier: 2, at: 1,
  }));
  const s0 = rich({ gacha: { pity: 3, spins: g.historyMax, history: old } });
  const s = applied(run(s0, 'spin', spin(10), ctxAt(OPEN, always50)));
  assert.equal(s.gacha.history.length, g.historyMax);
  assert.equal(s.gacha.history[0].n, g.historyMax + 10);
  assert.equal(s.gacha.history[9].n, g.historyMax + 1);
  assert.equal(s.gacha.history[10].n, g.historyMax);   // lịch sử cũ bắt đầu từ đây
  assert.equal(s.gacha.history[g.historyMax - 1].n, 11);
  assert.equal(validateState(s, config), null);
});

test('mô phỏng 3000 lần quay 10 (hạt giống cố định): không bao giờ quá 50 lượt không ra giới hạn, Ngọc trừ đúng, state luôn hợp lệ', () => {
  let s = stateWith({ ngoc: 3000 * 900 });
  const ctx = ctxAt(OPEN, seededRand(424242));
  let sinceLimited = 0, maxGap = 0, limited = 0;
  const startQuyt = s.quyt;
  let quytFromGacha = 0;
  for (let i = 0; i < 3000 && s.ngoc >= 900; i++) {
    const e = run(s, 'spin', spin(10), ctx);
    s = applied(e);
    for (const r of (okReply(e.reply).result as { results: GachaResultEntry[] }).results) {
      quytFromGacha += r.quyt;
      sinceLimited++;
      if (r.kind === 'LimitedNew' || r.kind === 'LimitedConverted') { limited++; maxGap = Math.max(maxGap, sinceLimited); sinceLimited = 0; }
    }
    // Giữ ví nhỏ để không chạm trần tiền của kiểm bất biến
    if (s.quyt > 1_000_000) s = { ...s, quyt: 0 };
  }
  assert.ok(maxGap <= g.pity, `khoảng cách lớn nhất giữa hai lần ra giới hạn = ${maxGap}`);
  assert.ok(limited >= 30_000 * 0.02 * 0.8, `ra giới hạn ${limited} lần / 30000`);
  assert.equal(s.gacha.spins, 30_000);
  assert.ok(quytFromGacha > 0 && startQuyt === 0);
});

test('spinHandler đứng một mình (không qua executeCommand) cũng không sửa state cũ', () => {
  const s0 = rich();
  const snapshot = structuredClone(s0);
  const r = (spinHandler as Handler)(s0, spin(10), ctxAt(OPEN, seededRand(3)));
  assert.ok('state' in r);
  assert.deepEqual(s0, snapshot);
});
