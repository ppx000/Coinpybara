// GET /v1/config (src/game/appConfig.ts, Phụ lục C): đúng hình dạng từng tên trường, version = ETag, If-None-Match → 304.
import { test } from 'node:test';
import assert from 'node:assert/strict';
import { appConfigBody, appConfigResponse, etagMatches, fastHash } from '../src/game/appConfig';
import { economyConfig } from '../src/game/economy/config';
import { ShopSection, applySections, extractSection } from '../src/game/economy/overrides';

const base = economyConfig();
const withPrice = (price: number) => {
  const shop = structuredClone(extractSection(base, 'shop')) as ShopSection;
  shop.items.dice_bac_ha.price = price;
  return applySections(base, { shop }, 2).cfg!;
};

test('thân đúng Phụ lục C: tên trường + kiểu, mọi món (cả ẩn / khoá) có mặt, không lộ trường nội bộ', () => {
  const b = appConfigBody(base);
  assert.deepEqual(Object.keys(b), ['ok', 'version', 'shop', 'gacha', 'quests', 'achievements', 'tutorialQuyt']);
  assert.equal(b.ok, true);
  assert.match(b.version, /^[0-9a-f]{14}$/);
  assert.deepEqual(Object.keys(b.shop), ['items', 'offers', 'dailyQuyt', 'topUps']);
  assert.equal(b.shop.items.length, 17);
  assert.deepEqual(b.shop.items.find(i => i.id === 'dice_bac_ha'), { id: 'dice_bac_ha', price: 400, hidden: false });
  assert.deepEqual(b.shop.offers, { ids: ['char_capy_ca_sau', 'dice_keo_dau', 'face_capy_quyt'], start: '2026-12-03', periodDays: 14 });
  assert.deepEqual(b.shop.dailyQuyt, [10, 15, 20, 25, 30, 40, 100]);
  assert.deepEqual(b.shop.topUps[0], { id: 'ngoc_100', ngoc: 100, firstTimeDouble: true });
  assert.deepEqual(Object.keys(b.gacha), ['start', 'days', 'costOne', 'costTen', 'limited', 'common', 'quyt', 'pity', 'duplicateQuyt', 'limitedOwnedQuyt']);
  assert.deepEqual(b.gacha.limited, { id: 'char_bumblebara', weight: 2 });
  assert.deepEqual(b.gacha.common, { ids: ['char_capy_ca_sau'], weight: 13 });
  assert.deepEqual(b.gacha.quyt[0], { amount: 300, weight: 8 });
  assert.deepEqual(Object.keys(b.quests), ['dailyPointsMax', 'chests', 'daily', 'journey']);
  assert.deepEqual(b.quests.chests, [{ points: 30, ngoc: 20 }, { points: 60, ngoc: 30 }, { points: 100, ngoc: 50 }]);
  assert.deepEqual(b.quests.daily[0], { id: 'd_play', target: 2, reward: 25 });
  assert.equal(b.quests.daily.length, 6);
  assert.equal(b.quests.journey.length, 8);
  assert.equal(b.achievements.length, 27);
  assert.deepEqual(b.achievements.find(a => a.id === 'c_chars'), { id: 'c_chars', targets: [3, 5, 6], rewards: [10, 20, 40] });
  assert.equal(b.tutorialQuyt.length, 10);
  assert.deepEqual(Object.keys(b.tutorialQuyt[0]), ['level', 'quyt']);
  assert.ok(!JSON.stringify(b).includes('"stat"') && !JSON.stringify(b).includes('"slot"'));
});

test('version: cùng cấu hình thì cùng chuỗi; đổi một số là khác; món ẩn hiện cờ hidden', () => {
  assert.equal(appConfigBody(base).version, appConfigBody(base).version);
  assert.equal(appConfigBody(withPrice(400)).version, appConfigBody(base).version, 'cùng nội dung → cùng version dù dựng lại');
  assert.notEqual(appConfigBody(withPrice(401)).version, appConfigBody(base).version);
  const shop = structuredClone(extractSection(base, 'shop')) as ShopSection;
  shop.items.dice_bac_ha.hidden = true;
  const hid = applySections(base, { shop }, 3).cfg!;
  assert.equal(appConfigBody(hid).shop.items.find(i => i.id === 'dice_bac_ha')!.hidden, true);
  assert.equal(fastHash(''), fastHash(''));
  assert.notEqual(fastHash('a'), fastHash('b'));
});

test('200: ETag = "version", Cache-Control no-cache, thân JSON; không gửi If-None-Match', async () => {
  const r = appConfigResponse(base, null);
  const body = await r.json() as { version: string };
  assert.equal(r.status, 200);
  assert.equal(r.headers.get('ETag'), `"${body.version}"`);
  assert.equal(r.headers.get('Cache-Control'), 'no-cache');
  assert.match(r.headers.get('content-type')!, /application\/json/);
});

test('If-None-Match trùng → 304 không thân (vẫn có ETag + no-cache); khác → 200', async () => {
  const v = appConfigBody(base).version;
  for (const h of [`"${v}"`, `W/"${v}"`, `"abc", "${v}"`, '*']) {
    const r = appConfigResponse(base, h);
    assert.equal(r.status, 304, h);
    assert.equal(await r.text(), '');
    assert.equal(r.headers.get('ETag'), `"${v}"`);
    assert.equal(r.headers.get('Cache-Control'), 'no-cache');
  }
  for (const h of ['"khac"', `${v}`, '']) assert.equal(appConfigResponse(base, h).status, 200, h);
  // cấu hình đổi → ETag cũ không còn khớp
  assert.equal(appConfigResponse(withPrice(450), `"${v}"`).status, 200);
  assert.equal(etagMatches(null, v), false);
});
