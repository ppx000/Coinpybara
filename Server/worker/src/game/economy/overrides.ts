// Phần chỉnh cấu hình trên Cloudflare KV (Docs/KeHoach_CauHinhMayChu.md, Phụ lục A + B): kiểm hợp lệ, ghép lên cấu hình gốc, và rút lại
// dạng "mục" từ một cấu hình (cho trang quản trị hiện số gốc / số đang chạy). Toàn hàm THUẦN — không đọc KV (liveConfig.ts), không đồng hồ.
//
// Khoá `config` trong KV: { version, sections: { shop?, gacha?, quests?, achievements?, rewards?, matchmaking?, pairs?, maintenance? } }.
// Mục vắng = dùng gốc trong code. Mục có mặt phải ĐỦ trường (trang quản trị luôn ghi cả mục); riêng các bảng tra theo mã (shop.items,
// shop.topUps, quests.daily / journey, achievements, rewards.tutorialQuyt) có thể thiếu mã — mã gốc vắng trong mục thì giữ số gốc (món của
// bản app sau). Mã KHÔNG có trong gốc thì là lỗi. Lỗi trả về dạng [{ path, message }] — message tiếng Việt, path theo dạng mục
// (vd "shop.items.dice_bac_ha.price"). `historyMax` của Rung Cây, luật Hướng dẫn, loại nhiệm vụ... không chỉnh được — nằm trong code.
import { dayNumber } from './clock';
import { EconomyConfig, GiftConfig, MailText, QuestDef, assembleConfig } from './config';
import { MONEY_MAX } from './state';

export const SECTION_NAMES = ['shop', 'gacha', 'quests', 'achievements', 'rewards', 'matchmaking', 'pairs', 'maintenance'] as const;
export type SectionName = (typeof SECTION_NAMES)[number];
export const isSectionName = (v: string): v is SectionName => (SECTION_NAMES as readonly string[]).includes(v);

export interface ConfigIssue { path: string; message: string }

/** Các mục đang lưu (giá trị chưa kiểm khi vừa đọc từ KV; đã kiểm khi nằm trong kết quả của `applySections`). */
export type Sections = Partial<Record<SectionName, unknown>>;

/** Khoá `config` trong KV. */
export interface StoredConfig { version: number; sections: Sections }

// ----- hình dạng từng mục (Phụ lục B) -----

export interface ShopSection {
  items: Record<string, { price: number; hidden: boolean }>;
  offers: { ids: string[]; start: string; periodDays: number };
  dailyQuyt: number[];
  topUps: Record<string, { ngoc: number; firstTimeDouble: boolean }>;
}
export interface GachaSection {
  start: string; days: number; costOne: number; costTen: number;
  limited: { id: string; weight: number };
  common: { ids: string[]; weight: number };
  quyt: { amount: number; weight: number }[];
  pity: number; duplicateQuyt: number; limitedOwnedQuyt: number;
}
export interface QuestsSection {
  dailyPointsMax: number;
  chests: { points: number; ngoc: number }[];
  daily: Record<string, { target: number; reward: number }>;
  journey: Record<string, { target: number; reward: number }>;
}
export type AchievementsSection = Record<string, { targets: number[]; rewards: number[] }>;
export interface RewardsSection { tutorialQuyt: Record<string, number>; gift: GiftConfig }
export interface MatchmakingSection { botAfterSeconds: number }
/** Cặp bảo vật (HANDOFF_Coinpybara_XungKhacCongHuong): xu Cộng hưởng nhận / Xung khắc mất. */
export interface PairsSection { resonanceCoins: number; conflictCoins: number }
export interface MaintenanceSection { until: string; minAppVersion: string }

