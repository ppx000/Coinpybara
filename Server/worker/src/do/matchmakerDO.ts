// Ghép bàn — một Durable Object chung ("global") bọc Matchmaker (src/game/matchmaker.ts).
// Lưu trữ: 'mm' = vé + bàn đang ghép (kèm mã deploy); 'r:<ticketId>' = kết quả một vé đã xong (giữ RESULT_KEEP_MS, mỗi
// vé một khoá để khoá 'mm' không phình theo số vé đã xong).
import { DurableObject } from 'cloudflare:workers';
import { deployId, staleDeploy } from '../game/deploy';
import { liveConfig, liveState } from '../game/economy/liveConfig';
import { MmEffect, MmMember, MmResult, MmState, Matchmaker, expelledMsg } from '../game/matchmaker';
import { RateLimiter } from '../game/rateLimit';
import { SaveGate, putIfChanged } from '../game/saveGate';
import { isTester, statClient, testerSet, writeStats } from '../game/stats';
import { Env, accept, hasOtherSocket, identityFrom, newSeed, parse, pong, send, sendTo, setAlarm, tooFast, upgradeResponse, who, autoPong } from './common';

const RESULT_KEY = 'r:';
/** Mỗi lần ghi / xoá nhiều khoá tối đa 128 khoá. */
const STORAGE_BATCH = 128;

/** Khoá 'mm': trạng thái Matchmaker + mã deploy lúc ghi (src/game/deploy.ts). */
type Stored = MmState & { deploy?: string };

export class MatchmakerDO extends DurableObject<Env> {
  private readonly deploy: string;

  constructor(ctx: DurableObjectState, env: Env) {
    super(ctx, env);
    autoPong(ctx);
    this.deploy = deployId(env.CF_VERSION_METADATA);
  }

  private mm: Matchmaker | null = null;
  /** Lần nạp bản lưu đang chạy / đã xong — để hai sự kiện đến cùng lúc không dựng hai Matchmaker. */
  private loading: Promise<Matchmaker> | null = null;
  /** Khoá 'mm' chỉ ghi khi đổi (lỗi 6.1): nối lại, bấm Sẵn sàng lần hai… không tốn dòng ghi. */
  private readonly gate = new SaveGate();
  /** Chốt tốc độ tin của từng người (lỗi 6.1) — trong bộ nhớ; tự dọn người đã im lâu nên Map không phình. */
  private readonly flood = new RateLimiter();
  /**
   * Rà lỗi 02/12 #16: HUỶ GHÉP ngay sau TÌM VÁN — kết nối vừa bỏ mở xong muộn và vẫn gửi 'queue' SAU lệnh huỷ bằng HTTP, ra vé
   * mồ côi rồi bị khoá oan. Nhớ lúc huỷ gần nhất của từng uid và lúc nhận từng kết nối: 'queue' trên kết nối nhận TRƯỚC lần
   * huỷ thì bỏ (đóng kết nối đó; lúc nhận kết nối nằm trong attachment — common.accept). Lượt tìm mới mở kết nối mới sau khi huỷ nên không bị chặn. Chỉ trong bộ nhớ — Durable Object
   * ngủ đông thì quên (khe lỗi chỉ vài trăm ms nên không sao).
   */
  private readonly cancelledAt = new Map<string, number>();

  private noteCancel(uid: string, now: number): void {
    this.cancelledAt.set(uid, now);
    if (this.cancelledAt.size > 512) {
      for (const [k, t] of this.cancelledAt) if (now - t > 60_000) this.cancelledAt.delete(k);
    }
  }

  /** Nạp Matchmaker (một lần) + đặt thời gian chờ thêm máy theo cấu hình ĐANG CHẠY (mỗi lần gọi — cấu hình có thể vừa đổi). */
  private async load(): Promise<Matchmaker> {
    const cfg = await liveConfig(this.env);   // trước khi đụng bản lưu: await ngoài kho có thể xen sự kiện khác
    if (this.loading == null) {
      this.loading = this.loadStored();
      this.loading.catch(() => { this.loading = null; });
    }
    const mm = await this.loading;
    mm.botAfterMs = cfg.botAfterMs;
    return mm;
  }

