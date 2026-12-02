// Máy chủ Coinpybara trên Cloudflare Workers. Worker kiểm vé đăng nhập Firebase rồi chuyển yêu cầu tới Durable Object.
//
//   GET  /v1/health                    → { ok, time }
//   GET  /v1/me                        → { uid, ban, matchId }        khoá ghép + ván đang chơi (để vào lại)
//   POST /v1/rooms                     → { code }                     mở phòng chờ, mình là chủ (bản app cũ — app mới dùng /v1/rooms/new)
//   GET  /v1/rooms/new         (WS)    mở phòng chờ + vào luôn trong MỘT lần nối (đỡ một lượt đi-về); mã phòng có trong tin 'room'
//   POST /v1/solo                      → { matchId }                  ván một người: body { mode: "bots", players: 2–4 }
//                                                                     hoặc { mode: "tutorial", level: 1–10 }; rồi nối /v1/matches/{id}
//   GET  /v1/rooms/{mã 6 số}   (WS)    phòng chờ
//   POST /v1/rooms/{mã}/leave          → { ok }                       rời phòng (không cần kết nối phòng còn sống)
//   GET  /v1/mm                (WS)    ghép bàn
//   POST /v1/mm/cancel                 → { ok }                       HUỶ GHÉP, body { ticketId? } (không cần kết nối ghép còn sống)
//   GET  /v1/chat              (WS)    chat Thế giới ở màn hình chính (src/do/chatDO.ts)
//   GET  /v1/matches/{id}      (WS)    ván đấu
//   GET  /v1/matches/{id}/resume       → thông tin màn Vào lại
//   GET  /v1/session?sid=…&claim=1|0 (WS) phiên máy — mỗi tài khoản một máy (src/game/session.ts); { t:'session', ok } /
//                                                                     { t:'kicked' } + đóng 4409. Header X-Coinpybara-Session
//                                                                     sai phiên → 403 { error:'kicked' } ở các đường ghi / mở ván
//   GET  /v1/profile                   → { rev, profile }             hồ sơ lưu hộ (rev 0, profile null = chưa có)
//   PUT  /v1/profile                   → { rev }                      body { baseRev, profile }; 400 { error:'invalid', reason }
//                                                                     (kiểm mức 1 — src/game/profile.ts); 409 { error:'conflict',
//                                                                     rev, profile } = máy khác đã ghi trước (bản đang cất)
//   POST /v1/account/delete            → { ok }                       xoá tài khoản Firebase của người gửi vé (CHỈ nhận
//                                                                     vé ở header) — src/game/firebaseAdmin.ts
//
// Vé: header "Authorization: Bearer <Firebase ID token>" (mọi đường, kể cả WebSocket) hoặc ?token=… (app cũ).
// Tên + nhân vật: ?name=…&char=…  Tin nhắn WebSocket: src/game/protocol.ts.
// Chốt chặn (lỗi 6.1): mở quá OPEN_LIMIT ván một người — hoặc phòng — trong OPEN_WINDOW_MS → 429 { error: 'tooMany',
// retryAfterMs } (header Retry-After, giây); gửi tin WebSocket quá nhanh → đóng kết nối mã 4429 (do/common.tooFast).
import { bearerToken, verifyIdToken } from './game/auth';
import { AdminTokens, deleteAccount } from './game/firebaseAdmin';
import { PROFILE_MAX_CHARS, PutResult, parseProfilePut } from './game/profile';
import { OpenKind } from './game/rateLimit';
import { SESSION_HEADER } from './game/session';
import { parseSolo, soloRecord } from './game/solo';
import { Identity, cleanCharacter, cleanName, newId } from './game/types';
import { Env, H_CHAR, H_NAME, H_UID, newSeed } from './do/common';

export { PlayerDO } from './do/playerDO';
export { RoomDO } from './do/roomDO';
export { MatchmakerDO } from './do/matchmakerDO';
export { MatchDO } from './do/matchDO';
export { ChatDO } from './do/chatDO';

const json = (body: unknown, status = 200) =>
  new Response(JSON.stringify(body), { status, headers: { 'content-type': 'application/json; charset=utf-8' } });

async function identify(req: Request, url: URL, env: Env): Promise<Identity | null> {
  // Header trước (app mới, cả WebSocket — lỗi 6.6), ?token= sau (app cũ).
  const token = bearerToken(req.headers.get('Authorization')) ?? url.searchParams.get('token') ?? '';
  const uid = await verifyIdToken(token, { projectId: env.FIREBASE_PROJECT_ID, devAuth: env.DEV_AUTH === '1' });
  if (uid == null) return null;
  return { uid, name: cleanName(url.searchParams.get('name')), characterId: cleanCharacter(url.searchParams.get('char')) };
}

/**
 * Chuyển kết nối WebSocket tới Durable Object, kèm danh tính đã kiểm. Vé (header Authorization, ?token=) KHÔNG đi tiếp
 * xuống Durable Object — ở đó không cần, và đỡ lọt vào đâu đó.
 */
