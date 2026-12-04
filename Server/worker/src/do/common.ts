// Dùng chung cho các Durable Object: môi trường, kết nối WebSocket (kiểu "ngủ đông" — không tốn tiền khi không ai gửi gì).
import type { AdminGuardDO } from './adminGuardDO';
import type { ChatDO } from './chatDO';
import type { FeedbackBoxDO } from './feedbackDO';
import type { MatchDO } from './matchDO';
import type { MatchmakerDO } from './matchmakerDO';
import type { NameRegistryDO } from './nameRegistryDO';
import type { PlayerDO } from './playerDO';
import type { RoomDO } from './roomDO';
import { GONE_KEEP_MS, GONE_KEY, goneStill } from '../game/deploy';
import { CLOSE_TOO_FAST, CLOSE_TOO_FAST_REASON, c2sTooBig } from '../game/protocol';
import { RateLimiter } from '../game/rateLimit';
import { Identity, cleanCharacter, cleanName } from '../game/types';
import { H_TEST, PLATFORM_HEADER, cleanHeader } from '../game/stats';
import { VERSION_HEADER } from '../game/gate';

export interface Env {
  PLAYER: DurableObjectNamespace<PlayerDO>;
  ROOM: DurableObjectNamespace<RoomDO>;
  MATCHMAKER: DurableObjectNamespace<MatchmakerDO>;
  MATCH: DurableObjectNamespace<MatchDO>;
  CHAT: DurableObjectNamespace<ChatDO>;
  /** Danh bạ tên duy nhất (src/game/names.ts) — một Durable Object tên "global". */
  NAME_REGISTRY: DurableObjectNamespace<NameRegistryDO>;
  /** Hộp góp ý (src/game/feedback.ts) — một Durable Object tên "global". */
  FEEDBACK_BOX: DurableObjectNamespace<FeedbackBoxDO>;
  /** Đếm lần đăng nhập trang quản trị sai (src/game/adminGuard.ts) — một Durable Object tên "global". */
  ADMIN_GUARD: DurableObjectNamespace<AdminGuardDO>;
  /**
   * Cloudflare KV `coinpybara-config` (wrangler.jsonc kv_namespaces): cấu hình chỉnh được — khoá `config`, `good`, `history:*`
   * (src/game/economy/liveConfig.ts). Chưa gắn thì máy chủ chạy cấu hình gốc trong code (ghi log).
   */
  CONFIG?: KVNamespace;
  /**
   * SECRET — mật khẩu trang quản trị /admin (src/game/adminApi.ts). Đặt bằng `npx wrangler secret put ADMIN_PASSWORD`, KHÔNG ghi vào
   * wrangler.jsonc / git. Chưa đặt thì mọi đường /admin trả 404.
   */
  ADMIN_PASSWORD?: string;
  /** Thống kê (wrangler.jsonc analytics_engine_datasets, dataset coinpybara_stats) — ghi qua src/game/stats.ts. Chạy thử / test không có thì bỏ qua. */
  STATS?: AnalyticsEngineDataset;
  /**
   * SECRET — khoá API Cloudflare CHỈ ĐỌC thống kê (quyền Account ▸ Account Analytics ▸ Read) cho mục Thống kê của trang quản trị
   * (src/game/statsQuery.ts). Đặt bằng `npx.cmd wrangler secret put CF_API_TOKEN`, KHÔNG ghi vào wrangler.jsonc / git. Chưa đặt thì mục Thống kê báo "chưa cài".
   */
  CF_API_TOKEN?: string;
  /** Mã tài khoản Cloudflare (wrangler.jsonc "vars", không phải bí mật) — SQL API của Analytics Engine nằm dưới mã này. */
  CF_ACCOUNT_ID?: string;
  FIREBASE_PROJECT_ID: string;
  /** "1" chỉ khi chạy thử trên máy (.dev.vars). */
  DEV_AUTH?: string;
  /**
   * Thông tin phiên bản Worker (wrangler.jsonc "version_metadata"): `id` đổi mỗi lần deploy — mã deploy của
   * src/game/deploy.ts. `wrangler dev` cấp id ngẫu nhiên mỗi lần chạy.
   */
  CF_VERSION_METADATA?: WorkerVersionMetadata;
  /**
   * SECRET — khoá service account Firebase (nguyên file JSON tải ở Firebase Console ▸ Project settings ▸ Service
   * accounts). Đặt bằng `npx wrangler secret put FIREBASE_SERVICE_ACCOUNT`, KHÔNG ghi vào wrangler.jsonc / git.
   * Dùng cho POST /v1/account/delete (src/game/firebaseAdmin.ts) và gắn email (src/game/emailLink.ts). Chưa đặt thì các
   * lệnh đó trả 503 'not_configured'.
   */
  FIREBASE_SERVICE_ACCOUNT?: string;
  /**
   * Mã khoá web công khai của Firebase (wrangler.jsonc "vars" — chính là "current_key" trong google-services.json của app,
   * không phải bí mật). Gắn email (src/game/emailLink.ts) dùng để đăng nhập tài khoản tạm và nhờ Firebase gửi thư xác minh.
   */
  FIREBASE_WEB_API_KEY?: string;
  /**
   * SECRET — mã đọc hộp góp ý: GET /v1/admin/feedback chỉ nhận header `Authorization: Bearer <mã này>` (src/game/feedback.ts).
   * Đặt bằng `npx wrangler secret put ADMIN_TOKEN`, KHÔNG ghi vào wrangler.jsonc / git. Chưa đặt thì đường đó trả 404.
   */
  ADMIN_TOKEN?: string;
  /** Email hỗ trợ — GET /v1/health (src/game/status.ts). Trống = không có. (Bảo trì + phiên bản app thấp nhất nay là cấu hình trên trang quản trị.) */
  SUPPORT_EMAIL?: string;
  /** "1" = lệnh nạp Ngọc tặng miễn phí chạy (bản thử, economy/topup.ts); khác = 403 disabled. Bản phát hành phải đặt "0". */
  TOPUP_FREE?: string;
}

