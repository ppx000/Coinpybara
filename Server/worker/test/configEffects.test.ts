// Cấu hình chỉnh được ĐƯỢC DÙNG ở chỗ chạy thật (Docs/KeHoach_CauHinhMayChu.md Đợt 1): món ẩn không mua được, quà thư theo cấu hình, StateService lấy
// cấu hình mới mỗi thao tác, ghép bàn chờ theo cấu hình, bảo trì / phiên bản theo cấu hình, health.
import { test, beforeEach } from 'node:test';
import assert from 'node:assert/strict';
import { vnTime, applied, config, ctxAt, errCode, newService, FakeKv, rid, run, sequence, stateWith } from './ecoHelpers';
import { EconomyConfig, economyConfig } from '../src/game/economy/config';
import { gachaWindow, spinHandler } from '../src/game/economy/gacha';
import { liveState, resetLiveConfigCache } from '../src/game/economy/liveConfig';
import { GachaSection, QuestsSection, RewardsSection, Sections, ShopSection, applySections, extractSection } from '../src/game/economy/overrides';
import { validateState } from '../src/game/economy/state';
import { StateService } from '../src/game/economy/stateService';
import { CLOSE_MAINTENANCE, CLOSE_UPDATE, serverGate } from '../src/game/gate';
import { BOT_AFTER_MS, BOT_GAP_MS, Matchmaker, MmEffect } from '../src/game/matchmaker';
import { healthBody } from '../src/game/status';
import { FakeConfigKv } from './configKv';
import { T0, seededRand } from './helpers';

const base = economyConfig();
const section = <T>(name: Parameters<typeof extractSection>[1]): T => structuredClone(extractSection(base, name)) as T;
const merged = (sections: Sections, version = 2): EconomyConfig => {
  const r = applySections(base, sections, version);
  assert.deepEqual(r.errors, []);
  return r.cfg!;
};

beforeEach(() => resetLiveConfigCache());

// ----- món ẩn -----

test('buy món ẩn → notActive, không trừ Quýt, không ghi; bỏ ẩn thì mua được lại', () => {
  const shop = section<ShopSection>('shop');
  shop.items.dice_bac_ha.hidden = true;
  const hiddenCfg = merged({ shop });
  const buy = { itemId: 'dice_bac_ha', expect: { currency: 'quyt', price: 400 } };
  const s = stateWith({ quyt: 1000 });
  const ctx = { ...ctxAt(vnTime('2026-12-05', 12)), config: hiddenCfg };
  const e = run(s, 'buy', buy, ctx);
  assert.equal(errCode(e.reply), 'notActive');
  assert.equal(e.next, null);
  assert.equal(applied(run(s, 'buy', buy, ctxAt(vnTime('2026-12-05', 12)))).quyt, 600, 'cấu hình gốc: mua được');
});

test('Rung Cây vẫn quay ra món ẩn (hidden không chặn gacha)', () => {
  const shop = section<ShopSection>('shop');
  shop.items.char_capy_ca_sau.hidden = true;
  shop.offers.ids = ['dice_keo_dau', 'face_capy_quyt'];   // món ẩn không được là ưu đãi
  const cfg = merged({ shop });
  const win = gachaWindow(cfg)!;
  const ctx = { ...ctxAt(win.start + 3_600_000), config: cfg, rng: sequence(0.05, 0) };   // r = 5 → rơi vào nhóm nhân vật thường
  const s = stateWith({ ngoc: 1000 });
  const e = run(s, 'spin', { count: 1, expect: { price: 100 } }, ctx);
  const next = applied(e);
  assert.deepEqual(next.gacha.history[0].kind, 'CharacterNew');
  assert.ok(next.items.includes('char_capy_ca_sau'), 'món ẩn vẫn vào kho');
  assert.equal(validateState(next, cfg), null);
  assert.equal(typeof spinHandler, 'function');
});

test('ưu đãi chứa món ẩn = lỗi kiểm (không lưu được)', () => {
  const shop = section<ShopSection>('shop');
  shop.items.dice_keo_dau.hidden = true;   // đang là ưu đãi
  const r = applySections(base, { shop }, 2);
  assert.equal(r.cfg, null);
  assert.deepEqual(r.errors.map(e => e.path), ['shop.offers.ids[1]']);
});

test('giá / thưởng đổi trong cấu hình có hiệu lực ở lệnh: giá cũ → priceChanged, giá mới mua được', () => {
  const shop = section<ShopSection>('shop');
  shop.items.dice_bac_ha.price = 250;
  shop.dailyQuyt = [1, 2, 3, 4, 5, 6, 7];
  const cfg = merged({ shop });
  const ctx = { ...ctxAt(vnTime('2026-12-05', 12)), config: cfg };
  const s = stateWith({ quyt: 1000 });
  assert.equal(errCode(run(s, 'buy', { itemId: 'dice_bac_ha', expect: { currency: 'quyt', price: 400 } }, ctx).reply), 'priceChanged');
  assert.equal(applied(run(s, 'buy', { itemId: 'dice_bac_ha', expect: { currency: 'quyt', price: 250 } }, ctx)).quyt, 750);
  assert.equal(applied(run(s, 'daily', {}, ctx)).quyt, 1001);
});

