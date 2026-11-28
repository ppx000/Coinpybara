// Phòng chờ — mỗi mã phòng một Durable Object, bọc RoomLogic (src/game/room.ts).
import { DurableObject } from 'cloudflare:workers';
import { RoomEffect, RoomLogic, RoomState } from '../game/room';
import { Identity } from '../game/types';
import { Env, accept, closeAll, hasOtherSocket, identityFrom, newSeed, parse, pong, send, sendTo, setAlarm, upgradeResponse, who, autoPong } from './common';

export class RoomDO extends DurableObject<Env> {
  constructor(ctx: DurableObjectState, env: Env) {
    super(ctx, env);
    autoPong(ctx);
  }

  private room: RoomLogic | null = null;
  private loaded = false;

  private async load(): Promise<RoomLogic | null> {
    if (!this.loaded) {
      const s = await this.ctx.storage.get<RoomState>('room');
      this.room = s ? new RoomLogic(s, Math.random) : null;
      this.loaded = true;
    }
    return this.room;
  }

  /** Worker gọi khi mở phòng với mã ngẫu nhiên. false = mã đang có phòng, Worker thử mã khác. */
  async create(code: string, host: Identity): Promise<boolean> {
    if (await this.load()) return false;
    this.room = RoomLogic.create(code, host, Date.now(), Math.random);
    await this.flush();
    return true;
  }

  /** Matchmaker báo: ghép không thành / huỷ ghép → về lại phòng. Ai đã thoát hẳn thì coi như rời phòng. */
  async back(): Promise<void> {
    const r = await this.load();
    if (r == null) return;
    r.back(Date.now());
    for (const p of [...r.state.players])
      if (!p.isBot && this.ctx.getWebSockets(p.id).length === 0) r.leave(p.id);
    await this.flush();
  }

  /** Matchmaker báo: nhóm của phòng đã vào ván → phòng giải tán. */
  async matched(): Promise<void> {
    const r = await this.load();
    if (r == null) return;
    r.matched();
    await this.flush();
  }

  async fetch(req: Request): Promise<Response> {
    const id = identityFrom(req);
    if (id == null) return new Response('missing identity', { status: 400 });
    if (req.headers.get('Upgrade') !== 'websocket') return new Response('expected websocket', { status: 426 });
    const r = await this.load();
    const { client, server } = accept(this.ctx, id);
    if (r == null) {
      send(server, { t: 'joined', result: 'NotFound' });
      server.close(4404, 'not found');
      return upgradeResponse(client);
    }
    const result = r.join(id);
    await this.flush();
    if (result !== 'Ok') server.close(4403, result);
    return upgradeResponse(client);
  }

  async webSocketMessage(ws: WebSocket, data: string | ArrayBuffer): Promise<void> {
    const id = who(ws);
    const msg = parse(data);
    const r = await this.load();
    if (id == null || msg == null || r == null) return;
    switch (msg.t) {
      case 'ping': pong(ws, msg); return;
      case 'seats': r.setSeatCount(id.uid, Number(msg.count)); break;
      case 'addBot': r.addBot(id.uid); break;
      case 'removeBot': r.removeBot(id.uid, String(msg.id)); break;
      case 'kick': r.kick(id.uid, String(msg.id)); break;
      case 'ready': r.setReady(id.uid, msg.ready === true); break;
      case 'chat': r.chat(id.uid, msg.text); break;
      case 'start': {
        // Khoá ghép trận chặn cả Lập đội: có người đang bị khoá thì không xuất phát.
        const now = Date.now();
        for (const p of r.state.players) {
          if (p.isBot) continue;
          if (await this.env.PLAYER.get(this.env.PLAYER.idFromName(p.id)).currentBan(now)) {
            send(ws, { t: 'error', code: 'banned', message: `${p.name} đang bị khoá ghép trận.` });
            return;
          }
        }
        r.start(id.uid);
        break;
      }
      case 'leave':
        r.leave(id.uid);
        await this.flush();
        closeAll(this.ctx, id.uid, 1000, 'left');
        return;
      default: return;
    }
    await this.flush();
  }

  async webSocketClose(ws: WebSocket, code: number, reason: string): Promise<void> {
    try { ws.close(code, reason); } catch { /* đã đóng */ }
    const id = who(ws);
    const r = await this.load();
    // Đang ở màn ghép bàn thì vẫn giữ chỗ trong phòng (ghép không thành sẽ về lại phòng).
    if (id == null || r == null || r.state.departed || hasOtherSocket(this.ctx, id.uid, ws)) return;
    r.leave(id.uid);
    await this.flush();
  }

  async webSocketError(ws: WebSocket): Promise<void> {
    await this.webSocketClose(ws, 1011, 'error');
  }

  async alarm(): Promise<void> {
    const r = await this.load();
    if (r == null) return;
    r.tick(Date.now());
    await this.flush();
  }

  private async flush(): Promise<void> {
    const r = this.room;
    if (r == null) return;
    const effects = r.effects;
    r.effects = [];
    for (const e of effects) {
      if (await this.apply(r, e)) {
        // Phòng giải tán.
        closeAll(this.ctx, null, 1000, 'room closed');
        await this.ctx.storage.deleteAll();
        this.room = null;
        return;
      }
    }
    await this.ctx.storage.put('room', r.state);
    await setAlarm(this.ctx, r.nextWake());
  }

  /** true = phòng giải tán. */
  private async apply(r: RoomLogic, e: RoomEffect): Promise<boolean> {
    switch (e.kind) {
      case 'send':
        sendTo(this.ctx, e.uid, e.msg);
        return false;
      case 'drop':
        closeAll(this.ctx, e.uid, 4001, 'kicked');
        return false;
      case 'enqueueGroup': {
        const mm = this.env.MATCHMAKER.get(this.env.MATCHMAKER.idFromName('global'));
        const ticketId = await mm.enqueueGroup(r.state.code, e.size, e.members);
        for (const p of r.state.players) if (!p.isBot) sendTo(this.ctx, p.id, { t: 'goMatchmaking', ticketId, tableSize: e.size });
        return false;
      }
      case 'createMatch':
        await this.env.MATCH.get(this.env.MATCH.idFromName(e.matchId)).init({ matchId: e.matchId, seed: newSeed(), seats: e.seats, createdAt: Date.now() });
        for (const s of e.seats) if (s.uid) await this.env.PLAYER.get(this.env.PLAYER.idFromName(s.uid)).setMatch(e.matchId);
        return false;
      case 'close':
        return true;
    }
  }
}
