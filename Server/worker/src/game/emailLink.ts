// Gắn email vào tài khoản CHỈ SAU KHI chủ email xác minh (lỗi 4.10, user chốt 02/12/2026: máy chủ gắn sau khi xác minh).
//
// Trước đây app gắn email + mật khẩu vào tài khoản ngay (Firebase linkWithCredential) rồi mới gửi thư xác minh. Trong lúc
// chờ, chủ thật của hộp thư (khách gõ nhầm email người khác) bấm Quên mật khẩu — hoặc Đăng nhập Google nếu là Gmail — là
// vào được tài khoản của khách, kèm Quýt, Ngọc, đồ lưu trên máy chủ. Nay:
//
//   POST /v1/account/email/start   { email }             → 200 { ok: true, verified }
//     Máy chủ tạo một TÀI KHOẢN TẠM Firebase (uid "mailcheck_…", mật khẩu ngẫu nhiên chỉ máy chủ biết) mang email đó, đăng
//     nhập vào nó rồi nhờ Firebase gửi thư xác minh (mẫu thư tiếng Việt sẵn có, miễn phí). Tài khoản người chơi CHƯA đổi gì.
//     Gọi lại cùng email = gửi lại thư (dùng lại tài khoản tạm, tính lại 30 phút). verified = true: email đã xác minh từ
//     trước (bấm link rồi mới mở lại hộp), không gửi thư — app gọi finish luôn.
//   POST /v1/account/email/finish  { email, password }   → 200 { ok: true }
//     Tài khoản tạm đã xác minh (người chơi bấm link) và còn nguyên → xoá nó, rồi gắn email (đã xác minh) + mật khẩu vào tài
//     khoản người chơi bằng quyền quản trị. Mật khẩu đi qua máy chủ đúng một lần — KHÔNG lưu, KHÔNG ghi log. Đổi mật khẩu
//     thì Firebase thu hồi phiên cũ, nên app đăng nhập lại bằng email + mật khẩu ngay sau đó (cùng tài khoản).
//     Gọi lại khi đã gắn xong (app chưa kịp đăng nhập lại, bấm THỬ LẠI) → vẫn ok.
//
// Lỗi { ok: false, code }: 400 invalid_email / weak_password; 409 taken (email thuộc tài khoản khác) / unverified (chưa bấm
// link) / expired (quá 30 phút từ lần gửi thư gần nhất, hoặc chưa bắt đầu); 429 too_many (Firebase chặn gửi thư dồn); 503 not_configured, 502
// upstream — như POST /v1/account/delete (firebaseAdmin.ts).
//
// Tài khoản tạm "còn nguyên" (pristine): chỉ có cách đăng nhập email / mật khẩu, không bị khoá, mật khẩu chưa từng đổi từ
// lúc tạo. Chủ thật của email mà đặt lại mật khẩu (Quên mật khẩu) hay đăng nhập Google vào tài khoản tạm thì nó không còn
// nguyên: máy chủ không xoá (giờ là tài khoản của họ) và báo taken — người chơi không lấy được email đó.
//
// Tài khoản tạm sống tối đa EMAIL_PENDING_TTL_MS (30 phút — user chốt 02/12/2026, trước là 24 giờ) tính từ lần gửi thư gần
// nhất: PlayerDO hẹn giờ xoá (expireEmailLink); tài khoản tạm quá hạn của người khác đang giữ đúng email này cũng bị xoá khi có
// người bắt đầu với email đó. Mốc "gửi thư gần nhất" người khác đọc được = lastLoginAt của tài khoản tạm (mỗi lần gửi thư máy
// chủ đăng nhập vào nó), nên gửi lại thư thì người khác cũng thấy lượt chờ còn hạn (lỗi rà 02/12 #30).
//
// Mã INVALID_EMAIL của Firebase (email lọt kiểm tra dạng, vd "an@gmail..com") → invalid_email (lỗi rà 02/12 #28).
//
// Tài khoản đã lỡ gắn email chưa xác minh từ bản cũ ("self"): email đó chính là email muốn gắn → nhờ Firebase gửi thư xác
// minh cho chính tài khoản người chơi (bằng vé của họ), xác minh xong thì đặt mật khẩu. Gắn email khác → finish ghi đè.
// KHÔNG ghi log vé, mật khẩu, access token.
import { AdminError, AdminTokens, Fetcher, IDENTITY_TOOLKIT, deleteAuthUser, parseServiceAccount } from './firebaseAdmin';

