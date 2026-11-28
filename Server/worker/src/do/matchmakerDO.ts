// Ghép bàn — một Durable Object chung ("global") bọc Matchmaker (src/game/matchmaker.ts).
import { DurableObject } from 'cloudflare:workers';
import { MmEffect, MmMember, MmState, Matchmaker, expelledMsg } from '../game/matchmaker';
import { Env, accept, hasOtherSocket, identityFrom, newSeed, parse, pong, send, sendTo, setAlarm, upgradeResponse, who, autoPong } from './common';

export class MatchmakerDO extends DurableObject<Env> {
  constructor(ctx: DurableObjectState, env: Env) {
    super(ctx, env);
    autoPong(ctx);
  }

  private mm: Matchmaker | null = null;

  private async load(): Promise<Matchmaker> {
    if (this.mm == null) {
      const s = await this.ctx.storage.get<MmState>('mm');
      this.mm = new Matchmaker(s ?? { tickets: {}, tables: [] }, Math.random);
    }
    return this.mm;
  }

  /** Phòng chờ gọi khi XUẤT PHÁT còn ghế trống. Trả mã vé để cả phòng kết nối vào. */
  async enqueueGroup(code: string, size: number, members: MmMember[]): Promise<string> {
    const mm = await this.load();
    const id = mm.enqueueGroup(code, size, members, Date.now());
    await this.flush();
    return id;
  }

  async fetch(req: Request): Promise<Response> {
    const id = identityFrom(req);
    if (id == null) return new Response('missing identity', { status: 400 });
    if (req.headers.get('Upgrade') !== 'websocket') return new Response('expected websocket', { status: 426 });
    await this.load();
    const { client } = accept(this.ctx, id);
    return upgradeResponse(client);
  }

  async webSocketMessage(ws: WebSocket, data: string | ArrayBuffer): Promise<void> {
    const id = who(ws);
    const msg = parse(data);
    if (id == null || msg == null) return;
    const mm = await this.load();
    const now = Date.now();
    switch (msg.t) {
      case 'ping': pong(ws, msg); return;
      case 'queue': {
        const ban = await this.env.PLAYER.get(this.env.PLAYER.idFromName(id.uid)).currentBan(now);
        if (ban) { send(ws, { t: 'banned', ban }); return; }
        mm.queue(id, Number(msg.size), now);
        break;
      }
      case 'join':
        if (!mm.join(id.uid, String(msg.ticketId), now)) {
          send(ws, { t: 'error', code: 'ticket', message: 'Vé ghép bàn không còn.' });
          return;
        }
        break;
      case 'ready': mm.ready(id.uid, now); break;
      case 'cancel': mm.cancel(id.uid, now); break;
      case 'abandon': mm.abandon(id.uid, now); break;
      default: return;
    }
    await this.flush();
  }

  async webSocketClose(ws: WebSocket, code: number, reason: string): Promise<void> {
    try { ws.close(code, reason); } catch { /* đã đóng */ }
    const id = who(ws);
    if (id == null || hasOtherSocket(this.ctx, id.uid, ws)) return;
    (await this.load()).disconnect(id.uid, Date.now());
    await this.flush();
  }

  async webSocketError(ws: WebSocket): Promise<void> {
    await this.webSocketClose(ws, 1011, 'error');
  }

  async alarm(): Promise<void> {
    (await this.load()).tick(Date.now());
    await this.flush();
  }

  private async flush(): Promise<void> {
    const mm = this.mm!;
    const effects = mm.effects;
    mm.effects = [];
    for (const e of effects) await this.apply(e);
    await this.ctx.storage.put('mm', mm.state);
    await setAlarm(this.ctx, mm.nextWake());
  }

  private async apply(e: MmEffect): Promise<void> {
    const now = Date.now();
    switch (e.kind) {
      case 'send':
        sendTo(this.ctx, e.uid, e.msg);
        return;
      case 'expel': {
        const ban = e.violation ? await this.env.PLAYER.get(this.env.PLAYER.idFromName(e.uid)).violation(now) : null;
        sendTo(this.ctx, e.uid, expelledMsg(e.reason, ban));
        return;
      }
      case 'createMatch':
        await this.env.MATCH.get(this.env.MATCH.idFromName(e.matchId)).init({ matchId: e.matchId, seed: newSeed(), seats: e.seats, createdAt: now });
        for (const s of e.seats) if (s.uid) await this.env.PLAYER.get(this.env.PLAYER.idFromName(s.uid)).setMatch(e.matchId);
        return;
      case 'roomBack':
        await this.env.ROOM.get(this.env.ROOM.idFromName(e.code)).back();
        return;
      case 'roomMatched':
        await this.env.ROOM.get(this.env.ROOM.idFromName(e.code)).matched();
        return;
    }
  }
}