export const BOT_AFTER_MIN_SECONDS = 5;
/** Trần số xu một lần kích hoạt cặp (ván bắt đầu 0 xu, lương 2 xu mỗi vòng). */
export const PAIR_COINS_MAX = 20;
export const BOT_AFTER_MAX_SECONDS = 300;
/** Số bản app dạng số chấm ("0.2.0"); rỗng = không bắt cập nhật. */
export const APP_VERSION_PATTERN = /^\d+(\.\d+){0,3}$/;

// ----- đồ nghề kiểm -----

type Obj = Record<string, unknown>;
const isObj = (v: unknown): v is Obj => typeof v === 'object' && v !== null && !Array.isArray(v);
const has = (o: object, k: string): boolean => Object.prototype.hasOwnProperty.call(o, k);

class Sink {
  readonly issues: ConfigIssue[] = [];
  add(path: string, message: string): false {
    this.issues.push({ path, message });
    return false;
  }
  /** Chạy `f`, trả true nếu `f` không thêm lỗi nào. */
  clean(f: () => void): boolean {
    const before = this.issues.length;
    f();
    return this.issues.length === before;
  }
}

function int(s: Sink, path: string, v: unknown, min: number, max: number, label: string): v is number {
  if (typeof v === 'number' && Number.isInteger(v) && v >= min && v <= max) return true;
  return s.add(path, `${label} phải là số nguyên từ ${min} đến ${max}`);
}
function weight(s: Sink, path: string, v: unknown, label: string): v is number {
  if (typeof v === 'number' && Number.isFinite(v) && v >= 0 && v <= 1_000_000) return true;
  return s.add(path, `${label} phải là số từ 0 đến 1000000`);
}
function bool(s: Sink, path: string, v: unknown, label: string): v is boolean {
  if (typeof v === 'boolean') return true;
  return s.add(path, `${label} phải là true / false`);
}
/** Ngày yyyy-MM-dd CÓ THẬT (30/02 không qua: Date.parse của V8 dễ dãi nên đối chiếu lại bằng cách in ngược). */
function realDay(v: string): boolean {
  const n = dayNumber(v);
  return !Number.isNaN(n) && new Date(n * 86_400_000).toISOString().slice(0, 10) === v;
}
function day(s: Sink, path: string, v: unknown, label: string): v is string {
  if (typeof v === 'string' && realDay(v)) return true;
  return s.add(path, `${label} phải đúng dạng yyyy-MM-dd (ngày có thật)`);
}
function object(s: Sink, path: string, v: unknown, label: string): v is Obj {
  if (isObj(v)) return true;
  return s.add(path, `${label} phải là một đối tượng (object)`);
}
function array(s: Sink, path: string, v: unknown, label: string): v is unknown[] {
  if (Array.isArray(v)) return true;
  return s.add(path, `${label} phải là một danh sách (mảng)`);
}
/** Object đủ đúng các trường `keys` (thiếu / thừa đều là lỗi). */
function exact(s: Sink, path: string, v: unknown, keys: readonly string[], label: string): v is Obj {
  if (!object(s, path, v, label)) return false;
  let ok = true;
  for (const k of keys) if (!has(v, k)) ok = s.add(`${path}.${k}`, `Thiếu trường "${k}"`);
  for (const k of Object.keys(v)) if (!keys.includes(k)) ok = s.add(`${path}.${k}`, `Trường "${k}" không có trong ${label}`);
  return ok;
}
/** Bảng tra theo mã: mọi khoá phải có trong `known`. */
function table(s: Sink, path: string, v: unknown, known: ReadonlySet<string>, label: string, what: string): v is Obj {
  if (!object(s, path, v, label)) return false;
  let ok = true;
  for (const k of Object.keys(v)) if (!known.has(k)) ok = s.add(`${path}.${k}`, `${what} "${k}" không có trong game`);
  return ok;
}
function sameLength(s: Sink, path: string, v: unknown[], n: number, label: string): boolean {
  return v.length === n || s.add(path, `${label} phải có đúng ${n} phần tử`);
}

// ============================================================
//  Kiểm từng mục. Mỗi hàm trả true khi KHÔNG thêm lỗi nào.
// ============================================================

