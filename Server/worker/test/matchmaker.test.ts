import { test } from 'node:test';
import assert from 'node:assert/strict';
import { BOT_AFTER_MS, BOT_GAP_MS, CONFIRM_MS, MmEffect, Matchmaker } from '../src/game/matchmaker';
import { Identity } from '../src/game/types';
import { T0, seededRand } from './helpers';

const me = (uid: string): Identity => ({ uid, name: `Người ${uid}`, characterId: 'char_capy_ca' });

function take(mm: Matchmaker): MmEffect[] {
  const e = mm.effects;
  mm.effects = [];
  return e;
}

/** Chạy hẹn giờ tới `until`. */
function runUntil(mm: Matchmaker, until: number): MmEffect[] {
  const all: MmEffect[] = [];
  for (let i = 0; i < 1000; i++) {
    const n = mm.nextWake();
    if (n == null || n > until) break;
    mm.tick(n);
    all.push(...take(mm));
  }
  return all;
}

const sends = (e: MmEffect[], uid: string, t: string) => e.filter(x => x.kind === 'send' && x.uid === uid && x.msg.t === t);

test('ghép nhanh một mình: 30 s không có ai thì bot giấu kín vào từng ghế, đủ bàn đếm 15 s, sẵn sàng thì mở ván', () => {
  const mm = Matchmaker.empty(seededRand(1));
  mm.queue(me('u1'), 4, T0);
  let e = take(mm);
  assert.equal(sends(e, 'u1', 'queued').length, 1);

  // Trước 30 s chưa có bot nào.
  e = runUntil(mm, T0 + BOT_AFTER_MS - 1);
  assert.equal(e.length, 0);

  // 30 s, 31,5 s, 33 s: ba bot lần lượt vào → đủ bàn, sang xác nhận.
  e = runUntil(mm, T0 + BOT_AFTER_MS + 2 * BOT_GAP_MS);
  const last = sends(e, 'u1', 'seats').at(-1)!;
  assert.ok(last.kind === 'send' && last.msg.t === 'seats');
  if (last.kind === 'send' && last.msg.t === 'seats') {
    assert.equal(last.msg.seats.phase, 'confirm');
    assert.equal(last.msg.seats.seats.filter(s => s != null).length, 4);
    assert.ok(last.msg.seats.seats.slice(1).every(s => s != null && !s.isBot), 'bot giấu kín phải không có nhãn bot');
  }

  // Bot bấm sẵn sàng trong vòng 6 s; mình bấm → mở ván.
  runUntil(mm, T0 + BOT_AFTER_MS + 2 * BOT_GAP_MS + 6_000);
  mm.ready('u1', T0 + BOT_AFTER_MS + 2 * BOT_GAP_MS + 6_000);
  e = take(mm);
  const create = e.find(x => x.kind === 'createMatch');
  assert.ok(create && create.kind === 'createMatch');
  if (create?.kind === 'createMatch') {
    assert.equal(create.seats.length, 4);
    assert.equal(create.seats.filter(s => s.uid != null).length, 1);
  }
  const match = sends(e, 'u1', 'match')[0];
  assert.ok(match && match.kind === 'send' && match.msg.t === 'match' && match.msg.you === 0);
  // createMatch phải đi TRƯỚC tin 'match'.
  assert.ok(e.indexOf(create!) < e.indexOf(match));
  assert.equal(mm.state.tables.length, 0);
  assert.equal(Object.keys(mm.state.tickets).length, 0);
});

test('hết 15 s mà mình chưa bấm: bị khoá ghép trận (vi phạm), bàn giải tán', () => {
  const mm = Matchmaker.empty(seededRand(2));
  mm.queue(me('u1'), 2, T0);
  take(mm);
  const e = runUntil(mm, T0 + BOT_AFTER_MS + CONFIRM_MS + 1);
  const ex = e.find(x => x.kind === 'expel');
  assert.deepEqual(ex, { kind: 'expel', uid: 'u1', reason: 'SelfNotReady', violation: true });
  assert.equal(mm.state.tables.length, 0);
});

test('hai người cùng tìm bàn 2: vào chung bàn ngay, không cần bot', () => {
  const mm = Matchmaker.empty(seededRand(3));
  mm.queue(me('u1'), 2, T0);
  mm.queue(me('u2'), 2, T0 + 5_000);
  take(mm);
  assert.equal(mm.state.tables.length, 1);
  mm.ready('u1', T0 + 6_000);
  mm.ready('u2', T0 + 7_000);
  const e = take(mm);
  const create = e.find(x => x.kind === 'createMatch');
  assert.ok(create?.kind === 'createMatch' && create.seats.every(s => s.uid != null));
});

