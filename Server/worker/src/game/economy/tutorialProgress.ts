// Tiến trình Hướng dẫn trên máy chủ (Docs/KeHoach_MayChuGiuDuLieu.md Đợt 3, quyết định 4 + 13) — bản máy chủ của TutorialManager.Win /
// Lose / GrantWinRewards và PlayerProfile.MarkLevelCompleted / RecordLoss / UnlockFeature. Hàm THUẦN.
//
// CÁCH KIỂM (không để lệnh phải đọc ván ở Durable Object khác giữa lúc đọc và ghi state):
//   1. Ván Hướng dẫn xong ở MatchDO (lõi luật dừng vì hết bài kịch bản / có người thắng, hoặc — màn AllStepsDone — MatchDO chốt sớm
//      khi app báo `tutorialComplete`, xem dưới) → MatchDO tự phán `tutorialVerdict` trên chuỗi sự
//      kiện rồi gửi kết quả {matchId, level, won, lost} cho PlayerDO của người chơi ghế 0 (`recordTutorialResult`): cất vào
//      `state.tutorialResults` (8 ván gần nhất), thua màn tốt nghiệp thì ghi luôn lần thua + mở tính năng nếu đủ số lần.
//   2. App báo `tutorialComplete {level, matchId}` → lệnh chỉ TRA bảng đó: chưa có kết quả → notReady; sai màn / chưa đạt → invalid;
//      đạt → phát thưởng MỘT lần (màn đã xong thì thôi, không phát lại).
//   Nhờ vậy ván Hướng dẫn bị xoá khỏi MatchDO (10 phút sau khi xong) cũng không ảnh hưởng — kết quả đã nằm trong state.
//
// Điều kiện thắng theo màn (TutorialWinCondition):
//   • AllStepsDone (màn 1–3, dắt tay): app coi là thắng khi xong các bước — có thể TRƯỚC khi bàn hết bài (màn 1 xong ngay ở bước chạm lá bài,
//     lá duy nhất còn chưa đấu giá), nên ván không tự kết thúc. Thắng = ghế 0 đã thắng đấu giá MỌI lá `PlayerMustBuy` (không đòi hết bài; màn 1
//     không có lá bắt buộc nên luôn thắng). Khi app báo `tutorialComplete`, index.ts nhờ MatchDO chốt ván sớm (MatchDO.finishTutorial) để
//     ván có kết quả để tra.
//   • ScriptedDeckExhausted (màn 4–9) = chồng bài kịch bản đã chạy hết (DeckExhausted) VÀ ghế 0 đã mua mọi lá `PlayerMustBuy`.
//   • FinishFirst (màn 10) = người thắng là ghế 0.
// Các bước dắt tay (chỉ dẫn, nút TIẾP) chỉ chạy ở máy — máy chủ không kiểm được, chỉ kiểm phần ván.
import type { MatchEvent } from '../../rules/matchEvents';
import type { Handler, HandlerResult } from './commands';
import { EconomyConfig, TutorialLevelRules } from './config';
import { fail, unlockItem } from './handlerKit';
import { State, TUTORIAL_RESULTS_MAX, TutorialResult, clampMoney } from './state';

/** Phải xong ngần này màn đầu mới được chơi online (quyết định 13; PlayerProfile.OnboardingLevels). */
export const ONBOARDING_LEVELS = 3;

/** Đã xong màn 1..ONBOARDING_LEVELS chưa. */
export const onboardingDone = (state: State): boolean => {
  for (let i = 1; i <= ONBOARDING_LEVELS; i++) if (!state.tutorial.completed.includes(i)) return false;
  return true;
};

export interface TutorialVerdict {
  /** Đạt điều kiện thắng màn. */
  won: boolean;
  /** Thua màn (chỉ màn FinishFirst: có người khác thắng) — tính một lần thua. */
  lost: boolean;
}

/** Phán một ván Hướng dẫn đã xong. Người chơi luôn ngồi ghế 0. */
export function tutorialVerdict(rules: TutorialLevelRules, events: readonly MatchEvent[]): TutorialVerdict {
  if (rules.winCondition === 'FinishFirst') {
    const won = events.find(e => e.type === 'GameWon');
    return { won: won?.type === 'GameWon' && won.player === 0, lost: won?.type === 'GameWon' && won.player !== 0 };
  }
  const bought = rules.mustBuy.every(id => events.some(e => e.type === 'AuctionWon' && e.player === 0 && e.cardId === id));
  // AllStepsDone: ván có thể bị chốt trước khi hết bài → không đòi DeckExhausted.
  const deckDone = rules.winCondition === 'AllStepsDone' || events.some(e => e.type === 'DeckExhausted');
  return { won: deckDone && bought, lost: false };
}

/** Mở các tính năng của màn (UnlockFeature). Trả state mới (cùng tham chiếu nếu không có gì mới). */
function unlockFeatures(state: State, features: readonly string[]): State {
  const fresh = features.filter(f => !state.features.includes(f));
  return fresh.length === 0 ? state : { ...state, features: [...state.features, ...fresh] };
}

