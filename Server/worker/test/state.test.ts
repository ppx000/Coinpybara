// Khối `state` (Đợt 0): tài khoản mới, các điều bất biến, dấu "đã xoá".
import { test } from 'node:test';
import assert from 'node:assert/strict';
import { economyConfig } from '../src/game/economy/config';
import {
  DELETED_KEEP_MS, IDEM_MAX, MONEY_MAX, State, defaultEquipped, deletedStill, newState, publicState, validateState,
} from '../src/game/economy/state';
import { LEGACY_PROFILE_KEY, STATE_KEY, StateService } from '../src/game/economy/stateService';
import { FakeKv } from './ecoHelpers';
import { T0, seededRand } from './helpers';

const cfg = economyConfig();
const fresh = () => newState(cfg, T0);
/** Bản sao có sửa — kiểm một điều bất biến một lúc. */
const with_ = (patch: (s: any) => void): unknown => { const s = structuredClone(fresh()) as any; patch(s); return s; };   // eslint-disable-line @typescript-eslint/no-explicit-any
const problem = (patch: (s: any) => void) => validateState(with_(patch), cfg);   // eslint-disable-line @typescript-eslint/no-explicit-any

test('tài khoản mới: có sẵn đồ mặc định + đang dùng chúng, mọi thứ khác trống, qua kiểm bất biến', () => {
  const s = fresh();
  assert.equal(validateState(s, cfg), null);
  assert.equal(s.v, 2);
  assert.equal(s.rev, 1);
  assert.equal(s.createdAt, T0);
  assert.equal(s.quyt, 0);
  assert.equal(s.ngoc, 0);
  assert.deepEqual(s.items, ['char_capy_ca', 'dice_capy_cam', 'back_capycoin', 'face_nguyen_ban']);
  assert.deepEqual(s.equipped, { Character: 'char_capy_ca', Dice: 'dice_capy_cam', CardBack: 'back_capycoin', CardFace: 'face_nguyen_ban' });
  assert.deepEqual(s.unseen, []);
  assert.deepEqual(s.features, []);
  assert.deepEqual(s.tutorial, { completed: [], losses: {} });
  assert.deepEqual(s.daily, { count: 0, last: '' });
  assert.deepEqual(s.gacha, { pity: 0, spins: 0, history: [] });
  assert.deepEqual(s.idem, []);
  assert.equal(s.giftGiven, false);
  assert.deepEqual(defaultEquipped(cfg), s.equipped);
});

test('publicState bỏ idem, giữ phần còn lại', () => {
  const s = fresh();
  const p = publicState({ ...s, idem: [{ reqId: 'abcdefgh', op: 'seen', rev: 2 }] });
  assert.equal('idem' in p, false);
  assert.equal(p.rev, s.rev);
  assert.deepEqual(p.items, s.items);
});

test('state vừa tạo không dùng chung mảng / object với lần tạo khác', () => {
  const a = fresh(), b = fresh();
  a.items.push('dice_wood');
  a.quest.total['ShopPurchase'] = 5;
  assert.equal(b.items.length, 4);
  assert.deepEqual(b.quest.total, {});
});

test('bất biến: số dư và rev', () => {
  assert.match(problem(s => { s.quyt = -1; })!, /quyt/);
  assert.match(problem(s => { s.ngoc = -5; })!, /ngoc/);
  assert.match(problem(s => { s.quyt = 1.5; })!, /quyt/);
  assert.match(problem(s => { s.ngoc = MONEY_MAX + 1; })!, /ngoc/);
  assert.equal(problem(s => { s.quyt = MONEY_MAX; }), null);
  assert.match(problem(s => { s.rev = 0; })!, /rev/);
  assert.match(problem(s => { s.v = 1; })!, /version/);
});

test('bất biến: đồ có thật, không trùng, đồ mặc định luôn có, MỚI chỉ cho đồ đang có', () => {
  assert.match(problem(s => { s.items.push('khong_co_mon_nay'); })!, /items/);
  assert.match(problem(s => { s.items.push('char_capy_ca'); })!, /items/);
  assert.match(problem(s => { s.items = s.items.filter((i: string) => i !== 'dice_capy_cam'); })!, /missingDefault/);
  assert.match(problem(s => { s.unseen = ['dice_wood']; })!, /unseen/);
  assert.equal(problem(s => { s.items.push('dice_wood'); s.unseen = ['dice_wood']; }), null);
  assert.equal(problem(s => { s.items.push('title_graduate'); }), null);
});

test('bất biến: trang bị phải là đồ đang có, đúng ô, ô có món mặc định thì không được trống', () => {
  assert.match(problem(s => { s.equipped.Dice = 'dice_wood'; })!, /equipped:Dice/);              // chưa có
  assert.match(problem(s => { s.items.push('dice_wood'); s.equipped.CardBack = 'dice_wood'; })!, /equipped:CardBack/);   // sai ô
  assert.match(problem(s => { s.equipped.Hat = 'dice_capy_cam'; })!, /equipped:Hat/);
  assert.match(problem(s => { s.items.push('title_graduate'); s.equipped.Outfit = 'title_graduate'; })!, /equipped:Outfit/);   // không có ô
  assert.match(problem(s => { delete s.equipped.Dice; })!, /missing:Dice/);
  assert.equal(problem(s => { s.items.push('dice_wood'); s.equipped.Dice = 'dice_wood'; }), null);
});

