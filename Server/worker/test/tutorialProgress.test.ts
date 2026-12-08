// Tiến trình Hướng dẫn trên máy chủ (Đợt 3, quyết định 4 + 13): máy chủ phán ván Hướng dẫn, cất kết quả, lệnh tutorialComplete phát thưởng
// MỘT lần; màn 10 thua được đếm; chặn online khi chưa xong màn 1–3.
import { test } from 'node:test';
import assert from 'node:assert/strict';
import { ERROR_STATUS, CommandReply } from '../src/game/economy/commands';
import { matchSettlements } from '../src/game/economy/credit';
import { TUTORIAL_RESULTS_MAX, publicState, validateState } from '../src/game/economy/state';
import { ONBOARDING_LEVELS, catchUpFeatures, onboardingDone, recordTutorialResult, tutorialVerdict } from '../src/game/economy/tutorialProgress';
import { STATE_KEY } from '../src/game/economy/stateService';
import { StateService } from '../src/game/economy/stateService';
import { CLOSE_TUTORIAL, TUTORIAL_REQUIRED } from '../src/game/gate';
import { TUTORIAL_LEVELS } from '../src/game/tutorial';
import { config, errCode, FakeKv, newService, okReply, rid, stateWith } from './ecoHelpers';
import { ME, openSolo, playSolo } from './playHelpers';
import { T0, seededRand } from './helpers';

const rulesOf = (level: number) => config.tutorial.find(l => l.level === level)!;
const legacy = (level: number) => TUTORIAL_LEVELS.find(l => l.level === level)!;

function ranTutorial(level: number, seed: number, mode: 'good' | 'passive' = 'good') {
  const h = openSolo({ mode: 'tutorial', level }, seed, `m_tut${String(level).padStart(2, '0')}${String(seed).padStart(6, '0')}`);
  playSolo(h, seed, legacy(level), mode);
  return h;
}

const cmd = (svc: StateService, op: string, args: Record<string, unknown>, now = T0 + 5_000, uid = 'u1'): Promise<CommandReply> =>
  svc.command(op, args, rid(), now, uid);

// ============================================================
//  Phán ván
// ============================================================

test('màn 1–9: người chơi làm đúng kịch bản (mua lá PlayerMustBuy) → máy chủ phán THẮNG; có bước nào thiếu thì thua không tính', () => {
  for (let level = 1; level <= 9; level++) {
    const h = ranTutorial(level, 40 + level);
    assert.ok(h.events.some(e => e.type === 'DeckExhausted'), `màn ${level}: chồng bài chưa hết`);
    assert.deepEqual(tutorialVerdict(rulesOf(level), h.events), { won: true, lost: false }, `màn ${level}`);
  }
});

test('màn có lá PlayerMustBuy (2, 3): không mua lá đó → KHÔNG đạt dù chồng bài đã chạy hết; chồng bài chưa hết → không đạt', () => {
  for (const level of [2, 3]) {
    assert.ok(rulesOf(level).mustBuy.length > 0);
    const h = ranTutorial(level, 50 + level, 'passive');
    assert.ok(h.events.some(e => e.type === 'DeckExhausted'), `màn ${level}: ván vẫn chạy hết bài`);
    assert.equal(tutorialVerdict(rulesOf(level), h.events).won, false, `màn ${level} Bỏ cuộc hết`);
    // Màn AllStepsDone (1–3) không đòi hết bài: cắt cụt trước DeckExhausted mà đã mua lá bắt buộc vẫn thắng.
    const good = ranTutorial(level, 60 + level);
    const cut = good.events.slice(0, good.events.findIndex(e => e.type === 'DeckExhausted'));
    assert.equal(rulesOf(level).winCondition, 'AllStepsDone');
    assert.equal(tutorialVerdict(rulesOf(level), cut).won, true, `màn ${level} chốt trước khi hết bài, đã mua lá bắt buộc`);
  }
});

test('AllStepsDone: màn 1 chưa có sự kiện nào vẫn thắng; màn 2 chưa mua ART_01 → không thắng; ScriptedDeckExhausted (màn 4) vẫn đòi hết bài', () => {
  assert.deepEqual(tutorialVerdict(rulesOf(1), []), { won: true, lost: false });
  assert.deepEqual(tutorialVerdict(rulesOf(2), []), { won: false, lost: false });
  assert.equal(tutorialVerdict(rulesOf(4), []).won, false);
});

