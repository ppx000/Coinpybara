// Trang quản trị + API chỉnh cấu hình (src/game/adminApi.ts, adminGuard.ts — Phụ lục D của Docs/KeHoach_CauHinhMayChu.md): đăng nhập đúng / sai / khoá,
// cookie, header X-Admin, xem cấu hình, lưu (kiểm, 409, lịch sử giữ 30, về gốc), nhớ đệm cập nhật ngay. KV + AdminGuardDO giả.
import { test, beforeEach } from 'node:test';
import assert from 'node:assert/strict';
import {
  ALL_FAIL_LIMIT, ALL_LOCK_MS, GuardCheck, GuardState, IP_FAIL_LIMIT, IP_LOCK_MS, emptyGuard, guardCheck, guardFail,
} from '../src/game/adminGuard';
import { AdminDeps, COOKIE_NAME, HISTORY_KEEP, SESSION_MS, handleAdmin, makeSession, sessionValid } from '../src/game/adminApi';
import { economyConfig } from '../src/game/economy/config';
import { CONFIG_KEY, GOOD_KEY, liveConfig, resetLiveConfigCache } from '../src/game/economy/liveConfig';
import { SECTION_NAMES, ShopSection } from '../src/game/economy/overrides';
import { FakeConfigKv } from './configKv';
import { T0 } from './helpers';

const PASSWORD = 'mat-khau-thu-nghiem';
const base = economyConfig();

/** AdminGuardDO giả: cùng hàm thuần như thật. */
class FakeGuard {
  state: GuardState = emptyGuard();
  async check(ip: string, now: number): Promise<GuardCheck> { return guardCheck(this.state, ip, now); }
  async fail(ip: string, now: number): Promise<void> { this.state = guardFail(this.state, ip, now); }
}

interface Rig { kv: FakeConfigKv; guard: FakeGuard; now: number; ip: string; password: string | undefined; cookie: string }

function rig(over: Partial<Rig> = {}): Rig {
  return { kv: new FakeConfigKv(), guard: new FakeGuard(), now: T0, ip: '1.1.1.1', password: PASSWORD, cookie: '', ...over };
}

interface Call { method?: string; body?: unknown; admin?: boolean; cookie?: string | null }

/** Gọi handleAdmin như index.ts: path bỏ dấu / cuối. */
async function call(r: Rig, path: string, c: Call = {}): Promise<{ status: number; body: any; res: Response }> {   // eslint-disable-line @typescript-eslint/no-explicit-any
  const method = c.method ?? 'GET';
  const headers: Record<string, string> = {};
  if (c.admin ?? (method !== 'GET')) headers['X-Admin'] = '1';
  const cookie = c.cookie === undefined ? r.cookie : c.cookie;
  if (cookie) headers.Cookie = cookie;
  const init: RequestInit = { method, headers };
  if (c.body !== undefined) init.body = typeof c.body === 'string' ? c.body : JSON.stringify(c.body);
  const deps: AdminDeps = { password: r.password, kv: r.kv, guard: r.guard, ip: r.ip, now: r.now };
  const res = await handleAdmin(new Request(`https://x.test${path}`, init), path, deps);
  const text = await res.text();
  let body: unknown = text;
  try { body = JSON.parse(text); } catch { /* HTML */ }
  return { status: res.status, body, res };
}

/** Đăng nhập → đặt cookie vào rig. */
async function login(r: Rig): Promise<void> {
  const res = await call(r, '/admin/api/login', { method: 'POST', body: { password: PASSWORD } });
  assert.equal(res.status, 200, JSON.stringify(res.body));
  r.cookie = res.res.headers.get('set-cookie')!.split(';')[0];
}

const save = (r: Rig, section: string, baseVersion: number, value: unknown) =>
  call(r, `/admin/api/config/${section}`, { method: 'PUT', body: { baseVersion, value } });

