import { test } from 'node:test';
import assert from 'node:assert/strict';
import { GONE_MATCH_KEEP_MS, HOST_AWAY_MS, ROOM_TIMEOUT_MS, RoomEffect, RoomLogic } from '../src/game/room';
import { RoomView } from '../src/game/protocol';
import { Identity } from '../src/game/types';
import { T0, seededRand } from './helpers';

const who = (uid: string): Identity => ({ uid, name: `Tên ${uid}`, characterId: 'char_capy_ca' });

function take(r: RoomLogic): RoomEffect[] {
  const e = r.effects;
  r.effects = [];
  return e;
}

/** Tin 'room' gần nhất gửi cho uid. */
function roomOf(e: RoomEffect[], uid: string): RoomView | null {
  const rooms = e.flatMap(x => (x.kind === 'send' && x.uid === uid && x.msg.t === 'room' ? [x.msg.room] : []));
  return rooms.at(-1) ?? null;
}

/** [id, online, ready] từng ghế. */
const seatsLine = (v: RoomView | null) => v?.players.map(p => [p.id, p.online, p.ready]);

test('vào phòng: Ok, hết ghế → Full, bị mời ra → Kicked, đang ghép bàn → Started', () => {
  const r = RoomLogic.create('111111', who('h'), T0, seededRand(1));
  assert.equal(r.join(who('a')), 'Ok');
  assert.equal(r.join(who('b')), 'Full');
  r.setSeatCount('h', 3);
  assert.equal(r.join(who('b')), 'Ok');
  r.kick('h', 'b');
  const e = take(r);
  assert.ok(e.some(x => x.kind === 'send' && x.uid === 'b' && x.msg.t === 'closed' && x.msg.reason === 'Kicked'));
  assert.ok(e.some(x => x.kind === 'drop' && x.uid === 'b'));
  assert.equal(r.join(who('b')), 'Kicked');
  // Nối lại khi đang trong phòng vẫn Ok.
  assert.equal(r.join(who('a')), 'Ok');
});

test('chỉ chủ phòng đổi ghế / thêm bot; không bớt ghế đang có người', () => {
  const r = RoomLogic.create('222222', who('h'), T0, seededRand(2));
  r.join(who('a'));
  r.setSeatCount('a', 4);
  assert.equal(r.state.seatCount, 2);
  r.setSeatCount('h', 4);
  r.addBot('h');
  r.addBot('h');
  assert.equal(r.state.players.length, 4);
  assert.deepEqual(r.state.players.slice(2).map(p => p.name), ['Bé Ong (máy)', 'Bé Vịt (máy)']);
  r.setSeatCount('h', 3);
  assert.equal(r.state.seatCount, 4);
  r.removeBot('h', r.state.players[3].id);
  r.setSeatCount('h', 3);
  assert.equal(r.state.seatCount, 3);
});

test('chủ phòng rời: vương miện sang người thật kế tiếp + dòng chat hệ thống; hết người thật thì phòng giải tán', () => {
  const r = RoomLogic.create('333333', who('h'), T0, seededRand(3));
  r.setSeatCount('h', 4);
  r.addBot('h');
  r.join(who('a'));
  take(r);
  r.leave('h');
  const e = take(r);
  assert.equal(r.state.hostId, 'a');
  assert.ok(e.some(x => x.kind === 'send' && x.msg.t === 'chat' && x.msg.line.system && x.msg.line.text === 'Tên h đã rời phòng. Tên a giờ là chủ phòng.'));
  r.leave('a');
  assert.ok(take(r).some(x => x.kind === 'close'));
});

test('XUẤT PHÁT: cần mọi người sẵn sàng; còn ghế trống → cả phòng sang ghép bàn; về lại phòng thì đếm lại 10 phút', () => {
  const r = RoomLogic.create('444444', who('h'), T0, seededRand(4));
  r.setSeatCount('h', 3);
  r.join(who('a'));
  r.start('h', 0);
  assert.ok(!take(r).some(x => x.kind === 'enqueueGroup'), 'khách chưa sẵn sàng mà vẫn xuất phát');
  r.setReady('a', true);
  r.start('h', 0);
  const enq = take(r).find(x => x.kind === 'enqueueGroup');
  assert.ok(enq?.kind === 'enqueueGroup' && enq.size === 3 && enq.members.length === 2);
  assert.equal(r.join(who('b')), 'Started');
  assert.equal(r.nextWake(), null, 'đang ghép bàn thì không tính giờ đóng phòng');
  r.back(T0 + 60_000);
  assert.equal(r.state.departed, false);
  assert.equal(r.nextWake(), T0 + 60_000 + ROOM_TIMEOUT_MS);
  assert.equal(r.state.players.find(p => p.id === 'a')!.ready, false);
});

