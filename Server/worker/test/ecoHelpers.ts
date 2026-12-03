// Đồ nghề chung cho test các lệnh kinh tế (shop / daily / gacha / topup): ngữ cảnh lệnh, chạy một lệnh qua executeCommand, mốc giờ VN.
import assert from 'node:assert/strict';
import { CommandContext, CommandReply, Executed, executeCommand } from '../src/game/economy/commands';
import { DAY_MS, dayStartMs } from '../src/game/economy/clock';
import { economyConfig } from '../src/game/economy/config';
import { State, newState } from '../src/game/economy/state';
import { Rand } from '../src/game/types';
import { T0, seededRand } from './helpers';

export const config = economyConfig();

export const ctxAt = (now: number, rng: Rand = seededRand(1), topUpFree = false): CommandContext =>
  ({ now, rng, config, uid: 'u1', topUpFree });

let reqCounter = 0;
/** Mã reqId mới (đủ dạng 8–64 ký tự). */
export const rid = (): string => `req-${String(++reqCounter).padStart(8, '0')}`;

/** Thời điểm (ms) `h` giờ `m` phút `s` giây `ms` mili giây giờ Việt Nam của ngày yyyy-MM-dd. */
export const vnTime = (day: string, h = 0, m = 0, s = 0, ms = 0): number => dayStartMs(day) + (((h * 60 + m) * 60 + s) * 1000 + ms);

/** Ngày yyyy-MM-dd cộng `n` ngày. */
export function addDays(day: string, n: number): string {
  return new Date(dayStartMs(day) + n * DAY_MS + 7 * 3_600_000).toISOString().slice(0, 10);
}

/** State mới + sửa. */
export function stateWith(patch: Partial<State> = {}): State {
  return { ...newState(config, T0), ...patch };
}

/** Thêm đồ vào kho (kèm nhãn MỚI). */
export function owning(s: State, ...ids: string[]): State {
  return { ...s, items: [...s.items, ...ids], unseen: [...s.unseen, ...ids] };
}

/** Chạy một lệnh, rồi nối state mới (nếu có) để chạy lệnh sau. */
export function run(s: State, op: string, args: Record<string, unknown>, ctx: CommandContext, reqId = rid()): Executed {
  return executeCommand(s, op, args, reqId, ctx);
}

export function okReply(r: CommandReply) {
  assert.equal(r.ok, true, `phải ok, nhận ${JSON.stringify(r)}`);
  return r as Extract<CommandReply, { ok: true }>;
}
export function errCode(r: CommandReply): string {
  assert.equal(r.ok, false, `phải lỗi, nhận ${JSON.stringify(r)}`);
  return (r as Extract<CommandReply, { ok: false }>).code;
}

/** Lệnh thành công → state mới (đã qua kiểm bất biến của executeCommand). */
export function applied(e: Executed): State {
  okReply(e.reply);
  assert.notEqual(e.next, null, 'lệnh phải đổi state');
  return e.next as State;
}

/** Hàm ngẫu nhiên trả lần lượt các giá trị đã cho rồi quay vòng. */
export function sequence(...values: number[]): Rand {
  let i = 0;
  return () => values[i++ % values.length];
}