test('bất biến: tính năng, Hướng dẫn, quà ngày', () => {
  assert.match(problem(s => { s.features = ['BayLen']; })!, /features/);
  assert.equal(problem(s => { s.features = ['XepHang', 'CuaHang']; }), null);
  assert.match(problem(s => { s.tutorial.completed = [11]; })!, /tutorial/);
  assert.match(problem(s => { s.tutorial.completed = [1, 1]; })!, /tutorial/);
  assert.match(problem(s => { s.tutorial.losses = { '0': 1 }; })!, /tutorial/);
  assert.equal(problem(s => { s.tutorial.completed = [1, 2, 3]; s.tutorial.losses = { '4': 2 }; }), null);
  assert.match(problem(s => { s.daily.count = 8; })!, /daily/);
  assert.match(problem(s => { s.daily.last = '03/12/2026'; })!, /daily/);
  assert.equal(problem(s => { s.daily = { count: 3, last: '2026-12-03' }; }), null);
});

test('bất biến: Rung Cây (bảo hiểm, lịch sử không vượt tối đa, dòng hợp lệ), gói Nạp', () => {
  assert.match(problem(s => { s.gacha.pity = -1; })!, /gacha/);
  const row = { n: 1, kind: 'Quyt', itemId: '', quyt: 50, tier: 2, at: T0 };
  assert.equal(problem(s => { s.gacha = { pity: 3, spins: 3, history: [row] }; }), null);
  assert.match(problem(s => { s.gacha.history = [{ ...row, kind: 'Lạ' }]; })!, /gacha:history/);
  assert.match(problem(s => { s.gacha.history = Array.from({ length: cfg.shop.gacha.historyMax + 1 }, () => row); })!, /historyLength/);
  assert.match(problem(s => { s.topUps = ['ngoc_7']; })!, /topUps/);
  assert.equal(problem(s => { s.topUps = ['ngoc_100']; }), null);
});

test('bất biến: nhiệm vụ (tên stat, hộp, id) và thành tựu (bậc không vượt mốc)', () => {
  assert.match(problem(s => { s.quest.total = { KhongCoStat: 1 }; })!, /quest/);
  assert.match(problem(s => { s.quest.daily = { NormalGamePlayed: -1 }; })!, /quest/);
  assert.equal(problem(s => { s.quest.daily = { NormalGamePlayed: 2 }; s.quest.total = { NormalGamePlayed: 12, ShopPurchase: 1 }; }), null);
  assert.match(problem(s => { s.quest.chests = [0]; })!, /quest:chests/);
  assert.match(problem(s => { s.quest.chests = [30, 30]; })!, /quest:chests/);
  assert.equal(problem(s => { s.quest.chests = [31]; }), null, 'điểm hộp đổi giữa ngày (trang quản trị) không làm state hỏng');
  assert.equal(problem(s => { s.quest.chests = [30, 60]; }), null);
  assert.match(problem(s => { s.quest.claimed = ['d_play']; })!, /quest:claimed/);       // d_play là nhiệm vụ ngày
  assert.match(problem(s => { s.quest.dailyCounted = ['j_win']; })!, /quest:dailyCounted/);
  assert.equal(problem(s => { s.quest.claimed = ['j_win']; s.quest.dailyCounted = ['d_play']; }), null);
  assert.match(problem(s => { s.ach.tiers = { c_chars: 4 }; })!, /ach:tiers/);           // chỉ 3 bậc
  assert.match(problem(s => { s.ach.tiers = { khong_co: 1 }; })!, /ach:tiers/);
  assert.equal(problem(s => { s.ach.tiers = { c_chars: 3 }; s.ach.recent = ['c_chars']; }), null);
  assert.match(problem(s => { s.ach.streak = 5; s.ach.streakBest = 3; })!, /ach:numbers/);
});

test('bất biến: hạng gần đây, số liệu hồ sơ, idem', () => {
  assert.match(problem(s => { s.recentRanks = [1, 2, 3, 4, 1, 2]; })!, /recentRanks/);
  assert.match(problem(s => { s.recentRanks = [5]; })!, /recentRanks/);
  assert.match(problem(s => { s.stats.wins = -1; })!, /stats/);
  const e = (i: number) => ({ reqId: `req-${String(i).padStart(4, '0')}`, op: 'seen', rev: 2 });
  assert.equal(problem(s => { s.idem = Array.from({ length: IDEM_MAX }, (_, i) => e(i)); }), null);
  assert.match(problem(s => { s.idem = Array.from({ length: IDEM_MAX + 1 }, (_, i) => e(i)); })!, /idem/);
  assert.match(problem(s => { s.idem = [e(1), e(1)]; })!, /idem/);
});

test('không phải object / thiếu trường thì từ chối', () => {
  assert.equal(validateState(null, cfg), 'notObject');
  assert.equal(validateState([], cfg), 'notObject');
  const noQuest = structuredClone(fresh()) as Partial<State>;
  delete noQuest.quest;
  assert.ok(validateState(noQuest, cfg));
});

test('dấu đã xoá: còn hạn đúng 2 giờ', () => {
  assert.equal(DELETED_KEEP_MS, 2 * 60 * 60_000);
  assert.equal(deletedStill(undefined, T0), false);
  assert.equal(deletedStill(null, T0), false);
  assert.equal(deletedStill(T0, T0), true);
  assert.equal(deletedStill(T0, T0 + DELETED_KEEP_MS - 1), true);
  assert.equal(deletedStill(T0, T0 + DELETED_KEEP_MS), false);
});

test('initState: tạo state mới thì xoá khoá `profile` cũ (dữ liệu "Lưu hộ" không chuyển)', async () => {
  const kv = new FakeKv();
  kv.data.set(LEGACY_PROFILE_KEY, { rev: 5, profile: { quyt: 999 } });
  const svc = new StateService(kv, seededRand(7), cfg);
  const r = await svc.initState(T0);
  assert.equal(r.ok && r.created, true);
  assert.equal(kv.data.has(LEGACY_PROFILE_KEY), false);
  assert.equal(kv.data.has(STATE_KEY), true);
  assert.equal(kv.state.quyt, 0);
});