test('MatchHost.finishTutorial: chốt ván màn 1–3 giữa chừng (justEnded + tin over + bỏ hẹn giờ), gọi lại không làm gì; không chốt màn khác / người khác / màn 4–10', () => {
  const h = openSolo({ mode: 'tutorial', level: 2 }, 91, 'm_tutfinish01');
  assert.equal(h.ended, false);
  assert.equal(h.finishTutorial('u_khac', 2, 'AllStepsDone', T0 + 1), 'notApplicable', 'người khác');
  assert.equal(h.finishTutorial(ME.uid, 3, 'AllStepsDone', T0 + 1), 'notApplicable', 'sai màn');
  assert.equal(h.finishTutorial(ME.uid, 2, 'ScriptedDeckExhausted', T0 + 1), 'notApplicable', 'màn không phải AllStepsDone');
  assert.equal(h.ended, false);
  h.justEnded = false; h.out = [];
  assert.equal(h.finishTutorial(ME.uid, 2, 'AllStepsDone', T0 + 2), 'finished');
  assert.equal(h.ended, true);
  assert.equal(h.justEnded, true);
  assert.ok(h.out.some(o => o.msg.t === 'over'));
  assert.equal(tutorialVerdict(rulesOf(2), h.events).won, false, 'chưa mua ART_01 → không thắng');
  h.justEnded = false; h.out = [];
  assert.equal(h.finishTutorial(ME.uid, 2, 'AllStepsDone', T0 + 3), 'already');
  assert.equal(h.justEnded, false);
  assert.equal(h.out.length, 0);

  for (const level of [4, 10]) {
    const g = openSolo({ mode: 'tutorial', level }, 92, `m_tutfinish${level}0`.slice(0, 13));
    assert.equal(g.finishTutorial(ME.uid, level, rulesOf(level).winCondition, T0 + 1), 'notApplicable', `màn ${level}`);
    assert.equal(g.ended, false);
  }
  const bots = openSolo({ mode: 'bots', players: 2 }, 93, 'm_botsfinish0');
  assert.equal(bots.finishTutorial(ME.uid, 1, 'AllStepsDone', T0 + 1), 'notApplicable', 'ván Chơi với máy');
});

test('màn 10 (FinishFirst): thắng chỉ khi người thắng là ghế 0; người khác thắng → thua (đếm một lần thua); mỗi ván đúng một trong hai', () => {
  let won = 0, lost = 0;
  for (let seed = 1; seed <= 30 && (won === 0 || lost === 0); seed++) {
    const h = ranTutorial(10, seed);
    const gw = h.events.find(e => e.type === 'GameWon');
    assert.ok(gw && gw.type === 'GameWon', `ván ${seed} không ai thắng`);
    const v = tutorialVerdict(rulesOf(10), h.events);
    assert.equal(v.won, gw.player === 0);
    assert.equal(v.lost, gw.player !== 0);
    if (v.won) won++; else lost++;
  }
  assert.ok(won > 0 && lost > 0, `30 ván: thắng ${won}, thua ${lost} — cần thấy cả hai`);
});

// ============================================================
//  Kết quả → lệnh tutorialComplete (qua dịch vụ có kho giả)
// ============================================================

const result = (level: number, over: Partial<{ matchId: string; won: boolean; lost: boolean; at: number }> = {}) =>
  ({ matchId: `m_${level}`, level, won: true, lost: false, at: T0, ...over });

test('ván thắng → tutorialComplete: đánh dấu xong + Quýt + món thưởng (MỚI) + tính năng, đúng một lần', async () => {
  const { kv, svc } = await newService();
  assert.equal(await svc.tutorialResult(result(1), T0), 'recorded');
  const e = await cmd(svc, 'tutorialComplete', { level: 1, matchId: 'm_1' });
  assert.deepEqual(okReply(e).result, { granted: true, quyt: 100, itemId: null, features: [] });
  assert.deepEqual(kv.state.tutorial.completed, [1]);
  assert.equal(kv.state.quyt, 100);

  // Màn 3: món thưởng dice_wood vào kho + nhãn MỚI, không có Quýt.
  await svc.tutorialResult(result(3), T0);
  const e3 = await cmd(svc, 'tutorialComplete', { level: 3, matchId: 'm_3' });
  assert.deepEqual(okReply(e3).result, { granted: true, quyt: 0, itemId: 'dice_wood', features: ['CuaHang'] });   // Cửa hàng mở ở màn 3 (04/12)
  assert.ok(kv.state.items.includes('dice_wood') && kv.state.unseen.includes('dice_wood'));
  assert.equal(kv.state.quyt, 100);

  // Màn 10: 500 Quýt + danh hiệu + mở Xếp hạng (Cửa hàng đã mở từ màn 3 — chỉ báo tính năng MỚI).
  await svc.tutorialResult(result(10), T0);
  const e10 = await cmd(svc, 'tutorialComplete', { level: 10, matchId: 'm_10' });
  assert.deepEqual(okReply(e10).result, { granted: true, quyt: 500, itemId: 'title_graduate', features: ['XepHang'] });
  assert.equal(kv.state.quyt, 600);
  assert.deepEqual(kv.state.features, ['CuaHang', 'XepHang']);
  assert.ok(kv.state.items.includes('title_graduate'));
  assert.equal(validateState(kv.state, config), null);
});

