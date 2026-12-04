// Phần chỉnh cấu hình (economy/overrides.ts, Phụ lục A + B của Docs/KeHoach_CauHinhMayChu.md): kiểm hợp lệ từng loại lỗi, ghép lên gốc,
// rút lại dạng mục. Hàm thuần.
import { test } from 'node:test';
import assert from 'node:assert/strict';
import { BASE_GIFT, economyConfig } from '../src/game/economy/config';
import {
  GachaSection, QuestsSection, RewardsSection, SECTION_NAMES, SectionName, Sections, ShopSection, applySections, extractSection, validateSection,
} from '../src/game/economy/overrides';
import { validateState } from '../src/game/economy/state';
import { stateWith } from './ecoHelpers';

const base = economyConfig();
const get = <T>(name: SectionName): T => structuredClone(extractSection(base, name)) as T;
const paths = (name: SectionName, v: unknown): string[] => validateSection(name, v, base).map(e => e.path);
/** Sửa bản gốc của mục rồi kiểm: trả danh sách đường dẫn lỗi. */
function bad<T>(name: SectionName, edit: (v: T) => void): string[] {
  const v = get<T>(name);
  edit(v);
  return paths(name, v);
}

test('gốc: món có cờ hidden = false, quà thư dạng mẫu {cach}/{ngoc}, chờ máy 30 s, bảo trì trống + bản app 0.2.0, phiên bản 0', () => {
  assert.equal(base.shop.items.length, 17);
  assert.ok(base.shop.items.every(i => i.hidden === false));
  assert.equal(base.itemById.get('title_graduate')!.hidden, false);
  assert.equal(base.botAfterMs, 30_000);
  assert.deepEqual(base.gate, { maintenanceUntil: '', minAppVersion: '0.2.0' });
  assert.equal(base.gift.ngoc, 300);
  assert.ok(base.gift.welcome.paragraphs[0].includes('{cach}') && base.gift.welcome.paragraphs[1].includes('{ngoc}'));
  assert.equal(base.configVersion, 0);
});

test('mọi mục rút từ gốc đều qua kiểm (hai bên khớp nhau) và ghép lại ra đúng gốc', () => {
  const sections: Record<string, unknown> = {};
  for (const name of SECTION_NAMES) {
    assert.deepEqual(validateSection(name, extractSection(base, name), base), [], name);
    sections[name] = extractSection(base, name);
  }
  const r = applySections(base, sections, 7);
  assert.deepEqual(r.errors, []);
  assert.equal(r.cfg!.configVersion, 7);
  for (const name of SECTION_NAMES) assert.deepEqual(extractSection(r.cfg!, name), extractSection(base, name), name);
});

test('ghép: đổi giá + ẩn món, ưu đãi, quà 7 ngày, gói nạp — món vắng trong mục giữ số gốc', () => {
  const r = applySections(base, { shop: {
    items: { dice_bac_ha: { price: 123, hidden: true } },
    offers: { ids: ['char_capy_ca_sau', 'face_capy_quyt'], start: '2027-01-01', periodDays: 7 },
    dailyQuyt: [1, 2, 3, 4, 5, 6, 7],
    topUps: { ngoc_100: { ngoc: 150, firstTimeDouble: false } },
  } satisfies ShopSection }, 5);
  const c = r.cfg!;
  assert.deepEqual(r.errors, []);
  const dice = c.itemById.get('dice_bac_ha')!;
  assert.equal(dice.price, 123);
  assert.equal(dice.hidden, true);
  assert.equal(c.itemById.get('dice_keo_dau')!.price, 700, 'món không có trong mục giữ giá gốc');
  assert.deepEqual(c.shop.offers, { ids: ['char_capy_ca_sau', 'face_capy_quyt'], start: '2027-01-01', periodDays: 7 });
  assert.deepEqual(c.shop.dailyQuyt, [1, 2, 3, 4, 5, 6, 7]);
  assert.deepEqual(c.shop.topUps.find(t => t.id === 'ngoc_100'), { id: 'ngoc_100', ngoc: 150, firstTimeDouble: false });
  assert.equal(c.shop.topUps.find(t => t.id === 'ngoc_300')!.ngoc, 300);
  assert.equal(base.itemById.get('dice_bac_ha')!.price, 400, 'gốc không bị sửa');
  assert.equal(validateState(stateWith(), c), null, 'state mới vẫn hợp lệ với cấu hình ghép');
});

