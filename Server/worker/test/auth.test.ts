import { test } from 'node:test';
import assert from 'node:assert/strict';
import { webcrypto } from 'node:crypto';
import { AuthConfig, Jwk, KEY_REFRESH_GAP_MS, KeySet, bearerToken, keyStore, verifyIdToken, verifyIdTokenClaims } from '../src/game/auth';

const PROJECT = 'coinpybara-a7d66';
const enc = (o: unknown) => Buffer.from(JSON.stringify(o)).toString('base64url');

async function keyPair(kid: string) {
  const pair = await crypto.subtle.generateKey(
    { name: 'RSASSA-PKCS1-v1_5', modulusLength: 2048, publicExponent: new Uint8Array([1, 0, 1]), hash: 'SHA-256' }, true, ['sign', 'verify']);
  const jwk = { ...(await crypto.subtle.exportKey('jwk', pair.publicKey)), kid };
  return { priv: pair.privateKey, jwk };
}

async function sign(priv: webcrypto.CryptoKey, kid: string, payload: Record<string, unknown>): Promise<string> {
  const head = enc({ alg: 'RS256', kid, typ: 'JWT' });
  const body = enc(payload);
  const sig = await crypto.subtle.sign('RSASSA-PKCS1-v1_5', priv, new TextEncoder().encode(`${head}.${body}`));
  return `${head}.${body}.${Buffer.from(sig).toString('base64url')}`;
}

const nowS = 1_800_000_000;
const good = (o: Record<string, unknown> = {}) => ({
  aud: PROJECT, iss: `https://securetoken.google.com/${PROJECT}`, sub: 'uid_abc', iat: nowS - 100, auth_time: nowS - 200, exp: nowS + 3000, ...o,
});

test('vé Firebase: hợp lệ → uid; sai dự án / hết hạn / sai chữ ký / sửa nội dung → null', async () => {
  const a = await keyPair('k1');
  const b = await keyPair('k2');
  const cfg: AuthConfig = { projectId: PROJECT, devAuth: false, keys: async () => [a.jwk as Jwk] };
  const at = nowS * 1000;

  assert.equal(await verifyIdToken(await sign(a.priv, 'k1', good()), cfg, at), 'uid_abc');
  assert.equal(await verifyIdToken(await sign(a.priv, 'k1', good({ aud: 'khac' })), cfg, at), null);
  assert.equal(await verifyIdToken(await sign(a.priv, 'k1', good({ iss: 'https://evil' })), cfg, at), null);
  assert.equal(await verifyIdToken(await sign(a.priv, 'k1', good({ exp: nowS - 3600 })), cfg, at), null);
  assert.equal(await verifyIdToken(await sign(a.priv, 'k1', good({ sub: '' })), cfg, at), null);
  // Khoá khác ký nhưng mạo kid k1.
  assert.equal(await verifyIdToken(await sign(b.priv, 'k1', good()), cfg, at), null);
  // kid không có trong danh sách.
  assert.equal(await verifyIdToken(await sign(b.priv, 'k2', good()), cfg, at), null);
  // Sửa nội dung sau khi ký.
  const t = (await sign(a.priv, 'k1', good())).split('.');
  t[1] = enc(good({ sub: 'ke_mao_danh' }));
  assert.equal(await verifyIdToken(t.join('.'), cfg, at), null);
  assert.equal(await verifyIdToken('rac', cfg, at), null);
});

