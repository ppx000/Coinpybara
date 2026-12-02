// Gắn email sau khi xác minh (lỗi 4.10): tài khoản tạm + thư xác minh của Firebase, gắn vào tài khoản người chơi chỉ khi
// email đã xác minh và tài khoản tạm còn nguyên. "Firebase" là bản giả có trạng thái — không gọi mạng.
import { test } from 'node:test';
import assert from 'node:assert/strict';
import { AdminTokens, Fetcher, GOOGLE_TOKEN_URL } from '../src/game/firebaseAdmin';
import {
  EMAIL_PENDING_TTL_MS, EmailDeps, EmailPending, EmailStore, TEMP_UID_PREFIX, expireEmailLink, finishEmailLink,
  normalizeEmail, startEmailLink,
} from '../src/game/emailLink';

const PROJECT = 'coinpybara-a7d66';
const KEY = 'AIza-test';
const IT = 'https://identitytoolkit.googleapis.com/v1';
const NOW = 1_800_000_000_000;
const ME = 'guest_A';
const MY_TOKEN = `tok:${ME}`;

async function serviceAccountJson() {
  const pair = await crypto.subtle.generateKey(
    { name: 'RSASSA-PKCS1-v1_5', modulusLength: 2048, publicExponent: new Uint8Array([1, 0, 1]), hash: 'SHA-256' }, true, ['sign', 'verify']);
  const b64 = Buffer.from(await crypto.subtle.exportKey('pkcs8', pair.privateKey)).toString('base64');
  const pem = `-----BEGIN PRIVATE KEY-----\n${b64.match(/.{1,64}/g)!.join('\n')}\n-----END PRIVATE KEY-----\n`;
  return JSON.stringify({ type: 'service_account', project_id: PROJECT, private_key_id: 'k1', private_key: pem, client_email: `sa@${PROJECT}.iam.gserviceaccount.com` });
}
const SA = serviceAccountJson();

interface FUser {
  localId: string;
  email?: string;
  emailVerified: boolean;
  password?: string;
  createdAt: number;
  passwordUpdatedAt?: number;
  lastLoginAt?: number;
  providers: string[];
  disabled?: boolean;
}

/** Firebase Auth giả: tài khoản, thư xác minh đã gửi, các lệnh đã gọi; `fail` làm hỏng một lệnh (một lần). */
class FakeFirebase {
  users = new Map<string, FUser>();
  sent: { to: string; uid: string }[] = [];
  ops: string[] = [];
  bodies: Record<string, unknown>[] = [];
  clock = NOW;
  fail: Record<string, { status: number; message: string } | 'network'> = {};

  constructor() {
    this.users.set(ME, { localId: ME, emailVerified: false, createdAt: NOW - 86_400_000 * 30, providers: [] });
  }

  byEmail(email: string) {
    for (const u of this.users.values()) if (u.email === email) return u;
    return undefined;
  }

  /** Người nhận thư bấm link xác minh. */
  clickLink(email: string) {
    this.byEmail(email)!.emailVerified = true;
  }

  /** Chủ thật của email bấm Quên mật khẩu rồi đặt mật khẩu mới. */
  resetPassword(email: string) {
    const u = this.byEmail(email)!;
    u.password = 'owner-new-pass';
    u.passwordUpdatedAt = this.clock;
    u.emailVerified = true;
  }

