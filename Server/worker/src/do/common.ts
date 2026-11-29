// Dùng chung cho các Durable Object: môi trường, kết nối WebSocket (kiểu "ngủ đông" — không tốn tiền khi không ai gửi gì).
import type { ChatDO } from './chatDO';
import type { MatchDO } from './matchDO';
import type { MatchmakerDO } from './matchmakerDO';
import type { PlayerDO } from './playerDO';
import type { RoomDO } from './roomDO';
import { Identity, cleanCharacter, cleanName } from '../game/types';

export interface Env {
  PLAYER: DurableObjectNamespace<PlayerDO>;
  ROOM: DurableObjectNamespace<RoomDO>;
  MATCHMAKER: DurableObjectNamespace<MatchmakerDO>;
  MATCH: DurableObjectNamespace<MatchDO>;
  CHAT: DurableObjectNamespace<ChatDO>;
  FIREBASE_PROJECT_ID: string;
  /** "1" chỉ khi chạy thử trên máy (.dev.vars). */
  DEV_AUTH?: string;
}

/** Worker đã kiểm vé rồi mới chuyển tới Durable Object, kèm danh tính trong header (Durable Object không mở ra ngoài). */
export const H_UID = 'X-Coinpybara-Uid';
export const H_NAME = 'X-Coinpybara-Name';
export const H_CHAR = 'X-Coinpybara-Char';

export function identityFrom(req: Request): Identity | null {
  const uid = req.headers.get(H_UID);
  if (!uid) return null;
  return { uid, name: cleanName(decodeURIComponent(req.headers.get(H_NAME) ?? '')), characterId: cleanCharacter(req.headers.get(H_CHAR)) };
}

/** Nhận kết nối: gắn danh tính vào socket (còn nguyên sau khi Durable Object ngủ đông rồi thức dậy), tag = uid. */
export function accept(ctx: DurableObjectState, who: Identity): { client: WebSocket; server: WebSocket } {
  const pair = new WebSocketPair();
  const [client, server] = Object.values(pair) as [WebSocket, WebSocket];
  ctx.acceptWebSocket(server, [who.uid]);
  server.serializeAttachment(who);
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

export function closeAll(ctx: DurableObjectState, uid: string | null, code: number, reason: string): void {
  for (const ws of uid == null ? ctx.getWebSockets() : ctx.getWebSockets(uid)) {
    try {
      ws.close(code, reason);
    } catch {
      // đã đóng
    }
  }
}

/** Đọc tin JSON từ máy người chơi; không phải JSON / không có `t` thì null. */
export function parse(data: string | ArrayBuffer): Record<string, unknown> | null {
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
