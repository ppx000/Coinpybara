// Thống kê máy chủ (Docs/KeHoach_ThongKe.md Đợt 6): khuôn điểm ghi (toDataPoint), ID người chơi (cùng công thức bên Unity), danh sách Người thử, nhãn THỬ,
// đường gọi chuẩn hoá cho `error`, kiểu ván, hạn mức điểm error, ghi không chờ / không ném.
import { test, beforeEach } from 'node:test';
import assert from 'node:assert/strict';
import { isCommandOp } from '../src/game/economy/commands';
import {
  ERROR_POINTS_PER_MIN, STAT_EVENTS, StatDataPoint, TESTERS_KEY, TESTERS_MAX, TESTERS_TTL_MS, allowErrorPoint, cleanHeader, isTester,
  normalizeTesterId, parseTesters, playerDisplayId, primeTesters, resetErrorBudget, sameClient, statClient, statMode, statRoute, testerSet,
  toDataPoint, writeStats,
} from '../src/game/stats';
import { FakeConfigKv } from './configKv';
import { T0 } from './helpers';

beforeEach(() => { primeTesters(null, [], 0); resetErrorBudget(); });

const ctx = { client: { test: false, platform: 'Android', app: '0.2.0' }, configVersion: 1234 };

test('toDataPoint: đúng khuôn index1 / blob1–10 / double1–5 (T0 = 15/01/2027 giờ VN)', () => {
  const p = toDataPoint({ client: { test: true, platform: 'Android', app: '0.2.0' }, configVersion: 1234 },
    { event: 'money', d: ['quyt', 'in', 'quest'], n: [5, 7], createdAt: T0 - 3 * 86_400_000 }, T0);
  assert.deepEqual(p, {
    indexes: ['money'],
    blobs: ['money', 'test', '1234', '0.2.0', 'Android', 'quyt', 'in', 'quest', '2027-01-12', '2027-01-15'],
    doubles: [5, 7, 0, 0, 0],
  });
});

test('toDataPoint: thiếu thì điền trống / 0; không gắn tài khoản → blob9 trống; bản cấu hình không biết → trống, 0 vẫn là "0"', () => {
  const p = toDataPoint({ client: { test: false, platform: '', app: '' }, configVersion: null }, { event: 'error' }, T0);
  assert.deepEqual(p.blobs, ['error', 'real', '', '', '', '', '', '', '', '2027-01-15']);
  assert.deepEqual(p.doubles, [0, 0, 0, 0, 0]);
  assert.equal(toDataPoint({ client: ctx.client, configVersion: 0 }, { event: 'visit' }, T0).blobs[2], '0');
});

test('toDataPoint: chiều dài tối đa 64 ký tự; số không hữu hạn thành 0; chỉ nhận tới 3 chiều + 5 số', () => {
  const p = toDataPoint(ctx, { event: 'card', d: ['x'.repeat(200), 'b', 'c', 'bị cắt'], n: [NaN, Infinity, 3, 4, 5, 6] }, T0);
  assert.equal(p.blobs.length, 10);
  assert.equal(p.blobs[5].length, 64);
  assert.equal(p.blobs[7], 'c');
  assert.deepEqual(p.doubles, [0, 0, 3, 4, 5]);
});

test('danh mục sự kiện: 19 sự kiện, không trùng', () => {
  assert.equal(STAT_EVENTS.length, 19);
  assert.equal(new Set(STAT_EVENTS).size, 19);
});

test('writeStats: không sink → bỏ qua; sink ném lỗi → không ném, các điểm sau vẫn ghi; ghi theo thứ tự', () => {
  writeStats(undefined, ctx, [{ event: 'visit' }], T0);
  writeStats(null, ctx, [{ event: 'visit' }], T0);
  const got: StatDataPoint[] = [];
  let n = 0;
  const flaky = { writeDataPoint(p: StatDataPoint) { if (n++ === 0) throw new Error('hỏng'); got.push(p); } };
  const orig = console.error;
  console.error = () => {};
  try { writeStats(flaky, ctx, [{ event: 'visit' }, { event: 'buy' }, { event: 'topup' }], T0); } finally { console.error = orig; }
  assert.deepEqual(got.map(p => p.indexes[0]), ['buy', 'topup']);
});

// ---------------------------------------------------------------- ID người chơi

/** FNV-1a 32 bit viết lại độc lập bằng BigInt (FirebaseAccountService.PlayerId bên Unity). */
function fnvId(uid: string): string {
  let h = 2166136261n;
  for (let i = 0; i < uid.length; i++) h = ((h ^ BigInt(uid.charCodeAt(i))) * 16777619n) & 0xffffffffn;
  const s = String(h % 100000000n).padStart(8, '0');
  return `${s.slice(0, 4)}-${s.slice(4)}`;
}

