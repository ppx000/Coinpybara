// Khối `state` của một tài khoản (Docs/KeHoach_MayChuGiuDuLieu.md phụ lục B): mọi thứ liên quan tiền, đồ, tiến trình do
// MÁY CHỦ giữ, app chỉ hiển thị và gửi lệnh (POST /v1/cmd/<lệnh> — economy/commands.ts). PlayerDO cất ở khoá `state`, mỗi
// lệnh ghi đúng một lần. Hộp thư khoá riêng (`mail`, Đợt 4). Không chuyển hồ sơ cũ (user chốt câu 2, 03/12/2026): tài khoản
// chưa có `state` chỉ được tạo mới qua POST /v1/account/init.
//
// File này chỉ có kiểu, `newState`, `validateState` (luật bất biến — chạy trước mỗi lần ghi) và vài hằng. TypeScript thuần.
import { MILESTONES, Milestone } from '../stats';
import { EconomyConfig, QUEST_STATS, SLOTS, Slot } from './config';

/** Phiên bản dạng state (đổi dạng thì tăng). */
export const STATE_VERSION = 2;
/** Quýt / Ngọc tối đa — quá thì coi là vô lý (cùng mức hồ sơ lưu hộ cũ, đã bỏ ở Đợt 7). */
export const MONEY_MAX = 10_000_000;
/** Số lệnh gần nhất máy chủ nhớ mã (reqId) + câu trả lời để trả lại nếu app gửi lại cùng mã. */
export const IDEM_MAX = 32;
/** Hạng 5 ván Thường gần đây. */
export const RECENT_RANKS_MAX = 5;
/** Huy chương nhận gần nhất. */
export const ACH_RECENT_MAX = 9;
/** Số mã ván đã tính nhiệm vụ / thành tựu máy chủ nhớ để không tính hai lần (Đợt 3 — creditMatch). */
export const CREDITED_MAX = 20;
/** Số kết quả ván Hướng dẫn máy chủ nhớ để lệnh `tutorialComplete` tra (Đợt 3). */
export const TUTORIAL_RESULTS_MAX = 8;
/** Tài khoản đã xoá: `state` / lệnh đến muộn bị từ chối trong ngần này (đủ dài hơn vé đăng nhập còn hạn ~1 giờ). */
export const DELETED_KEEP_MS = 2 * 60 * 60_000;

/** Loại kết quả một lượt Rung Cây (enum GachaKind bên Unity). */
export const GACHA_KINDS = ['LimitedNew', 'LimitedConverted', 'CharacterNew', 'CharacterConverted', 'Quyt'] as const;
export type GachaKindName = (typeof GACHA_KINDS)[number];

/** Một dòng lịch sử quay, mới nhất ở đầu. */
export interface GachaHistoryEntry {
  /** Số thứ tự lượt (#N), đếm từ lượt đầu của tài khoản. */
  n: number;
  kind: GachaKindName;
  /** Rỗng khi ra Quýt. */
  itemId: string;
  quyt: number;
  /** Chỉ số mức Quýt trong cấu hình gacha (−1 nếu không phải mức Quýt). */
  tier: number;
  /** Giờ máy chủ lúc quay (ms từ 1970). */
  at: number;
}

/** Một đơn nạp Ngọc thật đã ghi sổ (K40 — Nạp Ngọc qua Google Play; xem economy/topup.ts). `orderId` duy nhất trong sổ. */
export interface Purchase { orderId: string; packId: string; ngoc: number; at: number }
/** Số đơn tối đa giữ trong sổ. */
export const PURCHASES_MAX = 1000;

/** Câu trả lời cất lại cho một lệnh đã làm (không chứa `state` — trả lại bản state hiện tại khi app gửi lại). */
export interface IdemEntry {
  reqId: string;
  op: string;
  /** `rev` của state ngay sau lệnh đó. */
  rev: number;
  result?: unknown;
}

/** Kết quả một ván Hướng dẫn do MatchDO báo lúc ván xong (tutorialProgress.ts). `won` = máy chủ đã kiểm đạt điều kiện thắng màn. */
export interface TutorialResult { matchId: string; level: number; won: boolean; at: number }

