// Khung lệnh của máy chủ giữ dữ liệu (Docs/KeHoach_MayChuGiuDuLieu.md phụ lục B, Đợt 1): POST /v1/cmd/<lệnh> → PlayerDO.command →
// `executeCommand` ở đây. Hàm THUẦN: nhận state đã đọc + lệnh, trả câu trả lời + state mới (hoặc null = không có gì để ghi);
// PlayerDO đọc một lần, gọi hàm này, ghi một lần, không `await` ra ngoài giữa đọc và ghi (Durable Object chạy từng lệnh một nên
// hai lệnh song song không vượt số dư).
//
// Không bị tính hai lần: mỗi lần bấm app sinh một `reqId`; mất mạng gửi lại CÙNG mã thì trả đúng kết quả cũ, không làm lại.
// 32 lệnh gần nhất được nhớ trong `state.idem` (kèm `result`, không kèm state — gửi lại thì nhận state HIỆN TẠI).
// Lệnh bị từ chối không ghi gì (không tốn dòng ghi, không đổi rev) — gửi lại cùng mã sẽ được xét lại từ đầu.
//
// Đợt 1 làm khung + hai lệnh `seen` và `equip`; Đợt 2 thêm `buy` (shop.ts), `daily` (daily.ts), `spin` (gacha.ts), `topup` (topup.ts);
// Đợt 3 thêm `questChest`, `questClaim` (quests.ts), `achClaim` (achievements.ts), `tutorialComplete` (tutorialProgress.ts);
// Đợt 4 thêm bốn lệnh thư (`mailRead`, `mailClaim`, `mailDelete`, `mailPopupShown`) — chúng đổi cả state lẫn hộp thư (khoá `mail` riêng) nên đi
// đường `executeMailCommand` ở mail.ts (cùng luật reqId / rev / idem), KHÔNG qua executeCommand dưới đây.
//
// Trần tiền: lệnh của người chơi mà làm Quýt / Ngọc vượt MONEY_MAX thì bị từ chối `limit` (409), không ghi gì. Khoản MÁY CHỦ tự cộng
// (creditMatch, kết quả Hướng dẫn) thì kẹp ở MONEY_MAX + ghi log (state.ts clampMoney).
import { Rand } from '../types';
import { achClaimHandler } from './achievements';
import { EconomyConfig } from './config';
import { dailyHandler } from './daily';
import { spinHandler } from './gacha';
import type { MailEntry } from './mail';
import { questChestHandler, questClaimHandler } from './quests';
import { applyEquipEffects, buyHandler } from './shop';
import { topupHandler } from './topup';
import { tutorialCompleteHandler } from './tutorialProgress';
import { IDEM_MAX, MONEY_MAX, PublicState, State, publicState, validateState } from './state';

/** Mọi lệnh sẽ có (phụ lục B). Lệnh ngoài danh sách này → 404 `unknownOp`. */
export const COMMAND_OPS = [
  'buy', 'equip', 'seen', 'daily', 'spin', 'topup', 'questChest', 'questClaim', 'achClaim', 'tutorialComplete',
  'mailRead', 'mailClaim', 'mailDelete', 'mailPopupShown',
] as const;
export type CommandOp = (typeof COMMAND_OPS)[number];

/** Lệnh thư — chạy trên state + hộp thư (economy/mail.ts), ghi hai khoá trong một lần. */
export const MAIL_OPS = ['mailRead', 'mailClaim', 'mailDelete', 'mailPopupShown'] as const;
export type MailOp = (typeof MAIL_OPS)[number];
export const isMailOp = (op: string): op is MailOp => (MAIL_OPS as readonly string[]).includes(op);

export const isCommandOp = (op: string): op is CommandOp => (COMMAND_OPS as readonly string[]).includes(op);

/**
 * Mã lỗi một lệnh trả về (ok: false). insufficient / owned / locked / notActive / priceChanged / alreadyClaimed / notReady /
 * invalid / tooMany theo phụ lục B; thêm notImplemented, noState (chưa có state — app gọi /v1/account/init), deleted (tài
 * khoản đã xoá), disabled (tính năng tắt ở máy chủ — nạp thử khi TOPUP_FREE ≠ 1), limit (Quýt / Ngọc sẽ vượt MONEY_MAX), unknownOp,
 * internal (lệnh làm state hỏng — chưa ghi, lỗi của máy chủ).
 */
