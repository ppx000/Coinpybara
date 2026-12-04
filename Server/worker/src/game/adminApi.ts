// Trang quản trị + API chỉnh cấu hình (Docs/KeHoach_CauHinhMayChu.md Phụ lục D). Đứng TRƯỚC chốt bảo trì / phiên bản (chỉnh được cả lúc đang bảo trì).
// Chưa đặt secret ADMIN_PASSWORD → mọi đường /admin trả 404 như không có.
//
//   GET  /admin                        trang HTML (src/admin/page.ts)
//   POST /admin/api/login { password } → { ok } + cookie cpb_admin (12 giờ). Sai → 401 { error:'wrongPassword' }; bị khoá → 429 { error:'locked', retryAfterMs }
//   POST /admin/api/logout             → { ok } + xoá cookie
//   GET  /admin/api/config             → { version, sections: { <mục>: { base, live, overridden } }, names, kvError? }
//   PUT  /admin/api/config/<mục>       { baseVersion, value } (value null = về gốc) → như GET. 400 { errors } | 409 { error:'conflict', version }
//   GET  /admin/api/history/<mục>      → [{ savedAt, value }] mới → cũ (tối đa 30). Khôi phục = PUT với value của bản cũ
//   GET  /admin/api/testers            → { ids: string[] }  danh sách Người thử (Docs/KeHoach_ThongKe.md Đợt 6): ID người chơi (1234-5678) hoặc UID, số liệu của họ
//                                        mang nhãn THỬ. Lưu ở KV khoá `testers` = { ids, savedAt }
//   PUT  /admin/api/testers            { ids: string[] } → { ids }  chuẩn hoá (normalizeTesterId), bỏ dòng trống + trùng, tối đa TESTERS_MAX; không phải mảng chuỗi → 400
//   GET  /admin/api/stats?days=7|30&test=0|1   → báo cáo thống kê (src/game/statsReport.ts StatsReport). days / test sai → 400; chưa đặt CF_API_TOKEN / CF_ACCOUNT_ID →
//                                        503 { error:'notConfigured' }; Cloudflare hỏi lỗi → 502 { error:'statsQuery', message }. Nhớ 10 phút mỗi (days, test).
// Mọi POST / PUT phải có header X-Admin: 1 (chặn gửi chéo trang). Cookie: cpb_admin=<hết hạn ms>.<HMAC-SHA256>, HttpOnly, Secure, SameSite=Strict,
// Path=/admin; khoá HMAC suy từ mật khẩu nên đổi mật khẩu là mọi phiên mất. Không băm mật khẩu kiểu chậm (CPU 10 ms của gói Free): so SHA-256 thời gian hằng.
import { ADMIN_HTML } from '../admin/page';
import { GuardCheck } from './adminGuard';
import { vnDay } from './economy/clock';
import { economyConfig } from './economy/config';
import { CONFIG_KEY, GOOD_KEY, KvLike, Resolved, primeLiveConfig, resolveStored } from './economy/liveConfig';
import { SECTION_NAMES, SectionName, Sections, applySections, extractSection, isSectionName } from './economy/overrides';
import { sameSecret } from './feedback';
import { StatsDeps, loadStats, parseStatsParams, statsConfigured, StatsQueryError } from './statsQuery';
import { TESTERS_KEY, TESTERS_MAX, normalizeTesterId, parseTesters, primeTesters } from './stats';

export const COOKIE_NAME = 'cpb_admin';
export const SESSION_MS = 12 * 3_600_000;
export const HISTORY_KEEP = 30;
export const HISTORY_PREFIX = 'history:';
const LOGIN_BODY_MAX = 4 * 1024;
const PUT_BODY_MAX = 128 * 1024;

export interface AdminDeps {
  /** Secret ADMIN_PASSWORD. */
  password: string | undefined;
  kv: KvLike | undefined;
  /** AdminGuardDO (hoặc bản giả khi test). */
  guard: { check(ip: string, now: number): Promise<GuardCheck>; fail(ip: string, now: number): Promise<void> };
  /** CF-Connecting-IP của yêu cầu. */
  ip: string;
  now: number;
  /** Thống kê (Đợt 7): khoá API Cloudflare (secret CF_API_TOKEN) + mã tài khoản (biến CF_ACCOUNT_ID); test đưa thêm fetch giả. */
  stats?: { token?: string; accountId?: string; fetch?: StatsDeps['fetch'] };
}

const NO_STORE = { 'cache-control': 'no-store' };
const json = (body: unknown, status = 200, extra: Record<string, string> = {}): Response =>
  new Response(JSON.stringify(body), { status, headers: { 'content-type': 'application/json; charset=utf-8', ...NO_STORE, ...extra } });

// ----- cookie phiên -----