export interface State {
  v: typeof STATE_VERSION;
  /** Tăng 1 mỗi lần lệnh làm đổi state. Bản chụp rev nhỏ hơn là cũ. */
  rev: number;
  /** Lúc tạo (ms). */
  createdAt: number;
  quyt: number;
  ngoc: number;
  /** Đồ đang có, KỂ CẢ đồ mặc định (khác hồ sơ cũ, nơi đồ mặc định ngầm có). */
  items: string[];
  /** Đồ mới nhận mà chưa bấm xem (nhãn MỚI) — con của `items`. */
  unseen: string[];
  /** Tính năng đã mở (XepHang, CuaHang...). */
  features: string[];
  /** Ô → id đồ đang dùng. Ô không có đồ mặc định (Outfit) thì vắng. */
  equipped: Partial<Record<Slot, string>>;
  tutorial: { completed: number[]; losses: Record<string, number> };
  /** Quà 7 ngày: số ngày đã nhận trong chuỗi + ngày nhận gần nhất (yyyy-MM-dd giờ Việt Nam, '' = chưa). */
  daily: { count: number; last: string };
  gacha: { pity: number; spins: number; history: GachaHistoryEntry[] };
  /** Id gói Nạp đã mua ít nhất một lần (luật lần đầu ×2). */
  topUps: string[];
  quest: {
    /** Ngày của bộ đếm Hằng ngày (yyyy-MM-dd giờ Việt Nam). */
    day: string;
    /** Bộ đếm hôm nay, theo TÊN QuestStat. */
    daily: Record<string, number>;
    /** Bộ đếm tích luỹ, theo TÊN QuestStat. */
    total: Record<string, number>;
    /** Mốc điểm của các hộp quà đã mở hôm nay. */
    chests: number[];
    /** Id nhiệm vụ Hằng ngày đã tính vào DailyQuestsDone hôm nay. */
    dailyCounted: string[];
    /** Id nhiệm vụ Hành trình đã nhận thưởng. */
    claimed: string[];
  };
  ach: {
    /** Id thành tựu → số bậc đã nhận. */
    tiers: Record<string, number>;
    /** Id thành tựu nhận gần nhất, mới trước. */
    recent: string[];
    /** Số xu lớn nhất từng giữ trong một ván Thường. */
    coinsMax: number;
    streak: number;
    streakBest: number;
    /** Ngày ghé gần nhất (yyyy-MM-dd giờ Việt Nam). */
    lastDay: string;
    fullset: boolean;
  };
  /** Hạng các ván Thường gần đây, cũ trước. */
  recentRanks: number[];
  stats: { played: number; wins: number; relics: number; auctions: number };
  /** Sổ đơn nạp Ngọc thật (K40) — vắng cho tới đơn đầu tiên. Lệnh nạp miễn phí (TOPUP_FREE) không ghi vào đây. */
  purchases?: Purchase[];
  /** Đã tặng quà liên kết tài khoản (Đợt 4). */
  giftGiven: boolean;
  /** 32 lệnh gần nhất (mới cuối). Không gửi cho app. */
  idem: IdemEntry[];
  /** Mã các ván gần nhất đã tính vào nhiệm vụ / thành tựu (mới cuối, tối đa CREDITED_MAX) — vắng cho tới ván đầu. Không gửi cho app. */
  credited?: string[];
  /** Kết quả các ván Hướng dẫn gần nhất (mới cuối, tối đa TUTORIAL_RESULTS_MAX) — vắng cho tới ván đầu. Không gửi cho app. */
  tutorialResults?: TutorialResult[];
  /**
   * Mốc phễu người mới đã ghi vào thống kê (src/game/stats.ts MILESTONES; Docs/KeHoach_ThongKe.md Đợt 6) — mỗi mốc ĐÚNG MỘT lần mỗi tài khoản.
   * Vắng cho tới mốc đầu tiên. Chỉ máy chủ dùng, không gửi cho app. Tài khoản cũ chưa có mốc sẽ ghi muộn một lần ở lần ghi state kế tiếp.
   */
  statMarks?: Milestone[];
}

