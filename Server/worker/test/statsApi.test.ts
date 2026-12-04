// Mục Thống kê của trang quản trị (Docs/KeHoach_ThongKe.md Đợt 7): câu SQL (statsQuery.ts), gọi SQL API của Analytics Engine bằng fetch giả,
// GET /admin/api/stats (adminApi.ts): kiểm tham số, 503 chưa cài, 502 lỗi Cloudflare, nhớ 10 phút, vạch ngày đổi cấu hình từ lịch sử KV.
import { test, beforeEach } from 'node:test';
import assert from 'node:assert/strict';
import { AdminDeps, HISTORY_PREFIX, configChangeDays, handleAdmin, makeSession, COOKIE_NAME } from '../src/game/adminApi';
import { STATS_CACHE_MS, STATS_DATASET, StatsQueryError, buildQueries, parseStatsParams, resetStatsCache, runSql } from '../src/game/statsQuery';
import { StatsReport, daysList } from '../src/game/statsReport';
import { FakeConfigKv } from './configKv';
import { fakeRows } from './statsFixture';
import { T0 } from './helpers';

const PASSWORD = 'mat-khau-thu-nghiem';
const ACCOUNT = 'c99a95fad02234a43abc570910268e5f';

beforeEach(() => resetStatsCache());

// ------------------------------------------------------------------ câu SQL

test('parseStatsParams: days 7 | 30 và test 0 | 1, còn lại → null', () => {
  const q = (s: string) => parseStatsParams(new URLSearchParams(s));
  assert.deepEqual(q('days=7&test=0'), { days: 7, test: false });
  assert.deepEqual(q('days=30&test=1'), { days: 30, test: true });
  for (const bad of ['', 'days=7', 'test=0', 'days=1&test=0', 'days=14&test=0', 'days=7&test=2', 'days=7&test=true', 'days=7%20OR%201=1&test=0', 'days=07&test=0', 'days=7&test=']) {
    assert.equal(q(bad), null, bad);
  }
});

test('buildQueries: đủ 7 câu, đúng dataset, cửa sổ days+1 ngày; tut_clear hỏi cả 90 ngày', () => {
  const q = buildQueries(7, false);
  const all = Object.values(q);
  assert.equal(all.length, 7);
  for (const sql of all) {
    assert.match(sql, /^SELECT /);
    assert.ok(sql.includes(`FROM ${STATS_DATASET}`), sql);
    assert.ok(sql.includes('GROUP BY'), sql);
  }
  for (const k of ['daily', 'totals', 'cards', 'funnel', 'wait', 'visits'] as const) assert.ok(q[k].includes("INTERVAL '8' DAY"), k);
  assert.ok(q.tutClear.includes("INTERVAL '90' DAY"));
  assert.ok(buildQueries(30, false).daily.includes("INTERVAL '31' DAY"));
});

test('buildQueries: công tắc THỬ — tắt thì MỌI câu có blob2 = real, bật thì không câu nào', () => {
  for (const sql of Object.values(buildQueries(30, false))) assert.ok(sql.includes("blob2 = 'real'"), sql);
  for (const sql of Object.values(buildQueries(30, true))) assert.ok(!sql.includes('blob2'), sql);
});

test('buildQueries: days khác 7 / 30 → ném (không câu SQL nào được dựng từ số lạ)', () => {
  for (const bad of [0, 1, 6, 8, 29, 90, -7, NaN, 7.5]) assert.throws(() => buildQueries(bad, false), bad.toString());
});

