// Cấu hình kinh tế của game trên máy chủ (Docs/KeHoach_MayChuGiuDuLieu.md Đợt 0, user chốt 03/12/2026): Cửa hàng, Rung Cây, gói
// Nạp, Nhiệm vụ, Thành tựu, phần thưởng Hướng dẫn. Unity là bản gốc — các file trong src/game/config/*.json và
// tutorialLevels.json do Coinpybara ▸ Công cụ lẻ ▸ Xuất cấu hình cho máy chủ sinh ra (Assets/Editor/ServerConfigExport.cs,
// TutorialServerExport.cs), đừng sửa tay. Đây là bản GỐC: số chỉnh được (giá, tỉ lệ, mốc, thưởng…) sửa trên trang quản trị (lưu ở
// Workers KV, ghép đè lên gốc — economy/liveConfig.ts, overrides.ts; Docs/KeHoach_CauHinhMayChu.md), không cần deploy. Thêm món / nhiệm
// vụ / thành tựu mới thì vẫn xuất lại + deploy.
//
// File này chỉ ĐỌC + kiểm dạng (ném lỗi tiếng Việt nếu JSON sai dạng); kiểm chéo giữa các file ở test/config.test.ts.
//
// Cấu hình CHẠY THẬT = gốc này + phần chỉnh trên Cloudflare KV (Docs/KeHoach_CauHinhMayChu.md): economy/liveConfig.ts đọc KV, economy/overrides.ts
// kiểm + ghép lên gốc rồi dựng lại EconomyConfig bằng `assembleConfig` dưới đây. `economyConfig()` chỉ là GỐC (test và hàm thuần dùng nó).
import achievementsData from '../config/achievements.json';
import gateData from '../config/gate.json';
import questsData from '../config/quests.json';
import shopData from '../config/shop.json';
import tutorialData from '../tutorialLevels.json';
import type { PairRules } from '../../rules/matchState';

/** Loại đồ = ô trang bị (tên enum ShopCategory bên Unity). Danh hiệu (title_graduate) không có ô: slot null. */
export const SLOTS = ['Character', 'Dice', 'CardBack', 'CardFace', 'Outfit'] as const;
export type Slot = (typeof SLOTS)[number];

export const RARITIES = ['Common', 'Rare', 'Epic', 'Legendary'] as const;
/** Nhận từ đâu (enum UnlockSource). */
export const UNLOCK_SOURCES = ['Default', 'Shop', 'Tutorial', 'Ranked', 'Gacha'] as const;

/** Thứ nhiệm vụ đếm (enum QuestStat bên Unity — xuất bằng TÊN, không theo số thứ tự). Mọi tên ở đây sẽ có bộ tính ở Đợt 3. */
export const QUEST_STATS = [
  'NormalGamePlayed', 'NormalGameWon', 'AuctionWon', 'MysteryBought', 'RelicDiceRolled', 'RelicGained', 'MinigamePlayed',
  'ShopPurchase', 'TutorialLevelsDone', 'EquippedOtherCharacter', 'DailyQuestsDone', 'CoinsHeldMax', 'JailWinner',
] as const;
export type QuestStat = (typeof QUEST_STATS)[number];

/** Thành tựu đếm bằng gì (enum AchievementCounter). `None` = dòng bị khoá, chưa đếm. */
export const ACHIEVEMENT_COUNTERS = [
  'None', 'CharactersOwned', 'DiceOwned', 'CardBacksOwned', 'NonDefaultFaceOwned', 'ItemsOwned', 'FullSetEquipped',
  'BumblebaraOwned', 'LegendaryOwned', 'GachaSpins', 'TutorialLevelsDone', 'NormalGamePlayed', 'AuctionWon', 'RelicGained',
  'NormalGameWon', 'CoinsHeldMax', 'DayStreakBest', 'JailWinner',
] as const;
export type AchievementCounter = (typeof ACHIEVEMENT_COUNTERS)[number];