  fetcher: Fetcher = async (url, init) => {
    const reply = (status: number, o: unknown) => ({ ok: status >= 200 && status < 300, status, text: async () => JSON.stringify(o) });
    const err = (message: string, status = 400) => reply(status, { error: { code: status, message } });
    if (url === GOOGLE_TOKEN_URL) return reply(200, { access_token: 'ya29.tok', expires_in: 3600 });
    const body = init.body ? JSON.parse(init.body) : {};

    let op: string;
    if (url.startsWith(`${IT}/projects/${PROJECT}/`)) {
      op = url.slice(`${IT}/projects/${PROJECT}/`.length);
      if (init.headers.authorization !== 'Bearer ya29.tok') return err('UNAUTHENTICATED', 401);
    } else if (url.startsWith(`${IT}/`) && url.endsWith(`?key=${KEY}`)) {
      op = url.slice(`${IT}/`.length, -`?key=${KEY}`.length);
    } else {
      throw new Error(`địa chỉ lạ: ${url}`);
    }
    this.ops.push(op);
    this.bodies.push(body);
    const f = this.fail[op];
    if (f) {
      delete this.fail[op];
      if (f === 'network') throw new Error('mất mạng');
      return err(f.message, f.status);
    }

    const info = (u: FUser) => ({
      localId: u.localId, email: u.email, emailVerified: u.emailVerified, disabled: u.disabled ?? false,
      createdAt: String(u.createdAt), ...(u.lastLoginAt != null ? { lastLoginAt: String(u.lastLoginAt) } : {}),
      ...(u.passwordUpdatedAt != null ? { passwordUpdatedAt: u.passwordUpdatedAt } : {}),
      providerUserInfo: u.providers.map(providerId => ({ providerId })),
    });
    switch (op) {
      case 'accounts:lookup': {
        const found = [...this.users.values()].filter(u =>
          (body.localId ?? []).includes(u.localId) || (u.email != null && (body.email ?? []).includes(u.email)));
        return reply(200, found.length ? { users: found.map(info) } : { kind: 'identitytoolkit#GetAccountInfoResponse' });
      }
      case 'accounts': {
        if (String(body.email).includes('..')) return err('INVALID_EMAIL');
        if (this.byEmail(body.email)) return err('EMAIL_EXISTS');
        if (this.users.has(body.localId)) return err('DUPLICATE_LOCAL_ID');
        this.users.set(body.localId, {
          localId: body.localId, email: body.email, password: body.password, emailVerified: false,
          createdAt: this.clock, passwordUpdatedAt: this.clock, providers: ['password'],
        });
        return reply(200, { localId: body.localId, email: body.email });
      }
      case 'accounts:update': {
        const u = this.users.get(body.localId);
        if (!u) return err('USER_NOT_FOUND');
        if (body.email != null) {
          const other = this.byEmail(body.email);
          if (other && other !== u) return err('EMAIL_EXISTS');
        }
        if (body.password != null && body.password.length < 6) return err('WEAK_PASSWORD : Password should be at least 6 characters');
        if (body.email != null) u.email = body.email;
        if (body.password != null) {
          u.password = body.password;
          u.passwordUpdatedAt = this.clock;
          if (!u.providers.includes('password')) u.providers.push('password');
        }
        if (body.emailVerified != null) u.emailVerified = body.emailVerified;
        return reply(200, { localId: u.localId });
      }
      case 'accounts:delete':
        if (!this.users.delete(body.localId)) return err('USER_NOT_FOUND');
        return reply(200, {});
      case 'accounts:signInWithPassword': {
        const u = this.byEmail(body.email);
        if (!u || u.password !== body.password) return err('INVALID_LOGIN_CREDENTIALS');
        u.lastLoginAt = this.clock;
        return reply(200, { idToken: `tok:${u.localId}`, localId: u.localId });
      }
      case 'accounts:sendOobCode': {
        assert.equal(body.requestType, 'VERIFY_EMAIL');
        const u = this.users.get(String(body.idToken).slice(4));
        if (!u || !u.email) return err('INVALID_ID_TOKEN');
        this.sent.push({ to: u.email, uid: u.localId });
        return reply(200, { email: u.email });
      }
      default:
        throw new Error(`lệnh lạ: ${op}`);
    }
  };
}

function memoryStore(): EmailStore & { value: EmailPending | null } {
  const s = {
    value: null as EmailPending | null,
    get: async () => s.value,
    put: async (p: EmailPending) => { s.value = { ...p }; },
    clear: async () => { s.value = null; },
  };
  return s;
}

