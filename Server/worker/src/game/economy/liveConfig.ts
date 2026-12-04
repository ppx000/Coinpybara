// Cấu hình ĐANG CHẠY = gốc trong code (economyConfig()) + phần chỉnh lưu ở Cloudflare KV (Docs/KeHoach_CauHinhMayChu.md Đợt 1).
//
// KV `coinpybara-config` (binding CONFIG):
//   `config`  { version, sections } — chỉ mục nào đã chỉnh (overrides.ts); trang quản trị ghi, sửa tay trên trang Cloudflare cũng được.
//   `good`    bản `config` hợp lệ gần nhất (ghi cùng lúc lưu trên trang quản trị).
//   `history:<mục>:<savedAt>` bản cũ của từng mục (adminApi.ts).
// Đọc: `config` hợp lệ → dùng. Sai (sửa tay hỏng) → ghi log, dùng `good`; `good` cũng sai / chưa có → dùng gốc. KV chưa có khoá `config` = gốc.
//
// Gói Cloudflare Free (100.000 lượt đọc KV / ngày, CPU 10 ms): mỗi isolate đọc khoá `config` tối đa 1 lần / LIVE_TTL_MS (biến module), không
// bao giờ GHI KV trên đường đọc. Lỗi mạng KV: giữ bản nhớ đệm nếu có (không thì gốc), thử lại sau ERROR_RETRY_MS.
import { ConfigIssue, Sections, StoredConfig, applySections } from './overrides';
import { EconomyConfig, economyConfig } from './config';

/** Phần tối thiểu của KVNamespace mà code này dùng (KVNamespace khớp sẵn; test dùng Map giả). */
export interface KvLike {
  get(key: string): Promise<string | null>;
  put(key: string, value: string): Promise<void>;
  delete(key: string): Promise<void>;
  list(opts: { prefix: string; cursor?: string }): Promise<{ keys: { name: string }[]; list_complete: boolean; cursor?: string }>;
}

export interface ConfigEnv { CONFIG?: KvLike }

export const CONFIG_KEY = 'config';
export const GOOD_KEY = 'good';
/** Nhớ đệm mỗi isolate bấy lâu rồi mới đọc KV lại (gói Free: 100.000 lượt đọc / ngày). */
export const LIVE_TTL_MS = 60_000;
/** KV lỗi mạng: thử lại sau bấy lâu (thay vì chờ hết LIVE_TTL_MS). */
export const ERROR_RETRY_MS = 10_000;

/** Kết quả đọc KV. */
export interface Resolved {
  /** Phiên bản phần chỉnh đang dùng (ms lúc lưu); 0 = gốc. Trang quản trị so với `baseVersion` khi lưu. */
  version: number;
  /** Các mục đang áp (đã kiểm). */
  sections: Sections;
  /** Khoá `config` trên KV đang sai (máy chủ chạy theo `good` hoặc gốc); null = không sao. */
  kvError: ConfigIssue[] | null;
  cfg: EconomyConfig;
}

const baseResolved = (): Resolved => ({ version: 0, sections: {}, kvError: null, cfg: economyConfig() });

type Parsed = { ok: true; stored: StoredConfig; cfg: EconomyConfig } | { ok: false; errors: ConfigIssue[] };

/** Đọc + kiểm một bản `config` / `good` dạng chữ. Hàm thuần. */
export function parseStored(text: string, base: EconomyConfig = economyConfig()): Parsed {
  let raw: unknown;
  try {
    raw = JSON.parse(text);
  } catch (e) {
    return { ok: false, errors: [{ path: '', message: `Không phải JSON hợp lệ: ${(e as Error).message}` }] };
  }
  if (typeof raw !== 'object' || raw === null || Array.isArray(raw)) return { ok: false, errors: [{ path: '', message: 'Phải là một đối tượng { version, sections }' }] };
  const o = raw as Record<string, unknown>;
  const errors: ConfigIssue[] = [];
  const version = o.version;
  if (typeof version !== 'number' || !Number.isInteger(version) || version < 0) errors.push({ path: 'version', message: 'version phải là số nguyên ≥ 0 (ms lúc lưu)' });
  const sections = o.sections;
  if (typeof sections !== 'object' || sections === null || Array.isArray(sections)) errors.push({ path: 'sections', message: 'sections phải là một đối tượng' });
  if (errors.length > 0) return { ok: false, errors };
  const r = applySections(base, sections as Sections, version as number);
  if (r.cfg == null) return { ok: false, errors: r.errors };
  return { ok: true, stored: { version: version as number, sections: sections as Sections }, cfg: r.cfg };
}

