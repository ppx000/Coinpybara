// Mỗi tài khoản một Durable Object: khoá ghép trận + ván online đang chơi (để mở lại game thì vào lại được), hồ sơ người
// chơi lưu hộ (Quýt, Ngọc, đồ, tiến độ — 01/12/2026), phiên máy đang dùng tài khoản (mỗi lúc một máy — src/game/session.ts,
// kết nối WebSocket /v1/session), cùng bộ đếm số lần mở ván một người / phòng (chỉ trong bộ nhớ — lỗi 6.1).
import { DurableObject } from 'cloudflare:workers';
import { Ban, BanState, activeBan, recordViolation } from '../game/bans';
import { OpenCheck, OpenKind, OpenLimiter } from '../game/rateLimit';
import { Profile, PutResult, StoredProfile, applyPut } from '../game/profile';
import { CLOSE_KICKED, CLOSE_KICKED_REASON, onSessionConnect, sessionAllowed, validSessionId } from '../game/session';
import { Env, autoPong, identityFrom, send, upgradeResponse } from './common';

const PROFILE_KEY = 'profile';
const SESSION_KEY = 'session';

export class PlayerDO extends DurableObject<Env> {
  /**
   * Số lần mở ván một người / phòng gần đây (lỗi 6.1, user chốt 30/11/2026: quá ~10 lần / 10 phút thì 429). Chỉ trong bộ
   * nhớ — không tốn dòng ghi; Durable Object này bị gỡ khỏi bộ nhớ (khoảng 1–2 phút không ai gọi) thì đếm lại từ đầu.
   */
  private readonly opens: Record<OpenKind, OpenLimiter> = { solo: new OpenLimiter(), room: new OpenLimiter() };

  constructor(ctx: DurableObjectState, env: Env) {
    super(ctx, env);
    // Máy gửi "ping" mỗi 4 s: Cloudflare tự trả "pong", không đánh thức Durable Object (kết nối phiên rảnh thì không tốn).
    autoPong(ctx);
  }

  /**
   * WebSocket /v1/session?sid=<mã phiên>&claim=1|0 (worker đã kiểm vé). Nối được thì gửi { t: 'session', ok: true };
   * bị đẩy ra thì { t: 'kicked' } rồi đóng 4409.
   */
  async fetch(req: Request): Promise<Response> {
    if (identityFrom(req) == null) return new Response('missing identity', { status: 400 });
    if (req.headers.get('Upgrade') !== 'websocket') return new Response('expected websocket', { status: 426 });
    const url = new URL(req.url);
    const sid = url.searchParams.get('sid');
    if (!validSessionId(sid)) return new Response('bad session id', { status: 400 });

    const d = onSessionConnect(await this.ctx.storage.get<string>(SESSION_KEY), sid, url.searchParams.get('claim') === '1');
    if (d.store) await this.ctx.storage.put(SESSION_KEY, d.store);

    const pair = new WebSocketPair();
    const [client, server] = Object.values(pair) as [WebSocket, WebSocket];
    this.ctx.acceptWebSocket(server, [sid]);
    if (d.kickOthers) {
      const mine = new Set(this.ctx.getWebSockets(sid));
      for (const ws of this.ctx.getWebSockets()) if (!mine.has(ws)) kick(ws);
    }
    if (d.kickSelf) kick(server);
    else send(server, { t: 'session', ok: true });
    return upgradeResponse(client);
  }

  async webSocketMessage(): Promise<void> {
    // Máy không gửi gì ngoài "ping" (tự trả lời) — bỏ qua.
  }

  async webSocketClose(ws: WebSocket, code: number, reason: string): Promise<void> {
    try { ws.close(code, reason); } catch { /* đã đóng */ }
  }

  /** Yêu cầu mang mã phiên này có được làm không (worker hỏi trước khi lưu hồ sơ, mở ván, phòng, ghép bàn). */
  async sessionOk(sid: string): Promise<boolean> {
    return sessionAllowed(await this.ctx.storage.get<string>(SESSION_KEY), sid);
  }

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

  /** Hồ sơ lưu hộ (src/game/profile.ts). Chưa có → rev 0, profile null. */
  async getProfile(): Promise<StoredProfile> {
    return (await this.ctx.storage.get<StoredProfile>(PROFILE_KEY)) ?? { rev: 0, profile: null };
  }

  /** Ghi hồ sơ đã kiểm, chỉ khi máy gửi dựa trên đúng bản đang cất (applyPut). */
  async putProfile(baseRev: number, profile: Profile): Promise<PutResult> {
    const { result, next } = applyPut(await this.getProfile(), baseRev, profile);
    if (next) await this.ctx.storage.put(PROFILE_KEY, next);
    return result;
  }

  /**
   * Tài khoản vừa bị xoá trên Firebase (POST /v1/account/delete — lỗi 4.3): xoá hết dữ liệu máy chủ giữ theo uid này —
   * khoá ghép trận ('ban'), con trỏ "ván đang chơi" ('match'), hồ sơ lưu hộ ('profile') và phiên ('session').
   */
  async wipe(): Promise<void> {
    await this.ctx.storage.deleteAll();
  }
}

function kick(ws: WebSocket): void {
  send(ws, { t: 'kicked' });
  try { ws.close(CLOSE_KICKED, CLOSE_KICKED_REASON); } catch { /* đã đóng */ }
}
