// Hộp thư trên máy chủ (Đợt 4): thêm thư / đầy 100, validateMail, bốn lệnh thư (executeMailCommand), nối StateService (ghi nguyên tử hai khoá,
// số khoá đọc), quà chào mừng ở init, /linked một lần, giftProvider.
import { test } from 'node:test';
import assert from 'node:assert/strict';
import { CommandContext } from '../src/game/economy/commands';
import {
  GIFT_NGOC, GIFT_PROVIDERS, MAIL_MAX, MAIL_SENDER, MailBox, MailEntry, addMail, emptyMail, executeMailCommand, giftEntry, giftProvider,
  grantGift, newMailId, validateMail,
} from '../src/game/economy/mail';
import { MONEY_MAX, State, validateState } from '../src/game/economy/state';
import { DELETED_KEY, MAIL_KEY, STATE_KEY, StateService } from '../src/game/economy/stateService';
import { FakeKv, config, ctxAt, rid, stateWith } from './ecoHelpers';
import { T0, seededRand } from './helpers';

const ctx: CommandContext = ctxAt(T0);
const ID = (n: number) => n.toString(16).padStart(32, '0');

/** Thư thường (không quà). */
const note = (n: number, over: Partial<MailEntry> = {}): MailEntry => ({
  id: ID(n), kind: 'welcome_gift', subject: 'Thư', sender: MAIL_SENDER, date: '2026-12-03', paragraphs: ['Chào'], ngoc: 0,
  provider: 'Google', read: false, claimed: false, popupShown: false, at: T0, ...over,
});
/** Thư có quà. */
const gift = (n: number, over: Partial<MailEntry> = {}): MailEntry => note(n, { ngoc: GIFT_NGOC, ...over });
const box = (...items: MailEntry[]): MailBox => ({ items });

function runMail(s: State | null, b: MailBox, op: string, args: Record<string, unknown>, reqId = rid()) {
  return executeMailCommand(s, b, op, args, reqId, ctx);
}
function ok(e: ReturnType<typeof runMail>) {
  assert.equal(e.reply.ok, true, JSON.stringify(e.reply));
  return e.reply as Extract<typeof e.reply, { ok: true }>;
}
function err(e: ReturnType<typeof runMail>): string {
  assert.equal(e.reply.ok, false, JSON.stringify(e.reply));
  assert.equal(e.next, null, 'lệnh lỗi không được ghi');
  return `${(e.reply as { code: string }).code}${(e.reply as { reason?: string }).reason ? ':' + (e.reply as { reason?: string }).reason : ''}`;
}

// ============================================================
//  giftProvider + thư quà
// ============================================================

test('giftProvider: Google > Facebook > Apple > Email; không gì (khách) → null', () => {
  assert.equal(giftProvider([]), null);
  assert.equal(giftProvider(['google.com']), 'Google');
  assert.equal(giftProvider(['email', 'facebook.com']), 'Facebook');
  assert.equal(giftProvider(['email', 'apple.com', 'facebook.com', 'google.com']), 'Google');
  assert.equal(giftProvider(['apple.com', 'email']), 'Apple');
  assert.equal(giftProvider(['email']), 'Email');
  assert.equal(giftProvider(['password']), 'Email');
  assert.equal(giftProvider(['phone', 'anonymous']), null);
  for (const p of GIFT_PROVIDERS) assert.ok(['Google', 'Facebook', 'Apple', 'Email'].includes(p));
});

