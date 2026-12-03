// Thành tựu (Đợt 3): tiến độ từng bộ đếm, nhận từng bậc (vượt nhiều mốc một lúc), số xu lớn nhất, chuỗi ngày ghé (quyết định 12).
import { test } from 'node:test';
import assert from 'node:assert/strict';
import { achievementProgress, claimedTiers, recordVisit, reportCoinsHeld } from '../src/game/economy/achievements';
import { AchievementDef } from '../src/game/economy/config';
import { ACH_RECENT_MAX, State } from '../src/game/economy/state';
import { addDays, applied, config, ctxAt, errCode, newService, okReply, owning, run, stateWith, vnTime } from './ecoHelpers';

const DAY = '2026-12-04';
const NOW = vnTime(DAY, 10);
const ctx = () => ctxAt(NOW);
const def = (id: string): AchievementDef => config.achievementById.get(id)!;
const withTotal = (s: State, total: Record<string, number>): State => ({ ...s, quest: { ...s.quest, total: { ...s.quest.total, ...total } } });
const claim = (s: State, id: string, tier: number) => run(s, 'achClaim', { id, tier }, ctx());

test('tiến độ Sưu Tầm: đếm đồ đang có theo ô / độ hiếm (món mặc định tính là có)', () => {
  const s0 = stateWith();
  assert.equal(achievementProgress(s0, config, def('c_chars')), 1);   // Capy Cá
  assert.equal(achievementProgress(s0, config, def('c_dice')), 1);
  assert.equal(achievementProgress(s0, config, def('c_backs')), 1);
  assert.equal(achievementProgress(s0, config, def('c_items')), 4);   // 4 món mặc định
  assert.equal(achievementProgress(s0, config, def('c_faces')), 0);
  assert.equal(achievementProgress(s0, config, def('c_bee')), 0);
  assert.equal(achievementProgress(s0, config, def('c_legend')), 0);
  const s = owning(s0, 'char_vit', 'dice_hoang_kim', 'char_bumblebara', 'face_capy_quyt', 'cardback_1');
  assert.equal(achievementProgress(s, config, def('c_chars')), 3);
  assert.equal(achievementProgress(s, config, def('c_dice')), 2);
  assert.equal(achievementProgress(s, config, def('c_backs')), 2);
  assert.equal(achievementProgress(s, config, def('c_faces')), 1);
  assert.equal(achievementProgress(s, config, def('c_bee')), 1);
  assert.equal(achievementProgress(s, config, def('c_legend')), 3, 'Bumblebara + xúc xắc Hoàng Kim + mặt thẻ Capy Quýt đều Huyền thoại');
  assert.equal(achievementProgress(s, config, def('c_items')), 9);
  // Món thưởng Hướng dẫn không có trong Cửa hàng (danh hiệu) không tính vào "tổng số món".
  assert.equal(achievementProgress(owning(s0, 'title_graduate'), config, def('c_items')), 4);
});

test('tiến độ Dấu Chân dùng chung bộ đếm Nhiệm vụ; xu lớn nhất, chuỗi tốt nhất, lượt quay, màn Hướng dẫn, bộ đồ đầy đủ; dòng khoá luôn 0', () => {
  const s = withTotal(stateWith({
    gacha: { pity: 0, spins: 57, history: [] }, tutorial: { completed: [1, 2, 3], losses: {} },
    ach: { tiers: {}, recent: [], coinsMax: 33, streak: 2, streakBest: 9, lastDay: DAY, fullset: true },
  }), { NormalGamePlayed: 12, AuctionWon: 21, RelicGained: 55, NormalGameWon: 6, JailWinner: 1 });
  const p = (id: string) => achievementProgress(s, config, def(id));
  assert.deepEqual(['j_games', 'j_bids', 'j_relics', 'j_wins', 'j_secret'].map(p), [12, 21, 55, 6, 1]);
  assert.deepEqual(['j_rich', 'j_streak', 'c_tree', 'j_grad', 'c_fullset'].map(p), [33, 9, 57, 3, 1]);
  assert.equal(p('j_friends'), 0, 'dòng khoá');
  assert.equal(p('r_first'), 0, 'dòng khoá');
});

