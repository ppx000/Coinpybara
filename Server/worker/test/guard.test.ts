// Chốt chặn (đợt 6): bỏ ghi thừa + giới hạn tốc độ (6.1), tin quá khổ (6.5).
import { test } from 'node:test';
import assert from 'node:assert/strict';
import { CHAT_RAW_LIMIT, cleanChat } from '../src/game/chatFilter';
import { MatchHost, MatchRecord } from '../src/game/matchHost';
import { Matchmaker } from '../src/game/matchmaker';
import { MAX_C2S_BYTES, c2sTooBig } from '../src/game/protocol';
import {
  EMAIL_SEND_LIMIT, EMAIL_SEND_WINDOW_MS, MSG_BURST, MSG_PER_SEC, OPEN_LIMIT, OPEN_WINDOW_MS, OpenLimiter, RateLimiter, slidingAllow,
} from '../src/game/rateLimit';
import { RoomLogic } from '../src/game/room';
import { PutStore, SaveGate, putIfChanged } from '../src/game/saveGate';
import { Identity, SeatInfo } from '../src/game/types';
import { T0, seededRand } from './helpers';

const who = (uid: string): Identity => ({ uid, name: `Tên ${uid}`, characterId: 'char_capy_ca' });

/** Kho giả: đếm số lần ghi, giữ bản sao như bộ nhớ thật (structuredClone). */
class FakeStore implements PutStore {
  puts = 0;
  data = new Map<string, unknown>();
  async put(key: string, value: unknown): Promise<void> {
    this.puts++;
    this.data.set(key, structuredClone(value));
  }
}

// ============================================================
//  6.1 — CHỈ GHI KHI ĐỔI
// ============================================================

function onlineRec(humans: (string | null)[], seed = 4242): MatchRecord {
  const seats: SeatInfo[] = humans.map((uid, i) => ({
    seat: i, uid, player: { id: uid ?? `bot_${i}`, name: uid ?? `Bot ${i}`, characterId: 'char_capy_ca', isBot: uid == null, ready: false },
  }));
  return { matchId: 'm_guard', seed, seats, createdAt: T0 };
}

/** Chạy hẹn giờ tới lượt Đặt giá do người thật tự quyết. */
function toHumanBid(h: MatchHost): number {
  let now = T0;
  for (let i = 0; i < 5_000; i++) {
    const t = h.turn();
    if (t?.by === 'human' && t.pending.kind === 'Bid') return now;
    now = Math.max(now, h.nextWake()!);
    h.tick(now);
  }
  return assert.fail('không tới lượt Đặt giá của người thật');
}

