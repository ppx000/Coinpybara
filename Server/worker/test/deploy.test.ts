// Mã bản deploy (user chốt 30/11/2026): mỗi lần deploy đưa mọi người ra, xoá ván đang chơi / phòng / vé ghép — src/game/deploy.ts.
import { test } from 'node:test';
import assert from 'node:assert/strict';
import { LOCAL_DEPLOY, deployId, staleDeploy } from '../src/game/deploy';
import { MatchHost } from '../src/game/matchHost';
import { Matchmaker } from '../src/game/matchmaker';
import { RoomLogic } from '../src/game/room';
import { Identity } from '../src/game/types';
import { T0, seededRand } from './helpers';

const who = (uid: string): Identity => ({ uid, name: `Tên ${uid}`, characterId: 'char_capy_ca' });

test('mã deploy: lấy id phiên bản Worker; không có binding (test Node) thì hằng chuỗi, coi như không đổi', () => {
  assert.equal(deployId({ id: 'v-123' }), 'v-123');
  assert.equal(deployId(undefined), LOCAL_DEPLOY);
  assert.equal(deployId({ id: '' }), LOCAL_DEPLOY);
  assert.equal(staleDeploy(LOCAL_DEPLOY, deployId(undefined)), false);
  assert.equal(staleDeploy('v-1', 'v-2'), true, 'deploy mới');
  assert.equal(staleDeploy(undefined, 'v-2'), true, 'bản lưu trước khi có cơ chế này');
});

test('mã deploy: ván lưu ở bản deploy khác thì hết hiệu lực (MatchDO xoá như ván khác phiên bản luật)', () => {
  const rec = {
    matchId: 'm_deploy000000', seed: 7, createdAt: T0,
    seats: ['u1', 'u2'].map((uid, seat) => ({ seat, uid, player: { id: uid, name: uid, characterId: 'char_vit', isBot: false, ready: false } })),
  };
  const h = MatchHost.create(rec, T0, seededRand(7));
  const saved = { ...h.save(), deploy: 'v-1' };
  assert.equal(MatchHost.outdated(saved, 'v-1'), false);
  assert.equal(MatchHost.outdated(saved, 'v-2'), true);
  assert.equal(MatchHost.outdated(h.save(), 'v-1'), true, 'bản lưu chưa có mã');
});

test('mã deploy: Matchmaker dọn hết — vé đang tìm / xác nhận, kết quả vé cũ; ai trong vé nhận cancelled (update), không roomBack, không khoá', () => {
  const mm = Matchmaker.empty(seededRand(3));
  const t1 = mm.queue(who('u1'), 2, T0);
  const t2 = mm.queue(who('u2'), 2, T0);   // bàn 2 đủ người → đang xác nhận
  const t3 = mm.queue(who('u3'), 4, T0);   // đang tìm
  const tg = mm.enqueueGroup('101010', 4, ['h', 'g'].map(uid => ({ uid, player: { id: uid, name: uid, characterId: 'char_vit', isBot: false, ready: false } })), T0);
  const done = mm.queue(who('u4'), 3, T0);
  mm.abandon('u4', T0 + 1_000);   // một kết quả vé đã nhớ
  assert.ok(mm.results[done]);
  mm.takeEffects();

  mm.dropForUpdate(T0 + 1_500);
  const { effects: e, results } = mm.takeEffects();
  for (const uid of ['u1', 'u2', 'u3', 'h', 'g'])
    assert.deepEqual(e.filter(x => x.kind === 'send' && x.uid === uid).map(x => x.kind === 'send' && x.msg), [{ t: 'cancelled', reason: 'update' }]);
  assert.ok(!e.some(x => x.kind !== 'send'), 'không roomBack, không expel');
  assert.deepEqual(mm.state, { tickets: {}, tables: [] });
  assert.deepEqual(Object.keys(mm.results).sort(), [t1, t2, t3, tg].sort(), 'kết quả vé cũ bỏ, chỉ nhớ tin cập nhật của các vé vừa xoá');
  assert.ok(!mm.results[done]);
  mm.settle(results);   // Durable Object flush xong

  // Lỗi soát Unity #2: người nối lại SAU lần dọn bằng vé cũ cũng nhận đúng 'cancelled' update (không phải lỗi 'ticket').
  assert.equal(mm.join('g', tg, T0 + 5_000), true);
  assert.deepEqual(mm.takeEffects().effects, [{ kind: 'send', uid: 'g', msg: { t: 'cancelled', reason: 'update' } }]);
  assert.equal(mm.join('u4', done, T0 + 5_000), false, 'kết quả vé cũ (trước deploy) bỏ → lỗi ticket');
  assert.equal(mm.join('u3', t3, T0 + 1_500 + 10 * 60_000), false, 'quá 10 phút thì thôi nhớ');
  assert.equal(mm.nextWake() == null || mm.nextWake()! > T0, true);
});

test('mã deploy: Phòng chờ báo mọi người closed (Update) rồi giải tán', () => {
  const r = RoomLogic.create('202020', who('h'), T0, seededRand(4));
  r.setSeatCount('h', 3);
  r.join(who('a'));
  r.addBot('h');
  r.effects = [];
  r.closeForUpdate();
  assert.deepEqual(r.effects, [
    { kind: 'send', uid: 'h', msg: { t: 'closed', reason: 'Update' } },
    { kind: 'send', uid: 'a', msg: { t: 'closed', reason: 'Update' } },
    { kind: 'close' },
  ]);
});
