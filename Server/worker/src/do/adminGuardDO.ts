// Chặn đoán mật khẩu trang quản trị — MỘT Durable Object duy nhất (tên "global"), SQLite. Đếm chung mọi máy chủ; phần tính ở
// src/game/adminGuard.ts (hàm thuần). Chỉ ghi khi có lần đăng nhập SAI (đăng nhập đúng không tốn dòng ghi).
import { DurableObject } from 'cloudflare:workers';
import { GuardCheck, GuardState, emptyGuard, guardCheck, guardFail } from '../game/adminGuard';
import { Env } from './common';

const KEY = 'g';

export class AdminGuardDO extends DurableObject<Env> {
  private state: GuardState | null = null;

  private async load(): Promise<GuardState> {
    this.state ??= (await this.ctx.storage.get<GuardState>(KEY)) ?? emptyGuard();
    return this.state;
  }

  /** `ip` có đang bị khoá đăng nhập không. */
  async check(ip: string, now: number): Promise<GuardCheck> {
    return guardCheck(await this.load(), ip, now);
  }

  /** Ghi một lần đăng nhập sai của `ip`. */
  async fail(ip: string, now: number): Promise<void> {
    const next = guardFail(await this.load(), ip, now);
    this.state = next;
    await this.ctx.storage.put(KEY, next);
  }
}