test('6.1 ván: lệnh bị từ chối / sai lượt / nối lại không ghi; lệnh hợp lệ ghi đúng một lần; bản vừa nạp giống hệt thì khỏi ghi', async () => {
  const h = MatchHost.create(onlineRec(['u1', 'u2']), T0, seededRand(11));
  h.connect('u1', T0);
  h.connect('u2', T0);
  h.markLoaded('u1', T0);
  h.markLoaded('u2', T0);
  const store = new FakeStore();
  const gate = new SaveGate();
  const save = () => putIfChanged(store, gate, 'm', { ...h.save(), deploy: 'local' });
  assert.equal(await save(), true, 'lần đầu (ván mới) phải ghi');
  assert.equal(await save(), false, 'không đổi gì thì không ghi lần hai');

  const now = toHumanBid(h);
  await save();
  const before = store.puts;
  const me = h.uidOf(h.turn()!.pending.player)!;
  const other = me === 'u1' ? 'u2' : 'u1';
  h.out = [];
  h.submit(other, { kind: 'Pass' }, now + 100);                       // sai lượt
  h.submit(me, { kind: 'Bid', amount: 999_999 }, now + 200);          // sai giá (lõi luật từ chối)
  h.submit(me, { kind: 'Nope' }, now + 300);                          // lệnh không đọc được
  h.pick(me, 0, now + 400);                                           // không phải lúc bốc thẻ
  assert.equal(h.out.filter(o => o.msg.t === 'reject').length, 4, 'cả 4 lệnh phải bị từ chối');
  assert.equal(await save(), false, 'lệnh bị từ chối không được tốn dòng ghi');
  h.disconnect(other, now + 500);
  h.connect(other, now + 600);                                         // nối lại khi không phải lượt mình
  assert.equal(await save(), false, 'nối lại không đổi bản lưu');
  assert.equal(store.puts, before);

  h.submit(me, { kind: 'Pass' }, now + 700);
  assert.equal(await save(), true, 'lệnh hợp lệ phải ghi');
  assert.equal(store.puts, before + 1);

  // DO thức dậy: nạp bản lưu rồi flush mà chưa có gì mới → không ghi.
  const saved = store.data.get('m') as ReturnType<MatchHost['save']>;
  const again = MatchHost.restore(saved, 'local', seededRand(1));
  assert.ok(again.host);
  const gate2 = new SaveGate();
  gate2.loaded(saved);
  assert.equal(await putIfChanged(store, gate2, 'm', { ...again.host!.save(), deploy: 'local' }), false, 'dựng lại rồi lưu lại y hệt');
  gate2.reset();
  assert.equal(await putIfChanged(store, gate2, 'm', { ...again.host!.save(), deploy: 'local' }), true, 'sau deleteAll thì phải ghi lại');
});

test('6.1 phòng: chat, bấm Sẵn sàng lần hai, đổi về đúng số ghế cũ, người lạ bấm nút chủ phòng → không ghi', async () => {
  const r = RoomLogic.create('303030', who('h'), T0, seededRand(5));
  r.join(who('a'));
  const store = new FakeStore();
  const gate = new SaveGate();
  const save = () => putIfChanged(store, gate, 'room', { ...r.state, deploy: 'local' });
  await save();
  const before = store.puts;
  r.chat('a', 'chào cả nhà');
  r.chat('h', '   ');
  r.setReady('a', false);          // vốn chưa sẵn sàng
  r.setSeatCount('h', 2);          // vốn 2 ghế
  r.setSeatCount('a', 4);          // không phải chủ phòng
  r.kick('a', 'h');
  r.addBot('a');
  assert.equal(await save(), false);
  assert.equal(store.puts, before);
  r.setReady('a', true);
  assert.equal(await save(), true);
});

test('6.1 ghép bàn: bấm Sẵn sàng lần hai, join vé đang có, huỷ khi không có vé → không ghi', async () => {
  const mm = Matchmaker.empty(seededRand(9));
  const store = new FakeStore();
  const gate = new SaveGate();
  const save = () => putIfChanged(store, gate, 'mm', { ...mm.state, deploy: 'local' });
  const t1 = mm.queue(who('u1'), 2, T0);
  mm.queue(who('u2'), 2, T0);      // đủ bàn 2 → xác nhận
  await save();
  mm.ready('u1', T0 + 1_000);
  assert.equal(await save(), true);
  const before = store.puts;
  mm.ready('u1', T0 + 2_000);      // bấm lần hai
  mm.join('u1', t1, T0 + 2_500);   // nối lại khi vẫn đang kết nối
  mm.cancel('u9', T0 + 3_000);     // không có vé
  assert.equal(await save(), false);
  assert.equal(store.puts, before);
});

// ============================================================
//  6.1 — XÔ TOKEN TIN WEBSOCKET
// ============================================================

test('6.1 xô token: dồn tối đa 20 tin liền, tin 21 bị chặn; nạp lại 5 tin / giây; không âm', () => {
  const rl = new RateLimiter();
  assert.equal(MSG_BURST, 20);
  assert.equal(MSG_PER_SEC, 5);
  for (let i = 0; i < MSG_BURST; i++) assert.equal(rl.take('u1', T0), true, `tin ${i + 1}`);
  assert.equal(rl.take('u1', T0), false, 'tin 21 cùng lúc');
  assert.equal(rl.take('u1', T0 + 100), false, 'mới 0,1 s: chưa đủ 1 token');
  assert.equal(rl.take('u2', T0), true, 'người khác có xô riêng');
  // 1 s sau: đúng 5 tin (bị chặn không trừ thêm, không âm).
  let ok = 0;
  for (let i = 0; i < 10; i++) if (rl.take('u1', T0 + 1_000)) ok++;
  assert.equal(ok, 5);
});