function checkShop(s: Sink, v: unknown, base: EconomyConfig): v is ShopSection {
  return s.clean(() => {
    if (!exact(s, 'shop', v, ['items', 'offers', 'dailyQuyt', 'topUps'], 'mục shop')) return;
    const baseItems = new Map(base.shop.items.map(i => [i.id, i]));
    // Giá + cờ ẩn đang hiệu lực của từng món (món vắng trong mục giữ số gốc) — ưu đãi kiểm theo đây.
    const price = new Map(base.shop.items.map(i => [i.id, i.price]));
    const hidden = new Map(base.shop.items.map(i => [i.id, i.hidden]));

    if (table(s, 'shop.items', v.items, new Set(baseItems.keys()), 'shop.items', 'Món')) {
      for (const [id, raw] of Object.entries(v.items)) {
        const p = `shop.items.${id}`;
        if (!exact(s, p, raw, ['price', 'hidden'], 'món')) continue;
        if (int(s, `${p}.price`, raw.price, 0, MONEY_MAX, 'Giá')) price.set(id, raw.price);
        if (bool(s, `${p}.hidden`, raw.hidden, 'Ẩn')) hidden.set(id, raw.hidden);
      }
    }

    if (exact(s, 'shop.offers', v.offers, ['ids', 'start', 'periodDays'], 'ưu đãi')) {
      day(s, 'shop.offers.start', v.offers.start, 'Ngày bắt đầu');
      int(s, 'shop.offers.periodDays', v.offers.periodDays, 1, 3650, 'Chu kỳ (ngày)');
      if (array(s, 'shop.offers.ids', v.offers.ids, 'Danh sách món ưu đãi')) {
        const seen = new Set<string>();
        v.offers.ids.forEach((id, i) => {
          const p = `shop.offers.ids[${i}]`;
          if (typeof id !== 'string' || !baseItems.has(id)) { s.add(p, `Món "${String(id)}" không có trong game`); return; }
          if (seen.has(id)) { s.add(p, `Món "${id}" bị chọn hai lần`); return; }
          seen.add(id);
          const it = baseItems.get(id)!;
          if (it.locked || (price.get(id) ?? 0) <= 0) s.add(p, `Món "${id}" không bán bằng Quýt được (giá 0 hoặc bị khoá) nên không thể làm ưu đãi`);
          else if (hidden.get(id)) s.add(p, `Món "${id}" đang ẩn nên không thể làm ưu đãi`);
        });
      }
    }

    if (array(s, 'shop.dailyQuyt', v.dailyQuyt, 'Quà 7 ngày') && sameLength(s, 'shop.dailyQuyt', v.dailyQuyt, base.shop.dailyQuyt.length, 'Quà 7 ngày')) {
      v.dailyQuyt.forEach((q, i) => int(s, `shop.dailyQuyt[${i}]`, q, 0, MONEY_MAX, `Quýt ngày ${i + 1}`));
    }

    if (table(s, 'shop.topUps', v.topUps, new Set(base.shop.topUps.map(t => t.id)), 'shop.topUps', 'Gói nạp')) {
      for (const [id, raw] of Object.entries(v.topUps)) {
        const p = `shop.topUps.${id}`;
        if (!exact(s, p, raw, ['ngoc', 'firstTimeDouble'], 'gói nạp')) continue;
        // Gấp đôi lần đầu còn phải vừa trần Ngọc.
        int(s, `${p}.ngoc`, raw.ngoc, 1, MONEY_MAX / 2, 'Số Ngọc');
        bool(s, `${p}.firstTimeDouble`, raw.firstTimeDouble, 'Gấp đôi lần đầu');
      }
    }
  });
}

