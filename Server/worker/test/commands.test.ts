// Khung lệnh (Đợt 1): reqId trùng, idem tối đa 32, equip / seen, lệnh chưa làm, tài khoản đã xoá, chốt tốc độ, nối PlayerDO ↔
// StateService bằng kho giả (cùng logic với Durable Object thật — PlayerDO chỉ bọc lại).
import { test } from 'node:test';
import assert from 'node:assert/strict';
import {
  CommandContext, CommandReply, Handler, COMMAND_OPS, ERROR_STATUS, HANDLERS, SEEN_MAX_IDS, executeCommand, isMailOp, validReqId,
} from '../src/game/economy/commands';
import { economyConfig } from '../src/game/economy/config';
import { DELETED_KEEP_MS, IDEM_MAX, State, newState } from '../src/game/economy/state';
import { DELETED_KEY, KvStore, STATE_KEY, StateService } from '../src/game/economy/stateService';
import { CMD_LIMIT, CMD_WINDOW_MS } from '../src/game/rateLimit';
import { T0, seededRand } from './helpers';

const config = economyConfig();
const ctx = (now = T0): CommandContext => ({ now, rng: seededRand(1), config, uid: 'u1', topUpFree: false });
const rid = (n: number) => `req-${String(n).padStart(6, '0')}`;

/** State có thêm đồ (mọi món vào kho, các món chưa xem). */
function owning(...ids: string[]): State {
  const s = newState(config, T0);
  return { ...s, items: [...s.items, ...ids], unseen: [...ids] };
}

/** Kho giả như ctx.storage của Durable Object: đếm số lần ghi, giữ bản sao (structuredClone) như bộ nhớ thật. */
class FakeKv implements KvStore {
  data = new Map<string, unknown>();
  puts = 0;
  async get<T>(keys: string[]): Promise<Map<string, T>> {
    const out = new Map<string, T>();
    for (const k of keys) if (this.data.has(k)) out.set(k, structuredClone(this.data.get(k)) as T);
    return out;
  }
  async put<T>(a: string | Record<string, T>, value?: T): Promise<void> {
    this.puts++;   // một lần put (kể cả nhiều khoá) = MỘT lần ghi
    if (typeof a === 'string') this.data.set(a, structuredClone(value));
    else for (const [k, v] of Object.entries(a)) this.data.set(k, structuredClone(v));
  }
  async delete(key: string): Promise<boolean> { return this.data.delete(key); }
}

function service(kv = new FakeKv(), handlers?: ConstructorParameters<typeof StateService>[3]) {
  return { kv, svc: new StateService(kv, seededRand(7), config, handlers) };
}

/** Gửi một lệnh với uid 'u1' (worker truyền uid từ vé — StateService.command nhận uid tường minh). */
const cmd = (svc: Pick<StateService, 'command'>, op: string, args: Record<string, unknown>, reqId: string, now: number) =>
  svc.command(op, args, reqId, now, 'u1');

/**
 * Mô phỏng cổng đầu vào (input gate) của Durable Object: một lệnh đang đọc kho thì lệnh khác chưa được bắt đầu, nên từng lệnh chạy
 * trọn vẹn rồi mới tới lệnh sau. Đảm bảo thật là của Cloudflare; phần của MÃ NÀY là không `await` thứ gì khác giữa đọc và ghi
 * (StateService.command chỉ await kho) — hai test dưới kiểm hệ quả: không tiêu quá số dư, không làm hai lần.
 */
function gated<T extends object>(svc: T): T {
  let tail: Promise<unknown> = Promise.resolve();
  return new Proxy(svc, {
    get(target, prop, recv) {
      const v = Reflect.get(target, prop, recv);
      if (typeof v !== 'function') return v;
      return (...args: unknown[]) => {
        const run = tail.then(() => v.apply(target, args));
        tail = run.catch(() => undefined);
        return run;
      };
    },
  });
}

function ok(r: CommandReply) {
  assert.equal(r.ok, true, `phải ok, nhận ${JSON.stringify(r)}`);
  return r as Extract<CommandReply, { ok: true }>;
}
function code(r: CommandReply) {
  assert.equal(r.ok, false);
  return (r as Extract<CommandReply, { ok: false }>).code;
}

// ============================================================
//  seen
// ============================================================