/** Worker đã kiểm vé rồi mới chuyển tới Durable Object, kèm danh tính trong header (Durable Object không mở ra ngoài). */
export const H_UID = 'X-Coinpybara-Uid';
export const H_NAME = 'X-Coinpybara-Name';
export const H_CHAR = 'X-Coinpybara-Char';

export function identityFrom(req: Request): Identity | null {
  const uid = req.headers.get(H_UID);
  if (!uid) return null;
  return {
    uid, name: cleanName(decodeURIComponent(req.headers.get(H_NAME) ?? '')), characterId: cleanCharacter(req.headers.get(H_CHAR)),
    // Thống kê (src/game/stats.ts): worker đã tính nhãn THỬ (H_TEST); nền tảng + bản app là header của app, forward chuyển nguyên.
    stat: { test: req.headers.get(H_TEST) === '1', platform: cleanHeader(req.headers.get(PLATFORM_HEADER)), app: cleanHeader(req.headers.get(VERSION_HEADER)) },
  };
}

/** Gắn vào mỗi socket: danh tính + lúc nhận kết nối. */
interface Attached extends Identity {
  /** Lúc nhận kết nối (ms). Socket nhận trước khi có trường này thì không có. */
  at?: number;
}

/** Nhận kết nối: gắn danh tính vào socket (còn nguyên sau khi Durable Object ngủ đông rồi thức dậy), tag = uid. */
export function accept(ctx: DurableObjectState, who: Identity): { client: WebSocket; server: WebSocket } {
  const pair = new WebSocketPair();
  const [client, server] = Object.values(pair) as [WebSocket, WebSocket];
  ctx.acceptWebSocket(server, [who.uid]);
  server.serializeAttachment({ ...who, at: Date.now() } satisfies Attached);
  return { client, server };
}

export function who(ws: WebSocket): Identity | null {
  return (ws.deserializeAttachment() as Identity | null) ?? null;
}

function sendRaw(ws: WebSocket, text: string): void {
  try {
    ws.send(text);
  } catch {
    // socket đang đóng — bỏ qua
  }
}

export function send(ws: WebSocket, msg: unknown): void {
  sendRaw(ws, JSON.stringify(msg));
}

export function sendTo(ctx: DurableObjectState, uid: string, msg: unknown): void {
  const text = JSON.stringify(msg);
  for (const ws of ctx.getWebSockets(uid)) sendRaw(ws, text);
}

export function sendAll(ctx: DurableObjectState, msg: unknown): void {
  const text = JSON.stringify(msg);
  for (const ws of ctx.getWebSockets()) sendRaw(ws, text);
}

/** Người này còn kết nối nào khác (ngoài `except`) không. */
export function hasOtherSocket(ctx: DurableObjectState, uid: string, except: WebSocket): boolean {
  return ctx.getWebSockets(uid).some(ws => ws !== except && ws.readyState === WebSocket.OPEN);
}

/**
 * Coi một kết nối là còn sống nếu ping tự trả lời gần nhất (getWebSocketAutoResponseTimestamp — máy khách gửi chuỗi
 * "ping" 4 s một lần, Cloudflare tự trả "pong", xem autoPong) cách đây không quá bấy lâu.
 */
export const ALIVE_MS = 15_000;