test('nhận thưởng: đúng một bậc mỗi lệnh; vượt nhiều mốc cùng lúc thì nhận lần lượt, không nhảy cóc, không nhận hai lần', () => {
  const s = withTotal(stateWith(), { NormalGamePlayed: 60 });   // mốc 10, 50, 200 — đạt hai bậc đầu
  const e1 = claim(s, 'j_games', 1);
  const s1 = applied(e1);
  assert.equal(s1.ngoc, 10);
  assert.deepEqual(okReply(e1.reply).result, { id: 'j_games', tier: 1, ngoc: 10 });
  assert.equal(claimedTiers(s1, def('j_games')), 1);
  assert.equal(errCode(claim(s1, 'j_games', 1).reply), 'alreadyClaimed');
  assert.equal(errCode(claim(s1, 'j_games', 3).reply), 'notReady', 'bậc 3 chưa đủ mốc + nhảy cóc');
  assert.equal(errCode(claim(s, 'j_games', 2).reply), 'notReady', 'chưa nhận bậc 1 mà đòi bậc 2');
  const s2 = applied(claim(s1, 'j_games', 2));
  assert.equal(s2.ngoc, 30);   // 10 + 20
  assert.equal(errCode(claim(s2, 'j_games', 3).reply), 'notReady', '60 < 200');
  assert.equal(errCode(claim(s2, 'j_games', 2).reply), 'alreadyClaimed');
  // Đạt cả ba mốc một lúc → ba lệnh liên tiếp trả đủ 10 + 20 + 40.
  let all = withTotal(stateWith(), { NormalGamePlayed: 500 });
  for (const t of [1, 2, 3]) all = applied(claim(all, 'j_games', t));
  assert.equal(all.ngoc, 70);
  assert.equal(all.ach.tiers.j_games, 3);
  assert.equal(errCode(claim(all, 'j_games', 3).reply), 'alreadyClaimed');
});

test('nhận thưởng: huy chương gần nhất mới trước, không trùng, tối đa 9', () => {
  let s = withTotal(stateWith(), { NormalGamePlayed: 10, AuctionWon: 20, RelicGained: 50, NormalGameWon: 5 });
  s = applied(claim(s, 'j_games', 1));
  s = applied(claim(s, 'j_bids', 1));
  s = applied(claim(s, 'j_relics', 1));
  assert.deepEqual(s.ach.recent, ['j_relics', 'j_bids', 'j_games']);
  s = withTotal(s, { NormalGamePlayed: 50 });
  s = applied(claim(s, 'j_games', 2));
  assert.deepEqual(s.ach.recent, ['j_games', 'j_relics', 'j_bids'], 'nhận lại thành tựu cũ thì đưa lên đầu, không trùng');
  assert.equal(ACH_RECENT_MAX, 9);
  const ids = config.achievements.flatMap(a => a.achievements).filter(a => !a.locked).map(a => a.id);
  assert.ok(ids.length > 9);
  const many: State = { ...s, ach: { ...s.ach, recent: ids.slice(0, 9).filter(i => i !== 'j_wins') } };
  const next = applied(claim(withTotal(many, { NormalGameWon: 5 }), 'j_wins', 1));
  assert.equal(next.ach.recent.length, Math.min(9, many.ach.recent.length + 1));
  assert.equal(next.ach.recent[0], 'j_wins');
});

test('nhận thưởng: id / bậc sai → invalid; dòng khoá → locked; thưởng bậc bị kẹp chỉ số', () => {
  const s = withTotal(stateWith(), { NormalGamePlayed: 500 });
  for (const args of [{ id: 'nope', tier: 1 }, { id: 'j_games', tier: 0 }, { id: 'j_games', tier: 4 }, { id: 'j_games', tier: 1.5 }, { id: 'j_games' }, { tier: 1 }]) {
    assert.equal(errCode(run(s, 'achClaim', args, ctx()).reply), 'invalid', JSON.stringify(args));
  }
  assert.equal(errCode(claim(s, 'j_friends', 1).reply), 'locked');
  assert.equal(errCode(claim(s, 'r_first', 1).reply), 'locked');
});

test('Sưu Tầm nhận được ngay khi có đồ; bộ đồ đầy đủ đã đạt thì giữ dù đổi lại đồ mặc định', () => {
  let s = owning(stateWith(), 'char_vit', 'char_capy_ca_sau');   // 3 nhân vật → mốc 1 của c_chars
  assert.equal(applied(claim(s, 'c_chars', 1)).ngoc, 10);
  s = { ...stateWith(), ach: { ...stateWith().ach, fullset: true } };
  assert.equal(applied(claim(s, 'c_fullset', 1)).ngoc, 30);
});

test('xu lớn nhất: chỉ giữ số lớn nhất, không đổi thì trả nguyên state; Đại Gia Phố Hồ mốc 30', () => {
  const s = stateWith();
  const a = reportCoinsHeld(s, 25);
  assert.equal(a.ach.coinsMax, 25);
  assert.equal(reportCoinsHeld(a, 10), a);
  assert.equal(reportCoinsHeld(a, 25), a);
  assert.equal(errCode(claim(a, 'j_rich', 1).reply), 'notReady');
  assert.equal(applied(claim(reportCoinsHeld(a, 31), 'j_rich', 1)).ngoc, 30);
});