test('chữ thư: chép nguyên văn LocalMailService.AddGift (chào mừng / liên kết, chèn tên cách đăng nhập), 300 Ngọc, ngày giờ Việt Nam', () => {
  const w = giftEntry('welcome_gift', 'Google', T0, ID(1), config);
  assert.equal(w.subject, 'Quà chào mừng');
  assert.equal(w.sender, 'Nhóm Coinpybara');
  assert.deepEqual(w.paragraphs, [
    'Chào mừng bạn tới Coinpybara! Tài khoản của bạn đã gắn với Google, nên đổi máy hay cài lại game, chỉ cần đăng nhập bằng Google là vào lại đúng tài khoản này.',
    'Nhóm gửi bạn 300 Ngọc làm quà khởi đầu. Chúc bạn đấu giá thật vui!',
  ]);
  const l = giftEntry('link_gift', 'Facebook', T0, ID(2), config);
  assert.equal(l.subject, 'Quà liên kết tài khoản');
  assert.deepEqual(l.paragraphs, [
    'Cảm ơn bạn đã liên kết tài khoản với Facebook. Từ giờ Quýt, Ngọc và vật phẩm của bạn được giữ an toàn: đổi máy hay cài lại game, chỉ cần đăng nhập bằng Facebook là vào lại đúng tài khoản này.',
    'Nhóm gửi bạn 300 Ngọc làm quà. Chúc bạn đấu giá thật vui!',
  ]);
  assert.equal(w.ngoc, 300);
  assert.equal(w.provider, 'Google');
  assert.equal(l.provider, 'Facebook');
  // T0 = 2027-01-15 08:00 UTC → 15:00 giờ Việt Nam cùng ngày; kiểm bằng mốc sát nửa đêm.
  assert.equal(giftEntry('link_gift', 'Email', Date.UTC(2026, 11, 3, 17, 30), ID(3), config).date, '2026-12-04');
  assert.equal(validateMail(box(w, l)), null);
});

test('newMailId: 32 ký tự hex từ rng, không trùng thư đang có', () => {
  const rng = seededRand(5);
  const a = newMailId(rng, emptyMail());
  assert.match(a, /^[0-9a-f]{32}$/);
  // rng cố định → lần đầu trùng id đang có thì phải sinh tiếp.
  let calls = 0;
  const stuck = () => (calls++ < 32 ? 0 : 0.5);
  const id = newMailId(stuck, box(note(0)));   // 32 số 0 trùng ID(0) → thử lại ra '88…8'
  assert.equal(id, '8'.repeat(32));
});

// ============================================================
//  addMail — đầy 100
// ============================================================

test('addMail: thêm vào đầu; đầy 100 thì bỏ thư CŨ NHẤT xoá được (không quà / đã nhận); toàn quà chưa nhận → không thêm', () => {
  let b = emptyMail();
  for (let i = 0; i < MAIL_MAX; i++) b = addMail(b, note(i + 1))!;
  assert.equal(b.items.length, MAIL_MAX);
  assert.equal(b.items[0].id, ID(MAIL_MAX), 'mới nhất ở đầu');
  assert.equal(b.items[MAIL_MAX - 1].id, ID(1));

  // Đầy: thư cũ nhất (id 1) bị bỏ.
  const more = addMail(b, note(500))!;
  assert.equal(more.items.length, MAIL_MAX);
  assert.equal(more.items[0].id, ID(500));
  assert.ok(!more.items.some(m => m.id === ID(1)));
  assert.equal(validateMail(more), null);

  // Thư cũ nhất còn quà chưa nhận → bỏ thư xoá được cũ nhất KẾ TIẾP (id 2); thư quà giữ nguyên.
  const withGift: MailBox = { items: [...b.items.slice(0, MAIL_MAX - 1), gift(1)] };
  const r2 = addMail(withGift, note(501))!;
  assert.ok(r2.items.some(m => m.id === ID(1)), 'quà chưa nhận không bị bỏ');
  assert.ok(!r2.items.some(m => m.id === ID(2)));
  // Quà đã nhận thì bỏ được.
  const claimedOld: MailBox = { items: [...b.items.slice(0, MAIL_MAX - 1), gift(1, { claimed: true, read: true })] };
  assert.ok(!addMail(claimedOld, note(502))!.items.some(m => m.id === ID(1)));

  // Toàn quà chưa nhận: không thêm.
  const full: MailBox = { items: Array.from({ length: MAIL_MAX }, (_, i) => gift(i + 1)) };
  assert.equal(addMail(full, note(900)), null);
});

