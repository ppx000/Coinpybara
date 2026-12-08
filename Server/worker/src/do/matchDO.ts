// Mỗi ván (online hoặc một người) một Durable Object — bọc MatchHost (src/game/matchHost.ts) vào WebSocket, lưu trữ và hẹn giờ.
// Thống kê (Docs/KeHoach_ThongKe.md Đợt 6, src/game/stats.ts): nhớ máy (nhãn THỬ / nền tảng / bản app) của từng người thật ở khoá `statClients` (chỉ ghi khi ĐỔI hoặc
// người mới nối lần đầu); lúc chốt ván ghi `match` + `card`; nối lại / mất kết nối giữa ván ghi `reconnect` / `disconnect`. Mọi việc thống kê nằm trong try riêng.
import { DurableObject } from 'cloudflare:workers';
import { deployId } from '../game/deploy';
import { liveConfig, liveState } from '../game/economy/liveConfig';
import { matchPoints } from '../game/cardBalance';
import { matchSettlements } from '../game/economy/credit';
import { buildHistoryEntry } from '../game/history';
import { MatchHost, MatchRecord, MatchSaved } from '../game/matchHost';
import type { MatchResult } from '../game/protocol';
import { RateLimiter } from '../game/rateLimit';
import { SaveGate, putIfChanged } from '../game/saveGate';
import { StatClient, UNKNOWN_CLIENT, isTester, sameClient, statMode, testerSet, writeStats } from '../game/stats';
import type { Identity } from '../game/types';
import { RULES_VERSION } from '../game/version';
import { Env, accept, autoPong, goneForUpdate, hasOtherSocket, identityFrom, markGoneForUpdate, parse, pong, send, sendAll, sendTo, setAlarm, socketAlive, tooFast, upgradeResponse, who } from './common';

/** Máy của từng người thật trong ván: { uid → StatClient } — thống kê. Có mặt trong bản đồ = người này từng nối vào ván. */
const STAT_CLIENTS_KEY = 'statClients';

const OUTDATED = { t: 'error', code: 'outdated', message: 'Ván đã kết thúc do máy chủ vừa cập nhật.' };

export class MatchDO extends DurableObject<Env> {
  private host: MatchHost | null = null;
  private loaded = false;
  /**
   * Bản lưu không dùng được nữa — phiên bản luật cũ, tạo ở bản deploy khác (src/game/deploy.ts: mỗi lần deploy xoá mọi
   * ván đang chơi, không ghi nhận gì), hoặc phát lại chuỗi lệnh hỏng (lỗi 6.4). Xoá ở lần đầu đụng tới.
   */
  private outdated = false;
  private readonly deploy: string;
  /** Khoá 'm' chỉ ghi khi bản lưu đổi (lỗi 6.1): lệnh bị từ chối, nối lại… không tốn dòng ghi. */
  private readonly gate = new SaveGate();
  /** Chốt tốc độ tin của từng người (lỗi 6.1) — trong bộ nhớ. */
  private readonly flood = new RateLimiter();
  /** Máy từng người (thống kê), đọc từ khoá `statClients` một lần khi cần. */
  private clients: Record<string, StatClient> | null = null;

  constructor(ctx: DurableObjectState, env: Env) {
    super(ctx, env);
    autoPong(ctx);
    this.deploy = deployId(env.CF_VERSION_METADATA);
  }

  private async load(): Promise<MatchHost | null> {
    if (this.loaded) return this.host;
    const saved = await this.ctx.storage.get<MatchSaved>('m');
    this.host = null;
    if (saved) {
      // Không để lỗi phát lại ném ra ngoài (lỗi 6.4): alarm sẽ được Cloudflare gọi lại mãi, /resume trả 500 mãi, người
      // chơi kẹt ở "Đang kết nối lại…". Hỏng thì ghi log rồi xử như ván lỗi thời (dropOutdated).
      const r = MatchHost.restore(saved, this.deploy, Math.random);
      if (r.host) {
        this.host = r.host;
        this.gate.loaded(saved);
      } else {
        this.outdated = true;
        if (r.reason === 'replay') {
          console.error(
            `[MatchDO] Không dựng lại được ván ${saved.rec.matchId} (luật lúc tạo v${saved.rec.rulesVersion ?? 1}, đang chạy ` +
            `RULES_VERSION v${RULES_VERSION}, ${saved.cmds.length} lệnh) — quên tăng RULES_VERSION? Xử như ván lỗi thời: ` +
            `báo 'outdated', gỡ "ván đang chơi", xoá.`, r.error);
        }
      }
    }
    if (this.host) {
      for (const ws of this.ctx.getWebSockets()) {
        const id = who(ws);
        if (id) this.host.restoreOnline(id.uid);
      }
    }
    this.loaded = true;
    return this.host;
  }