/** State gửi cho app: bỏ phần chỉ máy chủ dùng (`idem`, `credited`, `tutorialResults`, `statMarks`). */
export type PublicState = Omit<State, 'idem' | 'credited' | 'tutorialResults' | 'statMarks'>;

export function publicState(s: State): PublicState {
  const { idem: _idem, credited: _credited, tutorialResults: _tr, statMarks: _sm, ...rest } = s;
  void _idem; void _credited; void _tr; void _sm;
  return rest;
}

/**
 * Cộng tiền do MÁY CHỦ tự phát (không phải lệnh của người chơi): quá MONEY_MAX thì kẹp ở MONEY_MAX và ghi log, không để
 * validateState làm hỏng cả lần ghi. Lệnh của người chơi thì ngược lại — chạm trần là lỗi `limit` (commands.ts).
 */
export function clampMoney(s: State, where: string): State {
  if (s.quyt <= MONEY_MAX && s.ngoc <= MONEY_MAX) return s;
  console.warn(`[state] ${where}: số dư vượt ${MONEY_MAX} (quyt ${s.quyt}, ngoc ${s.ngoc}) — kẹp lại`);
  return { ...s, quyt: Math.min(s.quyt, MONEY_MAX), ngoc: Math.min(s.ngoc, MONEY_MAX) };
}

/** Ô trang bị → món mặc định của ô đó (món đầu tiên ownedByDefault, như ShopCatalog.DefaultFor). */
export function defaultEquipped(cfg: EconomyConfig): Partial<Record<Slot, string>> {
  const out: Partial<Record<Slot, string>> = {};
  for (const it of cfg.shop.items) if (it.slot != null && it.ownedByDefault && out[it.slot] == null) out[it.slot] = it.id;
  return out;
}

/** State của tài khoản mới: có sẵn đồ mặc định + đang dùng chúng, mọi thứ khác trống. Chỉ POST /v1/account/init gọi. */
export function newState(cfg: EconomyConfig, now: number): State {
  const equipped = defaultEquipped(cfg);
  return {
    v: STATE_VERSION,
    rev: 1,
    createdAt: now,
    quyt: 0,
    ngoc: 0,
    items: cfg.shop.items.filter(i => i.ownedByDefault).map(i => i.id),
    unseen: [],
    features: [],
    equipped,
    tutorial: { completed: [], losses: {} },
    daily: { count: 0, last: '' },
    gacha: { pity: 0, spins: 0, history: [] },
    topUps: [],
    quest: { day: '', daily: {}, total: {}, chests: [], dailyCounted: [], claimed: [] },
    ach: { tiers: {}, recent: [], coinsMax: 0, streak: 0, streakBest: 0, lastDay: '', fullset: false },
    recentRanks: [],
    stats: { played: 0, wins: 0, relics: 0, auctions: 0 },
    giftGiven: false,
    idem: [],
  };
}

const DAY = /^\d{4}-\d{2}-\d{2}$/;
type Obj = Record<string, unknown>;
const isObj = (v: unknown): v is Obj => typeof v === 'object' && v !== null && !Array.isArray(v);
const isInt = (v: unknown, min: number, max: number): v is number => typeof v === 'number' && Number.isInteger(v) && v >= min && v <= max;
const isDayOrEmpty = (v: unknown) => v === '' || (typeof v === 'string' && DAY.test(v));

/** Mảng chuỗi không trùng, tối đa `max` phần tử, mỗi phần tử qua `valid`. */
function uniqueStrings(v: unknown, max: number, valid: (s: string) => boolean): v is string[] {
  if (!Array.isArray(v) || v.length > max) return false;
  const seen = new Set<string>();
  for (const s of v) {
    if (typeof s !== 'string' || !valid(s) || seen.has(s)) return false;
    seen.add(s);
  }
  return true;
}

/** Bộ đếm: khoá là tên QuestStat, giá trị số nguyên ≥ 0. */
function counts(v: unknown): boolean {
  if (!isObj(v)) return false;
  for (const [k, n] of Object.entries(v)) if (!(QUEST_STATS as readonly string[]).includes(k) || !isInt(n, 0, 1_000_000_000)) return false;
  return true;
}