const shopWithPrice = (price: number): ShopSection => {
  const s = structuredClone(JSON.parse(JSON.stringify({
    items: Object.fromEntries(base.shop.items.map(i => [i.id, { price: i.price, hidden: i.hidden }])),
    offers: base.shop.offers,
    dailyQuyt: base.shop.dailyQuyt,
    topUps: Object.fromEntries(base.shop.topUps.map(t => [t.id, { ngoc: t.ngoc, firstTimeDouble: t.firstTimeDouble }])),
  }))) as ShopSection;
  s.items.dice_bac_ha.price = price;
  return s;
};

beforeEach(() => resetLiveConfigCache());

test('chưa đặt ADMIN_PASSWORD → mọi đường /admin trả 404', async () => {
  const r = rig({ password: undefined });
  for (const p of ['/admin', '/admin/api/login', '/admin/api/config', '/admin/anything']) {
    assert.equal((await call(r, p, { method: p === '/admin/api/login' ? 'POST' : 'GET' })).status, 404, p);
  }
  assert.equal((await call(rig({ password: '' }), '/admin')).status, 404);
});

test('GET /admin → trang HTML (không nhớ đệm, không nhúng khung)', async () => {
  const r = await call(rig(), '/admin');
  assert.equal(r.status, 200);
  assert.match(r.res.headers.get('content-type')!, /text\/html/);
  assert.equal(r.res.headers.get('cache-control'), 'no-store');
  assert.equal(r.res.headers.get('x-frame-options'), 'DENY');
  assert.match(String(r.body), /Trang quản trị Coinpybara/);
  assert.equal((await call(rig(), '/admin', { method: 'POST' })).status, 405);
});

test('POST / PUT thiếu header X-Admin: 1 → 403, kể cả đăng nhập', async () => {
  const r = rig();
  assert.equal((await call(r, '/admin/api/login', { method: 'POST', body: { password: PASSWORD }, admin: false })).status, 403);
  assert.equal((await call(r, '/admin/api/logout', { method: 'POST', admin: false })).status, 403);
  await login(r);
  assert.equal((await call(r, '/admin/api/config/shop', { method: 'PUT', body: { baseVersion: 0, value: null }, admin: false })).status, 403);
});

test('đăng nhập đúng: cookie HttpOnly Secure SameSite=Strict Path=/admin 12 giờ, ký HMAC theo mật khẩu', async () => {
  const r = rig();
  const res = await call(r, '/admin/api/login', { method: 'POST', body: { password: PASSWORD } });
  assert.equal(res.status, 200);
  assert.deepEqual(res.body, { ok: true });
  const set = res.res.headers.get('set-cookie')!;
  assert.match(set, new RegExp(`^${COOKIE_NAME}=\\d+\\.[A-Za-z0-9_-]+;`));
  for (const a of ['HttpOnly', 'Secure', 'SameSite=Strict', 'Path=/admin', `Max-Age=${SESSION_MS / 1000}`]) assert.ok(set.includes(a), a);
  const cookie = set.split(';')[0];
  assert.ok(cookie.startsWith(`${COOKIE_NAME}=${T0 + SESSION_MS}.`));
  assert.equal(await sessionValid(PASSWORD, cookie, T0 + 1000), true);
  assert.equal(await sessionValid(PASSWORD, `x=1; ${cookie}`, T0 + 1000), true, 'cookie lẫn cookie khác');
  assert.equal(await sessionValid(PASSWORD, cookie, T0 + SESSION_MS), false, 'hết hạn đúng 12 giờ');
  assert.equal(await sessionValid('mat-khau-khac', cookie, T0 + 1000), false, 'đổi mật khẩu → mọi phiên mất');
  const tampered = cookie.replace(/\.[A-Za-z0-9_-]+$/, '.AAAA');
  assert.equal(await sessionValid(PASSWORD, tampered, T0 + 1000), false);
  const forged = `${COOKIE_NAME}=${T0 + 10 * SESSION_MS}.${cookie.split('.')[1]}`;
  assert.equal(await sessionValid(PASSWORD, forged, T0 + 1000), false, 'sửa giờ hết hạn thì chữ ký sai');
  assert.equal(await sessionValid(PASSWORD, null, T0), false);
  assert.equal(await sessionValid(PASSWORD, `${COOKIE_NAME}=rac`, T0), false);
  assert.equal((await makeSession(PASSWORD, 5)).startsWith('5.'), true);
});

