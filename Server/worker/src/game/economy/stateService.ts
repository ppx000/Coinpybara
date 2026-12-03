// Phần "đọc → chạy lệnh → ghi" của PlayerDO cho khối `state`, tách khỏi Durable Object để test bằng kho giả (test/commands.test.ts).
// PlayerDO chỉ bọc lại: đưa ctx.storage + hàm ngẫu nhiên an toàn vào. Mọi lệnh đọc MỘT lần (state + dấu xoá), gọi hàm thuần
// `executeCommand`, ghi nhiều nhất MỘT lần, không `await` gì khác ở giữa — Durable Object chạy từng lệnh một nên hai lệnh song song
// không thể cùng đọc một số dư.
import { Rand } from '../types';
import { CMD_LIMIT, CMD_WINDOW_MS, slidingAllow } from '../rateLimit';
import { recordVisit } from './achievements';
import { CommandReply, Handler, CommandOp, executeCommand } from './commands';
import { EconomyConfig, economyConfig } from './config';
import { alreadyCredited, creditMatch } from './credit';
import { SeatStats } from './matchStats';
import { prepareQuest } from './questStat';
import { PublicState, State, deletedStill, newState, publicState, validateState } from './state';
import { onboardingDone, recordTutorialResult } from './tutorialProgress';

export const STATE_KEY = 'state';
/** Lúc xoá tài khoản (ms). Còn hạn DELETED_KEEP_MS thì state / lệnh / init bị từ chối `deleted`. */
export const DELETED_KEY = 'deleted';

/** Phần tối thiểu của ctx.storage mà dịch vụ này dùng (DurableObjectStorage khớp sẵn). */
export interface KvStore {
  get<T = unknown>(keys: string[]): Promise<Map<string, T>>;
  put<T>(key: string, value: T): Promise<void>;
  delete(key: string): Promise<boolean>;
}

/** Trả lời của getState / initState (command trả CommandReply). */
export type StateReply =
  | { ok: true; rev: number; state: PublicState; created?: boolean }
  | { ok: false; code: 'noState' | 'deleted' | 'internal'; reason?: string };

export class StateService {
  /** Lúc nhận các lệnh gần đây (CMD_WINDOW_MS) — chỉ trong bộ nhớ như bộ đếm mở ván, không tốn dòng ghi. */
  private cmdTimes: number[] = [];

  constructor(
    private readonly kv: KvStore,
    private readonly rng: Rand,
    private readonly config: EconomyConfig = economyConfig(),
    private readonly handlers?: Partial<Record<CommandOp, Handler>>,
  ) {}

  /** Đọc state + dấu xoá trong MỘT lần đọc. Dấu quá hạn thì dọn (hiếm). */
  private async load(now: number): Promise<{ state: State | null; deleted: boolean }> {
    const got = await this.kv.get<unknown>([STATE_KEY, DELETED_KEY]);
    const at = got.get(DELETED_KEY) as number | undefined;
    const deleted = deletedStill(at, now);
    if (at != null && !deleted) await this.kv.delete(DELETED_KEY);
    return { state: (got.get(STATE_KEY) as State | undefined) ?? null, deleted };
  }

  /**
   * GET /v1/state: state hiện tại (không có phần chỉ máy chủ dùng). Chưa có → noState (app gọi initState); tài khoản vừa xoá → deleted.
   * LẦN ĐẦU MỖI NGÀY giờ Việt Nam là một lần GHI (quyết định 12): ghi ngày ghé + chuỗi ngày (AchievementService.RecordVisit) và làm mới
   * nhiệm vụ Hằng ngày sang ngày mới (QuestService.Prepare) — trong cùng lần đọc-ghi, rev + 1. Các lần sau trong ngày không ghi gì.
   */
  async getState(now: number): Promise<StateReply> {
    const { state, deleted } = await this.load(now);
    if (deleted) return { ok: false, code: 'deleted' };
    if (state == null) return { ok: false, code: 'noState' };

    const quest = prepareQuest(state.quest, now);
    const visited = recordVisit(quest === state.quest ? state : { ...state, quest }, now);
    if (visited === state) return { ok: true, rev: state.rev, state: publicState(state) };
    const next: State = { ...visited, rev: state.rev + 1 };
    const bad = validateState(next, this.config);
    if (bad != null) {
      console.error(`[state] ghi ngày ghé làm state hỏng, chưa ghi: ${bad}`);
      return { ok: false, code: 'internal', reason: bad };
    }
    await this.kv.put(STATE_KEY, next);
    return { ok: true, rev: next.rev, state: publicState(next) };
  }

  /**
   * Quyết định 13: được vào hàng ghép bàn / phòng chờ online chưa. Tài khoản CHƯA có state (bản app cũ, chưa chuyển sang máy chủ giữ
   * dữ liệu) thì được; có state mà chưa xong Hướng dẫn màn 1–3 thì không.
   */
  async onlineAllowed(now: number): Promise<boolean> {
    const { state } = await this.load(now);
    return state == null || onboardingDone(state);
  }