test('XUẤT PHÁT đủ ghế: tạo ván, mỗi người nhận goMatch với ghế của mình, phòng giải tán', () => {
  const r = RoomLogic.create('555555', who('h'), T0, seededRand(5));
  r.setSeatCount('h', 3);
  r.join(who('a'));
  r.addBot('h');
  r.setReady('a', true);
  take(r);
  r.start('h', 0);
  const e = take(r);
  const create = e.find(x => x.kind === 'createMatch');
  assert.ok(create?.kind === 'createMatch');
  if (create?.kind === 'createMatch') {
    assert.deepEqual(create.seats.map(s => s.uid), ['h', 'a', null]);
  }
  const go = e.filter(x => x.kind === 'send' && x.msg.t === 'goMatch');
  assert.equal(go.length, 2);
  assert.ok(e.indexOf(create!) < e.indexOf(go[0]));
  // Rà lỗi 02/12 #15: phòng giữ thêm GONE_MATCH_KEEP_MS cho người lỡ tin goMatch, rồi mới giải tán.
  assert.ok(!e.some(x => x.kind === 'close'));
  assert.equal(r.nextWake(), GONE_MATCH_KEEP_MS);
  r.tick(GONE_MATCH_KEEP_MS);
  assert.ok(take(r).some(x => x.kind === 'close'));
});

test('rà 02/12 #15: người có ghế nối lại sau khi đủ ghế vào ván → gửi lại goMatch đúng ghế; người lạ → Started', () => {
  const r = RoomLogic.create('565656', who('h'), T0, seededRand(15));
  r.join(who('a'));
  r.setReady('a', true);
  r.start('h', T0);
  take(r);
  assert.equal(r.join(who('a')), 'Ok');
  const go = take(r).find(x => x.kind === 'send' && x.uid === 'a' && x.msg.t === 'goMatch');
  assert.ok(go?.kind === 'send' && go.msg.t === 'goMatch' && go.msg.you === 1);
  assert.equal(r.join(who('z')), 'Started');
  r.leave('a');
  assert.ok(!take(r).some(x => x.kind === 'cancelGroup'), 'phòng đã vào ván: rời không huỷ gì');
});

test('rà 02/12 #15: nối lại lúc cả phòng đang ghép bàn → gửi lại goMatchmaking kèm vé; về phòng thì thôi', () => {
  const r = RoomLogic.create('575757', who('h'), T0, seededRand(16));
  r.setSeatCount('h', 3);
  r.join(who('a'));
  r.setReady('a', true);
  r.start('h', T0);
  r.setTicket('tk_1', 3);
  take(r);
  r.disconnect('a', T0 + 1000);
  take(r);
  r.join(who('a'));
  const mm = take(r).find(x => x.kind === 'send' && x.uid === 'a' && x.msg.t === 'goMatchmaking');
  assert.ok(mm?.kind === 'send' && mm.msg.t === 'goMatchmaking' && mm.msg.ticketId === 'tk_1' && mm.msg.tableSize === 3);
  r.back(T0 + 5000);
  take(r);
  r.join(who('a'));
  assert.ok(!take(r).some(x => x.kind === 'send' && x.msg.t === 'goMatchmaking'));
});

test('rà 02/12 #49: kết nối NỐI LẠI của người đã rời phòng → NotFound, không thành ghế mới; vào mới bằng mã vẫn được', () => {
  const r = RoomLogic.create('585858', who('h'), T0, seededRand(17));
  r.setSeatCount('h', 3);
  r.join(who('a'));
  r.leave('a');
  take(r);
  assert.equal(r.join(who('a'), true), 'NotFound');
  assert.deepEqual(r.state.players.map(p => p.id), ['h']);
  assert.equal(r.join(who('a')), 'Ok');
});

test('quá 10 phút chưa xuất phát: phòng tự đóng (Timeout)', () => {
  const r = RoomLogic.create('666666', who('h'), T0, seededRand(6));
  r.tick(T0 + ROOM_TIMEOUT_MS - 1);
  assert.equal(take(r).length, 0);
  r.tick(T0 + ROOM_TIMEOUT_MS);
  const e = take(r);
  assert.ok(e.some(x => x.kind === 'send' && x.msg.t === 'closed' && x.msg.reason === 'Timeout'));
  assert.ok(e.some(x => x.kind === 'close'));
});

