// Quyền quản trị Firebase cho máy chủ — xoá tài khoản thay app (lỗi 4.3, user chốt 30/11/2026: Firebase phía máy đòi
// "vừa đăng nhập gần đây" nên khách cũ không xoá / đăng xuất được; máy chủ xoá hộ bằng service account thì không bị).
//
//   POST /v1/account/delete      header Authorization: Bearer <Firebase ID token>      (thân tin bỏ qua)
//     200 { ok: true }                         đã xoá (hoặc tài khoản vốn không còn) + đã dọn dữ liệu máy chủ của uid
//     401 { ok: false, code: 'unauthorized' }  thiếu vé / vé sai / hết hạn (chỉ nhận vé ở header, không nhận vé chạy thử)
//     405 { ok: false, code: 'method_not_allowed' }
//     503 { ok: false, code: 'not_configured' } máy chủ chưa đặt secret FIREBASE_SERVICE_ACCOUNT, khoá sai, sai dự án,
//                                              hoặc service account thiếu quyền — chưa xoá gì
//     502 { ok: false, code: 'upstream' }      Google lỗi / không trả lời — chưa chắc đã xoá, thử lại sau
//
// Cách làm (không thư viện, WebCrypto chạy cả Workers lẫn Node):
//   1. Ký JWT RS256 bằng private key của service account (iss = client_email, aud = GOOGLE_TOKEN_URL, scope
//      identitytoolkit, hạn 1 giờ), đổi lấy access token OAuth2 ở GOOGLE_TOKEN_URL (grant jwt-bearer). Nhớ token tới
//      gần hết hạn (AdminTokens).
//   2. POST https://identitytoolkit.googleapis.com/v1/projects/{projectId}/accounts:delete  { localId: uid }
//      (Identity Toolkit REST — cùng lệnh Admin SDK dùng; cần scope identitytoolkit hoặc cloud-platform).
// KHÔNG ghi log vé, access token hay khoá.
import { bearerToken } from './auth';

export const GOOGLE_TOKEN_URL = 'https://oauth2.googleapis.com/token';
export const ADMIN_SCOPE = 'https://www.googleapis.com/auth/identitytoolkit';
export const IDENTITY_TOOLKIT = 'https://identitytoolkit.googleapis.com/v1';
/** JWT xin token sống bấy lâu (Google cho tối đa 1 giờ). */
const ASSERTION_TTL_S = 3600;
/** Dùng access token tới khi còn bấy lâu thì xin cái mới. */
export const ACCESS_TOKEN_MARGIN_MS = 5 * 60_000;

export type AdminCode = 'unauthorized' | 'method_not_allowed' | 'not_configured' | 'upstream';
export type AdminError = 'not_configured' | 'upstream';

/** Phần cần dùng của file JSON service account. */
export interface ServiceAccount {
  projectId: string;
  clientEmail: string;
  /** PEM PKCS#8 ("-----BEGIN PRIVATE KEY-----"). */
  privateKey: string;
  privateKeyId: string | null;
}

/** Gọi HTTP tối thiểu (fetch của Workers / Node) — test truyền hàm giả, không gọi Google thật. */
export type Fetcher = (url: string, init: { method: string; headers: Record<string, string>; body: string }) =>
  Promise<{ ok: boolean; status: number; text(): Promise<string> }>;

/** Đọc secret FIREBASE_SERVICE_ACCOUNT (nguyên file JSON tải ở Firebase Console). Thiếu / sai dạng thì null. */
export function parseServiceAccount(raw: string | null | undefined): ServiceAccount | null {
  if (typeof raw !== 'string' || raw.trim().length === 0) return null;
  let o: Record<string, unknown>;
  try {
    o = JSON.parse(raw.trim());
  } catch {
    return null;
  }
  if (o == null || typeof o !== 'object') return null;
  const str = (v: unknown) => (typeof v === 'string' && v.length > 0 ? v : null);
  const projectId = str(o.project_id), clientEmail = str(o.client_email), privateKey = str(o.private_key);
  if (projectId == null || clientEmail == null || privateKey == null || !privateKey.includes('PRIVATE KEY')) return null;
  return { projectId, clientEmail, privateKey, privateKeyId: str(o.private_key_id) };
}