test('đăng nhập sai → 401 wrongPassword, không cookie; body hỏng → 400; chưa đăng nhập thì API 401', async () => {
  const r = rig();
  const bad = await call(r, '/admin/api/login', { method: 'POST', body: { password: 'sai' } });
  assert.equal(bad.status, 401);
  assert.deepEqual(bad.body, { error: 'wrongPassword' });
  assert.equal(bad.res.headers.get('set-cookie'), null);
  assert.equal((await call(r, '/admin/api/login', { method: 'POST', body: 'khong-phai-json' })).status, 400);
  assert.equal((await call(r, '/admin/api/login', { method: 'POST', body: { password: 5 } })).status, 400);
  assert.equal((await call(r, '/admin/api/login', { method: 'GET' })).status, 405);
  for (const [m, p] of [['GET', '/admin/api/config'], ['PUT', '/admin/api/config/shop'], ['GET', '/admin/api/history/shop']] as const) {
    assert.equal((await call(r, p, { method: m, body: m === 'PUT' ? { baseVersion: 0, value: null } : undefined })).status, 401, p);
  }
  assert.equal((await call(r, '/admin/api/config', { cookie: `${COOKIE_NAME}=1.2` })).status, 401);
});

test('đăng xuất xoá cookie', async () => {
  const r = rig();
  await login(r);
  const out = await call(r, '/admin/api/logout', { method: 'POST' });
  assert.equal(out.status, 200);
  assert.match(out.res.headers.get('set-cookie')!, /Max-Age=0/);
});

test('khoá: 5 lần sai / IP → khoá IP 15 phút (đăng nhập đúng cũng 429), IP khác vẫn vào được, hết 15 phút mở lại', async () => {
  const r = rig({ ip: '9.9.9.9' });
  for (let i = 0; i < IP_FAIL_LIMIT; i++) {
    assert.equal((await call(r, '/admin/api/login', { method: 'POST', body: { password: 'sai' } })).status, 401, `lần ${i + 1}`);
    r.now += 1000;
  }
  const locked = await call(r, '/admin/api/login', { method: 'POST', body: { password: PASSWORD } });
  assert.equal(locked.status, 429);
  assert.equal(locked.body.error, 'locked');
  assert.ok(locked.body.retryAfterMs > IP_LOCK_MS - 10_000 && locked.body.retryAfterMs <= IP_LOCK_MS);
  assert.ok(locked.res.headers.get('retry-after'));
  const other = rig({ guard: r.guard, ip: '8.8.8.8', now: r.now });
  await login(other);
  r.now += IP_LOCK_MS;
  await login(r);
});

test('khoá: 30 lần sai / giờ toàn bộ (nhiều IP) → khoá hết 1 giờ', async () => {
  const guard = new FakeGuard();
  let now = T0;
  for (let i = 0; i < ALL_FAIL_LIMIT; i++) {
    const r = rig({ guard, ip: `10.0.0.${i % 10}`, now });   // mỗi IP tối đa 3 lần < 5
    assert.equal((await call(r, '/admin/api/login', { method: 'POST', body: { password: 'sai' } })).status, 401);
    now += 1000;
  }
  const fresh = rig({ guard, ip: '7.7.7.7', now });
  const res = await call(fresh, '/admin/api/login', { method: 'POST', body: { password: PASSWORD } });
  assert.equal(res.status, 429);
  assert.ok(res.body.retryAfterMs > ALL_LOCK_MS - 40_000);
  fresh.now = now + ALL_LOCK_MS;
  await login(fresh);
});