/** Tài khoản tạm (và lượt gắn email đang chờ) sống tối đa bấy lâu. */
export const EMAIL_PENDING_TTL_MS = 30 * 60_000;
/** Đầu uid của tài khoản tạm — nhận ra tài khoản tạm của người khác đang giữ email. */
export const TEMP_UID_PREFIX = 'mailcheck_';
/** Firebase đòi mật khẩu ≥ 6 ký tự (app đòi chặt hơn — PasswordRules). */
export const PASSWORD_MIN = 6;
export const PASSWORD_MAX = 128;
/** Mật khẩu tài khoản tạm đặt lúc tạo; lệch hơn mức này nghĩa là đã bị đổi (Quên mật khẩu). */
const PRISTINE_SLACK_MS = 60_000;

/** Lượt gắn email đang chờ, cất ở PlayerDO (khoá 'emailLink'). */
export interface EmailPending {
  /** Email muốn gắn (chữ thường). */
  email: string;
  /** Lúc bắt đầu / gửi lại thư gần nhất — quá EMAIL_PENDING_TTL_MS thì hết hạn. */
  startedAt: number;
  /** Email đã nằm trên chính tài khoản người chơi (bản cũ) — xác minh thẳng trên tài khoản đó, không có tài khoản tạm. */
  self?: boolean;
  tempUid?: string;
  /** Mật khẩu ngẫu nhiên của tài khoản tạm (để đăng nhập gửi lại thư) — không phải mật khẩu người chơi. */
  tempPassword?: string;
  /**
   * Tài khoản tạm đã xác minh VÀ đã xoá xong, đang gắn vào tài khoản người chơi (finish hỏng ở bước gắn thì lần sau làm tiếp,
   * không bắt bấm link lại). Chỉ ghi sau khi xoá thành công (lỗi rà 02/12 #29).
   */
  verified?: boolean;
}

export interface EmailStore {
  get(): Promise<EmailPending | null>;
  put(p: EmailPending): Promise<void>;
  clear(): Promise<void>;
}

export interface EmailDeps {
  /** Mã dự án Firebase của vé (env.FIREBASE_PROJECT_ID). */
  projectId: string;
  /** Secret FIREBASE_SERVICE_ACCOUNT (undefined = chưa đặt). */
  serviceAccountJson: string | undefined;
  /** Mã khoá web công khai của Firebase (env.FIREBASE_WEB_API_KEY — có sẵn trong google-services.json của app). */
  apiKey: string | undefined;
  tokens: AdminTokens;
  fetcher: Fetcher;
  store: EmailStore;
  now: number;
  /** `bytes` byte ngẫu nhiên dạng hex (uid + mật khẩu tài khoản tạm). Test truyền hàm cố định. */
  random?: (bytes: number) => string;
  log?: (msg: string) => void;
}

export type EmailCode = 'invalid_email' | 'weak_password' | 'taken' | 'unverified' | 'expired' | 'too_many' | AdminError;

export interface EmailReply {
  status: number;
  body: { ok: true; verified?: boolean } | { ok: false; code: EmailCode };
}

const STATUS: Record<EmailCode, number> = {
  invalid_email: 400, weak_password: 400, taken: 409, unverified: 409, expired: 409, too_many: 429,
  not_configured: 503, upstream: 502,
};

/** Phần cần dùng của một người dùng trong accounts:lookup (Identity Toolkit UserInfo). */
export interface AuthUser {
  localId: string;
  email?: string;
  emailVerified?: boolean;
  disabled?: boolean;
  /** ms từ epoch, dạng chuỗi. */
  createdAt?: string;
  /** Lần đăng nhập gần nhất — ms từ epoch, dạng chuỗi. Tài khoản tạm: lần gửi thư gần nhất. */
  lastLoginAt?: string;
  /** ms từ epoch, dạng số. */
  passwordUpdatedAt?: number;
  providerUserInfo?: { providerId?: string }[];
}