/** PEM → byte DER. Chịu được "\n" bị ghi thành hai ký tự \ n (dán tay vào biến môi trường). */
export function pemToDer(pem: string): Uint8Array {
  const b64 = pem.replace(/-----(BEGIN|END)[^-]*-----/g, '').replace(/\\n/g, '').replace(/\s+/g, '');
  const bin = atob(b64);
  const out = new Uint8Array(bin.length);
  for (let i = 0; i < bin.length; i++) out[i] = bin.charCodeAt(i);
  return out;
}

function b64url(bytes: Uint8Array): string {
  let bin = '';
  for (let i = 0; i < bytes.length; i++) bin += String.fromCharCode(bytes[i]);
  return btoa(bin).replace(/\+/g, '-').replace(/\//g, '_').replace(/=+$/, '');
}

const b64urlJson = (o: unknown) => b64url(new TextEncoder().encode(JSON.stringify(o)));

/**
 * JWT RS256 xin access token (Google "Using OAuth 2.0 for Server to Server Applications"): header { alg, typ, kid },
 * thân { iss = client_email, scope, aud = GOOGLE_TOKEN_URL, iat, exp = iat + 1 giờ }. Khoá sai thì ném lỗi.
 */
export async function signAssertion(sa: ServiceAccount, nowMs: number, scope = ADMIN_SCOPE): Promise<string> {
  const iat = Math.floor(nowMs / 1000);
  const head = b64urlJson({ alg: 'RS256', typ: 'JWT', ...(sa.privateKeyId ? { kid: sa.privateKeyId } : {}) });
  const body = b64urlJson({ iss: sa.clientEmail, scope, aud: GOOGLE_TOKEN_URL, iat, exp: iat + ASSERTION_TTL_S });
  const key = await crypto.subtle.importKey(
    'pkcs8', pemToDer(sa.privateKey), { name: 'RSASSA-PKCS1-v1_5', hash: 'SHA-256' }, false, ['sign']);
  const sig = await crypto.subtle.sign('RSASSA-PKCS1-v1_5', key, new TextEncoder().encode(`${head}.${body}`));
  return `${head}.${body}.${b64url(new Uint8Array(sig))}`;
}

function parseJson(text: string): Record<string, unknown> | null {
  try {
    const o = JSON.parse(text);
    return o != null && typeof o === 'object' ? o : null;
  } catch {
    return null;
  }
}

/**
 * Access token OAuth2 của service account, nhớ tới khi còn ACCESS_TOKEN_MARGIN_MS thì xin lại. Một cái cho cả Worker
 * (mỗi isolate một bản); đổi secret (khoá khác) thì tự xin token mới. Nhiều yêu cầu cùng lúc chỉ xin một lần.
 */
export class AdminTokens {
  private cached: { owner: string; token: string; until: number } | null = null;
  private inflight: { owner: string; p: Promise<string | AdminError> } | null = null;

  constructor(private readonly fetcher: Fetcher, private readonly log: (msg: string) => void = () => {}) {}

  /** Access token, hoặc mã lỗi. Không ném lỗi. */
  async get(sa: ServiceAccount, nowMs: number): Promise<string | AdminError> {
    const owner = `${sa.clientEmail}#${sa.privateKeyId ?? ''}`;
    if (this.cached && this.cached.owner === owner && nowMs < this.cached.until - ACCESS_TOKEN_MARGIN_MS) return this.cached.token;
    if (this.inflight?.owner === owner) return this.inflight.p;
    const p = this.fetchToken(sa, owner, nowMs).finally(() => { if (this.inflight?.p === p) this.inflight = null; });
    this.inflight = { owner, p };
    return p;
  }

  /** Google từ chối token đang nhớ (401) — lần sau xin cái mới. */
  invalidate(): void {
    this.cached = null;
  }

  private async fetchToken(sa: ServiceAccount, owner: string, nowMs: number): Promise<string | AdminError> {
    let assertion: string;
    try {
      assertion = await signAssertion(sa, nowMs);
    } catch (e) {
      this.log(`[Quản trị Firebase] Không ký được JWT bằng khoá trong FIREBASE_SERVICE_ACCOUNT: ${(e as Error)?.name ?? 'lỗi'}`);
      return 'not_configured';
    }
    let res: Awaited<ReturnType<Fetcher>>;
    try {
      res = await this.fetcher(GOOGLE_TOKEN_URL, {
        method: 'POST',
        headers: { 'content-type': 'application/x-www-form-urlencoded' },
        body: `grant_type=${encodeURIComponent('urn:ietf:params:oauth:grant-type:jwt-bearer')}&assertion=${encodeURIComponent(assertion)}`,
      });
    } catch {
      this.log('[Quản trị Firebase] Không gọi được máy chủ token của Google.');
      return 'upstream';
    }
    const o = parseJson(await res.text().catch(() => ''));
    const token = o?.access_token, expiresIn = Number(o?.expires_in ?? 3600);
    if (res.ok && typeof token === 'string' && token.length > 0) {
      this.cached = { owner, token, until: nowMs + Math.max(60, expiresIn) * 1000 };
      return token;
    }
    // invalid_grant / invalid_client / unauthorized_client: khoá sai, đã bị thu hồi, hoặc service account bị xoá.
    const err = typeof o?.error === 'string' ? o.error : '';
    this.log(`[Quản trị Firebase] Google không cấp token: HTTP ${res.status} ${err}`);
    return res.status >= 400 && res.status < 500 ? 'not_configured' : 'upstream';
  }
}

/**
 * Xoá tài khoản `uid` trên Firebase Auth. 'deleted' / 'not_found' (vốn không còn — coi như xong) / mã lỗi.
 * 401 = access token bị từ chối (AdminTokens.invalidate rồi báo 'upstream', lần sau thử lại).
 */
export async function deleteAuthUser(fetcher: Fetcher, projectId: string, uid: string, accessToken: string):
  Promise<'deleted' | 'not_found' | 'unauthorized_token' | AdminError> {
  let res: Awaited<ReturnType<Fetcher>>;
  try {
    res = await fetcher(`${IDENTITY_TOOLKIT}/projects/${encodeURIComponent(projectId)}/accounts:delete`, {
      method: 'POST',
      headers: { authorization: `Bearer ${accessToken}`, 'content-type': 'application/json' },
      body: JSON.stringify({ localId: uid }),
    });
  } catch {
    return 'upstream';
  }
  if (res.ok) return 'deleted';
  const err = parseJson(await res.text().catch(() => ''))?.error as { message?: unknown } | undefined;
  const message = typeof err?.message === 'string' ? err.message : '';
  if (res.status === 400 && message.startsWith('USER_NOT_FOUND')) return 'not_found';
  if (res.status === 401) return 'unauthorized_token';
  // 403: service account thiếu quyền (cần vai trò Firebase Authentication Admin / Firebase Admin SDK Administrator).
  if (res.status === 403) return 'not_configured';
  return 'upstream';
}

export interface DeleteAccountDeps {
  /** Mã dự án Firebase của vé (env.FIREBASE_PROJECT_ID). */
  projectId: string;
  /** Secret FIREBASE_SERVICE_ACCOUNT (undefined = chưa đặt). */
  serviceAccountJson: string | undefined;
  /** Kiểm vé → uid (verifyIdToken, KHÔNG nhận vé chạy thử "dev:"). */
  verify: (token: string) => Promise<string | null>;
  tokens: AdminTokens;
  fetcher: Fetcher;
  /** Dọn dữ liệu máy chủ của uid (PlayerDO.wipe: khoá ghép trận + con trỏ "ván đang chơi"). */
  wipePlayer: (uid: string) => Promise<void>;
  now: number;
  log?: (msg: string) => void;
}

export interface AdminReply {
  status: number;
  body: { ok: true } | { ok: false; code: AdminCode };
}

const fail = (status: number, code: AdminCode): AdminReply => ({ status, body: { ok: false, code } });

/**
 * Lệnh POST /v1/account/delete (header Authorization). Thứ tự: kiểm vé → đọc secret → xin access token → xoá trên
 * Firebase → dọn dữ liệu máy chủ. Firebase chưa xoá được thì KHÔNG dọn gì (không để ai "xoá hỏng" mà thoát khoá ghép).
 */
export async function deleteAccount(authorization: string | null, d: DeleteAccountDeps): Promise<AdminReply> {
  const log = d.log ?? (() => {});
  const token = bearerToken(authorization);
  const uid = token == null ? null : await d.verify(token);
  if (uid == null) return fail(401, 'unauthorized');

  const sa = parseServiceAccount(d.serviceAccountJson);
  if (sa == null) {
    if (d.serviceAccountJson) log('[Quản trị Firebase] Secret FIREBASE_SERVICE_ACCOUNT không đọc được (cần nguyên file JSON của service account).');
    return fail(503, 'not_configured');
  }
  if (sa.projectId !== d.projectId) {
    log(`[Quản trị Firebase] Service account thuộc dự án ${sa.projectId}, máy chủ dùng ${d.projectId} — không xoá.`);
    return fail(503, 'not_configured');
  }

  const access = await d.tokens.get(sa, d.now);
  if (access === 'not_configured') return fail(503, 'not_configured');
  if (access === 'upstream') return fail(502, 'upstream');

  const r = await deleteAuthUser(d.fetcher, d.projectId, uid, access);
  if (r === 'unauthorized_token') {
    d.tokens.invalidate();
    return fail(502, 'upstream');
  }
  if (r === 'not_configured') {
    log('[Quản trị Firebase] Google từ chối xoá (403) — service account thiếu quyền quản lý người dùng Firebase Auth.');
    return fail(503, 'not_configured');
  }
  if (r === 'upstream') return fail(502, 'upstream');

  // Đã xoá (hoặc vốn không còn) trên Firebase: dọn dữ liệu máy chủ. Hỏng ở bước này thì vẫn báo xong — tài khoản đã mất,
  // phần còn lại (khoá ghép / con trỏ ván) của uid không ai dùng được nữa.
  try {
    await d.wipePlayer(uid);
  } catch {
    log(`[Quản trị Firebase] Đã xoá tài khoản nhưng chưa dọn được dữ liệu PlayerDO của ${uid}.`);
  }
  return { status: 200, body: { ok: true } };
}

/**
 * Tài khoản `uid` có bị vô hiệu hoá (khoá) trên Firebase Auth không (rà lỗi 02/12 K22). 'disabled' / 'active' /
 * 'not_found' / mã lỗi ('unauthorized_token' = access token bị từ chối). Không ném lỗi.
 */
export async function lookupDisabled(fetcher: Fetcher, projectId: string, uid: string, accessToken: string):
  Promise<'disabled' | 'active' | 'not_found' | 'unauthorized_token' | AdminError> {
  let res: Awaited<ReturnType<Fetcher>>;
  try {
    res = await fetcher(`${IDENTITY_TOOLKIT}/projects/${encodeURIComponent(projectId)}/accounts:lookup`, {
      method: 'POST',
      headers: { authorization: `Bearer ${accessToken}`, 'content-type': 'application/json' },
      body: JSON.stringify({ localId: [uid] }),
    });
  } catch {
    return 'upstream';
  }
  const o = parseJson(await res.text().catch(() => ''));
  if (res.status === 401) return 'unauthorized_token';
  if (res.status === 403) return 'not_configured';
  if (!res.ok) return 'upstream';
  const users = Array.isArray(o?.users) ? (o!.users as { disabled?: unknown }[]) : [];
  if (users.length === 0) return 'not_found';
  return users[0].disabled === true ? 'disabled' : 'active';
}
