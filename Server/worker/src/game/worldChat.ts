// Kênh chat Thế giới ở màn hình chính (user chốt 29/11/2026): ai đang mở màn hình chính đều thấy và gõ được; vào là
// nhận 20 tin gần nhất; mỗi người 1 tin / 3 giây, tối đa 100 ký tự; từ cấm đổi thành ***.
// TypeScript thuần — Durable Object ChatDO (src/do/chatDO.ts) bọc lại, test được không cần Cloudflare.
import { cleanChat } from './chatFilter';
import { Identity } from './types';

export const WORLD_HISTORY = 20;
export const WORLD_MIN_GAP_MS = 3_000;
export const WORLD_MAX_CHARS = 100;

export interface WorldLine {
  whoId: string;
  who: string;
  text: string;
  /** Giờ máy chủ (ms). */
  at: number;
}

export type WorldSendResult =
  | { ok: true; line: WorldLine }
  | { ok: false; error: 'tooFast'; waitMs: number }
  | { ok: false; error: 'empty' };

export class WorldChat {
  /** Lần gửi gần nhất của từng người — chỉ trong bộ nhớ (Durable Object ngủ đông thì quên: cùng lắm lọt thêm 1 tin). */
  private readonly lastSent = new Map<string, number>();

  constructor(public lines: WorldLine[] = []) {}

  send(who: Identity, text: unknown, now: number): WorldSendResult {
    const last = this.lastSent.get(who.uid);
    if (last != null && now - last < WORLD_MIN_GAP_MS) return { ok: false, error: 'tooFast', waitMs: WORLD_MIN_GAP_MS - (now - last) };
    const t = cleanChat(text, WORLD_MAX_CHARS);
    if (t == null) return { ok: false, error: 'empty' };
    this.lastSent.set(who.uid, now);
    const line: WorldLine = { whoId: who.uid, who: who.name, text: t, at: now };
    this.lines.push(line);
    while (this.lines.length > WORLD_HISTORY) this.lines.shift();
    return { ok: true, line };
  }
}