test('seen: bỏ nhãn MỚI của các món đã xem, rev + 1, nhớ reqId', () => {
  const s = owning('dice_wood', 'cardback_1');
  const e = executeCommand(s, 'seen', { ids: ['dice_wood'] }, rid(1), ctx());
  const r = ok(e.reply);
  assert.deepEqual(r.state.unseen, ['cardback_1']);
  assert.equal(r.rev, 2);
  assert.equal(e.next!.rev, 2);
  assert.deepEqual(e.next!.idem, [{ reqId: rid(1), op: 'seen', rev: 2 }]);
  assert.equal('idem' in r.state, false, 'idem không gửi cho app');
  assert.equal(s.rev, 1, 'không sửa state cũ');
});

test('seen: id không đang MỚI (bấm lại, id lạ) thì không đổi gì và không ghi', () => {
  const s = owning('dice_wood');
  const e = executeCommand(s, 'seen', { ids: ['dice_bac_ha', 'khong_co'] }, rid(1), ctx());
  assert.equal(ok(e.reply).rev, 1);
  assert.equal(e.next, null);
});

test('seen: sai dạng tham số → invalid', () => {
  const s = owning('dice_wood');
  for (const args of [{}, { ids: 'dice_wood' }, { ids: [1] }, { ids: Array.from({ length: SEEN_MAX_IDS + 1 }, () => 'x') }]) {
    const e = executeCommand(s, 'seen', args, rid(1), ctx());
    assert.equal(code(e.reply), 'invalid');
    assert.equal(e.next, null);
  }
});

// ============================================================
//  equip
// ============================================================

test('equip: món đang có, đúng ô → đổi món đang dùng', () => {
  const s = owning('dice_wood');
  const e = executeCommand(s, 'equip', { itemId: 'dice_wood' }, rid(1), ctx());
  assert.equal(ok(e.reply).state.equipped.Dice, 'dice_wood');
  assert.equal(e.next!.equipped.Dice, 'dice_wood');
  assert.equal(e.next!.equipped.Character, 'char_capy_ca', 'ô khác giữ nguyên');
  assert.equal(e.next!.unseen.includes('dice_wood'), true, 'equip không đụng nhãn MỚI (đó là lệnh seen)');
});

test('equip: món CHƯA có → locked, không ghi', () => {
  const s = newState(config, T0);
  const e = executeCommand(s, 'equip', { itemId: 'dice_wood' }, rid(1), ctx());
  assert.equal(code(e.reply), 'locked');
  assert.equal(e.next, null);
  // Món có trong Cửa hàng bán được cũng vậy: phải mua (lệnh buy) trước.
  assert.equal(code(executeCommand(s, 'equip', { itemId: 'char_vit' }, rid(2), ctx()).reply), 'locked');
});

test('equip: id lạ, danh hiệu không có ô, thiếu tham số → invalid', () => {
  const s = owning('title_graduate');
  assert.equal(code(executeCommand(s, 'equip', { itemId: 'khong_co' }, rid(1), ctx()).reply), 'invalid');
  assert.equal(code(executeCommand(s, 'equip', { itemId: 'title_graduate' }, rid(2), ctx()).reply), 'invalid');
  assert.equal(code(executeCommand(s, 'equip', {}, rid(3), ctx()).reply), 'invalid');
  assert.equal(code(executeCommand(s, 'equip', { itemId: 5 }, rid(4), ctx()).reply), 'invalid');
});

test('equip: đã đang dùng món đó thì không đổi gì, không ghi', () => {
  const s = newState(config, T0);
  const e = executeCommand(s, 'equip', { itemId: 'dice_capy_cam' }, rid(1), ctx());
  assert.equal(ok(e.reply).rev, 1);
  assert.equal(e.next, null);
});

// ============================================================
//  reqId: gửi lại cùng mã
// ============================================================

test('reqId trùng: trả đúng kết quả cũ, KHÔNG làm lại (kể cả khi state đã đổi sang món khác)', () => {
  let s = owning('dice_wood');
  const first = executeCommand(s, 'equip', { itemId: 'dice_wood' }, rid(1), ctx());
  s = first.next!;
  const back = executeCommand(s, 'equip', { itemId: 'dice_capy_cam' }, rid(2), ctx());   // lệnh khác, mã khác
  s = back.next!;
  assert.equal(s.equipped.Dice, 'dice_capy_cam');
  assert.equal(s.rev, 3);

  // App không nhận được trả lời lệnh 1 nên gửi lại cùng mã: không được đặt lại xúc xắc gỗ.
  const retry = executeCommand(s, 'equip', { itemId: 'dice_wood' }, rid(1), ctx(T0 + 5000));
  const r = ok(retry.reply);
  assert.equal(retry.next, null, 'không ghi gì');
  assert.equal(r.rev, 2, 'rev của lần làm gốc');
  assert.equal(r.state.equipped.Dice, 'dice_capy_cam', 'state hiện tại, không bị làm lại');
  assert.equal(r.state.rev, 3);
  assert.equal(s.rev, 3);
});

