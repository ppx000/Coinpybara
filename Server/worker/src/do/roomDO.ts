// Phòng chờ — mỗi mã phòng một Durable Object, bọc RoomLogic (src/game/room.ts).
// Lưu trữ: 'room' = trạng thái phòng + mã deploy lúc ghi (src/game/deploy.ts).
import { DurableObject } from 'cloudflare:workers';
import { GONE_KEY, deployId, staleDeploy } from '../game/deploy';
import { RateLimiter } from '../game/rateLimit';
import { RoomEffect, RoomLogic, RoomState } from '../game/room';
import { SaveGate, putIfChanged } from '../game/saveGate';
import { Identity } from '../game/types';
import { Env, accept, closeAll, goneForUpdate, hasOtherSocket, identityFrom, markGoneForUpdate, newSeed, parse, pong, send, sendTo, setAlarm, tooFast, upgradeResponse, who, autoPong } from './common';

/** Khoá 'room': trạng thái phòng + mã deploy lúc ghi. */
type Stored = RoomState & { deploy?: string };

export class RoomDO extends DurableObject<Env> {
  private readonly deploy: string;

  constructor(ctx: DurableObjectState, env: Env) {
    super(ctx, env);
    autoPong(ctx);
    this.deploy = deployId(env.CF_VERSION_METADATA);
  }

  private room: RoomLogic | null = null;
  private loaded = false;
  /** Các lần flush chạy nối đuôi nhau (lỗi 3.5): lần sau chờ lần trước xong hẳn. */
  private flushing: Promise<void> = Promise.resolve();
  /** Khoá 'room' chỉ ghi khi đổi (lỗi 6.1): chat, bấm lại đúng trạng thái cũ, nối lại… không tốn dòng ghi. */
  private readonly gate = new SaveGate();
  /** Chốt tốc độ tin của từng người (lỗi 6.1) — trong bộ nhớ. */
  private readonly flood = new RateLimiter();

  private async load(): Promise<RoomLogic | null> {
    if (!this.loaded) {
      const s = await this.ctx.storage.get<Stored>('room');
      this.loaded = true;
      if (s && staleDeploy(s.deploy, this.deploy)) await this.dropStale(s);
      else {
        this.room = s ? new RoomLogic(s, Math.random) : null;
        this.gate.loaded(s);
      }
    }
    return this.room;
  }

  /**
   * Phòng của bản deploy trước (user chốt 30/11/2026: mỗi lần deploy xoá mọi phòng): báo mọi người trong phòng
   * 'closed' lý do 'Update', đóng mọi kết nối, xoá sạch — để lại dấu GONE_KEY (src/game/deploy.ts) cho người nối lại sau.
   */
  private async dropStale(s: Stored): Promise<void> {
    const old = new RoomLogic(s, Math.random);
    old.closeForUpdate();
    for (const e of old.effects) if (e.kind === 'send') sendTo(this.ctx, e.uid, e.msg);
    closeAll(this.ctx, null, 4410, 'update');
    await this.ctx.storage.deleteAll();
    this.gate.reset();
    await markGoneForUpdate(this.ctx, Date.now());
  }

  /** Worker gọi khi mở phòng với mã ngẫu nhiên. false = mã đang có phòng, Worker thử mã khác. */
  async create(code: string, host: Identity): Promise<boolean> {
    if (await this.load()) return false;
    // Mã này vừa có phòng bị xoá vì cập nhật: phòng mới thay chỗ, bỏ dấu (hẹn giờ do flush đặt lại).
    await this.ctx.storage.delete(GONE_KEY);
    this.room = RoomLogic.create(code, host, Date.now(), Math.random);
    await this.flush();
    return true;
  }