export const TUTORIAL_WIN_CONDITIONS = ['AllStepsDone', 'ScriptedDeckExhausted', 'FinishFirst'] as const;
export type TutorialWinCondition = (typeof TUTORIAL_WIN_CONDITIONS)[number];

export interface ItemDef {
  id: string;
  /** Tên cho trang quản trị (Unity xuất sau; chưa có thì trang hiện mã). Không dùng trong luật. */
  name?: string;
  /** null = không trang bị được (danh hiệu thưởng Hướng dẫn, không có trong Cửa hàng). */
  slot: Slot | null;
  rarity: (typeof RARITIES)[number];
  /** Giá bằng Quýt. 0 = không bán (có sẵn, hoặc nhận bằng cách khác). */
  price: number;
  ownedByDefault: boolean;
  /** Có chữ khoá (lockLabel) bên Unity = không mua bằng Quýt được. */
  locked: boolean;
  source: (typeof UNLOCK_SOURCES)[number];
  /** Ẩn khỏi Cửa hàng: lệnh mua trả `notActive`. Rung Cây vẫn quay ra món ẩn. Món thưởng Hướng dẫn không có trong Cửa hàng: false. */
  hidden: boolean;
}

export interface GachaTierDef { amount: number; weight: number }

export interface ShopConfig {
  items: ItemDef[];
  /** Quýt quà mỗi ngày, ngày 1..7. */
  dailyQuyt: number[];
  offers: { ids: string[]; /** yyyy-MM-dd, 0 giờ giờ Việt Nam — MỘT mốc chung cho mọi người (user chốt 03/12/2026). */ start: string; periodDays: number };
  gacha: {
    /** yyyy-MM-dd giờ Việt Nam. Mở lúc 0 giờ ngày start, đóng lúc 0 giờ ngày start + days. */
    start: string;
    days: number;
    costOne: number;
    costTen: number;
    limited: { id: string; weight: number };
    common: { ids: string[]; weight: number };
    quyt: GachaTierDef[];
    pity: number;
    duplicateQuyt: number;
    limitedOwnedQuyt: number;
    historyMax: number;
  };
  topUps: { id: string; ngoc: number; firstTimeDouble: boolean }[];
}

export interface QuestDef { id: string; /** Tên cho trang quản trị (tuỳ chọn). */ name?: string; stat: QuestStat; target: number; reward: number }

export interface QuestConfig {
  dailyPointsMax: number;
  chests: { points: number; ngoc: number }[];
  daily: QuestDef[];
  journey: QuestDef[];
}

export interface AchievementDef {
  id: string;
  /** Tên cho trang quản trị (tuỳ chọn). */
  name?: string;
  counter: AchievementCounter;
  targets: number[];
  rewards: number[];
  secret: boolean;
  locked: boolean;
}

export interface AchievementArea { id: string; locked: boolean; achievements: AchievementDef[] }

export interface TutorialLevelRules {
  level: number;
  type: string;
  winCondition: TutorialWinCondition;
  /** Số bảo vật người chơi cần để thắng (kẹp 1–6). */
  winRelics: number;
  reward: { quyt: number; unlockItemId: string | null };
  unlocksOnWin: string[];
  /** Thua bấy nhiêu lần thì vẫn mở `unlocksOnWin`. 0 = không bao giờ. */
  unlockFeaturesAfterLosses: number;
  /** Lá bắt buộc người chơi phải mua (máy chủ kiểm ở Đợt 3). */
  mustBuy: string[];
}

/** Chữ một thư quà: trong chữ, `{cach}` = cách đăng nhập (Google / Facebook / Apple / Email), `{ngoc}` = số Ngọc. */
export interface MailText { subject: string; paragraphs: string[] }

/** Quà thư chào mừng / liên kết (economy/mail.ts). */
export interface GiftConfig { ngoc: number; welcome: MailText; link: MailText }

/** Bảo trì + phiên bản app thấp nhất (gate.ts, GET /v1/health). Rỗng = tắt. */
export interface GateConfig { maintenanceUntil: string; minAppVersion: string }

