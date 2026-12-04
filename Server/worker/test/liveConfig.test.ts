// Cấu hình ĐANG CHẠY (economy/liveConfig.ts): đọc KV giả, nhớ đệm 60 s mỗi isolate, rơi về `good` / gốc, lỗi mạng giữ bản cũ.
import { test, beforeEach } from 'node:test';
import assert from 'node:assert/strict';
import { economyConfig } from '../src/game/economy/config';
import {
  CONFIG_KEY, ERROR_RETRY_MS, GOOD_KEY, LIVE_TTL_MS, liveConfig, liveState, parseStored, resetLiveConfigCache, resolveStored,
} from '../src/game/economy/liveConfig';
import { FakeConfigKv } from './configKv';
import { T0 } from './helpers';

const base = economyConfig();
const shopWith = (price: number) => {
  const s = structuredClone(JSON.parse(JSON.stringify({
    items: { dice_bac_ha: { price, hidden: false } },
    offers: base.shop.offers, dailyQuyt: base.shop.dailyQuyt, topUps: {},
  })));
  return s;
};

/** Chặn log lỗi (test cố ý gây lỗi) và trả danh sách để kiểm. */
function captureErrors(): { logs: string[]; restore: () => void } {
  const logs: string[] = [];
  const orig = console.error;
  console.error = (...a: unknown[]) => { logs.push(a.map(String).join(' ')); };
  return { logs, restore: () => { console.error = orig; } };
}

beforeEach(() => resetLiveConfigCache());

test('KV chưa có khoá config → cấu hình gốc (đúng đối tượng gốc), version 0', async () => {
  const kv = new FakeConfigKv();
  const s = await liveState({ CONFIG: kv }, T0);
  assert.equal(s.cfg, base);
  assert.equal(s.version, 0);
  assert.equal(s.kvError, null);
  assert.deepEqual(kv.gets, [CONFIG_KEY]);
});

test('có khoá config hợp lệ → ghép lên gốc; version = version trong khoá', async () => {
  const kv = new FakeConfigKv();
  kv.setConfig({ shop: shopWith(555), matchmaking: { botAfterSeconds: 12 } }, 1234);
  const c = await liveConfig({ CONFIG: kv }, T0);
  assert.equal(c.itemById.get('dice_bac_ha')!.price, 555);
  assert.equal(c.botAfterMs, 12_000);
  assert.equal(c.configVersion, 1234);
  assert.equal(base.itemById.get('dice_bac_ha')!.price, 400);
});

test('nhớ đệm: trong 60 s chỉ đọc KV 1 lần dù gọi nhiều lần; quá 60 s đọc lại và thấy số mới', async () => {
  const kv = new FakeConfigKv();
  kv.setConfig({ shop: shopWith(500) }, 1);
  const env = { CONFIG: kv };
  for (let i = 0; i < 20; i++) await liveConfig(env, T0 + i * 1000);
  assert.equal(kv.reads, 1);
  kv.setConfig({ shop: shopWith(600) }, 2);
  assert.equal((await liveConfig(env, T0 + LIVE_TTL_MS - 1)).itemById.get('dice_bac_ha')!.price, 500, 'chưa hết 60 s vẫn số cũ');
  assert.equal(kv.reads, 1);
  assert.equal((await liveConfig(env, T0 + LIVE_TTL_MS)).itemById.get('dice_bac_ha')!.price, 600);
  assert.equal(kv.reads, 2);
  assert.equal(kv.writes, 0, 'không bao giờ ghi KV trên đường đọc');
});

test('nhiều lời gọi cùng lúc lúc nguội chỉ đọc KV một lần', async () => {
  const kv = new FakeConfigKv();
  kv.setConfig({ shop: shopWith(500) }, 1);
  const env = { CONFIG: kv };
  const all = await Promise.all(Array.from({ length: 30 }, () => liveConfig(env, T0)));
  assert.equal(kv.reads, 1);
  assert.ok(all.every(c => c === all[0]));
});