test('buildQueries: câu hỏi dùng đúng cột trong khuôn của stats.ts (sample interval, blob1/6/9/10, double1–5)', () => {
  const q = buildQueries(7, false);
  assert.match(q.daily, /blob1 AS ev, blob10 AS dy, blob6 AS d1, blob7 AS d2, blob8 AS d3/);
  assert.match(q.daily, /SUM\(_sample_interval\) AS c/);
  for (const n of [1, 2, 3, 4, 5]) assert.ok(q.daily.includes(`SUM(_sample_interval * double${n}) AS n${n}`), `n${n}`);
  assert.match(q.daily, /blob1 IN \('acct_new', 'visit', 'money', 'match', 'spin', 'reconnect', 'disconnect', 'error'\)/);
  assert.ok(!q.daily.includes("'card'") && !q.daily.includes("'mm_wait'"), 'card / mm_wait có câu riêng');
  assert.match(q.totals, /'buy', 'topup', 'quest_done', 'ach_claim', 'daily_claim', 'tut_start', 'tut_end'/);
  assert.match(q.cards, /blob1 = 'card'/);
  assert.match(q.funnel, /blob9 AS cohort/);
  assert.match(q.funnel, /'milestone'/);
  assert.match(q.wait, /quantileExactWeighted\(0\.9\)\(double1, _sample_interval\) AS p90/);
  assert.match(q.wait, /sumIf\(_sample_interval, double2 > 0\)/);
  assert.match(q.visits, /blob4 AS app/);
  assert.match(q.tutClear, /blob1 = 'tut_clear'/);
});

// ------------------------------------------------------------------ gọi SQL API

test('runSql: POST đúng địa chỉ + Authorization Bearer + thân là chữ SQL; trả mảng data', async () => {
  let seen: { url: string; init: RequestInit } | null = null;
  const rows = await runSql(ACCOUNT, 'tok-abc', 'SELECT 1', async (url, init) => {
    seen = { url, init };
    return new Response(JSON.stringify({ meta: [], data: [{ a: 1 }], rows: 1 }), { status: 200 });
  });
  assert.deepEqual(rows, [{ a: 1 }]);
  assert.equal(seen!.url, `https://api.cloudflare.com/client/v4/accounts/${ACCOUNT}/analytics_engine/sql`);
  assert.equal(seen!.init.method, 'POST');
  assert.equal((seen!.init.headers as Record<string, string>).Authorization, 'Bearer tok-abc');
  assert.equal(seen!.init.body, 'SELECT 1');
});

test('runSql: mã khác 200, thân không phải JSON, thiếu data, fetch ném → StatsQueryError (có mã / lý do)', async () => {
  const bad = (res: () => Response | Promise<Response>) => runSql(ACCOUNT, 't', 'x', async () => res());
  await assert.rejects(bad(() => new Response('{"errors":[{"message":"nope"}]}', { status: 403 })), (e: Error) => e instanceof StatsQueryError && /403/.test(e.message) && /nope/.test(e.message));
  await assert.rejects(bad(() => new Response('<html>', { status: 200 })), StatsQueryError);
  await assert.rejects(bad(() => new Response('{"meta":[]}', { status: 200 })), StatsQueryError);
  await assert.rejects(runSql(ACCOUNT, 't', 'x', async () => { throw new Error('mất mạng'); }), (e: Error) => e instanceof StatsQueryError && /mất mạng/.test(e.message));
});

// ------------------------------------------------------------------ đường /admin/api/stats

const days30 = daysList(T0, 30);
const fx = fakeRows(days30);

/** fetch giả của Cloudflare: nhận câu SQL, trả dòng theo loại câu hỏi; ghi lại mọi lần gọi. */
function fakeCf(over: { status?: number } = {}) {
  const calls: { url: string; init: RequestInit; sql: string }[] = [];
  const fn = async (url: string, init: RequestInit): Promise<Response> => {
    const sql = String(init.body);
    calls.push({ url, init, sql });
    if (over.status && over.status !== 200) return new Response('{"errors":[{"message":"token sai"}]}', { status: over.status });
    let data;
    if (sql.includes("'tut_clear'")) data = fx.tutClear;
    else if (sql.includes("'mm_wait'")) data = fx.wait;
    else if (sql.includes("'card'")) data = fx.cards;
    else if (sql.includes("'milestone'")) data = fx.funnel;
    else if (sql.includes("'buy'")) data = fx.totals;
    else if (sql.includes("blob1 = 'visit'")) data = fx.visits;
    else data = fx.daily;
    return new Response(JSON.stringify({ meta: [], data, rows: data.length }), { status: 200 });
  };
  return { calls, fn };
}