test('chat: cắt khoảng trắng, bỏ dòng trống, tối đa 200 ký tự', () => {
  const r = RoomLogic.create('777777', who('h'), T0, seededRand(7));
  take(r);
  r.chat('h', '   ');
  assert.equal(take(r).length, 0);
  r.chat('h', '  chào  ');
  const e = take(r)[0];
  assert.ok(e.kind === 'send' && e.msg.t === 'chat' && e.msg.line.text === 'chào' && e.msg.line.who === 'Tên h');
  r.chat('h', 'x'.repeat(500));
  const long = take(r)[0];
  assert.ok(long.kind === 'send' && long.msg.t === 'chat' && long.msg.line.text.length === 200);
});

// ============================================================
//  ĐỢT 3 (30/11/2026): GIỮ GHẾ KHI RỚT MẠNG, XUẤT PHÁT HAI LẦN, RỜI PHÒNG LÚC ĐÃ XUẤT PHÁT
// ============================================================

test('3.4: khách rớt mạng vẫn giữ ghế (online = false), bị bỏ Sẵn sàng nên chưa XUẤT PHÁT được; nối lại đúng ghế, cả phòng được báo', () => {
  const r = RoomLogic.create('121212', who('h'), T0, seededRand(8));
  r.setSeatCount('h', 3);
  r.join(who('a'));
  r.join(who('b'));
  r.setReady('a', true);
  r.setReady('b', true);
  assert.equal(r.canStart('h'), true);
  take(r);

  assert.equal(r.disconnect('a', T0 + 1_000), true);
  assert.equal(r.disconnect('a', T0 + 2_000), false, 'đã ghi rớt rồi thì thôi');
  let e = take(r);
  assert.deepEqual(seatsLine(roomOf(e, 'h')), [['h', true, false], ['a', false, false], ['b', true, true]]);
  assert.ok(!e.some(x => x.kind === 'close'));
  assert.equal(r.canStart('h'), false, 'khách rớt mạng = chưa sẵn sàng');
  r.start('h', 0);
  assert.deepEqual(take(r), []);

  // Nối lại bằng mã: đúng ghế cũ, online lại, cả phòng nhận tin 'room'.
  assert.equal(r.join(who('a')), 'Ok');
  e = take(r);
  assert.ok(e.some(x => x.kind === 'send' && x.uid === 'a' && x.msg.t === 'joined' && x.msg.result === 'Ok'));
  for (const uid of ['h', 'a', 'b']) assert.deepEqual(seatsLine(roomOf(e, uid)), [['h', true, false], ['a', true, false], ['b', true, true]]);

  // Chủ phòng vẫn mời ra được người đang rớt mạng; sau đó kết nối cũ đóng thì không còn gì để ghi.
  r.disconnect('b', T0 + 3_000);
  r.kick('h', 'b');
  assert.deepEqual(r.state.players.map(p => p.id), ['h', 'a']);
  assert.equal(r.disconnect('b', T0 + 3_100), false);
  r.leave('a');
  assert.equal(r.disconnect('a', T0 + 3_200), false, 'đã rời phòng thì đóng kết nối không ghi gì');
});

test('3.4: chủ phòng rớt mạng quá 60 s mà còn người khác đang kết nối: vương miện chuyển; quay lại vẫn đúng ghế, thành người thường', () => {
  const r = RoomLogic.create('131313', who('h'), T0, seededRand(9));
  r.setSeatCount('h', 3);
  r.join(who('a'));
  r.join(who('b'));
  take(r);
  r.disconnect('h', T0 + 1_000);
  take(r);
  assert.equal(r.nextWake(), T0 + 1_000 + HOST_AWAY_MS, 'hẹn giờ chuyển vương miện sớm hơn hạn đóng phòng');
  r.tick(T0 + 1_000 + HOST_AWAY_MS - 1);
  assert.equal(r.state.hostId, 'h');
  assert.deepEqual(take(r), []);

  r.tick(T0 + 1_000 + HOST_AWAY_MS);
  const e = take(r);
  assert.equal(r.state.hostId, 'a', 'người thật đang kết nối ngồi kế tiếp');
  assert.ok(e.some(x => x.kind === 'send' && x.msg.t === 'chat' && x.msg.line.system && x.msg.line.text === 'Tên h mất kết nối. Tên a giờ là chủ phòng.'));
  assert.equal(roomOf(e, 'b')?.hostId, 'a');
  assert.equal(r.nextWake(), T0 + ROOM_TIMEOUT_MS);

  assert.equal(r.join(who('h')), 'Ok');
  assert.deepEqual(r.state.players.map(p => p.id), ['h', 'a', 'b'], 'chủ cũ vẫn ngồi ghế đầu');
  assert.equal(r.state.hostId, 'a');
  assert.equal(r.canStart('h'), false, 'chủ cũ thành người thường');
});