export type ErrorCode =
  | 'insufficient' | 'owned' | 'locked' | 'notActive' | 'priceChanged' | 'alreadyClaimed' | 'notReady' | 'invalid' | 'tooMany'
  | 'disabled' | 'limit' | 'notImplemented' | 'noState' | 'deleted' | 'unknownOp' | 'internal';

/** Mã HTTP của từng lỗi. Lỗi nghiệp vụ (hết tiền, đã có, chưa tới giờ...) là 409: yêu cầu đúng dạng nhưng trạng thái không cho. */
export const ERROR_STATUS: Record<ErrorCode, number> = {
  insufficient: 409, owned: 409, locked: 409, notActive: 409, priceChanged: 409, alreadyClaimed: 409, notReady: 409,
  invalid: 400, tooMany: 429, disabled: 403, limit: 409, notImplemented: 501, noState: 404, deleted: 401, unknownOp: 404, internal: 500,
};

export interface CommandContext {
  now: number;
  /** Ngẫu nhiên [0,1) — PlayerDO đưa crypto.getRandomValues; test đưa bản có hạt giống. */
  rng: Rand;
  config: EconomyConfig;
  /** Tài khoản của lệnh — index.ts truyền từ vé đăng nhập đã kiểm (không lấy từ tên Durable Object). */
  uid: string;
  /** Biến máy chủ TOPUP_FREE = "1": nạp Ngọc thử miễn phí (topup.ts). Bản phát hành đặt "0". */
  topUpFree: boolean;
}

export type CommandReply =
  /** `mail`: chỉ lệnh thư có — danh sách thư HIỆN TẠI sau lệnh (mới nhất ở đầu). */
  | { ok: true; rev: number; state: PublicState; result?: unknown; mail?: MailEntry[] }
  | { ok: false; code: ErrorCode; reason?: string; retryAfterMs?: number };

/** Kết quả hàm xử lý một lệnh: state mới (cùng tham chiếu state cũ = không đổi gì) + `result` kèm trong trả lời. */
export type HandlerResult = { state: State; result?: unknown } | { error: ErrorCode; reason?: string };
export type Handler = (state: State, args: Record<string, unknown>, ctx: CommandContext) => HandlerResult;

const fail = (error: ErrorCode, reason?: string): HandlerResult => ({ error, reason });

// ============================================================
//  seen — đã bấm xem các món MỚI (CharacterScreen, InventoryScreen)
// ============================================================

/** Một lệnh `seen` tối đa bấy nhiêu id (màn Kho đồ chỉ có vài chục món). */
export const SEEN_MAX_IDS = 64;

const seen: Handler = (state, args) => {
  const ids = args.ids;
  if (!Array.isArray(ids) || ids.length > SEEN_MAX_IDS || !ids.every(x => typeof x === 'string')) return fail('invalid', 'ids');
  const drop = new Set(ids as string[]);
  const unseen = state.unseen.filter(id => !drop.has(id));
  // Không có id nào đang MỚI (bấm lại, hoặc id lạ): không đổi gì, không ghi.
  if (unseen.length === state.unseen.length) return { state };
  return { state: { ...state, unseen } };
};

// ============================================================
//  equip — dùng một món đang có
// ============================================================

const equip: Handler = (state, args, ctx) => {
  const id = args.itemId;
  if (typeof id !== 'string' || id === '') return fail('invalid', 'itemId');
  const item = ctx.config.itemById.get(id);
  if (item == null) return fail('invalid', 'unknownItem');
  if (item.slot == null) return fail('invalid', 'notEquippable');
  if (!state.items.includes(id)) return fail('locked');
  // Đặt món rồi chạy hiệu ứng ẩn: thành tựu Diện Từ Đầu Tới Chân + bộ đếm nhiệm vụ EquippedOtherCharacter (shop.ts).
  const placed = state.equipped[item.slot] === id ? state : { ...state, equipped: { ...state.equipped, [item.slot]: id } };
  return { state: applyEquipEffects(placed, ctx) };
};