/** Gốc quà thư (06/12/2026 user sửa thư chào mừng: người gửi Capy Cá, ký tên cuối thư; thư liên kết đổi theo cho cùng giọng) = chữ thư trước đây nằm cứng trong mail.ts (chép từ LocalMailService.AddGift bên Unity), đổi sang mẫu {cach} / {ngoc}. */
export const BASE_GIFT: GiftConfig = {
  ngoc: 300,
  welcome: {
    subject: 'Quà chào mừng',
    paragraphs: [
      'Chào mừng bạn tới Coinpybara! Tài khoản của bạn đã liên kết với {cach}.',
      'Capy Cá gửi bạn {ngoc} Ngọc làm quà khởi đầu. Chúc bạn đấu giá thật vui!',
      'Capy Cá.',
    ],
  },
  link: {
    subject: 'Quà liên kết tài khoản',
    paragraphs: [
      'Cảm ơn bạn đã liên kết tài khoản với {cach}. Từ giờ Quýt, Ngọc và vật phẩm của bạn được giữ an toàn: đổi máy hay cài lại game, chỉ cần đăng nhập bằng {cach} là vào lại đúng tài khoản này.',
      'Capy Cá gửi bạn {ngoc} Ngọc làm quà. Chúc bạn đấu giá thật vui!',
      'Capy Cá.',
    ],
  },
};

/** Gốc: bàn ghép chờ người thật bấy nhiêu giây rồi mới thêm máy (user chốt 28/11/2026). */
export const BASE_BOT_AFTER_SECONDS = 30;

/**
 * Gốc: số xu Cặp bảo vật — Cộng hưởng +3, Xung khắc −3 (HANDOFF_Coinpybara_XungKhacCongHuong mục 1). Chỉnh được trên trang quản trị
 * (mục "Cặp bảo vật", user chốt 06/12/2026); MatchDO.init chép số đang chạy vào bản ghi ván lúc tạo, ván đang chơi giữ số cũ.
 */
export const BASE_PAIRS: PairRules = { resonanceCoins: 3, conflictCoins: 3 };

export interface EconomyConfig {
  /** Phiên bản phần chỉnh đang áp (ms lúc lưu trên trang quản trị); 0 = gốc trong code. */
  configVersion: number;
  /** Quà thư chào mừng / liên kết. */
  gift: GiftConfig;
  /** Bàn ghép tìm người thật bấy nhiêu ms rồi mới thêm máy (matchmaker.ts). */
  botAfterMs: number;
  /** Bảo trì + phiên bản app thấp nhất. */
  gate: GateConfig;
  /** Số xu Cặp bảo vật (ván thường; Hướng dẫn tắt cơ chế). */
  pairs: PairRules;
  shop: ShopConfig;
  quests: QuestConfig;
  achievements: AchievementArea[];
  tutorial: TutorialLevelRules[];
  /** Mọi món (Cửa hàng + món thưởng Hướng dẫn không có trong Cửa hàng), theo id. */
  itemById: ReadonlyMap<string, ItemDef>;
  /** Tính năng mở được (hợp `unlocksOnWin` mọi màn). */
  features: string[];
  /** Số màn Hướng dẫn. */
  levels: number;
  questById: ReadonlyMap<string, { def: QuestDef; kind: 'daily' | 'journey' }>;
  achievementById: ReadonlyMap<string, AchievementDef>;
}

type Obj = Record<string, unknown>;

class ConfigError extends Error {}

const isObj = (v: unknown): v is Obj => typeof v === 'object' && v !== null && !Array.isArray(v);