test('grantGift: một lần theo giftGiven; hộp đầy toàn quà → không thêm, KHÔNG bật giftGiven (ghi log)', () => {
  const s = stateWith();
  const g = grantGift(s, emptyMail(), 'welcome_gift', 'Google', T0, seededRand(1), config);
  assert.equal(g.given, true);
  assert.equal(g.state.giftGiven, true);
  assert.equal(g.mail.items.length, 1);
  assert.equal(g.mail.items[0].kind, 'welcome_gift');
  const again = grantGift(g.state, g.mail, 'link_gift', 'Google', T0, seededRand(2), config);
  assert.equal(again.given, false);
  assert.equal(again.state, g.state);
  assert.equal(again.mail, g.mail);

  const full: MailBox = { items: Array.from({ length: MAIL_MAX }, (_, i) => gift(i + 1)) };
  const warn = console.warn;
  const logs: string[] = [];
  console.warn = (m: string) => { logs.push(m); };
  try {
    const f = grantGift(s, full, 'link_gift', 'Email', T0, seededRand(3), config);
    assert.equal(f.given, false);
    assert.equal(f.state.giftGiven, false);
    assert.equal(f.mail, full);
  } finally { console.warn = warn; }
  assert.equal(logs.length, 1);
});

// ============================================================
//  validateMail
// ============================================================

test('validateMail: dạng đúng qua; mọi trường sai dạng bị bắt', () => {
  assert.equal(validateMail(emptyMail()), null);
  assert.equal(validateMail(box(note(1), gift(2, { claimed: true, read: true }))), null);
  const bad = (over: Record<string, unknown>) => validateMail(box({ ...note(1), ...over } as MailEntry));
  assert.notEqual(validateMail(null), null);
  assert.notEqual(validateMail({}), null);
  assert.notEqual(validateMail({ items: 'x' }), null);
  assert.notEqual(validateMail({ items: Array.from({ length: MAIL_MAX + 1 }, (_, i) => note(i + 1)) }), null, 'quá 100 thư');
  assert.notEqual(validateMail(box(note(1), note(1))), null, 'trùng id');
  assert.notEqual(bad({ id: 'abc' }), null);
  assert.notEqual(bad({ id: 'G'.repeat(32) }), null);
  assert.notEqual(bad({ kind: 'spam' }), null);
  assert.notEqual(bad({ subject: '' }), null);
  assert.notEqual(bad({ sender: 5 }), null);
  assert.notEqual(bad({ date: '3/12/2026' }), null);
  assert.notEqual(bad({ paragraphs: [] }), null);
  assert.notEqual(bad({ paragraphs: [1] }), null);
  assert.notEqual(bad({ ngoc: -1 }), null);
  assert.notEqual(bad({ ngoc: 1.5 }), null);
  assert.notEqual(bad({ ngoc: MONEY_MAX + 1 }), null);
  assert.notEqual(bad({ provider: 'Guest' }), null);
  assert.notEqual(bad({ read: 'yes' }), null);
  assert.notEqual(bad({ claimed: true, ngoc: 0, read: true }), null, 'đã nhận mà không có quà');
  assert.notEqual(bad({ claimed: true, ngoc: 300, read: false }), null, 'đã nhận mà chưa đọc');
  assert.notEqual(bad({ at: -5 }), null);
});

// ============================================================
//  Bốn lệnh thư (hàm thuần)
// ============================================================

