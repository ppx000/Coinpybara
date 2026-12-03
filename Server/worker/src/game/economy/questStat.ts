// Bộ đếm nhiệm vụ trong state.quest — phần cộng dồn của Assets/Scripts/Quests/QuestService.cs (Prepare, Add, CountDailyCompletions,
// Sync). Đợt 2 chỉ cần ShopPurchase + EquippedOtherCharacter; Đợt 3 (ván → nhiệm vụ) dùng lại `bumpQuestStat`.
// Thưởng nhiệm vụ (hộp quà, Hành trình) là Đợt 3. Hàm thuần.
import { vnDay } from './clock';
import { EconomyConfig, QuestStat } from './config';
import { State } from './state';

type Quest = State['quest'];

/**
 * QuestService.Prepare: sang ngày mới (giờ Việt Nam) thì bộ đếm Hằng ngày, hộp đã mở, nhiệm vụ đã tính về trống (hộp đủ điểm mà chưa
 * mở thì MẤT — user chốt 24/11). Ngày đã lưu nằm SAU hôm nay: giữ nguyên tiến độ, chỉ ghi lại ngày là hôm nay. Cùng ngày: nguyên vẹn.
 */
export function prepareQuest(q: Quest, now: number): Quest {
  const today = vnDay(now);
  if (q.day === today) return q;
  if (q.day > today) return { ...q, day: today };   // yyyy-MM-dd so sánh chữ = so sánh ngày
  return { ...q, day: today, daily: {}, chests: [], dailyCounted: [] };
}

/** QuestService.CountDailyCompletions: nhiệm vụ Hằng ngày vừa đạt mục tiêu thì +1 DailyQuestsDone (mỗi nhiệm vụ mỗi ngày một lần). */
function countDailyCompletions(q: Quest, cfg: EconomyConfig): Quest {
  const added = cfg.quests.daily.filter(d => !q.dailyCounted.includes(d.id) && (q.daily[d.stat] ?? 0) >= d.target);
  if (added.length === 0) return q;
  return {
    ...q,
    dailyCounted: [...q.dailyCounted, ...added.map(d => d.id)],
    total: { ...q.total, DailyQuestsDone: (q.total.DailyQuestsDone ?? 0) + added.length },
  };
}

/** QuestService.Add: làm mới ngày, +amount vào bộ đếm hôm nay và tích luỹ, rồi tính nhiệm vụ Hằng ngày vừa xong. Trả state MỚI. */
export function bumpQuestStat(state: State, cfg: EconomyConfig, stat: QuestStat, amount: number, now: number): State {
  let q = prepareQuest(state.quest, now);
  q = {
    ...q,
    daily: { ...q.daily, [stat]: (q.daily[stat] ?? 0) + amount },
    total: { ...q.total, [stat]: (q.total[stat] ?? 0) + amount },
  };
  return { ...state, quest: countDailyCompletions(q, cfg) };
}

/** Mã nhân vật mặc định (ShopIds.CapyCa) — "Trang bị nhân vật khác Capy Cá". */
export const DEFAULT_CHARACTER_ID = 'char_capy_ca';

/**
 * QuestService.Sync, phần "Trang bị nhân vật khác Capy Cá": đang dùng nhân vật khác Capy Cá thì EquippedOtherCharacter = 1 (đã đạt thì
 * giữ, đổi lại Capy Cá không mất). Không đổi gì → trả nguyên state. Chỉ đụng bộ đếm tích luỹ, không làm mới ngày.
 */
export function syncEquippedOtherCharacter(state: State): State {
  const ch = state.equipped.Character;
  if (ch == null || ch === DEFAULT_CHARACTER_ID) return state;
  if ((state.quest.total.EquippedOtherCharacter ?? 0) >= 1) return state;
  return { ...state, quest: { ...state.quest, total: { ...state.quest.total, EquippedOtherCharacter: 1 } } };
}
