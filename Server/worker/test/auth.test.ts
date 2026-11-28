import { test } from 'node:test';
import assert from 'node:assert/strict';
import { webcrypto } from 'node:crypto';
import { AuthConfig, Jwk, verifyIdToken } from '../src/game/auth';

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

test('vé chạy thử "dev:<uid>" chỉ nhận khi bật devAuth', async () => {
  const keys = async () => [] as Jwk[];
  assert.equal(await verifyIdToken('dev:u1', { projectId: PROJECT, devAuth: true, keys }), 'u1');
  assert.equal(await verifyIdToken('dev:u1', { projectId: PROJECT, devAuth: false, keys }), null);
  assert.equal(await verifyIdToken('dev:a b', { projectId: PROJECT, devAuth: true, keys }), null);
});