interface Rig { kv: FakeConfigKv; now: number; cf: ReturnType<typeof fakeCf>; token?: string; accountId?: string; cookie: string }
async function rig(over: Partial<Rig> = {}): Promise<Rig> {
  const r: Rig = { kv: new FakeConfigKv(), now: T0, cf: fakeCf(), token: 'tok', accountId: ACCOUNT, cookie: '', ...over };
  r.cookie = `${COOKIE_NAME}=${await makeSession(PASSWORD, T0 + 3_600_000)}`;
  return r;
}
async function get(r: Rig, query: string, opt: { cookie?: string | null; method?: string; admin?: boolean } = {}): Promise<{ status: number; body: any }> {   // eslint-disable-line @typescript-eslint/no-explicit-any
  const headers: Record<string, string> = {};
  const cookie = opt.cookie === undefined ? r.cookie : opt.cookie;
  if (cookie) headers.Cookie = cookie;
  if (opt.admin) headers['X-Admin'] = '1';
  const path = '/admin/api/stats';
  const deps: AdminDeps = {
    password: PASSWORD, kv: r.kv, guard: { check: async () => ({ ok: true }), fail: async () => {} }, ip: '1.1.1.1', now: r.now,
    stats: { token: r.token, accountId: r.accountId, fetch: r.cf.fn },
  };
  const res = await handleAdmin(new Request(`https://x.test${path}${query}`, { method: opt.method ?? 'GET', headers }), path, deps);
  return { status: res.status, body: await res.json() };
}

test('GET /admin/api/stats: chưa đăng nhập → 401, không gọi Cloudflare', async () => {
  const r = await rig();
  assert.equal((await get(r, '?days=7&test=0', { cookie: null })).status, 401);
  assert.equal(r.cf.calls.length, 0);
});

test('GET /admin/api/stats: days / test sai hoặc thiếu → 400, không gọi Cloudflare', async () => {
  const r = await rig();
  for (const q of ['', '?days=7', '?test=0', '?days=14&test=0', '?days=7&test=yes', '?days=7%27%3B--&test=0']) {
    const res = await get(r, q);
    assert.equal(res.status, 400, q);
    assert.equal(res.body.error, 'badRequest');
  }
  assert.equal(r.cf.calls.length, 0);
});

test('GET /admin/api/stats: chưa có khoá hoặc mã tài khoản → 503 notConfigured, không gọi Cloudflare', async () => {
  for (const over of [{ token: undefined }, { accountId: undefined }, { token: '' }, { token: undefined, accountId: undefined }]) {
    const r = await rig(over);
    const res = await get(r, '?days=7&test=0');
    assert.equal(res.status, 503, JSON.stringify(over));
    assert.deepEqual(res.body, { error: 'notConfigured' });
    assert.equal(r.cf.calls.length, 0);
  }
});

test('GET /admin/api/stats: thành công → báo cáo; 7 lần hỏi, cùng header + địa chỉ; days / test vào đúng câu SQL', async () => {
  const r = await rig();
  const res = await get(r, '?days=7&test=0');
  assert.equal(res.status, 200);
  const rep = res.body as StatsReport;
  assert.equal(rep.generatedAt, T0);
  assert.equal(rep.windowDays, 7);
  assert.deepEqual(rep.days, daysList(T0, 7));
  assert.equal(rep.test, false);
  assert.equal(rep.tutorial.levels.length, 10);
  assert.equal(rep.funnel.total.accounts, 60);
  assert.equal(r.cf.calls.length, 7);
  for (const c of r.cf.calls) {
    assert.equal(c.url, `https://api.cloudflare.com/client/v4/accounts/${ACCOUNT}/analytics_engine/sql`);
    assert.equal((c.init.headers as Record<string, string>).Authorization, 'Bearer tok');
    assert.ok(c.sql.includes("blob2 = 'real'"), c.sql);
  }
  assert.ok(r.cf.calls.some(c => c.sql.includes("INTERVAL '8' DAY")));
  // bật số thử → không còn lọc blob2
  const r2 = await rig();
  const res2 = await get(r2, '?days=30&test=1');
  assert.equal(res2.body.test, true);
  assert.equal(res2.body.windowDays, 30);
  assert.equal(r2.cf.calls.length, 7);
  for (const c of r2.cf.calls) assert.ok(!c.sql.includes('blob2'), c.sql);
});

