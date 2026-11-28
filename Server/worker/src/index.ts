// Máy chủ Coinpybara trên Cloudflare Workers. Worker kiểm vé đăng nhập Firebase rồi chuyển yêu cầu tới Durable Object.
//
//   GET  /v1/health                    → { ok, time }
//   GET  /v1/me                        → { uid, ban, matchId }        khoá ghép + ván đang chơi (để vào lại)
//   POST /v1/rooms                     → { code }                     mở phòng chờ, mình là chủ
//   GET  /v1/rooms/{mã 6 số}   (WS)    phòng chờ
//   GET  /v1/mm                (WS)    ghép bàn
//   GET  /v1/matches/{id}      (WS)    ván đấu
//   GET  /v1/matches/{id}/resume       → thông tin màn Vào lại
//
// Vé: header "Authorization: Bearer <Firebase ID token>" hoặc ?token=…  Tên + nhân vật: ?name=…&char=…
// Tin nhắn WebSocket: src/game/protocol.ts.
import { verifyIdToken } from './game/auth';
import { Identity, cleanCharacter, cleanName } from './game/types';
import { Env, H_CHAR, H_NAME, H_UID } from './do/common';

export { PlayerDO } from './do/playerDO';
export { RoomDO } from './do/roomDO';
export { MatchmakerDO } from './do/matchmakerDO';
export { MatchDO } from './do/matchDO';

const json = (body: unknown, status = 200) =>
  new Response(JSON.stringify(body), { status, headers: { 'content-type': 'application/json; charset=utf-8' } });

async function identify(req: Request, url: URL, env: Env): Promise<Identity | null> {
  const auth = req.headers.get('Authorization') ?? '';
  const token = auth.startsWith('Bearer ') ? auth.slice(7) : url.searchParams.get('token') ?? '';
  const uid = await verifyIdToken(token, { projectId: env.FIREBASE_PROJECT_ID, devAuth: env.DEV_AUTH === '1' });
  if (uid == null) return null;
  return { uid, name: cleanName(url.searchParams.get('name')), characterId: cleanCharacter(url.searchParams.get('char')) };
}

/** Chuyển kết nối WebSocket tới Durable Object, kèm danh tính đã kiểm. */
function forward(req: Request, stub: { fetch(r: Request): Promise<Response> }, who: Identity): Promise<Response> {
  if (req.headers.get('Upgrade') !== 'websocket') return Promise.resolve(new Response('expected websocket', { status: 426 }));
  const headers = new Headers(req.headers);
  headers.set(H_UID, who.uid);
  headers.set(H_NAME, encodeURIComponent(who.name));
  headers.set(H_CHAR, who.characterId);
  return stub.fetch(new Request(req.url, { method: 'GET', headers }));
}

function newRoomCode(): string {
  return String(100000 + (crypto.getRandomValues(new Uint32Array(1))[0] % 900000));
}

export default {
  async fetch(req: Request, env: Env): Promise<Response> {
    const url = new URL(req.url);
    const path = url.pathname.replace(/\/+$/, '');

    if (path === '/v1/health') return json({ ok: true, time: Date.now() });

    const who = await identify(req, url, env);
    if (who == null) return json({ error: 'unauthorized' }, 401);

    if (path === '/v1/me' && req.method === 'GET') {
      const s = await env.PLAYER.get(env.PLAYER.idFromName(who.uid)).status(Date.now());
      return json({ uid: who.uid, ...s });
    }

    if (path === '/v1/rooms' && req.method === 'POST') {
      for (let i = 0; i < 8; i++) {
        const code = newRoomCode();
        if (await env.ROOM.get(env.ROOM.idFromName(code)).create(code, who)) return json({ code });
      }
      return json({ error: 'busy' }, 503);
    }

    let m = /^\/v1\/rooms\/(\d{6})$/.exec(path);
    if (m) return forward(req, env.ROOM.get(env.ROOM.idFromName(m[1])), who);

    if (path === '/v1/mm') return forward(req, env.MATCHMAKER.get(env.MATCHMAKER.idFromName('global')), who);

    m = /^\/v1\/matches\/(m_[a-z0-9]{12})(\/resume)?$/.exec(path);
    if (m) {
      const stub = env.MATCH.get(env.MATCH.idFromName(m[1]));
      if (!m[2]) return forward(req, stub, who);
      const info = await stub.resumeInfo(who.uid);
      if (info == null) return json({ error: 'notFound' }, 404);
      if (info.ended) await env.PLAYER.get(env.PLAYER.idFromName(who.uid)).clearMatch(m[1]);
      return json(info);
    }

    return json({ error: 'notFound' }, 404);
  },
} satisfies ExportedHandler<Env>;