test('3.4: chủ phòng rớt mà không còn ai đang kết nối thì chưa chuyển (ai nối lại thì chuyển ngay); mọi người rớt thì phòng giữ tới hạn 10 phút', () => {
  const r = RoomLogic.create('141414', who('h'), T0, seededRand(10));
  r.join(who('a'));
  r.disconnect('a', T0 + 500);
  r.disconnect('h', T0 + 1_000);
  take(r);
  assert.equal(r.nextWake(), T0 + ROOM_TIMEOUT_MS, 'không ai để chuyển vương miện');
  r.tick(T0 + 5 * 60_000);
  assert.deepEqual(take(r), []);
  assert.equal(r.state.hostId, 'h');

  // a nối lại khi chủ đã vắng quá 60 s: hẹn giờ đã qua → chuyển ở lần thức kế tiếp.
  r.join(who('a'));
  assert.equal(r.nextWake(), T0 + 1_000 + HOST_AWAY_MS);
  r.tick(T0 + 5 * 60_000 + 10);
  assert.equal(r.state.hostId, 'a');

  // Cả phòng rớt: phòng vẫn giữ, tới 10 phút thì đóng như cũ.
  r.disconnect('a', T0 + 6 * 60_000);
  take(r);
  r.tick(T0 + ROOM_TIMEOUT_MS - 1);
  assert.ok(!take(r).some(x => x.kind === 'close'));
  r.tick(T0 + ROOM_TIMEOUT_MS);
  assert.ok(take(r).some(x => x.kind === 'close'));
});

test('3.5: bấm XUẤT PHÁT hai lần chỉ ra MỘT ván / MỘT vé; người vào giữa lúc đó nhận Started', () => {
  const r = RoomLogic.create('151515', who('h'), T0, seededRand(11));
  r.join(who('a'));
  r.setReady('a', true);
  take(r);
  r.start('h', 0);
  assert.equal(take(r).filter(x => x.kind === 'createMatch').length, 1);
  assert.equal(r.state.departed, true, 'đủ ghế cũng đặt cờ ngay');
  assert.equal(r.canStart('h'), false);
  r.start('h', 0);
  assert.deepEqual(take(r), [], 'lần bấm thứ hai không làm gì');
  assert.equal(r.join(who('b')), 'Started');

  const q = RoomLogic.create('161616', who('h'), T0, seededRand(12));
  q.setSeatCount('h', 3);
  q.join(who('a'));
  q.setReady('a', true);
  take(q);
  q.start('h', 0);
  q.start('h', 0);
  assert.equal(take(q).filter(x => x.kind === 'enqueueGroup').length, 1);
});

test('3.10: rời phòng lúc đã XUẤT PHÁT: huỷ ghép cả nhóm (cancelGroup), người rời ra khỏi phòng, không bị khoá', () => {
  const r = RoomLogic.create('171717', who('h'), T0, seededRand(13));
  r.setSeatCount('h', 3);
  r.join(who('a'));
  r.leave('a');
  assert.ok(!take(r).some(x => x.kind === 'cancelGroup'), 'chưa xuất phát thì rời bình thường');
  r.join(who('a'));
  r.setReady('a', true);
  r.start('h', 0);
  take(r);
  assert.equal(r.canStart('a'), false, 'khách không bấm XUẤT PHÁT được');

  r.leave('a');
  const e = take(r);
  assert.deepEqual(e.filter(x => x.kind === 'cancelGroup'), [{ kind: 'cancelGroup', uid: 'a' }]);
  assert.ok(!e.some(x => x.kind === 'close'));
  assert.deepEqual(r.state.players.map(p => p.id), ['h']);

  // Matchmaker.cancelFor trả true → RoomDO gọi back(): cả phòng về, ghế người rời đã trống.
  r.back(T0 + 1_000);
  const b = take(r);
  assert.ok(b.some(x => x.kind === 'send' && x.uid === 'h' && x.msg.t === 'back'));
  assert.equal(r.state.departed, false);
  assert.deepEqual(roomOf(b, 'h')?.players.map(p => p.id), ['h']);
  assert.equal(r.join(who('a')), 'Ok', 'người rời vào lại được như người mới');
});