test('reqId trùng: result cất lại được trả nguyên', () => {
  const handlers: Partial<Record<(typeof COMMAND_OPS)[number], Handler>> = {
    daily: (st, _a, c) => ({ state: { ...st, quyt: st.quyt + 10 }, result: { amount: 10, roll: c.rng() } }),
  };
  let s = newState(config, T0);
  const a = executeCommand(s, 'daily', {}, rid(1), ctx(), handlers);
  s = a.next!;
  const again = executeCommand(s, 'daily', {}, rid(1), ctx(), handlers);
  assert.deepEqual(ok(again.reply).result, ok(a.reply).result);
  assert.equal(again.next, null);
  assert.equal(s.quyt, 10, 'chỉ cộng một lần');
});

test('reqId dùng lại cho lệnh KHÁC → invalid (không trả nhầm kết quả của lệnh kia)', () => {
  const s = executeCommand(owning('dice_wood'), 'equip', { itemId: 'dice_wood' }, rid(1), ctx()).next!;
  const e = executeCommand(s, 'seen', { ids: ['dice_wood'] }, rid(1), ctx());
  assert.equal(code(e.reply), 'invalid');
  assert.equal((e.reply as { reason?: string }).reason, 'reqIdReused');
  assert.equal(e.next, null);
});

test('lệnh bị từ chối không nhớ reqId: gửi lại cùng mã được xét từ đầu', () => {
  const s = newState(config, T0);
  assert.equal(code(executeCommand(s, 'equip', { itemId: 'dice_wood' }, rid(1), ctx()).reply), 'locked');
  const richer = { ...s, items: [...s.items, 'dice_wood'] };
  assert.equal(ok(executeCommand(richer, 'equip', { itemId: 'dice_wood' }, rid(1), ctx()).reply).state.equipped.Dice, 'dice_wood');
});

test('idem chỉ giữ 32 lệnh gần nhất: mã cũ hơn bị quên, 32 mã mới vẫn trả kết quả cũ', () => {
  let s = owning('dice_wood');
  const names = ['dice_wood', 'dice_capy_cam'];
  for (let i = 1; i <= 40; i++) {
    const e = executeCommand(s, 'equip', { itemId: names[(i + 1) % 2] }, rid(i), ctx());
    s = e.next!;
    assert.ok(s.idem.length <= IDEM_MAX);
  }
  assert.equal(s.idem.length, IDEM_MAX);
  assert.equal(s.rev, 41);
  assert.deepEqual(s.idem.map(e => e.reqId), Array.from({ length: IDEM_MAX }, (_, i) => rid(9 + i)), 'giữ lệnh 9..40');
  const recent = executeCommand(s, 'equip', { itemId: 'dice_wood' }, rid(40), ctx());
  assert.equal(recent.next, null);
  assert.equal(ok(recent.reply).rev, 41);
  const old = executeCommand(s, 'equip', { itemId: 'dice_wood' }, rid(1), ctx());   // đã quên → làm như lệnh mới
  assert.ok(old.next);
  assert.equal(old.next.rev, 42);
});

test('không có state → noState; op lạ → unknownOp; reqId sai dạng → invalid', () => {
  assert.equal(code(executeCommand(null, 'seen', { ids: [] }, rid(1), ctx()).reply), 'noState');
  const s = newState(config, T0);
  assert.equal(code(executeCommand(s, 'bay', {}, rid(1), ctx()).reply), 'unknownOp');
  for (const bad of ['', 'abc', 'có dấu có dấu', 'x'.repeat(65), 'a b c d e f g h']) {
    assert.equal(code(executeCommand(s, 'seen', { ids: [] }, bad, ctx()).reply), 'invalid', bad);
  }
  assert.equal(validReqId('3f2504e0-4f89-11d3-9a0c-0305e82c3301'), true);
});

test('mọi lệnh đều có người xử lý: lệnh state thuần có hàm trong HANDLERS, lệnh thư đi đường mail.ts (executeCommand từ chối, không ghi)', () => {
  const s = newState(config, T0);
  for (const op of COMMAND_OPS) {
    if (isMailOp(op)) {
      const e = executeCommand(s, op, {}, rid(1), ctx());
      assert.equal(code(e.reply), 'internal', op);
      assert.equal(e.next, null);
    } else {
      assert.ok(HANDLERS[op], `${op} phải có hàm xử lý`);
    }
  }
  assert.equal(ERROR_STATUS.notImplemented, 501);
});