  /**
   * Ván cũ (phiên bản luật khác / bản deploy khác / phát lại hỏng): báo mọi kết nối, gỡ "ván đang chơi" của từng người,
   * xoá sạch. Không tính kết quả, không ghi gì cho ai.
   */
  private async dropOutdated(): Promise<void> {
    const saved = await this.ctx.storage.get<MatchSaved>('m');
    sendAll(this.ctx, OUTDATED);
    for (const ws of this.ctx.getWebSockets()) { try { ws.close(4410, 'outdated'); } catch { /* đã đóng */ } }
    if (saved && saved.rec.mode !== 'solo') await this.clearMatchOf(saved.rec.seats.map(s => s.uid), saved.rec.matchId);
    await this.ctx.storage.deleteAll();
    this.clients = null;
    this.gate.reset();
    // Dọn một lần là xong: người nối lại sau nhận 'outdated' nhờ dấu GONE_KEY (lỗi soát Unity #2 — trước đây chỉ khi
    // Durable Object chưa bị nạp lại), hẹn giờ dấu không kích lại lần dọn này.
    this.outdated = false;
    await markGoneForUpdate(this.ctx, Date.now());
  }

  /** Gỡ "ván đang chơi" (PlayerDO) của từng người — PlayerDO chỉ gỡ nếu đúng ván này. */
  private async clearMatchOf(uids: (string | null)[], matchId: string): Promise<void> {
    for (const uid of uids) if (uid) await this.env.PLAYER.get(this.env.PLAYER.idFromName(uid)).clearMatch(matchId);
  }

  /** Room / Matchmaker / POST /v1/solo gọi khi mở ván. Gọi lại lần nữa thì bỏ qua. */
  async init(rec: MatchRecord): Promise<void> {
    // Số xu Cặp bảo vật đang chạy (trang quản trị) chép vào bản ghi ván — lấy TRƯỚC khi nạp ván như finishTutorial. Hướng dẫn tắt cơ chế.
    const cfg = await liveConfig(this.env);
    if (await this.load()) return;
    if (this.outdated) await this.dropOutdated();
    const pairs = rec.tutorial != null ? null : { resonanceCoins: cfg.pairs.resonanceCoins, conflictCoins: cfg.pairs.conflictCoins };
    this.host = MatchHost.create({ ...rec, pairs }, Date.now(), Math.random);
    await this.flush();
  }

  /** Cho màn Vào lại. Ván cũ (bản luật / bản deploy khác) thì xoá luôn ở đây — gỡ con trỏ của mọi ghế — và trả null. */
  async resumeInfo(uid: string): Promise<ReturnType<MatchHost['resumeInfo']>> {
    const h = await this.load();
    if (this.outdated) { await this.dropOutdated(); return null; }
    return h?.resumeInfo(uid) ?? null;
  }

  /**
   * POST /v1/matches/{id}/leave (rà lỗi 02/12 #41): Rời ván khi kết nối ván chưa mở / đã đóng — trước đây tin 'leave' chỉ đi
   * trên kết nối, nên rời ván Chơi với máy lúc đang bắt tay thì ván mồ côi chạy hết vòng đời (tốn dòng ghi gói Free).
   */
  async leaveBy(uid: string): Promise<void> {
    const h = await this.load();
    if (this.outdated) { await this.dropOutdated(); return; }
    if (h == null) return;
    h.leave(uid, Date.now());
    if (!h.solo) await this.clearMatchOf([uid], h.rec.matchId);
    await this.flush();
  }