test('GET /admin/api/stats: nhớ 10 phút mỗi (days, test); hết hạn thì hỏi lại', async () => {
  const r = await rig();
  const a = await get(r, '?days=7&test=0');
  const b = await get(r, '?days=7&test=0');
  assert.equal(r.cf.calls.length, 7, 'lần 2 dùng bản nhớ');
  assert.equal(b.body.generatedAt, a.body.generatedAt);
  await get(r, '?days=30&test=0');
  assert.equal(r.cf.calls.length, 14, 'khoá khác → hỏi mới');
  await get(r, '?days=7&test=1');
  assert.equal(r.cf.calls.length, 21);
  r.now = T0 + STATS_CACHE_MS - 1;
  await get(r, '?days=7&test=0');
  assert.equal(r.cf.calls.length, 21, 'chưa đủ 10 phút');
  r.now = T0 + STATS_CACHE_MS;
  const c = await get(r, '?days=7&test=0');
  assert.equal(r.cf.calls.length, 28, 'đủ 10 phút → hỏi lại');
  assert.equal(c.body.generatedAt, T0 + STATS_CACHE_MS);
});

test('GET /admin/api/stats: Cloudflare lỗi → 502 statsQuery có message, và KHÔNG nhớ lỗi (lần sau hỏi lại)', async () => {
  const r = await rig({ cf: fakeCf({ status: 403 }) });
  const res = await get(r, '?days=7&test=0');
  assert.equal(res.status, 502);
  assert.equal(res.body.error, 'statsQuery');
  assert.match(res.body.message, /403/);
  assert.match(res.body.message, /token sai/);
  const before = r.cf.calls.length;
  r.cf = fakeCf();
  const ok = await get(r, '?days=7&test=0');
  assert.equal(ok.status, 200);
  assert.ok(before >= 1 && r.cf.calls.length === 7);
});

test('GET /admin/api/stats: vạch đổi cấu hình = ngày VN của các khoá history:* trong khoảng; khoá ngoài khoảng / lạ bị bỏ', async () => {
  const kv = new FakeConfigKv();
  const d = daysList(T0, 7);
  const msOf = (day: string, hour = 10): number => Date.parse(`${day}T${String(hour).padStart(2, '0')}:00:00+07:00`);
  const k = (sec: string, ms: number) => `${HISTORY_PREFIX}${sec}:${String(ms).padStart(13, '0')}`;
  kv.data.set(k('shop', msOf(d[2])), '{}');
  kv.data.set(k('gacha', msOf(d[2], 23)), '{}');      // cùng ngày → một vạch
  kv.data.set(k('quests', msOf(d[5], 0)), '{}');      // 00:00 giờ VN vẫn là ngày d[5]
  kv.data.set(k('shop', msOf(daysList(T0, 30)[0])), '{}');   // ngoài khoảng 7 ngày
  kv.data.set('history:shop:abc', '{}');
  kv.data.set('config', '{}');
  assert.deepEqual(await configChangeDays(kv, d), [d[2], d[5]]);
  const r = await rig({ kv });
  const res = await get(r, '?days=7&test=0');
  assert.deepEqual(res.body.changes, [d[2], d[5]]);
  const res30 = await get(r, '?days=30&test=0');
  assert.deepEqual(res30.body.changes, [daysList(T0, 30)[0], d[2], d[5]]);
});

test('configChangeDays: đọc hết các trang list của KV', async () => {
  const kv = new FakeConfigKv();
  kv.pageSize = 2;
  const d = daysList(T0, 7);
  for (let i = 0; i < 7; i++) kv.data.set(`${HISTORY_PREFIX}shop:${String(Date.parse(`${d[i]}T12:00:00+07:00`)).padStart(13, '0')}`, '{}');
  assert.deepEqual(await configChangeDays(kv, d), d);
});

test('GET /admin/api/stats: POST / PUT → 405 (khi có X-Admin) — chỉ đọc', async () => {
  const r = await rig();
  const res = await get(r, '?days=7&test=0', { method: 'POST', admin: true });
  assert.equal(res.status, 405);
});