function obj(v: unknown, where: string): Obj {
  if (!isObj(v)) throw new ConfigError(`${where}: phải là object`);
  return v;
}
function arr(v: unknown, where: string): unknown[] {
  if (!Array.isArray(v)) throw new ConfigError(`${where}: phải là mảng`);
  return v;
}
function str(v: unknown, where: string): string {
  if (typeof v !== 'string' || v === '') throw new ConfigError(`${where}: phải là chuỗi không rỗng`);
  return v;
}
function int(v: unknown, where: string): number {
  if (typeof v !== 'number' || !Number.isInteger(v)) throw new ConfigError(`${where}: phải là số nguyên`);
  return v;
}
function num(v: unknown, where: string): number {
  if (typeof v !== 'number' || !Number.isFinite(v)) throw new ConfigError(`${where}: phải là số`);
  return v;
}
function bool(v: unknown, where: string): boolean {
  if (typeof v !== 'boolean') throw new ConfigError(`${where}: phải là true / false`);
  return v;
}
function oneOf<T extends string>(v: unknown, list: readonly T[], where: string): T {
  if (typeof v !== 'string' || !(list as readonly string[]).includes(v)) throw new ConfigError(`${where}: "${String(v)}" không có trong danh sách ${list.join(' / ')}`);
  return v as T;
}
/** Tên tuỳ chọn: thiếu thì bỏ qua; có thì phải là chuỗi không rỗng. */
function optName(v: unknown, where: string): { name?: string } {
  return v === undefined ? {} : { name: str(v, where) };
}
const strs = (v: unknown, where: string) => arr(v, where).map((x, i) => str(x, `${where}[${i}]`));
const ints = (v: unknown, where: string) => arr(v, where).map((x, i) => int(x, `${where}[${i}]`));

function parseShop(raw: unknown): ShopConfig {
  const s = obj(raw, 'shop.json');
  const g = obj(s.gacha, 'shop.gacha');
  const offers = obj(s.offers, 'shop.offers');
  const limited = obj(g.limited, 'shop.gacha.limited');
  const common = obj(g.common, 'shop.gacha.common');
  return {
    items: arr(s.items, 'shop.items').map((x, i) => {
      const it = obj(x, `shop.items[${i}]`);
      return {
        id: str(it.id, `shop.items[${i}].id`),
        ...optName(it.name, `shop.items[${i}].name`),
        slot: oneOf(it.slot, SLOTS, `shop.items[${i}].slot`),
        rarity: oneOf(it.rarity, RARITIES, `shop.items[${i}].rarity`),
        price: int(it.price, `shop.items[${i}].price`),
        ownedByDefault: bool(it.ownedByDefault, `shop.items[${i}].ownedByDefault`),
        locked: bool(it.locked, `shop.items[${i}].locked`),
        source: oneOf(it.source, UNLOCK_SOURCES, `shop.items[${i}].source`),
        hidden: bool(it.hidden, `shop.items[${i}].hidden`),
      };
    }),
    dailyQuyt: ints(s.dailyQuyt, 'shop.dailyQuyt'),
    offers: { ids: strs(offers.ids, 'shop.offers.ids'), start: str(offers.start, 'shop.offers.start'), periodDays: int(offers.periodDays, 'shop.offers.periodDays') },
    gacha: {
      start: str(g.start, 'shop.gacha.start'),
      days: int(g.days, 'shop.gacha.days'),
      costOne: int(g.costOne, 'shop.gacha.costOne'),
      costTen: int(g.costTen, 'shop.gacha.costTen'),
      limited: { id: str(limited.id, 'shop.gacha.limited.id'), weight: num(limited.weight, 'shop.gacha.limited.weight') },
      common: { ids: strs(common.ids, 'shop.gacha.common.ids'), weight: num(common.weight, 'shop.gacha.common.weight') },
      quyt: arr(g.quyt, 'shop.gacha.quyt').map((x, i) => {
        const t = obj(x, `shop.gacha.quyt[${i}]`);
        return { amount: int(t.amount, `shop.gacha.quyt[${i}].amount`), weight: num(t.weight, `shop.gacha.quyt[${i}].weight`) };
      }),
      pity: int(g.pity, 'shop.gacha.pity'),
      duplicateQuyt: int(g.duplicateQuyt, 'shop.gacha.duplicateQuyt'),
      limitedOwnedQuyt: int(g.limitedOwnedQuyt, 'shop.gacha.limitedOwnedQuyt'),
      historyMax: int(g.historyMax, 'shop.gacha.historyMax'),
    },
    topUps: arr(s.topUps, 'shop.topUps').map((x, i) => {
      const t = obj(x, `shop.topUps[${i}]`);
      return { id: str(t.id, `shop.topUps[${i}].id`), ngoc: int(t.ngoc, `shop.topUps[${i}].ngoc`), firstTimeDouble: bool(t.firstTimeDouble, `shop.topUps[${i}].firstTimeDouble`) };
    }),
  };
}

