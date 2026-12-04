// Máy chủ Coinpybara trên Cloudflare Workers. Worker kiểm vé đăng nhập Firebase rồi chuyển yêu cầu tới Durable Object.
//
//   GET  /v1/health                    → { ok, time, maintenanceUntil?, minAppVersion?, supportEmail? }   không cần vé
//                                                                     (src/game/status.ts; bảo trì + bản app thấp nhất là CẤU HÌNH — gốc config/gate.json, chỉnh ở /admin)
//   GET  /v1/config                    → { ok, version, shop, gacha, quests, achievements, tutorialQuyt }   cấu hình chỉnh được cho app (giá, ưu đãi, Rung Cây,
//                                                                     nhiệm vụ, thành tựu, thưởng Hướng dẫn); không cần vé nhưng qua chốt bảo trì / phiên bản.
//                                                                     ETag = version; If-None-Match trùng → 304 không thân; Cache-Control: no-cache (src/game/appConfig.ts)
//   GET  /v1/me                        → { uid, ban, matchId }        khoá ghép + ván đang chơi (để vào lại)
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
//   POST /v1/matches/{id}/leave        → { ok }                       Rời ván không cần kết nối ván (rà lỗi 02/12 #41)
//   GET  /v1/session?sid=…&claim=1|0 (WS) phiên máy — mỗi tài khoản một máy (src/game/session.ts); { t:'session', ok } /
//                                                                     { t:'kicked' } + đóng 4409. Header X-Coinpybara-Session
//                                                                     sai phiên → 403 { error:'kicked' } ở các đường ghi / mở ván
//   GET  /v1/history                   → { ok, entries }              20 ván gần nhất của người gửi vé, mới → cũ (K33 — src/game/history.ts)
//   GET  /v1/state                     → { ok, rev, state, serverTime }   state của tài khoản (tiền, đồ, tiến trình — máy chủ giữ,
//                                                                     src/game/economy/); chưa có → 404 { ok:false, code:'noState' };
//                                                                     tài khoản vừa xoá → 401 { ok:false, code:'deleted' }. Lần GET đầu mỗi ngày giờ Việt Nam
//                                                                     còn GHI ngày ghé + chuỗi ngày và làm mới nhiệm vụ Hằng ngày (rev + 1)
//   POST /v1/account/init              → { ok, created, rev, state, serverTime }  tạo state cho tài khoản mới (làm lại thì trả state
//                                                                     đang có, created:false); sai phiên → 403 'kicked'
//                                                                     Tài khoản mới đăng ký bằng Google / Facebook / Apple / Email (vé có cách đăng nhập thật — verifyIdTokenClaims)
//                                                                     được tặng luôn thư Quà chào mừng (created:true mới có); khách thì không (src/game/economy/mail.ts)
//   POST /v1/account/linked            → { ok, given, rev, state, mail, serverTime }  app gọi sau khi khách liên kết Google / Facebook và đã làm mới vé:
//                                                                     vé có cách đăng nhập thật + state chưa nhận quà nào → thêm thư Quà liên kết (given:true, MỘT lần
//                                                                     trong đời); gọi lại / vé vẫn là khách → given:false. Chưa có state → 404 noState; sai phiên → 403 'kicked'
//   GET  /v1/mail                      → { ok, items, serverTime }    hộp thư (mới nhất ở đầu, ≤ 100 thư; chữ do máy chủ viết); chưa có state → 404 noState;
//                                                                     tài khoản vừa xoá → 401 deleted. Đường đọc, không chặn theo phiên máy
//   GET  /v1/players/{id}/card         → { ok, card }                 hồ sơ công khai của người khác (K27): { name, characterId, diceId, backId, played, wins,
//                                                                     relics, auctions, streak, recentRanks, areaDone[], areaTotal[] } — không uid, email.
//                                                                     Bot (id bắt đầu "bot_"), người chưa có state / không có / vừa xoá → { ok:true, card:null }
//                                                                     (cùng dạng, không để lộ khác biệt); id sai dạng → 400. Đường đọc, không chặn theo phiên máy
//   POST /v1/dev/reset                 → như /v1/account/init        CHỈ khi chạy thử (DEV_AUTH=1) hoặc header X-Admin-Token đúng ADMIN_TOKEN (không thì 404):
//                                                                     xoá state + hộp thư của tài khoản trong vé (giữ lịch sử, tên, phiên) rồi init lại, kể cả quà chào mừng
//   POST /v1/cmd/<lệnh>                → { ok, rev, state, result?, mail?, serverTime }  body { reqId, ...tham số }; reqId 8–64 ký tự [A-Za-z0-9_-];
//                                                                     gửi lại cùng reqId thì trả kết quả cũ, không làm lại. Lệnh thư (mailRead|mailClaim|mailDelete|
//                                                                     mailPopupShown, body { reqId, id }) trả thêm `mail` = hộp thư hiện tại. Lỗi: { ok:false,
//                                                                     code, reason? } với code insufficient|owned|locked|notActive|priceChanged|
//                                                                     alreadyClaimed|notReady|invalid|tooMany|disabled|notImplemented|noState|deleted|
//                                                                     unknownOp|limit|internal (src/game/economy/commands.ts). 20 lệnh / 10 s mỗi tài khoản.
//                                                                     Riêng tutorialComplete { level, matchId }: trước khi chạy lệnh, worker nhờ ván Hướng dẫn đó (nếu mã đúng
//                                                                     dạng m_xxxxxxxxxxxx) CHỐT SỚM khi là màn AllStepsDone 1–3 của đúng người gửi (MatchDO.finishTutorial)
//   POST /v1/account/delete            → { ok }                       xoá tài khoản Firebase của người gửi vé (CHỈ nhận
//                                                                     vé ở header) — src/game/firebaseAdmin.ts
//   POST /v1/account/email/start       → { ok, verified }             gắn email, bước 1: gửi thư xác minh, CHƯA gắn gì;
//                                                                     body { email } — src/game/emailLink.ts (lỗi 4.10)
//   POST /v1/account/email/finish      → { ok }                       bước 2: email đã xác minh → gắn email + mật khẩu;
//                                                                     body { email, password }. Cả hai CHỈ nhận vé ở header. Gắn xong mà vé là của KHÁCH
//                                                                     (chưa có cách đăng nhập nào) → tặng thư Quà liên kết (lỗi #7); tặng hỏng chỉ ghi log
//   POST /v1/name/check                → { ok, taken }                tên đã có NGƯỜI KHÁC dùng chưa; body { name } (K19 — src/game/names.ts)
//   POST /v1/name/claim                → { ok }                       giữ chỗ tên (đặt / đổi tên), trả tên cũ; body { name };
//                                                                     409 { ok:false, code:'taken' }, 400 { ok:false, code:'invalid' }. So trùng chính xác
//                                                                     (hoa / thường, dấu) sau khi cắt khoảng trắng + NFC. Mã phiên máy: có gửi thì phải đúng
//                                                                     (màn Đặt tên lần đầu chưa có phiên nên không gửi)
//   POST /v1/feedback                  → { ok }                       góp ý của người chơi; body { type: bug|idea|other, text, device? };
//                                                                     429 { ok:false, code:'too_many', retryAfterMs } (1 / 60 s, 5 / ngày) — src/game/feedback.ts
//   GET  /v1/admin/feedback?since=<ms> → { entries }                  đọc góp ý, cũ → mới; header Authorization: Bearer <ADMIN_TOKEN>;
//                                                                     chưa đặt secret ADMIN_TOKEN → 404. Không cần vé người chơi (npm run feedback)
//   GET  /admin                        → trang quản trị (HTML). Đứng TRƯỚC chốt bảo trì / phiên bản. Chưa đặt secret ADMIN_PASSWORD → mọi đường /admin trả 404
//   POST /admin/api/login | logout     → { ok } + cookie cpb_admin 12 giờ; sai mật khẩu 401, quá 5 lần / 15 phút (30 / giờ toàn bộ) 429 'locked' (AdminGuardDO)
//   GET  /admin/api/config             → { version, sections: { <mục>: { base, live, overridden } }, names, kvError? }   cấu hình gốc / đang chạy từng mục
//   PUT  /admin/api/config/<mục>       → như GET   body { baseVersion, value }, value null = về gốc; 400 { errors } sai | 409 baseVersion lệch
//   GET  /admin/api/history/<mục>      → [{ savedAt, value }]         30 bản cũ gần nhất, mới → cũ. Mọi POST / PUT cần header X-Admin: 1 (src/game/adminApi.ts)
//
// Vé: header "Authorization: Bearer <Firebase ID token>" (mọi đường, kể cả WebSocket). ?token=… CHỈ nhận khi chạy máy chủ trên
// máy (DEV_AUTH=1 — test e2e: WebSocket của Node không đặt được header); bản thật bỏ hẳn, cùng POST /v1/rooms (rà lỗi 02/12 K24).
// Chốt chặn trước Durable Object (src/game/gate.ts): bảo trì → 503 'maintenance', app cũ hơn bản thấp nhất → 426 'update' (hai thứ này là
// cấu hình đang chạy — src/game/economy/liveConfig.ts: gốc trong code + phần chỉnh trên Cloudflare KV, nhớ đệm 60 s)
// (mọi đường trừ /v1/health và /admin), tài khoản bị khoá → 403 'banned', sai / thiếu mã phiên → 403 'kicked'. WebSocket thì nhận rồi
// đóng ngay bằng mã riêng (4503 / 4426 / 4423 / 4409) kèm một tin { t: <lỗi> }.
// Chơi online (/v1/mm, /v1/rooms/new, /v1/rooms/{mã}): tài khoản CÓ state mà chưa xong Hướng dẫn màn 1–3 → 403 { error:'tutorialRequired' }
// (WebSocket: tin { t:'tutorialRequired' } rồi đóng 4424); chưa có state (app cũ) thì được qua.
// Tên: ?name=… (app khai). Nhân vật: tài khoản CÓ state thì máy chủ lấy từ state.equipped.Character (câu 10 — bỏ qua ?char=) ở /v1/solo,
// /v1/rooms/new, /v1/rooms/{mã}, /v1/mm; chưa có state (app cũ) thì vẫn theo ?char=… Tin nhắn WebSocket: src/game/protocol.ts.
// Chốt chặn (lỗi 6.1): mở quá OPEN_LIMIT ván một người — hoặc phòng — trong OPEN_WINDOW_MS → 429 { error: 'tooMany',
// retryAfterMs } (header Retry-After, giây); gửi tin WebSocket quá nhanh → đóng kết nối mã 4429 (do/common.tooFast).
// Thống kê (Docs/KeHoach_ThongKe.md Đợt 6, src/game/stats.ts): mỗi yêu cầu có vé được gắn nhãn máy (THỬ / nền tảng X-Coinpybara-Platform / bản app) — truyền
// xuống Durable Object qua header X-Coinpybara-Test (WebSocket) hoặc tham số RPC (PlayerDO); điểm `error` (lỗi 500 / ném lỗi, đường gọi đã chuẩn hoá) và
// `tut_start` ghi ở đây. Ghi không chờ, lỗi ghi không ảnh hưởng yêu cầu.
import { bearerToken, verifyIdToken, verifyIdTokenClaims } from './game/auth';
import { handleAdmin } from './game/adminApi';
import { appConfigResponse } from './game/appConfig';
import { BANNED, Refusal, TUTORIAL_REQUIRED, VERSION_HEADER, serverGate } from './game/gate';
import { ERROR_STATUS, isCommandOp, validReqId } from './game/economy/commands';
import { PlayerCard } from './game/economy/card';
import { liveState } from './game/economy/liveConfig';
import { giftProvider } from './game/economy/mail';
import { EmailDeps, finishEmailLink, startEmailLink } from './game/emailLink';
import { adminAllowed, cleanAppVersion, parseFeedback, parseSince } from './game/feedback';
import { AdminTokens, deleteAccount } from './game/firebaseAdmin';
import { normalizeName } from './game/names';
import { OpenKind } from './game/rateLimit';
import { CLOSE_KICKED, SESSION_HEADER } from './game/session';
import { healthBody } from './game/status';
import { parseSolo, soloRecord } from './game/solo';
import { H_TEST, PLATFORM_HEADER, StatClient, allowErrorPoint, statClient, statRoute, testerSet, writeStats } from './game/stats';
import { Identity, cleanCharacter, cleanName, newId } from './game/types';
import { Env, H_CHAR, H_NAME, H_UID, newSeed } from './do/common';

