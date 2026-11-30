// Mỗi tài khoản một Durable Object: khoá ghép trận + ván online đang chơi (để mở lại game thì vào lại được), cùng bộ đếm
// số lần mở ván một người / phòng (chỉ trong bộ nhớ — lỗi 6.1).
import { DurableObject } from 'cloudflare:workers';
import { Ban, BanState, activeBan, recordViolation } from '../game/bans';
import { OpenCheck, OpenKind, OpenLimiter } from '../game/rateLimit';
import { Env } from './common';

export class PlayerDO extends DurableObject<Env> {
  /**
   * Số lần mở ván một người / phòng gần đây (lỗi 6.1, user chốt 30/11/2026: quá ~10 lần / 10 phút thì 429). Chỉ trong bộ
   * nhớ — không tốn dòng ghi; Durable Object này bị gỡ khỏi bộ nhớ (khoảng 1–2 phút không ai gọi) thì đếm lại từ đầu.
   */
  private readonly opens: Record<OpenKind, OpenLimiter> = { solo: new OpenLimiter(), room: new OpenLimiter() };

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

  /** Worker hỏi trước khi mở ván một người / phòng cho tài khoản này. Được thì tính luôn một lần mở. */
  async allowOpen(kind: OpenKind, now: number): Promise<OpenCheck> {
    return this.opens[kind].allow(now);
  }

  /**
   * Tài khoản vừa bị xoá trên Firebase (POST /v1/account/delete — lỗi 4.3): xoá hết dữ liệu máy chủ giữ theo uid này —
   * khoá ghép trận ('ban') và con trỏ "ván đang chơi" ('match').
   */
  async wipe(): Promise<void> {
    await this.ctx.storage.deleteAll();
  }
}