test('playerDisplayId khớp FNV-1a viết lại bằng BigInt (kể cả UID có chữ Unicode, rỗng, dài)', () => {
  const uids = ['', 'a', 'dev:u1', 'Zk3Jq9XyP0aBcDeFgHiJkLmNoPqR', 'người-chơi-đ', 'x'.repeat(300), '😀 emoji'];
  for (const uid of uids) {
    assert.equal(playerDisplayId(uid), fnvId(uid), JSON.stringify(uid));
    assert.match(playerDisplayId(uid), /^\d{4}-\d{4}$/);
  }
  // Giá trị cố định (tính tay bằng công thức) để bắt lỡ đổi công thức một bên: FNV-1a("a") = 0xE40C292C = 3826002220 → 3826002220 mod 100000000 = 26002220 → 2600-2220.
  assert.equal(playerDisplayId('a'), '2600-2220');
});

test('normalizeTesterId: 1234-5678 / 12345678 / "1234 5678" → 1234-5678; UID dán thẳng giữ nguyên, bỏ khoảng trắng', () => {
  for (const raw of ['1234-5678', '12345678', ' 1234 5678 ', '\t1234-5678\n']) assert.equal(normalizeTesterId(raw), '1234-5678', raw);
  assert.equal(normalizeTesterId('  abcDEF123 '), 'abcDEF123');
  assert.equal(normalizeTesterId('abc def'), 'abcdef');
  assert.equal(normalizeTesterId('1234-567'), '1234-567', 'thiếu số: không phải ID, giữ nguyên');
  assert.equal(normalizeTesterId('   '), '');
});

test('parseTesters: đọc { ids }; sai dạng / rỗng → []; chuẩn hoá, bỏ trống, cắt TESTERS_MAX', () => {
  assert.deepEqual(parseTesters(null), []);
  assert.deepEqual(parseTesters(''), []);
  assert.deepEqual(parseTesters('không phải json'), []);
  assert.deepEqual(parseTesters('{"ids":"x"}'), []);
  assert.deepEqual(parseTesters('{"ids":["12345678"," ","abc",5,null]}'), ['1234-5678', 'abc']);
  const many = JSON.stringify({ ids: Array.from({ length: TESTERS_MAX + 20 }, (_, i) => `id${i}`) });
  assert.equal(parseTesters(many).length, TESTERS_MAX);
});

test('isTester / statClient: Editor và Windows luôn THỬ; Android / iOS chỉ khi UID hoặc ID hiển thị nằm trong danh sách', () => {
  const uid = 'uid-nguoi-thu-1';
  const none = new Set<string>();
  assert.equal(statClient('u', 'Editor', '0.2.0', none).test, true);
  assert.equal(statClient('u', 'Windows', '0.2.0', none).test, true);
  assert.equal(statClient('u', 'Android', '0.2.0', none).test, false);
  assert.equal(statClient('u', 'iOS', '0.2.0', none).test, false);
  assert.equal(statClient('u', null, null, none).test, false, 'không gửi header → thật');
  assert.equal(statClient(uid, 'Android', '0.2.0', new Set([uid])).test, true, 'UID dán thẳng');
  assert.equal(statClient(uid, 'Android', '0.2.0', new Set([playerDisplayId(uid)])).test, true, 'ID hiển thị');
  assert.equal(statClient(uid, 'Android', '0.2.0', new Set(['1234-5678'])).test, false);
  assert.equal(isTester(uid, new Set()), false);
  assert.deepEqual(statClient(uid, ' Android<b> ', '0.2.0!', none), { test: false, platform: 'Androidb', app: '0.2.0' });
});

test('cleanHeader: chỉ giữ chữ, số, . _ -; tối đa 24 ký tự; null → rỗng', () => {
  assert.equal(cleanHeader('Android'), 'Android');
  assert.equal(cleanHeader('a b/c;d'), 'abcd');
  assert.equal(cleanHeader('x'.repeat(40)).length, 24);
  assert.equal(cleanHeader(null), '');
  assert.equal(cleanHeader(undefined), '');
});

test('sameClient', () => {
  const a = { test: false, platform: 'Android', app: '0.2.0' };
  assert.equal(sameClient(a, { ...a }), true);
  assert.equal(sameClient(a, { ...a, test: true }), false);
  assert.equal(sameClient(a, { ...a, app: '0.3.0' }), false);
  assert.equal(sameClient(a, null), false);
  assert.equal(sameClient(undefined, undefined), false);
});