test('ghép: Rung Cây, nhiệm vụ, thành tựu, thưởng Hướng dẫn + quà thư, ghép bàn, bảo trì', () => {
  const gacha = get<GachaSection>('gacha');
  gacha.costOne = 80; gacha.costTen = 700; gacha.pity = 30; gacha.days = 10; gacha.quyt = [{ amount: 500, weight: 1 }];
  const quests = get<QuestsSection>('quests');
  quests.dailyPointsMax = 90; quests.chests = [{ points: 20, ngoc: 5 }, { points: 50, ngoc: 6 }, { points: 90, ngoc: 7 }];
  quests.daily.d_play = { target: 5, reward: 11 };
  const rewards = get<RewardsSection>('rewards');
  rewards.tutorialQuyt['3'] = 77;
  rewards.gift.ngoc = 450;
  rewards.gift.welcome = { subject: 'Hello {cach}', paragraphs: ['Nhận {ngoc} Ngọc nhé'] };
  const r = applySections(base, {
    gacha, quests, rewards,
    achievements: { c_chars: { targets: [2, 4, 8], rewards: [1, 2, 3] } },
    matchmaking: { botAfterSeconds: 45 },
    maintenance: { until: '15:00 hôm nay', minAppVersion: '0.3.0' },
  }, 9);
  assert.deepEqual(r.errors, []);
  const c = r.cfg!;
  assert.equal(c.shop.gacha.costOne, 80);
  assert.equal(c.shop.gacha.historyMax, base.shop.gacha.historyMax, 'historyMax giữ trong code');
  assert.equal(c.shop.gacha.pity, 30);
  assert.deepEqual(c.shop.gacha.quyt, [{ amount: 500, weight: 1 }]);
  assert.equal(c.quests.dailyPointsMax, 90);
  assert.deepEqual(c.quests.chests[0], { points: 20, ngoc: 5 });
  const play = c.questById.get('d_play')!.def;
  assert.deepEqual([play.target, play.reward, play.stat], [5, 11, 'NormalGamePlayed']);
  assert.deepEqual(c.achievementById.get('c_chars')!.targets, [2, 4, 8]);
  assert.equal(c.achievementById.get('c_chars')!.counter, 'CharactersOwned');
  assert.equal(c.tutorial.find(l => l.level === 3)!.reward.quyt, 77);
  assert.equal(c.tutorial.find(l => l.level === 2)!.reward.quyt, base.tutorial.find(l => l.level === 2)!.reward.quyt);
  assert.equal(c.gift.ngoc, 450);
  assert.equal(c.gift.welcome.subject, 'Hello {cach}');
  assert.equal(c.gift.link.subject, BASE_GIFT.link.subject);
  assert.equal(c.botAfterMs, 45_000);
  assert.deepEqual(c.gate, { maintenanceUntil: '15:00 hôm nay', minAppVersion: '0.3.0' });
  assert.equal(validateState(stateWith(), c), null);
});