test('một lần duy nhất: gọi lại cùng ván, hoặc ván khác cùng màn đã xong → ok nhưng granted = false, không đổi rev / không ghi', async () => {
  const { kv, svc } = await newService();
  await svc.tutorialResult(result(1, { matchId: 'm_first' }), T0);
  await cmd(svc, 'tutorialComplete', { level: 1, matchId: 'm_first' });
  const rev = kv.state.rev, quyt = kv.state.quyt;
  const again = await cmd(svc, 'tutorialComplete', { level: 1, matchId: 'm_first' });
  assert.deepEqual(okReply(again).result, { granted: false });
  await svc.tutorialResult(result(1, { matchId: 'm_second', at: T0 + 1 }), T0 + 1);   // chơi lại màn 1 và thắng nữa
  const rev2 = kv.state.rev;
  const again2 = await cmd(svc, 'tutorialComplete', { level: 1, matchId: 'm_second' });
  assert.deepEqual(okReply(again2).result, { granted: false });
  assert.equal(kv.state.rev, rev2, 'gọi lại không đổi rev');
  assert.equal(kv.state.quyt, quyt, 'không phát lại Quýt');
  assert.equal(rev2, rev + 1, 'chỉ lần báo kết quả ván mới ghi');
});

test('không kiểm được thì không phát: ván chưa xong / mã lạ → notReady; ván của màn khác → invalid; ván chưa đạt → invalid; tham số sai → invalid', async () => {
  const { kv, svc } = await newService();
  assert.equal(errCode(await cmd(svc, 'tutorialComplete', { level: 1, matchId: 'm_chua_xong' })), 'notReady');
  await svc.tutorialResult(result(2, { matchId: 'm_lv2' }), T0);
  assert.equal(errCode(await cmd(svc, 'tutorialComplete', { level: 3, matchId: 'm_lv2' })), 'invalid', 'khai màn 3 bằng ván của màn 2');
  await svc.tutorialResult(result(4, { matchId: 'm_hut', won: false }), T0);
  const bad = await cmd(svc, 'tutorialComplete', { level: 4, matchId: 'm_hut' });
  assert.equal(errCode(bad), 'invalid');
  assert.equal((bad as { reason?: string }).reason, 'notVerified');
  for (const args of [{}, { level: 1 }, { matchId: 'm_lv2' }, { level: 0, matchId: 'x' }, { level: 11, matchId: 'x' }, { level: 2.5, matchId: 'x' }, { level: 2, matchId: '' }, { level: '2', matchId: 'm_lv2' }]) {
    assert.equal(errCode(await cmd(svc, 'tutorialComplete', args)), 'invalid', JSON.stringify(args));
  }
  assert.deepEqual(kv.state.tutorial.completed, []);
  assert.equal(kv.state.quyt, 0);
});

test('ván của người khác không dùng được: kết quả nằm trong state của từng tài khoản (u2 gửi mã ván của u1 → notReady)', async () => {
  const a = await newService();
  const b = await newService();
  await a.svc.tutorialResult(result(1, { matchId: 'm_cua_u1' }), T0);
  assert.equal(errCode(await cmd(b.svc, 'tutorialComplete', { level: 1, matchId: 'm_cua_u1' }, T0 + 1, 'u2')), 'notReady');
  assert.equal(b.kv.state.quyt, 0);
  assert.equal(okReply(await cmd(a.svc, 'tutorialComplete', { level: 1, matchId: 'm_cua_u1' })).state.quyt, 100);
});