  /**
   * Matchmaker báo: ghép không thành / huỷ ghép → về lại phòng. Ai không còn kết nối phòng thì vẫn giữ ghế, đánh dấu
   * rớt mạng (user chốt 30/11/2026 — trước đây bị gỡ khỏi phòng).
   */
  async back(): Promise<void> {
    const r = await this.load();
    if (r == null) return;
    const now = Date.now();
    r.back(now);
    for (const p of r.state.players)
      if (!p.isBot && !this.ctx.getWebSockets(p.id).some(ws => ws.readyState === WebSocket.OPEN)) r.disconnect(p.id, now);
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
    // Nhận kết nối TRƯỚC khi nạp: phòng thuộc bản deploy cũ thì người có ghế nối lại cũng nhận 'closed' (Update).
    const { client, server } = accept(this.ctx, id);
    const r = await this.load();
    if (r == null) {
      // Phòng vừa bị xoá vì máy chủ cập nhật (lỗi soát Unity #2): người nối lại sau cũng nhận đúng lý do 'Update'.
      if (await goneForUpdate(this.ctx, Date.now())) {
        send(server, { t: 'closed', reason: 'Update' });
        try { server.close(4410, 'update'); } catch { /* vừa bị đóng cùng phòng cũ */ }
        return upgradeResponse(client);
      }
      send(server, { t: 'joined', result: 'NotFound' });
      try { server.close(4404, 'not found'); } catch { /* vừa bị đóng cùng phòng cũ */ }
      return upgradeResponse(client);
    }
    // ?rejoin=1: máy đang NỐI LẠI phòng của mình (không phải vào mới) — không còn ghế thì không được vào lại (#49).
    const result = r.join(id, new URL(req.url).searchParams.get('rejoin') === '1');
    await this.flush();
    if (result !== 'Ok') server.close(4403, result);
    return upgradeResponse(client);
  }

