// Mỗi tài khoản một Durable Object: khoá ghép trận + ván online đang chơi (để mở lại game thì vào lại được), hồ sơ người
// chơi lưu hộ (Quýt, Ngọc, đồ, tiến độ — 01/12/2026), phiên máy đang dùng tài khoản (mỗi lúc một máy — src/game/session.ts,
// kết nối WebSocket /v1/session), lượt gắn email đang chờ xác minh (src/game/emailLink.ts — hẹn giờ dọn tài khoản tạm sau
// 30 phút) + số lần gửi thư xác minh gần đây (lưu lại), cùng bộ đếm số lần mở ván một người / phòng (chỉ trong bộ nhớ — lỗi 6.1).
// Máy chủ giữ dữ liệu (Docs/KeHoach_MayChuGiuDuLieu.md Đợt 1, 03/12/2026): khoá `state` (tiền, đồ, tiến trình), lệnh `command`
// (đọc → chạy hàm thuần → ghi MỘT lần) và dấu `deleted` của tài khoản vừa xoá (2 giờ) — phần logic ở src/game/economy/stateService.ts.
// Đợt 4 (03/12/2026): khoá `mail` — hộp thư (≤ 100 thư, chữ do máy chủ viết — src/game/economy/mail.ts), KHÔNG nằm trong `state`; lệnh thư và
// quà (chào mừng / liên kết) ghi `state` + `mail` trong MỘT lần put. Cũng ở đây: hồ sơ công khai cho người khác xem, nhân vật đang dùng cho ván.
import { DurableObject } from 'cloudflare:workers';
import { Ban, BanState, activeBan, recordViolation } from '../game/bans';
import { EMAIL_PENDING_TTL_MS, EmailDeps, EmailPending, EmailStore, expireEmailLink } from '../game/emailLink';
import { AdminTokens, lookupDisabled, parseServiceAccount } from '../game/firebaseAdmin';
import { BAN_CHECK_EVERY_MS } from '../game/gate';
import { HistoryEntry, appendHistory } from '../game/history';
import { EMAIL_SEND_LIMIT, EMAIL_SEND_WINDOW_MS, OpenCheck, OpenKind, OpenLimiter, slidingAllow } from '../game/rateLimit';
import { Profile, PutResult, StoredProfile, applyPut } from '../game/profile';
import { PlayerCardStats } from '../game/economy/card';
import { CommandReply } from '../game/economy/commands';
import { GiftProvider } from '../game/economy/mail';
import { SeatStats } from '../game/economy/matchStats';
import { LinkedReply, MailReply, PlayInfo, StateReply, StateService } from '../game/economy/stateService';
import { CLOSE_KICKED, CLOSE_KICKED_REASON, onSessionConnect, sessionAllowed, validSessionId } from '../game/session';
import { Env, autoPong, identityFrom, send, upgradeResponse } from './common';

const PROFILE_KEY = 'profile';
const SESSION_KEY = 'session';
const EMAIL_KEY = 'emailLink';
const EMAIL_SENDS_KEY = 'emailSends';
const HISTORY_KEY = 'history';

/** Hàm ngẫu nhiên [0,1) an toàn (crypto) — Rung Cây (economy/gacha.ts) dùng. */
const secureRand = (): number => crypto.getRandomValues(new Uint32Array(1))[0] / 4294967296;

/** Access token quản trị Firebase cho hẹn giờ dọn tài khoản tạm — nhớ trong isolate (src/game/firebaseAdmin.ts). */
const adminTokens = new AdminTokens((u, init) => fetch(u, init), msg => console.error(msg));

export class PlayerDO extends DurableObject<Env> {
  /**
   * Số lần mở ván một người / phòng gần đây (lỗi 6.1, user chốt 30/11/2026: quá ~10 lần / 10 phút thì 429). Chỉ trong bộ
   * nhớ — không tốn dòng ghi; Durable Object này bị gỡ khỏi bộ nhớ (khoảng 1–2 phút không ai gọi) thì đếm lại từ đầu.
   */
  private readonly opens: Record<OpenKind, OpenLimiter> = { solo: new OpenLimiter(), room: new OpenLimiter() };

  /** Khối `state` (tiền, đồ, tiến trình) + lệnh. */
  private readonly game: StateService;