test('adminGuard thuần: cửa sổ trượt 15 phút — lần sai cũ hơn 15 phút không cộng dồn', () => {
  let st = emptyGuard();
  for (let i = 0; i < IP_FAIL_LIMIT - 1; i++) st = guardFail(st, 'a', T0 + i);
  assert.deepEqual(guardCheck(st, 'a', T0 + 10), { ok: true });
  st = guardFail(st, 'a', T0 + 16 * 60_000);   // bốn lần trước đã quá 15 phút
  assert.deepEqual(guardCheck(st, 'a', T0 + 16 * 60_000), { ok: true });
  assert.equal(Object.keys(st.ips).length, 1);
});

test('GET /admin/api/config: version, mỗi mục có base / live / overridden, names, không có kvError khi khoá ổn', async () => {
  const r = rig();
  await login(r);
  const res = await call(r, '/admin/api/config');
  assert.equal(res.status, 200);
  assert.equal(res.body.version, 0);
  assert.deepEqual(Object.keys(res.body.sections), [...SECTION_NAMES]);
  for (const name of SECTION_NAMES) {
    const s = res.body.sections[name];
    assert.deepEqual(Object.keys(s), ['base', 'live', 'overridden'], name);
    assert.equal(s.overridden, false);
    assert.deepEqual(s.base, s.live);
  }
  assert.equal(res.body.sections.shop.base.items.dice_bac_ha.price, 400);
  assert.deepEqual(res.body.sections.matchmaking.base, { botAfterSeconds: 30 });
  assert.deepEqual(res.body.sections.maintenance.base, { until: '', minAppVersion: '0.2.0' });
  assert.deepEqual(Object.keys(res.body.names), ['items', 'quests', 'achievements']);
  assert.equal('kvError' in res.body, false);
});

test('khoá config sai trên KV → GET trả kvError + live theo good', async () => {
  const origErr = console.error;
  console.error = () => {};
  try {
    const r = rig();
    await login(r);
    const ok = await save(r, 'matchmaking', 0, { botAfterSeconds: 60 });
    assert.equal(ok.status, 200);
    r.kv.data.set(CONFIG_KEY, JSON.stringify({ version: 99, sections: { matchmaking: { botAfterSeconds: 1 } } }));   // sửa tay sai
    const res = await call(r, '/admin/api/config');
    assert.equal(res.status, 200);
    assert.deepEqual(res.body.kvError.map((e: { path: string }) => e.path), ['matchmaking.botAfterSeconds']);
    assert.deepEqual(res.body.sections.matchmaking.live, { botAfterSeconds: 60 });
    assert.equal(res.body.version, ok.body.version, 'version là của bản đang chạy (good)');
    // Lưu qua trang quản trị sửa lại khoá config.
    const fixed = await save(r, 'matchmaking', res.body.version, { botAfterSeconds: 70 });
    assert.equal(fixed.status, 200);
    assert.equal('kvError' in fixed.body, false);
    assert.equal(JSON.parse(r.kv.data.get(CONFIG_KEY)!).sections.matchmaking.botAfterSeconds, 70);
  } finally {
    console.error = origErr;
  }
});