export { AdminGuardDO } from './do/adminGuardDO';
export { PlayerDO } from './do/playerDO';
export { RoomDO } from './do/roomDO';
export { MatchmakerDO } from './do/matchmakerDO';
export { MatchDO } from './do/matchDO';
export { ChatDO } from './do/chatDO';
export { NameRegistryDO } from './do/nameRegistryDO';
export { FeedbackBoxDO } from './do/feedbackDO';

const json = (body: unknown, status = 200) =>
  new Response(JSON.stringify(body), { status, headers: { 'content-type': 'application/json; charset=utf-8' } });

/** Danh tính từ vé + các cách đăng nhập đang gắn vào tài khoản (TokenClaims.identities — quà chào mừng / liên kết dựa vào đây). */
interface Authed { who: Identity; identities: string[] }

async function identify(req: Request, url: URL, env: Env): Promise<Authed | null> {
  // Header (cả WebSocket — lỗi 6.6). ?token= chỉ khi chạy trên máy (test e2e) — rà lỗi 02/12 K24.
  const dev = env.DEV_AUTH === '1';
  const token = bearerToken(req.headers.get('Authorization')) ?? (dev ? url.searchParams.get('token') : null) ?? '';
  const claims = await verifyIdTokenClaims(token, { projectId: env.FIREBASE_PROJECT_ID, devAuth: env.DEV_AUTH === '1' });
  if (claims == null) return null;
  return {
    who: { uid: claims.uid, name: cleanName(url.searchParams.get('name')), characterId: cleanCharacter(url.searchParams.get('char')) },
    identities: claims.identities,
  };
}