function checkGacha(s: Sink, v: unknown, base: EconomyConfig): v is GachaSection {
  return s.clean(() => {
    const keys = ['start', 'days', 'costOne', 'costTen', 'limited', 'common', 'quyt', 'pity', 'duplicateQuyt', 'limitedOwnedQuyt'];
    if (!exact(s, 'gacha', v, keys, 'mục gacha')) return;
    day(s, 'gacha.start', v.start, 'Ngày mở');
    int(s, 'gacha.days', v.days, 0, 3650, 'Số ngày mở');
    int(s, 'gacha.costOne', v.costOne, 1, MONEY_MAX, 'Giá 1 lượt');
    int(s, 'gacha.costTen', v.costTen, 1, MONEY_MAX, 'Giá 10 lượt');
    int(s, 'gacha.pity', v.pity, 1, 1_000_000, 'Số lượt bảo hiểm');
    int(s, 'gacha.duplicateQuyt', v.duplicateQuyt, 0, MONEY_MAX, 'Quýt quy đổi nhân vật trùng');
    int(s, 'gacha.limitedOwnedQuyt', v.limitedOwnedQuyt, 0, MONEY_MAX, 'Quýt quy đổi nhân vật giới hạn trùng');

    let total = 0;
    if (exact(s, 'gacha.limited', v.limited, ['id', 'weight'], 'món giới hạn')) {
      if (typeof v.limited.id !== 'string' || !base.itemById.has(v.limited.id)) s.add('gacha.limited.id', `Món "${String(v.limited.id)}" không có trong game`);
      if (weight(s, 'gacha.limited.weight', v.limited.weight, 'Trọng số món giới hạn')) total += v.limited.weight;
    }
    if (exact(s, 'gacha.common', v.common, ['ids', 'weight'], 'nhóm món thường')) {
      if (weight(s, 'gacha.common.weight', v.common.weight, 'Trọng số món thường')) total += v.common.weight;
      if (array(s, 'gacha.common.ids', v.common.ids, 'Danh sách món thường')) {
        if (v.common.ids.length === 0) s.add('gacha.common.ids', 'Phải có ít nhất một món thường');
        const seen = new Set<string>();
        v.common.ids.forEach((id, i) => {
          const p = `gacha.common.ids[${i}]`;
          if (typeof id !== 'string' || !base.itemById.has(id)) s.add(p, `Món "${String(id)}" không có trong game`);
          else if (seen.has(id)) s.add(p, `Món "${id}" bị chọn hai lần`);
          else seen.add(id);
        });
      }
    }
    if (array(s, 'gacha.quyt', v.quyt, 'Các mức Quýt')) {
      v.quyt.forEach((t, i) => {
        const p = `gacha.quyt[${i}]`;
        if (!exact(s, p, t, ['amount', 'weight'], 'mức Quýt')) return;
        int(s, `${p}.amount`, t.amount, 1, MONEY_MAX, 'Số Quýt');
        if (weight(s, `${p}.weight`, t.weight, 'Trọng số')) total += t.weight;
      });
    }
    if (s.issues.length === 0 && total <= 0) s.add('gacha', 'Tổng trọng số phải lớn hơn 0');
  });
}

