// Hồ sơ người chơi lưu hộ trên máy chủ (user chốt 01/12/2026, mức "Lưu hộ"): máy tự tính Quýt / Ngọc / đồ như cũ, máy chủ
// chỉ cất bản sao theo tài khoản (PlayerDO) để đổi máy / cài lại vẫn còn. Máy chủ KIỂM MỨC 1: từ chối bản có điều vô lý
// (số âm hoặc quá lớn, đồ không có trong game, trang bị đồ chưa có, màn không tồn tại, sai dạng, quá lớn). KHÔNG đối chiếu
// lý do cộng / trừ (mức 2 — user không làm), nên sửa số Ngọc trong giới hạn vẫn lọt.
//
// Dạng hồ sơ do Unity ghi (Assets/Scripts/Tutorial/PlayerProfile.Cloud.cs) — đổi một bên phải đổi bên kia.
// Danh sách đồ / tính năng / số màn / gói Nạp: profileCatalog.json, do Unity xuất (Coinpybara ▸ Công cụ lẻ ▸ Xuất danh sách
// đồ cho máy chủ; lưu ShopCatalog.asset hoặc một màn Hướng dẫn là tự xuất). Thêm đồ mới mà chưa deploy thì máy chủ từ chối
// hồ sơ có món đó.
import catalogData from './profileCatalog.json';
import { MONEY_MAX, RECENT_RANKS_MAX } from './economy/state';

// Dùng chung giới hạn với khối state mới (một chỗ định nghĩa) — file này bỏ ở Đợt 7 dự án máy chủ giữ dữ liệu.
export { MONEY_MAX, RECENT_RANKS_MAX };

export interface ProfileCatalog {
  items: { id: string; slot: string | null; default: boolean }[];
  features: string[];
  levels: number;
  topUps: string[];
}

export const PROFILE_CATALOG: ProfileCatalog = catalogData as ProfileCatalog;

/** Thân PUT /v1/profile tối đa (ký tự JSON). Hồ sơ thật cỡ vài KB; lịch sử quay tối đa 100 dòng. */
export const PROFILE_MAX_CHARS = 64 * 1024;
export const EQUIP_SLOTS = ['Character', 'Dice', 'CardBack', 'CardFace', 'Outfit'] as const;
export const QUEST_FIELDS = ['day', 'daily', 'total', 'chests', 'dailyCounted', 'claimed', 'migrated'] as const;
export const ACH_FIELDS = ['tiers', 'recent', 'coinsMax', 'streak', 'streakBest', 'lastDay', 'fullset'] as const;

const TEXT_FIELD_MAX = 4096;
const HISTORY_MAX = 16 * 1024;
const MAIL_MAX = 32 * 1024;
const MAIL_ITEMS_MAX = 200;
const DAY = /^\d{4}-\d{2}-\d{2}$/;

/** Hồ sơ đã qua kiểm — máy chủ cất nguyên như máy gửi. */
export type Profile = Record<string, unknown>;

type Obj = Record<string, unknown>;

const isObj = (v: unknown): v is Obj => typeof v === 'object' && v !== null && !Array.isArray(v);
const isInt = (v: unknown, min: number, max: number): v is number =>
  typeof v === 'number' && Number.isInteger(v) && v >= min && v <= max;
const isText = (v: unknown, max: number): v is string => typeof v === 'string' && v.length <= max;
const isDayOrEmpty = (v: unknown) => v === '' || (typeof v === 'string' && DAY.test(v));

function onlyKeys(o: Obj, allowed: readonly string[]): string | null {
  for (const k of Object.keys(o)) if (!allowed.includes(k)) return k;
  return null;
}

function stringSet(v: unknown, max: number, valid: (s: string) => boolean): string[] | null {
  if (!Array.isArray(v) || v.length > max) return null;
  const seen = new Set<string>();
  for (const s of v) {
    if (typeof s !== 'string' || !valid(s) || seen.has(s)) return null;
    seen.add(s);
  }
  return [...seen];
}

const TOP_KEYS = [
  'quyt', 'ngoc', 'items', 'unseen', 'features', 'completed', 'losses', 'equipped', 'daily', 'offerStart', 'gacha',
  'topUps', 'quest', 'ach', 'recentRanks', 'mail',
] as const;

/**
 * Kiểm hồ sơ máy gửi lên. Hợp lệ → null; không → lý do ngắn (ghi log + trả cho máy để máy ghi log).
 * Mọi trường bắt buộc có mặt (máy luôn gửi đủ) — thiếu trường cũng là sai dạng.
 */
