// Kiểm "vé" đăng nhập Firebase (ID token, JWT ký RS256) — đăng nhập vẫn do Firebase Auth lo (gói Spark miễn phí).
// Theo hướng dẫn "Verify ID tokens using a third-party JWT library" của Firebase:
//   header.alg = RS256, header.kid là một khoá công khai hiện hành của securetoken@system.gserviceaccount.com;
//   aud = mã dự án; iss = https://securetoken.google.com/<mã dự án>; exp ở tương lai; iat, auth_time ở quá khứ; sub = uid.
// Dùng WebCrypto (có sẵn trên Cloudflare Workers và Node) — không cần thư viện.
// KHÔNG ghi vé vào log ở bất cứ đâu (lỗi 6.6).

export const FIREBASE_JWKS_URL = 'https://www.googleapis.com/service_accounts/v1/jwk/securetoken@system.gserviceaccount.com';

/** Cho lệch đồng hồ giữa máy chủ Google và Cloudflare. */
const SKEW_S = 60;

/** Khoá công khai dạng JWK (chỉ các trường cần dùng — tự khai để chạy được cả Node lẫn Workers). */
export interface Jwk {
  kid?: string;
  kty?: string;
  n?: string;
  e?: string;
}

export interface AuthConfig {
  projectId: string;
  /** CHỈ khi chạy thử trên máy (wrangler dev, file .dev.vars): chấp nhận vé "dev:<uid>". */
  devAuth: boolean;
  /**
   * Lấy khoá công khai — mặc định googleKeys (tải từ Google, cache theo Cache-Control). refresh = true: vé mang `kid`
   * không có trong bộ khoá đang nhớ, xin tải lại (Google vừa xoay khoá). Test truyền khoá tự sinh.
   */
  keys?: (refresh: boolean) => Promise<Jwk[]>;
}

/**
 * Gặp `kid` lạ thì tải lại bộ khoá — nhưng không dày hơn mỗi bấy lâu kể từ lần tải trước (lỗi 6.6): kẻ xấu gửi vé
 * mang kid bịa liên tục cũng chỉ làm máy chủ tải tối đa 1 lần / phút (mỗi isolate). Google công bố khoá mới trước khi
 * dùng, nên kid thật mà lạ chỉ gặp khi bộ khoá đang nhớ đã cũ hơn mức này.
 */
export const KEY_REFRESH_GAP_MS = 60_000;

/** Bộ khoá tải về + thời hạn cache (giây, từ Cache-Control max-age). */
export interface KeySet {
  keys: Jwk[];
  maxAgeS: number;
}

/**
 * Kho khoá có cache: hết hạn cache thì tải lại; refresh (kid lạ) thì tải lại sớm nếu lần THỬ tải gần nhất (kể cả lần
 * hỏng) đã cách quá KEY_REFRESH_GAP_MS. Nhiều vé cùng lúc chỉ tải một lần (dùng chung lần tải đang chạy). Tải lại sớm
 * mà hỏng thì dùng bộ khoá cũ. Tách khỏi fetch để test bằng hàm tải giả + đồng hồ giả.
 */
export function keyStore(load: () => Promise<KeySet>, clock: () => number = Date.now): (refresh: boolean) => Promise<Jwk[]> {
  let cache: { keys: Jwk[]; until: number } | null = null;
  let triedAt = -Infinity;
  let inflight: Promise<Jwk[]> | null = null;
  const fetchNow = (): Promise<Jwk[]> => {
    if (inflight == null) {
      triedAt = clock();
      inflight = load()
        .then(r => {
          cache = { keys: r.keys, until: clock() + Math.max(60, r.maxAgeS) * 1000 };
          return r.keys;
        })
        .finally(() => { inflight = null; });
    }
    return inflight;
  };
  return async refresh => {
    const now = clock();
    if (cache && cache.until > now) {
      if (!refresh || now - triedAt < KEY_REFRESH_GAP_MS) return cache.keys;
      const old = cache.keys;
      return fetchNow().catch(() => old);
    }
    return fetchNow();
  };
}

/** Khoá thật của Firebase (securetoken@system.gserviceaccount.com). */
const googleKeys = keyStore(async () => {
  const res = await fetch(FIREBASE_JWKS_URL);
  if (!res.ok) throw new Error(`Không tải được khoá Firebase: HTTP ${res.status}`);
  const body = (await res.json()) as { keys: Jwk[] };
  return { keys: body.keys, maxAgeS: Number(/max-age=(\d+)/.exec(res.headers.get('cache-control') ?? '')?.[1] ?? 3600) };
});

/**
 * Vé trong header `Authorization: Bearer <vé>` (không phân biệt hoa thường chữ Bearer). Không có / sai dạng thì null.
 * Dùng cho mọi đường, kể cả WebSocket (lỗi 6.6) — app cũ còn gửi ?token=… (index.ts vẫn nhận).
 */
export function bearerToken(header: string | null | undefined): string | null {
  const m = /^Bearer\s+(\S+)\s*$/i.exec(header ?? '');
  return m ? m[1] : null;
}

function b64urlBytes(s: string): Uint8Array {
  const b64 = s.replace(/-/g, '+').replace(/_/g, '/') + '==='.slice((s.length + 3) % 4);
  const bin = atob(b64);
  const out = new Uint8Array(bin.length);
  for (let i = 0; i < bin.length; i++) out[i] = bin.charCodeAt(i);
  return out;
}