let seq = 0;
async function setup() {
  const fb = new FakeFirebase();
  const store = memoryStore();
  const tokens = new AdminTokens(fb.fetcher);
  const logs: string[] = [];
  const saJson = await SA;
  const deps = (over: Partial<EmailDeps> = {}): EmailDeps => ({
    projectId: PROJECT, serviceAccountJson: saJson, apiKey: KEY, tokens, fetcher: fb.fetcher, store, now: fb.clock,
    random: n => (++seq).toString(16).padStart(n * 2, '0'), log: m => logs.push(m), ...over,
  });
  const start = (email: string, over: Partial<EmailDeps> = {}) => startEmailLink(ME, MY_TOKEN, { email }, deps(over));
  const finish = (email: string, password = 'Matkhau123', over: Partial<EmailDeps> = {}) => finishEmailLink(ME, { email, password }, deps(over));
  return { fb, store, deps, start, finish, logs, me: () => fb.users.get(ME)! };
}

test('4.10 bắt đầu: tạo tài khoản tạm mang email, Firebase gửi thư xác minh tới đúng email; tài khoản khách KHÔNG đổi gì', async () => {
  const { fb, store, start, me } = await setup();
  const r = await start('  Ban@Gmail.com ');
  assert.deepEqual(r, { status: 200, body: { ok: true, verified: false } });
  const temp = fb.byEmail('ban@gmail.com')!;
  assert.ok(temp.localId.startsWith(TEMP_UID_PREFIX));
  assert.notEqual(temp.localId, ME);
  assert.deepEqual(fb.sent, [{ to: 'ban@gmail.com', uid: temp.localId }]);
  assert.deepEqual(me(), { localId: ME, emailVerified: false, createdAt: NOW - 86_400_000 * 30, providers: [] }, 'khách chưa có email, chưa có mật khẩu');
  assert.equal(store.value?.email, 'ban@gmail.com');
  assert.equal(store.value?.tempUid, temp.localId);
  assert.ok(!fb.ops.includes('accounts:update'));
});

test('4.10 chưa bấm link → finish 409 unverified, không gắn; bấm link → finish xoá tài khoản tạm, gắn email đã xác minh + mật khẩu', async () => {
  const { fb, store, start, finish, me } = await setup();
  await start('ban@gmail.com');
  const tempUid = store.value!.tempUid!;
  assert.deepEqual(await finish('ban@gmail.com'), { status: 409, body: { ok: false, code: 'unverified' } });
  assert.equal(me().email, undefined);
  assert.ok(fb.users.has(tempUid));

  fb.clickLink('ban@gmail.com');
  assert.deepEqual(await finish('ban@gmail.com', 'Matkhau123'), { status: 200, body: { ok: true } });
  assert.ok(!fb.users.has(tempUid), 'tài khoản tạm đã xoá');
  assert.equal(me().email, 'ban@gmail.com');
  assert.equal(me().emailVerified, true);
  assert.equal(me().password, 'Matkhau123');
  assert.deepEqual(me().providers, ['password']);
  assert.equal(store.value, null);
  // App mất mạng trước khi kịp đăng nhập lại, bấm THỬ LẠI: vẫn ok, không đổi gì thêm.
  const before = fb.ops.length;
  assert.deepEqual(await finish('ban@gmail.com', 'Matkhau123'), { status: 200, body: { ok: true } });
  assert.deepEqual(fb.ops.slice(before), ['accounts:lookup']);
});

test('4.10 email đã thuộc tài khoản khác → 409 taken, không tạo, không gửi thư', async () => {
  const { fb, start } = await setup();
  fb.users.set('other', { localId: 'other', email: 'chu@gmail.com', emailVerified: false, createdAt: NOW - 5000, providers: ['password'] });
  assert.deepEqual(await start('chu@gmail.com'), { status: 409, body: { ok: false, code: 'taken' } });
  assert.deepEqual(fb.ops, ['accounts:lookup']);
  assert.equal(fb.sent.length, 0);
});