/** Dừng luồng với một mã trả về. */
class Stop extends Error {
  constructor(readonly code: EmailCode) { super(code); }
}

/** Google trả lỗi HTTP (message: "EMAIL_EXISTS", "WEAK_PASSWORD : …"). */
class GoogleError extends Error {
  constructor(readonly status: number, message: string) { super(message); }
}

/** Email chữ thường đã cắt khoảng trắng, hoặc null nếu sai dạng. */
export function normalizeEmail(raw: unknown): string | null {
  if (typeof raw !== 'string') return null;
  const e = raw.trim().toLowerCase();
  if (e.length < 3 || e.length > 254 || /[\u0000-\u001f\u007f]/.test(e)) return null;
  return /^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(e) ? e : null;
}

/** Tài khoản tạm còn nguyên (xem đầu file) và mang đúng email này. */
export function pristine(u: AuthUser, email: string): boolean {
  if (u.disabled) return false;
  if ((u.email ?? '').toLowerCase() !== email) return false;
  if ((u.providerUserInfo ?? []).some(p => p.providerId !== 'password')) return false;
  if (u.passwordUpdatedAt == null) return true;
  const created = Number(u.createdAt), pw = Number(u.passwordUpdatedAt);
  return Number.isFinite(created) && Number.isFinite(pw) && Math.abs(pw - created) <= PRISTINE_SLACK_MS;
}

const isTemp = (u: AuthUser) => u.localId.startsWith(TEMP_UID_PREFIX);
/** Lần gửi thư gần nhất của một tài khoản tạm (tạo, hoặc lần đăng nhập để gửi lại thư). */
const lastSent = (u: AuthUser) => Math.max(Number(u.createdAt) || 0, Number(u.lastLoginAt) || 0);
const hasPassword = (u: AuthUser) => (u.providerUserInfo ?? []).some(p => p.providerId === 'password');

function randomHex(bytes: number): string {
  const b = crypto.getRandomValues(new Uint8Array(bytes));
  let s = '';
  for (const x of b) s += x.toString(16).padStart(2, '0');
  return s;
}

function field(body: unknown, name: string): unknown {
  return body != null && typeof body === 'object' ? (body as Record<string, unknown>)[name] : undefined;
}

interface Ctx {
  d: EmailDeps;
  access: string;
  apiKey: string;
}

const log = (d: EmailDeps, msg: string) => (d.log ?? (() => {}))(msg);

async function call(d: EmailDeps, url: string, body: unknown, bearer: string | null): Promise<Record<string, unknown>> {
  let res: Awaited<ReturnType<Fetcher>>;
  try {
    res = await d.fetcher(url, {
      method: 'POST',
      headers: { 'content-type': 'application/json', ...(bearer ? { authorization: `Bearer ${bearer}` } : {}) },
      body: JSON.stringify(body),
    });
  } catch {
    throw new Stop('upstream');
  }
  let o: Record<string, unknown> = {};
  try {
    const parsed = JSON.parse(await res.text());
    if (parsed != null && typeof parsed === 'object') o = parsed;
  } catch { /* không phải JSON */ }
  if (res.ok) return o;
  const err = o.error as { message?: unknown } | undefined;
  throw new GoogleError(res.status, typeof err?.message === 'string' ? err.message : '');
}

/** Lỗi Google còn lại (sau khi người gọi đã xét các lỗi riêng) → mã trả về. */
function googleCode(c: Ctx, e: unknown, admin: boolean): EmailCode {
  if (e instanceof Stop) return e.code;
  if (!(e instanceof GoogleError)) throw e;
  if (e.message.startsWith('TOO_MANY_ATTEMPTS_TRY_LATER')) return 'too_many';
  if (e.message.startsWith('INVALID_EMAIL')) return 'invalid_email';
  if (admin && e.status === 401) {
    c.d.tokens.invalidate();
    return 'upstream';
  }
  if (e.status === 403) {
    log(c.d, `[Gắn email] Google từ chối (403 ${e.message}) — service account thiếu quyền quản lý người dùng, hoặc mã khoá web bị giới hạn.`);
    return 'not_configured';
  }
  log(c.d, `[Gắn email] Google trả HTTP ${e.status} ${e.message}`);
  return 'upstream';
}