test('6.1 xô token: người chơi thật không bao giờ chạm ngưỡng (ping JSON 4 s, chat 3 s, bấm lệnh 4 tin/giây suốt 2 phút, nối lại gửi dồn vài tin)', () => {
  const rl = new RateLimiter();
  let now = T0;
  // Nối lại: loaded + leave + vài lệnh dồn cùng lúc.
  for (let i = 0; i < 5; i++) assert.ok(rl.take('u1', now));
  // 2 phút: lệnh 4 tin/giây (nhanh hơn hẳn nhịp hoạt ảnh thật), kèm ping JSON kiểu cũ mỗi 4 s và chat mỗi 3 s.
  for (let ms = 0; ms <= 120_000; ms += 250) {
    now = T0 + ms;
    assert.ok(rl.take('u1', now), `lệnh lúc ${ms} ms`);
    if (ms % 4_000 === 0) assert.ok(rl.take('u1', now), `ping lúc ${ms} ms`);
    if (ms % 3_000 === 0) assert.ok(rl.take('u1', now), `chat lúc ${ms} ms`);
  }
  // Bấm liên tục 8 tin/giây trong 2 s (vd bấm loạn nút): vẫn trong xô dồn.
  for (let i = 0; i < 16; i++) assert.ok(rl.take('u2', T0 + i * 125));
});

test('6.1 xô token: gửi dồn 6 tin/giây kéo dài thì bị chặn trong vòng ~20 giây', () => {
  const rl = new RateLimiter();
  let blockedAt = -1;
  for (let i = 0; i < 600 && blockedAt < 0; i++) if (!rl.take('spam', T0 + Math.round(i * 1000 / 6))) blockedAt = i;
  assert.ok(blockedAt > MSG_BURST && blockedAt < 6 * 25, `bị chặn ở tin ${blockedAt}`);
});

test('6.1 xô token: tự dọn người đã im (xô đầy lại) — Map của Durable Object chung không phình', () => {
  const rl = new RateLimiter();
  for (let i = 0; i < 200; i++) rl.take(`u${i}`, T0);
  assert.equal(rl.size, 200);
  rl.take('moi', T0 + 60_000);   // 1 phút sau: mọi xô cũ đã đầy lại → dọn
  assert.equal(rl.size, 1);
});

// ============================================================
//  6.1 — SỐ LẦN MỞ VÁN MỘT NGƯỜI / PHÒNG
// ============================================================

test('6.1 mở ván / phòng: 10 lần trong 10 phút thì được, lần 11 bị từ chối kèm thời gian chờ; qua cửa sổ thì mở lại được', () => {
  assert.equal(OPEN_LIMIT, 10);
  assert.equal(OPEN_WINDOW_MS, 10 * 60_000);
  const o = new OpenLimiter();
  for (let i = 0; i < OPEN_LIMIT; i++) assert.deepEqual(o.allow(T0 + i * 1_000), { ok: true, retryAfterMs: 0 });
  const no = o.allow(T0 + 20_000);
  assert.equal(no.ok, false);
  assert.equal(no.retryAfterMs, OPEN_WINDOW_MS - 20_000, 'chờ tới khi lần mở đầu tiên ra khỏi cửa sổ');
  assert.equal(o.allow(T0 + 30_000).ok, false, 'bị từ chối không tính thêm');
  assert.equal(o.allow(T0 + OPEN_WINDOW_MS).ok, true, 'lần đầu ra khỏi cửa sổ → có một suất');
  assert.equal(o.allow(T0 + OPEN_WINDOW_MS).ok, false);
  // Người chơi thường: một ván mỗi 70 s suốt 2 giờ — không bao giờ bị chặn.
  const p = new OpenLimiter();
  for (let t = 0; t < 2 * 3600_000; t += 70_000) assert.ok(p.allow(T0 + t).ok, `ván lúc ${t / 1000} s`);
});

