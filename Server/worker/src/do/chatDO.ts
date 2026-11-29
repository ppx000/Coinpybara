// Kênh chat Thế giới — một Durable Object duy nhất (tên "world"), bọc WorldChat (src/game/worldChat.ts).
// Kết nối kiểu "ngủ đông": không ai gõ gì thì không tốn tiền. Mỗi tin một lần ghi (giữ 20 tin gần nhất).
//   Nối vào   → { t: 'history', lines }
//   Gửi       ← { t: 'chat', text }
//   Có tin    → { t: 'chat', line }            (gửi cho mọi người đang nối, kể cả người gõ)
//   Gửi nhanh → { t: 'chatError', error: 'tooFast', waitMs }
import { DurableObject } from 'cloudflare:workers';
import { WorldChat, WorldLine } from '../game/worldChat';
import { Env, accept, autoPong, identityFrom, parse, send, sendAll, upgradeResponse, who } from './common';

export class ChatDO extends DurableObject<Env> {
  private chat: WorldChat | null = null;

  constructor(ctx: DurableObjectState, env: Env) {
    super(ctx, env);
    autoPong(ctx);
  }

  private async load(): Promise<WorldChat> {
    if (this.chat == null) this.chat = new WorldChat((await this.ctx.storage.get<WorldLine[]>('lines')) ?? []);
    return this.chat;
  }

  async fetch(req: Request): Promise<Response> {
    const id = identityFrom(req);
    if (id == null) return new Response('missing identity', { status: 400 });
    if (req.headers.get('Upgrade') !== 'websocket') return new Response('expected websocket', { status: 426 });
    const c = await this.load();
    const { client, server } = accept(this.ctx, id);
    send(server, { t: 'history', lines: c.lines });
    return upgradeResponse(client);
  }

  async webSocketMessage(ws: WebSocket, data: string | ArrayBuffer): Promise<void> {
    const id = who(ws);
    const msg = parse(data);
    if (id == null || msg == null || msg.t !== 'chat') return;
    const c = await this.load();
    const r = c.send(id, msg.text, Date.now());
    if (!r.ok) {
      if (r.error === 'tooFast') send(ws, { t: 'chatError', error: 'tooFast', waitMs: r.waitMs });
      return;
    }
    await this.ctx.storage.put('lines', c.lines);
    sendAll(this.ctx, { t: 'chat', line: r.line });
  }

  async webSocketClose(ws: WebSocket, code: number, reason: string): Promise<void> {
    try { ws.close(code, reason); } catch { /* đã đóng */ }
  }
}