/** Lệnh quản trị trên dự án (access token service account). `except`: lỗi riêng của lệnh → mã (undefined = xử lý chung). */
async function admin(c: Ctx, op: string, body: unknown, except?: (message: string) => EmailCode | undefined): Promise<Record<string, unknown>> {
  try {
    return await call(c.d, `${IDENTITY_TOOLKIT}/projects/${encodeURIComponent(c.d.projectId)}/${op}`, body, c.access);
  } catch (e) {
    const own = e instanceof GoogleError && except ? except(e.message) : undefined;
    throw new Stop(own ?? googleCode(c, e, true));
  }
}

/** Lệnh như app gọi (mã khoá web) — đăng nhập tài khoản tạm, gửi thư xác minh. */
async function asClient(c: Ctx, op: string, body: unknown): Promise<Record<string, unknown>> {
  try {
    return await call(c.d, `${IDENTITY_TOOLKIT}/${op}?key=${encodeURIComponent(c.apiKey)}`, body, null);
  } catch (e) {
    throw new Stop(googleCode(c, e, false));
  }
}

async function lookup(c: Ctx, by: { localId?: string[]; email?: string[] }): Promise<AuthUser[]> {
  const o = await admin(c, 'accounts:lookup', by);
  return Array.isArray(o.users) ? (o.users as AuthUser[]) : [];
}

/** Xoá tài khoản Firebase; vốn không còn thì thôi. */
async function remove(c: Ctx, uid: string): Promise<void> {
  const r = await deleteAuthUser(c.d.fetcher, c.d.projectId, uid, c.access);
  if (r === 'deleted' || r === 'not_found') return;
  if (r === 'unauthorized_token') {
    c.d.tokens.invalidate();
    throw new Stop('upstream');
  }
  throw new Stop(r);
}

/** Đăng nhập tài khoản tạm → vé của nó (để Firebase gửi thư xác minh cho đúng tài khoản đó). */
async function signIn(c: Ctx, email: string, password: string): Promise<string> {
  const o = await asClient(c, 'accounts:signInWithPassword', { email, password, returnSecureToken: true });
  if (typeof o.idToken !== 'string') {
    log(c.d, '[Gắn email] Đăng nhập tài khoản tạm không trả vé.');
    throw new Stop('upstream');
  }
  return o.idToken;
}

/** Firebase gửi thư xác minh (mẫu thư của dự án) tới email của tài khoản mang vé này. */
async function sendVerify(c: Ctx, idToken: string): Promise<void> {
  await asClient(c, 'accounts:sendOobCode', { requestType: 'VERIFY_EMAIL', idToken });
}

/** Bỏ tài khoản tạm của lượt đang chờ — chỉ khi còn nguyên (người khác đã chiếm thì để yên). */
async function dropTemp(c: Ctx, p: EmailPending): Promise<void> {
  if (!p.tempUid || p.verified) return;
  const [temp] = await lookup(c, { localId: [p.tempUid] });
  if (temp && pristine(temp, p.email)) await remove(c, p.tempUid);
}

async function context(d: EmailDeps): Promise<Ctx> {
  const sa = parseServiceAccount(d.serviceAccountJson);
  if (sa == null) {
    if (d.serviceAccountJson) log(d, '[Gắn email] Secret FIREBASE_SERVICE_ACCOUNT không đọc được (cần nguyên file JSON của service account).');
    throw new Stop('not_configured');
  }
  if (sa.projectId !== d.projectId) {
    log(d, `[Gắn email] Service account thuộc dự án ${sa.projectId}, máy chủ dùng ${d.projectId}.`);
    throw new Stop('not_configured');
  }
  if (!d.apiKey) {
    log(d, '[Gắn email] Thiếu FIREBASE_WEB_API_KEY trong wrangler.jsonc.');
    throw new Stop('not_configured');
  }
  const access = await d.tokens.get(sa, d.now);
  if (access === 'not_configured' || access === 'upstream') throw new Stop(access);
  return { d, access, apiKey: d.apiKey };
}