// ============================================================
//  6.5 — TIN QUÁ KHỔ
// ============================================================

test('6.5 tin quá 8 KB bị bỏ trước JSON.parse (đếm byte UTF-8 thật); mọi tin hợp lệ đều nhỏ hơn nhiều', () => {
  assert.equal(MAX_C2S_BYTES, 8192);
  assert.equal(c2sTooBig('x'.repeat(8192)), false);
  assert.equal(c2sTooBig('x'.repeat(8193)), true);
  assert.equal(c2sTooBig('đ'.repeat(4096)), false, '4096 × 2 byte = 8192');
  assert.equal(c2sTooBig('đ'.repeat(4097)), true, 'ít ký tự nhưng nhiều byte');
  assert.equal(c2sTooBig(new ArrayBuffer(9000)), true);
  assert.equal(c2sTooBig(new ArrayBuffer(100)), false);
  // Tin hợp lệ lớn nhất: chat 200 ký tự toàn emoji, lệnh cmd đủ trường.
  assert.equal(c2sTooBig(JSON.stringify({ t: 'chat', text: '😀'.repeat(200) })), false);
  assert.equal(c2sTooBig(JSON.stringify({ t: 'cmd', cmd: { kind: 'ChooseOpponent', amount: 0, timeout: true, target: 3, relic: 12, buy: false } })), false);
});

test('6.5 chat: cắt thô 2000 ký tự trước khi xử lý, không để lại nửa emoji; tin dài vừa phải vẫn cắt như cũ', () => {
  assert.equal(CHAT_RAW_LIMIT, 2000);
  assert.equal(cleanChat('x'.repeat(300), 100), 'x'.repeat(100));
  assert.equal(cleanChat(' '.repeat(1999) + '😀', 100), null, 'nửa đầu emoji ở ký tự thứ 2000 bị bỏ, không thành "\\ud83d"');
  assert.equal(cleanChat(' '.repeat(1998) + '😀', 100), '😀');
  assert.equal(cleanChat(' '.repeat(5000) + 'x', 100), null, 'cố ý: phần sau 2000 ký tự bị bỏ');
  assert.equal(cleanChat('a'.repeat(1_000_000), 200), 'a'.repeat(200));
});

test('rà 02/12 K4: gửi thư xác minh tối đa 5 lần / giờ mỗi tài khoản — đếm lưu lại, cửa sổ trượt', () => {
  assert.equal(EMAIL_SEND_LIMIT, 5);
  assert.equal(EMAIL_SEND_WINDOW_MS, 3600_000);
  let times: number[] | undefined;
  const t0 = 1_000_000;
  for (let i = 0; i < 5; i++) {
    const r = slidingAllow(times, t0 + i * 60_000, EMAIL_SEND_LIMIT, EMAIL_SEND_WINDOW_MS);
    assert.ok(r.check.ok, `lần ${i + 1}`);
    times = r.times;
  }
  const no = slidingAllow(times, t0 + 10 * 60_000, EMAIL_SEND_LIMIT, EMAIL_SEND_WINDOW_MS);
  assert.equal(no.check.ok, false);
  assert.equal(no.check.retryAfterMs, 50 * 60_000, 'đợi tới khi lần đầu ra khỏi cửa sổ');
  assert.equal(no.times.length, 5, 'bị từ chối thì không ghi thêm');
  const yes = slidingAllow(times, t0 + 3600_000, EMAIL_SEND_LIMIT, EMAIL_SEND_WINDOW_MS);
  assert.ok(yes.check.ok);
  assert.equal(yes.times.length, 5, 'bỏ mốc quá cửa sổ');
});