test('mailRead: đánh dấu đã đọc, rev + 1; đã đọc rồi → không đổi gì, không ghi; id lạ → invalid mailId', () => {
  const s = stateWith();
  const b = box(note(1), note(2));
  const e = runMail(s, b, 'mailRead', { id: ID(2) });
  const r = ok(e);
  assert.equal(r.rev, s.rev + 1);
  assert.equal(r.mail![1].read, true);
  assert.equal(r.mail![0].read, false);
  assert.equal(e.next!.state.rev, s.rev + 1);
  assert.equal(e.next!.state.idem.at(-1)!.op, 'mailRead');
  assert.equal(validateMail(e.next!.mail), null);
  // Đã đọc: không đổi.
  const e2 = runMail(e.next!.state, e.next!.mail, 'mailRead', { id: ID(2) });
  assert.equal(ok(e2).rev, s.rev + 1);
  assert.equal(e2.next, null);
  // Id lạ / sai kiểu.
  assert.equal(err(runMail(s, b, 'mailRead', { id: ID(9) })), 'invalid:mailId');
  assert.equal(err(runMail(s, b, 'mailRead', {})), 'invalid:mailId');
  assert.equal(err(runMail(s, b, 'mailRead', { id: 5 })), 'invalid:mailId');
});

test('mailClaim: cộng Ngọc, claimed + read, result { ngoc }; đã nhận → alreadyClaimed; không quà → invalid noGift', () => {
  const s = stateWith({ ngoc: 10 });
  const b = box(gift(1), note(2));
  const e = runMail(s, b, 'mailClaim', { id: ID(1) });
  const r = ok(e);
  assert.deepEqual(r.result, { ngoc: 300 });
  assert.equal(r.state.ngoc, 310);
  assert.equal(r.mail![0].claimed, true);
  assert.equal(r.mail![0].read, true);
  assert.equal(validateState(e.next!.state, config), null);
  // Lại: đã nhận.
  assert.equal(err(runMail(e.next!.state, e.next!.mail, 'mailClaim', { id: ID(1) })), 'alreadyClaimed');
  // Không có quà.
  assert.equal(err(runMail(s, b, 'mailClaim', { id: ID(2) })), 'invalid:noGift');
  assert.equal(err(runMail(s, b, 'mailClaim', { id: ID(7) })), 'invalid:mailId');
});

test('mailClaim: Ngọc sẽ vượt MONEY_MAX → limit, không ghi gì', () => {
  const s = stateWith({ ngoc: MONEY_MAX - 100 });
  assert.equal(err(runMail(s, box(gift(1)), 'mailClaim', { id: ID(1) })), 'limit');
  // Vừa đủ trần thì nhận được.
  const edge = stateWith({ ngoc: MONEY_MAX - GIFT_NGOC });
  assert.equal(ok(runMail(edge, box(gift(1)), 'mailClaim', { id: ID(1) })).state.ngoc, MONEY_MAX);
});

test('mailDelete: xoá thư không quà / quà đã nhận; còn quà chưa nhận → locked unclaimedGift', () => {
  const s = stateWith();
  const b = box(gift(1), note(2), gift(3, { claimed: true, read: true }));
  assert.equal(err(runMail(s, b, 'mailDelete', { id: ID(1) })), 'locked:unclaimedGift');
  const e = runMail(s, b, 'mailDelete', { id: ID(2) });
  assert.deepEqual(ok(e).mail!.map(m => m.id), [ID(1), ID(3)]);
  const e2 = runMail(e.next!.state, e.next!.mail, 'mailDelete', { id: ID(3) });
  assert.deepEqual(ok(e2).mail!.map(m => m.id), [ID(1)]);
  assert.equal(err(runMail(s, b, 'mailDelete', { id: ID(8) })), 'invalid:mailId');
});

test('mailPopupShown: đánh dấu đã hiện pop-up; làm lại → không đổi, không ghi', () => {
  const s = stateWith();
  const e = runMail(s, box(gift(1)), 'mailPopupShown', { id: ID(1) });
  assert.equal(ok(e).mail![0].popupShown, true);
  const e2 = runMail(e.next!.state, e.next!.mail, 'mailPopupShown', { id: ID(1) });
  ok(e2);
  assert.equal(e2.next, null);
  assert.equal(err(runMail(s, box(), 'mailPopupShown', { id: ID(1) })), 'invalid:mailId');
});