const summary = (errors: ConfigIssue[]): string =>
  errors.slice(0, 5).map(e => `${e.path || '(gốc)'}: ${e.message}`).join(' | ') + (errors.length > 5 ? ` | … (${errors.length} lỗi)` : '');

/**
 * Đọc KV ngay (không nhớ đệm): `config` → `good` → gốc. Ném lỗi nếu KV lỗi mạng (người gọi quyết giữ bản cũ hay báo). Tối đa 2 lượt đọc.
 * Trang quản trị dùng trực tiếp để so `baseVersion` với bản đang lưu thật.
 */
export async function resolveStored(kv: KvLike, base: EconomyConfig = economyConfig()): Promise<Resolved> {
  const text = await kv.get(CONFIG_KEY);
  if (text == null) return { ...baseResolved(), cfg: base };
  const parsed = parseStored(text, base);
  if (parsed.ok) return { version: parsed.stored.version, sections: parsed.stored.sections, kvError: null, cfg: parsed.cfg };

  console.error(`[Cấu hình] Khoá "${CONFIG_KEY}" trên KV sai, máy chủ dùng bản đúng gần nhất: ${summary(parsed.errors)}`);
  const goodText = await kv.get(GOOD_KEY);
  if (goodText != null) {
    const good = parseStored(goodText, base);
    if (good.ok) return { version: good.stored.version, sections: good.stored.sections, kvError: parsed.errors, cfg: good.cfg };
    console.error(`[Cấu hình] Khoá "${GOOD_KEY}" cũng sai (${summary(good.errors)}) — máy chủ dùng cấu hình gốc trong code.`);
  } else {
    console.error(`[Cấu hình] Chưa có khoá "${GOOD_KEY}" — máy chủ dùng cấu hình gốc trong code.`);
  }
  return { ...baseResolved(), cfg: base, kvError: parsed.errors };
}

// ----- nhớ đệm trong isolate -----

interface Cached { kv: KvLike; at: number; resolved: Resolved }
let cache: Cached | null = null;
let inflight: { kv: KvLike; promise: Promise<Resolved> } | null = null;
let warnedNoKv = false;

/** Xoá nhớ đệm (test). */
export function resetLiveConfigCache(): void {
  cache = null;
  inflight = null;
  warnedNoKv = false;
}

/**
 * Trang quản trị vừa lưu xong: đưa kết quả vào nhớ đệm của isolate này ngay (các isolate khác thấy sau tối đa LIVE_TTL_MS + độ trễ lan của KV).
 */
export function primeLiveConfig(kv: KvLike, resolved: Resolved, now: number): void {
  cache = { kv, at: now, resolved };
}

/** Trạng thái cấu hình đang chạy (cấu hình + phiên bản + lỗi KV), đọc KV tối đa 1 lần / LIVE_TTL_MS. Không bao giờ ném lỗi. */
export async function liveState(env: ConfigEnv, now: number = Date.now()): Promise<Resolved> {
  const kv = env.CONFIG;
  if (kv == null) {
    if (!warnedNoKv) {
      warnedNoKv = true;
      console.error('[Cấu hình] Worker chưa gắn KV "CONFIG" (wrangler.jsonc kv_namespaces) — dùng cấu hình gốc trong code, trang quản trị chưa lưu được.');
    }
    return baseResolved();
  }
  if (cache != null && cache.kv === kv && now - cache.at < LIVE_TTL_MS) return cache.resolved;
  if (inflight != null && inflight.kv === kv) return inflight.promise;

  const prev = cache != null && cache.kv === kv ? cache.resolved : null;
  const promise = (async (): Promise<Resolved> => {
    try {
      const resolved = await resolveStored(kv);
      cache = { kv, at: now, resolved };
      return resolved;
    } catch (e) {
      console.error(`[Cấu hình] Không đọc được KV (${(e as Error)?.message ?? e}) — ${prev ? 'giữ bản đang chạy' : 'dùng cấu hình gốc trong code'}, thử lại sau ${ERROR_RETRY_MS / 1000} giây.`);
      const resolved = prev ?? baseResolved();
      cache = { kv, at: now - LIVE_TTL_MS + ERROR_RETRY_MS, resolved };
      return resolved;
    } finally {
      inflight = null;
    }
  })();
  inflight = { kv, promise };
  return promise;
}

/** Cấu hình ĐANG CHẠY cho mọi chỗ chạy thật (lệnh kinh tế, ván, ghép bàn, quà thư, bảo trì, GET /v1/config). */
export async function liveConfig(env: ConfigEnv, now: number = Date.now()): Promise<EconomyConfig> {
  return (await liveState(env, now)).cfg;
}
