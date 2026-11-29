import { test } from 'node:test';
import assert from 'node:assert/strict';
import { cleanChat, filterChat } from '../src/game/chatFilter';
import { WORLD_HISTORY, WORLD_MAX_CHARS, WORLD_MIN_GAP_MS, WorldChat } from '../src/game/worldChat';
import { RoomLogic } from '../src/game/room';

const A = { uid: 'ua', name: 'An', characterId: 'char_capy_ca' };
const B = { uid: 'ub', name: 'Bình', characterId: 'char_capy_ca' };

test('lọc từ cấm: từ đơn, cụm từ, tiền tố *, giữ nguyên phần còn lại', () => {
  assert.equal(filterChat('đồ địt mẹ mày'), 'đồ *** ** mày');
  assert.equal(filterChat('DIT ME thằng này'), '*** ** thằng này');
  assert.equal(filterChat('what the FUCKING hell!'), 'what the ******* hell!');
  assert.equal(filterChat('vcl, hay quá'), '***, hay quá');
  assert.equal(filterChat('đm'), '**');
  assert.equal(filterChat('lớp class này vui'), 'lớp class này vui');
  // Không dấu dễ trùng từ thường: không đụng.
  assert.equal(filterChat('uống lon bia, các bạn đeo kính, buổi chiều'), 'uống lon bia, các bạn đeo kính, buổi chiều');
  assert.equal(filterChat('chào cả nhà'), 'chào cả nhà');
});

test('làm sạch tin: bỏ ký tự điều khiển, cắt độ dài theo ký tự thật, rỗng thì null', () => {
  assert.equal(cleanChat('  a\nb\tc  ', 100), 'a b c');
  assert.equal(cleanChat('😀😀😀', 2), '😀😀');
  assert.equal(cleanChat('   ', 100), null);
  assert.equal(cleanChat(42, 100), null);
});

test('chat Thế giới: 1 tin / 3 giây mỗi người, tối đa 100 ký tự, giữ 20 tin gần nhất', () => {
  const c = new WorldChat();
  const t0 = 1_000_000;
  const r1 = c.send(A, 'xin chào', t0);
  assert.ok(r1.ok);
  const r2 = c.send(A, 'lần nữa', t0 + 1_000);
  assert.deepEqual(r2, { ok: false, error: 'tooFast', waitMs: WORLD_MIN_GAP_MS - 1_000 });
  assert.ok(c.send(B, 'người khác gửi ngay được', t0 + 1_000).ok, 'giới hạn tính riêng từng người');
  assert.ok(c.send(A, 'được rồi', t0 + WORLD_MIN_GAP_MS).ok);
  const long = c.send(A, 'x'.repeat(300), t0 + 2 * WORLD_MIN_GAP_MS);
  assert.ok(long.ok && long.line.text.length === WORLD_MAX_CHARS);
  assert.deepEqual(c.send(B, '   ', t0 + 10 * WORLD_MIN_GAP_MS), { ok: false, error: 'empty' });
  for (let i = 0; i < 30; i++) c.send(B, `tin ${i}`, t0 + (20 + i) * WORLD_MIN_GAP_MS);
  assert.equal(c.lines.length, WORLD_HISTORY);
  assert.equal(c.lines[WORLD_HISTORY - 1].text, 'tin 29');
  assert.equal(c.lines[0].who, 'Bình');
});

test('chat Phòng chờ cũng lọc từ cấm', () => {
  const room = RoomLogic.create('123456', A, 0, Math.random);
  room.effects = [];
  room.chat(A.uid, 'đm thua rồi');
  const e = room.effects.find(x => x.kind === 'send' && x.msg.t === 'chat');
  assert.ok(e && e.kind === 'send' && e.msg.t === 'chat' && e.msg.line.text === '** thua rồi');
});
