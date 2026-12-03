// Quà 7 ngày (Đợt 2): chuỗi 7 ngày rồi quay về ngày 1, lỡ ngày về ngày 1, sang ngày đúng 0 giờ giờ VN, ngày lưu nằm sau hôm nay.
import { test } from 'node:test';
import assert from 'node:assert/strict';
import { validateState } from '../src/game/economy/state';
import { addDays, applied, config, ctxAt, errCode, okReply, rid, run, stateWith, vnTime } from './ecoHelpers';

const D1 = '2026-12-10';
const AMOUNTS = config.shop.dailyQuyt;   // [10, 15, 20, 25, 30, 40, 100]
const claim = (s: ReturnType<typeof stateWith>, now: number) => run(s, 'daily', {}, ctxAt(now));

test('cấu hình quà: 7 ngày', () => assert.equal(AMOUNTS.length, 7));

test('lần đầu: nhận ngày 1, ghi ngày nhận (giờ VN), count = 1', () => {
  const e = claim(stateWith(), vnTime(D1, 9));
  const s = applied(e);
  assert.equal(s.quyt, AMOUNTS[0]);
  assert.deepEqual(s.daily, { count: 1, last: D1 });
  assert.deepEqual(okReply(e.reply).result, { claimed: true, dayIndex: 0, amount: AMOUNTS[0] });
  assert.equal(validateState(s, config), null);
});

test('cùng ngày nhận lần hai → alreadyClaimed, không ghi', () => {
  const s = applied(claim(stateWith(), vnTime(D1, 9)));
  const e = claim(s, vnTime(D1, 23, 59, 59, 999));
  assert.equal(errCode(e.reply), 'alreadyClaimed');
  assert.equal(e.next, null);
});

test('chuỗi 7 ngày liên tiếp nhận đúng từng mức, ngày 8 quay về ngày 1', () => {
  let s = stateWith();
  const got: number[] = [];
  for (let i = 0; i < 9; i++) {
    const before = s.quyt;
    s = applied(claim(s, vnTime(addDays(D1, i), 8 + (i % 5))));
    got.push(s.quyt - before);
  }
  assert.deepEqual(got, [...AMOUNTS, AMOUNTS[0], AMOUNTS[1]]);
  assert.deepEqual(s.daily, { count: 2, last: addDays(D1, 8) });
});

test('xong ngày 7: count = 7, hôm sau về ngày 1 (count % 7)', () => {
  let s = stateWith();
  for (let i = 0; i < 7; i++) s = applied(claim(s, vnTime(addDays(D1, i), 10)));
  assert.equal(s.daily.count, 7);
  const e = claim(s, vnTime(addDays(D1, 7), 10));
  assert.equal(okReply(e.reply).result && (okReply(e.reply).result as { dayIndex: number }).dayIndex, 0);
  assert.equal(applied(e).daily.count, 1);
});

test('lỡ một ngày (hoặc nhiều) → về ngày 1, giữ Quýt đã có', () => {
  let s = stateWith();
  for (let i = 0; i < 3; i++) s = applied(claim(s, vnTime(addDays(D1, i), 10)));   // ngày 1, 2, 3
  const quytBefore = s.quyt;
  const e = claim(s, vnTime(addDays(D1, 4), 10));   // bỏ lỡ ngày thứ 4 (D1+3)
  s = applied(e);
  assert.equal(s.quyt - quytBefore, AMOUNTS[0]);
  assert.deepEqual(s.daily, { count: 1, last: addDays(D1, 4) });
  // lỡ cả tháng
  s = applied(claim(s, vnTime(addDays(D1, 40), 10)));
  assert.equal(s.daily.count, 1);
});

test('qua 0 giờ giờ VN: 23:59:59.999 còn là hôm nay, 00:00:00.000 là ngày kế (không phải nửa đêm UTC)', () => {
  let s = applied(claim(stateWith(), vnTime(D1, 23, 59, 59, 998)));
  assert.equal(s.daily.last, D1);
  // 23:59:59.999 VN vẫn là D1 → đã nhận
  assert.equal(errCode(claim(s, vnTime(D1, 23, 59, 59, 999)).reply), 'alreadyClaimed');
  // 00:00:00.000 VN của D1+1 = 17:00:00.000 UTC của D1
  const midnight = vnTime(addDays(D1, 1), 0, 0, 0, 0);
  assert.equal(new Date(midnight).toISOString(), `${D1}T17:00:00.000Z`);
  s = applied(claim(s, midnight));
  assert.deepEqual(s.daily, { count: 2, last: addDays(D1, 1) });
  assert.equal(s.quyt, AMOUNTS[0] + AMOUNTS[1]);
});

test('nửa đêm UTC (07:00 giờ VN) KHÔNG phải ranh giới ngày', () => {
  const s = applied(claim(stateWith(), vnTime(D1, 6, 59)));   // 23:59 UTC ngày trước
  assert.equal(errCode(claim(s, vnTime(D1, 7, 1)).reply), 'alreadyClaimed');   // 00:01 UTC — vẫn cùng ngày VN
});

test('ngày nhận đã lưu nằm SAU hôm nay → giữ chuỗi, ghi lại là hôm nay (coi như hôm nay đã nhận), không phát Quýt; mai nhận tiếp ngày kế', () => {
  const s0 = stateWith({ quyt: 77, daily: { count: 3, last: addDays(D1, 5) } });
  const e = claim(s0, vnTime(D1, 12));
  const s1 = applied(e);   // ok — vì lần tự sửa là thay đổi state thật, được ghi
  assert.deepEqual(okReply(e.reply).result, { claimed: false, corrected: true });
  assert.equal(s1.quyt, 77);
  assert.deepEqual(s1.daily, { count: 3, last: D1 });
  // Ngay sau đó hôm nay đã nhận.
  assert.equal(errCode(claim(s1, vnTime(D1, 13)).reply), 'alreadyClaimed');
  // Hôm sau: tiếp ngày 4 (count 3 → dayIndex 3).
  const s2 = applied(claim(s1, vnTime(addDays(D1, 1), 9)));
  assert.equal(s2.quyt - 77, AMOUNTS[3]);
  assert.equal(s2.daily.count, 4);
});

test('gửi lại cùng reqId không nhận hai lần, trả kết quả cũ', () => {
  const id = rid();
  const first = run(stateWith(), 'daily', {}, ctxAt(vnTime(D1, 9)), id);
  const s = applied(first);
  const again = run(s, 'daily', {}, ctxAt(vnTime(D1, 9, 0, 5)), id);
  assert.equal(again.next, null);
  assert.deepEqual(okReply(again.reply).result, okReply(first.reply).result);
  assert.equal(okReply(again.reply).state.quyt, AMOUNTS[0]);
});