test('chuỗi ngày (AchievementService.RecordVisit): hôm qua đã ghé → +1; cách ≥ 2 ngày → về 1; cùng ngày giữ; best = chuỗi dài nhất', () => {
  let s = stateWith();
  const at = (d: string) => vnTime(d, 12);
  s = recordVisit(s, at(DAY));
  assert.deepEqual([s.ach.streak, s.ach.streakBest, s.ach.lastDay], [1, 1, DAY]);
  assert.equal(recordVisit(s, at(DAY)), s, 'cùng ngày: không đổi (cùng tham chiếu)');
  assert.equal(recordVisit(s, vnTime(DAY, 23, 59, 59)), s);
  s = recordVisit(s, at(addDays(DAY, 1)));
  s = recordVisit(s, at(addDays(DAY, 2)));
  assert.deepEqual([s.ach.streak, s.ach.streakBest], [3, 3]);
  s = recordVisit(s, at(addDays(DAY, 4)));   // bỏ một ngày
  assert.deepEqual([s.ach.streak, s.ach.streakBest, s.ach.lastDay], [1, 3, addDays(DAY, 4)]);
  s = recordVisit(s, at(addDays(DAY, 5)));
  assert.deepEqual([s.ach.streak, s.ach.streakBest], [2, 3]);
  // Sang ngày đúng 0 giờ VN.
  const edge = recordVisit(stateWith({ ach: { ...stateWith().ach, streak: 4, streakBest: 4, lastDay: DAY } }), vnTime(addDays(DAY, 1), 0));
  assert.equal(edge.ach.streak, 5);
  // Ngày đã ghi nằm SAU hôm nay (đồng hồ lệch): giữ chuỗi, chỉ ghi lại ngày.
  const future = recordVisit(stateWith({ ach: { ...stateWith().ach, streak: 4, streakBest: 6, lastDay: addDays(DAY, 3) } }), at(DAY));
  assert.deepEqual([future.ach.streak, future.ach.streakBest, future.ach.lastDay], [4, 6, DAY]);
});

test('GET /v1/state: lần đầu mỗi ngày VN ghi chuỗi ngày (một lần ghi), lần sau cùng ngày không ghi; 7 ngày liền → nhận được Chăm Ghé Hồ', async () => {
  const { kv, svc } = await newService(undefined, vnTime(DAY, 8));
  kv.puts = 0;
  const first = await svc.getState(vnTime(DAY, 9));
  assert.ok(first.ok);
  assert.equal(first.state.ach.streak, 1);
  assert.equal(kv.puts, 1);
  await svc.getState(vnTime(DAY, 20));
  await svc.getState(vnTime(DAY, 23, 59));
  assert.equal(kv.puts, 1, 'cùng ngày VN: không ghi');
  for (let i = 1; i <= 6; i++) await svc.getState(vnTime(addDays(DAY, i), 7));
  assert.equal(kv.state.ach.streak, 7);
  assert.equal(kv.state.ach.streakBest, 7);
  assert.equal(kv.state.rev, 1 + 7, 'mỗi ngày đúng một lần tăng rev');
  const e = run(kv.state, 'achClaim', { id: 'j_streak', tier: 1 }, ctxAt(vnTime(addDays(DAY, 6), 8)));
  assert.equal(applied(e).ngoc, 20);
  // Bỏ ngày → chuỗi về 1, best giữ 7; mỗi lần GET sang ngày mới cũng làm mới nhiệm vụ Hằng ngày.
  const later = await svc.getState(vnTime(addDays(DAY, 9), 7));
  assert.ok(later.ok);
  assert.deepEqual([later.state.ach.streak, later.state.ach.streakBest], [1, 7]);
  assert.equal(later.state.quest.day, addDays(DAY, 9));
});

test('GET /v1/state qua 0 giờ VN: nhiệm vụ Hằng ngày của hôm qua đã làm mới khi app tải lại', async () => {
  const { kv, svc } = await newService(undefined, vnTime(DAY, 8));
  const s = kv.state;
  kv.data.set('state', { ...s, quest: { ...s.quest, day: DAY, daily: { NormalGamePlayed: 2 }, chests: [30], dailyCounted: ['d_play'], total: { NormalGamePlayed: 2, DailyQuestsDone: 1 } } });
  const r = await svc.getState(vnTime(addDays(DAY, 1), 0, 0, 1));
  assert.ok(r.ok);
  assert.deepEqual([r.state.quest.daily, r.state.quest.chests, r.state.quest.dailyCounted], [{}, [], []]);
  assert.deepEqual(r.state.quest.total, { NormalGamePlayed: 2, DailyQuestsDone: 1 });
});