function parseQuests(raw: unknown): QuestConfig {
  const q = obj(raw, 'quests.json');
  const defs = (v: unknown, name: string): QuestDef[] => arr(v, name).map((x, i) => {
    const d = obj(x, `${name}[${i}]`);
    return {
      id: str(d.id, `${name}[${i}].id`),
      ...optName(d.name, `${name}[${i}].name`),
      stat: oneOf(d.stat, QUEST_STATS, `${name}[${i}].stat`),
      target: int(d.target, `${name}[${i}].target`),
      reward: int(d.reward, `${name}[${i}].reward`),
    };
  });
  return {
    dailyPointsMax: int(q.dailyPointsMax, 'quests.dailyPointsMax'),
    chests: arr(q.chests, 'quests.chests').map((x, i) => {
      const c = obj(x, `quests.chests[${i}]`);
      return { points: int(c.points, `quests.chests[${i}].points`), ngoc: int(c.ngoc, `quests.chests[${i}].ngoc`) };
    }),
    daily: defs(q.daily, 'quests.daily'),
    journey: defs(q.journey, 'quests.journey'),
  };
}

function parseAchievements(raw: unknown): AchievementArea[] {
  const a = obj(raw, 'achievements.json');
  return arr(a.areas, 'achievements.areas').map((x, i) => {
    const area = obj(x, `achievements.areas[${i}]`);
    return {
      id: str(area.id, `achievements.areas[${i}].id`),
      locked: bool(area.locked, `achievements.areas[${i}].locked`),
      achievements: arr(area.achievements, `achievements.areas[${i}].achievements`).map((y, j) => {
        const w = `achievements.areas[${i}].achievements[${j}]`;
        const d = obj(y, w);
        return {
          id: str(d.id, `${w}.id`),
          ...optName(d.name, `${w}.name`),
          counter: oneOf(d.counter, ACHIEVEMENT_COUNTERS, `${w}.counter`),
          targets: ints(d.targets, `${w}.targets`),
          rewards: ints(d.rewards, `${w}.rewards`),
          secret: bool(d.secret, `${w}.secret`),
          locked: bool(d.locked, `${w}.locked`),
        };
      }),
    };
  });
}

function parseTutorial(raw: unknown): TutorialLevelRules[] {
  const t = obj(raw, 'tutorialLevels.json');
  return arr(t.levels, 'tutorialLevels.levels').map((x, i) => {
    const w = `tutorialLevels.levels[${i}]`;
    const l = obj(x, w);
    const reward = obj(l.reward, `${w}.reward`);
    const item = reward.unlockItemId;
    return {
      level: int(l.level, `${w}.level`),
      type: str(l.type, `${w}.type`),
      winCondition: oneOf(l.winCondition, TUTORIAL_WIN_CONDITIONS, `${w}.winCondition`),
      winRelics: Math.min(6, Math.max(1, int(l.winRelics, `${w}.winRelics`))),
      reward: { quyt: int(reward.quyt, `${w}.reward.quyt`), unlockItemId: item == null ? null : str(item, `${w}.reward.unlockItemId`) },
      unlocksOnWin: strs(l.unlocksOnWin, `${w}.unlocksOnWin`),
      unlockFeaturesAfterLosses: int(l.unlockFeaturesAfterLosses, `${w}.unlockFeaturesAfterLosses`),
      mustBuy: arr(l.cardRoles, `${w}.cardRoles`)
        .map(r => obj(r, `${w}.cardRoles[]`))
        .filter(r => r.role === 'PlayerMustBuy')
        .map(r => str(r.cardId, `${w}.cardRoles[].cardId`)),
    };
  });
}