test('reqId trùng: cùng lệnh → kết quả cũ + thư HIỆN TẠI, không làm lại, không ghi; khác lệnh → invalid; thiếu state → noState; reqId sai dạng', () => {
  const s = stateWith();
  const b = box(gift(1));
  const id = rid();
  const first = runMail(s, b, 'mailClaim', { id: ID(1) }, id);
  const r1 = ok(first);
  // Gửi lại cùng reqId với state mới: không cộng lần hai; trả thư hiện tại (đưa vào là hộp đã nhận).
  const again = runMail(first.next!.state, first.next!.mail, 'mailClaim', { id: ID(1) }, id);
  const r2 = ok(again);
  assert.equal(again.next, null);
  assert.equal(r2.rev, r1.rev);
  assert.deepEqual(r2.result, { ngoc: 300 });
  assert.equal(r2.state.ngoc, 300, 'không cộng thêm');
  assert.equal(r2.mail![0].claimed, true);
  // Danh sách thư không nằm trong idem.
  assert.ok(!('mail' in first.next!.state.idem.at(-1)!));
  assert.equal(err(runMail(first.next!.state, first.next!.mail, 'mailRead', { id: ID(1) }, id)), 'invalid:reqIdReused');
  assert.equal(err(runMail(null, b, 'mailRead', { id: ID(1) })), 'noState');
  assert.equal(err(runMail(s, b, 'mailRead', { id: ID(1) }, 'ngắn')), 'invalid:reqId');
  assert.equal(err(runMail(s, b, 'seen', {})), 'unknownOp');
});

test('idem giữ tối đa 32 lệnh gần nhất khi chạy lệnh thư', () => {
  let s = stateWith();
  let b: MailBox = { items: Array.from({ length: 40 }, (_, i) => note(i + 1)) };
  for (let i = 0; i < 40; i++) {
    const e = runMail(s, b, 'mailRead', { id: ID(i + 1) });
    ok(e);
    s = e.next!.state; b = e.next!.mail;
  }
  assert.equal(s.idem.length, 32);
  assert.equal(s.rev, stateWith().rev + 40);
});

// ============================================================
//  StateService: ghi nguyên tử hai khoá, số khoá đọc
// ============================================================

async function service(provider: 'Google' | 'Facebook' | 'Apple' | 'Email' | null = null, kv = new FakeKv()) {
  const svc = new StateService(kv, seededRand(7), config);
  await svc.initState(T0, provider);
  return { kv, svc };
}
const cmd = (svc: StateService, op: string, args: Record<string, unknown>, reqId = rid(), now = T0) => svc.command(op, args, reqId, now, 'u1');

test('quà chào mừng: tài khoản Google → init có đúng 1 thư + giftGiven, MỘT put hai khoá; khách không có thư; init lần 2 không thêm', async () => {
  const kv = new FakeKv();
  const svc = new StateService(kv, seededRand(7), config);
  const r = await svc.initState(T0, 'Google');
  assert.equal(r.ok && r.created, true);
  assert.equal(kv.puts, 1, 'state + mail trong MỘT lần put');
  assert.equal(kv.state.giftGiven, true);
  assert.equal(kv.mail!.items.length, 1);
  assert.equal(kv.mail!.items[0].kind, 'welcome_gift');
  assert.equal(kv.mail!.items[0].provider, 'Google');
  assert.equal(validateMail(kv.mail), null);
  const again = await svc.initState(T0 + 1000, 'Google');
  assert.equal(again.ok && again.created, false);
  assert.equal(kv.mail!.items.length, 1);
  assert.equal(kv.puts, 1);

  // Khách: không có khoá mail.
  const kv2 = new FakeKv();
  const svc2 = new StateService(kv2, seededRand(7), config);
  await svc2.initState(T0, null);
  assert.equal(kv2.state.giftGiven, false);
  assert.equal(kv2.mail, undefined);
  assert.equal(kv2.puts, 1);
  const m = await svc2.getMail(T0);
  assert.deepEqual(m, { ok: true, items: [] });
});