async function reply(work: () => Promise<{ verified?: boolean }>): Promise<EmailReply> {
  try {
    return { status: 200, body: { ok: true, ...(await work()) } };
  } catch (e) {
    if (e instanceof Stop) return { status: STATUS[e.code], body: { ok: false, code: e.code } };
    throw e;
  }
}

/**
 * POST /v1/account/email/start — `uid` và `callerToken` đã kiểm (vé ở header, không nhận vé chạy thử). Body { email }.
 * Không đụng tới tài khoản người chơi (trừ gửi thư xác minh cho chính nó ở trường hợp "self").
 */
export async function startEmailLink(uid: string, callerToken: string, body: unknown, d: EmailDeps): Promise<EmailReply> {
  return reply(async () => {
    const email = normalizeEmail(field(body, 'email'));
    if (email == null) throw new Stop('invalid_email');
    const c = await context(d);
    const p = await d.store.get();

    // Đã xác minh ở lần trước, finish hỏng giữa chừng: không bắt bấm link lại.
    if (p && p.email === email && p.verified && d.now - p.startedAt < EMAIL_PENDING_TTL_MS) return { verified: true };

    const [holder] = await lookup(c, { email: [email] });   // email là duy nhất trong dự án
    if (holder) {
      if (holder.localId === uid) {
        // Chính tài khoản người chơi đang mang email này: gắn chưa xác minh từ bản cũ, hoặc email Google của họ.
        if (p) await dropTemp(c, p);
        await d.store.put({ email, startedAt: d.now, self: true });
        if (holder.emailVerified) return { verified: true };
        await sendVerify(c, callerToken);
        return { verified: false };
      }
      if (p?.tempUid === holder.localId && p.tempPassword) {
        // Gửi lại thư cho tài khoản tạm của chính lượt này.
        if (!pristine(holder, email)) {
          await d.store.clear();
          throw new Stop('taken');
        }
        // Đăng nhập trước cả khi đã xác minh: ghi mốc "gửi thư gần nhất" (lastLoginAt) cho người khác đọc.
        const token = await signIn(c, email, p.tempPassword);
        await d.store.put({ ...p, startedAt: d.now });
        if (holder.emailVerified) return { verified: true };
        await sendVerify(c, token);
        return { verified: false };
      }
      const stale = isTemp(holder) && pristine(holder, email) && d.now - lastSent(holder) >= EMAIL_PENDING_TTL_MS;
      if (!stale) throw new Stop('taken');
      await remove(c, holder.localId);   // tài khoản tạm quá hạn của người khác
    }

    if (p) await dropTemp(c, p);   // lượt trước với email khác
    const rand = d.random ?? randomHex;
    const tempUid = TEMP_UID_PREFIX + rand(10), tempPassword = rand(24);
    await admin(c, 'accounts', { localId: tempUid, email, password: tempPassword },
      m => (m.startsWith('EMAIL_EXISTS') || m.startsWith('DUPLICATE_LOCAL_ID') ? 'taken' : undefined));
    // Ghi ngay sau khi tạo: gửi thư hỏng thì hẹn giờ vẫn dọn được tài khoản tạm.
    await d.store.put({ email, startedAt: d.now, tempUid, tempPassword });
    await sendVerify(c, await signIn(c, email, tempPassword));
    return { verified: false };
  });
}