test('khoá config sai (sửa tay hỏng) → dùng good + ghi log; không có good → gốc', async () => {
  const cap = captureErrors();
  try {
    const kv = new FakeConfigKv();
    kv.setConfig({ shop: shopWith(777) }, 10, true);   // config + good cùng bản
    kv.data.set(CONFIG_KEY, JSON.stringify({ version: 11, sections: { shop: { ...shopWith(1), items: { dice_bac_ha: { price: -5, hidden: false } } } } }));
    const s = await liveState({ CONFIG: kv }, T0);
    assert.equal(s.cfg.itemById.get('dice_bac_ha')!.price, 777, 'chạy theo good');
    assert.equal(s.version, 10);
    assert.deepEqual(s.kvError!.map(e => e.path), ['shop.items.dice_bac_ha.price']);
    assert.ok(cap.logs.some(l => l.includes('shop.items.dice_bac_ha.price')), 'có ghi log lỗi');

    // JSON hỏng + không có good → gốc
    resetLiveConfigCache();
    const kv2 = new FakeConfigKv();
    kv2.data.set(CONFIG_KEY, '{ không phải json');
    const s2 = await liveState({ CONFIG: kv2 }, T0);
    assert.equal(s2.cfg, base);
    assert.equal(s2.version, 0);
    assert.ok(s2.kvError && s2.kvError.length > 0);

    // cả good cũng sai → gốc
    resetLiveConfigCache();
    const kv3 = new FakeConfigKv();
    kv3.data.set(CONFIG_KEY, JSON.stringify({ version: 1, sections: { matchmaking: { botAfterSeconds: 1 } } }));
    kv3.data.set(GOOD_KEY, JSON.stringify({ version: 1, sections: { matchmaking: { botAfterSeconds: 2 } } }));
    assert.equal((await liveState({ CONFIG: kv3 }, T0)).cfg, base);
  } finally {
    cap.restore();
  }
});

test('lỗi mạng KV: giữ bản đang chạy (thử lại sau 10 s); chưa có bản nào thì gốc', async () => {
  const cap = captureErrors();
  try {
    const kv = new FakeConfigKv();
    kv.setConfig({ shop: shopWith(500) }, 1);
    const env = { CONFIG: kv };
    assert.equal((await liveConfig(env, T0)).itemById.get('dice_bac_ha')!.price, 500);

    kv.failGet = true;
    const later = T0 + LIVE_TTL_MS + 5;
    assert.equal((await liveConfig(env, later)).itemById.get('dice_bac_ha')!.price, 500, 'KV lỗi → giữ bản cũ');
    assert.ok(cap.logs.some(l => l.includes('Không đọc được KV')));
    const reads = kv.reads;
    await liveConfig(env, later + ERROR_RETRY_MS - 1);
    assert.equal(kv.reads, reads, 'chưa tới lúc thử lại');
    kv.failGet = false;
    kv.setConfig({ shop: shopWith(900) }, 2);
    assert.equal((await liveConfig(env, later + ERROR_RETRY_MS)).itemById.get('dice_bac_ha')!.price, 900, 'thử lại được thì lấy bản mới');

    resetLiveConfigCache();
    const kv2 = new FakeConfigKv();
    kv2.failGet = true;
    assert.equal(await liveConfig({ CONFIG: kv2 }, T0), base, 'chưa có nhớ đệm → gốc');
  } finally {
    cap.restore();
  }
});

test('Worker chưa gắn KV → gốc (log một lần), không ném lỗi', async () => {
  const cap = captureErrors();
  try {
    assert.equal(await liveConfig({}, T0), base);
    assert.equal(await liveConfig({}, T0 + 1), base);
    assert.equal(cap.logs.filter(l => l.includes('chưa gắn KV')).length, 1);
  } finally {
    cap.restore();
  }
});

test('parseStored: JSON hỏng / thiếu version / thiếu sections / mục lạ đều báo lỗi có đường dẫn', () => {
  const errs = (text: string) => {
    const r = parseStored(text, base);
    assert.equal(r.ok, false);
    return r.ok ? [] : r.errors.map(e => e.path);
  };
  assert.deepEqual(errs('{'), ['']);
  assert.deepEqual(errs('[]'), ['']);
  assert.deepEqual(errs('{"sections":{}}'), ['version']);
  assert.deepEqual(errs('{"version":1.5,"sections":{}}'), ['version']);
  assert.deepEqual(errs('{"version":1}'), ['sections']);
  assert.deepEqual(errs('{"version":1,"sections":{"abc":{}}}'), ['abc']);
  const ok = parseStored('{"version":3,"sections":{}}', base);
  assert.ok(ok.ok && ok.stored.version === 3 && ok.cfg.botAfterMs === 30_000);
});

test('resolveStored đọc thẳng KV mỗi lần (không nhớ đệm) — trang quản trị dùng để so baseVersion', async () => {
  const kv = new FakeConfigKv();
  kv.setConfig({ matchmaking: { botAfterSeconds: 20 } }, 5);
  assert.equal((await resolveStored(kv)).cfg.botAfterMs, 20_000);
  kv.setConfig({ matchmaking: { botAfterSeconds: 25 } }, 6);
  const r = await resolveStored(kv);
  assert.equal(r.cfg.botAfterMs, 25_000);
  assert.equal(r.version, 6);
});