/**
 * Mở bù tính năng cho màn đã thắng (hoặc đã thua đủ `unlockFeaturesAfterLosses` lần) mà state chưa có — khi cấu hình đổi màn mở tính
 * năng sau lúc người chơi đã qua màn đó (04/12/2026: Cửa hàng chuyển từ màn 10 sang màn 3). GET /v1/state gọi. Cùng tham chiếu nếu không thiếu gì.
 */
export function catchUpFeatures(state: State, cfg: EconomyConfig): State {
  let s = state;
  for (const rules of cfg.tutorial) {
    if (rules.unlocksOnWin.length === 0) continue;
    const won = s.tutorial.completed.includes(rules.level);
    const lostEnough = rules.unlockFeaturesAfterLosses > 0 && (s.tutorial.losses[rules.level] ?? 0) >= rules.unlockFeaturesAfterLosses;
    if (won || lostEnough) s = unlockFeatures(s, rules.unlocksOnWin);
  }
  return s;
}

/**
 * MatchDO báo ván Hướng dẫn vừa xong. Cất kết quả (cùng matchId đã có → bỏ qua, nên báo lại không tính hai lần). Màn FinishFirst mà
 * thua: cộng một lần thua (TutorialManager.RecordLoss), đủ `unlockFeaturesAfterLosses` lần thì mở tính năng như khi thắng — thua cả khi
 * màn đã xong từ trước (app cũng đếm). Trả state mới (chưa đổi rev — PlayerDO làm) hoặc nguyên state nếu đã có.
 */
export function recordTutorialResult(state: State, cfg: EconomyConfig, r: { matchId: string; level: number; won: boolean; lost: boolean; at: number }): State {
  if ((state.tutorialResults ?? []).some(x => x.matchId === r.matchId)) return state;
  const rules = cfg.tutorial.find(l => l.level === r.level);
  if (rules == null) throw new Error(`Không có màn Hướng dẫn ${r.level} trong cấu hình.`);

  const entry: TutorialResult = { matchId: r.matchId, level: r.level, won: r.won, at: r.at };
  let s: State = { ...state, tutorialResults: [...(state.tutorialResults ?? []), entry].slice(-TUTORIAL_RESULTS_MAX) };
  if (r.lost) {
    const losses = (s.tutorial.losses[r.level] ?? 0) + 1;
    s = { ...s, tutorial: { ...s.tutorial, losses: { ...s.tutorial.losses, [r.level]: losses } } };
    if (rules.unlockFeaturesAfterLosses > 0 && rules.unlocksOnWin.length > 0 && losses >= rules.unlockFeaturesAfterLosses) {
      s = unlockFeatures(s, rules.unlocksOnWin);
    }
  }
  return clampMoney(s, `tutorialResult ${r.matchId}`);
}

/** `tutorialComplete {level, matchId}` — xem đầu file. Màn đã xong từ trước: ok, result.granted = false, không đổi gì. */
export const tutorialCompleteHandler: Handler = (state, args, ctx): HandlerResult => {
  const { level, matchId } = args;
  if (typeof level !== 'number' || !Number.isInteger(level) || level < 1 || level > ctx.config.levels) return fail('invalid', 'level');
  if (typeof matchId !== 'string' || matchId === '') return fail('invalid', 'matchId');
  const rules = ctx.config.tutorial.find(l => l.level === level);
  if (rules == null) return fail('invalid', 'level');

  const entry = (state.tutorialResults ?? []).find(x => x.matchId === matchId);
  if (entry == null) return fail('notReady', 'noResult');   // ván chưa xong ở máy chủ (hoặc mã ván không phải của tài khoản này)
  if (entry.level !== level) return fail('invalid', 'level');
  if (!entry.won) return fail('invalid', 'notVerified');
  if (state.tutorial.completed.includes(level)) return { state, result: { granted: false } };

  // TutorialManager.GrantWinRewards, chỉ ở lần hoàn thành đầu tiên: đánh dấu xong + Quýt + món thưởng + tính năng mở.
  let s: State = { ...state, tutorial: { ...state.tutorial, completed: [...state.tutorial.completed, level] } };
  const { quyt, unlockItemId } = rules.reward;
  if (quyt > 0) s = { ...s, quyt: s.quyt + quyt };
  const hadItem = unlockItemId == null || state.items.includes(unlockItemId);
  if (unlockItemId != null) s = unlockItem(s, unlockItemId);
  const featuresBefore = s.features;
  s = unlockFeatures(s, rules.unlocksOnWin);
  return {
    state: s,
    result: {
      granted: true, quyt,
      itemId: unlockItemId != null && !hadItem ? unlockItemId : null,
      features: s.features.filter(f => !featuresBefore.includes(f)),
    },
  };
};