function forward(req: Request, stub: { fetch(r: Request): Promise<Response> }, who: Identity): Promise<Response> {
  if (req.headers.get('Upgrade') !== 'websocket') return Promise.resolve(new Response('expected websocket', { status: 426 }));
  const headers = new Headers(req.headers);
  headers.delete('Authorization');
  headers.set(H_UID, who.uid);
  headers.set(H_NAME, encodeURIComponent(who.name));
  headers.set(H_CHAR, who.characterId);
  const url = new URL(req.url);
  url.searchParams.delete('token');
  return stub.fetch(new Request(url.toString(), { method: 'GET', headers }));
}

/**
 * Chốt số lần mở ván một người / phòng của tài khoản (lỗi 6.1, đếm ở PlayerDO): quá thì trả 429 kèm thời gian chờ,
 * được thì null (đã tính một lần mở).
 */
async function openLimited(env: Env, uid: string, kind: OpenKind): Promise<Response | null> {
  const r = await env.PLAYER.get(env.PLAYER.idFromName(uid)).allowOpen(kind, Date.now());
  if (r.ok) return null;
  return new Response(JSON.stringify({ error: 'tooMany', retryAfterMs: r.retryAfterMs }), {
    status: 429,
    headers: { 'content-type': 'application/json; charset=utf-8', 'retry-after': String(Math.ceil(r.retryAfterMs / 1000)) },
  });
}

/** Access token quản trị Firebase — nhớ trong isolate tới gần hết hạn (src/game/firebaseAdmin.ts). */
const adminTokens = new AdminTokens((u, init) => fetch(u, init), msg => console.error(msg));

/** Đường phải đúng phiên máy mới được làm (src/game/session.ts). Đọc (GET hồ sơ, /v1/me, /resume), chat, rời / huỷ thì không. */
function guardedBySession(path: string, method: string): boolean {
  if (path === '/v1/profile') return method === 'PUT';
  return path === '/v1/rooms' || path === '/v1/solo' || path === '/v1/rooms/new' || path === '/v1/mm'
    || /^\/v1\/rooms\/\d{6}$/.test(path) || /^\/v1\/matches\/m_[a-z0-9]{12}$/.test(path);
}

function newRoomCode(): string {
  return String(100000 + (crypto.getRandomValues(new Uint32Array(1))[0] % 900000));
}