test('kiểm shop: giá, cờ ẩn, mã lạ, thiếu / thừa trường', () => {
  assert.deepEqual(bad<ShopSection>('shop', v => { v.items.khong_co = { price: 1, hidden: false }; }), ['shop.items.khong_co']);
  assert.deepEqual(bad<ShopSection>('shop', v => { v.items.dice_bac_ha.price = -1; }), ['shop.items.dice_bac_ha.price']);
  assert.deepEqual(bad<ShopSection>('shop', v => { v.items.dice_bac_ha.price = 12.5; }), ['shop.items.dice_bac_ha.price']);
  assert.deepEqual(bad<ShopSection>('shop', v => { (v.items.dice_bac_ha as { hidden: unknown }).hidden = 'có'; }), ['shop.items.dice_bac_ha.hidden']);
  assert.deepEqual(bad<ShopSection>('shop', v => { delete (v.items.dice_bac_ha as { price?: number }).price; }), ['shop.items.dice_bac_ha.price']);
  assert.deepEqual(bad<ShopSection>('shop', v => { (v.items.dice_bac_ha as Record<string, unknown>).moi = 1; }), ['shop.items.dice_bac_ha.moi']);
  assert.deepEqual(bad<ShopSection>('shop', v => { delete (v as Partial<ShopSection>).offers; }), ['shop.offers']);
  assert.deepEqual(bad<ShopSection>('shop', v => { v.dailyQuyt.pop(); }), ['shop.dailyQuyt']);
  assert.deepEqual(bad<ShopSection>('shop', v => { v.dailyQuyt[2] = -5; }), ['shop.dailyQuyt[2]']);
  assert.deepEqual(bad<ShopSection>('shop', v => { v.topUps.ngoc_100.ngoc = 0; }), ['shop.topUps.ngoc_100.ngoc']);
  assert.deepEqual(bad<ShopSection>('shop', v => { v.topUps.ngoc_lạ = { ngoc: 1, firstTimeDouble: false }; }), ['shop.topUps.ngoc_lạ']);
  assert.deepEqual(paths('shop', null), ['shop']);
  assert.deepEqual(paths('shop', []), ['shop']);
});

test('kiểm ưu đãi: món có thật, bán được (giá > 0, không khoá), không ẩn, không trùng; ngày + chu kỳ', () => {
  assert.deepEqual(bad<ShopSection>('shop', v => { v.offers.ids = ['khong_co']; }), ['shop.offers.ids[0]']);
  assert.deepEqual(bad<ShopSection>('shop', v => { v.offers.ids = ['dice_bac_ha', 'dice_bac_ha']; }), ['shop.offers.ids[1]']);
  assert.deepEqual(bad<ShopSection>('shop', v => { v.offers.ids = ['char_capy_ca']; }), ['shop.offers.ids[0]'], 'giá 0');
  assert.deepEqual(bad<ShopSection>('shop', v => { v.offers.ids = ['capy_new_1']; }), ['shop.offers.ids[0]'], 'bị khoá');
  const hidden = validateSection('shop', (() => {
    const v = get<ShopSection>('shop');
    v.items.dice_keo_dau.hidden = true;   // dice_keo_dau đang là ưu đãi
    return v;
  })(), base);
  assert.deepEqual(hidden.map(e => e.path), ['shop.offers.ids[1]']);
  assert.match(hidden[0].message, /ẩn/);
  // giá về 0 trong cùng mục cũng làm ưu đãi hỏng
  assert.deepEqual(bad<ShopSection>('shop', v => { v.items.dice_keo_dau.price = 0; }), ['shop.offers.ids[1]']);
  assert.deepEqual(bad<ShopSection>('shop', v => { v.offers.start = '2026-13-40'; }), ['shop.offers.start']);
  assert.deepEqual(bad<ShopSection>('shop', v => { v.offers.start = '03/12/2026'; }), ['shop.offers.start']);
  assert.deepEqual(bad<ShopSection>('shop', v => { v.offers.periodDays = 0; }), ['shop.offers.periodDays']);
});

