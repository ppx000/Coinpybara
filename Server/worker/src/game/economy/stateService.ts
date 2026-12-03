// Phần "đọc → chạy lệnh → ghi" của PlayerDO cho khối `state`, tách khỏi Durable Object để test bằng kho giả (test/commands.test.ts).
// PlayerDO chỉ bọc lại: đưa ctx.storage + hàm ngẫu nhiên an toàn vào. Mọi lệnh đọc MỘT lần (state + dấu xoá), gọi hàm thuần
// `executeCommand`, ghi nhiều nhất MỘT lần, không `await` gì khác ở giữa — Durable Object chạy từng lệnh một nên hai lệnh song song
// không thể cùng đọc một số dư.
import { Rand } from '../types';
import { CMD_LIMIT, CMD_WINDOW_MS, slidingAllow } from '../rateLimit';
import { CommandReply, Handler, CommandOp, executeCommand } from './commands';
import { EconomyConfig, economyConfig } from './config';
import { PublicState, State, deletedStill, newState, publicState, validateState } from './state';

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

  /** GET /v1/state: state hiện tại (không có idem). Chưa có → noState (app gọi initState); tài khoản vừa xoá → deleted. */
  async getState(now: number): Promise<StateReply> {
    const { state, deleted } = await this.load(now);
    if (deleted) return { ok: false, code: 'deleted' };
    if (state == null) return { ok: false, code: 'noState' };
    return { ok: true, rev: state.rev, state: publicState(state) };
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