/**
 * Các điều BẤT BIẾN của state (rev, tiền không âm, đồ có thật, trang bị là đồ đang có đúng ô...). Hợp lệ → null; không → lý
 * do ngắn. PlayerDO chạy trước mỗi lần ghi: lệnh nào làm state hỏng thì không ghi (lỗi nội bộ, ghi log) — lỗi của máy chủ,
 * không để lọt vào dữ liệu.
 */
export function validateState(s: unknown, cfg: EconomyConfig): string | null {
  if (!isObj(s)) return 'notObject';
  if (s.v !== STATE_VERSION) return 'version';
  if (!isInt(s.rev, 1, Number.MAX_SAFE_INTEGER)) return 'rev';
  if (!isInt(s.createdAt, 0, Number.MAX_SAFE_INTEGER)) return 'createdAt';
  if (!isInt(s.quyt, 0, MONEY_MAX)) return 'quyt';
  if (!isInt(s.ngoc, 0, MONEY_MAX)) return 'ngoc';

  if (!uniqueStrings(s.items, cfg.itemById.size, id => cfg.itemById.has(id))) return 'items';
  const owned = new Set(s.items as string[]);
  for (const it of cfg.shop.items) if (it.ownedByDefault && !owned.has(it.id)) return `items:missingDefault:${it.id}`;
  if (!uniqueStrings(s.unseen, cfg.itemById.size, id => owned.has(id))) return 'unseen';
  if (!uniqueStrings(s.features, cfg.features.length, f => cfg.features.includes(f))) return 'features';

  if (!isObj(s.equipped)) return 'equipped';
  for (const [slot, id] of Object.entries(s.equipped)) {
    const it = typeof id === 'string' ? cfg.itemById.get(id) : undefined;
    if (!(SLOTS as readonly string[]).includes(slot) || it == null || it.slot !== slot || !owned.has(it.id)) return `equipped:${slot}`;
  }
  // Ô nào có đồ mặc định thì luôn có món đang dùng (món mặc định hoặc món khác đang có).
  for (const slot of Object.keys(defaultEquipped(cfg))) if (!(slot in s.equipped)) return `equipped:missing:${slot}`;

  const t = s.tutorial;
  if (!isObj(t) || !Array.isArray(t.completed) || !isObj(t.losses)) return 'tutorial';
  if (new Set(t.completed).size !== t.completed.length || !t.completed.every(n => isInt(n, 1, cfg.levels))) return 'tutorial:completed';
  for (const [k, v] of Object.entries(t.losses)) if (!/^\d+$/.test(k) || !isInt(Number(k), 1, cfg.levels) || !isInt(v, 1, 1_000_000)) return 'tutorial:losses';

  const d = s.daily;
  if (!isObj(d) || !isInt(d.count, 0, 7) || !isDayOrEmpty(d.last)) return 'daily';

  const g = s.gacha;
  if (!isObj(g) || !isInt(g.pity, 0, 1_000_000) || !isInt(g.spins, 0, 1_000_000_000) || !Array.isArray(g.history)) return 'gacha';
  if (g.history.length > cfg.shop.gacha.historyMax) return 'gacha:historyLength';
  for (const h of g.history) {
    if (!isObj(h) || !isInt(h.n, 1, 1_000_000_000) || !(GACHA_KINDS as readonly string[]).includes(h.kind as string)
      || typeof h.itemId !== 'string' || !isInt(h.quyt, 0, MONEY_MAX) || !isInt(h.tier, -1, 1000) || !isInt(h.at, 0, Number.MAX_SAFE_INTEGER)) return 'gacha:history';
  }

  if (!uniqueStrings(s.topUps, cfg.shop.topUps.length, id => cfg.shop.topUps.some(p => p.id === id))) return 'topUps';

  const q = s.quest;
  if (!isObj(q) || !isDayOrEmpty(q.day) || !counts(q.daily) || !counts(q.total)) return 'quest';
  // Hộp quà đã mở cất theo SỐ ĐIỂM của hộp. Trang quản trị đổi được số điểm hộp giữa ngày, nên không đòi khớp cấu hình hiện tại —
  // chỉ đòi là số nguyên dương, không trùng, không nhiều hơn số hộp.
  if (!Array.isArray(q.chests) || q.chests.length > cfg.quests.chests.length || !q.chests.every(p => isInt(p, 1, 1_000_000))
    || new Set(q.chests).size !== q.chests.length) return 'quest:chests';
  if (!uniqueStrings(q.dailyCounted, cfg.quests.daily.length, id => cfg.questById.get(id)?.kind === 'daily')) return 'quest:dailyCounted';
  if (!uniqueStrings(q.claimed, cfg.quests.journey.length, id => cfg.questById.get(id)?.kind === 'journey')) return 'quest:claimed';

  const a = s.ach;
  if (!isObj(a) || !isObj(a.tiers) || !isDayOrEmpty(a.lastDay) || typeof a.fullset !== 'boolean') return 'ach';
  for (const [id, n] of Object.entries(a.tiers)) {
    const def = cfg.achievementById.get(id);
    if (def == null || !isInt(n, 0, def.targets.length)) return 'ach:tiers';
  }
  if (!uniqueStrings(a.recent, ACH_RECENT_MAX, id => cfg.achievementById.has(id))) return 'ach:recent';
  if (!isInt(a.coinsMax, 0, 1_000_000) || !isInt(a.streak, 0, 100_000) || !isInt(a.streakBest, 0, 100_000) || a.streakBest < a.streak) return 'ach:numbers';

  if (!Array.isArray(s.recentRanks) || s.recentRanks.length > RECENT_RANKS_MAX || !s.recentRanks.every(n => isInt(n, 1, 4))) return 'recentRanks';
  const st = s.stats;
  if (!isObj(st) || !(['played', 'wins', 'relics', 'auctions'] as const).every(k => isInt(st[k], 0, 1_000_000_000))) return 'stats';
  if (typeof s.giftGiven !== 'boolean') return 'giftGiven';
  if (s.purchases !== undefined) {
    if (!Array.isArray(s.purchases) || s.purchases.length > PURCHASES_MAX) return 'purchases';
    const orders = new Set<string>();
    for (const p of s.purchases) {
      if (!isObj(p) || typeof p.orderId !== 'string' || p.orderId === '' || p.orderId.length > 256 || orders.has(p.orderId)) return 'purchases';
      if (typeof p.packId !== 'string' || !cfg.shop.topUps.some(t => t.id === p.packId) || !isInt(p.ngoc, 1, MONEY_MAX) || !isInt(p.at, 0, Number.MAX_SAFE_INTEGER)) return 'purchases';
      orders.add(p.orderId);
    }
  }

  if (s.credited !== undefined && !uniqueStrings(s.credited, CREDITED_MAX, id => id !== '' && id.length <= 64)) return 'credited';
  if (s.statMarks !== undefined && !uniqueStrings(s.statMarks, MILESTONES.length, m => (MILESTONES as readonly string[]).includes(m))) return 'statMarks';
  if (s.tutorialResults !== undefined) {
    if (!Array.isArray(s.tutorialResults) || s.tutorialResults.length > TUTORIAL_RESULTS_MAX) return 'tutorialResults';
    for (const r of s.tutorialResults) {
      if (!isObj(r) || typeof r.matchId !== 'string' || r.matchId === '' || r.matchId.length > 64 || !isInt(r.level, 1, cfg.levels)
        || typeof r.won !== 'boolean' || !isInt(r.at, 0, Number.MAX_SAFE_INTEGER)) return 'tutorialResults';
    }
  }

  if (!Array.isArray(s.idem) || s.idem.length > IDEM_MAX) return 'idem';
  const reqIds = new Set<string>();
  for (const e of s.idem) {
    if (!isObj(e) || typeof e.reqId !== 'string' || typeof e.op !== 'string' || !isInt(e.rev, 1, Number.MAX_SAFE_INTEGER) || reqIds.has(e.reqId)) return 'idem';
    reqIds.add(e.reqId);
  }
  return null;
}

/** Dấu "tài khoản đã xoá" (lúc xoá, ms) còn hạn ở thời điểm `now`. */
export function deletedStill(at: number | undefined | null, now: number): boolean {
  return at != null && now < at + DELETED_KEEP_MS;
}
