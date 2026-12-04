import { test } from 'node:test';
import assert from 'node:assert/strict';
import {
  BOT_AFTER_MS, BOT_GAP_MS, CONFIRM_MS, MmEffect, MmMember, Matchmaker, OFFLINE_DROP_MS, RESULT_KEEP_MS, RESULT_PRUNE_SLACK_MS,
  expelledMsg,
} from '../src/game/matchmaker';
import { Ban } from '../src/game/bans';
import { MmS2C, SeatsView } from '../src/game/protocol';
import { Identity } from '../src/game/types';
import { T0, seededRand } from './helpers';

const me = (uid: string): Identity => ({ uid, name: `Người ${uid}`, characterId: 'char_capy_ca' });

/** Nhóm người thật từ Phòng chờ (như RoomLogic.start gửi sang). */
const group = (...uids: string[]): MmMember[] =>
  uids.map(uid => ({ uid, player: { id: uid, name: uid, characterId: 'char_vit', isBot: false, ready: false } }));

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

/** Các tin loại `t` gửi cho uid. */
const msgs = (e: MmEffect[], uid: string, t: string): MmS2C[] =>
  e.flatMap(x => (x.kind === 'send' && x.uid === uid && x.msg.t === t ? [x.msg] : []));

/** Danh sách ghế gần nhất gửi cho uid. */
function seatsOf(e: MmEffect[], uid: string): SeatsView | null {
  const m = msgs(e, uid, 'seats').at(-1);
  return m?.t === 'seats' ? m.seats : null;
}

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
  assert.deepEqual(msgs(e, 'u2', 'cancelled'), [{ t: 'cancelled', by: 'u2' }]);
  assert.equal(sends(e, 'u1', 'requeued').length, 1);
});

test('HUỶ GHÉP trong nhóm từ phòng: cả nhóm nhận cancelled kèm by = người bấm, phòng mở lại, không ai bị khoá', () => {
  const mm = Matchmaker.empty(seededRand(17));
  mm.enqueueGroup('121212', 4, group('h', 'g'), T0);
  take(mm);
  mm.cancel('g', T0 + 3_000);
  const e = take(mm);
  for (const uid of ['h', 'g']) assert.deepEqual(msgs(e, uid, 'cancelled'), [{ t: 'cancelled', by: 'g' }]);
  assert.ok(e.some(x => x.kind === 'roomBack' && x.code === '121212'));
  assert.ok(!e.some(x => x.kind === 'expel'));
  assert.equal(mm.state.tables.length, 0);
});