test('4.10 chủ thật của email chiếm tài khoản tạm (Quên mật khẩu / Google) → 409 taken, tài khoản đó KHÔNG bị xoá, khách không có email', async () => {
  for (const how of ['reset', 'google'] as const) {
    const { fb, store, start, finish, me } = await setup();
    await start('nham@gmail.com');
    const tempUid = store.value!.tempUid!;
    fb.clock += 10 * 60_000;
    if (how === 'reset') fb.resetPassword('nham@gmail.com');
    else { fb.users.get(tempUid)!.providers.push('google.com'); fb.users.get(tempUid)!.emailVerified = true; }
    assert.deepEqual(await finish('nham@gmail.com', 'Matkhau123', { now: fb.clock }), { status: 409, body: { ok: false, code: 'taken' } }, how);
    assert.ok(fb.users.has(tempUid), `${how}: giờ là tài khoản của chủ email — giữ nguyên`);
    assert.equal(me().email, undefined);
    assert.equal(store.value, null);
    assert.ok(!fb.ops.includes('accounts:delete'));
  }
});

test('4.10 gửi lại thư (bắt đầu lại cùng email): dùng lại tài khoản tạm, tính lại hạn chờ; đã bấm link thì verified, không gửi', async () => {
  const { fb, store, start } = await setup();
  await start('ban@gmail.com');
  const tempUid = store.value!.tempUid!;
  fb.clock += 5 * 60_000;
  assert.deepEqual(await start('ban@gmail.com', { now: fb.clock }), { status: 200, body: { ok: true, verified: false } });
  assert.equal(fb.ops.filter(o => o === 'accounts').length, 1, 'không tạo tài khoản tạm thứ hai');
  assert.deepEqual(fb.sent.map(s => s.uid), [tempUid, tempUid]);
  assert.equal(store.value!.startedAt, fb.clock);

  fb.clickLink('ban@gmail.com');
  assert.deepEqual(await start('ban@gmail.com', { now: fb.clock }), { status: 200, body: { ok: true, verified: true } });
  assert.equal(fb.sent.length, 2, 'đã xác minh thì không gửi nữa');
});

test('4.10 đổi sang email khác giữa chừng → bỏ tài khoản tạm cũ (còn nguyên), gắn được email mới', async () => {
  const { fb, store, start, finish, me } = await setup();
  await start('sai@gmail.com');
  const old = store.value!.tempUid!;
  await start('dung@gmail.com');
  assert.ok(!fb.users.has(old));
  assert.equal(fb.byEmail('sai@gmail.com'), undefined);
  fb.clickLink('dung@gmail.com');
  assert.equal((await finish('dung@gmail.com')).status, 200);
  assert.equal(me().email, 'dung@gmail.com');
});

test('4.10 tài khoản tạm của người khác: quá hạn chờ (còn nguyên) → xoá khi mình bắt đầu; chưa quá hạn → taken', async () => {
  const { fb, start } = await setup();
  fb.users.set(`${TEMP_UID_PREFIX}xyz`, { localId: `${TEMP_UID_PREFIX}xyz`, email: 'ban@gmail.com', password: 'r', emailVerified: false,
    createdAt: NOW - EMAIL_PENDING_TTL_MS + 60_000, passwordUpdatedAt: NOW - EMAIL_PENDING_TTL_MS + 60_000, providers: ['password'] });
  assert.equal((await start('ban@gmail.com')).status, 409);
  fb.clock += 60_000;
  assert.deepEqual(await start('ban@gmail.com', { now: fb.clock }), { status: 200, body: { ok: true, verified: false } });
  assert.ok(!fb.users.has(`${TEMP_UID_PREFIX}xyz`));
  assert.ok(fb.byEmail('ban@gmail.com')!.localId.startsWith(TEMP_UID_PREFIX));
});