test('lưu: ghi history (giá trị TRƯỚC, null = gốc) + config + good; trả trạng thái mới; nhớ đệm cập nhật ngay', async () => {
  const r = rig();
  await login(r);
  r.now = T0 + 5000;
  const res = await save(r, 'shop', 0, shopWithPrice(333));
  assert.equal(res.status, 200, JSON.stringify(res.body));
  assert.equal(res.body.version, T0 + 5000);
  assert.equal(res.body.sections.shop.overridden, true);
  assert.equal(res.body.sections.shop.live.items.dice_bac_ha.price, 333);
  assert.equal(res.body.sections.shop.base.items.dice_bac_ha.price, 400);
  assert.equal(res.body.sections.gacha.overridden, false);

  const config = JSON.parse(r.kv.data.get(CONFIG_KEY)!);
  assert.equal(config.version, T0 + 5000);
  assert.deepEqual(Object.keys(config.sections), ['shop']);
  assert.equal(r.kv.data.get(GOOD_KEY), r.kv.data.get(CONFIG_KEY));
  const hKey = `history:shop:${T0 + 5000}`;
  assert.equal(hKey.split(':')[2].length, 13);
  assert.deepEqual(JSON.parse(r.kv.data.get(hKey)!), { savedAt: T0 + 5000, value: null });

  // nhớ đệm của isolate này thấy ngay, không đọc KV thêm
  const reads = r.kv.reads;
  assert.equal((await liveConfig({ CONFIG: r.kv }, T0 + 5001)).itemById.get('dice_bac_ha')!.price, 333);
  assert.equal(r.kv.reads, reads);

  // lưu tiếp mục khác + sửa lại mục shop: history lần hai chứa bản shop TRƯỚC (333)
  r.now = T0 + 9000;
  const second = await save(r, 'shop', res.body.version, shopWithPrice(300));
  assert.equal(second.status, 200);
  assert.deepEqual(JSON.parse(r.kv.data.get(`history:shop:${T0 + 9000}`)!).value.items.dice_bac_ha, { price: 333, hidden: false });
  r.now = T0 + 12000;
  const third = await save(r, 'gacha', second.body.version, { ...structuredClone(base.shop.gacha), historyMax: undefined, costOne: 90 });
  assert.equal(third.status, 200, JSON.stringify(third.body));
  assert.deepEqual(Object.keys(JSON.parse(r.kv.data.get(CONFIG_KEY)!).sections), ['shop', 'gacha']);
  assert.equal(third.body.sections.shop.live.items.dice_bac_ha.price, 300, 'mục shop giữ nguyên khi lưu mục khác');
});

test('lưu: baseVersion lệch bản đang lưu → 409 và không ghi gì', async () => {
  const r = rig();
  await login(r);
  r.now = T0 + 1000;
  const a = await save(r, 'matchmaking', 0, { botAfterSeconds: 40 });
  assert.equal(a.status, 200);
  const writes = r.kv.writes;
  for (const v of [0, a.body.version - 1, a.body.version + 1]) {
    const c = await save(r, 'matchmaking', v, { botAfterSeconds: 50 });
    assert.equal(c.status, 409, String(v));
    assert.equal(c.body.error, 'conflict');
    assert.equal(c.body.version, a.body.version);
  }
  assert.equal(r.kv.writes, writes);
  assert.equal(JSON.parse(r.kv.data.get(CONFIG_KEY)!).sections.matchmaking.botAfterSeconds, 40);
});

test('lưu sai → 400 { errors: [{ path, message }] }, không ghi gì, không đổi nhớ đệm', async () => {
  const r = rig();
  await login(r);
  const writes = r.kv.writes;
  const shop = shopWithPrice(-1);
  const res = await save(r, 'shop', 0, shop);
  assert.equal(res.status, 400);
  assert.deepEqual(res.body.errors.map((e: { path: string }) => e.path), ['shop.items.dice_bac_ha.price']);
  assert.ok(typeof res.body.errors[0].message === 'string' && res.body.errors[0].message.length > 0);
  assert.equal(r.kv.writes, writes);
  assert.equal((await liveConfig({ CONFIG: r.kv }, T0)).itemById.get('dice_bac_ha')!.price, 400);
  assert.equal((await save(r, 'matchmaking', 0, { botAfterSeconds: 3 })).status, 400);
  assert.equal((await save(r, 'matchmaking', 0, 'chu')).status, 400);
  assert.equal((await save(r, 'khongco', 0, null)).status, 404);
  assert.equal((await call(r, '/admin/api/config/shop', { method: 'PUT', body: { value: null } })).status, 400, 'thiếu baseVersion');
  assert.equal((await call(r, '/admin/api/config/shop', { method: 'PUT', body: { baseVersion: 0 } })).status, 400, 'thiếu value');
  assert.equal((await call(r, '/admin/api/config/shop', { method: 'PUT', body: { baseVersion: 'x', value: null } })).status, 400);
  assert.equal((await call(r, '/admin/api/config/shop', { method: 'GET' })).status, 405);
});