/**
 * Chuyển kết nối WebSocket tới Durable Object, kèm danh tính đã kiểm. Vé (header Authorization, ?token=) KHÔNG đi tiếp
 * xuống Durable Object — ở đó không cần, và đỡ lọt vào đâu đó.
 */
function forward(req: Request, stub: { fetch(r: Request): Promise<Response> }, who: Identity, client: StatClient): Promise<Response> {
  if (req.headers.get('Upgrade') !== 'websocket') return Promise.resolve(new Response('expected websocket', { status: 426 }));
  const headers = new Headers(req.headers);
  headers.delete('Authorization');
  headers.set(H_TEST, client.test ? '1' : '0');   // thống kê: Durable Object đọc lại qua identityFrom (nền tảng + bản app đã nằm sẵn trong header của app)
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

const KICKED: Refusal = { status: 403, body: { error: 'kicked' }, close: CLOSE_KICKED };

/**
 * Từ chối một yêu cầu: HTTP → JSON kèm mã; WebSocket → nhận rồi gửi { t: <lỗi>, … } và đóng bằng mã riêng (máy không đọc
 * được thân trả lời của lần bắt tay hỏng).
 */
function refuse(req: Request, r: Refusal): Response {
  if (req.headers.get('Upgrade') !== 'websocket') return json(r.body, r.status);
  const pair = new WebSocketPair();
  const [client, server] = Object.values(pair) as [WebSocket, WebSocket];
  server.accept();
  try {
    server.send(JSON.stringify({ t: r.body.error, ...r.body }));
    server.close(r.close, r.body.error);
  } catch { /* máy đã đóng */ }
  return new Response(null, { status: 101, webSocket: client });
}

/**
 * Mã phiên máy (src/game/session.ts) của yêu cầu có còn đúng không. Thiếu mã phiên: bản thật coi như đã bị đẩy ra (app từ
 * 02/12 luôn gửi; app cũ không gửi — rà lỗi 02/12 K24); chạy trên máy (DEV_AUTH=1, test e2e) thì cho qua.
 */
async function sessionRefusal(env: Env, req: Request, uid: string): Promise<Refusal | null> {
  const sid = req.headers.get(SESSION_HEADER);
  if (!sid) return env.DEV_AUTH === '1' ? null : KICKED;
  return (await env.PLAYER.get(env.PLAYER.idFromName(uid)).sessionOk(sid)) ? null : KICKED;
}

/** Tài khoản bị khoá trên Firebase (rà lỗi 02/12 K22) — PlayerDO nhớ kết quả, `force` thì hỏi lại ngay. Vé chạy thử: bỏ qua. */
async function bannedRefusal(env: Env, uid: string, force: boolean): Promise<Refusal | null> {
  if (env.DEV_AUTH === '1') return null;
  return (await env.PLAYER.get(env.PLAYER.idFromName(uid)).accountDisabled(uid, Date.now(), force)) ? BANNED : null;
}

/** Access token quản trị Firebase — nhớ trong isolate tới gần hết hạn (src/game/firebaseAdmin.ts). */
const adminTokens = new AdminTokens((u, init) => fetch(u, init), msg => console.error(msg));

/** POST /v1/dev/reset được phép không: chạy thử trên máy (DEV_AUTH=1) hoặc header X-Admin-Token mang đúng ADMIN_TOKEN. */
async function devResetAllowed(env: Env, req: Request): Promise<boolean> {
  if (env.DEV_AUTH === '1') return true;
  const token = req.headers.get('X-Admin-Token');
  return token != null && (await adminAllowed(env.ADMIN_TOKEN, `Bearer ${token}`));
}

/** Đường phải đúng phiên máy mới được làm (src/game/session.ts). Đọc (GET hồ sơ, /v1/me, /resume), chat, rời / huỷ thì không. */
function guardedBySession(path: string, method: string): boolean {
  if (path === '/v1/feedback') return method === 'POST';
  if (path === '/v1/account/init' || path === '/v1/account/linked') return method === 'POST';
  if (/^\/v1\/cmd\/[A-Za-z]+$/.test(path)) return method === 'POST';
  return path === '/v1/solo' || path === '/v1/rooms/new' || path === '/v1/mm'
    || /^\/v1\/rooms\/\d{6}$/.test(path) || /^\/v1\/matches\/m_[a-z0-9]{12}$/.test(path);
}

function newRoomCode(): string {
  return String(100000 + (crypto.getRandomValues(new Uint32Array(1))[0] % 900000));
}

/** Thông tin thống kê của một yêu cầu, điền dần trong lúc xử lý — `fetch` ngoài cùng dùng để ghi điểm `error`. */
interface Probe {
  /** Máy gửi yêu cầu (đã tính nhãn THỬ) — có khi yêu cầu đã qua kiểm vé và cần tới. */
  client?: StatClient;
  /** Bản cấu hình đang áp (liveState.version); null = chưa đọc tới. */
  configVersion: number | null;
  /** true = trả lỗi 5xx có chủ ý, không phải sự cố (bảo trì 503 của chốt chặn) — không ghi `error`. */
  quiet: boolean;
}

/** Ghi một điểm `error` (d1 = đường gọi chuẩn hoá, d2 = mã). Mỗi isolate tối đa ERROR_POINTS_PER_MIN điểm / phút. Không chờ, không ném. */
function statError(req: Request, env: Env, probe: Probe, code: string): void {
  try {
    if (env.STATS == null) return;
    const now = Date.now();
    if (!allowErrorPoint(now)) return;
    const client = probe.client ?? statClient('', req.headers.get(PLATFORM_HEADER), req.headers.get(VERSION_HEADER), new Set());
    writeStats(env.STATS, { client, configVersion: probe.configVersion }, [{ event: 'error', d: [statRoute(new URL(req.url).pathname, isCommandOp), code] }], now);
  } catch (e) {
    console.error(`[Thống kê] Không ghi được điểm error — ${(e as Error)?.message ?? e}`);
  }
}

export default {
  async fetch(req: Request, env: Env): Promise<Response> {
    const probe: Probe = { configVersion: null, quiet: false };
    try {
      const res = await handle(req, env, probe);
      if (res.status >= 500 && !probe.quiet) statError(req, env, probe, String(res.status));
      return res;
    } catch (e) {
      statError(req, env, probe, 'throw');
      throw e;   // hành vi như cũ
    }
  },
} satisfies ExportedHandler<Env>;

async function handle(req: Request, env: Env, probe: Probe): Promise<Response> {
    const url = new URL(req.url);
    const path = url.pathname.replace(/\/+$/, '');

    // Nhãn máy cho thống kê (THỬ / nền tảng / bản app): tính một lần cho mỗi yêu cầu, chỉ khi cần tới. Danh sách Người thử nhớ đệm 60 s (KV đọc tối đa 1 lần / phút / isolate).
    const clientFor = async (uid: string): Promise<StatClient> =>
      (probe.client ??= statClient(uid, req.headers.get(PLATFORM_HEADER), req.headers.get(VERSION_HEADER), await testerSet(env.CONFIG, Date.now())));

    // Trang quản trị (src/game/adminApi.ts): đứng trước mọi chốt để chỉnh được cả lúc đang bảo trì. Chưa đặt ADMIN_PASSWORD → 404.
    if (path === '/admin' || path.startsWith('/admin/')) {
      return handleAdmin(req, path, {
        password: env.ADMIN_PASSWORD,
        kv: env.CONFIG,
        guard: {
          check: (ip, now) => env.ADMIN_GUARD.get(env.ADMIN_GUARD.idFromName('global')).check(ip, now),
          fail: (ip, now) => env.ADMIN_GUARD.get(env.ADMIN_GUARD.idFromName('global')).fail(ip, now),
        },
        ip: req.headers.get('CF-Connecting-IP') ?? 'local',
        now: Date.now(),
        stats: { token: env.CF_API_TOKEN, accountId: env.CF_ACCOUNT_ID },
      });
    }

    // Cấu hình ĐANG CHẠY (gốc + phần chỉnh trên KV; nhớ đệm 60 s mỗi isolate): bảo trì / phiên bản thấp nhất ở đây.
    const liveS = await liveState(env);
    const live = liveS.cfg;
    probe.configVersion = liveS.version;

    // Giờ máy chủ + bảo trì / phiên bản app thấp nhất (cấu hình) / email hỗ trợ (biến SUPPORT_EMAIL) — src/game/status.ts.
    if (path === '/v1/health') return json(healthBody(env, live.gate, Date.now(), msg => console.error(msg)));

    // Đọc hộp góp ý (K20): không phải đường của app nên đứng trước chốt bảo trì / phiên bản (npm run feedback không gửi phiên bản).
    if (path === '/v1/admin/feedback') {
      if (!env.ADMIN_TOKEN) return json({ error: 'notFound' }, 404);
      if (!(await adminAllowed(env.ADMIN_TOKEN, req.headers.get('Authorization')))) return json({ error: 'unauthorized' }, 401);
      if (req.method !== 'GET') return json({ error: 'methodNotAllowed' }, 405);
      const since = parseSince(url.searchParams.get('since'));
      if (since == null) return json({ error: 'badRequest' }, 400);
      return json({ entries: await env.FEEDBACK_BOX.get(env.FEEDBACK_BOX.idFromName('global')).list(since) });
    }

    // Bảo trì / bắt cập nhật (rà lỗi 02/12 #34): chặn mọi đường còn lại.
    const gate = serverGate(live.gate, req.headers.get(VERSION_HEADER), msg => console.error(msg));
    if (gate) { probe.quiet = true; return refuse(req, gate); }

    // Cấu hình chỉnh được cho app (không cần vé): ETag + 304 — src/game/appConfig.ts.
    if (path === '/v1/config') {
      if (req.method !== 'GET') return json({ ok: false, code: 'methodNotAllowed' }, 405);
      return appConfigResponse(live, req.headers.get('If-None-Match'));
    }

    // Xoá tài khoản (lỗi 4.3): trả lời theo dạng { ok, code } riêng, vé CHỈ ở header, không nhận vé chạy thử "dev:".
    if (path === '/v1/account/delete') {
      if (req.method !== 'POST') return json({ ok: false, code: 'method_not_allowed' }, 405);
      const r = await deleteAccount(req.headers.get('Authorization'), {
        projectId: env.FIREBASE_PROJECT_ID,
        serviceAccountJson: env.FIREBASE_SERVICE_ACCOUNT,
        verify: token => verifyIdToken(token, { projectId: env.FIREBASE_PROJECT_ID, devAuth: false }),
        tokens: adminTokens,
        fetcher: (u, init) => fetch(u, init),
        // Xoá tài khoản thì trả luôn tên đã giữ trong danh bạ (K19).
        wipePlayer: async uid => {
          await env.PLAYER.get(env.PLAYER.idFromName(uid)).wipe();
          await env.NAME_REGISTRY.get(env.NAME_REGISTRY.idFromName('global')).release(uid);
        },
        now: Date.now(),
        log: msg => console.error(msg),
      });
      return json(r.body, r.status);
    }

    // Gắn email sau khi xác minh (lỗi 4.10, 02/12/2026): như xoá tài khoản — trả { ok, code }, vé CHỈ ở header, không nhận
    // vé chạy thử "dev:" (lệnh làm việc thật trên Firebase). Máy đã bị đẩy ra (sai phiên) thì không được gắn.
    if (path === '/v1/account/email/start' || path === '/v1/account/email/finish') {
      if (req.method !== 'POST') return json({ ok: false, code: 'method_not_allowed' }, 405);
      const token = bearerToken(req.headers.get('Authorization'));
      const claims = token == null ? null : await verifyIdTokenClaims(token, { projectId: env.FIREBASE_PROJECT_ID, devAuth: false });
      if (token == null || claims == null) return json({ ok: false, code: 'unauthorized' }, 401);
      const uid = claims.uid;
      const player = env.PLAYER.get(env.PLAYER.idFromName(uid));
      const stale = await sessionRefusal(env, req, uid);
      if (stale) return refuse(req, stale);
      let body: unknown = null;
      try { body = await req.json(); } catch { /* không phải JSON → lệnh báo sai dữ liệu */ }
      const deps: EmailDeps = {
        projectId: env.FIREBASE_PROJECT_ID,
        serviceAccountJson: env.FIREBASE_SERVICE_ACCOUNT,
        apiKey: env.FIREBASE_WEB_API_KEY,
        tokens: adminTokens,
        fetcher: (u, init) => fetch(u, init),
        store: {
          // Kiểu trả qua RPC của Durable Object khác kiểu gốc một chút — ép lại đúng kiểu.
          get: async () => (await player.getEmailLink()) as unknown as Awaited<ReturnType<EmailDeps['store']['get']>>,
          put: p => player.putEmailLink(p),
          clear: () => player.clearEmailLink(),
        },
        now: Date.now(),
        log: msg => console.error(msg),
      };
      if (path.endsWith('/start')) {
        // Mỗi lần start = một thư xác minh: tối đa 5 lần / giờ mỗi tài khoản (rà lỗi 02/12 K4) — app báo "thử lại sau".
        const allowed = await player.allowEmailSend(Date.now());
        if (!allowed.ok) {
          return new Response(JSON.stringify({ ok: false, code: 'too_many' }), {
            status: 429,
            headers: { 'content-type': 'application/json; charset=utf-8', 'retry-after': String(Math.ceil(allowed.retryAfterMs / 1000)) },
          });
        }
      }
      const r = path.endsWith('/start') ? await startEmailLink(uid, token, body, deps) : await finishEmailLink(uid, body, deps);
      // Gắn email xong cho KHÁCH (vé chưa có cách đăng nhập nào) → thư Quà liên kết (lỗi #7). Một lần trong đời nhờ state.giftGiven (gọi lại
      // vì mất mạng cũng không tặng hai lần). Tặng hỏng KHÔNG làm hỏng trả lời gắn email — app gọi /v1/account/linked dự phòng.
      if (path.endsWith('/finish') && r.body.ok && claims.identities.length === 0) {
        try {
          const g = await player.linked('Email', Date.now(), await clientFor(uid));
          if (!g.ok) console.error(`[Quà] Gắn email xong nhưng chưa tặng được quà liên kết cho ${uid}: ${g.code}`);
        } catch (e) {
          console.error(`[Quà] Gắn email xong nhưng tặng quà liên kết cho ${uid} bị lỗi — ${(e as Error)?.message ?? e}`);
        }
      }
      return json(r.body, r.status);
    }

    // Xoá làm lại tiến trình (#20): chỉ khi chạy thử (DEV_AUTH=1) hoặc có mã quản trị — không đủ quyền thì như không có đường này, kể cả khi vé sai.
    if (path === '/v1/dev/reset' && !(await devResetAllowed(env, req))) return json({ error: 'notFound' }, 404);

    const authed = await identify(req, url, env);
    if (authed == null) return json({ error: 'unauthorized' }, 401);
    let who = authed.who;
    const getClient = (): Promise<StatClient> => clientFor(who.uid);

    // Phiên máy (mỗi tài khoản một máy — 01/12/2026, src/game/session.ts): kết nối giữ suốt từ màn Loading.
    if (path === '/v1/session') {
      // Nhận phiên (claim=1, mỗi lần vào game) thì hỏi Firebase ngay tài khoản có bị khoá không (rà lỗi 02/12 K22).
      const banned = await bannedRefusal(env, who.uid, url.searchParams.get('claim') === '1');
      if (banned) return refuse(req, banned);
      // Tài khoản cũ (có tên từ trước danh bạ) được ghi tên lười lúc nhận phiên — src/game/names.ts syncName. Máy gửi kèm ?name=
      // (tên Firebase) và chỉ nhận phiên sau màn Đặt tên. Danh bạ lỗi thì không chặn vào game (log, lần nhận phiên sau thử lại).
      if (url.searchParams.get('claim') === '1') {
        const name = normalizeName(url.searchParams.get('name'));
        if (name != null) {
          try { await env.NAME_REGISTRY.get(env.NAME_REGISTRY.idFromName('global')).sync(who.uid, name); }
          catch (e) { console.error(`[Tên] Không ghi được tên của ${who.uid} vào danh bạ — ${(e as Error)?.message ?? e}`); }
        }
      }
      return forward(req, env.PLAYER.get(env.PLAYER.idFromName(who.uid)), who, await getClient());
    }

    // Máy đã bị máy khác đẩy ra thì không được lưu hồ sơ, mở ván, phòng, ghép bàn (kể cả khi lỡ không nhận tin đẩy ra).
    // Tài khoản bị khoá (K22) thì cũng không được — PlayerDO kiểm lại mỗi BAN_CHECK_EVERY_MS.
    if (guardedBySession(path, req.method)) {
      const r = (await sessionRefusal(env, req, who.uid)) ?? (await bannedRefusal(env, who.uid, false));
      if (r) return refuse(req, r);
    }

    // Chơi online (ghép bàn, tạo / vào phòng) phải xong Hướng dẫn màn 1–3 (quyết định 13) — tài khoản chưa có state thì được qua.
    // Cùng lần hỏi PlayerDO lấy nhân vật đang dùng: có state thì ván lấy nhân vật từ máy chủ, bỏ ?char= app khai (câu 10).
    if (path === '/v1/mm' || path === '/v1/rooms/new' || /^\/v1\/rooms\/\d{6}$/.test(path)) {
      const info = await env.PLAYER.get(env.PLAYER.idFromName(who.uid)).playInfo(Date.now());
      if (!info.onlineAllowed) return refuse(req, TUTORIAL_REQUIRED);
      if (info.characterId != null) who = { ...who, characterId: info.characterId };
    }

    // Tên duy nhất (K19, src/game/names.ts). Trả lời dạng { ok, ... } / { ok:false, code } như lệnh tài khoản.
    if (path === '/v1/name/check' || path === '/v1/name/claim') {
      if (req.method !== 'POST') return json({ ok: false, code: 'method_not_allowed' }, 405);
      let body: unknown = null;
      try { body = await req.json(); } catch { /* không phải JSON → báo sai dữ liệu */ }
      const name = normalizeName((body as { name?: unknown } | null)?.name);
      if (name == null) return json({ ok: false, code: 'invalid' }, 400);
      const names = env.NAME_REGISTRY.get(env.NAME_REGISTRY.idFromName('global'));
      if (path === '/v1/name/check') return json({ ok: true, taken: await names.check(who.uid, name) });
      // Giữ chỗ: màn Đặt tên lần đầu chưa có phiên máy (không gửi mã) → cho qua; có gửi mã mà sai phiên thì chặn như lệnh ghi khác.
      const sid = req.headers.get(SESSION_HEADER);
      if (sid && !(await env.PLAYER.get(env.PLAYER.idFromName(who.uid)).sessionOk(sid))) return refuse(req, KICKED);
      return (await names.claim(who.uid, name)) ? json({ ok: true }) : json({ ok: false, code: 'taken' }, 409);
    }

    // Góp ý (K20, src/game/feedback.ts): cất vào FeedbackBoxDO, tối đa 1 / 60 s và 5 / ngày mỗi tài khoản.
    if (path === '/v1/feedback') {
      if (req.method !== 'POST') return json({ ok: false, code: 'method_not_allowed' }, 405);
      let body: unknown = null;
      try { body = await req.json(); } catch { /* không phải JSON → báo sai dữ liệu */ }
      const f = parseFeedback(body);
      if (f == null) return json({ ok: false, code: 'invalid' }, 400);
      const r = await env.FEEDBACK_BOX.get(env.FEEDBACK_BOX.idFromName('global'))
        .add(who.uid, who.name, cleanAppVersion(req.headers.get(VERSION_HEADER)), f, Date.now());
      if (!r.ok) {
        return new Response(JSON.stringify({ ok: false, code: 'too_many', retryAfterMs: r.retryAfterMs }), {
          status: 429,
          headers: { 'content-type': 'application/json; charset=utf-8', 'retry-after': String(Math.ceil(r.retryAfterMs / 1000)) },
        });
      }
      return json({ ok: true });
    }

    if (path === '/v1/me' && req.method === 'GET') {
      const s = await env.PLAYER.get(env.PLAYER.idFromName(who.uid)).status(Date.now());
      return json({ uid: who.uid, ...s });
    }

    // Lịch sử đấu (K33, src/game/history.ts): 20 ván gần nhất của CHÍNH người gửi vé, mới → cũ. Đường đọc nên không chặn theo phiên máy.
    if (path === '/v1/history') {
      if (req.method !== 'GET') return json({ error: 'methodNotAllowed' }, 405);
      return json({ ok: true, entries: await env.PLAYER.get(env.PLAYER.idFromName(who.uid)).getHistory() });
    }

    // Máy chủ giữ dữ liệu (Docs/KeHoach_MayChuGiuDuLieu.md Đợt 1): state + lệnh..
    if (path === '/v1/state') {
      if (req.method !== 'GET') return json({ ok: false, code: 'methodNotAllowed' }, 405);
      const r = await env.PLAYER.get(env.PLAYER.idFromName(who.uid)).getState(Date.now(), await getClient());
      return r.ok ? json({ ...r, serverTime: Date.now() }) : json(r, ERROR_STATUS[r.code]);
    }

    if (path === '/v1/account/init') {
      if (req.method !== 'POST') return json({ ok: false, code: 'methodNotAllowed' }, 405);
      const r = await env.PLAYER.get(env.PLAYER.idFromName(who.uid)).initState(Date.now(), giftProvider(authed.identities), await getClient());
      return r.ok ? json({ ...r, serverTime: Date.now() }) : json(r, ERROR_STATUS[r.code]);
    }

    // Khách vừa liên kết Google / Facebook (app đã làm mới vé): đọc cách đăng nhập trong vé, tặng thư Quà liên kết một lần. Gọi lại thì given:false.
    if (path === '/v1/account/linked') {
      if (req.method !== 'POST') return json({ ok: false, code: 'methodNotAllowed' }, 405);
      const r = await env.PLAYER.get(env.PLAYER.idFromName(who.uid)).linked(giftProvider(authed.identities), Date.now(), await getClient());
      return r.ok ? json({ ...r, serverTime: Date.now() }) : json(r, ERROR_STATUS[r.code]);
    }

    // Hộp thư (src/game/economy/mail.ts): đường đọc nên không chặn theo phiên máy.
    if (path === '/v1/mail') {
      if (req.method !== 'GET') return json({ ok: false, code: 'methodNotAllowed' }, 405);
      const r = await env.PLAYER.get(env.PLAYER.idFromName(who.uid)).getMail(Date.now());
      return r.ok ? json({ ...r, serverTime: Date.now() }) : json(r, ERROR_STATUS[r.code]);
    }

    // Hồ sơ người khác (K27, src/game/economy/card.ts): đường đọc, cần vé nhưng không chặn theo phiên máy.
    const cardOf = /^\/v1\/players\/([^/]+)\/card$/.exec(path);
    if (cardOf) {
      if (req.method !== 'GET') return json({ ok: false, code: 'methodNotAllowed' }, 405);
      const id = cardOf[1];
      if (!/^[A-Za-z0-9_-]{1,128}$/.test(id)) return json({ ok: false, code: 'invalid' }, 400);
      // Bot hiện trống (câu 9) — không gọi Durable Object nào. Người chưa có state / không tồn tại / vừa xoá cũng trả null, cùng dạng.
      if (id.startsWith('bot_')) return json({ ok: true, card: null });
      // Số liệu ở PlayerDO, tên ở danh bạ — hỏi song song.
      const [stats, name] = await Promise.all([
        env.PLAYER.get(env.PLAYER.idFromName(id)).cardStats(Date.now()),
        env.NAME_REGISTRY.get(env.NAME_REGISTRY.idFromName('global')).nameOf(id),
      ]);
      const card: PlayerCard | null = stats == null ? null : { name, ...stats };
      return json({ ok: true, card });
    }

    // Xoá state + hộp thư rồi init lại (đã kiểm quyền ở trên). Trả như /v1/account/init.
    if (path === '/v1/dev/reset') {
      if (req.method !== 'POST') return json({ ok: false, code: 'methodNotAllowed' }, 405);
      const r = await env.PLAYER.get(env.PLAYER.idFromName(who.uid)).devReset(giftProvider(authed.identities), Date.now(), await getClient());
      return r.ok ? json({ ...r, serverTime: Date.now() }) : json(r, ERROR_STATUS[r.code]);
    }

    const cmd = /^\/v1\/cmd\/([A-Za-z]+)$/.exec(path);
    if (cmd) {
      if (req.method !== 'POST') return json({ ok: false, code: 'methodNotAllowed' }, 405);
      if (!isCommandOp(cmd[1])) return json({ ok: false, code: 'unknownOp' }, ERROR_STATUS.unknownOp);
      let body: unknown = null;
      const text = await req.text();
      if (text.length > 16 * 1024) return json({ ok: false, code: 'invalid', reason: 'tooBig' }, 413);
      try { body = JSON.parse(text); } catch { /* không phải JSON → invalid */ }
      if (body == null || typeof body !== 'object' || Array.isArray(body)) return json({ ok: false, code: 'invalid', reason: 'body' }, 400);
      const { reqId, ...args } = body as Record<string, unknown>;
      if (!validReqId(reqId)) return json({ ok: false, code: 'invalid', reason: 'reqId' }, 400);
      // Màn Hướng dẫn dắt tay xong trước khi bàn hết bài thì ván chưa có kết quả → nhờ ván chốt sớm TRƯỚC lệnh (lệnh chỉ tra kết quả đó).
      // Lỗi thì ghi log rồi vẫn chạy lệnh (sẽ trả notReady như cũ); gọi lại cùng reqId vô hại (ván đã chốt thì MatchDO không làm gì).
      if (cmd[1] === 'tutorialComplete' && typeof args.matchId === 'string' && /^m_[a-z0-9]{12}$/.test(args.matchId)
        && typeof args.level === 'number' && Number.isInteger(args.level)) {
        try {
          await env.MATCH.get(env.MATCH.idFromName(args.matchId)).finishTutorial(who.uid, args.level, Date.now());
        } catch (e) {
          console.error(`[Hướng dẫn] Không chốt được ván ${args.matchId} — ${(e as Error)?.message ?? e}`);
        }
      }
      const r = await env.PLAYER.get(env.PLAYER.idFromName(who.uid)).command(cmd[1], args, reqId, who.uid, Date.now(), await getClient());
      if (r.ok) return json({ ...r, serverTime: Date.now() });
      if (r.code === 'tooMany') {
        const retry = r.retryAfterMs ?? 1000;
        return new Response(JSON.stringify(r), {
          status: 429,
          headers: { 'content-type': 'application/json; charset=utf-8', 'retry-after': String(Math.ceil(retry / 1000)) },
        });
      }
      return json(r, ERROR_STATUS[r.code]);
    }

    if (path === '/v1/solo' && req.method === 'POST') {
      let body: unknown = null;
      try { body = await req.json(); } catch { /* không phải JSON */ }
      const spec = parseSolo(body);
      if (spec == null) return json({ error: 'badRequest' }, 400);
      const limited = await openLimited(env, who.uid, 'solo');
      if (limited) return limited;
      // Nhân vật lấy từ máy chủ (câu 10). Chơi với máy / Hướng dẫn KHÔNG bị chặn bởi Hướng dẫn 1–3 — chỉ lấy nhân vật.
      const info = await env.PLAYER.get(env.PLAYER.idFromName(who.uid)).playInfo(Date.now());
      if (info.characterId != null) who = { ...who, characterId: info.characterId };
      const matchId = newId(Math.random, 'm_');
      await env.MATCH.get(env.MATCH.idFromName(matchId)).init(soloRecord(matchId, newSeed(), who, spec, Date.now()));
      if (spec.mode === 'tutorial') {
        // Thống kê: lượt vào màn Hướng dẫn (sau khi ván mở xong). Không gắn ngày tạo tài khoản (worker không đọc state).
        try {
          writeStats(env.STATS, { client: await getClient(), configVersion: probe.configVersion }, [{ event: 'tut_start', d: [String(spec.level)] }], Date.now());
        } catch (e) { console.error(`[Thống kê] Không ghi được tut_start — ${(e as Error)?.message ?? e}`); }
      }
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
        if (await stub.create(code, who)) return forward(req, stub, who, await getClient());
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
    if (m) return forward(req, env.ROOM.get(env.ROOM.idFromName(m[1])), who, await getClient());

    if (path === '/v1/chat') return forward(req, env.CHAT.get(env.CHAT.idFromName('world')), who, await getClient());

    if (path === '/v1/mm') return forward(req, env.MATCHMAKER.get(env.MATCHMAKER.idFromName('global')), who, await getClient());

    // HUỶ GHÉP bằng HTTP (lỗi soát Unity #4, 30/11/2026): không cần kết nối ghép bàn còn sống. Body { ticketId? }.
    if (path === '/v1/mm/cancel') {
      if (req.method !== 'POST') return json({ error: 'methodNotAllowed' }, 405);
      let body: unknown = null;
      try { body = await req.json(); } catch { /* không có body */ }
      const t = (body as { ticketId?: unknown } | null)?.ticketId;
      await env.MATCHMAKER.get(env.MATCHMAKER.idFromName('global')).cancelBy(who.uid, typeof t === 'string' && t ? t : undefined);
      return json({ ok: true });
    }

    // Rời ván bằng HTTP (rà lỗi 02/12 #41): không cần kết nối ván còn sống — ván Chơi với máy rời lúc đang bắt tay.
    m = /^\/v1\/matches\/(m_[a-z0-9]{12})\/leave$/.exec(path);
    if (m) {
      if (req.method !== 'POST') return json({ error: 'methodNotAllowed' }, 405);
      await env.MATCH.get(env.MATCH.idFromName(m[1])).leaveBy(who.uid);
      return json({ ok: true });
    }

    m = /^\/v1\/matches\/(m_[a-z0-9]{12})(\/resume)?$/.exec(path);
    if (m) {
      const stub = env.MATCH.get(env.MATCH.idFromName(m[1]));
      if (!m[2]) return forward(req, stub, who, await getClient());
      const info = await stub.resumeInfo(who.uid);
      if (info == null) return json({ error: 'notFound' }, 404);
      // Ván đã xong khi người này vắng (con trỏ "ván đang chơi" được giữ lại cho họ, xem matchDO.flush): đã báo cho họ
      // biết (ended = true) thì gỡ, lần mở game sau không hỏi lại.
      if (info.ended) await env.PLAYER.get(env.PLAYER.idFromName(who.uid)).clearMatch(m[1]);
      return json(info);
    }

    return json({ error: 'notFound' }, 404);
}
