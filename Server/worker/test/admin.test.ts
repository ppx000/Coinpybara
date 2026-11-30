// Xoá tài khoản qua máy chủ (lỗi 4.3): dựng JWT service account, xin access token (có cache), gọi accounts:delete,
// cả luồng POST /v1/account/delete. Khoá RSA sinh tại chỗ, "Google" là hàm giả — không gọi mạng.
import { test } from 'node:test';
import assert from 'node:assert/strict';
import { webcrypto } from 'node:crypto';
import { Jwk, verifyIdToken } from '../src/game/auth';
import {
  ACCESS_TOKEN_MARGIN_MS, ADMIN_SCOPE, AdminTokens, Fetcher, GOOGLE_TOKEN_URL, deleteAccount, deleteAuthUser,
  parseServiceAccount, pemToDer, signAssertion,
} from '../src/game/firebaseAdmin';

const PROJECT = 'coinpybara-a7d66';
const EMAIL = `firebase-adminsdk-test@${PROJECT}.iam.gserviceaccount.com`;
const NOW = 1_800_000_000_000;
const DELETE_URL = `https://identitytoolkit.googleapis.com/v1/projects/${PROJECT}/accounts:delete`;

const b64urlJson = (s: string) => JSON.parse(Buffer.from(s, 'base64url').toString('utf8'));

async function rsa() {
  return crypto.subtle.generateKey(
    { name: 'RSASSA-PKCS1-v1_5', modulusLength: 2048, publicExponent: new Uint8Array([1, 0, 1]), hash: 'SHA-256' }, true, ['sign', 'verify']);
}

/** File JSON service account giả, giống hệt dạng Firebase Console tải về. */
async function serviceAccountJson(keyId = 'key-1', project = PROJECT) {
  const pair = await rsa();
  const b64 = Buffer.from(await crypto.subtle.exportKey('pkcs8', pair.privateKey)).toString('base64');
  const pem = `-----BEGIN PRIVATE KEY-----\n${b64.match(/.{1,64}/g)!.join('\n')}\n-----END PRIVATE KEY-----\n`;
  const json = JSON.stringify({
    type: 'service_account', project_id: project, private_key_id: keyId, private_key: pem, client_email: EMAIL,
    client_id: '1234567890', token_uri: GOOGLE_TOKEN_URL,
  }, null, 2);
  return { json, pem, publicKey: pair.publicKey };
}

interface Call { url: string; method: string; headers: Record<string, string>; body: string }

/** "Google" giả: ghi lại mọi lần gọi, trả lời theo `reply`. */
function fakeGoogle(reply: (c: Call) => { status: number; body: unknown } | 'network') {
  const calls: Call[] = [];
  const fetcher: Fetcher = async (url, init) => {
    const c = { url, ...init };
    calls.push(c);
    const r = reply(c);
    if (r === 'network') throw new Error('mất mạng');
    return { ok: r.status >= 200 && r.status < 300, status: r.status, text: async () => JSON.stringify(r.body) };
  };
  return { calls, fetcher };
}

const tokenOk = { status: 200, body: { access_token: 'ya29.tok', expires_in: 3599, token_type: 'Bearer' } };

test('4.3 đọc secret FIREBASE_SERVICE_ACCOUNT: nguyên file JSON; thiếu trường / sai dạng / chưa đặt → null', async () => {
  const { json } = await serviceAccountJson();
  const sa = parseServiceAccount(json)!;
  assert.equal(sa.projectId, PROJECT);
  assert.equal(sa.clientEmail, EMAIL);
  assert.equal(sa.privateKeyId, 'key-1');
  assert.ok(sa.privateKey.startsWith('-----BEGIN PRIVATE KEY-----'));
  assert.equal(parseServiceAccount(undefined), null);
  assert.equal(parseServiceAccount(''), null);
  assert.equal(parseServiceAccount('khong phai json'), null);
  assert.equal(parseServiceAccount(JSON.stringify({ project_id: PROJECT, client_email: EMAIL })), null);
  assert.equal(parseServiceAccount(JSON.stringify({ project_id: PROJECT, client_email: EMAIL, private_key: 'abc' })), null);
  // Dán tay làm "\n" thành hai ký tự \ n: vẫn đọc được khoá.
  const o = JSON.parse(json);
  const flat = parseServiceAccount(JSON.stringify({ ...o, private_key: o.private_key.replace(/\n/g, '\\n') }))!;
  assert.deepEqual(pemToDer(flat.privateKey), pemToDer(sa.privateKey));
});