  async webSocketMessage(ws: WebSocket, data: string | ArrayBuffer): Promise<void> {
    if (tooFast(this.ctx, this.flood, ws, Date.now())) return;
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
      case 'start':
        // Kiểm chủ phòng + sẵn sàng TRƯỚC khi kiểm khoá (lỗi 3.10: đỡ gọi PlayerDO cho lần bấm không có tác dụng).
        if (!r.canStart(id.uid)) return;
        // Cả lần XUẤT PHÁT (kiểm khoá → start → gọi Matchmaker / tạo ván → lưu) chạy liền một mạch, không tin nào chen
        // vào giữa — rời phòng, bấm lần hai (lỗi 3.5, 3.10). Gọi được: Matchmaker.enqueueGroup không gọi ngược phòng này.
        // Lưu ý: hàm trong blockConcurrencyWhile ném lỗi (gọi Durable Object khác hỏng) thì Durable Object này bị khởi
        // động lại, nạp lại từ bản lưu (chưa xuất phát — bấm lại được); giới hạn 30 s.
        await this.ctx.blockConcurrencyWhile(async () => {
          if (this.room !== r || !r.canStart(id.uid)) return;
          // Khoá ghép trận chặn cả Lập đội: có người đang bị khoá thì không xuất phát.
          const now = Date.now();
          for (const p of r.state.players) {
            if (p.isBot) continue;
            const ban = await this.env.PLAYER.get(this.env.PLAYER.idFromName(p.id)).currentBan(now);
            if (ban) {
              // uid + ban: là chính chủ phòng thì app hiện câu khoá kèm thời gian còn lại (rà lỗi 02/12 #18).
              send(ws, { t: 'error', code: 'banned', message: `${p.name} đang bị khoá ghép trận.`, uid: p.id, ban });
              return;
            }
          }
          r.start(id.uid, now);
          await this.flush();
        });
        return;
      case 'leave':
        await this.leaveBy(id.uid);
        return;
      default: return;
    }
    await this.flush();
  }

  /**
   * Rời phòng: tin 'leave' trên kết nối phòng (app cũ), hoặc POST /v1/rooms/{mã}/leave (lỗi soát Unity #1, 30/11/2026 —
   * app gửi lệnh rời bằng HTTP vì kết nối phòng lúc bấm RỜI PHÒNG có thể đang chờ nối lại / chết ngầm, mà đóng kết nối
   * là rớt mạng: phòng giữ "ghế ma"). Không có phòng / không có ghế thì thôi. Đóng mọi kết nối phòng của người này.
   */
  async leaveBy(uid: string): Promise<void> {
    const r = await this.load();
    if (r == null) return;
    r.leave(uid);
    await this.flush();
    closeAll(this.ctx, uid, 1000, 'left');
  }

  async webSocketClose(ws: WebSocket, code: number, reason: string): Promise<void> {
    try { ws.close(code, reason); } catch { /* đã đóng */ }
    const id = who(ws);
    const r = await this.load();
    // Rớt mạng KHÔNG rời phòng (user chốt 30/11/2026): giữ ghế, online = false. Đã rời / bị mời ra thì disconnect bỏ qua.
    if (id == null || r == null || hasOtherSocket(this.ctx, id.uid, ws)) return;
    if (r.disconnect(id.uid, Date.now())) await this.flush();
  }

  async webSocketError(ws: WebSocket): Promise<void> {
    await this.webSocketClose(ws, 1011, 'error');
  }

  async alarm(): Promise<void> {
    const r = await this.load();
    // Không có phòng: hẹn giờ xoá dấu "đã xoá vì cập nhật" (GONE_KEY) — chỉ còn mỗi dấu đó. Dấu còn hạn (hẹn giờ của
    // phòng cũ vừa kích lần dọn ngay trong load) thì giữ, hẹn giờ mới đã đặt sẵn.
    if (r == null) {
      if (!(await goneForUpdate(this.ctx, Date.now()))) await this.ctx.storage.deleteAll();
      return;
    }
    r.tick(Date.now());
    await this.flush();
  }

  /** Xếp hàng: chạy sau lần flush trước (kể cả khi lần đó ném lỗi). */
  private flush(): Promise<void> {
    const run = this.flushing.then(() => this.flushNow());
    this.flushing = run.catch(() => {});
    return run;
  }

  /**
   * Gửi / làm các hiệu ứng (cả hiệu ứng sinh thêm trong lúc làm), rồi lưu + hẹn giờ (đều chỉ khi đổi). Phòng đã giải
   * tán thì không ghi gì nữa.
   */
  private async flushNow(): Promise<void> {
    const r = this.room;
    if (r == null) return;
    while (r.effects.length > 0) {
      const effects = r.effects;
      r.effects = [];
      for (const e of effects) {
        if (await this.apply(r, e)) {
          // Phòng giải tán.
          closeAll(this.ctx, null, 1000, 'room closed');
          await this.ctx.storage.deleteAll();
          this.gate.reset();
          this.room = null;
          return;
        }
      }
    }
    if (this.room !== r) return;
    await putIfChanged(this.ctx.storage, this.gate, 'room', { ...r.state, deploy: this.deploy } satisfies Stored);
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
        r.setTicket(ticketId, e.size);   // gửi lại cho người nối lại lúc đang ghép (#15)
        for (const p of r.state.players) if (!p.isBot) sendTo(this.ctx, p.id, { t: 'goMatchmaking', ticketId, tableSize: e.size });
        return false;
      }
      case 'createMatch':
        await this.env.MATCH.get(this.env.MATCH.idFromName(e.matchId)).init({ matchId: e.matchId, seed: newSeed(), seats: e.seats, createdAt: Date.now(), kind: 'room' });
        for (const s of e.seats) if (s.uid) await this.env.PLAYER.get(this.env.PLAYER.idFromName(s.uid)).setMatch(e.matchId);
        return false;
      case 'cancelGroup': {
        // Rời phòng lúc đã XUẤT PHÁT (lỗi 3.10): huỷ ghép cả nhóm. Matchmaker KHÔNG gọi ngược room.back() (phòng đang chờ
        // ở đây — gọi ngược thì kẹt), nên huỷ được thì phòng tự về: back() sinh thêm hiệu ứng, vòng lặp flushNow gửi nốt.
        const mm = this.env.MATCHMAKER.get(this.env.MATCHMAKER.idFromName('global'));
        if (await mm.cancelFor(r.state.code, e.uid)) r.back(Date.now());
        return false;
      }
      case 'close':
        return true;
    }
  }
}
