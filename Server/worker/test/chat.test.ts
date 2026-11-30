import { test } from 'node:test';
import assert from 'node:assert/strict';
import { cleanChat, filterChat } from '../src/game/chatFilter';
import { WORLD_HISTORY, WORLD_MAX_CHARS, WORLD_MIN_GAP_MS, WorldChat } from '../src/game/worldChat';
import { RoomLogic } from '../src/game/room';
import { Matchmaker } from '../src/game/matchmaker';
import { NAME_MAX, cleanName } from '../src/game/types';

/** Ký tự vô hình / ngắt dòng — ghi bằng mã số cho dễ đọc. */
const ZWSP = String.fromCharCode(0x200b), ZWNJ = String.fromCharCode(0x200c), ZWJ = String.fromCharCode(0x200d);
const WJ = String.fromCharCode(0x2060), BOM = String.fromCharCode(0xfeff), SHY = String.fromCharCode(0xad);
const LS = String.fromCharCode(0x2028), PS = String.fromCharCode(0x2029), NEL = String.fromCharCode(0x85);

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

test('6.3 ký tự vô hình chen giữa từ cấm bị bỏ trước khi so → vẫn bị che; tin chỉ có ký tự vô hình thành rỗng', () => {
  assert.equal(cleanChat(`fu${ZWSP}ck`, 100), '****');
  assert.equal(cleanChat(`đ${WJ}m thua`, 100), '** thua');
  assert.equal(cleanChat(`v${ZWNJ}c${ZWJ}l`, 100), '***');
  assert.equal(cleanChat(`${BOM}địt${SHY} mẹ`, 100), '*** **');
  assert.equal(filterChat(`đồ d${ZWSP}i${ZWSP}t m${ZWSP}e`), 'đồ *** **', 'filterChat (dùng cho tên) cũng bỏ trước khi so');
  assert.equal(cleanChat(ZWSP, 100), null);
  assert.equal(cleanChat(`${ZWSP}${ZWJ}${BOM}  `, 100), null);
  // Chưa gộp kiểu viết tách (user chốt để sau): hiện nguyên.
  assert.equal(cleanChat('đ.m v l', 100), 'đ.m v l');
  // Câu thường không đổi; chữ có dấu tổ hợp vẫn đúng.
  assert.equal(cleanChat(`chào${ZWSP} cả nhà`, 100), 'chào cả nhà');
  // Ngắt dòng Unicode (TextMeshPro vẽ thành xuống dòng) và C1 thành dấu cách như \n.
  assert.equal(cleanChat(`a${LS}b${PS}c${NEL}d`, 100), 'a b c d');
});

test('6.2 tên: bỏ < > (thẻ định dạng), ký tự điều khiển / vô hình, từ cấm thành ***, trống thì Capybara, tối đa 24 ký tự, chạy hai lần như một', () => {
  assert.equal(cleanName('<size=900>X'), 'size=900X');
  assert.equal(cleanName('<color=red>Đỏ</color>'), 'color=redĐỏ/color');
  assert.equal(cleanName('Đéo Hiểu'), '*** Hiểu');
  assert.equal(cleanName(`Fu${ZWSP}ck Capy`), '**** Capy');
  assert.equal(cleanName('  '), 'Capybara');
  assert.equal(cleanName('<>'), 'Capybara');
  assert.equal(cleanName(`${ZWSP}${BOM}`), 'Capybara');
  assert.equal(cleanName(null), 'Capybara');
  assert.equal(cleanName(`a${LS}b\nc`), 'abc');
  assert.equal(cleanName('Bé Ong'), 'Bé Ong');
  assert.equal(cleanName('class Capy'), 'class Capy', 'không cắt giữa từ');
  assert.equal(Array.from(cleanName('😀'.repeat(40))).length, NAME_MAX);
  assert.equal(cleanName('abcdefghijklmnopqrstuvw xyz'), 'abcdefghijklmnopqrstuvw', 'cắt xong không để khoảng trắng cuối');
  for (const raw of ['<b>dit me</b> Capy', `  Đ${ZWSP}éo  `, 'abcdefghijklmnopqrstuvw xyz', 'x'.repeat(50), 'Bé Ong'])
    assert.equal(cleanName(cleanName(raw)), cleanName(raw), `chạy hai lần: ${raw}`);
});

test('6.2 tên đã lọc là tên người khác thấy: chat Thế giới, Phòng chờ, bàn ghép', () => {
  const bad = { uid: 'ux', name: cleanName('Đéo <b>Capy</b>'), characterId: 'char_capy_ca' };
  assert.equal(bad.name, '*** bCapy/b');
  const c = new WorldChat();
  const r = c.send(bad, 'xin chào', 1_000);
  assert.ok(r.ok && r.line.who === '*** bCapy/b');
  const room = RoomLogic.create('654321', A, 0, Math.random);
  room.join(bad);
  assert.equal(room.view().players[1].name, '*** bCapy/b');
  const mm = Matchmaker.empty(Math.random);
  mm.queue(bad, 2, 0);
  const q = mm.effects.find(e => e.kind === 'send' && e.msg.t === 'queued');
  assert.ok(q && q.kind === 'send' && q.msg.t === 'queued' && q.msg.group[0].name === '*** bCapy/b');
});