test('báo kết quả lặp cùng matchId không ghi hai lần; chỉ giữ 8 ván gần nhất; state chỉ máy chủ dùng không gửi cho app', async () => {
  const { kv, svc } = await newService();
  assert.equal(await svc.tutorialResult(result(1), T0), 'recorded');
  const puts = kv.puts;
  assert.equal(await svc.tutorialResult(result(1), T0), 'duplicate');
  assert.equal(kv.puts, puts);
  for (let i = 2; i <= 12; i++) await svc.tutorialResult(result(1, { matchId: `m_x${i}` }), T0 + i);
  assert.equal(kv.state.tutorialResults!.length, TUTORIAL_RESULTS_MAX);
  assert.equal(kv.state.tutorialResults![TUTORIAL_RESULTS_MAX - 1].matchId, 'm_x12');
  assert.equal('tutorialResults' in publicState(kv.state), false);
  assert.equal(validateState(kv.state, config), null);
  assert.match(validateState({ ...kv.state, tutorialResults: [{ matchId: '', level: 1, won: true, at: 0 }] }, config)!, /tutorialResults/);
  assert.match(validateState({ ...kv.state, tutorialResults: [{ matchId: 'a', level: 11, won: true, at: 0 }] }, config)!, /tutorialResults/);
});

// ============================================================
//  Màn 10: thua được ghi tự động
// ============================================================

test('màn 10 thua: máy chủ tự ghi lần thua; thua lần đầu là mở luôn Xếp hạng + Cửa hàng (user chốt 06/12/2026; không có Quýt / danh hiệu); cùng ván báo lại không đếm hai', async () => {
  const { kv, svc } = await newService();
  assert.equal(rulesOf(10).unlockFeaturesAfterLosses, 1);
  const lose = (n: number) => svc.tutorialResult(result(10, { matchId: `m_l${n}`, won: false, lost: true, at: T0 + n }), T0 + n);
  await lose(1);
  assert.deepEqual([kv.state.tutorial.losses, kv.state.features], [{ 10: 1 }, ['XepHang', 'CuaHang']]);
  assert.equal(await lose(1), 'duplicate');
  assert.equal(kv.state.tutorial.losses[10], 1, 'báo lại không đếm hai');
  await lose(2);
  await lose(3);
  assert.deepEqual([kv.state.tutorial.losses[10], kv.state.features], [3, ['XepHang', 'CuaHang']], 'thua thêm không mở lặp');
  assert.equal(kv.state.quyt, 0);
  assert.deepEqual(kv.state.tutorial.completed, [], 'thua không đánh dấu xong màn');
  assert.ok(!kv.state.items.includes('title_graduate'));
  // Thắng sau đó vẫn nhận thưởng tốt nghiệp; tính năng đã mở không đòi lại.
  await svc.tutorialResult(result(10, { matchId: 'm_win' }), T0 + 9);
  const e = await cmd(svc, 'tutorialComplete', { level: 10, matchId: 'm_win' });
  assert.deepEqual(okReply(e).result, { granted: true, quyt: 500, itemId: 'title_graduate', features: [] });
  // Thua nữa khi đã xong màn: app cũng đếm.
  await svc.tutorialResult(result(10, { matchId: 'm_l4', won: false, lost: true }), T0 + 10);
  assert.equal(kv.state.tutorial.losses[10], 4);
  assert.equal(validateState(kv.state, config), null);
});

test('trọn đường: ván thật → matchSettlements → PlayerDO.tutorialResult → tutorialComplete (màn 3 thắng; màn 10 thua ghi lần thua)', async () => {
  const { kv, svc } = await newService();
  const h3 = ranTutorial(3, 77);
  const [s3] = matchSettlements(h3, h3.getResult()!, config);
  assert.ok(s3.kind === 'tutorial' && s3.uid === ME.uid && s3.won && !s3.lost);
  assert.equal(await svc.tutorialResult({ matchId: s3.matchId, level: s3.level, won: s3.won, lost: s3.lost, at: T0 }, T0), 'recorded');
  assert.equal(okReply(await cmd(svc, 'tutorialComplete', { level: 3, matchId: s3.matchId })).state.items.includes('dice_wood'), true);

  let lostSeed = 0;
  for (let seed = 1; seed <= 40 && lostSeed === 0; seed++) if (ranTutorial(10, seed).getResult()!.winner !== 0) lostSeed = seed;
  assert.ok(lostSeed > 0, 'không thấy ván màn 10 nào thua');
  const h10 = ranTutorial(10, lostSeed);
  const [s10] = matchSettlements(h10, h10.getResult()!, config);
  assert.ok(s10.kind === 'tutorial' && !s10.won && s10.lost);
  await svc.tutorialResult({ matchId: s10.matchId, level: s10.level, won: s10.won, lost: s10.lost, at: T0 }, T0);
  assert.equal(kv.state.tutorial.losses[10], 1);
  assert.equal(errCode(await cmd(svc, 'tutorialComplete', { level: 10, matchId: s10.matchId })), 'invalid', 'thua không nhận thưởng');
});