test('lệnh làm state hỏng (lỗi của máy chủ) → internal, KHÔNG ghi', () => {
  const bad: Handler = st => ({ state: { ...st, quyt: -50 } });
  const e = executeCommand(newState(config, T0), 'buy', {}, rid(1), ctx(), { buy: bad });
  assert.equal(code(e.reply), 'internal');
  assert.match((e.reply as { reason?: string }).reason!, /quyt/);
  assert.equal(e.next, null);
});

test('mọi mã lỗi đều có mã HTTP; lỗi nghiệp vụ 409, tooMany 429, deleted 401', () => {
  assert.equal(ERROR_STATUS.insufficient, 409);
  assert.equal(ERROR_STATUS.priceChanged, 409);
  assert.equal(ERROR_STATUS.tooMany, 429);
  assert.equal(ERROR_STATUS.disabled, 403);
  assert.equal(ERROR_STATUS.deleted, 401);
  assert.equal(ERROR_STATUS.invalid, 400);
  assert.equal(ERROR_STATUS.noState, 404);
});

// ============================================================
//  Lệnh nối tiếp nhau trên cùng một kho (như Durable Object chạy từng lệnh một)
// ============================================================

test('nhiều lệnh liên tiếp không tiêu quá số dư (hàm giả tiêu Quýt)', async () => {
  const spend: Handler = (st, args) => {
    const price = args.price as number;
    if (st.quyt < price) return { error: 'insufficient' };
    return { state: { ...st, quyt: st.quyt - price } };
  };
  const { kv, svc: raw } = service(undefined, { buy: spend });
  const svc = gated(raw);
  await svc.initState(T0);
  kv.data.set(STATE_KEY, { ...(kv.data.get(STATE_KEY) as State), quyt: 250 });
  // Mười lệnh "gần như cùng lúc" (Promise.all): mỗi lệnh 100 Quýt, chỉ có 250.
  const replies = await Promise.all(Array.from({ length: 10 }, (_, i) => cmd(svc, 'buy', { price: 100 }, rid(i), T0)));
  assert.equal(replies.filter(r => r.ok).length, 2);
  assert.equal(replies.filter(r => !r.ok && r.code === 'insufficient').length, 8);
  assert.equal((kv.data.get(STATE_KEY) as State).quyt, 50);
});

test('mười lệnh CÙNG reqId gửi dồn một lúc: chỉ làm một lần', async () => {
  const gift: Handler = st => ({ state: { ...st, quyt: st.quyt + 100 }, result: { amount: 100 } });
  const { kv, svc: raw } = service(undefined, { daily: gift });
  const svc = gated(raw);
  await svc.initState(T0);
  const replies = await Promise.all(Array.from({ length: 10 }, () => cmd(svc, 'daily', {}, rid(1), T0)));
  assert.ok(replies.every(r => r.ok));
  assert.equal(new Set(replies.map(r => JSON.stringify((r as { result?: unknown }).result))).size, 1, 'cùng một kết quả');
  assert.equal((kv.data.get(STATE_KEY) as State).quyt, 100);
  assert.equal((kv.data.get(STATE_KEY) as State).rev, 2);
});

// ============================================================
//  StateService (nối với kho)
// ============================================================

test('initState: tạo một lần, làm lại trả state đang có (created: false), không ghi đè', async () => {
  const { kv, svc } = service();
  const a = await svc.initState(T0);
  assert.equal(a.ok && a.created, true);
  assert.equal(kv.puts, 1);
  await cmd(svc, 'seen', { ids: [] }, rid(1), T0);   // không đổi gì
  const own = kv.data.get(STATE_KEY) as State;
  kv.data.set(STATE_KEY, { ...own, quyt: 77 });
  const b = await svc.initState(T0 + 1000);
  assert.ok(b.ok);
  assert.equal(b.created, false);
  assert.equal(b.state.quyt, 77, 'không ghi đè');
  assert.equal(kv.puts, 1, 'không ghi lần hai');
});

test('getState: chưa có → noState; có rồi → state không kèm phần chỉ máy chủ dùng (lần đầu trong ngày ghi ngày ghé: rev 2)', async () => {
  const { kv, svc } = service();
  assert.deepEqual(await svc.getState(T0), { ok: false, code: 'noState' });
  await svc.initState(T0);
  kv.puts = 0;
  const r = await svc.getState(T0);
  assert.ok(r.ok);
  assert.equal(r.rev, 2, 'lần đầu trong ngày: ghi ngày ghé (quyết định 12)');
  assert.equal(kv.puts, 1);
  for (const k of ['idem', 'credited', 'tutorialResults']) assert.equal(k in r.state, false, k);
  const again = await svc.getState(T0 + 60_000);
  assert.ok(again.ok && again.rev === 2);
  assert.equal(kv.puts, 1, 'lần sau cùng ngày không ghi thêm');
});

