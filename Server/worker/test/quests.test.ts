// Nhiệm vụ (Đợt 3): tiến độ, điểm + hộp quà, nhận thưởng Hành trình, sang ngày mới, trần tiền (409 limit).
import { test } from 'node:test';
import assert from 'node:assert/strict';
import { ERROR_STATUS } from '../src/game/economy/commands';
import { bumpQuestStat } from '../src/game/economy/questStat';
import { questPoints, questProgress } from '../src/game/economy/quests';
import { MONEY_MAX, State } from '../src/game/economy/state';
import { addDays, applied, config, ctxAt, errCode, okReply, run, stateWith, vnTime } from './ecoHelpers';

const DAY = '2026-12-04';
const NOW = vnTime(DAY, 10);
const ctx = (now = NOW) => ctxAt(now);

/** State đã cộng bộ đếm qua bumpQuestStat (đúng đường ván thật đi). */
function counted(...adds: [Parameters<typeof bumpQuestStat>[2], number][]): State {
  let s = stateWith();
  for (const [stat, n] of adds) s = bumpQuestStat(s, config, stat, n, NOW);
  return s;
}

test('tiến độ: kẹp ở mục tiêu; Hằng ngày đọc bộ đếm hôm nay, Hành trình đọc tích luỹ', () => {
  const s = counted(['NormalGamePlayed', 5]);
  const play = config.quests.daily.find(d => d.id === 'd_play')!;     // mục tiêu 2
  const play10 = config.quests.journey.find(d => d.id === 'j_play10')!;   // mục tiêu 10
  assert.equal(questProgress(s, play, true), 2);
  assert.equal(questProgress(s, play10, false), 5);
  assert.equal(questProgress(stateWith(), play, true), 0);
});

test('TutorialLevelsDone tự tính từ các màn đã xong (màn 1..mục tiêu), không đọc bộ đếm', () => {
  const tut = config.quests.journey.find(d => d.id === 'j_tut')!;
  assert.equal(questProgress(stateWith(), tut, false), 0);
  const s = stateWith({ tutorial: { completed: [1, 2, 3, 5], losses: {} } });
  assert.equal(questProgress(s, tut, false), 4);
  const all = stateWith({ tutorial: { completed: [1, 2, 3, 4, 5, 6, 7, 8, 9, 10], losses: {} } });
  assert.equal(questProgress(all, tut, false), 10);
});

test('điểm hôm nay: tổng thưởng nhiệm vụ Hằng ngày đã xong, dừng ở dailyPointsMax', () => {
  assert.equal(questPoints(stateWith(), config), 0);
  assert.equal(questPoints(counted(['NormalGamePlayed', 2]), config), 25);
  assert.equal(questPoints(counted(['NormalGamePlayed', 2], ['MinigamePlayed', 1]), config), 40);
  const everything = counted(['NormalGamePlayed', 2], ['AuctionWon', 3], ['RelicDiceRolled', 6], ['RelicGained', 3], ['MysteryBought', 1], ['MinigamePlayed', 1]);
  assert.equal(config.quests.daily.reduce((n, d) => n + d.reward, 0), 120, 'cấu hình: tổng 120 điểm, trần 100');
  assert.equal(questPoints(everything, config), config.quests.dailyPointsMax);
});

test('hộp quà: chưa đủ điểm → notReady; đủ → +Ngọc một lần; mở lại → alreadyClaimed; hộp khác độc lập', () => {
  let s = counted(['NormalGamePlayed', 2]);   // 25 điểm
  assert.equal(errCode(run(s, 'questChest', { index: 0 }, ctx()).reply), 'notReady');
  s = counted(['NormalGamePlayed', 2], ['MinigamePlayed', 1]);   // 40 điểm: hộp 30 điểm mở được, hộp 60 chưa
  const e = run(s, 'questChest', { index: 0 }, ctx());
  const s2 = applied(e);
  assert.equal(s2.ngoc, s.ngoc + 20);
  assert.deepEqual(s2.quest.chests, [30]);
  assert.deepEqual(okReply(e.reply).result, { index: 0, ngoc: 20 });
  assert.equal(errCode(run(s2, 'questChest', { index: 0 }, ctx()).reply), 'alreadyClaimed');
  assert.equal(errCode(run(s2, 'questChest', { index: 1 }, ctx()).reply), 'notReady');
  assert.equal(run(s2, 'questChest', { index: 0 }, ctx()).next, null, 'lỗi không ghi');
  // Thêm nhiệm vụ → hộp 60 điểm mở được.
  const s3 = bumpQuestStat(bumpQuestStat(s2, config, 'AuctionWon', 3, NOW), config, 'RelicDiceRolled', 6, NOW);   // +20 +20 = 80
  const s4 = applied(run(s3, 'questChest', { index: 1 }, ctx()));
  assert.equal(s4.ngoc, s3.ngoc + 30);
  assert.deepEqual(s4.quest.chests, [30, 60]);
});

test('hộp quà: chỉ số sai → invalid', () => {
  const s = counted(['NormalGamePlayed', 2]);
  for (const bad of [-1, 3, 1.5, '0', null, undefined]) assert.equal(errCode(run(s, 'questChest', { index: bad }, ctx()).reply), 'invalid', String(bad));
});