  /**
   * POST /v1/cmd/tutorialComplete (index.ts) gọi TRƯỚC lệnh: màn Hướng dẫn dắt tay (AllStepsDone) có thể xong trước khi bàn hết bài nên ván
   * không tự kết thúc → chốt ván ngay để recordHistory ghi kết quả cho PlayerDO.tutorialResult. Không phải ván Hướng dẫn của người này /
   * màn khác / màn không phải AllStepsDone / ván đã xong → không làm gì. Gọi lại vô hại. Trả mã ngắn cho log.
   * Tin 'over' gửi xuống app: Unity chỉ đặt `result` + `Ended` (không ai nghe) và vòng phát ván thoát êm (GameManager.cs:585), không hiện bảng nào.
   */
  async finishTutorial(uid: string, level: number, now: number): Promise<string> {
    // Cấu hình lấy TRƯỚC khi nạp ván (không để lỡ nhịp giữa lúc đã nạp và lúc dùng).
    const cfg = await liveConfig(this.env);
    const h = await this.load();
    if (this.outdated) { await this.dropOutdated(); return 'outdated'; }
    if (h == null) return 'noMatch';
    const rules = cfg.tutorial.find(l => l.level === level);
    const code = rules == null ? 'notApplicable' : h.finishTutorial(uid, level, rules.winCondition, now);
    if (code === 'finished') await this.flush();
    return code;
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
      if (await goneForUpdate(this.ctx, Date.now())) {
        send(server, OUTDATED);
        server.close(4410, 'outdated');
        return upgradeResponse(client);
      }
      send(server, { t: 'error', code: 'notFound', message: 'Không có ván này.' });
      server.close(4404, 'not found');
      return upgradeResponse(client);
    }
    const seat = h.connect(id.uid, Date.now());
    if (seat < 0) {
      send(server, { t: 'error', code: 'notInMatch', message: 'Bạn không ngồi trong ván này.' });
      server.close(4403, 'not in match');
      return upgradeResponse(client);
    }
    await this.flush();
    // Ván online đã xong mà người này giờ mới nối vào (vắng lúc ván xong): tin 'state' vừa gửi đã mang kết quả
    // (result) — coi như đã biết, gỡ "ván đang chơi" để lần mở game sau không hỏi lại.
    if (h.ended && !h.solo) await this.clearMatchOf([id.uid], h.rec.matchId);
    await this.statConnect(h, id, seat >= 0 && h.left.includes(seat), Date.now());
    return upgradeResponse(client);
  }

  async webSocketMessage(ws: WebSocket, data: string | ArrayBuffer): Promise<void> {
    if (tooFast(this.ctx, this.flood, ws, Date.now())) return;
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
        if (!h.solo) await this.clearMatchOf([id.uid], h.rec.matchId);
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
    // Mất kết nối THẬT giữa ván (thống kê): ván chưa xong, người này chưa Rời ván (ván một người: chưa bỏ ván), đang được tính là có mặt.
    const seat = h.seatOf(id.uid);
    const dropped = seat >= 0 && h.online.has(seat) && !h.left.includes(seat) && !h.ended && !h.isAbandoned;
    h.disconnect(id.uid, Date.now());
    // Ván một người: rớt mạng không đổi gì cần lưu (không có bot đánh thay) — khỏi tốn một lần ghi.
    if (h.solo) h.out = [];
    else await this.flush();
    if (dropped) await this.statEvent(h, id, 'disconnect', Date.now());
  }

  async webSocketError(ws: WebSocket): Promise<void> {
    await this.webSocketClose(ws, 1011, 'error');
  }

  async alarm(): Promise<void> {
    const h = await this.load();
    if (this.outdated) { await this.dropOutdated(); return; }
    if (h == null) {
      // Hẹn giờ xoá dấu "đã xoá vì cập nhật" (GONE_KEY) — chỉ còn mỗi dấu đó; còn hạn thì giữ.
      if (!(await goneForUpdate(this.ctx, Date.now()))) await this.ctx.storage.deleteAll();
      return;
    }
    const now = Date.now();
    if (!h.expired(now)) h.tick(now);
    if (h.expired(now)) {
      // Ván online hết hạn giữ: ai còn giữ "ván đang chơi" (người vắng chưa mở lại game) thì gỡ luôn, như dropOutdated.
      if (!h.solo) await this.clearMatchOf(h.rec.seats.map(s => s.uid), h.rec.matchId);
      await this.ctx.storage.deleteAll();
      this.clients = null;
      this.gate.reset();
      this.host = null;
      return;
    }
    await this.flush();
  }

  /** Gửi tin MatchHost vừa sinh, gỡ "ván đang chơi" khi hết ván (online), lưu + hẹn giờ (đều chỉ khi đổi). */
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
      await this.recordHistory(h);
      // Chỉ người đang kết nối lúc ván xong (đã thấy kết quả ngay trong ván). Người vắng giữ "ván đang chơi" để mở lại
      // game thì /v1/me còn trả matchId → /resume báo ended = true (gỡ ở index.ts), hoặc nối vào ván (gỡ ở fetch);
      // không mở lại thì gỡ lúc ván hết hạn giữ (alarm).
      if (!h.solo) await this.clearMatchOf(this.liveUids(h), h.rec.matchId);
    }
    await putIfChanged(this.ctx.storage, this.gate, 'm', { ...h.save(), deploy: this.deploy } satisfies MatchSaved);
    await setAlarm(this.ctx, h.nextWake());
  }

  /**
   * Việc cuối ván cho MỌI người thật trong ván — kể cả người vắng / người đã Rời ván. Mỗi việc một khối try riêng: lỗi thì ghi log rồi
   * đi tiếp, không bao giờ làm hỏng việc kết thúc ván.
   *   • Lịch sử đấu (K33, src/game/history.ts) — ván Hướng dẫn không ghi.
   *   • Nhiệm vụ / thành tựu / hạng / số liệu hồ sơ (Đợt 3, economy/credit.ts) — ván Thường online và Chơi với máy (quyết định 11); ván
   *     Hướng dẫn không tính. Tài khoản chưa có `state` (bản app cũ) thì PlayerDO bỏ qua. Người Rời ván chỉ tính tới lúc rời, không tính thắng.
   *   • Ván Hướng dẫn: máy chủ phán thắng / thua theo kịch bản rồi báo PlayerDO của người chơi (economy/tutorialProgress.ts).
   */
  private async recordHistory(h: MatchHost): Promise<void> {
    const result = h.getResult();
    if (result == null) return;
    const live = await liveState(this.env);   // luật + thưởng Hướng dẫn đang chạy (gốc + phần chỉnh trên KV) + số phiên bản cho thống kê
    const cfg = live.cfg;
    const endedAt = Date.now();
    for (const s of h.rec.seats) {
      if (!s.uid) continue;
      try {
        const entry = buildHistoryEntry(h.rec, result, endedAt, s.seat);
        if (entry) await this.env.PLAYER.get(this.env.PLAYER.idFromName(s.uid)).recordMatch(entry);
      } catch (e) {
        console.error(`[Lịch sử] Không ghi được ván ${h.rec.matchId} cho ${s.uid} — ${(e as Error)?.message ?? e}`);
      }
    }
    try {
      for (const t of matchSettlements(h, result, cfg)) {
        try {
          const player = this.env.PLAYER.get(this.env.PLAYER.idFromName(t.uid));
          if (t.kind === 'credit') await player.creditMatch(t.matchId, t.stats, endedAt, !h.solo);
          else await player.tutorialResult({ matchId: t.matchId, level: t.level, won: t.won, lost: t.lost, at: endedAt }, endedAt);
        } catch (e) {
          console.error(`[Nhiệm vụ] Không tính được ván ${t.matchId} cho ${t.uid} — ${(e as Error)?.message ?? e}`);
        }
      }
    } catch (e) {
      console.error(`[Nhiệm vụ] Không dựng được việc cuối ván ${h.rec.matchId} — ${(e as Error)?.message ?? e}`);
    }
    await this.statMatch(h, result, live.version, endedAt);
  }

  // ------------------------------------------------------------ thống kê

  private async loadClients(): Promise<Record<string, StatClient>> {
    if (this.clients == null) this.clients = (await this.ctx.storage.get<Record<string, StatClient>>(STAT_CLIENTS_KEY)) ?? {};
    return this.clients;
  }

  /**
   * Một người vừa nối vào ván: nhớ máy của họ (ghi kho chỉ khi người mới hoặc máy đổi); đã từng nối trong ván này, ván chưa xong, chưa Rời ván → `reconnect`.
   * Không có binding STATS thì bỏ qua. Không bao giờ ném.
   */
  private async statConnect(h: MatchHost, id: Identity, left: boolean, now: number): Promise<void> {
    if (this.env.STATS == null) return;
    try {
      const clients = await this.loadClients();
      const before = clients[id.uid];
      const stat = id.stat ?? UNKNOWN_CLIENT;
      if (!sameClient(before, stat)) {
        clients[id.uid] = stat;
        await this.ctx.storage.put(STAT_CLIENTS_KEY, clients);
      }
      if (before != null && !h.ended && !left) await this.statEvent(h, id, 'reconnect', now);
    } catch (e) {
      console.error(`[Thống kê] Không ghi nhận được kết nối ván ${h.rec.matchId} — ${(e as Error)?.message ?? e}`);
    }
  }

  /** Điểm theo người chơi + kiểu ván (reconnect / disconnect). Nhãn THỬ lấy từ kết nối (worker đã tính cả danh sách Người thử). */
  private async statEvent(h: MatchHost, id: Identity, event: 'reconnect' | 'disconnect', now: number): Promise<void> {
    if (this.env.STATS == null) return;
    try {
      const version = (await liveState(this.env)).version;
      writeStats(this.env.STATS, { client: id.stat ?? UNKNOWN_CLIENT, configVersion: version }, [{ event, d: [statMode(h.rec)] }], now);
    } catch (e) {
      console.error(`[Thống kê] Không ghi được ${event} — ${(e as Error)?.message ?? e}`);
    }
  }

  /**
   * Lúc chốt ván: điểm `match` (kiểu, số ghế, người thật / máy, độ dài giây từ lúc tạo ván, người Rời ván giữa chừng) + điểm `card` từng thẻ từng ra đấu giá
   * (cardBalance — ván Hướng dẫn không ghi). Nhãn THỬ của cả ván: có người thật nào là máy THỬ hoặc nằm trong danh sách Người thử; bản app / nền tảng lấy
   * của người thật đầu tiên. Trong try riêng — thống kê không bao giờ làm hỏng việc chốt ván.
   */
  private async statMatch(h: MatchHost, result: MatchResult, version: number, endedAt: number): Promise<void> {
    if (this.env.STATS == null) return;
    try {
      const clients = await this.loadClients();
      const testers = await testerSet(this.env.CONFIG, endedAt);
      const humans = h.rec.seats.filter(s => s.uid != null).map(s => s.uid!);
      const first = clients[humans[0]];
      const client: StatClient = {
        test: humans.some(u => clients[u]?.test === true || isTester(u, testers)),
        platform: first?.platform ?? '',
        app: first?.app ?? '',
      };
      const points = matchPoints({
        mode: statMode(h.rec), seats: h.rec.seats.length, humans: humans.length, durationMs: endedAt - h.rec.createdAt, left: h.left.length,
        events: h.events, winnerSeat: result.ranks.find(r => r.rank === 1)?.seat ?? result.winner,
      });
      writeStats(this.env.STATS, { client, configVersion: version }, points, endedAt);
    } catch (e) {
      console.error(`[Thống kê] Không ghi được số liệu ván ${h.rec.matchId} — ${(e as Error)?.message ?? e}`);
    }
  }

  /**
   * Người thật đang kết nối THẬT: trong h.online (chưa Rời ván, chưa thấy đóng kết nối) VÀ có socket còn ping trong
   * ALIVE_MS (common.socketAlive). Socket đã chết mà chưa đóng (mất mạng im lặng, app bị treo) không tính — người đó
   * chưa thấy kết quả, giữ con trỏ "ván đang chơi" để mở lại game còn hiện hộp "Ván đã kết thúc".
   */
  private liveUids(h: MatchHost): string[] {
    const now = Date.now();
    return h.onlineUids().filter(uid => this.ctx.getWebSockets(uid).some(ws => socketAlive(this.ctx, ws, now)));
  }
}
