// Kiểm "vé" đăng nhập Firebase (ID token, JWT ký RS256) — đăng nhập vẫn do Firebase Auth lo (gói Spark miễn phí).
// Theo hướng dẫn "Verify ID tokens using a third-party JWT library" của Firebase:
//   header.alg = RS256, header.kid là một khoá công khai hiện hành của securetoken@system.gserviceaccount.com;
//   aud = mã dự án; iss = https://securetoken.google.com/<mã dự án>; exp ở tương lai; iat, auth_time ở quá khứ; sub = uid.
// Dùng WebCrypto (có sẵn trên Cloudflare Workers và Node) — không cần thư viện.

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
  /** Lấy khoá công khai — mặc định tải từ Google, có cache theo Cache-Control. Test truyền khoá tự sinh. */
  keys?: () => Promise<Jwk[]>;
}

let cache: { keys: Jwk[]; until: number } | null = null;

async function googleKeys(): Promise<Jwk[]> {
  const now = Date.now();
  if (cache && cache.until > now) return cache.keys;
  const res = await fetch(FIREBASE_JWKS_URL);
  if (!res.ok) throw new Error(`Không tải được khoá Firebase: HTTP ${res.status}`);
  const body = (await res.json()) as { keys: Jwk[] };
  const maxAge = Number(/max-age=(\d+)/.exec(res.headers.get('cache-control') ?? '')?.[1] ?? 3600);
  cache = { keys: body.keys, until: now + Math.max(60, maxAge) * 1000 };
  return body.keys;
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

/** uid nếu vé hợp lệ, null nếu không. Không bao giờ ném lỗi vì vé sai. */
export async function verifyIdToken(token: string, cfg: AuthConfig, nowMs = Date.now()): Promise<string | null> {
  if (typeof token !== 'string' || token.length === 0 || token.length > 4096) return null;

  if (token.startsWith('dev:')) {
    const uid = token.slice(4);
    return cfg.devAuth && /^[A-Za-z0-9_-]{1,64}$/.test(uid) ? uid : null;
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

    const keys = await (cfg.keys ?? googleKeys)();
    const jwk = keys.find(k => k.kid === header.kid);
    if (jwk == null || jwk.kty !== 'RSA' || !jwk.n || !jwk.e) return null;
    const key = await crypto.subtle.importKey(
      'jwk', { kty: 'RSA', n: jwk.n, e: jwk.e, alg: 'RS256', ext: true },
      { name: 'RSASSA-PKCS1-v1_5', hash: 'SHA-256' }, false, ['verify']);
    const ok = await crypto.subtle.verify(
      'RSASSA-PKCS1-v1_5', key, b64urlBytes(parts[2]), new TextEncoder().encode(`${parts[0]}.${parts[1]}`));
    return ok ? sub : null;
  } catch {
    return null;
  }
}