function checkQuests(s: Sink, v: unknown, base: EconomyConfig): v is QuestsSection {
  return s.clean(() => {
    if (!exact(s, 'quests', v, ['dailyPointsMax', 'chests', 'daily', 'journey'], 'mục quests')) return;
    const max = int(s, 'quests.dailyPointsMax', v.dailyPointsMax, 1, 1_000_000, 'Điểm tối đa mỗi ngày') ? v.dailyPointsMax : Infinity;
    if (array(s, 'quests.chests', v.chests, 'Rương điểm') && sameLength(s, 'quests.chests', v.chests, base.quests.chests.length, 'Rương điểm')) {
      let prev = 0;
      v.chests.forEach((c, i) => {
        const p = `quests.chests[${i}]`;
        if (!exact(s, p, c, ['points', 'ngoc'], 'rương')) return;
        if (int(s, `${p}.points`, c.points, 1, 1_000_000, 'Điểm của rương')) {
          if (c.points <= prev) s.add(`${p}.points`, 'Điểm các rương phải tăng dần');
          else if (c.points > max) s.add(`${p}.points`, 'Điểm của rương không được vượt điểm tối đa mỗi ngày');
          prev = c.points;
        }
        int(s, `${p}.ngoc`, c.ngoc, 0, MONEY_MAX, 'Ngọc của rương');
      });
    }
    const group = (key: 'daily' | 'journey', defs: QuestDef[], label: string): void => {
      if (!table(s, `quests.${key}`, v[key], new Set(defs.map(d => d.id)), `quests.${key}`, `Nhiệm vụ ${label}`)) return;
      for (const [id, raw] of Object.entries(v[key] as Obj)) {
        const p = `quests.${key}.${id}`;
        if (!exact(s, p, raw, ['target', 'reward'], 'nhiệm vụ')) continue;
        int(s, `${p}.target`, raw.target, 1, 1_000_000_000, 'Mốc');
        int(s, `${p}.reward`, raw.reward, 0, MONEY_MAX, 'Thưởng');
      }
    };
    group('daily', base.quests.daily, 'Hằng ngày');
    group('journey', base.quests.journey, 'Hành trình');
  });
}

function checkAchievements(s: Sink, v: unknown, base: EconomyConfig): v is AchievementsSection {
  return s.clean(() => {
    if (!table(s, 'achievements', v, new Set(base.achievementById.keys()), 'mục achievements', 'Thành tựu')) return;
    for (const [id, raw] of Object.entries(v)) {
      const p = `achievements.${id}`;
      if (!exact(s, p, raw, ['targets', 'rewards'], 'thành tựu')) continue;
      const n = base.achievementById.get(id)!.targets.length;
      if (array(s, `${p}.targets`, raw.targets, 'Các mốc') && sameLength(s, `${p}.targets`, raw.targets, n, 'Các mốc')) {
        let prev = 0;
        raw.targets.forEach((t, i) => {
          const q = `${p}.targets[${i}]`;
          if (!int(s, q, t, 1, 1_000_000_000, 'Mốc')) return;
          if (t <= prev) s.add(q, 'Các mốc phải tăng dần');
          prev = t;
        });
      }
      if (array(s, `${p}.rewards`, raw.rewards, 'Các phần thưởng') && sameLength(s, `${p}.rewards`, raw.rewards, n, 'Các phần thưởng')) {
        raw.rewards.forEach((r, i) => int(s, `${p}.rewards[${i}]`, r, 0, MONEY_MAX, 'Thưởng'));
      }
    }
  });
}

/** Chữ thư: tiêu đề + các đoạn, chỉ được dùng {cach} và {ngoc} làm chỗ điền. */
function checkMailText(s: Sink, path: string, v: unknown, label: string): v is MailText {
  return s.clean(() => {
    if (!exact(s, path, v, ['subject', 'paragraphs'], label)) return;
    const text = (p: string, t: unknown, what: string, max: number): void => {
      if (typeof t !== 'string' || t.trim() === '') { s.add(p, `${what} không được để trống`); return; }
      if (t.length > max) { s.add(p, `${what} dài tối đa ${max} ký tự`); return; }
      for (const m of t.matchAll(/\{([^{}]*)\}/g)) {
        if (m[1] !== 'cach' && m[1] !== 'ngoc') s.add(p, `Chỗ điền "{${m[1]}}" không hợp lệ — chỉ dùng {cach} và {ngoc}`);
      }
    };
    text(`${path}.subject`, v.subject, 'Tiêu đề', 150);
    if (array(s, `${path}.paragraphs`, v.paragraphs, 'Nội dung')) {
      if (v.paragraphs.length < 1 || v.paragraphs.length > 20) s.add(`${path}.paragraphs`, 'Nội dung phải có từ 1 đến 20 đoạn');
      v.paragraphs.forEach((t, i) => text(`${path}.paragraphs[${i}]`, t, 'Đoạn chữ', 1500));
    }
  });
}