test('4.3 JWT xin token: RS256, kid = private_key_id, iss = client_email, aud = máy chủ token Google, scope identitytoolkit, hạn 1 giờ; chữ ký đúng', async () => {
  const { json, publicKey } = await serviceAccountJson('kid-xyz');
  const sa = parseServiceAccount(json)!;
  const jwt = await signAssertion(sa, NOW);
  const [h, p, s] = jwt.split('.');
  assert.deepEqual(b64urlJson(h), { alg: 'RS256', typ: 'JWT', kid: 'kid-xyz' });
  const iat = Math.floor(NOW / 1000);
  assert.deepEqual(b64urlJson(p), { iss: EMAIL, scope: ADMIN_SCOPE, aud: GOOGLE_TOKEN_URL, iat, exp: iat + 3600 });
  assert.equal(ADMIN_SCOPE, 'https://www.googleapis.com/auth/identitytoolkit');
  const ok = await crypto.subtle.verify('RSASSA-PKCS1-v1_5', publicKey as webcrypto.CryptoKey, Buffer.from(s, 'base64url'), new TextEncoder().encode(`${h}.${p}`));
  assert.ok(ok, 'chữ ký không khớp khoá công khai');
  await assert.rejects(signAssertion({ ...sa, privateKey: '-----BEGIN PRIVATE KEY-----\nAAAA\n-----END PRIVATE KEY-----' }, NOW), 'khoá hỏng thì ném lỗi');
});

test('4.3 access token: xin một lần, nhớ tới gần hết hạn (trừ 5 phút); nhiều yêu cầu cùng lúc chỉ xin một lần; đổi khoá thì xin mới', async () => {
  const sa = parseServiceAccount((await serviceAccountJson()).json)!;
  const g = fakeGoogle(() => tokenOk);
  const tokens = new AdminTokens(g.fetcher);
  assert.equal(await tokens.get(sa, NOW), 'ya29.tok');
  assert.equal(g.calls.length, 1);
  const c = g.calls[0];
  assert.equal(c.url, GOOGLE_TOKEN_URL);
  assert.equal(c.method, 'POST');
  assert.equal(c.headers['content-type'], 'application/x-www-form-urlencoded');
  const form = new URLSearchParams(c.body);
  assert.equal(form.get('grant_type'), 'urn:ietf:params:oauth:grant-type:jwt-bearer');
  assert.equal(form.get('assertion')!.split('.').length, 3);

  assert.equal(await tokens.get(sa, NOW + 3599_000 - ACCESS_TOKEN_MARGIN_MS - 1), 'ya29.tok');
  assert.equal(g.calls.length, 1, 'còn hạn → dùng lại');
  await Promise.all([1, 2, 3].map(() => tokens.get(sa, NOW + 3599_000 - ACCESS_TOKEN_MARGIN_MS)));
  assert.equal(g.calls.length, 2, 'gần hết hạn → xin lại, ba yêu cầu cùng lúc chỉ một lần xin');
  const other = parseServiceAccount((await serviceAccountJson('key-2')).json)!;
  await tokens.get(other, NOW + 3599_000 - ACCESS_TOKEN_MARGIN_MS);
  assert.equal(g.calls.length, 3, 'đổi secret (khoá khác) → token mới');
  tokens.invalidate();
  await tokens.get(other, NOW + 3599_000 - ACCESS_TOKEN_MARGIN_MS);
  assert.equal(g.calls.length, 4, 'invalidate → xin lại');
});

test('4.3 access token: khoá sai / bị thu hồi (400 invalid_grant) → not_configured; Google lỗi 5xx / mất mạng → upstream; khoá hỏng → not_configured', async () => {
  const sa = parseServiceAccount((await serviceAccountJson()).json)!;
  const logs: string[] = [];
  assert.equal(await new AdminTokens(fakeGoogle(() => ({ status: 400, body: { error: 'invalid_grant', error_description: 'Invalid JWT Signature.' } })).fetcher, m => logs.push(m)).get(sa, NOW), 'not_configured');
  assert.equal(await new AdminTokens(fakeGoogle(() => ({ status: 503, body: {} })).fetcher).get(sa, NOW), 'upstream');
  assert.equal(await new AdminTokens(fakeGoogle(() => 'network').fetcher).get(sa, NOW), 'upstream');
  const g = fakeGoogle(() => tokenOk);
  assert.equal(await new AdminTokens(g.fetcher).get({ ...sa, privateKey: '-----BEGIN PRIVATE KEY-----\nAAAA\n-----END PRIVATE KEY-----' }, NOW), 'not_configured');
  assert.equal(g.calls.length, 0, 'khoá hỏng thì không gọi Google');
  assert.ok(logs.length === 1 && logs[0].includes('invalid_grant') && !logs[0].includes('eyJ'), 'log có mã lỗi, không có JWT');
});

