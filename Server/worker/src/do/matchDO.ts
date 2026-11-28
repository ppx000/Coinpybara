// Mỗi ván (online hoặc một người) một Durable Object — bọc MatchHost (src/game/matchHost.ts) vào WebSocket, lưu trữ và hẹn giờ.
import { DurableObject } from 'cloudflare:workers';
import { MatchHost, MatchRecord, MatchSaved } from '../game/matchHost';
import { Env, accept, autoPong, hasOtherSocket, identityFrom, parse, pong, send, sendAll, sendTo, setAlarm, upgradeResponse, who } from './common';

const OUTDATED = { t: 'error', code: 'outdated', message: 'Ván đã kết thúc do máy chủ vừa cập nhật.' };

export class MatchDO extends DurableObject<Env> {
  private host: MatchHost | null = null;
  private loaded = false;
  /** Bản lưu mang phiên bản luật cũ — không phát lại được, xoá ở lần đầu đụng tới. */
  private outdated = false;

  constructor(ctx: DurableObjectState, env: Env) {
    super(ctx, env);
    autoPong(ctx);
  }

  private async load(): Promise<MatchHost | null> {
    if (this.loaded) return this.host;
    const saved = await this.ctx.storage.get<MatchSaved>('m');
    if (saved && MatchHost.outdated(saved)) {
      this.outdated = true;
      this.host = null;
    } else this.host = saved ? MatchHost.load(saved, Math.random) : null;
    if (this.host) {
      for (const ws of this.ctx.getWebSockets()) {
        const id = who(ws);
        if (id) this.host.restoreOnline(id.uid);
      }
    }
    this.loaded = true;
    return this.host;
  }

  /** Ván cũ phiên bản luật khác: báo mọi kết nối, gỡ "ván đang chơi" của từng người, xoá sạch. */
  private async dropOutdated(): Promise<void> {
    const saved = await this.ctx.storage.get<MatchSaved>('m');
    sendAll(this.ctx, OUTDATED);
    for (const ws of this.ctx.getWebSockets()) { try { ws.close(4410, 'outdated'); } catch { /* đã đóng */ } }
    if (saved && saved.rec.mode !== 'solo')
      for (const s of saved.rec.seats)
        if (s.uid) await this.env.PLAYER.get(this.env.PLAYER.idFromName(s.uid)).clearMatch(saved.rec.matchId);
    await this.ctx.storage.deleteAll();
  }

  /** Room / Matchmaker / POST /v1/solo gọi khi mở ván. Gọi lại lần nữa thì bỏ qua. */
  async init(rec: MatchRecord): Promise<void> {
    if (await this.load()) return;
    this.host = MatchHost.create(rec, Date.now(), Math.random);
    await this.flush();
  }

  /** Cho màn Vào lại. */
  async resumeInfo(uid: string): Promise<ReturnType<MatchHost['resumeInfo']>> {
    return (await this.load())?.resumeInfo(uid) ?? null;
  }

  async fetch(req: Request): Promise<Response> {
    const id = identityFrom(req);
    if (id == null) return new Response('missing identity', { status: 400 });
    if (req.headers.get('Upgrade') !== 'websocket') return new Response('expected websocket', { status: 426 });
    const h = await this.load();
    const { client, server } = accept(this.ctx, id);
    if (this.outdated) {
      await this.dropOutdated();
      return upgradeResponse(client);
    }
    if (h == null) {
      send(server, { t: 'error', code: 'notFound', message: 'Không có ván này.' });
      server.close(4404, 'not found');
      return upgradeResponse(client);
    }
    if (h.connect(id.uid, Date.now()) < 0) {
      send(server, { t: 'error', code: 'notInMatch', message: 'Bạn không ngồi trong ván này.' });
      server.close(4403, 'not in match');
      return upgradeResponse(client);
    }
    await this.flush();
    return upgradeResponse(client);
  }

  async webSocketMessage(ws: WebSocket, data: string | ArrayBuffer): Promise<void> {
    const id = who(ws);
    const msg = parse(data);
    const h = await this.load();
    if (this.outdated) { await this.dropOutdated(); return; }
    if (id == null || msg == null || h == null) return;
    const now = Date.now();
    switch (msg.t) {
      case 'ping': pong(ws, msg); return;
      case 'loaded': h.markLoaded(id.uid, now); break;
      case 'pick': h.pick(id.uid, msg.slot, now); break;
      case 'cmd': h.submit(id.uid, msg.cmd, now); break;
      case 'leave':
        h.leave(id.uid, now);
        if (!h.solo) await this.env.PLAYER.get(this.env.PLAYER.idFromName(id.uid)).clearMatch(h.rec.matchId);
        break;
      default: return;
    }
    await this.flush();
  }

  async webSocketClose(ws: WebSocket, code: number, reason: string): Promise<void> {
    try { ws.close(code, reason); } catch { /* đã đóng */ }
    const id = who(ws);
    const h = await this.load();
    if (id == null || h == null || hasOtherSocket(this.ctx, id.uid, ws)) return;
    h.disconnect(id.uid, Date.now());
    // Ván một người: rớt mạng không đổi gì cần lưu (không có bot đánh thay) — khỏi tốn một lần ghi.
    if (h.solo) { h.out = []; return; }
    await this.flush();
  }

  async webSocketError(ws: WebSocket): Promise<void> {
    await this.webSocketClose(ws, 1011, 'error');
  }

  async alarm(): Promise<void> {
    const h = await this.load();
    if (this.outdated) { await this.dropOutdated(); return; }
    if (h == null) return;
    const now = Date.now();
    if (!h.expired(now)) h.tick(now);
    if (h.expired(now)) {
      await this.ctx.storage.deleteAll();
      this.host = null;
      return;
    }
    await this.flush();
  }

  /** Gửi tin MatchHost vừa sinh, xoá "ván đang chơi" khi hết ván (online), lưu, hẹn giờ (chỉ khi đổi). */
  private async flush(): Promise<void> {
    const h = this.host!;
    const out = h.out;
    h.out = [];
    for (const o of out) {
      if (o.to === 'all') sendAll(this.ctx, o.msg);
      else {
        const uid = h.uidOf(o.to);
        if (uid) sendTo(this.ctx, uid, o.msg);
      }
    }
    if (h.justEnded) {
      h.justEnded = false;
      if (!h.solo)
        for (const s of h.rec.seats)
          if (s.uid) await this.env.PLAYER.get(this.env.PLAYER.idFromName(s.uid)).clearMatch(h.rec.matchId);
    }
    await this.ctx.storage.put('m', h.save());
    await setAlarm(this.ctx, h.nextWake());
  }
}