// ============================================================
//  Chặn online khi chưa xong màn 1–3 (quyết định 13)
// ============================================================

test('chặn online: có state mà chưa xong màn 1–3 → không được; xong cả ba → được; tài khoản CHƯA có state (app cũ) → được', async () => {
  const kv = new FakeKv();
  const svc = new StateService(kv, seededRand(1), config);
  assert.equal(await svc.onlineAllowed(T0), true, 'chưa có state: chuyển tiếp, cho qua');
  await svc.initState(T0);
  assert.equal(await svc.onlineAllowed(T0), false);
  for (const level of [1, 2]) {
    await svc.tutorialResult(result(level), T0);
    await cmd(svc, 'tutorialComplete', { level, matchId: `m_${level}` });
    assert.equal(await svc.onlineAllowed(T0), false, `mới xong tới màn ${level}`);
  }
  await svc.tutorialResult(result(3), T0);
  await cmd(svc, 'tutorialComplete', { level: 3, matchId: 'm_3' });
  assert.equal(await svc.onlineAllowed(T0), true);
});

test('onboardingDone: cần đúng màn 1, 2, 3 (xong màn 4–10 mà thiếu một trong ba thì chưa)', () => {
  assert.equal(ONBOARDING_LEVELS, 3);
  const done = (completed: number[]) => onboardingDone(stateWith({ tutorial: { completed, losses: {} } }));
  assert.equal(done([]), false);
  assert.equal(done([1, 2, 3]), true);
  assert.equal(done([3, 2, 1, 4]), true);
  assert.equal(done([1, 3, 4, 5, 6, 7, 8, 9, 10]), false);
});

test('lời từ chối online: HTTP 403 { error: tutorialRequired }, WebSocket đóng mã 4424', () => {
  assert.deepEqual(TUTORIAL_REQUIRED, { status: 403, body: { error: 'tutorialRequired' }, close: 4424 });
  assert.equal(CLOSE_TUTORIAL, 4424);
  assert.equal(ERROR_STATUS.limit, 409);
});

test('recordTutorialResult: màn không có trong cấu hình → ném lỗi (không nuốt âm thầm)', () => {
  assert.throws(() => recordTutorialResult(stateWith(), config, { matchId: 'm_z', level: 99, won: true, lost: false, at: T0 }), /99/);
});

test('Cửa hàng mở khi thắng màn 3 (user 04/12/2026); mở bù cho tài khoản đã qua màn đó trước khi đổi cấu hình', async () => {
  assert.deepEqual(rulesOf(3).unlocksOnWin, ['CuaHang']);
  const base = stateWith();
  const won3 = stateWith({ tutorial: { completed: [1, 2, 3], losses: {} }, features: [] });
  assert.deepEqual(catchUpFeatures(won3, config).features, ['CuaHang']);
  assert.equal(catchUpFeatures(base, config), base, 'chưa qua màn nào: không đổi (cùng tham chiếu)');
  const had = stateWith({ tutorial: { completed: [1, 2, 3], losses: {} }, features: ['CuaHang'] });
  assert.equal(catchUpFeatures(had, config), had, 'đã có: không đổi');
  const lost10 = stateWith({ tutorial: { completed: [1, 2, 3], losses: { 10: 3 } }, features: ['CuaHang'] });
  assert.deepEqual(catchUpFeatures(lost10, config).features.sort(), ['CuaHang', 'XepHang']);

  // GET /v1/state: tài khoản cũ đã thắng 1–3 mà chưa có CuaHang → có ngay, ghi một lần; gọi lại không ghi thêm.
  const { kv, svc } = await newService();
  kv.data.set(STATE_KEY, { ...kv.state, tutorial: { completed: [1, 2, 3], losses: {} }, features: [] });
  kv.puts = 0;
  const r = await svc.getState(T0 + 1_000);
  assert.ok(r.ok);
  assert.deepEqual(r.state.features, ['CuaHang']);
  assert.equal(kv.puts, 1);
  await svc.getState(T0 + 2_000);
  assert.equal(kv.puts, 1, 'lần sau cùng ngày: không ghi');
});