function checkRewards(s: Sink, v: unknown, base: EconomyConfig): v is RewardsSection {
  return s.clean(() => {
    if (!exact(s, 'rewards', v, ['tutorialQuyt', 'gift'], 'mục rewards')) return;
    const levels = new Set(base.tutorial.map(l => String(l.level)));
    if (table(s, 'rewards.tutorialQuyt', v.tutorialQuyt, levels, 'rewards.tutorialQuyt', 'Màn Hướng dẫn')) {
      for (const [lv, q] of Object.entries(v.tutorialQuyt)) int(s, `rewards.tutorialQuyt.${lv}`, q, 0, MONEY_MAX, `Quýt thắng màn ${lv}`);
    }
    if (exact(s, 'rewards.gift', v.gift, ['ngoc', 'welcome', 'link'], 'quà thư')) {
      int(s, 'rewards.gift.ngoc', v.gift.ngoc, 0, MONEY_MAX, 'Ngọc của thư quà');
      checkMailText(s, 'rewards.gift.welcome', v.gift.welcome, 'thư chào mừng');
      checkMailText(s, 'rewards.gift.link', v.gift.link, 'thư liên kết');
    }
  });
}

function checkMatchmaking(s: Sink, v: unknown): v is MatchmakingSection {
  return s.clean(() => {
    if (!exact(s, 'matchmaking', v, ['botAfterSeconds'], 'mục matchmaking')) return;
    int(s, 'matchmaking.botAfterSeconds', v.botAfterSeconds, BOT_AFTER_MIN_SECONDS, BOT_AFTER_MAX_SECONDS, 'Số giây chờ trước khi thêm máy');
  });
}

function checkPairs(s: Sink, v: unknown): v is PairsSection {
  return s.clean(() => {
    if (!exact(s, 'pairs', v, ['resonanceCoins', 'conflictCoins'], 'mục pairs')) return;
    int(s, 'pairs.resonanceCoins', v.resonanceCoins, 0, PAIR_COINS_MAX, 'Xu Cộng hưởng');
    int(s, 'pairs.conflictCoins', v.conflictCoins, 0, PAIR_COINS_MAX, 'Xu Xung khắc');
  });
}

function checkMaintenance(s: Sink, v: unknown): v is MaintenanceSection {
  return s.clean(() => {
    if (!exact(s, 'maintenance', v, ['until', 'minAppVersion'], 'mục maintenance')) return;
    if (typeof v.until !== 'string' || v.until.length > 200) s.add('maintenance.until', 'Giờ dự kiến xong phải là chữ (để trống = không bảo trì), tối đa 200 ký tự');
    if (typeof v.minAppVersion !== 'string' || (v.minAppVersion !== '' && !APP_VERSION_PATTERN.test(v.minAppVersion))) {
      s.add('maintenance.minAppVersion', 'Bản app thấp nhất phải là số chấm như 0.2.0 (để trống = không bắt cập nhật)');
    }
  });
}

/** Kiểm MỘT mục so với cấu hình gốc `base`. Hợp lệ → mảng rỗng. */
export function validateSection(name: SectionName, value: unknown, base: EconomyConfig): ConfigIssue[] {
  const s = new Sink();
  switch (name) {
    case 'shop': checkShop(s, value, base); break;
    case 'gacha': checkGacha(s, value, base); break;
    case 'quests': checkQuests(s, value, base); break;
    case 'achievements': checkAchievements(s, value, base); break;
    case 'rewards': checkRewards(s, value, base); break;
    case 'matchmaking': checkMatchmaking(s, value); break;
    case 'pairs': checkPairs(s, value); break;
    case 'maintenance': checkMaintenance(s, value); break;
  }
  return s.issues;
}

// ============================================================
//  Ghép lên gốc
// ============================================================