test('sang ngày mới (0 giờ VN): bộ đếm Hằng ngày + hộp đã mở về trống; hộp đủ điểm mà chưa mở thì MẤT; Hành trình giữ', () => {
  const s = counted(['NormalGamePlayed', 2], ['MinigamePlayed', 1]);   // đủ 40 điểm hôm nay, chưa mở hộp nào
  assert.equal(s.quest.day, DAY);
  // 23:59 vẫn cùng ngày → mở được.
  assert.ok(run(s, 'questChest', { index: 0 }, ctx(vnTime(DAY, 23, 59, 59, 999))).next != null);
  // 00:00 ngày kế → hộp hôm qua đã mất (notReady), không ghi.
  const e = run(s, 'questChest', { index: 0 }, ctx(vnTime(addDays(DAY, 1), 0)));
  assert.equal(errCode(e.reply), 'notReady');
  assert.equal(e.next, null);
  // Hôm qua đã mở hộp: sang ngày mới mở lại được sau khi đủ điểm mới.
  const opened = applied(run(s, 'questChest', { index: 0 }, ctx()));
  const nextDay = vnTime(addDays(DAY, 1), 8);
  const fresh = bumpQuestStat(opened, config, 'NormalGamePlayed', 2, nextDay);
  assert.deepEqual(fresh.quest.chests, [], 'hộp đã mở của hôm qua được xoá');
  assert.equal(fresh.quest.daily.NormalGamePlayed, 2, 'bộ đếm ngày mới chỉ có phần mới');
  assert.equal(fresh.quest.total.NormalGamePlayed, 4, 'tích luỹ giữ');
  assert.equal(fresh.quest.day, addDays(DAY, 1));
  // Hộp quà sang ngày mới mở được khi cùng ngày đã đủ 30 điểm: d_play 25 chưa đủ, thêm d_mini.
  const day2 = bumpQuestStat(fresh, config, 'MinigamePlayed', 1, nextDay);
  assert.ok(run(day2, 'questChest', { index: 0 }, ctx(nextDay)).next != null);
});

test('Hành trình: chưa đủ → notReady; đủ → +Ngọc đúng một lần; nhận lại → alreadyClaimed; không tự trôi qua ngày', () => {
  const half = counted(['NormalGamePlayed', 9]);
  assert.equal(errCode(run(half, 'questClaim', { id: 'j_play10' }, ctx()).reply), 'notReady');
  const s = counted(['NormalGamePlayed', 10]);
  const e = run(s, 'questClaim', { id: 'j_play10' }, ctx());
  const s2 = applied(e);
  assert.equal(s2.ngoc, s.ngoc + 50);
  assert.deepEqual(s2.quest.claimed, ['j_play10']);
  assert.deepEqual(okReply(e.reply).result, { id: 'j_play10', ngoc: 50 });
  assert.equal(errCode(run(s2, 'questClaim', { id: 'j_play10' }, ctx()).reply), 'alreadyClaimed');
  // Tích luỹ không reset theo ngày: sang ngày khác vẫn đã nhận.
  assert.equal(errCode(run(s2, 'questClaim', { id: 'j_play10' }, ctx(vnTime(addDays(DAY, 3), 1))).reply), 'alreadyClaimed');
});

test('Hành trình: dòng Hướng dẫn tự tính (10 màn), DailyQuestsDone cộng khi nhiệm vụ Hằng ngày xong, id sai / Hằng ngày không có Nhận → invalid', () => {
  const tut = stateWith({ tutorial: { completed: [1, 2, 3, 4, 5, 6, 7, 8, 9], losses: {} } });
  assert.equal(errCode(run(tut, 'questClaim', { id: 'j_tut' }, ctx()).reply), 'notReady');
  const all = stateWith({ tutorial: { completed: [1, 2, 3, 4, 5, 6, 7, 8, 9, 10], losses: {} } });
  assert.equal(applied(run(all, 'questClaim', { id: 'j_tut' }, ctx())).ngoc, 100);

  const d = counted(['NormalGamePlayed', 2]);   // d_play xong → DailyQuestsDone = 1
  assert.equal(d.quest.total.DailyQuestsDone, 1);
  const many = { ...d, quest: { ...d.quest, total: { ...d.quest.total, DailyQuestsDone: 20 } } };
  assert.equal(applied(run(many, 'questClaim', { id: 'j_daily20' }, ctx())).ngoc, 150);

  const s = counted(['NormalGamePlayed', 2]);
  for (const id of ['d_play', 'nope', '', 5]) assert.equal(errCode(run(s, 'questClaim', { id }, ctx()).reply), 'invalid', String(id));
});

test('trần tiền: lệnh của người chơi làm vượt MONEY_MAX → 409 limit, không ghi; vừa chạm trần thì được', () => {
  const s = counted(['NormalGamePlayed', 10]);   // j_play10 thưởng 50 Ngọc
  const over = { ...s, ngoc: MONEY_MAX - 10 };
  const e = run(over, 'questClaim', { id: 'j_play10' }, ctx());
  assert.equal(errCode(e.reply), 'limit');
  assert.equal(e.next, null);
  assert.equal(ERROR_STATUS.limit, 409);
  const exact = { ...s, ngoc: MONEY_MAX - 50 };
  assert.equal(applied(run(exact, 'questClaim', { id: 'j_play10' }, ctx())).ngoc, MONEY_MAX);
  // Hộp quà cũng bị chặn, và gửi lại sau khi bớt Ngọc thì xét lại từ đầu (lỗi không nhớ reqId).
  const chestState = { ...counted(['NormalGamePlayed', 2], ['MinigamePlayed', 1]), ngoc: MONEY_MAX - 5 };
  assert.equal(errCode(run(chestState, 'questChest', { index: 0 }, ctx()).reply), 'limit');
});