test('testerSet: đọc KV một lần mỗi TESTERS_TTL_MS; hết hạn thì đọc lại; KV lỗi → giữ bản cũ (hoặc rỗng), không ném', async () => {
  const kv = new FakeConfigKv();
  kv.data.set(TESTERS_KEY, JSON.stringify({ ids: ['12345678', 'abc'], savedAt: 1 }));
  assert.deepEqual([...(await testerSet(kv, T0))].sort(), ['1234-5678', 'abc']);
  await testerSet(kv, T0 + 1_000);
  await testerSet(kv, T0 + TESTERS_TTL_MS - 1);
  assert.equal(kv.gets.length, 1);
  kv.data.set(TESTERS_KEY, JSON.stringify({ ids: ['zzz'], savedAt: 2 }));
  assert.deepEqual([...(await testerSet(kv, T0 + TESTERS_TTL_MS))], ['zzz']);
  assert.equal(kv.gets.length, 2);

  kv.failGet = true;
  const orig = console.error;
  console.error = () => {};
  try {
    assert.deepEqual([...(await testerSet(kv, T0 + 3 * TESTERS_TTL_MS))], ['zzz'], 'lỗi mạng: giữ bản cũ');
    primeTesters(null, [], 0);
    assert.equal((await testerSet(kv, T0 + 5 * TESTERS_TTL_MS)).size, 0, 'chưa có bản cũ: rỗng');
  } finally { console.error = orig; }
  assert.equal((await testerSet(undefined, T0)).size, 0, 'không có KV');
});

test('primeTesters: isolate này thấy danh sách mới ngay, không đọc KV', async () => {
  const kv = new FakeConfigKv();
  primeTesters(kv, ['abc'], T0);
  assert.deepEqual([...(await testerSet(kv, T0 + 1))], ['abc']);
  assert.equal(kv.gets.length, 0);
});

// ---------------------------------------------------------------- đường gọi + kiểu ván + hạn mức

test('statRoute: chuẩn hoá mã phòng / mã ván / id người chơi / lệnh; /admin gộp một; lạ → /other', () => {
  const r = (p: string) => statRoute(p, isCommandOp);
  assert.equal(r('/v1/rooms/123456'), '/v1/rooms/:code');
  assert.equal(r('/v1/rooms/123456/leave'), '/v1/rooms/:code/leave');
  assert.equal(r('/v1/rooms/new'), '/v1/rooms/new');
  assert.equal(r('/v1/matches/m_abcdefghij12'), '/v1/matches/:id');
  assert.equal(r('/v1/matches/m_abcdefghij12/resume'), '/v1/matches/:id/resume');
  assert.equal(r('/v1/matches/m_abcdefghij12/leave'), '/v1/matches/:id/leave');
  assert.equal(r('/v1/players/abc_123/card'), '/v1/players/:id/card');
  assert.equal(r('/v1/cmd/buy'), '/v1/cmd/buy');
  assert.equal(r('/v1/cmd/mailClaim'), '/v1/cmd/mailClaim');
  assert.equal(r('/v1/cmd/hackIt'), '/v1/cmd/:op');
  assert.equal(r('/admin'), '/admin');
  assert.equal(r('/admin/api/config/shop'), '/admin');
  for (const p of ['/v1/health', '/v1/state', '/v1/solo', '/v1/mm', '/v1/mm/cancel', '/v1/session', '/v1/account/init', '/v1/mail', '/v1/admin/feedback']) assert.equal(r(p), p);
  assert.equal(r('/v1/state/'), '/v1/state', 'dấu / cuối');
  assert.equal(r('/'), '/other');
  assert.equal(r('/v1/unknown'), '/other');
  assert.equal(r('/v1/rooms/12345'), '/other', 'mã phòng sai dạng');
  assert.equal(r('/v1/matches/xyz'), '/other');
  assert.equal(statRoute('/v1/cmd/buy'), '/v1/cmd/:op', 'không đưa isOp → lệnh nào cũng :op');
});

test('statMode: solo + Hướng dẫn → tutorial; solo → bots; online → kind (mặc định quick)', () => {
  assert.equal(statMode({ mode: 'solo', tutorial: 3 }), 'tutorial');
  assert.equal(statMode({ mode: 'solo', tutorial: null }), 'bots');
  assert.equal(statMode({ mode: 'solo' }), 'bots');
  assert.equal(statMode({}), 'quick');
  assert.equal(statMode({ mode: 'online' }), 'quick');
  assert.equal(statMode({ mode: 'online', kind: 'room' }), 'room');
  assert.equal(statMode({ kind: 'quick' }), 'quick');
});

test('allowErrorPoint: tối đa ERROR_POINTS_PER_MIN điểm mỗi phút, sang phút mới mở lại', () => {
  for (let i = 0; i < ERROR_POINTS_PER_MIN; i++) assert.equal(allowErrorPoint(T0 + i), true);
  assert.equal(allowErrorPoint(T0 + 1_000), false);
  assert.equal(allowErrorPoint(T0 + 59_999), false);
  assert.equal(allowErrorPoint(T0 + 60_000), true);
});