  private async loadStored(): Promise<Matchmaker> {
    if (this.mm == null) {
      const s = await this.ctx.storage.get<Stored>('mm');
      const mm = new Matchmaker(s ?? { tickets: {}, tables: [] }, Math.random);
      if (s != null && staleDeploy(s.deploy, this.deploy)) {
        // Máy chủ vừa cập nhật (user chốt 30/11/2026): xoá mọi vé đang tìm / xác nhận và các kết quả vé 'r:' cũ; ai đang
        // nối nhận 'cancelled' reason 'update', người nối lại sau bằng vé cũ cũng vậy (kết quả vé mới ghi ở flush dưới).
        // Không roomBack — phòng cũng bị xoá theo cùng lần deploy.
        mm.dropForUpdate(Date.now());
        await this.ctx.storage.deleteAll();
        this.gate.reset();
        this.mm = mm;
        await this.flush();
      } else {
        this.gate.loaded(s);
        for (const [key, r] of await this.ctx.storage.list<MmResult>({ prefix: RESULT_KEY })) mm.restoreResult(key.slice(RESULT_KEY.length), r);
        this.mm = mm;
      }
    }
    return this.mm!;
  }

  /** Phòng chờ gọi khi XUẤT PHÁT còn ghế trống. Trả mã vé để cả phòng kết nối vào. */
  async enqueueGroup(code: string, size: number, members: MmMember[]): Promise<string> {
    const mm = await this.load();
    const id = mm.enqueueGroup(code, size, members, Date.now());
    await this.flush();
    return id;
  }

  /**
   * Phòng `code` báo: `uid` rời phòng lúc cả phòng đã XUẤT PHÁT (user chốt 30/11/2026) → huỷ ghép cả nhóm ('cancelled',
   * by = uid, reason 'left'), không khoá ai. true = đã huỷ, phòng tự mở lại (không gọi ngược room.back()).
   * Người đó còn kết nối ghép bàn đang mở thì bỏ qua: máy của họ tự lo (HUỶ GHÉP / 'abandon' — app bị đóng giữa lúc ghép
   * gửi cả 'abandon' lẫn rời phòng; tin rời phòng tới trước mà huỷ luôn thì thoát mất lần vi phạm).
   */
  async cancelFor(code: string, uid: string): Promise<boolean> {
    const mm = await this.load();
    if (this.ctx.getWebSockets(uid).some(ws => ws.readyState === WebSocket.OPEN)) return false;
    const done = mm.cancelFor(code, uid, Date.now());
    if (done) await this.flush();
    return done;
  }

  /**
   * POST /v1/mm/cancel (lỗi soát Unity #4, 30/11/2026): HUỶ GHÉP không cần kết nối ghép bàn còn sống — kết nối lúc bấm có
   * thể đang nối lại (chưa có mã vé) hoặc chết ngầm; lệnh huỷ gửi trên đó bị mất thì vé vẫn tìm (offline), được xếp bàn,
   * hết giờ xác nhận là bị khoá ghép trận.
   */
  async cancelBy(uid: string, ticketId: string | undefined): Promise<void> {
    const mm = await this.load();
    const now = Date.now();
    this.noteCancel(uid, now);
    mm.cancel(uid, now, ticketId);
    await this.flush();
  }

  async fetch(req: Request): Promise<Response> {
    const id = identityFrom(req);
    if (id == null) return new Response('missing identity', { status: 400 });
    if (req.headers.get('Upgrade') !== 'websocket') return new Response('expected websocket', { status: 426 });
    // Nhận kết nối TRƯỚC khi nạp: bản lưu thuộc bản deploy cũ thì chính kết nối này cũng nhận 'cancelled' (update).
    const { client } = accept(this.ctx, id);
    await this.load();
    return upgradeResponse(client);
  }