test('khác cỡ bàn thì không ghép chung', () => {
  const mm = Matchmaker.empty(seededRand(4));
  mm.queue(me('u1'), 2, T0);
  mm.queue(me('u2'), 3, T0);
  assert.equal(mm.state.tables.length, 2);
});

test('nhóm từ phòng: một người chưa bấm → người đó bị khoá, người cùng nhóm về (không khoá), phòng mở lại', () => {
  const mm = Matchmaker.empty(seededRand(5));
  const members = ['h', 'g'].map(uid => ({ uid, player: { id: uid, name: uid, characterId: 'char_vit', isBot: false, ready: false } }));
  const ticket = mm.enqueueGroup('123456', 3, members, T0);
  assert.ok(mm.join('h', ticket, T0));
  assert.ok(!mm.join('la', ticket, T0));
  take(mm);
  runUntil(mm, T0 + BOT_AFTER_MS + 6_000);   // một bot vào, đủ 3, bot sẵn sàng
  mm.ready('h', T0 + BOT_AFTER_MS + 7_000);
  const e = runUntil(mm, T0 + BOT_AFTER_MS + CONFIRM_MS + 1_000);
  assert.ok(e.some(x => x.kind === 'expel' && x.uid === 'g' && x.reason === 'SelfNotReady' && x.violation));
  assert.ok(e.some(x => x.kind === 'expel' && x.uid === 'h' && x.reason === 'MateNotReady' && !x.violation));
  assert.ok(e.some(x => x.kind === 'roomBack' && x.code === '123456'));
});

test('một nhóm chưa sẵn sàng thì nhóm kia ghép tiếp (requeued), lượt ghép thứ 2', () => {
  const mm = Matchmaker.empty(seededRand(6));
  mm.queue(me('u1'), 2, T0);
  mm.queue(me('u2'), 2, T0);
  take(mm);
  mm.ready('u1', T0 + 1_000);
  const e = runUntil(mm, T0 + CONFIRM_MS + 1);
  assert.ok(e.some(x => x.kind === 'expel' && x.uid === 'u2' && x.violation));
  assert.equal(sends(e, 'u1', 'requeued').length, 1);
  const seats = sends(e, 'u1', 'seats').at(-1)!;
  assert.ok(seats.kind === 'send' && seats.msg.t === 'seats' && seats.msg.seats.phase === 'search' && seats.msg.seats.round === 2);
});

test('huỷ chủ động không tính vi phạm; huỷ giữa lúc xác nhận thì người còn lại ghép lại', () => {
  const mm = Matchmaker.empty(seededRand(7));
  mm.queue(me('u1'), 2, T0);
  mm.queue(me('u2'), 2, T0);
  take(mm);
  mm.cancel('u2', T0 + 1_000);
  const e = take(mm);
  assert.ok(!e.some(x => x.kind === 'expel'));
  assert.equal(sends(e, 'u2', 'cancelled').length, 1);
  assert.equal(sends(e, 'u1', 'requeued').length, 1);
});

test('bỏ màn ghép ngoài ý muốn (abandon) luôn tính vi phạm', () => {
  const mm = Matchmaker.empty(seededRand(8));
  mm.queue(me('u1'), 3, T0);
  take(mm);
  mm.abandon('u1', T0 + 2_000);
  const e = take(mm);
  assert.deepEqual(e.find(x => x.kind === 'expel'), { kind: 'expel', uid: 'u1', reason: 'SelfNotReady', violation: true });
  assert.equal(mm.state.tables.length, 0);
});

test('mất kết nối lúc đang tìm thì coi như huỷ; lúc đang xác nhận thì giữ chỗ tới hết giờ', () => {
  const mm = Matchmaker.empty(seededRand(9));
  mm.queue(me('u1'), 3, T0);
  mm.disconnect('u1', T0 + 1_000);
  assert.equal(mm.state.tables.length, 0);

  mm.queue(me('u2'), 2, T0);
  mm.queue(me('u3'), 2, T0);
  mm.disconnect('u3', T0 + 1_000);
  assert.equal(mm.state.tables.length, 1, 'đang xác nhận mà mất kết nối thì vẫn giữ bàn');
});
