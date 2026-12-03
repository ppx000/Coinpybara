// Nhiệm vụ — phần ĐỌC + NHẬN THƯỞNG của Assets/Scripts/Quests/QuestService.cs (Docs/KeHoach_MayChuGiuDuLieu.md Đợt 3). Phần cộng bộ
// đếm + sang ngày nằm ở questStat.ts (Đợt 2). Hàm THUẦN: (state, args, ctx) → state mới | lỗi.
//
//   • Tiến độ (QuestService.Progress): bộ đếm hôm nay (Hằng ngày) / tích luỹ (Hành trình), kẹp ở mục tiêu. `TutorialLevelsDone` tự tính từ
//     các màn đã xong (màn 1..mục tiêu); `DailyQuestsDone` + `EquippedOtherCharacter` đã do máy chủ cộng sẵn trong bộ đếm.
//   • Điểm hôm nay = tổng thưởng các nhiệm vụ Hằng ngày đã xong, dừng ở dailyPointsMax. Hộp quà đủ điểm thì mở được (một lần mỗi ngày).
//   • `questChest {index}`: mở hộp quà thứ `index` (0-based, theo cấu hình). `questClaim {id}`: nhận thưởng một dòng Hành trình.
//     Thưởng là Ngọc, cộng ngay. Đã mở / đã nhận → alreadyClaimed; chưa đủ → notReady.
import type { Handler, HandlerResult } from './commands';
import { EconomyConfig, QuestDef } from './config';
import { fail } from './handlerKit';
import { prepareQuest } from './questStat';
import { State } from './state';

/** QuestService.Progress: tiến độ hiện tại, đã kẹp ở mục tiêu. */
export function questProgress(state: State, def: QuestDef, daily: boolean): number {
  let n: number;
  if (def.stat === 'TutorialLevelsDone') {
    n = 0;   // tính theo các màn đã xong: màn 1..mục tiêu
    for (let i = 1; i <= def.target; i++) if (state.tutorial.completed.includes(i)) n++;
  } else n = (daily ? state.quest.daily : state.quest.total)[def.stat] ?? 0;
  return Math.min(n, def.target);
}

/** Điểm hôm nay (QuestService.Points). `state.quest` đã phải qua prepareQuest nếu cần số đúng ngày. */
export function questPoints(state: State, cfg: EconomyConfig): number {
  let p = 0;
  for (const q of cfg.quests.daily) if (questProgress(state, q, true) >= q.target) p += q.reward;
  return Math.min(p, cfg.quests.dailyPointsMax);
}

export const questChestHandler: Handler = (state, args, ctx): HandlerResult => {
  const index = args.index;
  const chests = ctx.config.quests.chests;
  if (typeof index !== 'number' || !Number.isInteger(index) || index < 0 || index >= chests.length) return fail('invalid', 'index');
  const chest = chests[index];

  // QuestService.OpenChest chạy Sync trước: sang ngày mới thì hộp chưa mở của hôm qua đã mất, bộ đếm về 0.
  const quest = prepareQuest(state.quest, ctx.now);
  const ready: State = quest === state.quest ? state : { ...state, quest };
  if (ready.quest.chests.includes(chest.points)) return fail('alreadyClaimed');
  if (questPoints(ready, ctx.config) < chest.points) return fail('notReady');
  return {
    state: { ...ready, ngoc: ready.ngoc + chest.ngoc, quest: { ...ready.quest, chests: [...ready.quest.chests, chest.points] } },
    result: { index, ngoc: chest.ngoc },
  };
};

export const questClaimHandler: Handler = (state, args, ctx): HandlerResult => {
  const id = args.id;
  if (typeof id !== 'string' || id === '') return fail('invalid', 'id');
  const found = ctx.config.questById.get(id);
  if (found == null || found.kind !== 'journey') return fail('invalid', 'unknownQuest');   // Hằng ngày không có nút Nhận
  if (state.quest.claimed.includes(id)) return fail('alreadyClaimed');
  if (questProgress(state, found.def, false) < found.def.target) return fail('notReady');
  return {
    state: { ...state, ngoc: state.ngoc + found.def.reward, quest: { ...state.quest, claimed: [...state.quest.claimed, id] } },
    result: { id, ngoc: found.def.reward },
  };
};