test('4.10 hết hạn: finish quá hạn chờ → expired + xoá tài khoản tạm; hẹn giờ chưa tới hạn → trả giờ hẹn, tới hạn → xoá tạm còn nguyên', async () => {
  {
    const { fb, store, start, finish } = await setup();
    await start('ban@gmail.com');
    fb.clickLink('ban@gmail.com');
    fb.clock += EMAIL_PENDING_TTL_MS;
    assert.deepEqual(await finish('ban@gmail.com', 'Matkhau123', { now: fb.clock }), { status: 409, body: { ok: false, code: 'expired' } });
    assert.equal(fb.byEmail('ban@gmail.com'), undefined);
    assert.equal(store.value, null);
  }
  {
    const { fb, store, start, deps } = await setup();
    await start('ban@gmail.com');
    const tempUid = store.value!.tempUid!;
    assert.equal(await expireEmailLink(deps({ now: NOW + 1000 })), NOW + EMAIL_PENDING_TTL_MS, 'chưa tới hạn → hẹn lại');
    assert.ok(fb.users.has(tempUid));
    assert.equal(await expireEmailLink(deps({ now: NOW + EMAIL_PENDING_TTL_MS })), null);
    assert.ok(!fb.users.has(tempUid));
    assert.equal(store.value, null);
  }
  {
    const { fb, store, start, deps } = await setup();
    await start('nham@gmail.com');
    const tempUid = store.value!.tempUid!;
    fb.clock += 60 * 60_000;
    fb.resetPassword('nham@gmail.com');
    assert.equal(await expireEmailLink(deps({ now: NOW + EMAIL_PENDING_TTL_MS })), null);
    assert.ok(fb.users.has(tempUid), 'đã bị chủ email chiếm → không xoá');
  }
  {
    const { fb, store, start, deps } = await setup();
    await start('ban@gmail.com');
    const tempUid = store.value!.tempUid!;
    assert.equal(await expireEmailLink(deps({ now: NOW + 5 }), true), null, 'xoá tài khoản người chơi → dọn ngay');
    assert.ok(!fb.users.has(tempUid));
    fb.fail['accounts:lookup'] = { status: 503, message: 'UNAVAILABLE' };
    await start('lan2@gmail.com');   // lookup hỏng một lần ở lệnh này → 502, không sao
    await start('lan2@gmail.com');
    fb.fail['accounts:lookup'] = { status: 503, message: 'UNAVAILABLE' };
    await assert.rejects(expireEmailLink(deps({ now: NOW + EMAIL_PENDING_TTL_MS * 2 })), 'Google lỗi tạm → ném để hẹn giờ tự chạy lại');
    assert.ok(store.value != null);
  }
});

test('4.10 finish hỏng giữa chừng (Google lỗi sau khi xoá tài khoản tạm) → lần sau làm tiếp, không bắt bấm link lại; email bị lấy mất → taken', async () => {
  {
    const { fb, store, start, finish, me } = await setup();
    await start('ban@gmail.com');
    fb.clickLink('ban@gmail.com');
    fb.fail['accounts:update'] = { status: 500, message: 'INTERNAL' };
    assert.deepEqual(await finish('ban@gmail.com'), { status: 502, body: { ok: false, code: 'upstream' } });
    assert.equal(fb.byEmail('ban@gmail.com'), undefined, 'tài khoản tạm đã xoá');
    assert.equal(store.value!.verified, true);
    assert.deepEqual(await start('ban@gmail.com'), { status: 200, body: { ok: true, verified: true } }, 'mở lại hộp: không gửi thư nữa');
    assert.deepEqual(await finish('ban@gmail.com'), { status: 200, body: { ok: true } });
    assert.equal(me().email, 'ban@gmail.com');
    assert.equal(me().emailVerified, true);
  }
  {
    const { fb, store, start, finish, me } = await setup();
    await start('ban@gmail.com');
    fb.clickLink('ban@gmail.com');
    fb.fail['accounts:update'] = 'network';
    assert.equal((await finish('ban@gmail.com')).status, 502);
    fb.users.set('nhanh', { localId: 'nhanh', email: 'ban@gmail.com', emailVerified: false, createdAt: NOW, providers: ['password'] });
    assert.deepEqual(await finish('ban@gmail.com'), { status: 409, body: { ok: false, code: 'taken' } });
    assert.equal(me().email, undefined);
    assert.equal(store.value, null);
  }
});