  /**
   * Ván xong: tính vào nhiệm vụ / thành tựu / hạng của tài khoản này (MatchDO.recordHistory → PlayerDO.creditMatch). Một lần đọc, một lần
   * ghi. Tài khoản chưa có state (chưa chuyển sang bản mới) hoặc vừa xoá: bỏ qua, không lỗi. Cùng matchId báo lại: không tính hai lần.
   */
  async creditMatch(matchId: string, stats: SeatStats, now: number): Promise<'credited' | 'duplicate' | 'noState' | 'deleted' | 'internal'> {
    const { state, deleted } = await this.load(now);
    if (deleted) return 'deleted';
    if (state == null) return 'noState';
    if (alreadyCredited(state, matchId)) return 'duplicate';
    const next: State = { ...creditMatch(state, this.config, matchId, stats, now), rev: state.rev + 1 };
    const bad = validateState(next, this.config);
    if (bad != null) {
      console.error(`[state] tính ván ${matchId} làm state hỏng, chưa ghi: ${bad}`);
      return 'internal';
    }
    await this.kv.put(STATE_KEY, next);
    return 'credited';
  }

  /** Ván Hướng dẫn xong (MatchDO → PlayerDO.tutorialResult): cất kết quả, màn tốt nghiệp thua thì ghi lần thua. Quy tắc như creditMatch. */
  async tutorialResult(r: { matchId: string; level: number; won: boolean; lost: boolean; at: number }, now: number):
    Promise<'recorded' | 'duplicate' | 'noState' | 'deleted' | 'internal'> {
    const { state, deleted } = await this.load(now);
    if (deleted) return 'deleted';
    if (state == null) return 'noState';
    const after = recordTutorialResult(state, this.config, r);
    if (after === state) return 'duplicate';
    const next: State = { ...after, rev: state.rev + 1 };
    const bad = validateState(next, this.config);
    if (bad != null) {
      console.error(`[state] kết quả Hướng dẫn ${r.matchId} làm state hỏng, chưa ghi: ${bad}`);
      return 'internal';
    }
    await this.kv.put(STATE_KEY, next);
    return 'recorded';
  }

  /**
   * POST /v1/account/init: tạo state cho tài khoản mới (sau màn Đặt tên). Làm lại thì trả state đang có (created: false) —
   * không bao giờ ghi đè. Tài khoản vừa xoá (trong DELETED_KEEP_MS) thì từ chối `deleted`. Tài khoản chỉ có state qua đường
   * này (không chuyển hồ sơ cũ — user chốt 03/12/2026).
   */
  async initState(now: number): Promise<StateReply> {
    const { state, deleted } = await this.load(now);
    if (deleted) return { ok: false, code: 'deleted' };
    if (state != null) return { ok: true, rev: state.rev, state: publicState(state), created: false };
    const fresh = newState(this.config, now);
    const bad = validateState(fresh, this.config);
    if (bad != null) {
      console.error(`[state] newState không qua kiểm bất biến: ${bad}`);
      return { ok: false, code: 'internal', reason: bad };
    }
    await this.kv.put(STATE_KEY, fresh);
    return { ok: true, rev: fresh.rev, state: publicState(fresh), created: true };
  }

  /**
   * POST /v1/cmd/<op>: MỘT lệnh của tài khoản `uid` (index.ts truyền từ vé đã kiểm). `topUpFree` = biến TOPUP_FREE = "1".
   * Chốt tốc độ (CMD_LIMIT / CMD_WINDOW_MS) → đọc → `executeCommand` (kiểm reqId, chạy lệnh, kiểm
   * bất biến) → ghi một lần. Lệnh bị từ chối / không đổi gì thì không ghi.
   */
  async command(op: string, args: Record<string, unknown>, reqId: string, now: number, uid: string, topUpFree = false): Promise<CommandReply> {
    const rate = slidingAllow(this.cmdTimes, now, CMD_LIMIT, CMD_WINDOW_MS);
    this.cmdTimes = rate.times;
    if (!rate.check.ok) return { ok: false, code: 'tooMany', retryAfterMs: rate.check.retryAfterMs };

    const { state, deleted } = await this.load(now);
    if (deleted) return { ok: false, code: 'deleted' };
    const { reply, next } = executeCommand(state, op, args, reqId, { now, rng: this.rng, config: this.config, uid, topUpFree }, this.handlers);
    if (!reply.ok && reply.code === 'internal') console.error(`[state] lệnh ${op} làm state hỏng, chưa ghi: ${reply.reason}`);
    if (next != null) await this.kv.put(STATE_KEY, next);
    return reply;
  }

  /**
   * Tài khoản vừa bị xoá (PlayerDO.wipe gọi SAU khi xoá sạch): ghi dấu 'deleted' để vé đăng nhập cũ (còn hạn ~1 giờ) không tạo
   * lại state / gửi lệnh (lỗi #23). Dấu tự hết hạn sau DELETED_KEEP_MS (dọn lúc đọc, không cần hẹn giờ).
   */
  async markDeleted(now: number): Promise<void> {
    await this.kv.put(DELETED_KEY, now);
  }
}