test('kiểm Rung Cây: mã thật, trọng số ≥ 0 và tổng > 0, số nguyên đúng miền', () => {
  assert.deepEqual(bad<GachaSection>('gacha', v => { v.limited.id = 'khong_co'; }), ['gacha.limited.id']);
  assert.deepEqual(bad<GachaSection>('gacha', v => { v.common.ids = []; }), ['gacha.common.ids']);
  assert.deepEqual(bad<GachaSection>('gacha', v => { v.common.ids = ['char_capy_ca_sau', 'char_capy_ca_sau']; }), ['gacha.common.ids[1]']);
  assert.deepEqual(bad<GachaSection>('gacha', v => { v.limited.weight = -1; }), ['gacha.limited.weight']);
  assert.deepEqual(bad<GachaSection>('gacha', v => { v.quyt[0].weight = Number.NaN; }), ['gacha.quyt[0].weight']);
  assert.deepEqual(bad<GachaSection>('gacha', v => { v.limited.weight = 0; v.common.weight = 0; v.quyt.forEach(t => { t.weight = 0; }); }), ['gacha'], 'tổng trọng số 0');
  assert.deepEqual(bad<GachaSection>('gacha', v => { v.quyt[1].amount = 0; }), ['gacha.quyt[1].amount']);
  assert.deepEqual(bad<GachaSection>('gacha', v => { v.costOne = 0; }), ['gacha.costOne']);
  assert.deepEqual(bad<GachaSection>('gacha', v => { v.costTen = -3; }), ['gacha.costTen']);
  assert.deepEqual(bad<GachaSection>('gacha', v => { v.pity = 0; }), ['gacha.pity']);
  assert.deepEqual(bad<GachaSection>('gacha', v => { v.days = -1; }), ['gacha.days']);
  assert.deepEqual(bad<GachaSection>('gacha', v => { v.start = '2026-02-30'; }), ['gacha.start']);
  assert.deepEqual(bad<GachaSection>('gacha', v => { v.duplicateQuyt = -1; }), ['gacha.duplicateQuyt']);
  assert.deepEqual(bad<GachaSection>('gacha', v => { v.limitedOwnedQuyt = 1.5; }), ['gacha.limitedOwnedQuyt']);
  assert.deepEqual(bad<GachaSection>('gacha', v => { (v as unknown as Record<string, unknown>).historyMax = 5; }), ['gacha.historyMax'], 'historyMax không chỉnh được');
});

test('kiểm nhiệm vụ: rương đủ số, điểm tăng dần, không vượt điểm tối đa; mã đúng nhóm; mốc ≥ 1', () => {
  assert.deepEqual(bad<QuestsSection>('quests', v => { v.chests.pop(); }), ['quests.chests']);
  assert.deepEqual(bad<QuestsSection>('quests', v => { v.chests[1].points = 30; }), ['quests.chests[1].points']);
  assert.deepEqual(bad<QuestsSection>('quests', v => { v.chests[2].points = 101; }), ['quests.chests[2].points']);
  assert.deepEqual(bad<QuestsSection>('quests', v => { v.chests[0].ngoc = -1; }), ['quests.chests[0].ngoc']);
  assert.deepEqual(bad<QuestsSection>('quests', v => { v.dailyPointsMax = 0; }), ['quests.dailyPointsMax']);
  assert.deepEqual(bad<QuestsSection>('quests', v => { v.daily.khong_co = { target: 1, reward: 1 }; }), ['quests.daily.khong_co']);
  assert.deepEqual(bad<QuestsSection>('quests', v => { v.journey.d_play = { target: 1, reward: 1 }; }), ['quests.journey.d_play'], 'mã Hằng ngày không nằm trong Hành trình');
  assert.deepEqual(bad<QuestsSection>('quests', v => { v.daily.d_play.target = 0; }), ['quests.daily.d_play.target']);
  assert.deepEqual(bad<QuestsSection>('quests', v => { v.daily.d_play.reward = -2; }), ['quests.daily.d_play.reward']);
});