/** Các hàm xử lý lệnh trên state thuần (lệnh thư ở mail.ts MAIL_HANDLERS). */
export const HANDLERS: Partial<Record<CommandOp, Handler>> = {
  seen, equip, buy: buyHandler, daily: dailyHandler, spin: spinHandler, topup: topupHandler,
  questChest: questChestHandler, questClaim: questClaimHandler, achClaim: achClaimHandler, tutorialComplete: tutorialCompleteHandler,
};

/** Chạy hàm xử lý của một lệnh (không đụng idem / rev). Lệnh chưa làm → notImplemented. `handlers` chỉ để test thay bằng hàm giả. */
export function runHandler(op: CommandOp, state: State, args: Record<string, unknown>, ctx: CommandContext,
  handlers: Partial<Record<CommandOp, Handler>> = HANDLERS): HandlerResult {
  const h = handlers[op];
  return h == null ? fail('notImplemented') : h(state, args, ctx);
}

/** Mã reqId app sinh (GUID): chữ, số, gạch, 8–64 ký tự. */
export function validReqId(v: unknown): v is string {
  return typeof v === 'string' && /^[A-Za-z0-9_-]{8,64}$/.test(v);
}

export interface Executed {
  reply: CommandReply;
  /** State cần ghi; null = không có gì để ghi. */
  next: State | null;
}

/**
 * Một lệnh trọn vẹn trên state đã đọc: kiểm reqId → hàm xử lý → kiểm bất biến → ghi nhớ reqId.
 *   • Chưa có state → noState (app gọi /v1/account/init trước).
 *   • reqId đã có: cùng lệnh thì trả đúng kết quả cũ (state hiện tại, KHÔNG làm lại, không ghi); khác lệnh thì invalid.
 *   • Lỗi / không đổi gì: không ghi.
 *   • Đổi: rev + 1, thêm reqId vào idem (giữ IDEM_MAX gần nhất), kiểm validateState, trả `next` để PlayerDO ghi một lần.
 */
export function executeCommand(stored: State | null, op: string, args: Record<string, unknown>, reqId: string, ctx: CommandContext,
  handlers: Partial<Record<CommandOp, Handler>> = HANDLERS): Executed {
  const refuse = (code: ErrorCode, reason?: string): Executed => ({ reply: { ok: false, code, reason }, next: null });
  if (!isCommandOp(op)) return refuse('unknownOp');
  // Lệnh thư cần cả hộp thư — gọi nhầm đường này là lỗi lập trình, không phải lỗi của người chơi.
  if (isMailOp(op)) return refuse('internal', 'mailOpNeedsMailbox');
  if (!validReqId(reqId)) return refuse('invalid', 'reqId');
  if (stored == null) return refuse('noState');

  const prior = stored.idem.find(e => e.reqId === reqId);
  if (prior != null) {
    if (prior.op !== op) return refuse('invalid', 'reqIdReused');
    return { reply: { ok: true, rev: prior.rev, state: publicState(stored), result: prior.result }, next: null };
  }

  const r = runHandler(op, stored, args, ctx, handlers);
  if ('error' in r) return refuse(r.error, r.reason);
  if (r.state === stored) return { reply: { ok: true, rev: stored.rev, state: publicState(stored), result: r.result }, next: null };

  // Chạm trần tiền là lỗi của yêu cầu (người chơi giàu quá mức), không phải lỗi máy chủ: từ chối, không ghi.
  if (r.state.quyt > MONEY_MAX || r.state.ngoc > MONEY_MAX) return refuse('limit');

  const rev = stored.rev + 1;
  const idem = [...stored.idem, { reqId, op, rev, ...(r.result === undefined ? {} : { result: r.result }) }].slice(-IDEM_MAX);
  const next: State = { ...r.state, rev, idem };
  const bad = validateState(next, ctx.config);
  if (bad != null) return refuse('internal', bad);
  return { reply: { ok: true, rev, state: publicState(next), result: r.result }, next };
}