/**
 * Kiểm mọi mục đang lưu rồi ghép lên `base`. Có lỗi → `cfg` null (không ghép nửa chừng). `version` = phiên bản phần chỉnh (cfg.configVersion).
 * Mục lạ (không có trong SECTION_NAMES) cũng là lỗi — gõ sai tên mục thì báo, không lặng lẽ bỏ qua.
 */
export function applySections(base: EconomyConfig, sections: Sections, version: number): { cfg: EconomyConfig | null; errors: ConfigIssue[] } {
  const errors: ConfigIssue[] = [];
  for (const key of Object.keys(sections)) {
    if (!isSectionName(key)) errors.push({ path: key, message: `Mục "${key}" không có (các mục: ${SECTION_NAMES.join(', ')})` });
  }
  for (const name of SECTION_NAMES) {
    if (has(sections, name)) errors.push(...validateSection(name, sections[name], base));
  }
  if (errors.length > 0) return { cfg: null, errors };

  // Đã kiểm ở trên — ép từng mục về đúng hình dạng.
  const shop = has(sections, 'shop') ? (sections.shop as ShopSection) : null;
  const gacha = has(sections, 'gacha') ? (sections.gacha as GachaSection) : null;
  const quests = has(sections, 'quests') ? (sections.quests as QuestsSection) : null;
  const ach = has(sections, 'achievements') ? (sections.achievements as AchievementsSection) : null;
  const rewards = has(sections, 'rewards') ? (sections.rewards as RewardsSection) : null;
  const mm = has(sections, 'matchmaking') ? (sections.matchmaking as MatchmakingSection) : null;
  const pr = has(sections, 'pairs') ? (sections.pairs as PairsSection) : null;
  const mt = has(sections, 'maintenance') ? (sections.maintenance as MaintenanceSection) : null;

  const cfg = assembleConfig({
    shop: {
      ...base.shop,
      items: shop == null ? base.shop.items : base.shop.items.map(it => (has(shop.items, it.id) ? { ...it, ...shop.items[it.id] } : it)),
      dailyQuyt: shop == null ? base.shop.dailyQuyt : [...shop.dailyQuyt],
      offers: shop == null ? base.shop.offers : { ids: [...shop.offers.ids], start: shop.offers.start, periodDays: shop.offers.periodDays },
      topUps: shop == null ? base.shop.topUps : base.shop.topUps.map(t => (has(shop.topUps, t.id) ? { ...t, ...shop.topUps[t.id] } : t)),
      gacha: gacha == null ? base.shop.gacha : {
        ...base.shop.gacha, start: gacha.start, days: gacha.days, costOne: gacha.costOne, costTen: gacha.costTen,
        limited: { ...gacha.limited }, common: { ids: [...gacha.common.ids], weight: gacha.common.weight },
        quyt: gacha.quyt.map(t => ({ ...t })), pity: gacha.pity, duplicateQuyt: gacha.duplicateQuyt, limitedOwnedQuyt: gacha.limitedOwnedQuyt,
      },
    },
    quests: quests == null ? base.quests : {
      dailyPointsMax: quests.dailyPointsMax,
      chests: quests.chests.map(c => ({ ...c })),
      daily: base.quests.daily.map(d => (has(quests.daily, d.id) ? { ...d, ...quests.daily[d.id] } : d)),
      journey: base.quests.journey.map(d => (has(quests.journey, d.id) ? { ...d, ...quests.journey[d.id] } : d)),
    },
    achievements: ach == null ? base.achievements : base.achievements.map(area => ({
      ...area,
      achievements: area.achievements.map(d => (has(ach, d.id) ? { ...d, targets: [...ach[d.id].targets], rewards: [...ach[d.id].rewards] } : d)),
    })),
    tutorial: rewards == null ? base.tutorial : base.tutorial.map(l => (has(rewards.tutorialQuyt, String(l.level))
      ? { ...l, reward: { ...l.reward, quyt: rewards.tutorialQuyt[String(l.level)] } } : l)),
    gift: rewards == null ? base.gift : cloneGift(rewards.gift),
    botAfterMs: mm == null ? base.botAfterMs : mm.botAfterSeconds * 1000,
    pairs: pr == null ? base.pairs : { resonanceCoins: pr.resonanceCoins, conflictCoins: pr.conflictCoins },
    gate: mt == null ? base.gate : { maintenanceUntil: mt.until, minAppVersion: mt.minAppVersion },
    configVersion: version,
  });
  return { cfg, errors: [] };
}