const enc = new TextEncoder();
const b64url = (buf: ArrayBuffer): string => {
  let s = '';
  for (const b of new Uint8Array(buf)) s += String.fromCharCode(b);
  return btoa(s).replace(/\+/g, '-').replace(/\//g, '_').replace(/=+$/, '');
};
const fromB64url = (s: string): Uint8Array<ArrayBuffer> | null => {
  if (!/^[A-Za-z0-9_-]+$/.test(s)) return null;
  const bin = atob(s.replace(/-/g, '+').replace(/_/g, '/'));
  const out = new Uint8Array(bin.length);
  for (let i = 0; i < bin.length; i++) out[i] = bin.charCodeAt(i);
  return out;
};

/** Khoá HMAC suy từ mật khẩu: SHA-256 của một chuỗi cố định + mật khẩu. Đổi mật khẩu → khoá khác → mọi cookie cũ hỏng. */
async function sessionKey(password: string): Promise<Awaited<ReturnType<typeof crypto.subtle.importKey>>> {
  const raw = await crypto.subtle.digest('SHA-256', enc.encode(`coinpybara-admin-session|${password}`));
  return crypto.subtle.importKey('raw', raw, { name: 'HMAC', hash: 'SHA-256' }, false, ['sign', 'verify']);
}

/** Giá trị cookie phiên hết hạn lúc `expiresAt` (ms). */
export async function makeSession(password: string, expiresAt: number): Promise<string> {
  const sig = await crypto.subtle.sign('HMAC', await sessionKey(password), enc.encode(String(expiresAt)));
  return `${expiresAt}.${b64url(sig)}`;
}

/** Cookie phiên còn hạn + chữ ký đúng không. */
export async function sessionValid(password: string, cookie: string | null, now: number): Promise<boolean> {
  const value = cookie == null ? null : cookie.split(';').map(p => p.trim()).find(p => p.startsWith(`${COOKIE_NAME}=`))?.slice(COOKIE_NAME.length + 1);
  if (!value) return false;
  const dot = value.indexOf('.');
  if (dot < 0) return false;
  const expires = value.slice(0, dot);
  if (!/^\d{1,16}$/.test(expires) || Number(expires) <= now) return false;
  const sig = fromB64url(value.slice(dot + 1));
  if (sig == null) return false;
  return crypto.subtle.verify('HMAC', await sessionKey(password), sig, enc.encode(expires));
}

const cookieAttrs = 'HttpOnly; Secure; SameSite=Strict; Path=/admin';

// ----- trạng thái gửi cho trang quản trị -----

/** Tên hiển thị (Unity xuất `name` — chưa có thì không có mục đó, trang hiện mã). */
function names(base = economyConfig()): { items: Record<string, string>; quests: Record<string, string>; achievements: Record<string, string> } {
  const out = { items: {} as Record<string, string>, quests: {} as Record<string, string>, achievements: {} as Record<string, string> };
  for (const i of base.shop.items) if (i.name) out.items[i.id] = i.name;
  for (const q of [...base.quests.daily, ...base.quests.journey]) if (q.name) out.quests[q.id] = q.name;
  for (const a of base.achievementById.values()) if (a.name) out.achievements[a.id] = a.name;
  return out;
}

/** Thân của GET /admin/api/config (và của PUT thành công). */
export function adminState(r: Resolved): unknown {
  const base = economyConfig();
  const sections: Record<string, { base: unknown; live: unknown; overridden: boolean }> = {};
  for (const name of SECTION_NAMES) {
    sections[name] = { base: extractSection(base, name), live: extractSection(r.cfg, name), overridden: Object.prototype.hasOwnProperty.call(r.sections, name) };
  }
  return { version: r.version, sections, names: names(base), ...(r.kvError ? { kvError: r.kvError } : {}) };
}

// ----- lưu -----

const historyKey = (name: SectionName, savedAt: number): string => `${HISTORY_PREFIX}${name}:${String(savedAt).padStart(13, '0')}`;

/** Mọi khoá lịch sử của một mục, cũ → mới (tên khoá có 13 chữ số nên thứ tự chữ = thứ tự thời gian). */
async function historyKeys(kv: KvLike, name: SectionName): Promise<string[]> {
  const keys: string[] = [];
  let cursor: string | undefined;
  for (let page = 0; page < 20; page++) {
    const r = await kv.list({ prefix: `${HISTORY_PREFIX}${name}:`, cursor });
    keys.push(...r.keys.map(k => k.name));
    if (r.list_complete || !r.cursor) break;
    cursor = r.cursor;
  }
  return keys.sort();
}

/**
 * Lưu một mục. value null = về gốc. Kiểm (ghép với các mục khác đang lưu) → 400; baseVersion lệch bản đang lưu → 409; rồi ghi
 * history (giá trị TRƯỚC khi lưu, null = đang dùng gốc) → `config` → `good`, tỉa lịch sử còn HISTORY_KEEP bản, đưa vào nhớ đệm isolate này.
 */
async function saveSection(kv: KvLike, name: SectionName, baseVersion: number, value: unknown, now: number): Promise<Response> {
  const base = economyConfig();
  const cur = await resolveStored(kv, base);
  if (baseVersion !== cur.version) return json({ error: 'conflict', version: cur.version }, 409);

  const sections: Sections = { ...cur.sections };
  const had = Object.prototype.hasOwnProperty.call(sections, name);
  const before = had ? sections[name] : null;
  if (value === null) delete sections[name];
  else sections[name] = value;

  const version = Math.max(now, cur.version + 1);
  const applied = applySections(base, sections, version);
  if (applied.cfg == null) return json({ errors: applied.errors }, 400);

  const stored = JSON.stringify({ version, sections });
  await kv.put(historyKey(name, version), JSON.stringify({ savedAt: version, value: before }));
  await kv.put(CONFIG_KEY, stored);
  await kv.put(GOOD_KEY, stored);
  const keys = await historyKeys(kv, name);
  for (const k of keys.slice(0, Math.max(0, keys.length - HISTORY_KEEP))) await kv.delete(k);

  const resolved: Resolved = { version, sections, kvError: null, cfg: applied.cfg };
  primeLiveConfig(kv, resolved, now);
  return json(adminState(resolved));
}

async function readHistory(kv: KvLike, name: SectionName): Promise<{ savedAt: number; value: unknown }[]> {
  const out: { savedAt: number; value: unknown }[] = [];
  for (const key of (await historyKeys(kv, name)).reverse().slice(0, HISTORY_KEEP)) {
    const text = await kv.get(key);
    if (text == null) continue;
    try {
      const e = JSON.parse(text) as { savedAt: number; value: unknown };
      out.push({ savedAt: e.savedAt, value: e.value ?? null });
    } catch {
      console.error(`[Quản trị] Bản lịch sử ${key} không đọc được — bỏ qua.`);
    }
  }
  return out;
}

/** Các ngày VN (trong `days`) có lưu cấu hình — lấy từ TÊN khoá lịch sử `history:<mục>:<13 chữ số ms>` (không cần đọc giá trị). */
export async function configChangeDays(kv: KvLike, days: readonly string[]): Promise<string[]> {
  const inWindow = new Set(days);
  const found = new Set<string>();
  let cursor: string | undefined;
  for (let page = 0; page < 20; page++) {
    const r = await kv.list({ prefix: HISTORY_PREFIX, cursor });
    for (const k of r.keys) {
      const m = /:(\d{13})$/.exec(k.name);
      if (!m) continue;
      const day = vnDay(Number(m[1]));
      if (inWindow.has(day)) found.add(day);
    }
    if (r.list_complete || !r.cursor) break;
    cursor = r.cursor;
  }
  return [...found].sort();
}

async function bodyText(req: Request, max: number): Promise<string | null> {
  const text = await req.text();
  return text.length > max ? null : text;
}

function parseJson(text: string | null): Record<string, unknown> | null {
  if (text == null) return null;
  try {
    const v = JSON.parse(text);
    return typeof v === 'object' && v !== null && !Array.isArray(v) ? (v as Record<string, unknown>) : null;
  } catch {
    return null;
  }
}

/** Xử lý mọi yêu cầu có đường dẫn /admin hoặc /admin/... (path đã bỏ dấu / cuối). */
export async function handleAdmin(req: Request, path: string, deps: AdminDeps): Promise<Response> {
  const { password, kv, now } = deps;
  if (!password) return json({ error: 'notFound' }, 404);

  if (path === '/admin') {
    if (req.method !== 'GET') return json({ error: 'methodNotAllowed' }, 405);
    return new Response(ADMIN_HTML, {
      headers: { 'content-type': 'text/html; charset=utf-8', ...NO_STORE, 'x-frame-options': 'DENY', 'referrer-policy': 'no-referrer' },
    });
  }
  if (!path.startsWith('/admin/api/')) return json({ error: 'notFound' }, 404);
  const route = path.slice('/admin/api/'.length);

  // Chặn gửi chéo trang: mọi lệnh ghi phải mang header riêng (trình duyệt không tự thêm được khi trang khác gửi).
  if ((req.method === 'POST' || req.method === 'PUT') && req.headers.get('X-Admin') !== '1') return json({ error: 'forbidden' }, 403);

  if (route === 'login') {
    if (req.method !== 'POST') return json({ error: 'methodNotAllowed' }, 405);
    const lock = await deps.guard.check(deps.ip, now);
    if (!lock.ok) return json({ error: 'locked', retryAfterMs: lock.retryAfterMs }, 429, { 'retry-after': String(Math.ceil(lock.retryAfterMs / 1000)) });
    const body = parseJson(await bodyText(req, LOGIN_BODY_MAX));
    if (body == null || typeof body.password !== 'string') return json({ error: 'badRequest' }, 400);
    if (!(await sameSecret(body.password, password))) {
      await deps.guard.fail(deps.ip, now);
      return json({ error: 'wrongPassword' }, 401);
    }
    const cookie = `${COOKIE_NAME}=${await makeSession(password, now + SESSION_MS)}; ${cookieAttrs}; Max-Age=${SESSION_MS / 1000}`;
    return json({ ok: true }, 200, { 'set-cookie': cookie });
  }

  if (route === 'logout') {
    if (req.method !== 'POST') return json({ error: 'methodNotAllowed' }, 405);
    return json({ ok: true }, 200, { 'set-cookie': `${COOKIE_NAME}=; ${cookieAttrs}; Max-Age=0` });
  }

  // Từ đây cần đã đăng nhập.
  if (!(await sessionValid(password, req.headers.get('Cookie'), now))) return json({ error: 'unauthorized' }, 401);
  if (kv == null) return json({ error: 'noKv' }, 503);
  try {
    return await signedInRoutes(req, route, kv, now, deps.stats, new URL(req.url).searchParams);
  } catch (e) {
    // KV lỗi mạng giữa chừng: báo trang quản trị thử lại (lưu dở: history đã ghi thì chỉ thừa một bản cũ, config / good ghi sau cùng).
    console.error(`[Quản trị] ${req.method} /admin/api/${route} lỗi KV — ${(e as Error)?.message ?? e}`);
    return json({ error: 'kvFailed' }, 502);
  }
}

/** Các đường cần đăng nhập + đã có KV. */
async function signedInRoutes(req: Request, route: string, kv: KvLike, now: number, stats: AdminDeps['stats'], query: URLSearchParams): Promise<Response> {
  if (route === 'config') {
    if (req.method !== 'GET') return json({ error: 'methodNotAllowed' }, 405);
    return json(adminState(await resolveStored(kv)));
  }

  const put = /^config\/([a-z]+)$/.exec(route);
  if (put) {
    if (req.method !== 'PUT') return json({ error: 'methodNotAllowed' }, 405);
    if (!isSectionName(put[1])) return json({ error: 'notFound' }, 404);
    const body = parseJson(await bodyText(req, PUT_BODY_MAX));
    if (body == null || !Number.isInteger(body.baseVersion) || (body.baseVersion as number) < 0 || !Object.prototype.hasOwnProperty.call(body, 'value')) {
      return json({ error: 'badRequest' }, 400);
    }
    return saveSection(kv, put[1], body.baseVersion as number, body.value, now);
  }

  if (route === 'stats') {
    if (req.method !== 'GET') return json({ error: 'methodNotAllowed' }, 405);
    const p = parseStatsParams(query);
    if (p == null) return json({ error: 'badRequest' }, 400);
    const d = { token: stats?.token, accountId: stats?.accountId };
    if (!statsConfigured(d)) return json({ error: 'notConfigured' }, 503);
    try {
      return json(await loadStats(p.days, p.test, { ...d, changes: days => configChangeDays(kv, days), now, fetch: stats?.fetch }));
    } catch (e) {
      const message = e instanceof StatsQueryError ? e.message : String((e as Error)?.message ?? e);
      console.error(`[Quản trị] Thống kê lỗi — ${message}`);
      return json({ error: 'statsQuery', message }, 502);
    }
  }

  if (route === 'testers') {
    if (req.method === 'GET') return json({ ids: parseTesters(await kv.get(TESTERS_KEY)) });
    if (req.method !== 'PUT') return json({ error: 'methodNotAllowed' }, 405);
    const body = parseJson(await bodyText(req, PUT_BODY_MAX));
    if (body == null || !Array.isArray(body.ids) || !body.ids.every(x => typeof x === 'string')) return json({ error: 'badRequest' }, 400);
    const ids = [...new Set((body.ids as string[]).map(normalizeTesterId).filter(x => x !== ''))].slice(0, TESTERS_MAX);
    await kv.put(TESTERS_KEY, JSON.stringify({ ids, savedAt: now }));
    primeTesters(kv, ids, now);   // isolate này thấy ngay; isolate khác sau tối đa TESTERS_TTL_MS
    return json({ ids });
  }

  const hist = /^history\/([a-z]+)$/.exec(route);
  if (hist) {
    if (req.method !== 'GET') return json({ error: 'methodNotAllowed' }, 405);
    if (!isSectionName(hist[1])) return json({ error: 'notFound' }, 404);
    return json(await readHistory(kv, hist[1]));
  }

  return json({ error: 'notFound' }, 404);
}
