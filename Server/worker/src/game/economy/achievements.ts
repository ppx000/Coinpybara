// Thành tựu — bản máy chủ của Assets/Scripts/Achievements/AchievementService.cs (Docs/KeHoach_MayChuGiuDuLieu.md Đợt 3): tiến độ từng
// bộ đếm, nhận thưởng từng bậc, số xu lớn nhất, chuỗi ngày ghé. Hàm THUẦN.
//
//   • Tiến độ (AchievementService.Progress): Sưu Tầm đọc thẳng đồ đang có (món mặc định tính là có); Dấu Chân dùng chung bộ đếm tích luỹ của
//     Nhiệm vụ (state.quest.total), không đếm lần hai; dòng bị khoá (`locked`) luôn 0.
//   • `achClaim {id, tier}`: nhận bậc `tier` (1-based = mục tiêu thứ `tier` trong cấu hình). Chỉ nhận được đúng bậc kế tiếp
//     (đã nhận + 1); bậc đã nhận → alreadyClaimed; chưa đủ mốc / nhảy cóc → notReady. Vượt nhiều mốc một lúc thì nhận lần lượt từng bậc
//     (nút NHẬN TẤT CẢ của app gửi nhiều lệnh).
//   • Chuỗi ngày (AchievementService.RecordVisit): lần vào game đầu tiên mỗi ngày giờ Việt Nam — GET /v1/state (quyết định 12).
import type { Handler, HandlerResult } from './commands';
import { vnDay, dayNumber } from './clock';
import { AchievementDef, EconomyConfig, Slot } from './config';
import { fail } from './handlerKit';
import { ACH_RECENT_MAX, State } from './state';

/** Số món ĐANG CÓ trong một ô trang bị (ShopService.Owns: món mặc định luôn có — state.items đã kể cả chúng). */
function ownedIn(state: State, cfg: EconomyConfig, slot: Slot | null, rarity?: string): number {
  let n = 0;
  for (const it of cfg.shop.items) {
    if ((slot == null || it.slot === slot) && (rarity == null || it.rarity === rarity) && state.items.includes(it.id)) n++;
  }
  return n;
}

/** AchievementService.Progress: giá trị bộ đếm hiện tại (chưa kẹp mốc). Dòng khoá → 0. */
export function achievementProgress(state: State, cfg: EconomyConfig, def: AchievementDef): number {
  if (def.locked) return 0;
  const total = state.quest.total;
  switch (def.counter) {
    case 'CharactersOwned': return ownedIn(state, cfg, 'Character');
    case 'DiceOwned': return ownedIn(state, cfg, 'Dice');
    case 'CardBacksOwned': return ownedIn(state, cfg, 'CardBack');
    case 'NonDefaultFaceOwned':
      return cfg.shop.items.some(it => it.slot === 'CardFace' && !it.ownedByDefault && state.items.includes(it.id)) ? 1 : 0;
    case 'ItemsOwned': return ownedIn(state, cfg, null);
    case 'FullSetEquipped': return state.ach.fullset ? 1 : 0;
    case 'BumblebaraOwned': return state.items.includes('char_bumblebara') ? 1 : 0;
    case 'LegendaryOwned': return ownedIn(state, cfg, null, 'Legendary');
    case 'GachaSpins': return state.gacha.spins;
    case 'TutorialLevelsDone': {
      let n = 0;   // màn 1..10 đã xong
      for (let i = 1; i <= cfg.levels; i++) if (state.tutorial.completed.includes(i)) n++;
      return n;
    }
    case 'NormalGamePlayed': return total.NormalGamePlayed ?? 0;
    case 'AuctionWon': return total.AuctionWon ?? 0;
    case 'RelicGained': return total.RelicGained ?? 0;
    case 'NormalGameWon': return total.NormalGameWon ?? 0;
    case 'JailWinner': return total.JailWinner ?? 0;
    case 'CoinsHeldMax': return state.ach.coinsMax;
    case 'DayStreakBest': return state.ach.streakBest;
    default: return 0;   // None
  }
}

/** Số bậc đã nhận (kẹp 0..số bậc). */
export const claimedTiers = (state: State, def: AchievementDef): number =>
  Math.max(0, Math.min(state.ach.tiers[def.id] ?? 0, def.targets.length));

/** AchievementService.ReportCoinsHeld: giữ số xu lớn nhất. Không đổi → trả nguyên state. */
export function reportCoinsHeld(state: State, coins: number): State {
  return coins > state.ach.coinsMax ? { ...state, ach: { ...state.ach, coinsMax: coins } } : state;
}

/**
 * AchievementService.RecordVisit: hôm qua đã vào → chuỗi + 1; cách hơn 1 ngày hoặc chưa từng → về 1; cùng ngày → giữ. Ngày đã ghi nằm
 * SAU hôm nay (đồng hồ lệch) → giữ chuỗi, chỉ ghi lại ngày. `streakBest` là chuỗi dài nhất từng có. Không đổi gì → trả nguyên state.
 */
export function recordVisit(state: State, now: number): State {
  const today = vnDay(now);
  const last = state.ach.lastDay;
  if (last === today) return state;
  const todayN = dayNumber(today);
  const lastN = last === '' ? Number.NaN : dayNumber(last);
  if (!Number.isNaN(lastN) && lastN > todayN) return { ...state, ach: { ...state.ach, lastDay: today } };
  const streak = !Number.isNaN(lastN) && lastN + 1 === todayN ? state.ach.streak + 1 : 1;
  return { ...state, ach: { ...state.ach, lastDay: today, streak, streakBest: Math.max(state.ach.streakBest, streak) } };
}

export const achClaimHandler: Handler = (state, args, ctx): HandlerResult => {
  const id = args.id;
  const tier = args.tier;
  if (typeof id !== 'string' || id === '') return fail('invalid', 'id');
  const def = ctx.config.achievementById.get(id);
  if (def == null) return fail('invalid', 'unknownAchievement');
  if (typeof tier !== 'number' || !Number.isInteger(tier) || tier < 1 || tier > def.targets.length) return fail('invalid', 'tier');
  if (def.locked) return fail('locked');

  const claimed = claimedTiers(state, def);
  if (tier <= claimed) return fail('alreadyClaimed');
  if (tier > claimed + 1 || achievementProgress(state, ctx.config, def) < def.targets[claimed]) return fail('notReady');

  // Phần thưởng bậc g (AchievementDef.Reward: kẹp chỉ số, thiếu → 0).
  const ngoc = def.rewards.length === 0 ? 0 : def.rewards[Math.min(claimed, def.rewards.length - 1)];
  const recent = [id, ...state.ach.recent.filter(x => x !== id)].slice(0, ACH_RECENT_MAX);
  return {
    state: { ...state, ngoc: state.ngoc + ngoc, ach: { ...state.ach, tiers: { ...state.ach.tiers, [id]: claimed + 1 }, recent } },
    result: { id, tier, ngoc },
  };
};