/**
 * Kết nối còn sống thật (không chỉ "chưa đóng"): socket chết mà chưa đóng (mất mạng im lặng) vẫn có readyState OPEN,
 * nhưng không còn ping. Chưa ping lần nào (vừa nối, hoặc máy cũ gửi { t: 'ping' } JSON) thì tính theo lúc nhận kết nối.
 */
export function socketAlive(ctx: DurableObjectState, ws: WebSocket, now: number): boolean {
  if (ws.readyState !== WebSocket.OPEN) return false;
  const last = ctx.getWebSocketAutoResponseTimestamp(ws)?.getTime() ?? (ws.deserializeAttachment() as Attached | null)?.at;
  return last != null && now - last <= ALIVE_MS;
}

export function closeAll(ctx: DurableObjectState, uid: string | null, code: number, reason: string): void {
  for (const ws of uid == null ? ctx.getWebSockets() : ctx.getWebSockets(uid)) {
    try {
      ws.close(code, reason);
    } catch {
      // đã đóng
    }
  }
}

/**
 * Chốt tốc độ (lỗi 6.1): mỗi tin WebSocket lấy một token của uid người gửi (xô riêng của từng Durable Object, gộp mọi
 * kết nối của uid đó). Hết token = gửi quá ~5 tin/giây kéo dài → đóng MỌI kết nối của người đó ở đây bằng mã 4429,
 * trả true (bỏ tin, không xử lý). Gọi ĐẦU TIÊN trong webSocketMessage, trước cả parse.
 */
export function tooFast(ctx: DurableObjectState, limiter: RateLimiter, ws: WebSocket, now: number): boolean {
  const id = who(ws);
  if (limiter.take(id?.uid ?? '', now)) return false;
  if (id) closeAll(ctx, id.uid, CLOSE_TOO_FAST, CLOSE_TOO_FAST_REASON);
  else { try { ws.close(CLOSE_TOO_FAST, CLOSE_TOO_FAST_REASON); } catch { /* đã đóng */ } }
  return true;
}

/**
 * Đọc tin JSON từ máy người chơi; không phải JSON / không có `t` thì null. Tin quá protocol.MAX_C2S_BYTES (8 KB) bỏ luôn,
 * không đọc (lỗi 6.5).
 */
export function parse(data: string | ArrayBuffer): Record<string, unknown> | null {
  if (c2sTooBig(data)) return null;
  try {
    const o = JSON.parse(typeof data === 'string' ? data : new TextDecoder().decode(data));
    return o != null && typeof o === 'object' && typeof o.t === 'string' ? o : null;
  } catch {
    return null;
  }
}

export function pong(ws: WebSocket, msg: Record<string, unknown>): void {
  send(ws, { t: 'pong', c: typeof msg.c === 'number' ? msg.c : 0, s: Date.now() });
}

export function upgradeResponse(client: WebSocket): Response {
  return new Response(null, { status: 101, webSocket: client });
}

/** Hạt giống ván: 32 bit ngẫu nhiên an toàn. */
export function newSeed(): number {
  return crypto.getRandomValues(new Uint32Array(1))[0];
}

/**
 * Đặt / xoá hẹn giờ — chỉ khi thật sự đổi: mỗi lần setAlarm tính một dòng ghi (hạn mức gói Free 100.000 dòng/ngày).
 */
/** Ghi dấu "đã xoá vì máy chủ cập nhật" (src/game/deploy.ts GONE_KEY) + hẹn giờ xoá dấu. Gọi SAU deleteAll. */
export async function markGoneForUpdate(ctx: DurableObjectState, now: number): Promise<void> {
  await ctx.storage.put(GONE_KEY, now);
  await ctx.storage.setAlarm(now + GONE_KEEP_MS);
}

/** Có dấu "đã xoá vì máy chủ cập nhật" còn hạn. */
export async function goneForUpdate(ctx: DurableObjectState, now: number): Promise<boolean> {
  return goneStill(await ctx.storage.get<number>(GONE_KEY), now);
}

export async function setAlarm(ctx: DurableObjectState, at: number | null): Promise<void> {
  const cur = await ctx.storage.getAlarm();
  if (at == null) { if (cur != null) await ctx.storage.deleteAlarm(); }
  else if (cur !== at) await ctx.storage.setAlarm(at);
}

/**
 * Ping tự trả lời: máy khách gửi đúng chuỗi "ping", Cloudflare trả "pong" mà KHÔNG đánh thức Durable Object (không tính
 * lượt gọi, không tốn CPU). Tin { t: "ping" } kiểu cũ vẫn trả lời như trước.
 */
export const AUTO_PING = "ping";
export const AUTO_PONG = "pong";
export function autoPong(ctx: DurableObjectState): void {
  ctx.setWebSocketAutoResponse(new WebSocketRequestResponsePair(AUTO_PING, AUTO_PONG));
}
