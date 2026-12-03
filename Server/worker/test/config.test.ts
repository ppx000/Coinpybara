// Cấu hình kinh tế (Đợt 0 máy chủ giữ dữ liệu): đọc đúng dạng + kiểm chéo các file JSON Unity xuất ra — bắt chuyện quên xuất / xuất
// sai / sửa tay trước khi deploy (id gacha phải có trong danh sách đồ, id nhiệm vụ không trùng, mọi stat / counter có bộ tính...).
import { test } from 'node:test';
import assert from 'node:assert/strict';
import achievementsData from '../src/game/config/achievements.json';
import questsData from '../src/game/config/quests.json';
import shopData from '../src/game/config/shop.json';
import profileCatalog from '../src/game/profileCatalog.json';
import tutorialData from '../src/game/tutorialLevels.json';
import {
  ACHIEVEMENT_COUNTERS, EconomyConfig, QUEST_STATS, SLOTS, buildConfig, economyConfig,
} from '../src/game/economy/config';

const cfg = economyConfig();
const raw = () => structuredClone({ shop: shopData, quests: questsData, achievements: achievementsData, tutorial: tutorialData }) as
  { shop: any; quests: any; achievements: any; tutorial: any };   // eslint-disable-line @typescript-eslint/no-explicit-any

const isDay = (s: string) => /^\d{4}-\d{2}-\d{2}$/.test(s) && new Date(`${s}T00:00:00Z`).toISOString().startsWith(s);

function dup(list: readonly string[]): string[] {
  return list.filter((x, i) => list.indexOf(x) !== i);
}

// ============================================================
//  ĐỌC + KIỂM DẠNG
// ============================================================

test('cấu hình thật đọc được, số lượng đúng với Unity', () => {
  assert.equal(cfg.shop.items.length, 17);
  assert.equal(cfg.itemById.size, 18);   // + title_graduate (thưởng màn 10, không có trong Cửa hàng)
  assert.equal(cfg.shop.topUps.length, 6);
  assert.equal(cfg.quests.daily.length, 6);
  assert.equal(cfg.quests.journey.length, 8);
  assert.equal(cfg.quests.chests.length, 3);
  assert.equal(cfg.achievements.length, 3);
  assert.equal(cfg.achievementById.size, 27);
  assert.equal(cfg.tutorial.length, 10);
  assert.equal(cfg.levels, 10);
  assert.deepEqual(cfg.features, ['XepHang', 'CuaHang']);
  assert.equal(economyConfig(), cfg, 'dựng một lần');
});

test('món thưởng không có trong Cửa hàng (danh hiệu) có mặt nhưng không trang bị / không mua được', () => {
  const t = cfg.itemById.get('title_graduate');
  assert.ok(t);
  assert.equal(t.slot, null);
  assert.equal(t.locked, true);
  assert.equal(t.price, 0);
});

test('JSON sai dạng thì buildConfig ném lỗi nói rõ chỗ sai', () => {
  const stat = raw();
  stat.quests.daily[0].stat = 'KhongCoStatNay';
  assert.throws(() => buildConfig(stat), /quests\.daily\[0\]\.stat/);
  const slot = raw();
  slot.shop.items[0].slot = 'Hat';
  assert.throws(() => buildConfig(slot), /shop\.items\[0\]\.slot/);
  const counter = raw();
  counter.achievements.areas[0].achievements[0].counter = 'Bay';
  assert.throws(() => buildConfig(counter), /counter/);
  const missing = raw();
  delete missing.shop.gacha;
  assert.throws(() => buildConfig(missing), /shop\.gacha/);
  const frac = raw();
  frac.shop.items[2].price = 12.5;
  assert.throws(() => buildConfig(frac), /price/);
  const win = raw();
  win.tutorial.levels[0].winCondition = 'Bay';
  assert.throws(() => buildConfig(win), /winCondition/);
});