test('đổi điểm hộp quà giữa ngày: người đã mở hộp theo số điểm cũ vẫn chạy lệnh được (state không hỏng)', () => {
  const quests = section<QuestsSection>('quests');
  quests.chests = [{ points: 25, ngoc: 20 }, { points: 60, ngoc: 30 }, { points: 100, ngoc: 50 }];
  const cfg = merged({ quests });
  const day = '2026-12-05';
  const s = stateWith({ quest: { ...stateWith().quest, day, chests: [30] } });   // đã mở hộp 30 điểm (số cũ)
  const ctx = { ...ctxAt(vnTime(day, 12)), config: cfg };
  const next = applied(run(s, 'daily', {}, ctx));   // lệnh đổi state → chạy kiểm bất biến với cấu hình MỚI
  assert.deepEqual(next.quest.chests, [30]);
  assert.equal(validateState(next, cfg), null);
});

// ----- quà thư -----

test('quà thư theo cấu hình: số Ngọc + chữ có {cach} / {ngoc}; welcome ở init, link ở linked', async () => {
  const rewards = section<RewardsSection>('rewards');
  rewards.gift.ngoc = 450;
  rewards.gift.welcome = { subject: 'Chào {cach}', paragraphs: ['Bạn nhận {ngoc} Ngọc khi vào bằng {cach} ({cach}).'] };
  rewards.gift.link = { subject: 'Nối {cach}', paragraphs: ['Thêm {ngoc} Ngọc.', 'Cảm ơn!'] };
  const cfg = merged({ rewards });

  const kv = new FakeKv();
  const svc = new StateService(kv, seededRand(1), cfg);
  const r = await svc.initState(T0, 'Google');
  assert.ok(r.ok && r.created);
  const w = kv.mail!.items[0];
  assert.equal(w.subject, 'Chào Google');
  assert.deepEqual(w.paragraphs, ['Bạn nhận 450 Ngọc khi vào bằng Google (Google).']);
  assert.equal(w.ngoc, 450);

  const kv2 = new FakeKv();
  const svc2 = new StateService(kv2, seededRand(2), cfg);
  await svc2.initState(T0, null);   // khách: không thư
  assert.equal(kv2.mail, undefined);
  const l = await svc2.linked(T0 + 1000, 'Facebook');
  assert.ok(l.ok && l.given);
  const link = kv2.mail!.items[0];
  assert.equal(link.subject, 'Nối Facebook');
  assert.deepEqual(link.paragraphs, ['Thêm 450 Ngọc.', 'Cảm ơn!']);
  assert.equal(link.ngoc, 450);
});

test('quà thư gốc = chữ cũ trong mail.ts (300 Ngọc, điền đúng cách đăng nhập)', async () => {
  const { kv } = await newService(new FakeKv());
  void kv;
  const k = new FakeKv();
  await new StateService(k, seededRand(3), config).initState(T0, 'Email');
  const m = k.mail!.items[0];
  assert.equal(m.ngoc, 300);
  assert.equal(m.paragraphs[0], 'Chào mừng bạn tới Coinpybara! Tài khoản của bạn đã gắn với Email, nên đổi máy hay cài lại game, chỉ cần đăng nhập bằng Email là vào lại đúng tài khoản này.');
  assert.equal(m.paragraphs[1], 'Nhóm gửi bạn 300 Ngọc làm quà khởi đầu. Chúc bạn đấu giá thật vui!');
});

test('StateService nhận hàm cấu hình: mỗi thao tác lấy cấu hình MỚI (đổi giá giữa hai lệnh có hiệu lực ngay)', async () => {
  let cfg: EconomyConfig = base;
  const kv = new FakeKv();
  const svc = new StateService(kv, seededRand(7), async () => cfg);
  await svc.initState(T0);
  kv.data.set('state', { ...kv.state, quyt: 5000 });
  const buy = (price: number) => svc.command('buy', { itemId: 'dice_bac_ha', expect: { currency: 'quyt', price } }, rid(), T0 + 10, 'u1');
  const shop = section<ShopSection>('shop');
  shop.items.dice_bac_ha.price = 100;
  cfg = merged({ shop });
  const stale = await buy(400);
  assert.ok(!stale.ok && stale.code === 'priceChanged');
  const ok = await buy(100);
  assert.ok(ok.ok);
  assert.equal(kv.state.quyt, 4900);
});

// ----- ghép bàn -----