test('4.3 accounts:delete: đúng địa chỉ, access token ở header, thân { localId }; USER_NOT_FOUND = đã không còn; 403 = thiếu quyền; 401 = token hỏng', async () => {
  const g = fakeGoogle(() => ({ status: 200, body: { kind: 'identitytoolkit#DeleteAccountResponse' } }));
  assert.equal(await deleteAuthUser(g.fetcher, PROJECT, 'uid_abc', 'ya29.tok'), 'deleted');
  assert.deepEqual(g.calls[0], {
    url: DELETE_URL, method: 'POST',
    headers: { authorization: 'Bearer ya29.tok', 'content-type': 'application/json' }, body: JSON.stringify({ localId: 'uid_abc' }),
  });
  const err = (status: number, message: string) => fakeGoogle(() => ({ status, body: { error: { code: status, message } } })).fetcher;
  assert.equal(await deleteAuthUser(err(400, 'USER_NOT_FOUND'), PROJECT, 'u', 't'), 'not_found');
  assert.equal(await deleteAuthUser(err(400, 'INVALID_ID_TOKEN'), PROJECT, 'u', 't'), 'upstream');
  assert.equal(await deleteAuthUser(err(403, 'PERMISSION_DENIED'), PROJECT, 'u', 't'), 'not_configured');
  assert.equal(await deleteAuthUser(err(401, 'UNAUTHENTICATED'), PROJECT, 'u', 't'), 'unauthorized_token');
  assert.equal(await deleteAuthUser(err(500, 'INTERNAL'), PROJECT, 'u', 't'), 'upstream');
  assert.equal(await deleteAuthUser(fakeGoogle(() => 'network').fetcher, PROJECT, 'u', 't'), 'upstream');
});

// ---------- Cả luồng POST /v1/account/delete ----------

const enc = (o: unknown) => Buffer.from(JSON.stringify(o)).toString('base64url');

/** Vé Firebase giả (ký bằng khoá tự sinh) + hàm kiểm vé thật (verifyIdToken) dùng khoá đó, KHÔNG nhận vé chạy thử. */
async function firebaseTickets() {
  const pair = await rsa();
  const jwk = { ...(await crypto.subtle.exportKey('jwk', pair.publicKey)), kid: 'fb1' } as Jwk;
  const nowS = NOW / 1000;
  const ticket = async (uid: string) => {
    const head = enc({ alg: 'RS256', kid: 'fb1', typ: 'JWT' });
    const body = enc({ aud: PROJECT, iss: `https://securetoken.google.com/${PROJECT}`, sub: uid, iat: nowS - 100, auth_time: nowS - 3 * 86400, exp: nowS + 3000 });
    const sig = await crypto.subtle.sign('RSASSA-PKCS1-v1_5', pair.privateKey, new TextEncoder().encode(`${head}.${body}`));
    return `${head}.${body}.${Buffer.from(sig).toString('base64url')}`;
  };
  const verify = (t: string) => verifyIdToken(t, { projectId: PROJECT, devAuth: false, keys: async () => [jwk] }, NOW);
  return { ticket, verify };
}

async function setup(reply: (c: Call) => { status: number; body: unknown } | 'network', secret?: string | null) {
  const sa = secret === undefined ? (await serviceAccountJson()).json : secret ?? undefined;
  const fb = await firebaseTickets();
  const g = fakeGoogle(reply);
  const wiped: string[] = [];
  const logs: string[] = [];
  const deps = {
    projectId: PROJECT, serviceAccountJson: sa, verify: fb.verify, tokens: new AdminTokens(g.fetcher, m => logs.push(m)),
    fetcher: g.fetcher, wipePlayer: async (uid: string) => { wiped.push(uid); }, now: NOW, log: (m: string) => logs.push(m),
  };
  return { deps, g, wiped, logs, ticket: fb.ticket };
}

const google = (deleteReply: { status: number; body: unknown }) => (c: Call) => (c.url === GOOGLE_TOKEN_URL ? tokenOk : deleteReply);