  constructor(ctx: DurableObjectState, env: Env) {
    super(ctx, env);
    this.game = new StateService(ctx.storage, secureRand);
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

  /** Lần hỏi Firebase gần nhất "tài khoản có bị khoá không" (chỉ trong bộ nhớ — gỡ khỏi bộ nhớ thì hỏi lại). */
  private disabledCheck: { at: number; disabled: boolean } | null = null;

  /**
   * Tài khoản này có bị khoá trên Firebase không (rà lỗi 02/12 K22). `force` (nhận phiên) thì hỏi Firebase ngay; không thì
   * dùng kết quả nhớ trong BAN_CHECK_EVERY_MS. Google lỗi / chưa cấu hình service account → coi như không khoá (không chặn
   * nhầm người chơi vì lỗi máy chủ).
   */
  async accountDisabled(uid: string, now: number, force: boolean): Promise<boolean> {
    const c = this.disabledCheck;
    if (!force && c && now - c.at < BAN_CHECK_EVERY_MS) return c.disabled;
    const sa = parseServiceAccount(this.env.FIREBASE_SERVICE_ACCOUNT);
    if (sa == null || sa.projectId !== this.env.FIREBASE_PROJECT_ID) return false;
    const access = await adminTokens.get(sa, now);
    if (access === 'not_configured' || access === 'upstream') return c?.disabled ?? false;
    const r = await lookupDisabled((u, init) => fetch(u, init), this.env.FIREBASE_PROJECT_ID, uid, access);
    if (r === 'unauthorized_token') adminTokens.invalidate();
    if (r !== 'disabled' && r !== 'active') return c?.disabled ?? false;
    this.disabledCheck = { at: now, disabled: r === 'disabled' };
    return r === 'disabled';
  }

  /** Worker hỏi trước mỗi lệnh gửi thư xác minh (Thêm email — rà lỗi 02/12 K4). Được thì ghi nhận luôn một lần. */
  async allowEmailSend(now: number): Promise<OpenCheck> {
    const r = slidingAllow(await this.ctx.storage.get<number[]>(EMAIL_SENDS_KEY), now, EMAIL_SEND_LIMIT, EMAIL_SEND_WINDOW_MS);
    if (r.check.ok) await this.ctx.storage.put(EMAIL_SENDS_KEY, r.times);
    return r.check;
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

  /** GET /v1/state: state hiện tại (không có idem). Chưa có → noState (app gọi initState); tài khoản vừa xoá → deleted. */
  getState(now = Date.now()): Promise<StateReply> {
    return this.game.getState(now);
  }

  /**
   * POST /v1/account/init: tạo state cho tài khoản mới; làm lại thì trả state đang có (created: false). `provider` = cách đăng nhập của vé
   * (giftProvider — null = khách): state vừa tạo mà provider ≠ null thì tặng luôn thư Quà chào mừng.
   */
  initState(now = Date.now(), provider: GiftProvider | null = null): Promise<StateReply> {
    return this.game.initState(now, provider);
  }

  /** POST /v1/account/linked (và gắn email xong): tặng thư Quà liên kết một lần. Xem StateService.linked. */
  linked(provider: GiftProvider | null, now = Date.now()): Promise<LinkedReply> {
    return this.game.linked(now, provider);
  }

  /** GET /v1/mail: hộp thư hiện tại (khoá `mail`). */
  getMail(now = Date.now()): Promise<MailReply> {
    return this.game.getMail(now);
  }

  /** POST /v1/dev/reset (chỉ chạy thử / quản trị): xoá state + mail rồi init lại. Xem StateService.devReset. */
  devReset(provider: GiftProvider | null, now = Date.now()): Promise<StateReply> {
    return this.game.devReset(now, provider);
  }

  /** GET /v1/players/{id}/card: số liệu công khai (không tên) hoặc null nếu chưa có state / vừa xoá. */
  cardStats(now = Date.now()): Promise<PlayerCardStats | null> {
    return this.game.cardStats(now);
  }

  /**
   * POST /v1/cmd/<op>: một lệnh — chốt tốc độ, đọc, chạy hàm thuần, ghi một lần (StateService.command). `uid` do worker truyền vào từ
   * vé đã kiểm; nạp Ngọc thử chỉ chạy khi biến TOPUP_FREE = "1".
   */
  command(op: string, args: Record<string, unknown>, reqId: string, uid: string, now = Date.now()): Promise<CommandReply> {
    return this.game.command(op, args, reqId, now, uid, this.env.TOPUP_FREE === '1');
  }

  /** Chặn online (quyết định 13): worker hỏi trước khi cho vào hàng ghép bàn / phòng chờ. Chưa có state (app cũ) → được. */
  onlineAllowed(now = Date.now()): Promise<boolean> {
    return this.game.onlineAllowed(now);
  }

  /** Worker hỏi MỘT lần trước khi mở ván / phòng / ghép bàn: được chơi online chưa + nhân vật đang dùng (câu 10). Xem StateService.playInfo. */
  playInfo(now = Date.now()): Promise<PlayInfo> {
    return this.game.playInfo(now);
  }

  /**
   * MatchDO gọi khi ván Thường xong, cho từng người thật (kể cả người vắng): tính vào nhiệm vụ / thành tựu / hạng (economy/credit.ts).
   * Không tính hai lần theo matchId; tài khoản chưa có state thì bỏ qua.
   */
  creditMatch(matchId: string, stats: SeatStats, now = Date.now()) {
    return this.game.creditMatch(matchId, stats, now);
  }

  /** MatchDO gọi khi ván Hướng dẫn xong: cất kết quả để lệnh tutorialComplete tra; màn tốt nghiệp thua thì ghi lần thua. */
  tutorialResult(r: { matchId: string; level: number; won: boolean; lost: boolean; at: number }, now = Date.now()) {
    return this.game.tutorialResult(r, now);
  }

  /** Lịch sử đấu (src/game/history.ts), mới → cũ, tối đa HISTORY_MAX ván. */
  async getHistory(): Promise<HistoryEntry[]> {
    return (await this.ctx.storage.get<HistoryEntry[]>(HISTORY_KEY)) ?? [];
  }

  /** MatchDO gọi khi ván xong: thêm một dòng cho người này (cùng matchId thì bỏ qua — không tốn dòng ghi). */
  async recordMatch(entry: HistoryEntry): Promise<void> {
    const cur = await this.ctx.storage.get<HistoryEntry[]>(HISTORY_KEY);
    const next = appendHistory(cur, entry);
    if (next !== (cur ?? [])) await this.ctx.storage.put(HISTORY_KEY, next);
  }

  /** Lượt gắn email đang chờ xác minh (src/game/emailLink.ts). */
  async getEmailLink(): Promise<EmailPending | null> {
    return (await this.ctx.storage.get<EmailPending>(EMAIL_KEY)) ?? null;
  }

  /** Ghi lượt chờ + hẹn giờ dọn lúc hết hạn (bắt đầu / gửi lại thư thì hẹn lại). */
  async putEmailLink(p: EmailPending): Promise<void> {
    await this.ctx.storage.put(EMAIL_KEY, p);
    await this.ctx.storage.setAlarm(p.startedAt + EMAIL_PENDING_TTL_MS);
  }

  async clearEmailLink(): Promise<void> {
    await this.ctx.storage.delete(EMAIL_KEY);
    await this.ctx.storage.deleteAlarm();   // hẹn giờ chỉ dùng cho lượt gắn email
  }

  /** Lượt gắn email hết hạn: xoá tài khoản tạm còn nguyên (chưa ai chiếm), bỏ lượt chờ. Google lỗi tạm thì ném → tự chạy lại. */
  async alarm(): Promise<void> {
    const next = await expireEmailLink(this.emailDeps());
    if (next != null) await this.ctx.storage.setAlarm(next);
  }

  private emailDeps(): EmailDeps {
    const store: EmailStore = {
      get: () => this.getEmailLink(),
      put: p => this.putEmailLink(p),
      clear: () => this.clearEmailLink(),
    };
    return {
      projectId: this.env.FIREBASE_PROJECT_ID,
      serviceAccountJson: this.env.FIREBASE_SERVICE_ACCOUNT,
      apiKey: this.env.FIREBASE_WEB_API_KEY,
      tokens: adminTokens,
      fetcher: (u, init) => fetch(u, init),
      store,
      now: Date.now(),
      log: msg => console.error(msg),
    };
  }

  /**
   * Tài khoản vừa bị xoá trên Firebase (POST /v1/account/delete — lỗi 4.3): xoá hết dữ liệu máy chủ giữ theo uid này —
   * khoá ghép trận ('ban'), con trỏ "ván đang chơi" ('match'), hồ sơ lưu hộ ('profile'), lịch sử đấu ('history'), state ('state'), hộp thư ('mail'), phiên
   * ('session') và lượt gắn email đang chờ ('emailLink' — xoá luôn tài khoản tạm của lượt đó, hỏng thì thôi). Rồi ghi dấu 'deleted'.
   */
  async wipe(): Promise<void> {
    try {
      await expireEmailLink(this.emailDeps(), true);
    } catch (e) {
      console.error(`[Gắn email] Xoá tài khoản: chưa dọn được tài khoản tạm — ${(e as Error)?.message ?? e}`);
    }
    await this.ctx.storage.deleteAll();
    await this.ctx.storage.deleteAlarm();
    // Dấu "đã xoá" 2 giờ: vé đăng nhập cũ còn hạn ~1 giờ, lệnh / init đến muộn không được tạo lại hay đụng vào state (lỗi #23).
    await this.game.markDeleted(Date.now());
  }
}

function kick(ws: WebSocket): void {
  send(ws, { t: 'kicked' });
  try { ws.close(CLOSE_KICKED, CLOSE_KICKED_REASON); } catch { /* đã đóng */ }
}