export function profileProblem(p: unknown, cat: ProfileCatalog = PROFILE_CATALOG): string | null {
  if (!isObj(p)) return 'notObject';
  const extra = onlyKeys(p, TOP_KEYS);
  if (extra != null) return `unknownField:${extra}`;
  for (const k of TOP_KEYS) if (!(k in p)) return `missing:${k}`;

  if (!isInt(p.quyt, 0, MONEY_MAX)) return 'quyt';
  if (!isInt(p.ngoc, 0, MONEY_MAX)) return 'ngoc';

  const byId = new Map(cat.items.map(i => [i.id, i]));
  const items = stringSet(p.items, cat.items.length, s => byId.has(s));
  if (items == null) return 'items';
  const owned = new Set(items);
  if (stringSet(p.unseen, cat.items.length, s => owned.has(s)) == null) return 'unseen';
  if (stringSet(p.features, cat.features.length, s => cat.features.includes(s)) == null) return 'features';

  const completed = p.completed;
  if (!Array.isArray(completed) || completed.length > cat.levels) return 'completed';
  if (new Set(completed).size !== completed.length || !completed.every(n => isInt(n, 1, cat.levels))) return 'completed';

  if (!isObj(p.losses)) return 'losses';
  for (const [k, v] of Object.entries(p.losses)) {
    if (!/^\d+$/.test(k) || !isInt(Number(k), 1, cat.levels) || !isInt(v, 1, 100_000)) return 'losses';
  }

  if (!isObj(p.equipped) || onlyKeys(p.equipped, EQUIP_SLOTS) != null) return 'equipped';
  for (const [slot, id] of Object.entries(p.equipped)) {
    const item = typeof id === 'string' ? byId.get(id) : undefined;
    if (item == null || item.slot !== slot || !(item.default || owned.has(item.id))) return `equipped:${slot}`;
  }

  const d = p.daily;
  if (!isObj(d) || onlyKeys(d, ['count', 'last']) != null || !isInt(d.count, 0, 7) || !isDayOrEmpty(d.last)) return 'daily';
  if (!isDayOrEmpty(p.offerStart)) return 'offerStart';

  const g = p.gacha;
  if (!isObj(g) || onlyKeys(g, ['pity', 'spins', 'history']) != null) return 'gacha';
  if (!isInt(g.pity, 0, 100_000) || !isInt(g.spins, 0, 10_000_000) || !isText(g.history, HISTORY_MAX)) return 'gacha';

  if (stringSet(p.topUps, cat.topUps.length, s => cat.topUps.includes(s)) == null) return 'topUps';

  for (const [name, fields] of [['quest', QUEST_FIELDS], ['ach', ACH_FIELDS]] as const) {
    const o = p[name];
    if (!isObj(o) || onlyKeys(o, fields) != null) return name;
    if (!Object.values(o).every(v => isText(v, TEXT_FIELD_MAX))) return name;
  }

  const r = p.recentRanks;
  if (!Array.isArray(r) || r.length > RECENT_RANKS_MAX || !r.every(n => isInt(n, 1, 4))) return 'recentRanks';

  const m = p.mail;
  if (!isObj(m) || onlyKeys(m, ['items', 'giftSent']) != null || typeof m.giftSent !== 'boolean') return 'mail';
  if (!isText(m.items, MAIL_MAX)) return 'mail';
  if (m.items !== '') {
    let parsed: unknown;
    try { parsed = JSON.parse(m.items); } catch { return 'mail'; }
    if (!isObj(parsed) || !Array.isArray(parsed.items) || parsed.items.length > MAIL_ITEMS_MAX) return 'mail';
    for (const x of parsed.items) if (!isObj(x) || !isInt(x.ngoc ?? 0, 0, MONEY_MAX)) return 'mail';
  }
  return null;
}

/** Thân PUT /v1/profile: { baseRev, profile }. Sai dạng → lý do. */
export function parseProfilePut(text: string): { baseRev: number; profile: Profile } | string {
  if (text.length > PROFILE_MAX_CHARS) return 'tooBig';
  let body: unknown;
  try { body = JSON.parse(text); } catch { return 'notJson'; }
  if (!isObj(body) || !isInt(body.baseRev, 0, Number.MAX_SAFE_INTEGER)) return 'baseRev';
  const why = profileProblem(body.profile);
  if (why != null) return why;
  return { baseRev: body.baseRev, profile: body.profile as Profile };
}

/** Hồ sơ đang cất: rev tăng 1 mỗi lần ghi; rev 0 = chưa có gì. */
export interface StoredProfile {
  rev: number;
  profile: Profile | null;
}

export type PutResult = { ok: true; rev: number } | { ok: false; current: StoredProfile };

/**
 * Ghi hồ sơ nếu máy gửi dựa trên đúng bản đang cất (baseRev === rev); không thì trả bản đang cất — máy khác (cùng tài
 * khoản) đã ghi trước, máy này tải bản đó về rồi chơi tiếp.
 */
export function applyPut(current: StoredProfile, baseRev: number, profile: Profile): { result: PutResult; next: StoredProfile | null } {
  if (baseRev !== current.rev) return { result: { ok: false, current }, next: null };
  const next = { rev: current.rev + 1, profile };
  return { result: { ok: true, rev: next.rev }, next };
}