test('về gốc: value null bỏ mục khỏi khoá config, history giữ bản trước; khôi phục = PUT value của bản cũ', async () => {
  const r = rig();
  await login(r);
  r.now = T0 + 1000;
  const a = await save(r, 'matchmaking', 0, { botAfterSeconds: 45 });
  r.now = T0 + 2000;
  const b = await save(r, 'matchmaking', a.body.version, null);
  assert.equal(b.status, 200);
  assert.equal(b.body.sections.matchmaking.overridden, false);
  assert.deepEqual(b.body.sections.matchmaking.live, { botAfterSeconds: 30 });
  assert.deepEqual(JSON.parse(r.kv.data.get(CONFIG_KEY)!).sections, {});

  const hist = await call(r, '/admin/api/history/matchmaking');
  assert.equal(hist.status, 200);
  assert.deepEqual(hist.body, [{ savedAt: T0 + 2000, value: { botAfterSeconds: 45 } }, { savedAt: T0 + 1000, value: null }]);

  r.now = T0 + 3000;
  const restored = await save(r, 'matchmaking', b.body.version, hist.body[0].value);
  assert.equal(restored.status, 200);
  assert.deepEqual(restored.body.sections.matchmaking.live, { botAfterSeconds: 45 });
  assert.equal((await call(r, '/admin/api/history/khongco')).status, 404);
  assert.equal((await call(r, '/admin/api/history/shop')).body.length, 0);
});

test('lịch sử chỉ giữ 30 bản mới nhất mỗi mục (mục khác không bị đụng); GET trả mới → cũ', async () => {
  const r = rig();
  r.kv.pageSize = 7;   // thử cả vòng lặp phân trang của list
  await login(r);
  let version = 0;
  for (let i = 1; i <= HISTORY_KEEP + 5; i++) {
    r.now = T0 + i * 1000;
    const res = await save(r, 'matchmaking', version, { botAfterSeconds: 10 + i });
    assert.equal(res.status, 200, String(i));
    version = res.body.version;
  }
  r.now = T0 + 99_000;
  await save(r, 'maintenance', version, { until: '', minAppVersion: '0.2.0' });
  const keys = [...r.kv.data.keys()].filter(k => k.startsWith('history:matchmaking:')).sort();
  assert.equal(keys.length, HISTORY_KEEP);
  assert.equal(keys[0], `history:matchmaking:${T0 + 6000}`, 'bản cũ nhất còn lại là bản thứ 6');
  assert.equal([...r.kv.data.keys()].filter(k => k.startsWith('history:maintenance:')).length, 1);
  const hist = await call(r, '/admin/api/history/matchmaking');
  assert.equal(hist.body.length, HISTORY_KEEP);
  assert.equal(hist.body[0].savedAt, T0 + (HISTORY_KEEP + 5) * 1000);
  assert.deepEqual(hist.body[0].value, { botAfterSeconds: 10 + HISTORY_KEEP + 4 });
  assert.ok(hist.body.every((e: { savedAt: number }, i: number, a: { savedAt: number }[]) => i === 0 || a[i - 1].savedAt > e.savedAt));
});

test('KV lỗi giữa chừng → 502 kvFailed (không văng lỗi ra ngoài)', async () => {
  const origErr = console.error;
  console.error = () => {};
  try {
    const r = rig();
    await login(r);
    r.kv.failGet = true;
    assert.equal((await call(r, '/admin/api/config')).status, 502);
    assert.equal((await save(r, 'matchmaking', 0, { botAfterSeconds: 40 })).status, 502);
  } finally {
    console.error = origErr;
  }
});