const cloneText = (t: MailText): MailText => ({ subject: t.subject, paragraphs: [...t.paragraphs] });
const cloneGift = (g: GiftConfig): GiftConfig => ({ ngoc: g.ngoc, welcome: cloneText(g.welcome), link: cloneText(g.link) });

// ============================================================
//  Rút lại dạng "mục" từ một cấu hình (cho trang quản trị: số gốc / số đang chạy)
// ============================================================

/** Giá trị của mục `name` trong cấu hình `cfg`, cùng hình dạng mục lưu trong KV (Phụ lục B). */
export function extractSection(cfg: EconomyConfig, name: SectionName): unknown {
  switch (name) {
    case 'shop': {
      const out: ShopSection = {
        items: Object.fromEntries(cfg.shop.items.map(i => [i.id, { price: i.price, hidden: i.hidden }])),
        offers: { ids: [...cfg.shop.offers.ids], start: cfg.shop.offers.start, periodDays: cfg.shop.offers.periodDays },
        dailyQuyt: [...cfg.shop.dailyQuyt],
        topUps: Object.fromEntries(cfg.shop.topUps.map(t => [t.id, { ngoc: t.ngoc, firstTimeDouble: t.firstTimeDouble }])),
      };
      return out;
    }
    case 'gacha': {
      const g = cfg.shop.gacha;
      const out: GachaSection = {
        start: g.start, days: g.days, costOne: g.costOne, costTen: g.costTen,
        limited: { id: g.limited.id, weight: g.limited.weight },
        common: { ids: [...g.common.ids], weight: g.common.weight },
        quyt: g.quyt.map(t => ({ amount: t.amount, weight: t.weight })),
        pity: g.pity, duplicateQuyt: g.duplicateQuyt, limitedOwnedQuyt: g.limitedOwnedQuyt,
      };
      return out;
    }
    case 'quests': {
      const q = cfg.quests;
      const out: QuestsSection = {
        dailyPointsMax: q.dailyPointsMax,
        chests: q.chests.map(c => ({ points: c.points, ngoc: c.ngoc })),
        daily: Object.fromEntries(q.daily.map(d => [d.id, { target: d.target, reward: d.reward }])),
        journey: Object.fromEntries(q.journey.map(d => [d.id, { target: d.target, reward: d.reward }])),
      };
      return out;
    }
    case 'achievements': {
      const out: AchievementsSection = {};
      for (const area of cfg.achievements) for (const d of area.achievements) out[d.id] = { targets: [...d.targets], rewards: [...d.rewards] };
      return out;
    }
    case 'rewards': {
      const out: RewardsSection = {
        tutorialQuyt: Object.fromEntries(cfg.tutorial.map(l => [String(l.level), l.reward.quyt])),
        gift: cloneGift(cfg.gift),
      };
      return out;
    }
    case 'matchmaking': {
      const out: MatchmakingSection = { botAfterSeconds: cfg.botAfterMs / 1000 };
      return out;
    }
    case 'pairs': {
      const out: PairsSection = { resonanceCoins: cfg.pairs.resonanceCoins, conflictCoins: cfg.pairs.conflictCoins };
      return out;
    }
    case 'maintenance': {
      const out: MaintenanceSection = { until: cfg.gate.maintenanceUntil, minAppVersion: cfg.gate.minAppVersion };
      return out;
    }
  }
}
