// Hồ sơ người khác (K27) + nhân vật trong ván lấy từ `equipped` (câu 10, StateService.playInfo).
import { test } from 'node:test';
import assert from 'node:assert/strict';
import { buildCardStats } from '../src/game/economy/card';
import { DELETED_KEY, STATE_KEY, StateService } from '../src/game/economy/stateService';
import { FakeKv, config, owning, stateWith } from './ecoHelpers';
import { T0, seededRand } from './helpers';

test('buildCardStats: trang bị, số liệu, chuỗi ngày, 5 hạng; không có uid / email / tiền / đồ', () => {
  const base = owning(stateWith(), 'char_capy_ca_sau', 'dice_bac_ha', 'back_to_ong');
  const s = {
    ...base,
    equipped: { ...base.equipped, Character: 'char_capy_ca_sau', Dice: 'dice_bac_ha', CardBack: 'back_to_ong' },
    stats: { played: 12, wins: 5, relics: 30, auctions: 9 },
    ach: { ...base.ach, streak: 4, streakBest: 7 },
    recentRanks: [1, 3, 2],
    quyt: 999, ngoc: 888,
  };
  const c = buildCardStats(s, config);
  assert.equal(c.characterId, 'char_capy_ca_sau');
  assert.equal(c.diceId, 'dice_bac_ha');
  assert.equal(c.backId, 'back_to_ong');
  assert.deepEqual([c.played, c.wins, c.relics, c.auctions, c.streak], [12, 5, 30, 9, 4], 'streak = chuỗi hiện tại, không phải streakBest');
  assert.deepEqual(c.recentRanks, [1, 3, 2]);
  assert.notEqual(c.recentRanks, s.recentRanks, 'bản sao');
  assert.deepEqual(Object.keys(c).sort(), ['areaDone', 'areaTotal', 'auctions', 'backId', 'characterId', 'diceId', 'played', 'recentRanks', 'relics', 'streak', 'wins']);
  assert.ok(!JSON.stringify(c).includes('999') && !JSON.stringify(c).includes('888'));
});

test('buildCardStats: areaDone = số thành tựu của khu có ÍT NHẤT 1 bậc đã nhận; areaTotal = số thành tựu của khu, đúng thứ tự khu trong cấu hình', () => {
  const s0 = stateWith();
  const fresh = buildCardStats(s0, config);
  assert.deepEqual(fresh.areaDone, config.achievements.map(() => 0));
  assert.deepEqual(fresh.areaTotal, config.achievements.map(a => a.achievements.length));
  assert.ok(fresh.areaTotal.length >= 3, 'SelfCard lấy 3 khu đầu');

  const [a0, a1, a2] = config.achievements;
  const s = {
    ...s0,
    ach: {
      ...s0.ach,
      tiers: {
        [a0.achievements[0].id]: 3,   // nhiều bậc vẫn tính 1
        [a0.achievements[1].id]: 1,
        [a0.achievements[2].id]: 0,   // 0 bậc: không tính
        [a1.achievements[4].id]: 2,
        [a2.achievements[0].id]: 1,
      },
    },
  };
  const c = buildCardStats(s, config);
  assert.deepEqual(c.areaDone.slice(0, 3), [2, 1, 1]);
});

test('cardStats qua StateService: chưa có state / vừa xoá → null; có state → số liệu, KHÔNG ghi gì', async () => {
  const kv = new FakeKv();
  const svc = new StateService(kv, seededRand(7), config);
  assert.equal(await svc.cardStats(T0), null);
  await svc.initState(T0);
  const puts = kv.puts;
  const c = await svc.cardStats(T0);
  assert.equal(c?.characterId, 'char_capy_ca');
  assert.equal(c?.played, 0);
  assert.equal(kv.puts, puts);
  kv.data.set(DELETED_KEY, T0);
  assert.equal(await svc.cardStats(T0 + 1), null);
});

test('playInfo: chưa có state → được + nhân vật null (giữ ?char=); có state → nhân vật đang dùng, chặn online theo Hướng dẫn 1–3', async () => {
  const kv = new FakeKv();
  const svc = new StateService(kv, seededRand(7), config);
  assert.deepEqual(await svc.playInfo(T0), { onlineAllowed: true, characterId: null });
  await svc.initState(T0);
  assert.deepEqual(await svc.playInfo(T0), { onlineAllowed: false, characterId: 'char_capy_ca' });
  assert.equal(await svc.onlineAllowed(T0), false);

  const s = owning(stateWith({ tutorial: { completed: [1, 2, 3], losses: {} } }), 'char_capy_ca_sau');
  kv.data.set(STATE_KEY, { ...s, equipped: { ...s.equipped, Character: 'char_capy_ca_sau' } });
  assert.deepEqual(await svc.playInfo(T0), { onlineAllowed: true, characterId: 'char_capy_ca_sau' });
  assert.equal(await svc.onlineAllowed(T0), true);
  // Chỉ đọc: MỘT lần get, không ghi.
  const puts = kv.puts, reads = kv.reads.length;
  await svc.playInfo(T0);
  assert.equal(kv.puts, puts);
  assert.equal(kv.reads.length, reads + 1);
});