// ============================================================
//  CỬA HÀNG
// ============================================================

test('đồ: id duy nhất, giá không âm, món bán được thì giá dương, mỗi ô có món mặc định', () => {
  assert.deepEqual(dup(cfg.shop.items.map(i => i.id)), []);
  for (const it of cfg.shop.items) {
    assert.ok(it.price >= 0, `${it.id}: giá âm`);
    if (!it.locked && !it.ownedByDefault) assert.ok(it.price > 0, `${it.id}: món bán được (không khoá) mà giá ${it.price}`);
    if (it.ownedByDefault) assert.equal(it.price, 0, `${it.id}: món mặc định mà có giá`);
  }
  for (const slot of SLOTS) {
    const inSlot = cfg.shop.items.filter(i => i.slot === slot);
    if (inSlot.length > 0) assert.ok(inSlot.some(i => i.ownedByDefault), `ô ${slot} có đồ mà không có món mặc định`);
  }
});

test('quà ngày: đủ 7 ngày, số dương', () => {
  assert.equal(cfg.shop.dailyQuyt.length, 7);
  assert.ok(cfg.shop.dailyQuyt.every(n => n > 0));
});

test('ưu đãi: id có trong đồ và bán được, mốc chung đúng dạng ngày, chu kỳ ≥ 1', () => {
  assert.ok(cfg.shop.offers.ids.length > 0);
  for (const id of cfg.shop.offers.ids) {
    const it = cfg.itemById.get(id);
    assert.ok(it, `ưu đãi ${id} không có trong đồ`);
    assert.ok(!it.locked && !it.ownedByDefault && it.price > 0, `ưu đãi ${id} không mua được`);
  }
  assert.deepEqual(dup(cfg.shop.offers.ids), []);
  assert.ok(isDay(cfg.shop.offers.start), `mốc ưu đãi "${cfg.shop.offers.start}" sai dạng`);
  assert.ok(cfg.shop.offers.periodDays >= 1);
});

test('Rung Cây: id có trong đồ, trọng số, giá, bảo hiểm, lịch sử', () => {
  const g = cfg.shop.gacha;
  const limited = cfg.itemById.get(g.limited.id);
  assert.ok(limited, `nhân vật giới hạn ${g.limited.id} không có trong đồ`);
  assert.equal(limited.slot, 'Character');
  assert.ok(g.common.ids.length > 0);
  for (const id of g.common.ids) {
    const it = cfg.itemById.get(id);
    assert.ok(it, `nhân vật thường ${id} không có trong đồ`);
    assert.equal(it.slot, 'Character', `${id} không phải nhân vật`);
  }
  assert.ok(!g.common.ids.includes(g.limited.id), 'nhân vật giới hạn nằm trong nhóm thường');
  assert.deepEqual(dup(g.common.ids), []);
  assert.ok(g.limited.weight >= 0 && g.common.weight >= 0 && g.quyt.every(t => t.weight >= 0 && t.amount > 0));
  assert.ok(g.limited.weight + g.common.weight + g.quyt.reduce((s, t) => s + t.weight, 0) > 0, 'tổng trọng số bằng 0');
  assert.ok(g.quyt.length > 0);
  assert.ok(isDay(g.start), `ngày bắt đầu "${g.start}" sai dạng`);
  assert.ok(g.days >= 0);
  assert.ok(g.costOne > 0 && g.costTen > 0 && g.costTen <= g.costOne * 10, 'giá 10 lượt không được đắt hơn 10 lần giá 1 lượt');
  assert.ok(g.pity >= 1 && g.historyMax >= 1);
  assert.ok(g.duplicateQuyt >= 0 && g.limitedOwnedQuyt >= 0);
});

test('gói Nạp: id duy nhất dạng ngoc_<số>, số Ngọc dương', () => {
  assert.deepEqual(dup(cfg.shop.topUps.map(p => p.id)), []);
  for (const p of cfg.shop.topUps) {
    assert.ok(p.ngoc > 0);
    assert.equal(p.id, `ngoc_${p.ngoc}`);
  }
});

