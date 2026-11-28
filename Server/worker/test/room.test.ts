import { test } from 'node:test';
import assert from 'node:assert/strict';
import { ROOM_TIMEOUT_MS, RoomEffect, RoomLogic } from '../src/game/room';
import { Identity } from '../src/game/types';
import { T0, seededRand } from './helpers';

const who = (uid: string): Identity => ({ uid, name: `Tên ${uid}`, characterId: 'char_capy_ca' });

function take(r: RoomLogic): RoomEffect[] {
  const e = r.effects;
  r.effects = [];
  return e;
}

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
  assert.deepEqual(r.state.players.slice(2).map(p => p.name), ['Bé Ong (bot)', 'Bé Vịt (bot)']);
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
  r.start('h');
  assert.ok(!take(r).some(x => x.kind === 'enqueueGroup'), 'khách chưa sẵn sàng mà vẫn xuất phát');
  r.setReady('a', true);
  r.start('h');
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
  r.start('h');
  const e = take(r);
  const create = e.find(x => x.kind === 'createMatch');
  assert.ok(create?.kind === 'createMatch');
  if (create?.kind === 'createMatch') {
    assert.deepEqual(create.seats.map(s => s.uid), ['h', 'a', null]);
  }
  const go = e.filter(x => x.kind === 'send' && x.msg.t === 'goMatch');
  assert.equal(go.length, 2);
  assert.ok(e.indexOf(create!) < e.indexOf(go[0]));
  assert.ok(e.some(x => x.kind === 'close'));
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