test('soát #4: HUỶ GHÉP kèm mã vé chỉ huỷ đúng vé đó (lệnh huỷ gửi lại muộn không huỷ nhầm vé mới); không mã thì huỷ vé đang giữ', () => {
  const mm = Matchmaker.empty(seededRand(27));
  const old = mm.queue(me('u1'), 3, T0);
  mm.cancel('u1', T0 + 500, old);
  assert.deepEqual(msgs(take(mm), 'u1', 'cancelled'), [{ t: 'cancelled', by: 'u1' }]);
  const fresh = mm.queue(me('u1'), 3, T0 + 1_000);
  take(mm);
  mm.cancel('u1', T0 + 1_500, old);   // lệnh huỷ vé cũ tới muộn
  assert.equal(take(mm).length, 0);
  assert.ok(mm.state.tickets[fresh], 'vé mới còn nguyên');
  mm.cancel('u1', T0 + 2_000);   // máy chưa nhận 'queued' (không có mã vé)
  assert.deepEqual(msgs(take(mm), 'u1', 'cancelled'), [{ t: 'cancelled', by: 'u1' }]);
  assert.ok(!mm.state.tickets[fresh]);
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

// Sửa 30/11/2026 (Đợt 3, lỗi 3.2): trước đây "mất kết nối lúc đang tìm thì coi như huỷ". Luật mới: không huỷ vé.
test('mất kết nối (lúc đang tìm hay lúc xác nhận) KHÔNG huỷ vé: giữ chỗ, không báo ai', () => {
  const mm = Matchmaker.empty(seededRand(9));
  mm.queue(me('u1'), 3, T0);
  assert.equal(mm.disconnect('u1', T0 + 1_000), true);
  assert.equal(mm.state.tables.length, 1, 'đang tìm mà mất kết nối thì vẫn giữ vé');

  mm.queue(me('u2'), 2, T0);
  mm.queue(me('u3'), 2, T0);
  mm.disconnect('u3', T0 + 1_000);
  assert.equal(mm.state.tables.length, 2, 'đang xác nhận mà mất kết nối thì vẫn giữ bàn');
  assert.ok(!take(mm).some(x => x.kind === 'roomBack' || (x.kind === 'send' && x.msg.t === 'cancelled')));
  assert.equal(mm.disconnect('khongco', T0 + 1_000), false, 'không có vé thì không đổi gì');
});

// ============================================================
//  ĐỢT 3 (30/11/2026): RỚT MẠNG KHÔNG MẤT VÉ, GHÉP NHANH LẠI, RỜI PHÒNG LÚC ĐÃ XUẤT PHÁT
// ============================================================

test('3.2: rớt mạng lúc đang TÌM vẫn được xếp bàn; tới lượt xác nhận không về bấm thì bị khoá như hết giờ', () => {
  const mm = Matchmaker.empty(seededRand(12));
  const ticket = mm.queue(me('u1'), 2, T0);
  take(mm);
  assert.equal(mm.disconnect('u1', T0 + 1_000), true);
  assert.equal(mm.disconnect('u1', T0 + 1_500), false, 'đã ghi rớt rồi thì thôi');
  assert.deepEqual(take(mm), [], 'không huỷ, không báo ai');
  assert.ok(mm.state.tickets[ticket]);

  // Người khác vào cùng bàn → đủ người, sang xác nhận cùng người đang rớt.
  mm.queue(me('u2'), 2, T0 + 5_000);
  const conf = seatsOf(take(mm), 'u2');
  assert.equal(conf?.phase, 'confirm');
  assert.ok(conf?.seats.some(p => p?.id === 'u1'));
  mm.ready('u2', T0 + 6_000);
  const e = [...take(mm), ...runUntil(mm, T0 + 5_000 + CONFIRM_MS)];
  assert.ok(e.some(x => x.kind === 'expel' && x.uid === 'u1' && x.reason === 'SelfNotReady' && x.violation));
  assert.ok(!e.some(x => x.kind === 'expel' && x.uid === 'u2'));
  assert.equal(sends(e, 'u2', 'requeued').length, 1);
});

test('3.2: nhóm từ phòng, một người rớt lúc đang tìm: nhóm vẫn tìm; nối lại bằng vé cũ kịp bấm SẴN SÀNG thì vào ván', () => {
  const mm = Matchmaker.empty(seededRand(13));
  const ticket = mm.enqueueGroup('123456', 3, group('h', 'g'), T0);
  mm.join('h', ticket, T0);
  mm.join('g', ticket, T0);
  take(mm);
  mm.disconnect('g', T0 + 2_000);
  assert.deepEqual(take(mm), []);
  // 30 s: một bot vào → đủ 3, sang xác nhận; g vẫn ngồi trong bàn.
  assert.equal(seatsOf(runUntil(mm, T0 + BOT_AFTER_MS), 'h')?.phase, 'confirm');
  // g nối lại bằng vé cũ: 'queued' + 'seats' pha xác nhận.
  assert.ok(mm.join('g', ticket, T0 + BOT_AFTER_MS + 1_000));
  const back = take(mm);
  const q = msgs(back, 'g', 'queued')[0];
  assert.ok(q?.t === 'queued' && q.ticketId === ticket);
  assert.equal(seatsOf(back, 'g')?.phase, 'confirm');
  mm.ready('h', T0 + BOT_AFTER_MS + 2_000);
  mm.ready('g', T0 + BOT_AFTER_MS + 2_500);
  const e = [...take(mm), ...runUntil(mm, T0 + BOT_AFTER_MS + 7_000)];
  assert.ok(e.some(x => x.kind === 'createMatch'));
  assert.equal(sends(e, 'g', 'match').length, 1);
  assert.ok(e.some(x => x.kind === 'roomMatched' && x.code === '123456'));
});

test('3.2: nhóm từ phòng, người rớt không về: hết giờ xác nhận thì người đó bị khoá, bạn cùng phòng MateNotReady, phòng mở lại', () => {
  const mm = Matchmaker.empty(seededRand(5));
  const ticket = mm.enqueueGroup('123456', 3, group('h', 'g'), T0);
  mm.join('h', ticket, T0);
  take(mm);
  mm.disconnect('g', T0 + 1_000);
  runUntil(mm, T0 + BOT_AFTER_MS + 6_000);
  mm.ready('h', T0 + BOT_AFTER_MS + 7_000);
  const e = [...take(mm), ...runUntil(mm, T0 + BOT_AFTER_MS + CONFIRM_MS + 1_000)];
  assert.ok(e.some(x => x.kind === 'expel' && x.uid === 'g' && x.reason === 'SelfNotReady' && x.violation));
  assert.ok(e.some(x => x.kind === 'expel' && x.uid === 'h' && x.reason === 'MateNotReady' && !x.violation));
  assert.ok(e.some(x => x.kind === 'roomBack' && x.code === '123456'));
});

test('3.2: vé đang tìm có người mất kết nối quá 10 phút thì xoá vé, không khoá; vé nhóm báo cả nhóm, phòng mở lại', () => {
  const mm = Matchmaker.empty(seededRand(14));
  const ticket = mm.enqueueGroup('654321', 4, group('h', 'g'), T0);
  take(mm);
  mm.disconnect('g', T0 + 1_000);
  // Chỉ là chốt giữ bộ nhớ (thường bàn đã sang xác nhận từ lâu): gọi thẳng hẹn giờ lúc quá hạn, trước khi bot kịp vào.
  mm.tick(T0 + 1_000 + OFFLINE_DROP_MS);
  const e = take(mm);
  assert.ok(!e.some(x => x.kind === 'expel'));
  assert.deepEqual(msgs(e, 'h', 'cancelled'), [{ t: 'cancelled', by: 'g', reason: 'offline' }]);
  assert.ok(e.some(x => x.kind === 'roomBack' && x.code === '654321'));
  assert.equal(mm.state.tickets[ticket], undefined);
  assert.equal(mm.state.tables.length, 0);
});

test('3.3: Ghép nhanh lại khi vé cũ còn ở bàn đang xác nhận: về đúng màn xác nhận cũ (vé cũ, hạn chót, SẴN SÀNG đã bấm)', () => {
  const mm = Matchmaker.empty(seededRand(15));
  const old = mm.queue(me('u1'), 2, T0);
  mm.queue(me('u2'), 2, T0);
  take(mm);
  mm.ready('u1', T0 + 1_000);
  mm.disconnect('u1', T0 + 2_000);
  take(mm);
  assert.equal(mm.queue(me('u1'), 3, T0 + 4_000), old, 'không tạo vé mới (kể cả chọn cỡ bàn khác)');
  const e = take(mm);
  assert.deepEqual(e.map(x => (x.kind === 'send' ? `${x.uid}:${x.msg.t}` : x.kind)), ['u1:queued', 'u1:seats'], 'không ai bị ghép lại');
  const q = msgs(e, 'u1', 'queued')[0];
  assert.ok(q?.t === 'queued' && q.ticketId === old && q.tableSize === 2);
  const s = seatsOf(e, 'u1')!;
  assert.equal(s.phase, 'confirm');
  assert.equal(s.confirmDeadline, T0 + CONFIRM_MS, 'hạn chót còn lại của bàn cũ');
  assert.equal(s.seats.find(p => p?.id === 'u1')?.ready, true, 'SẴN SÀNG đã bấm vẫn giữ');
  assert.equal(Object.keys(mm.state.tickets).length, 2);
  mm.ready('u2', T0 + 5_000);
  const done = take(mm);
  assert.ok(done.some(x => x.kind === 'createMatch'));
  assert.equal(sends(done, 'u1', 'match').length, 1);
});

test('3.3: vé NHÓM đang xác nhận cũng được đưa về đúng bàn; không bấm thì hết giờ vẫn bị khoá', () => {
  const mm = Matchmaker.empty(seededRand(16));
  const ticket = mm.enqueueGroup('111111', 2, group('h', 'g'), T0);   // bàn 2: đủ người ngay, sang xác nhận
  take(mm);
  mm.ready('h', T0 + 1_000);
  assert.equal(mm.queue(me('g'), 2, T0 + 2_000), ticket);
  const e = take(mm);
  const q = msgs(e, 'g', 'queued')[0];
  assert.ok(q?.t === 'queued' && q.ticketId === ticket && q.group.length === 2);
  assert.equal(seatsOf(e, 'g')?.phase, 'confirm');
  const out = runUntil(mm, T0 + CONFIRM_MS);
  assert.ok(out.some(x => x.kind === 'expel' && x.uid === 'g' && x.reason === 'SelfNotReady' && x.violation));
  assert.ok(out.some(x => x.kind === 'expel' && x.uid === 'h' && x.reason === 'MateNotReady' && !x.violation));
  assert.ok(out.some(x => x.kind === 'roomBack' && x.code === '111111'));
});

test('3.3: Ghép nhanh lúc vé nhóm còn đang tìm: cả nhóm bị huỷ (cancelled by = mình), phòng mở lại; mình vào vé mới', () => {
  const mm = Matchmaker.empty(seededRand(18));
  const t = mm.enqueueGroup('222222', 4, group('h', 'g'), T0);
  take(mm);
  const mine = mm.queue(me('g'), 2, T0 + 1_000);
  const e = take(mm);
  assert.notEqual(mine, t);
  assert.deepEqual(msgs(e, 'h', 'cancelled'), [{ t: 'cancelled', by: 'g' }]);
  assert.equal(sends(e, 'g', 'cancelled').length, 0, 'không gửi cho chính mình (kết nối mới sẽ bị dừng)');
  assert.ok(e.some(x => x.kind === 'roomBack' && x.code === '222222'));
  const q = msgs(e, 'g', 'queued')[0];
  assert.ok(q?.t === 'queued' && q.ticketId === mine);
  assert.equal(mm.state.tickets[t], undefined);
});

test('xuất phát từ phòng khi vé Ghép nhanh cũ của một người còn đang xác nhận: bỏ vé cũ, chưa bấm thì tính vi phạm, bàn cũ ghép tiếp', () => {
  const mm = Matchmaker.empty(seededRand(19));
  mm.queue(me('g'), 2, T0);
  mm.queue(me('x'), 2, T0);
  take(mm);
  mm.ready('x', T0 + 1_000);
  const t = mm.enqueueGroup('313131', 3, group('h', 'g'), T0 + 2_000);
  const e = take(mm);
  assert.ok(e.some(x => x.kind === 'expel' && x.uid === 'g' && x.reason === 'SelfNotReady' && x.violation));
  assert.equal(sends(e, 'x', 'requeued').length, 1);
  assert.equal(mm.ticketOf('g')?.id, t, 'g đi cùng nhóm mới');
});

test('3.10: phòng báo một người rời lúc đã xuất phát (cancelFor): đúng phòng thì huỷ cả nhóm (by, reason left), không roomBack', () => {
  const mm = Matchmaker.empty(seededRand(20));
  const t = mm.enqueueGroup('333333', 3, group('h', 'g'), T0);
  mm.queue(me('solo'), 3, T0);
  take(mm);
  assert.equal(mm.cancelFor('999999', 'g', T0 + 500), false, 'khác phòng');
  assert.equal(mm.cancelFor('333333', 'solo', T0 + 500), false, 'vé Ghép nhanh của người khác');
  assert.deepEqual(take(mm), []);
  assert.equal(mm.cancelFor('333333', 'g', T0 + 500), true);
  const e = take(mm);
  for (const uid of ['h', 'g']) assert.deepEqual(msgs(e, uid, 'cancelled'), [{ t: 'cancelled', by: 'g', reason: 'left' }]);
  assert.ok(!e.some(x => x.kind === 'roomBack' || x.kind === 'expel'), 'phòng tự mở lại; không ai bị khoá');
  assert.equal(mm.state.tickets[t], undefined);
  assert.ok(mm.ticketOf('solo'), 'vé khác cùng bàn vẫn tìm tiếp');
  assert.equal(mm.cancelFor('333333', 'g', T0 + 600), false, 'vé đã huỷ');
});

// ============================================================
//  NỐI LẠI BẰNG VÉ CŨ: MÁY CHỦ NHỚ KẾT QUẢ VÉ
// ============================================================

/** Làm như MatchmakerDO.apply: gửi xong tin 'match' / 'expelled' (khoá điền lúc gửi) thì báo lại Matchmaker. */
function deliver(mm: Matchmaker, effects: MmEffect[], ban: Ban | null): void {
  for (const e of effects) {
    if (e.kind === 'send' && e.msg.t === 'match') mm.delivered(e.uid, e.msg);
    if (e.kind === 'expel') mm.delivered(e.uid, expelledMsg(e.reason, e.violation ? ban : null));
  }
}

test('rớt mạng sau khi bấm SẴN SÀNG, bàn mở ván: join vé cũ nhận lại đúng tin match', () => {
  const mm = Matchmaker.empty(seededRand(10));
  const ticket = mm.queue(me('u1'), 2, T0);
  mm.queue(me('u2'), 2, T0);
  take(mm);
  mm.ready('u1', T0 + 1_000);
  mm.disconnect('u1', T0 + 1_500);   // đang xác nhận: máy chủ giữ chỗ
  mm.ready('u2', T0 + 2_000);
  const e = take(mm);
  const sent = sends(e, 'u1', 'match')[0];
  assert.ok(sent?.kind === 'send');

  // Nối lại đúng lúc Durable Object còn đang tạo ván (tin 'match' chưa gửi xong): không gửi trùng, không báo lỗi —
  // tin đang trên đường tới mọi kết nối của u1, kể cả kết nối mới.
  assert.ok(mm.join('u1', ticket, T0 + 2_100));
  assert.deepEqual(take(mm), []);

  deliver(mm, e, null);
  assert.ok(mm.join('u1', ticket, T0 + 5 * 60_000));
  assert.deepEqual(take(mm), [{ kind: 'send', uid: 'u1', msg: sent.msg }]);
  assert.ok(!mm.join('u2', ticket, T0 + 5 * 60_000), 'u2 không thuộc vé này');
  assert.ok(!mm.join('u1', 't_khongcove0000', T0 + 5 * 60_000), 'vé không có');
});

test('vé bị loại (hết giờ xác nhận): join vé cũ nhận lại đúng tin expelled kèm khoá; người cùng nhóm MateNotReady', () => {
  const mm = Matchmaker.empty(seededRand(5));
  const members = ['h', 'g'].map(uid => ({ uid, player: { id: uid, name: uid, characterId: 'char_vit', isBot: false, ready: false } }));
  const ticket = mm.enqueueGroup('123456', 3, members, T0);
  take(mm);
  runUntil(mm, T0 + BOT_AFTER_MS + 6_000);
  mm.ready('h', T0 + BOT_AFTER_MS + 7_000);
  const e = runUntil(mm, T0 + BOT_AFTER_MS + CONFIRM_MS + 1_000);
  const ban: Ban = { level: 2, until: T0 + 20 * 60_000 };
  deliver(mm, e, ban);

  const at = T0 + BOT_AFTER_MS + CONFIRM_MS + 60_000;
  assert.ok(mm.join('g', ticket, at));
  assert.deepEqual(take(mm), [{ kind: 'send', uid: 'g', msg: { t: 'expelled', reason: 'SelfNotReady', ban } }]);
  assert.ok(mm.join('h', ticket, at));
  assert.deepEqual(take(mm), [{ kind: 'send', uid: 'h', msg: { t: 'expelled', reason: 'MateNotReady', ban: null } }]);
});

test('kết quả vé giữ 10 phút: quá hạn thì join báo không còn vé; tự hẹn giờ dọn cả bộ nhớ lưu', () => {
  const ban: Ban = { level: 1, until: T0 + 5 * 60_000 };
  const setup = () => {
    const mm = Matchmaker.empty(seededRand(8));
    const ticket = mm.queue(me('u1'), 3, T0);
    take(mm);
    mm.abandon('u1', T0 + 2_000);   // bị đẩy ra ngoài ý muốn: cũng là "bị loại"
    deliver(mm, take(mm), ban);
    assert.deepEqual([...mm.changedResults], [ticket]);
    mm.changedResults.clear();      // như MatchmakerDO.saveResults đã ghi
    return { mm, ticket };
  };
  const doneAt = T0 + 2_000;

  // Còn hạn: gửi lại; tới đúng hạn: false (Durable Object báo lỗi 'ticket'), kết quả bị dọn.
  const a = setup();
  assert.ok(a.mm.join('u1', a.ticket, doneAt + RESULT_KEEP_MS - 1));
  assert.deepEqual(take(a.mm), [{ kind: 'send', uid: 'u1', msg: { t: 'expelled', reason: 'SelfNotReady', ban } }]);
  assert.ok(!a.mm.join('u1', a.ticket, doneAt + RESULT_KEEP_MS));
  assert.deepEqual(take(a.mm), []);
  assert.deepEqual(a.mm.results, {});
  assert.deepEqual([...a.mm.changedResults], [a.ticket], 'phải báo Durable Object xoá khoá đã lưu');

  // Không ai làm gì: hẹn giờ tự thức dậy dọn (gộp đợt, trễ hơn hạn RESULT_PRUNE_SLACK_MS).
  const b = setup();
  assert.equal(b.mm.nextWake(), doneAt + RESULT_KEEP_MS + RESULT_PRUNE_SLACK_MS);
  b.mm.tick(b.mm.nextWake()!);
  assert.deepEqual(b.mm.results, {});
  assert.deepEqual([...b.mm.changedResults], [b.ticket]);
  assert.equal(b.mm.nextWake(), null);
});

test('nạp lại kết quả đã lưu (Durable Object thức dậy): tin đã gửi thì còn, tin chưa gửi xong lúc lưu thì bỏ', () => {
  const mm = Matchmaker.empty(seededRand(8));
  const t1 = mm.queue(me('u1'), 3, T0);
  mm.abandon('u1', T0 + 1_000);
  deliver(mm, take(mm), null);
  const t2 = mm.queue(me('u2'), 3, T0);
  mm.abandon('u2', T0 + 1_000);
  take(mm);                          // chưa gửi xong thì Durable Object chạy lại từ đầu
  const stored = JSON.parse(JSON.stringify(mm.results));

  const b = Matchmaker.empty(seededRand(1));
  for (const id of Object.keys(stored)) b.restoreResult(id, stored[id]);
  assert.ok(b.join('u1', t1, T0 + 60_000));
  assert.deepEqual(take(b), [{ kind: 'send', uid: 'u1', msg: { t: 'expelled', reason: 'SelfNotReady', ban: null } }]);
  assert.ok(!b.join('u2', t2, T0 + 60_000));
});

test('A2: lần flush mang tin kết quả ném lỗi giữa chừng: nối lại bằng vé cũ nhận lại tin đã nhớ, không im lặng mãi', () => {
  const mm = Matchmaker.empty(seededRand(11));
  const ticket = mm.queue(me('u1'), 2, T0);
  const t2 = mm.queue(me('u2'), 2, T0);
  mm.takeEffects();
  mm.ready('u1', T0 + 1_000);
  mm.ready('u2', T0 + 2_000);
  // Như MatchmakerDO.flush: nhận hiệu ứng; tạo ván ném lỗi nên tin 'match' chưa kịp gửi.
  const { effects, results } = mm.takeEffects();
  const sent = effects.find(x => x.kind === 'send' && x.uid === 'u1' && x.msg.t === 'match');
  assert.ok(sent?.kind === 'send');
  assert.deepEqual(results, [[ticket, 'u1'], [t2, 'u2']], 'lần flush này mang kết quả của cả hai vé');

  // Lần flush đó còn đang chạy: nối lại thì im lặng (tin sẽ tới cả kết nối mới).
  assert.ok(mm.join('u1', ticket, T0 + 2_100));
  assert.deepEqual(mm.takeEffects().effects, []);

  // Lần flush kết thúc (ném lỗi): settle → nối lại nhận ĐÚNG tin đã nhớ, kết quả được ghi lại (sent = true).
  mm.changedResults.clear();
  mm.settle(results);
  assert.ok(mm.changedResults.has(ticket));
  assert.ok(mm.join('u1', ticket, T0 + 3_000));
  assert.deepEqual(mm.takeEffects().effects, [{ kind: 'send', uid: 'u1', msg: sent.msg }]);

  // Tin bị loại (expelled) chưa kịp ghi vi phạm: gửi lại với ban = null. Không có kết quả nào → false (lỗi 'ticket').
  const t3 = mm.queue(me('u3'), 3, T0);
  mm.takeEffects();
  mm.abandon('u3', T0 + 1_000);
  mm.settle(mm.takeEffects().results);
  assert.ok(mm.join('u3', t3, T0 + 5_000));
  assert.deepEqual(mm.takeEffects().effects, [{ kind: 'send', uid: 'u3', msg: { t: 'expelled', reason: 'SelfNotReady', ban: null } }]);
  assert.ok(!mm.join('u3', 't_khongcove0000', T0 + 5_000));
});

test('A2: lần flush gửi xong bình thường thì settle không đổi gì (tin đã gửi giữ nguyên, kể cả mức khoá)', () => {
  const mm = Matchmaker.empty(seededRand(8));
  const ticket = mm.queue(me('u1'), 3, T0);
  mm.takeEffects();
  mm.abandon('u1', T0 + 2_000);
  const { effects, results } = mm.takeEffects();
  const ban: Ban = { level: 3, until: T0 + 20 * 60_000 };
  deliver(mm, effects, ban);
  mm.changedResults.clear();
  mm.settle(results);
  assert.equal(mm.changedResults.size, 0);
  assert.ok(mm.join('u1', ticket, T0 + 60_000));
  assert.deepEqual(take(mm), [{ kind: 'send', uid: 'u1', msg: { t: 'expelled', reason: 'SelfNotReady', ban } }]);
});

test('rà 02/12 K35 (lỗi 3.7): tạo ván hỏng → cả bàn về tìm tiếp (requeued), vé còn, không khoá ai, kết quả vé không nhớ', () => {
  const mm = Matchmaker.empty(seededRand(35));
  mm.queue(me('u1'), 2, T0);
  mm.queue(me('u2'), 2, T0 + 1_000);
  take(mm);
  mm.ready('u1', T0 + 2_000);
  mm.ready('u2', T0 + 3_000);
  const e = take(mm);
  const create = e.find(x => x.kind === 'createMatch');
  assert.ok(create?.kind === 'createMatch' && create.restore != null);
  if (create?.kind !== 'createMatch' || create.restore == null) return;
  assert.equal(mm.state.tables.length, 0);
  mm.matchFailed(create.matchId, create.restore, T0 + 4_000);
  assert.ok(mm.failedMatches.has(create.matchId), 'Durable Object bỏ các tin match của ván này');
  assert.equal(mm.state.tables.length, 1);
  assert.equal(mm.state.tables[0].phase, 'confirm', 'đủ ghế thì vào xác nhận lại ngay');
  assert.equal(Object.keys(mm.state.tickets).length, 2);
  const after = take(mm);
  assert.equal(sends(after, 'u1', 'requeued').length, 1);
  assert.ok(!after.some(x => x.kind === 'expel'), 'không ai bị khoá');
  assert.equal(Object.keys(mm.results).length, 0, 'không nhớ tin match của ván hỏng');
});

// ---------------------------------------------------------------- thống kê: thời gian chờ + kiểu ván (Docs/KeHoach_ThongKe.md Đợt 6)

test('mở ván: hiệu ứng createMatch mang kiểu ván + thời gian chờ từng người thật (từ lúc vé được tạo); vé Ghép nhanh = quick', () => {
  const mm = Matchmaker.empty(seededRand(40));
  mm.queue(me('u1'), 2, T0);
  mm.queue(me('u2'), 2, T0 + 5_000);
  take(mm);
  mm.ready('u1', T0 + 6_000);
  mm.ready('u2', T0 + 9_000);
  const create = take(mm).find(x => x.kind === 'createMatch');
  assert.ok(create?.kind === 'createMatch');
  if (create?.kind === 'createMatch') {
    assert.equal(create.matchKind, 'quick');
    assert.deepEqual(create.waits, [{ uid: 'u1', kind: 'quick', waitMs: 9_000 }, { uid: 'u2', kind: 'quick', waitMs: 4_000 }]);
  }
});

test('mở ván với bot giấu kín: người thật chờ tới lúc ván mở (gồm cả giai đoạn thêm máy + xác nhận); số máy lấy từ seats', () => {
  const mm = Matchmaker.empty(seededRand(41));
  mm.queue(me('u1'), 3, T0);
  take(mm);
  runUntil(mm, T0 + BOT_AFTER_MS + 3 * BOT_GAP_MS + 6_000);
  const at = T0 + BOT_AFTER_MS + 3 * BOT_GAP_MS + 6_000;
  mm.ready('u1', at);
  const create = take(mm).find(x => x.kind === 'createMatch');
  assert.ok(create?.kind === 'createMatch');
  if (create?.kind === 'createMatch') {
    assert.equal(create.seats.filter(s => s.uid == null).length, 2);
    assert.deepEqual(create.waits, [{ uid: 'u1', kind: 'quick', waitMs: at - T0 }]);
  }
});

test('nhóm từ Phòng chờ: vé có mã phòng → kind room, kiểu ván room; thời gian chờ tính từ lúc phòng XUẤT PHÁT', () => {
  const mm = Matchmaker.empty(seededRand(42));
  mm.enqueueGroup('123456', 2, group('a', 'b'), T0 + 2_000);
  take(mm);
  mm.join('a', Object.keys(mm.state.tickets)[0], T0 + 3_000);
  mm.join('b', Object.keys(mm.state.tickets)[0], T0 + 3_000);
  mm.ready('a', T0 + 4_000);
  mm.ready('b', T0 + 6_500);
  const create = take(mm).find(x => x.kind === 'createMatch');
  assert.ok(create?.kind === 'createMatch');
  if (create?.kind === 'createMatch') {
    assert.equal(create.matchKind, 'room');
    assert.deepEqual(create.waits.map(w => [w.uid, w.kind, w.waitMs]), [['a', 'room', 4_500], ['b', 'room', 4_500]]);
  }
});

test('vé từ bản lưu cũ không có queuedAt → waitMs null (không ghi thời gian chờ); vé mới luôn có queuedAt', () => {
  const mm = Matchmaker.empty(seededRand(43));
  mm.queue(me('u1'), 2, T0);
  mm.queue(me('u2'), 2, T0 + 1_000);
  const tickets = Object.values(mm.state.tickets);
  assert.ok(tickets.every(t => typeof t.queuedAt === 'number'));
  delete tickets.find(t => t.members[0].uid === 'u1')!.queuedAt;
  take(mm);
  mm.ready('u1', T0 + 2_000);
  mm.ready('u2', T0 + 3_000);
  const create = take(mm).find(x => x.kind === 'createMatch');
  assert.ok(create?.kind === 'createMatch');
  if (create?.kind === 'createMatch') assert.deepEqual(create.waits, [{ uid: 'u1', kind: 'quick', waitMs: null }, { uid: 'u2', kind: 'quick', waitMs: 2_000 }]);
});