// ============================================================
//  NHIỆM VỤ
// ============================================================

test('nhiệm vụ: id không trùng (cả hai nhóm), stat đã biết, mục tiêu / thưởng hợp lệ', () => {
  const all = [...cfg.quests.daily, ...cfg.quests.journey];
  assert.deepEqual(dup(all.map(q => q.id)), []);
  for (const q of all) {
    assert.ok((QUEST_STATS as readonly string[]).includes(q.stat), `${q.id}: stat ${q.stat} chưa có bộ tính`);
    assert.ok(q.target >= 1 && q.reward > 0, `${q.id}: mục tiêu / thưởng sai`);
  }
  assert.equal(cfg.questById.size, all.length);
});

test('nhiệm vụ: hộp quà theo điểm đạt được, mốc không trùng', () => {
  const { chests, daily, dailyPointsMax } = cfg.quests;
  assert.deepEqual(dup(chests.map(c => String(c.points))), []);
  const reachable = Math.min(dailyPointsMax, daily.reduce((s, q) => s + q.reward, 0));
  for (const c of chests) assert.ok(c.points >= 1 && c.points <= reachable && c.ngoc > 0, `hộp ${c.points} điểm không đạt được hoặc sai`);
});

test('nhiệm vụ Hành trình: màn Hướng dẫn trong khoảng có thật', () => {
  for (const q of cfg.quests.journey.filter(x => x.stat === 'TutorialLevelsDone')) assert.ok(q.target <= cfg.levels, `${q.id}: ${q.target} màn > ${cfg.levels}`);
  for (const q of [...cfg.quests.daily, ...cfg.quests.journey].filter(x => x.stat === 'EquippedOtherCharacter')) assert.equal(q.target, 1);
});

// ============================================================
//  THÀNH TỰU
// ============================================================

test('thành tựu: id không trùng, counter đã biết, mốc tăng dần, thưởng cùng độ dài', () => {
  const ids = cfg.achievements.flatMap(a => a.achievements.map(d => d.id));
  assert.deepEqual(dup(ids), []);
  assert.deepEqual(dup(cfg.achievements.map(a => a.id)), []);
  for (const a of cfg.achievements) {
    for (const d of a.achievements) {
      assert.ok((ACHIEVEMENT_COUNTERS as readonly string[]).includes(d.counter), `${d.id}: counter ${d.counter} chưa có bộ tính`);
      assert.ok(d.targets.length > 0 && d.rewards.length === d.targets.length, `${d.id}: mốc / thưởng lệch độ dài`);
      d.targets.forEach((t, i) => {
        assert.ok(t >= 1 && d.rewards[i] >= 0, `${d.id}: bậc ${i + 1} sai`);
        if (i > 0) assert.ok(t > d.targets[i - 1], `${d.id}: mốc không tăng dần`);
      });
      if (d.counter === 'None') assert.ok(d.locked || a.locked, `${d.id}: không có bộ đếm mà không khoá`);
    }
  }
});

test('thành tựu: bộ đếm lấy từ Nhiệm vụ thì tên trùng một QuestStat', () => {
  const fromQuest = ['NormalGamePlayed', 'AuctionWon', 'RelicGained', 'NormalGameWon', 'CoinsHeldMax', 'JailWinner', 'TutorialLevelsDone'];
  for (const c of fromQuest) {
    assert.ok((ACHIEVEMENT_COUNTERS as readonly string[]).includes(c) && (QUEST_STATS as readonly string[]).includes(c), `${c} thiếu ở một bên`);
  }
});