test('quà chào mừng chỉ khi state VỪA ĐƯỢC TẠO: tài khoản khách có state rồi, init lại bằng vé Google → không có thư (đường /linked lo)', async () => {
  const { kv, svc } = await service(null);
  const r = await svc.initState(T0 + 5, 'Google');
  assert.equal(r.ok && r.created, false);
  assert.equal(kv.mail, undefined);
  assert.equal(kv.state.giftGiven, false);
});

test('lệnh thư: đọc state + dấu xoá + mail trong MỘT lần get; lệnh khác không đọc khoá mail; lệnh thư ghi hai khoá trong một put', async () => {
  const { kv, svc } = await service('Google');
  kv.reads.length = 0;
  const putsBefore = kv.puts;
  const id = kv.mail!.items[0].id;
  const r = await cmd(svc, 'mailClaim', { id });
  assert.equal(r.ok, true, JSON.stringify(r));
  assert.deepEqual(kv.reads, [[STATE_KEY, DELETED_KEY, MAIL_KEY]]);
  assert.equal(kv.puts - putsBefore, 1);
  assert.equal(kv.state.ngoc, 300);
  assert.equal(kv.mail!.items[0].claimed, true);
  assert.equal((r as { mail?: MailEntry[] }).mail![0].claimed, true);
  assert.equal(kv.state.rev, (r as { rev: number }).rev);

  // Lệnh khác: không đọc khoá mail.
  kv.reads.length = 0;
  await cmd(svc, 'seen', { ids: [] });
  assert.deepEqual(kv.reads, [[STATE_KEY, DELETED_KEY]]);
});

test('lệnh thư bị từ chối / không đổi gì thì không ghi; reqId trùng trả thư hiện tại qua StateService', async () => {
  const { kv, svc } = await service('Facebook');
  const id = kv.mail!.items[0].id;
  const p0 = kv.puts;
  const rid1 = rid();
  const a = await cmd(svc, 'mailRead', { id }, rid1);
  assert.equal(a.ok, true);
  assert.equal(kv.puts, p0 + 1);
  // Gửi lại cùng reqId: không ghi.
  const b = await cmd(svc, 'mailRead', { id }, rid1);
  assert.equal(b.ok, true);
  assert.equal((b as { mail?: MailEntry[] }).mail![0].read, true);
  assert.equal(kv.puts, p0 + 1);
  // Đọc lại (reqId mới): không đổi → không ghi.
  const c = await cmd(svc, 'mailRead', { id });
  assert.equal(c.ok, true);
  assert.equal(kv.puts, p0 + 1);
  // Từ chối: xoá thư còn quà.
  const d = await cmd(svc, 'mailDelete', { id });
  assert.deepEqual([d.ok, !d.ok && d.code, !d.ok && d.reason], [false, 'locked', 'unclaimedGift']);
  assert.equal(kv.puts, p0 + 1);
  // Nhận xong xoá được.
  assert.equal((await cmd(svc, 'mailClaim', { id })).ok, true);
  const del = await cmd(svc, 'mailDelete', { id });
  assert.equal(del.ok, true);
  assert.deepEqual(kv.mail!.items, []);
});

test('lệnh thư: mailClaim vượt MONEY_MAX → limit (409) qua StateService; tài khoản vừa xoá → deleted; chưa có state → noState', async () => {
  const { kv, svc } = await service('Google');
  kv.data.set(STATE_KEY, { ...kv.state, ngoc: MONEY_MAX - 1 });
  const r = await cmd(svc, 'mailClaim', { id: kv.mail!.items[0].id });
  assert.equal(!r.ok && r.code, 'limit');
  assert.equal(kv.mail!.items[0].claimed, false);

  const fresh = new StateService(new FakeKv(), seededRand(1), config);
  const n = await cmd(fresh, 'mailRead', { id: ID(1) });
  assert.equal(!n.ok && n.code, 'noState');

  kv.data.set(DELETED_KEY, T0);
  const d = await cmd(svc, 'mailRead', { id: ID(1) }, rid(), T0 + 1000);
  assert.equal(!d.ok && d.code, 'deleted');
});

