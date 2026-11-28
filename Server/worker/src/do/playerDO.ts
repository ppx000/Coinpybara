// Mỗi tài khoản một Durable Object: khoá ghép trận + ván online đang chơi (để mở lại game thì vào lại được).
import { DurableObject } from 'cloudflare:workers';
import { Ban, BanState, activeBan, recordViolation } from '../game/bans';
import { Env } from './common';

export class PlayerDO extends DurableObject<Env> {
  async status(now: number): Promise<{ ban: Ban | null; matchId: string | null }> {
    return { ban: await this.currentBan(now), matchId: (await this.ctx.storage.get<string>('match')) ?? null };
  }

  async currentBan(now: number): Promise<Ban | null> {
    return activeBan(await this.ctx.storage.get<BanState>('ban'), now);
  }

  /** Ghi một lần từ chối ghép trận, trả mức khoá mới. */
  async violation(now: number): Promise<Ban> {
    const s = recordViolation(await this.ctx.storage.get<BanState>('ban'), now);
    await this.ctx.storage.put('ban', s);
    return { level: s.level, until: s.until };
  }

  async setMatch(matchId: string): Promise<void> {
    await this.ctx.storage.put('match', matchId);
  }

  /** Chỉ xoá nếu đúng ván đó (ván cũ xong muộn không xoá mất ván mới). */
  async clearMatch(matchId: string): Promise<void> {
    if ((await this.ctx.storage.get<string>('match')) === matchId) await this.ctx.storage.delete('match');
  }
}