test('thành tựu Sưu Tầm: mốc không vượt số đồ có thật', () => {
  const max: Record<string, number> = {
    CharactersOwned: cfg.shop.items.filter(i => i.slot === 'Character').length,
    DiceOwned: cfg.shop.items.filter(i => i.slot === 'Dice').length,
    CardBacksOwned: cfg.shop.items.filter(i => i.slot === 'CardBack').length,
    NonDefaultFaceOwned: 1,
    ItemsOwned: cfg.shop.items.length,
    FullSetEquipped: 1,
    BumblebaraOwned: 1,
    LegendaryOwned: cfg.shop.items.filter(i => i.rarity === 'Legendary').length,
    TutorialLevelsDone: cfg.levels,
  };
  for (const a of cfg.achievements) {
    for (const d of a.achievements) {
      if (d.counter in max) assert.ok(d.targets.at(-1)! <= max[d.counter], `${d.id}: mốc cuối ${d.targets.at(-1)} > tối đa ${max[d.counter]}`);
    }
  }
  const bee = cfg.itemById.get('char_bumblebara');   // ShopIds.Bumblebara, thành tựu "Ong Vàng Ghé Thăm"
  assert.ok(bee && bee.rarity === 'Legendary', 'thiếu char_bumblebara');
});

// ============================================================
//  HƯỚNG DẪN
// ============================================================

test('Hướng dẫn: màn 1..N liền nhau, thưởng / tính năng đã biết, kiểu thắng đúng loại màn', () => {
  assert.deepEqual(cfg.tutorial.map(l => l.level), cfg.tutorial.map((_, i) => i + 1));
  for (const l of cfg.tutorial) {
    assert.ok(l.reward.quyt >= 0);
    if (l.reward.unlockItemId != null) assert.ok(cfg.itemById.has(l.reward.unlockItemId), `màn ${l.level}: món thưởng ${l.reward.unlockItemId} không có`);
    for (const f of l.unlocksOnWin) assert.ok(cfg.features.includes(f));
    if (l.unlockFeaturesAfterLosses > 0) assert.ok(l.unlocksOnWin.length > 0, `màn ${l.level}: thua mở tính năng mà không có tính năng nào`);
    // Thắng: Guided = làm hết bước; Explore = hết chồng bài; Graduation = về đích đầu tiên (TutorialManager).
    const expected = { Guided: 'AllStepsDone', Explore: 'ScriptedDeckExhausted', Graduation: 'FinishFirst' }[l.type];
    assert.equal(l.winCondition, expected, `màn ${l.level} (${l.type})`);
  }
  assert.deepEqual(cfg.tutorial.filter(l => l.mustBuy.length > 0).map(l => l.level), [2, 3]);
});

// ============================================================
//  KHỚP VỚI DANH SÁCH ĐỒ CŨ (profileCatalog.json, bỏ ở Đợt 7)
// ============================================================

test('khớp profileCatalog.json: cùng đồ, ô, mặc định, tính năng, số màn, gói Nạp', () => {
  const old = profileCatalog as { items: { id: string; slot: string | null; default: boolean }[]; features: string[]; levels: number; topUps: string[] };
  assert.deepEqual(old.items.map(i => i.id).sort(), [...cfg.itemById.keys()].sort());
  for (const o of old.items) {
    const it = cfg.itemById.get(o.id)!;
    assert.equal(it.slot, o.slot, `${o.id}: ô`);
    assert.equal(it.ownedByDefault, o.default, `${o.id}: mặc định`);
  }
  assert.deepEqual([...old.features].sort(), [...cfg.features].sort());
  assert.equal(old.levels, cfg.levels);
  assert.deepEqual([...old.topUps].sort(), cfg.shop.topUps.map(p => p.id).sort());
});

test('EconomyConfig: mọi bảng tra cứu khớp danh sách gốc', () => {
  const c: EconomyConfig = cfg;
  assert.equal(c.questById.size, c.quests.daily.length + c.quests.journey.length);
  assert.equal(c.achievementById.size, c.achievements.reduce((s, a) => s + a.achievements.length, 0));
});