function parseGate(raw: unknown): GateConfig {
  const g = obj(raw, 'gate.json');
  const text = (v: unknown, where: string) => {
    if (typeof v !== 'string') throw new ConfigError(`${where}: phải là chuỗi`);
    return v;
  };
  return { maintenanceUntil: text(g.maintenanceUntil, 'gate.maintenanceUntil'), minAppVersion: text(g.minAppVersion, 'gate.minAppVersion') };
}

/** Các phần đã đọc + kiểm dạng (từ JSON gốc, hoặc gốc đã ghép phần chỉnh ở overrides.ts) — `assembleConfig` dựng các bảng tra từ đây. */
export interface ConfigParts {
  shop: ShopConfig;
  quests: QuestConfig;
  achievements: AchievementArea[];
  tutorial: TutorialLevelRules[];
  gift: GiftConfig;
  botAfterMs: number;
  gate: GateConfig;
  pairs: PairRules;
  configVersion: number;
}

/** Dựng cấu hình GỐC từ các file JSON thô. Sai dạng → ném lỗi tiếng Việt nói rõ chỗ sai. Chỉ kiểm dạng; kiểm chéo ở test/config.test.ts. */
export function buildConfig(raw: { shop: unknown; quests: unknown; achievements: unknown; tutorial: unknown; gate: unknown }): EconomyConfig {
  return assembleConfig({
    shop: parseShop(raw.shop),
    quests: parseQuests(raw.quests),
    achievements: parseAchievements(raw.achievements),
    tutorial: parseTutorial(raw.tutorial),
    gift: BASE_GIFT,
    botAfterMs: BASE_BOT_AFTER_SECONDS * 1000,
    gate: parseGate(raw.gate),
    pairs: BASE_PAIRS,
    configVersion: 0,
  });
}

/** Dựng EconomyConfig (kèm các bảng tra) từ các phần đã có — dùng cho cả gốc lẫn gốc đã ghép phần chỉnh. */
export function assembleConfig(parts: ConfigParts): EconomyConfig {
  const { shop, quests, achievements, tutorial } = parts;

  const itemById = new Map<string, ItemDef>(shop.items.map(i => [i.id, i]));
  // Món thưởng Hướng dẫn không có trong Cửa hàng (danh hiệu): có thể sở hữu, không trang bị, không mua.
  for (const l of tutorial) {
    const id = l.reward.unlockItemId;
    if (id != null && !itemById.has(id)) {
      itemById.set(id, { id, slot: null, rarity: 'Common', price: 0, ownedByDefault: false, locked: true, source: 'Tutorial', hidden: false });
    }
  }
  const features: string[] = [];
  for (const l of tutorial) for (const f of l.unlocksOnWin) if (!features.includes(f)) features.push(f);

  const questById = new Map<string, { def: QuestDef; kind: 'daily' | 'journey' }>();
  for (const d of quests.daily) questById.set(d.id, { def: d, kind: 'daily' });
  for (const d of quests.journey) questById.set(d.id, { def: d, kind: 'journey' });
  const achievementById = new Map<string, AchievementDef>();
  for (const area of achievements) for (const d of area.achievements) achievementById.set(d.id, d);

  return {
    configVersion: parts.configVersion, gift: parts.gift, botAfterMs: parts.botAfterMs, gate: parts.gate, pairs: parts.pairs,
    shop, quests, achievements, tutorial, itemById, features,
    levels: tutorial.reduce((m, l) => Math.max(m, l.level), 0),
    questById, achievementById,
  };
}

let cached: EconomyConfig | null = null;

/**
 * Cấu hình GỐC (đọc JSON đóng gói cùng máy chủ), dựng một lần. Chỗ chạy thật dùng `liveConfig(env)` (economy/liveConfig.ts) — gốc này
 * cộng phần chỉnh trên Cloudflare KV; hàm thuần và test nhận cấu hình qua tham số, test dùng gốc.
 */
export function economyConfig(): EconomyConfig {
  cached ??= buildConfig({ shop: shopData, quests: questsData, achievements: achievementsData, tutorial: tutorialData, gate: gateData });
  return cached;
}