export default {
  async fetch(req: Request, env: Env): Promise<Response> {
    const url = new URL(req.url);
    const path = url.pathname.replace(/\/+$/, '');

    if (path === '/v1/health') return json({ ok: true, time: Date.now() });

    // Xoá tài khoản (lỗi 4.3): trả lời theo dạng { ok, code } riêng, vé CHỈ ở header, không nhận vé chạy thử "dev:".
    if (path === '/v1/account/delete') {
      if (req.method !== 'POST') return json({ ok: false, code: 'method_not_allowed' }, 405);
      const r = await deleteAccount(req.headers.get('Authorization'), {
        projectId: env.FIREBASE_PROJECT_ID,
        serviceAccountJson: env.FIREBASE_SERVICE_ACCOUNT,
        verify: token => verifyIdToken(token, { projectId: env.FIREBASE_PROJECT_ID, devAuth: false }),
        tokens: adminTokens,
        fetcher: (u, init) => fetch(u, init),
        wipePlayer: uid => env.PLAYER.get(env.PLAYER.idFromName(uid)).wipe(),
        now: Date.now(),
        log: msg => console.error(msg),
      });
      return json(r.body, r.status);
    }

    const who = await identify(req, url, env);
    if (who == null) return json({ error: 'unauthorized' }, 401);

    // Phiên máy (mỗi tài khoản một máy — 01/12/2026, src/game/session.ts): kết nối giữ suốt từ màn Loading.
    if (path === '/v1/session') return forward(req, env.PLAYER.get(env.PLAYER.idFromName(who.uid)), who);

    // Máy đã bị máy khác đẩy ra thì không được lưu hồ sơ, mở ván, phòng, ghép bàn (kể cả khi lỡ không nhận tin đẩy ra).
    if (guardedBySession(path, req.method)) {
      const sid = req.headers.get(SESSION_HEADER);
      if (sid && !(await env.PLAYER.get(env.PLAYER.idFromName(who.uid)).sessionOk(sid))) return json({ error: 'kicked' }, 403);
    }

    if (path === '/v1/me' && req.method === 'GET') {
      const s = await env.PLAYER.get(env.PLAYER.idFromName(who.uid)).status(Date.now());
      return json({ uid: who.uid, ...s });
    }

    // Hồ sơ lưu hộ (01/12/2026, src/game/profile.ts).
    if (path === '/v1/profile') {
      const player = env.PLAYER.get(env.PLAYER.idFromName(who.uid));
      if (req.method === 'GET') return json(await player.getProfile());
      if (req.method !== 'PUT') return json({ error: 'methodNotAllowed' }, 405);
      const size = Number(req.headers.get('content-length') ?? '0');
      if (size > PROFILE_MAX_CHARS * 4) return json({ error: 'invalid', reason: 'tooBig' }, 413);
      const put = parseProfilePut(await req.text());
      if (typeof put === 'string') {
        console.warn(`[profile] ${who.uid}: từ chối hồ sơ (${put})`);
        return json({ error: 'invalid', reason: put }, 400);
      }
      // Kiểu trả qua RPC của Durable Object làm mất kiểu Record<string, unknown> — ép lại đúng kiểu putProfile trả.
      const r = (await player.putProfile(put.baseRev, put.profile)) as unknown as PutResult;
      if ('current' in r) return json({ error: 'conflict', rev: r.current.rev, profile: r.current.profile }, 409);
      return json({ rev: r.rev });
    }

    if (path === '/v1/rooms' && req.method === 'POST') {
      const limited = await openLimited(env, who.uid, 'room');
      if (limited) return limited;
      for (let i = 0; i < 8; i++) {
        const code = newRoomCode();
        if (await env.ROOM.get(env.ROOM.idFromName(code)).create(code, who)) return json({ code });
      }
      return json({ error: 'busy' }, 503);
    }

    if (path === '/v1/solo' && req.method === 'POST') {
      let body: unknown = null;
      try { body = await req.json(); } catch { /* không phải JSON */ }
      const spec = parseSolo(body);
      if (spec == null) return json({ error: 'badRequest' }, 400);
      const limited = await openLimited(env, who.uid, 'solo');
      if (limited) return limited;
      const matchId = newId(Math.random, 'm_');
      await env.MATCH.get(env.MATCH.idFromName(matchId)).init(soloRecord(matchId, newSeed(), who, spec, Date.now()));
      return json({ matchId });
    }

    // Lập đội: tạo phòng rồi chuyển luôn kết nối vào phòng đó (user chốt 29/11/2026 — trước là POST rồi mới nối, 2 lượt đi-về).
    if (path === '/v1/rooms/new') {
      if (req.headers.get('Upgrade') !== 'websocket') return new Response('expected websocket', { status: 426 });
      const limited = await openLimited(env, who.uid, 'room');
      if (limited) return limited;
      for (let i = 0; i < 8; i++) {
        const code = newRoomCode();
        const stub = env.ROOM.get(env.ROOM.idFromName(code));
        if (await stub.create(code, who)) return forward(req, stub, who);
      }
      return json({ error: 'busy' }, 503);
    }

    // Rời phòng bằng HTTP (lỗi soát Unity #1, 30/11/2026): không cần kết nối phòng còn sống.
    let m = /^\/v1\/rooms\/(\d{6})\/leave$/.exec(path);
    if (m) {
      if (req.method !== 'POST') return json({ error: 'methodNotAllowed' }, 405);
      await env.ROOM.get(env.ROOM.idFromName(m[1])).leaveBy(who.uid);
      return json({ ok: true });
    }

    m = /^\/v1\/rooms\/(\d{6})$/.exec(path);
    if (m) return forward(req, env.ROOM.get(env.ROOM.idFromName(m[1])), who);

    if (path === '/v1/chat') return forward(req, env.CHAT.get(env.CHAT.idFromName('world')), who);

    if (path === '/v1/mm') return forward(req, env.MATCHMAKER.get(env.MATCHMAKER.idFromName('global')), who);

    // HUỶ GHÉP bằng HTTP (lỗi soát Unity #4, 30/11/2026): không cần kết nối ghép bàn còn sống. Body { ticketId? }.
    if (path === '/v1/mm/cancel') {
      if (req.method !== 'POST') return json({ error: 'methodNotAllowed' }, 405);
      let body: unknown = null;
      try { body = await req.json(); } catch { /* không có body */ }
      const t = (body as { ticketId?: unknown } | null)?.ticketId;
      await env.MATCHMAKER.get(env.MATCHMAKER.idFromName('global')).cancelBy(who.uid, typeof t === 'string' && t ? t : undefined);
      return json({ ok: true });
    }

    m = /^\/v1\/matches\/(m_[a-z0-9]{12})(\/resume)?$/.exec(path);
    if (m) {
      const stub = env.MATCH.get(env.MATCH.idFromName(m[1]));
      if (!m[2]) return forward(req, stub, who);
      const info = await stub.resumeInfo(who.uid);
      if (info == null) return json({ error: 'notFound' }, 404);
      // Ván đã xong khi người này vắng (con trỏ "ván đang chơi" được giữ lại cho họ, xem matchDO.flush): đã báo cho họ
      // biết (ended = true) thì gỡ, lần mở game sau không hỏi lại.
      if (info.ended) await env.PLAYER.get(env.PLAYER.idFromName(who.uid)).clearMatch(m[1]);
      return json(info);
    }

    return json({ error: 'notFound' }, 404);
  },
} satisfies ExportedHandler<Env>;