  async webSocketMessage(ws: WebSocket, data: string | ArrayBuffer): Promise<void> {
    if (tooFast(this.ctx, this.flood, ws, Date.now())) return;
    const id = who(ws);
    const msg = parse(data);
    if (id == null || msg == null) return;
    const mm = await this.load();
    const now = Date.now();
    switch (msg.t) {
      case 'ping': pong(ws, msg); return;
      case 'queue': {
        // Kết nối nhận trước lần HUỶ GHÉP gần nhất của người này = kết nối đã bị bỏ (#16): không xếp vé.
        const opened = (ws.deserializeAttachment() as { at?: number } | null)?.at, cancelled = this.cancelledAt.get(id.uid);
        if (opened != null && cancelled != null && cancelled >= opened) {
          try { ws.close(4000, 'stale'); } catch { /* đã đóng */ }
          return;
        }
        const ban = await this.env.PLAYER.get(this.env.PLAYER.idFromName(id.uid)).currentBan(now);
        if (ban) { send(ws, { t: 'banned', ban }); return; }
        mm.queue(id, Number(msg.size), now);
        break;
      }
      // Nhóm từ phòng, hoặc máy nối lại bằng vé cũ: vé đã xong thì gửi lại đúng tin kết quả ('match' / 'expelled').
      case 'join':
        if (!mm.join(id.uid, String(msg.ticketId), now)) {
          send(ws, { t: 'error', code: 'ticket', message: 'Vé ghép bàn không còn.' });
          return;
        }
        break;
      case 'ready': mm.ready(id.uid, now); break;
      case 'cancel': this.noteCancel(id.uid, now); mm.cancel(id.uid, now, typeof msg.ticketId === 'string' ? msg.ticketId : undefined); break;
      case 'abandon': mm.abandon(id.uid, now); break;
      default: return;
    }
    await this.flush();
  }

  async webSocketClose(ws: WebSocket, code: number, reason: string): Promise<void> {
    try { ws.close(code, reason); } catch { /* đã đóng */ }
    const id = who(ws);
    if (id == null || hasOtherSocket(this.ctx, id.uid, ws)) return;
    // Rớt mạng không làm mất vé: chỉ ghi lúc mất kết nối (đổi mới lưu).
    if ((await this.load()).disconnect(id.uid, Date.now())) await this.flush();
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
    // Lặp: tạo ván hỏng (matchFailed — K35) sinh thêm hiệu ứng (requeued, ghế) trong lúc đang gửi.
    for (let round = 0; round < 4; round++) {
      const { effects, results } = mm.takeEffects();
      if (effects.length === 0 && results.length === 0) break;
      try {
        for (const e of effects) await this.apply(mm, e);
      } finally {
        // Lần này hỏng giữa chừng thì tin kết quả chưa kịp gửi vẫn được gửi lại khi máy nối lại bằng vé cũ (lỗi A2).
        mm.settle(results);
      }
    }
    mm.failedMatches.clear();
    await putIfChanged(this.ctx.storage, this.gate, 'mm', { ...mm.state, deploy: this.deploy } satisfies Stored);
    await this.saveResults(mm);
    await setAlarm(this.ctx, mm.nextWake());
  }

  /** Ghi / xoá khoá 'r:<ticketId>' của các kết quả vé vừa thêm, đổi hoặc hết hạn. */
  private async saveResults(mm: Matchmaker): Promise<void> {
    const put: [string, MmResult][] = [];
    const del: string[] = [];
    for (const id of mm.changedResults) {
      const r = mm.results[id];
      if (r) put.push([RESULT_KEY + id, r]);
      else del.push(RESULT_KEY + id);
    }
    mm.changedResults.clear();
    for (let i = 0; i < put.length; i += STORAGE_BATCH) await this.ctx.storage.put(Object.fromEntries(put.slice(i, i + STORAGE_BATCH)));
    for (let i = 0; i < del.length; i += STORAGE_BATCH) await this.ctx.storage.delete(del.slice(i, i + STORAGE_BATCH));
  }