test('4.10 tài khoản bản cũ đã lỡ gắn chính email này (chưa xác minh) → thư gửi cho chính tài khoản đó; xác minh xong thì đặt mật khẩu', async () => {
  const { fb, store, start, finish, me } = await setup();
  Object.assign(me(), { email: 'cu@gmail.com', password: 'cu-pass', passwordUpdatedAt: NOW - 1000, providers: ['password'] });
  assert.deepEqual(await start('cu@gmail.com'), { status: 200, body: { ok: true, verified: false } });
  assert.deepEqual(fb.sent, [{ to: 'cu@gmail.com', uid: ME }], 'gửi bằng vé của chính người chơi');
  assert.equal(store.value!.self, true);
  assert.ok(!fb.ops.includes('accounts'), 'không tạo tài khoản tạm');
  assert.deepEqual(await finish('cu@gmail.com', 'Moi12345'), { status: 409, body: { ok: false, code: 'unverified' } });
  fb.clickLink('cu@gmail.com');
  assert.deepEqual(await finish('cu@gmail.com', 'Moi12345'), { status: 200, body: { ok: true } });
  assert.equal(me().password, 'Moi12345');
  assert.equal(me().emailVerified, true);
  assert.equal(store.value, null);
});

test('4.10 tài khoản bản cũ gắn email chưa xác minh, giờ gắn email KHÁC → email mới (đã xác minh) ghi đè email cũ', async () => {
  const { fb, start, finish, me } = await setup();
  Object.assign(me(), { email: 'go-nham@gmail.com', password: 'cu-pass', passwordUpdatedAt: NOW - 1000, providers: ['password'] });
  await start('dung@gmail.com');
  fb.clickLink('dung@gmail.com');
  assert.equal((await finish('dung@gmail.com', 'Moi12345')).status, 200);
  assert.equal(me().email, 'dung@gmail.com');
  assert.equal(me().emailVerified, true);
  assert.equal(fb.byEmail('go-nham@gmail.com'), undefined);
});

test('4.10 dữ liệu sai / thiếu cấu hình / Firebase chặn gửi dồn', async () => {
  const { fb, start, finish, deps, logs } = await setup();
  for (const bad of ['', 'abc', 'a@b', 'a b@c.d', `${'x'.repeat(250)}@gmail.com`]) {
    assert.deepEqual(await start(bad), { status: 400, body: { ok: false, code: 'invalid_email' } }, bad);
  }
  assert.deepEqual(await startEmailLink(ME, MY_TOKEN, null, deps()), { status: 400, body: { ok: false, code: 'invalid_email' } });
  assert.deepEqual(await finish('ban@gmail.com', '12345'), { status: 400, body: { ok: false, code: 'weak_password' } });
  assert.deepEqual(await finishEmailLink(ME, { email: 'ban@gmail.com' }, deps()), { status: 400, body: { ok: false, code: 'weak_password' } });
  assert.deepEqual(await finish('ban@gmail.com', 'Matkhau123'), { status: 409, body: { ok: false, code: 'expired' } }, 'chưa bắt đầu');
  assert.equal(fb.ops.filter(o => o !== 'accounts:lookup').length, 0);

  assert.deepEqual(await start('ban@gmail.com', { serviceAccountJson: undefined }), { status: 503, body: { ok: false, code: 'not_configured' } });
  assert.deepEqual(await start('ban@gmail.com', { apiKey: undefined }), { status: 503, body: { ok: false, code: 'not_configured' } });
  assert.ok(logs.some(l => l.includes('FIREBASE_WEB_API_KEY')));

  fb.fail['accounts:sendOobCode'] = { status: 400, message: 'TOO_MANY_ATTEMPTS_TRY_LATER' };
  assert.deepEqual(await start('ban@gmail.com'), { status: 429, body: { ok: false, code: 'too_many' } });
  fb.fail['accounts:lookup'] = { status: 403, message: 'PERMISSION_DENIED' };
  assert.deepEqual(await start('ban@gmail.com'), { status: 503, body: { ok: false, code: 'not_configured' } });
  assert.ok(!logs.join('\n').includes('Matkhau123') && !logs.join('\n').includes('ya29'), 'log không có mật khẩu / access token');
});

test('4.10 chuẩn hoá email', () => {
  assert.equal(normalizeEmail(' A.B@Gmail.COM '), 'a.b@gmail.com');
  assert.equal(normalizeEmail('a@b.c\n'), 'a@b.c');
  assert.equal(normalizeEmail('a@b\u0000.c'), null);
  assert.equal(normalizeEmail(42), null);
});