test('4.3 POST /v1/account/delete: vé hợp lệ (đăng nhập đã lâu vẫn được) → xoá đúng uid trên Firebase rồi dọn PlayerDO → 200 { ok: true }', async () => {
  const s = await setup(google({ status: 200, body: {} }));
  const r = await deleteAccount(`Bearer ${await s.ticket('uid_khach_cu')}`, s.deps);
  assert.deepEqual(r, { status: 200, body: { ok: true } });
  assert.deepEqual(s.g.calls.map(c => c.url), [GOOGLE_TOKEN_URL, DELETE_URL]);
  assert.equal(JSON.parse(s.g.calls[1].body).localId, 'uid_khach_cu');
  assert.deepEqual(s.wiped, ['uid_khach_cu']);
  // Lần hai (vé cũ còn hạn, tài khoản đã mất): Firebase báo USER_NOT_FOUND → vẫn ok, token đã nhớ không xin lại.
  const s2 = { ...s.deps, fetcher: fakeGoogle(() => ({ status: 400, body: { error: { message: 'USER_NOT_FOUND' } } })).fetcher };
  assert.deepEqual(await deleteAccount(`Bearer ${await s.ticket('uid_khach_cu')}`, s2), { status: 200, body: { ok: true } });
});

test('4.3 POST /v1/account/delete: thiếu vé / vé sai / vé chạy thử "dev:" / vé ở chỗ khác header → 401, không gọi Google, không xoá gì', async () => {
  const s = await setup(google({ status: 200, body: {} }));
  for (const auth of [null, '', 'Bearer ', 'Bearer rac.rac.rac', 'Bearer dev:uid_abc', `Basic ${await s.ticket('u1')}`]) {
    assert.deepEqual(await deleteAccount(auth, s.deps), { status: 401, body: { ok: false, code: 'unauthorized' } }, String(auth));
  }
  assert.equal(s.g.calls.length, 0);
  assert.deepEqual(s.wiped, []);
});

test('4.3 POST /v1/account/delete: chưa đặt secret → 503 not_configured; secret sai dạng / khác dự án → 503; không gọi Google, không xoá gì', async () => {
  for (const secret of [null, '{"a":1}', 'rac']) {
    const s = await setup(google({ status: 200, body: {} }), secret);
    assert.deepEqual(await deleteAccount(`Bearer ${await s.ticket('u1')}`, s.deps), { status: 503, body: { ok: false, code: 'not_configured' } });
    assert.equal(s.g.calls.length, 0);
    assert.deepEqual(s.wiped, []);
  }
  const other = await setup(google({ status: 200, body: {} }), (await serviceAccountJson('k', 'du-an-khac')).json);
  assert.deepEqual(await deleteAccount(`Bearer ${await other.ticket('u1')}`, other.deps), { status: 503, body: { ok: false, code: 'not_configured' } });
  assert.equal(other.g.calls.length, 0);
});

test('4.3 POST /v1/account/delete: Firebase chưa xoá được thì KHÔNG dọn dữ liệu máy chủ (không thoát khoá ghép bằng lệnh xoá hỏng)', async () => {
  const cases: [ReturnType<typeof google> | ((c: Call) => 'network'), number, string][] = [
    [google({ status: 500, body: { error: { message: 'INTERNAL' } } }), 502, 'upstream'],
    [google({ status: 403, body: { error: { message: 'PERMISSION_DENIED' } } }), 503, 'not_configured'],
    [c => (c.url === GOOGLE_TOKEN_URL ? { status: 400, body: { error: 'invalid_grant' } } : { status: 200, body: {} }), 503, 'not_configured'],
    [() => 'network', 502, 'upstream'],
  ];
  for (const [reply, status, code] of cases) {
    const s = await setup(reply);
    const r = await deleteAccount(`Bearer ${await s.ticket('u_bi_khoa')}`, s.deps);
    assert.deepEqual(r, { status, body: { ok: false, code } }, code);
    assert.deepEqual(s.wiped, [], `${code}: không được dọn PlayerDO`);
    assert.ok(s.logs.every(l => !l.includes('ya29') && !l.includes('PRIVATE KEY')), 'log không có token / khoá');
  }
});

test('4.3 POST /v1/account/delete: Google từ chối access token đang nhớ (401) → 502, lần sau xin token mới', async () => {
  let deleteStatus = 401;
  const s = await setup(c => (c.url === GOOGLE_TOKEN_URL ? tokenOk : { status: deleteStatus, body: {} }));
  assert.deepEqual(await deleteAccount(`Bearer ${await s.ticket('u1')}`, s.deps), { status: 502, body: { ok: false, code: 'upstream' } });
  deleteStatus = 200;
  assert.deepEqual(await deleteAccount(`Bearer ${await s.ticket('u1')}`, s.deps), { status: 200, body: { ok: true } });
  assert.deepEqual(s.g.calls.map(c => c.url), [GOOGLE_TOKEN_URL, DELETE_URL, GOOGLE_TOKEN_URL, DELETE_URL]);
});