  /**
   * Thống kê (Docs/KeHoach_ThongKe.md Đợt 6): mỗi người thật trong bàn vừa mở ván một điểm `mm_wait` (thời gian chờ từ lúc vé được tạo, số máy trong bàn).
   * Nhãn THỬ / nền tảng / bản app lấy từ kết nối ghép bàn của người đó (identity.stat), không còn kết nối thì chỉ xét danh sách Người thử. Không bao giờ ném.
   */
  private async statWaits(e: Extract<MmEffect, { kind: 'createMatch' }>, now: number): Promise<void> {
    if (this.env.STATS == null) return;
    try {
      const version = (await liveState(this.env)).version;
      const testers = await testerSet(this.env.CONFIG, now);
      const bots = e.seats.filter(s => s.uid == null).length;
      for (const w of e.waits) {
        if (w.waitMs == null) continue;
        const fromSocket = this.ctx.getWebSockets(w.uid).map(ws => who(ws)?.stat).find(x => x != null);
        const client = fromSocket ?? statClient(w.uid, null, null, testers);
        writeStats(this.env.STATS, { client: { ...client, test: client.test || isTester(w.uid, testers) }, configVersion: version },
          [{ event: 'mm_wait', d: [w.kind, String(e.seats.length)], n: [w.waitMs, bots] }], now);
      }
    } catch (err) {
      console.error(`[Thống kê] Không ghi được thời gian chờ ghép bàn — ${(err as Error)?.message ?? err}`);
    }
  }

  private async apply(mm: Matchmaker, e: MmEffect): Promise<void> {
    const now = Date.now();
    switch (e.kind) {
      case 'send':
        if (e.msg.t === 'match' && mm.failedMatches.has(e.msg.matchId)) return;   // ván tạo hỏng — không báo (K35)
        sendTo(this.ctx, e.uid, e.msg);
        if (e.msg.t === 'match') mm.delivered(e.uid, e.msg);
        return;
      case 'expel': {
        const ban = e.violation ? await this.env.PLAYER.get(this.env.PLAYER.idFromName(e.uid)).violation(now) : null;
        const msg = expelledMsg(e.reason, ban);
        sendTo(this.ctx, e.uid, msg);
        mm.delivered(e.uid, msg);
        return;
      }
      case 'createMatch': {
        // Tạo ván TRƯỚC các tin 'match'. Hỏng (thử 2 lần) thì cả bàn về tìm tiếp, không ai được báo "ghép xong" rồi vào ván
        // gặp 'notFound' (rà lỗi 02/12 K35, lỗi 3.7). Ghi "ván đang chơi" hỏng thì thôi (chỉ mất đường vào lại sau khi tắt app).
        let created = false;
        for (let attempt = 0; attempt < 2 && !created; attempt++) {
          try {
            await this.env.MATCH.get(this.env.MATCH.idFromName(e.matchId)).init({ matchId: e.matchId, seed: newSeed(), seats: e.seats, createdAt: now, kind: e.matchKind });
            created = true;
          } catch (err) {
            console.error(`[Ghép bàn] Tạo ván ${e.matchId} hỏng (lần ${attempt + 1}): ${(err as Error)?.message ?? err}`);
          }
        }
        if (!created) {
          if (e.restore) mm.matchFailed(e.matchId, e.restore, now);
          return;
        }
        for (const s of e.seats) {
          if (!s.uid) continue;
          try { await this.env.PLAYER.get(this.env.PLAYER.idFromName(s.uid)).setMatch(e.matchId); }
          catch (err) { console.error(`[Ghép bàn] Ghi ván đang chơi cho ${s.uid} hỏng: ${(err as Error)?.message ?? err}`); }
        }
        await this.statWaits(e, now);
        return;
      }
      case 'roomBack':
        await this.env.ROOM.get(this.env.ROOM.idFromName(e.code)).back();
        return;
      case 'roomMatched':
        if (e.matchId && mm.failedMatches.has(e.matchId)) return;   // ván tạo hỏng — phòng vẫn đang ghép (K35)
        await this.env.ROOM.get(this.env.ROOM.idFromName(e.code)).matched();
        return;
    }
  }
}