test('6.6 kid lạ: tải lại bộ khoá Google một lần (Google vừa xoay khoá) rồi nhận vé; kid bịa dồn dập không làm tải dồn', async () => {
  const a = await keyPair('k1');
  const b = await keyPair('k2');
  let clock = nowS * 1000;
  let loads = 0;
  let published: Jwk[] = [a.jwk as Jwk];
  const store = keyStore(async (): Promise<KeySet> => { loads++; return { keys: published, maxAgeS: 6 * 3600 }; }, () => clock);
  const cfg: AuthConfig = { projectId: PROJECT, devAuth: false, keys: store };

  assert.equal(await verifyIdToken(await sign(a.priv, 'k1', good()), cfg, clock), 'uid_abc');
  assert.equal(loads, 1);
  // Google xoay khoá: k2 mới công bố. Lần tải trước đã cũ hơn KEY_REFRESH_GAP_MS → gặp kid k2 thì tải lại một lần.
  published = [a.jwk as Jwk, b.jwk as Jwk];
  clock += KEY_REFRESH_GAP_MS + 1_000;
  assert.equal(await verifyIdToken(await sign(b.priv, 'k2', good()), cfg, clock), 'uid_abc', 'kid mới sau khi tải lại');
  assert.equal(loads, 2);
  // kid đã biết: không tải.
  assert.equal(await verifyIdToken(await sign(b.priv, 'k2', good()), cfg, clock), 'uid_abc');
  assert.equal(loads, 2);
  // Kẻ xấu gửi 20 vé mang kid bịa ngay sau đó (cả cùng lúc): không tải thêm lần nào.
  const c = await keyPair('bia');
  const fakes = await Promise.all(Array.from({ length: 20 }, () => sign(c.priv, 'bia', good())));
  const res = await Promise.all(fakes.map(t => verifyIdToken(t, cfg, clock)));
  assert.ok(res.every(r => r === null));
  assert.equal(loads, 2, 'chặn tải dồn trong KEY_REFRESH_GAP_MS');
  // Qua khoảng chặn: nhiều vé kid lạ cùng lúc chỉ tải MỘT lần.
  clock += KEY_REFRESH_GAP_MS;
  await Promise.all(fakes.slice(0, 10).map(t => verifyIdToken(t, cfg, clock)));
  assert.equal(loads, 3);
});

test('6.6 kid lạ mà tải lại hỏng: vẫn dùng bộ khoá cũ (vé kid cũ vẫn nhận); hết hạn cache thì tải như thường', async () => {
  const a = await keyPair('k1');
  let clock = nowS * 1000;
  let fail = false, loads = 0;
  const store = keyStore(async () => { loads++; if (fail) throw new Error('mất mạng'); return { keys: [a.jwk as Jwk], maxAgeS: 3600 }; }, () => clock);
  const cfg: AuthConfig = { projectId: PROJECT, devAuth: false, keys: store };
  assert.equal(await verifyIdToken(await sign(a.priv, 'k1', good()), cfg, clock), 'uid_abc');
  fail = true;
  clock += KEY_REFRESH_GAP_MS + 1;
  assert.deepEqual(await store(true), [a.jwk], 'tải lại hỏng → khoá cũ');
  assert.equal(await verifyIdToken(await sign(a.priv, 'k1', good()), cfg, clock), 'uid_abc');
  assert.equal(loads, 2);
  fail = false;
  clock += 3600_000;   // hết hạn cache (max-age 1 giờ)
  assert.deepEqual(await store(false), [a.jwk]);
  assert.equal(loads, 3);
});

test('6.6 vé ở header Authorization (mọi đường, kể cả WebSocket): "Bearer <vé>", không phân biệt hoa thường', () => {
  assert.equal(bearerToken('Bearer abc.def.ghi'), 'abc.def.ghi');
  assert.equal(bearerToken('bearer   dev:u1 '), 'dev:u1');
  assert.equal(bearerToken('Basic abc'), null);
  assert.equal(bearerToken('Bearer '), null);
  assert.equal(bearerToken('Bearer a b'), null);
  assert.equal(bearerToken(null), null);
});

test('vé chạy thử "dev:<uid>" chỉ nhận khi bật devAuth', async () => {
  const keys = async () => [] as Jwk[];
  assert.equal(await verifyIdToken('dev:u1', { projectId: PROJECT, devAuth: true, keys }), 'u1');
  assert.equal(await verifyIdToken('dev:u1', { projectId: PROJECT, devAuth: false, keys }), null);
  assert.equal(await verifyIdToken('dev:a b', { projectId: PROJECT, devAuth: true, keys }), null);
});

// ============================================================
//  Cách đăng nhập trong vé (claims) — quà chào mừng / liên kết dựa vào đây
// ============================================================

