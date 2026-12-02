import { test } from 'node:test';
import assert from 'node:assert/strict';
import { MONEY_MAX, PROFILE_MAX_CHARS, Profile, applyPut, parseProfilePut, profileProblem } from '../src/game/profile';

/** Hồ sơ trống đúng như máy gửi cho tài khoản mới. */
function empty(): Profile {
  return {
    quyt: 0, ngoc: 0, items: [], unseen: [], features: [], completed: [], losses: {}, equipped: {},
    daily: { count: 0, last: '' }, offerStart: '', gacha: { pity: 0, spins: 0, history: '' }, topUps: [],
    quest: {}, ach: {}, recentRanks: [], mail: { items: '', giftSent: false },
  };
}

function full(): Profile {
  return {
    ...empty(),
    quyt: 1250, ngoc: 300,
    items: ['dice_wood', 'cardback_1', 'title_graduate'], unseen: ['cardback_1'], features: ['XepHang'],
    completed: [1, 2, 3], losses: { '4': 2 },
    equipped: { Dice: 'dice_wood', Character: 'char_capy_ca' },
    daily: { count: 3, last: '2026-12-01' }, offerStart: '2026-11-20',
    gacha: { pity: 12, spins: 40, history: 'a|b\nc|d' }, topUps: ['ngoc_100'],
    quest: { day: '2026-12-01', claimed: '1,2' }, ach: { tiers: 'x:1' }, recentRanks: [1, 3, 2],
    mail: { items: JSON.stringify({ items: [{ id: 'a', ngoc: 300, claimed: true }] }), giftSent: true },
  };
}

test('hồ sơ: trống và đầy đủ đều hợp lệ', () => {
  assert.equal(profileProblem(empty()), null);
  assert.equal(profileProblem(full()), null);
});

test('hồ sơ: số âm, số lẻ, quá lớn bị từ chối', () => {
  assert.equal(profileProblem({ ...full(), ngoc: -1 }), 'ngoc');
  assert.equal(profileProblem({ ...full(), quyt: 1.5 }), 'quyt');
  assert.equal(profileProblem({ ...full(), ngoc: MONEY_MAX + 1 }), 'ngoc');
});

test('hồ sơ: đồ không có trong game, trùng, "MỚI" của món chưa có', () => {
  assert.equal(profileProblem({ ...full(), items: ['dice_vang_khoi'] }), 'items');
  assert.equal(profileProblem({ ...full(), items: ['dice_wood', 'dice_wood'] }), 'items');
  assert.equal(profileProblem({ ...full(), unseen: ['dice_bac_ha'] }), 'unseen');
  assert.equal(profileProblem({ ...full(), features: ['BayLen'] }), 'features');
});

test('hồ sơ: trang bị — món mặc định luôn được, món chưa có / sai loại thì không', () => {
  assert.equal(profileProblem({ ...full(), equipped: { Dice: 'dice_capy_cam' } }), null);
  assert.equal(profileProblem({ ...full(), equipped: { Dice: 'dice_hoang_kim' } }), 'equipped:Dice');
  assert.equal(profileProblem({ ...full(), equipped: { CardBack: 'dice_wood' } }), 'equipped:CardBack');
  assert.equal(profileProblem({ ...full(), equipped: { Hat: 'dice_wood' } }), 'equipped');
});

test('hồ sơ: màn Hướng dẫn ngoài 1..10', () => {
  assert.equal(profileProblem({ ...full(), completed: [11] }), 'completed');
  assert.equal(profileProblem({ ...full(), completed: [1, 1] }), 'completed');
  assert.equal(profileProblem({ ...full(), losses: { '0': 1 } }), 'losses');
});

test('hồ sơ: thiếu / thừa trường, ngày sai dạng, thư hỏng, hạng ngoài 1..4', () => {
  const p = full();
  delete p.mail;
  assert.equal(profileProblem(p), 'missing:mail');
  assert.equal(profileProblem({ ...full(), coins: 1 }), 'unknownField:coins');
  assert.equal(profileProblem({ ...full(), daily: { count: 1, last: 'hôm qua' } }), 'daily');
  assert.equal(profileProblem({ ...full(), mail: { items: '{hỏng', giftSent: false } }), 'mail');
  assert.equal(profileProblem({ ...full(), recentRanks: [5] }), 'recentRanks');
  assert.equal(profileProblem({ ...full(), topUps: ['ngoc_999999'] }), 'topUps');
});

test('PUT: thân quá lớn / không phải JSON / thiếu baseRev', () => {
  assert.equal(parseProfilePut('x'.repeat(PROFILE_MAX_CHARS + 1)), 'tooBig');
  assert.equal(parseProfilePut('{'), 'notJson');
  assert.equal(parseProfilePut(JSON.stringify({ profile: empty() })), 'baseRev');
  assert.deepEqual(parseProfilePut(JSON.stringify({ baseRev: 0, profile: empty() })), { baseRev: 0, profile: empty() });
});

test('PUT: đúng bản đang cất thì ghi và tăng rev; lệch rev thì trả bản đang cất', () => {
  const start = { rev: 0, profile: null };
  const a = applyPut(start, 0, full());
  assert.deepEqual(a.result, { ok: true, rev: 1 });
  assert.equal(a.next?.rev, 1);
  const stale = applyPut(a.next!, 0, empty());
  assert.equal(stale.next, null);
  assert.deepEqual(stale.result, { ok: false, current: a.next });
});