test('command: chưa init → noState (app phải gọi /v1/account/init), KHÔNG tự tạo state', async () => {
  const { kv, svc } = service();
  assert.equal(code(await cmd(svc, 'seen', { ids: [] }, rid(1), T0)), 'noState');
  assert.equal(kv.data.has(STATE_KEY), false);
});

test('command qua kho: equip ghi một lần, gửi lại cùng mã không ghi thêm', async () => {
  const { kv, svc } = service();
  await svc.initState(T0);
  const own = kv.data.get(STATE_KEY) as State;
  kv.data.set(STATE_KEY, { ...own, items: [...own.items, 'dice_wood'] });
  kv.puts = 0;
  const a = ok(await cmd(svc, 'equip', { itemId: 'dice_wood' }, rid(1), T0));
  assert.equal(a.state.equipped.Dice, 'dice_wood');
  assert.equal(kv.puts, 1);
  const b = ok(await cmd(svc, 'equip', { itemId: 'dice_wood' }, rid(1), T0 + 100));
  assert.equal(b.rev, a.rev);
  assert.equal(kv.puts, 1);
  assert.equal(code(await cmd(svc, 'equip', { itemId: 'dice_bac_ha' }, rid(2), T0)), 'locked');
  assert.equal(kv.puts, 1, 'lệnh bị từ chối không ghi');
});

test('chốt tốc độ: quá CMD_LIMIT lệnh trong CMD_WINDOW_MS → tooMany kèm thời gian chờ; hết cửa sổ thì được lại', async () => {
  const { kv, svc } = service();
  await svc.initState(T0);
  kv.puts = 0;
  for (let i = 0; i < CMD_LIMIT; i++) ok(await cmd(svc, 'seen', { ids: [] }, rid(i), T0 + i));
  const r = await cmd(svc, 'seen', { ids: [] }, rid(99), T0 + CMD_LIMIT);
  assert.equal(code(r), 'tooMany');
  assert.ok((r as { retryAfterMs?: number }).retryAfterMs! > 0);
  assert.equal(kv.puts, 0, 'chốt tốc độ không tốn dòng ghi');
  ok(await cmd(svc, 'seen', { ids: [] }, rid(100), T0 + CMD_WINDOW_MS + 1));
});

test('tài khoản đã xoá: state / lệnh / init đều bị từ chối `deleted` trong 2 giờ, sau đó init được lại', async () => {
  const { kv, svc } = service();
  await svc.initState(T0);
  kv.data.delete(STATE_KEY);   // PlayerDO.wipe: deleteAll() rồi...
  await svc.markDeleted(T0 + 1000);   // ...ghi dấu
  assert.equal(kv.data.get(DELETED_KEY), T0 + 1000);

  const during = T0 + 60_000;
  assert.deepEqual(await svc.getState(during), { ok: false, code: 'deleted' });
  assert.equal(code(await cmd(svc, 'seen', { ids: [] }, rid(1), during)), 'deleted');
  assert.deepEqual(await svc.initState(during), { ok: false, code: 'deleted' });
  assert.equal(kv.data.has(STATE_KEY), false, 'vé cũ không tạo lại được state');
  assert.equal(ERROR_STATUS.deleted, 401);

  const lastMoment = T0 + 1000 + DELETED_KEEP_MS - 1;
  assert.deepEqual(await svc.getState(lastMoment), { ok: false, code: 'deleted' });

  // Hết 2 giờ: dấu được dọn, tài khoản (nếu còn vé hợp lệ — thực tế Firebase đã xoá) coi như chưa có state.
  const after = T0 + 1000 + DELETED_KEEP_MS;
  assert.deepEqual(await svc.getState(after), { ok: false, code: 'noState' });
  assert.equal(kv.data.has(DELETED_KEY), false, 'dấu quá hạn bị dọn');
  assert.ok((await svc.initState(after)).ok);
});

test('tài khoản đã xoá: lệnh không đụng chốt tốc độ / kho (không ghi gì)', async () => {
  const { kv, svc } = service();
  await svc.markDeleted(T0);
  kv.puts = 0;
  for (let i = 0; i < 5; i++) assert.equal(code(await cmd(svc, 'seen', { ids: [] }, rid(i), T0 + 10)), 'deleted');
  assert.equal(kv.puts, 0);
});