test('kiểm thành tựu: đủ số bậc, mốc tăng dần ≥ 1, thưởng ≥ 0, mã thật', () => {
  type Ach = Record<string, { targets: number[]; rewards: number[] }>;
  assert.deepEqual(bad<Ach>('achievements', v => { v.c_chars.targets = [3, 5]; }), ['achievements.c_chars.targets']);
  assert.deepEqual(bad<Ach>('achievements', v => { v.c_chars.targets = [3, 3, 6]; }), ['achievements.c_chars.targets[1]']);
  assert.deepEqual(bad<Ach>('achievements', v => { v.c_chars.targets = [0, 5, 6]; }), ['achievements.c_chars.targets[0]']);
  assert.deepEqual(bad<Ach>('achievements', v => { v.c_chars.rewards = [1, 2]; }), ['achievements.c_chars.rewards']);
  assert.deepEqual(bad<Ach>('achievements', v => { v.c_chars.rewards[2] = -1; }), ['achievements.c_chars.rewards[2]']);
  assert.deepEqual(bad<Ach>('achievements', v => { v.khong_co = { targets: [1], rewards: [1] }; }), ['achievements.khong_co']);
});

test('kiểm phần thưởng + quà thư: màn có thật, số ≥ 0, chỉ dùng {cach} / {ngoc}, không rỗng', () => {
  assert.deepEqual(bad<RewardsSection>('rewards', v => { v.tutorialQuyt['11'] = 5; }), ['rewards.tutorialQuyt.11']);
  assert.deepEqual(bad<RewardsSection>('rewards', v => { v.tutorialQuyt['2'] = -5; }), ['rewards.tutorialQuyt.2']);
  assert.deepEqual(bad<RewardsSection>('rewards', v => { v.gift.ngoc = -1; }), ['rewards.gift.ngoc']);
  assert.deepEqual(bad<RewardsSection>('rewards', v => { v.gift.welcome.subject = '  '; }), ['rewards.gift.welcome.subject']);
  assert.deepEqual(bad<RewardsSection>('rewards', v => { v.gift.link.paragraphs = []; }), ['rewards.gift.link.paragraphs']);
  const typo = validateSection('rewards', (() => {
    const v = get<RewardsSection>('rewards');
    v.gift.welcome.paragraphs[0] = 'Chào {tên}, nhận {ngoc} Ngọc';
    return v;
  })(), base);
  assert.deepEqual(typo.map(e => e.path), ['rewards.gift.welcome.paragraphs[0]']);
  assert.match(typo[0].message, /\{tên\}/);
  assert.deepEqual(bad<RewardsSection>('rewards', v => { v.gift.link.paragraphs[1] = 'x'.repeat(1501); }), ['rewards.gift.link.paragraphs[1]']);
});

test('kiểm ghép bàn + bảo trì', () => {
  for (const s of [4, 301, 30.5, '30', null]) assert.deepEqual(paths('matchmaking', { botAfterSeconds: s }), ['matchmaking.botAfterSeconds'], String(s));
  for (const s of [5, 30, 300]) assert.deepEqual(paths('matchmaking', { botAfterSeconds: s }), [], String(s));
  assert.deepEqual(paths('maintenance', { until: '', minAppVersion: '' }), []);
  assert.deepEqual(paths('maintenance', { until: 'mai', minAppVersion: '1.2.3.4' }), []);
  assert.deepEqual(paths('maintenance', { until: 5, minAppVersion: '0.2.0' }), ['maintenance.until']);
  assert.deepEqual(paths('maintenance', { until: '', minAppVersion: 'v1' }), ['maintenance.minAppVersion']);
  assert.deepEqual(paths('maintenance', { until: '' }), ['maintenance.minAppVersion']);
});

test('mục lạ → lỗi; có lỗi thì KHÔNG ghép gì (cfg null); lỗi mỗi mục nằm cùng danh sách', () => {
  const r = applySections(base, { shop: get('shop'), thu_cung: {}, matchmaking: { botAfterSeconds: 1 } } as Sections, 3);
  assert.equal(r.cfg, null);
  assert.deepEqual(r.errors.map(e => e.path).sort(), ['matchmaking.botAfterSeconds', 'thu_cung']);
  assert.ok(r.errors.every(e => typeof e.message === 'string' && e.message.length > 0));
});