function take(mm: Matchmaker): MmEffect[] { const e = mm.effects; mm.effects = []; return e; }
const botsAt = (mm: Matchmaker) => mm.state.tables[0].strangers.length;

test('ghép bàn: botAfterMs mặc định = gốc 30 s; đổi theo cấu hình thì bàn MỚI chờ đúng số giây đó', () => {
  assert.equal(base.botAfterMs, BOT_AFTER_MS);
  const mm = Matchmaker.empty(seededRand(1));
  assert.equal(mm.botAfterMs, BOT_AFTER_MS);
  mm.botAfterMs = 10_000;
  mm.queue({ uid: 'u1', name: 'A', characterId: 'char_capy_ca' }, 4, T0);
  take(mm);
  assert.equal(mm.state.tables[0].nextBotAt, T0 + 10_000);
  mm.tick(T0 + 9_999);
  assert.equal(botsAt(mm), 0);
  mm.tick(T0 + 10_000);
  assert.equal(botsAt(mm), 1);
  mm.tick(T0 + 10_000 + BOT_GAP_MS);
  assert.equal(botsAt(mm), 2);
});

test('ghép bàn: đổi botAfterMs giữa chừng — bàn đang tìm giữ mốc cũ, vòng tìm MỚI (sau khi có người bị loại) dùng số mới', () => {
  const mm = Matchmaker.empty(seededRand(2));
  const id = (uid: string) => ({ uid, name: uid, characterId: 'char_capy_ca' });
  mm.queue(id('u1'), 2, T0);
  take(mm);
  const first = mm.state.tables[0].nextBotAt;
  mm.botAfterMs = 5_000;
  assert.equal(mm.state.tables[0].nextBotAt, first, 'bàn đang tìm không đổi mốc');
  mm.queue(id('u2'), 2, T0 + 1_000);   // bàn 2 ghế đủ → sang xác nhận
  take(mm);
  mm.tick(T0 + 1_000 + 16_000);        // hết 15 s xác nhận, cả hai chưa sẵn sàng → bị loại; không còn bàn
  take(mm);
  mm.queue(id('u3'), 2, T0 + 40_000);
  take(mm);
  assert.equal(mm.state.tables.at(-1)!.nextBotAt, T0 + 40_000 + 5_000, 'bàn mới theo số mới');
});

// ----- bảo trì / phiên bản / health -----

test('bảo trì + phiên bản thấp nhất theo cấu hình đang chạy (KV): bật → 503; tắt → qua; bản app thấp hơn → 426', async () => {
  const kv = new FakeConfigKv();
  const env = { CONFIG: kv };
  assert.equal(serverGate((await liveState(env, T0)).cfg.gate, '0.2.0'), null);
  assert.equal(serverGate((await liveState(env, T0)).cfg.gate, '0.1.0')?.close, CLOSE_UPDATE, 'gốc gate.json: bản thấp nhất 0.2.0');

  kv.setConfig({ maintenance: { until: '15:00 hôm nay', minAppVersion: '0.3.0' } }, 5);
  const on = (await liveState(env, T0 + 61_000)).cfg.gate;
  assert.deepEqual(serverGate(on, '9.9.9'), { status: 503, body: { error: 'maintenance', until: '15:00 hôm nay' }, close: CLOSE_MAINTENANCE });
  assert.deepEqual(healthBody({}, on, 1), { ok: true, time: 1, maintenanceUntil: '15:00 hôm nay', minAppVersion: '0.3.0' });

  kv.setConfig({ maintenance: { until: '', minAppVersion: '0.3.0' } }, 6);
  const off = (await liveState(env, T0 + 122_000)).cfg.gate;
  assert.equal(serverGate(off, '0.3.0'), null);
  assert.equal(serverGate(off, '0.2.9')?.status, 426);
});

test('health giữ SUPPORT_EMAIL từ biến, bảo trì + bản thấp nhất từ cấu hình gốc', () => {
  assert.deepEqual(healthBody({ SUPPORT_EMAIL: 'a@b.vn' }, base.gate, 7), { ok: true, time: 7, minAppVersion: '0.2.0', supportEmail: 'a@b.vn' });
});

test('cấu hình gacha đổi có hiệu lực: giá lệnh quay theo cấu hình', () => {
  const gacha = section<GachaSection>('gacha');
  gacha.costOne = 60;
  const cfg = merged({ gacha });
  const ctx = { ...ctxAt(gachaWindow(cfg)!.start + 3_600_000), config: cfg, rng: sequence(0.99) };
  const s = stateWith({ ngoc: 1000 });
  assert.equal(errCode(run(s, 'spin', { count: 1, expect: { price: 100 } }, ctx).reply), 'priceChanged');
  assert.equal(applied(run(s, 'spin', { count: 1, expect: { price: 60 } }, ctx)).ngoc, 940);
});