function b64urlJson(s: string): Record<string, unknown> {
  return JSON.parse(new TextDecoder().decode(b64urlBytes(s)));
}

/**
 * Điều máy chủ đọc được từ một vé hợp lệ: uid + CÁCH ĐĂNG NHẬP (claim `firebase` của Firebase).
 *   • signInProvider = `firebase.sign_in_provider` — cách đăng nhập của LẦN ĐĂNG NHẬP này ('anonymous', 'google.com', 'password'...).
 *     Khách vừa liên kết Google xong, vé làm mới vẫn có thể ghi 'anonymous' — nên đừng dựa vào nó để biết đã liên kết chưa.
 *   • identities = các KHOÁ của `firebase.identities` (google.com, facebook.com, apple.com, email...) — danh sách cách đăng nhập
 *     đang gắn vào tài khoản. Khách thuần thì rỗng. Quà liên kết (economy/mail.ts giftProvider) dựa vào đây.
 * Claim vắng thì '' / [].
 */
export interface TokenClaims {
  uid: string;
  signInProvider: string;
  identities: string[];
}

/** Vé chạy thử (chỉ khi devAuth): dev:<uid> = khách; dev:<uid>@google | facebook | apple | email = tài khoản đã gắn cách đăng nhập đó. */
const DEV_TOKEN = /^([A-Za-z0-9_-]{1,64})(?:@(google|facebook|apple|email))?$/;
const DEV_IDENTITY: Record<string, { identity: string; signInProvider: string }> = {
  google: { identity: 'google.com', signInProvider: 'google.com' },
  facebook: { identity: 'facebook.com', signInProvider: 'facebook.com' },
  apple: { identity: 'apple.com', signInProvider: 'apple.com' },
  email: { identity: 'email', signInProvider: 'password' },
};

/** Claims nếu vé hợp lệ, null nếu không. Không bao giờ ném lỗi vì vé sai. */
export async function verifyIdTokenClaims(token: string, cfg: AuthConfig, nowMs = Date.now()): Promise<TokenClaims | null> {
  if (typeof token !== 'string' || token.length === 0 || token.length > 4096) return null;

  if (token.startsWith('dev:')) {
    const m = cfg.devAuth ? DEV_TOKEN.exec(token.slice(4)) : null;
    if (m == null) return null;
    const d = m[2] == null ? null : DEV_IDENTITY[m[2]];
    return { uid: m[1], signInProvider: d?.signInProvider ?? 'anonymous', identities: d == null ? [] : [d.identity] };
  }

  try {
    const parts = token.split('.');
    if (parts.length !== 3) return null;
    const header = b64urlJson(parts[0]);
    const payload = b64urlJson(parts[1]);
    if (header.alg !== 'RS256' || typeof header.kid !== 'string') return null;

    const now = nowMs / 1000;
    const exp = Number(payload.exp), iat = Number(payload.iat), authTime = Number(payload.auth_time);
    if (payload.aud !== cfg.projectId) return null;
    if (payload.iss !== `https://securetoken.google.com/${cfg.projectId}`) return null;
    if (!(exp > now - SKEW_S) || !(iat <= now + SKEW_S) || !(authTime <= now + SKEW_S)) return null;
    const sub = payload.sub;
    if (typeof sub !== 'string' || sub.length === 0 || sub.length > 128) return null;

    const getKeys = cfg.keys ?? googleKeys;
    let jwk = (await getKeys(false)).find(k => k.kid === header.kid);
    // kid lạ: có thể Google vừa xoay khoá — xin tải lại một lần (keyStore chặn tải dồn).
    if (jwk == null) jwk = (await getKeys(true)).find(k => k.kid === header.kid);
    if (jwk == null || jwk.kty !== 'RSA' || !jwk.n || !jwk.e) return null;
    const key = await crypto.subtle.importKey(
      'jwk', { kty: 'RSA', n: jwk.n, e: jwk.e, alg: 'RS256', ext: true },
      { name: 'RSASSA-PKCS1-v1_5', hash: 'SHA-256' }, false, ['verify']);
    const ok = await crypto.subtle.verify(
      'RSASSA-PKCS1-v1_5', key, b64urlBytes(parts[2]), new TextEncoder().encode(`${parts[0]}.${parts[1]}`));
    if (!ok) return null;
    // Chữ ký đã đúng thì claim `firebase` mới đáng tin. Sai dạng thì coi như vắng (không từ chối vé vì chuyện này).
    const fb = payload.firebase;
    const fbObj = typeof fb === 'object' && fb !== null && !Array.isArray(fb) ? (fb as Record<string, unknown>) : {};
    const ids = fbObj.identities;
    return {
      uid: sub,
      signInProvider: typeof fbObj.sign_in_provider === 'string' ? fbObj.sign_in_provider : '',
      identities: typeof ids === 'object' && ids !== null && !Array.isArray(ids) ? Object.keys(ids) : [],
    };
  } catch {
    return null;
  }
}

/** uid nếu vé hợp lệ, null nếu không (chỉ cần biết ai — chỗ nào cần cách đăng nhập thì dùng verifyIdTokenClaims). */
export async function verifyIdToken(token: string, cfg: AuthConfig, nowMs = Date.now()): Promise<string | null> {
  return (await verifyIdTokenClaims(token, cfg, nowMs))?.uid ?? null;
}