test('verifyIdTokenClaims: đọc firebase.sign_in_provider + các KHOÁ của firebase.identities từ vé ký thật; claim vắng → \'\' / []', async () => {
  const a = await keyPair('k1');
  const cfg: AuthConfig = { projectId: PROJECT, devAuth: false, keys: async () => [a.jwk as Jwk] };
  const at = nowS * 1000;

  const google = await verifyIdTokenClaims(await sign(a.priv, 'k1', good({
    firebase: { sign_in_provider: 'google.com', identities: { 'google.com': ['123'], email: ['a@b.c'] } },
  })), cfg, at);
  assert.deepEqual(google, { uid: 'uid_abc', signInProvider: 'google.com', identities: ['google.com', 'email'] });

  // Khách vừa liên kết: vé làm mới vẫn có thể ghi 'anonymous' nhưng identities đã có google.com.
  const linked = await verifyIdTokenClaims(await sign(a.priv, 'k1', good({
    firebase: { sign_in_provider: 'anonymous', identities: { 'google.com': ['1'] } },
  })), cfg, at);
  assert.deepEqual(linked, { uid: 'uid_abc', signInProvider: 'anonymous', identities: ['google.com'] });

  const guest = await verifyIdTokenClaims(await sign(a.priv, 'k1', good({ firebase: { sign_in_provider: 'anonymous', identities: {} } })), cfg, at);
  assert.deepEqual(guest, { uid: 'uid_abc', signInProvider: 'anonymous', identities: [] });

  // Thiếu / sai dạng claim → rỗng, vé vẫn hợp lệ.
  assert.deepEqual(await verifyIdTokenClaims(await sign(a.priv, 'k1', good()), cfg, at), { uid: 'uid_abc', signInProvider: '', identities: [] });
  assert.deepEqual(await verifyIdTokenClaims(await sign(a.priv, 'k1', good({ firebase: 'x' })), cfg, at), { uid: 'uid_abc', signInProvider: '', identities: [] });
  assert.deepEqual(await verifyIdTokenClaims(await sign(a.priv, 'k1', good({ firebase: { sign_in_provider: 5, identities: ['google.com'] } })), cfg, at),
    { uid: 'uid_abc', signInProvider: '', identities: [] });

  // Vé sai thì null như verifyIdToken; verifyIdToken vẫn trả uid.
  assert.equal(await verifyIdTokenClaims(await sign(a.priv, 'k1', good({ aud: 'khac' })), cfg, at), null);
  assert.equal(await verifyIdToken(await sign(a.priv, 'k1', good({ firebase: { identities: { 'google.com': [] } } })), cfg, at), 'uid_abc');
  // Sửa claim sau khi ký → chữ ký sai → null (không thể tự thêm google.com).
  const t = (await sign(a.priv, 'k1', good({ firebase: { identities: {} } }))).split('.');
  t[1] = enc(good({ firebase: { identities: { 'google.com': ['1'] } } }));
  assert.equal(await verifyIdTokenClaims(t.join('.'), cfg, at), null);
});

test('vé chạy thử: dev:<uid> = khách; dev:<uid>@google|facebook|apple|email có cách đăng nhập tương ứng; chỉ khi devAuth', async () => {
  const dev: AuthConfig = { projectId: PROJECT, devAuth: true };
  const off: AuthConfig = { projectId: PROJECT, devAuth: false };
  assert.deepEqual(await verifyIdTokenClaims('dev:abc_1', dev), { uid: 'abc_1', signInProvider: 'anonymous', identities: [] });
  assert.deepEqual(await verifyIdTokenClaims('dev:abc_1@google', dev), { uid: 'abc_1', signInProvider: 'google.com', identities: ['google.com'] });
  assert.deepEqual(await verifyIdTokenClaims('dev:abc_1@facebook', dev), { uid: 'abc_1', signInProvider: 'facebook.com', identities: ['facebook.com'] });
  assert.deepEqual(await verifyIdTokenClaims('dev:abc_1@apple', dev), { uid: 'abc_1', signInProvider: 'apple.com', identities: ['apple.com'] });
  assert.deepEqual(await verifyIdTokenClaims('dev:abc_1@email', dev), { uid: 'abc_1', signInProvider: 'password', identities: ['email'] });
  assert.equal(await verifyIdToken('dev:abc_1@google', dev), 'abc_1');
  // Sai: cách lạ, uid sai dạng, thừa @, tắt devAuth.
  assert.equal(await verifyIdTokenClaims('dev:abc_1@yahoo', dev), null);
  assert.equal(await verifyIdTokenClaims('dev:@google', dev), null);
  assert.equal(await verifyIdTokenClaims('dev:a b@google', dev), null);
  assert.equal(await verifyIdTokenClaims('dev:a@google@apple', dev), null);
  assert.equal(await verifyIdTokenClaims('dev:' + 'x'.repeat(65), dev), null);
  assert.equal(await verifyIdTokenClaims('dev:abc_1@google', off), null);
  assert.equal(await verifyIdToken('dev:abc_1', off), null);
});