test('rà 02/12 #30: hạn chờ 30 phút tính từ lần gửi thư GẦN NHẤT — người khác không xoá được lượt chờ vừa gửi lại thư', async () => {
  assert.equal(EMAIL_PENDING_TTL_MS, 30 * 60_000);
  const a = await setup();
  await a.start('x@gmail.com');
  const tempUid = a.store.value!.tempUid!;
  a.fb.clock += 25 * 60_000;
  await a.start('x@gmail.com', { now: a.fb.clock });   // A gửi lại thư lúc 25 phút
  // B (người khác, cùng "Firebase") gõ đúng email đó lúc 40 phút: tính từ lúc tạo thì đã quá 30 phút, từ lần gửi lại thì chưa.
  a.fb.clock += 15 * 60_000;
  const b = await startEmailLink('guest_B', 'tok:guest_B', { email: 'x@gmail.com' }, a.deps({ now: a.fb.clock, store: memoryStore() }));
  assert.deepEqual(b, { status: 409, body: { ok: false, code: 'taken' } });
  assert.ok(a.fb.users.has(tempUid), 'tài khoản tạm của A còn nguyên');
  // Qua 30 phút từ lần gửi lại → B lấy được.
  a.fb.clock += 16 * 60_000;
  const b2 = await startEmailLink('guest_B', 'tok:guest_B', { email: 'x@gmail.com' }, a.deps({ now: a.fb.clock, store: memoryStore() }));
  assert.equal(b2.status, 200);
  assert.ok(!a.fb.users.has(tempUid));
});

test('rà 02/12 #28: Firebase báo INVALID_EMAIL (email lọt kiểm tra dạng) → 400 invalid_email, không phải upstream', async () => {
  const { start } = await setup();
  assert.deepEqual(await start('an@gmail..com'), { status: 400, body: { ok: false, code: 'invalid_email' } });
});

test('rà 02/12 #29: xoá tài khoản tạm hỏng → chưa ghi verified; chủ email chiếm tài khoản tạm trong lúc đó → lần thử lại báo taken, KHÔNG xoá', async () => {
  const { fb, store, start, finish, me } = await setup();
  await start('ban@gmail.com');
  const tempUid = store.value!.tempUid!;
  fb.clickLink('ban@gmail.com');
  fb.fail['accounts:delete'] = { status: 500, message: 'INTERNAL' };
  assert.equal((await finish('ban@gmail.com')).status, 502);
  assert.ok(fb.users.has(tempUid));
  assert.ok(!store.value!.verified, 'xoá chưa xong thì chưa ghi verified');
  fb.clock += 5 * 60_000;   // quá khoảng lệch cho phép của "còn nguyên"
  fb.resetPassword('ban@gmail.com');   // chủ thật của email chiếm tài khoản tạm
  assert.deepEqual(await finish('ban@gmail.com', 'Matkhau123', { now: fb.clock }), { status: 409, body: { ok: false, code: 'taken' } });
  assert.ok(fb.users.has(tempUid), 'giờ là tài khoản của chủ email — không xoá');
  assert.equal(me().email, undefined);
});

test('rà 02/12 #29: lượt chờ bản cũ đã ghi verified mà tài khoản tạm vẫn còn (xoá hỏng) → vẫn kiểm còn nguyên trước khi xoá', async () => {
  const { fb, store, start, finish } = await setup();
  await start('ban@gmail.com');
  const tempUid = store.value!.tempUid!;
  fb.clickLink('ban@gmail.com');
  store.value = { ...store.value!, verified: true };   // như bản cũ: ghi verified rồi mới xoá, xoá hỏng
  fb.clock += 5 * 60_000;   // quá khoảng lệch cho phép của "còn nguyên"
  fb.resetPassword('ban@gmail.com');
  assert.deepEqual(await finish('ban@gmail.com', 'Matkhau123', { now: fb.clock }), { status: 409, body: { ok: false, code: 'taken' } });
  assert.ok(fb.users.has(tempUid));
});