/** POST /v1/account/email/finish — `uid` đã kiểm. Body { email, password }. */
export async function finishEmailLink(uid: string, body: unknown, d: EmailDeps): Promise<EmailReply> {
  return reply(async () => {
    const email = normalizeEmail(field(body, 'email'));
    if (email == null) throw new Stop('invalid_email');
    const password = field(body, 'password');
    if (typeof password !== 'string' || password.length < PASSWORD_MIN || password.length > PASSWORD_MAX) throw new Stop('weak_password');
    const c = await context(d);
    const p = await d.store.get();

    if (p == null || p.email !== email) {
      // Đã gắn xong ở lần gọi trước (app chưa kịp đăng nhập lại thì mất mạng — THỬ LẠI): coi như xong.
      const [me] = await lookup(c, { localId: [uid] });
      if (me && (me.email ?? '').toLowerCase() === email && me.emailVerified && hasPassword(me)) return {};
      throw new Stop('expired');
    }
    if (d.now - p.startedAt >= EMAIL_PENDING_TTL_MS) {
      await dropTemp(c, p);
      await d.store.clear();
      throw new Stop('expired');
    }

    const weak = (m: string): EmailCode | undefined => (m.startsWith('WEAK_PASSWORD') ? 'weak_password' : undefined);

    if (p.self) {
      const [me] = await lookup(c, { localId: [uid] });
      if (!me || (me.email ?? '').toLowerCase() !== email) {
        await d.store.clear();
        throw new Stop('expired');
      }
      if (!me.emailVerified) throw new Stop('unverified');
      await admin(c, 'accounts:update', { localId: uid, password, emailVerified: true }, weak);
      await d.store.clear();
      return {};
    }

    if (!p.tempUid) {
      log(d, `[Gắn email] Lượt chờ của ${uid} thiếu tài khoản tạm — bỏ.`);
      await d.store.clear();
      throw new Stop('expired');
    }
    // Luôn tra lại tài khoản tạm, kể cả khi lượt chờ đã ghi verified (bản cũ ghi verified TRƯỚC khi xoá — xoá hỏng thì tài
    // khoản tạm còn đó và chủ email có thể đã chiếm nó: không được xoá).
    const [temp] = await lookup(c, { localId: [p.tempUid] });
    if (temp) {
      if (!pristine(temp, email)) {
        await d.store.clear();
        throw new Stop('taken');
      }
      if (!temp.emailVerified) throw new Stop('unverified');
      await remove(c, p.tempUid);
    } else if (!p.verified) {
      await d.store.clear();
      throw new Stop('expired');
    }
    if (!p.verified) await d.store.put({ ...p, verified: true });   // chỉ ghi sau khi đã xoá xong
    try {
      await admin(c, 'accounts:update', { localId: uid, email, password, emailVerified: true },
        m => (m.startsWith('EMAIL_EXISTS') ? 'taken' : weak(m)));
    } catch (e) {
      // Email vừa bị người khác lấy (trong khoảnh khắc giữa xoá tài khoản tạm và gắn): lượt này hết đường.
      if (e instanceof Stop && e.code === 'taken') await d.store.clear();
      throw e;
    }
    await d.store.clear();
    return {};
  });
}

/**
 * Hết hạn lượt chờ (hẹn giờ của PlayerDO) hoặc xoá tài khoản (`force`): bỏ tài khoản tạm còn nguyên rồi xoá lượt chờ. Chưa
 * tới hạn → trả lúc hết hạn (hẹn lại). Google lỗi tạm (upstream) → ném lỗi để hẹn giờ tự chạy lại; chưa cấu hình → bỏ
 * lượt chờ, tài khoản tạm (nếu có) còn lại tới khi có người khác bắt đầu với email đó.
 */
export async function expireEmailLink(d: EmailDeps, force = false): Promise<number | null> {
  const p = await d.store.get();
  if (p == null) return null;
  const due = p.startedAt + EMAIL_PENDING_TTL_MS;
  if (!force && d.now < due) return due;
  if (p.tempUid && !p.verified) {
    try {
      await dropTemp(await context(d), p);
    } catch (e) {
      if (e instanceof Stop && e.code === 'upstream') throw new Error('[Gắn email] Google lỗi tạm khi xoá tài khoản tạm — thử lại sau.');
      if (!(e instanceof Stop)) throw e;
      log(d, `[Gắn email] Không xoá được tài khoản tạm ${p.tempUid} (${e.code}).`);
    }
  }
  await d.store.clear();
  return null;
}