test('chưa gắn KV: đăng nhập được nhưng API cấu hình trả 503 noKv', async () => {
  const r = rig();
  await login(r);
  const deps: AdminDeps = { password: PASSWORD, kv: undefined, guard: r.guard, ip: r.ip, now: r.now };
  const res = await handleAdmin(new Request('https://x.test/admin/api/config', { headers: { Cookie: r.cookie } }), '/admin/api/config', deps);
  assert.equal(res.status, 503);
});

// ---------------------------------------------------------------- Người thử (Docs/KeHoach_ThongKe.md Đợt 6)

test('Người thử: cần đăng nhập + header X-Admin khi PUT; GET trống → { ids: [] }', async () => {
  const r = rig();
  assert.equal((await call(r, '/admin/api/testers')).status, 401);
  assert.equal((await call(r, '/admin/api/testers', { method: 'PUT', body: { ids: [] }, cookie: null, admin: false })).status, 403, 'thiếu X-Admin chặn trước');
  assert.equal((await call(r, '/admin/api/testers', { method: 'PUT', body: { ids: [] }, cookie: null, admin: true })).status, 401);
  await login(r);
  const res = await call(r, '/admin/api/testers');
  assert.equal(res.status, 200);
  assert.deepEqual(res.body, { ids: [] });
  assert.equal((await call(r, '/admin/api/testers', { method: 'DELETE', admin: true })).status, 405);
});

test('Người thử: PUT chuẩn hoá (1234-5678 / 12345678 / UID dán thẳng), bỏ dòng trống + trùng, lưu KV { ids, savedAt }, GET đọc lại, isolate thấy ngay', async () => {
  const { primeTesters, testerSet } = await import('../src/game/stats');
  primeTesters(null, [], 0);
  const r = rig();
  await login(r);
  const put = await call(r, '/admin/api/testers', { method: 'PUT', body: { ids: [' 1234 5678 ', '12345678', '', '   ', 'abcUID9', 'abcUID9', '9999-0000'] } });
  assert.equal(put.status, 200);
  assert.deepEqual(put.body, { ids: ['1234-5678', 'abcUID9', '9999-0000'] });
  assert.deepEqual(JSON.parse(r.kv.data.get('testers')!), { ids: ['1234-5678', 'abcUID9', '9999-0000'], savedAt: T0 });
  assert.deepEqual((await call(r, '/admin/api/testers')).body, { ids: ['1234-5678', 'abcUID9', '9999-0000'] });
  const getsBefore = r.kv.gets.length;
  assert.deepEqual([...(await testerSet(r.kv, T0 + 1))].sort(), ['1234-5678', '9999-0000', 'abcUID9']);
  assert.equal(r.kv.gets.length, getsBefore, 'đã đưa vào nhớ đệm, không đọc KV');
  // Ghi đè bằng danh sách rỗng.
  assert.deepEqual((await call(r, '/admin/api/testers', { method: 'PUT', body: { ids: [] } })).body, { ids: [] });
  primeTesters(null, [], 0);
});

test('Người thử: không phải mảng chuỗi → 400, không ghi KV; quá TESTERS_MAX thì cắt', async () => {
  const { TESTERS_MAX, primeTesters } = await import('../src/game/stats');
  primeTesters(null, [], 0);
  const r = rig();
  await login(r);
  for (const body of [{}, { ids: 'abc' }, { ids: [1, 2] }, { ids: ['a', null] }, { ids: { a: 1 } }, '[1]', 'không phải json']) {
    assert.equal((await call(r, '/admin/api/testers', { method: 'PUT', body })).status, 400, JSON.stringify(body));
  }
  assert.equal(r.kv.puts.includes('testers'), false);
  const many = Array.from({ length: TESTERS_MAX + 50 }, (_, i) => `id-${i}`);
  const res = await call(r, '/admin/api/testers', { method: 'PUT', body: { ids: many } });
  assert.equal(res.status, 200);
  assert.equal(res.body.ids.length, TESTERS_MAX);
  assert.equal(res.body.ids[0], 'id-0');
  primeTesters(null, [], 0);
});