test('getMail: noState / deleted / danh sách; không ghi gì', async () => {
  const kv = new FakeKv();
  const svc = new StateService(kv, seededRand(7), config);
  assert.deepEqual(await svc.getMail(T0), { ok: false, code: 'noState' });
  await svc.initState(T0, 'Apple');
  const m = await svc.getMail(T0);
  assert.equal(m.ok && m.items.length, 1);
  const puts = kv.puts;
  await svc.getMail(T0);
  assert.equal(kv.puts, puts);
  kv.data.set(DELETED_KEY, T0);
  assert.deepEqual(await svc.getMail(T0 + 1), { ok: false, code: 'deleted' });
});

// ============================================================
//  linked
// ============================================================

test('linked: khách → vé có Google → thêm thư link_gift một lần (rev + 1, giftGiven); gọi lại given:false', async () => {
  const { kv, svc } = await service(null);
  const rev0 = kv.state.rev;
  const stillGuest = await svc.linked(T0, null);
  assert.equal(stillGuest.ok && stillGuest.given, false);
  assert.equal(kv.mail, undefined);

  const puts = kv.puts;
  const r = await svc.linked(T0 + 10, 'Google');
  assert.equal(r.ok && r.given, true);
  assert.equal(kv.puts, puts + 1, 'một put hai khoá');
  assert.equal(kv.state.rev, rev0 + 1);
  assert.equal(kv.state.giftGiven, true);
  assert.equal(kv.mail!.items.length, 1);
  assert.equal(kv.mail!.items[0].kind, 'link_gift');
  assert.equal(r.ok && r.mail.length, 1);
  assert.equal(r.ok && r.state.giftGiven, true);

  const again = await svc.linked(T0 + 20, 'Facebook');
  assert.equal(again.ok && again.given, false);
  assert.equal(again.ok && again.mail.length, 1);
  assert.equal(kv.puts, puts + 1);
  assert.equal(kv.mail!.items.length, 1);
});

test('linked: tài khoản đã nhận quà chào mừng thì không tặng thêm; chưa có state → noState; vừa xoá → deleted', async () => {
  const { kv, svc } = await service('Google');
  const r = await svc.linked(T0, 'Facebook');
  assert.equal(r.ok && r.given, false);
  assert.equal(kv.mail!.items.length, 1);
  assert.equal(kv.mail!.items[0].kind, 'welcome_gift');

  const fresh = new StateService(new FakeKv(), seededRand(1), config);
  assert.deepEqual(await fresh.linked(T0, 'Google'), { ok: false, code: 'noState' });
  kv.data.set(DELETED_KEY, T0);
  assert.deepEqual(await svc.linked(T0 + 1, 'Google'), { ok: false, code: 'deleted' });
});

// ============================================================
//  devReset
// ============================================================

test('devReset: xoá state + mail rồi init lại (kể cả quà chào mừng theo vé); tài khoản vừa xoá → deleted', async () => {
  const { kv, svc } = await service('Google');
  await cmd(svc, 'mailClaim', { id: kv.mail!.items[0].id });
  assert.equal(kv.state.ngoc, 300);
  const oldId = kv.mail!.items[0].id;
  const r = await svc.devReset(T0 + 50, 'Google');
  assert.equal(r.ok && r.created, true);
  assert.equal(kv.state.ngoc, 0);
  assert.equal(kv.state.rev, 1);
  assert.equal(kv.mail!.items.length, 1);
  assert.equal(kv.mail!.items[0].claimed, false);
  assert.notEqual(kv.mail!.items[0].id, oldId);

  // Khách: hộp thư trống sau reset.
  const g = await svc.devReset(T0 + 60, null);
  assert.equal(g.ok && g.created, true);
  assert.equal(kv.mail, undefined);
  assert.equal(kv.state.giftGiven, false);

  kv.data.set(DELETED_KEY, T0);
  assert.deepEqual(await svc.devReset(T0 + 1, 'Google'), { ok: false, code: 'deleted' });
});
