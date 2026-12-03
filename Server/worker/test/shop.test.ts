// Mua đồ + hiệu ứng ẩn của trang bị (Đợt 2): giá lệch, thiếu Quýt, đã có, bị khoá; bộ đếm nhiệm vụ ShopPurchase theo ngày VN;
// thành tựu Diện Từ Đầu Tới Chân; bộ đếm EquippedOtherCharacter. Hàm thuần qua executeCommand (kiểm cả bất biến state).
import { test } from 'node:test';
import assert from 'node:assert/strict';
import { vnDay } from '../src/game/economy/clock';
import { validateState } from '../src/game/economy/state';
import { addDays, applied, config, ctxAt, errCode, okReply, owning, rid, run, stateWith, vnTime } from './ecoHelpers';

const NOON = vnTime('2026-12-05', 12);
const buy = (itemId: string, price: number, currency = 'quyt') => ({ itemId, expect: { currency, price } });

test('buy: trừ Quýt, vào kho + nhãn MỚI, +1 ShopPurchase (hôm nay và tích luỹ), rev + 1', () => {
  const s = stateWith({ quyt: 1500 });
  const e = run(s, 'buy', buy('char_capy_ca_sau', 1000), ctxAt(NOON));
  const next = applied(e);
  assert.equal(next.quyt, 500);
  assert.ok(next.items.includes('char_capy_ca_sau'));
  assert.deepEqual(next.unseen, ['char_capy_ca_sau']);
  assert.equal(next.quest.day, '2026-12-05');
  assert.equal(next.quest.daily.ShopPurchase, 1);
  assert.equal(next.quest.total.ShopPurchase, 1);
  assert.equal(next.rev, s.rev + 1);
  assert.deepEqual(okReply(e.reply).result, { itemId: 'char_capy_ca_sau', price: 1000 });
  assert.equal(validateState(next, config), null);
});

test('buy: đúng giá bằng vừa đủ Quýt (về 0), không cần dư', () => {
  const next = applied(run(stateWith({ quyt: 400 }), 'buy', buy('dice_bac_ha', 400), ctxAt(NOON)));
  assert.equal(next.quyt, 0);
});

test('buy: giá app đang hiện lệch giá máy chủ → 409 priceChanged, không trừ gì, không ghi', () => {
  const s = stateWith({ quyt: 5000 });
  for (const args of [buy('char_capy_ca_sau', 900), buy('char_capy_ca_sau', 1100), buy('char_capy_ca_sau', 1000, 'ngoc')]) {
    const e = run(s, 'buy', args, ctxAt(NOON));
    assert.equal(errCode(e.reply), 'priceChanged');
    assert.equal(e.next, null);
  }
});

test('buy: thiếu Quýt → insufficient; đã có → owned; bị khoá → locked', () => {
  assert.equal(errCode(run(stateWith({ quyt: 999 }), 'buy', buy('char_capy_ca_sau', 1000), ctxAt(NOON)).reply), 'insufficient');
  const has = owning(stateWith({ quyt: 5000 }), 'char_vit');
  assert.equal(errCode(run(has, 'buy', buy('char_vit', 1500), ctxAt(NOON)).reply), 'owned');
  // Đồ mặc định có sẵn → owned (không mua lại được).
  assert.equal(errCode(run(stateWith({ quyt: 5000 }), 'buy', buy('char_capy_ca', 0), ctxAt(NOON)).reply), 'owned');
  // Món chỉ có từ Hướng dẫn / Xếp hạng / Rung Cây (lockLabel bên Unity) không mua bằng Quýt được.
  for (const id of ['capy_new_1', 'cardback_1', 'char_capy_vit', 'char_bumblebara', 'dice_wood', 'dice_hoang_kim', 'title_graduate']) {
    const e = run(stateWith({ quyt: 999_999 }), 'buy', buy(id, config.itemById.get(id)!.price), ctxAt(NOON));
    assert.equal(errCode(e.reply), 'locked', id);
    assert.equal(e.next, null);
  }
});

test('buy: thiếu / sai tham số → invalid; món không có → invalid', () => {
  const s = stateWith({ quyt: 5000 });
  const bad: Record<string, unknown>[] = [
    {}, { itemId: '' }, { itemId: 'char_vit' }, { itemId: 'char_vit', expect: {} }, { itemId: 'char_vit', expect: { price: 1500 } },
    { itemId: 'char_vit', expect: { currency: 'quyt', price: '1500' } }, { itemId: 5, expect: { currency: 'quyt', price: 1500 } },
    buy('khong_co_mon', 1),
  ];
  for (const args of bad) assert.equal(errCode(run(s, 'buy', args, ctxAt(NOON)).reply), 'invalid', JSON.stringify(args));
});

test('buy: món ưu đãi mua được bất kể cửa sổ ưu đãi (bản Unity không giới hạn theo cửa sổ)', () => {
  const offer = config.shop.offers.ids[0];
  const price = config.itemById.get(offer)!.price;
  for (const now of [vnTime(addDays(config.shop.offers.start, -30), 3), vnTime(addDays(config.shop.offers.start, 400), 3)]) {
    const next = applied(run(stateWith({ quyt: price }), 'buy', buy(offer, price), ctxAt(now)));
    assert.ok(next.items.includes(offer));
  }
});

test('buy: gửi lại cùng reqId không mua / trừ lần hai, trả đúng kết quả cũ', () => {
  const s = stateWith({ quyt: 5000 });
  const id = rid();
  const first = run(s, 'buy', buy('char_vit', 1500), ctxAt(NOON), id);
  const after = applied(first);
  const again = run(after, 'buy', buy('char_vit', 1500), ctxAt(NOON + 5000), id);
  assert.equal(again.next, null);
  assert.deepEqual(okReply(again.reply).result, okReply(first.reply).result);
  assert.equal(okReply(again.reply).state.quyt, 3500);
});

test('buy: ShopPurchase hằng ngày về 0 khi sang ngày mới (0 giờ giờ VN), tích luỹ giữ; hộp đã mở và dailyCounted về trống', () => {
  let s = stateWith({ quyt: 10_000 });
  s = applied(run(s, 'buy', buy('char_capy_ca_sau', 1000), ctxAt(vnTime('2026-12-05', 23, 59, 59, 999))));
  assert.equal(s.quest.daily.ShopPurchase, 1);
  s = { ...s, quest: { ...s.quest, chests: [30], dailyCounted: ['d_play'], daily: { ...s.quest.daily, NormalGamePlayed: 2 } } };
  // 0 giờ giờ VN đúng: sang ngày.
  s = applied(run(s, 'buy', buy('dice_bac_ha', 400), ctxAt(vnTime('2026-12-06', 0))));
  assert.equal(s.quest.day, '2026-12-06');
  assert.deepEqual(s.quest.daily, { ShopPurchase: 1 });
  assert.equal(s.quest.total.ShopPurchase, 2);
  assert.deepEqual(s.quest.chests, []);
  assert.deepEqual(s.quest.dailyCounted, []);
  // Cùng ngày: cộng dồn.
  s = applied(run(s, 'buy', buy('back_to_ong', 900), ctxAt(vnTime('2026-12-06', 20))));
  assert.equal(s.quest.daily.ShopPurchase, 2);
});

test('buy: ngày đã lưu của nhiệm vụ nằm SAU hôm nay → giữ tiến độ, chỉ ghi lại ngày là hôm nay', () => {
  let s = stateWith({ quyt: 5000 });
  s = { ...s, quest: { ...s.quest, day: '2026-12-20', daily: { NormalGamePlayed: 1 }, chests: [30] } };
  s = applied(run(s, 'buy', buy('char_vit', 1500), ctxAt(NOON)));
  assert.equal(s.quest.day, '2026-12-05');
  assert.deepEqual(s.quest.daily, { NormalGamePlayed: 1, ShopPurchase: 1 });
  assert.deepEqual(s.quest.chests, [30]);
});

test('buy: ngày nhiệm vụ lưu dạng vnDay của giờ máy chủ (không theo UTC)', () => {
  // 17:00 UTC ngày 05 = 00:00 ngày 06 giờ VN.
  assert.equal(vnDay(Date.UTC(2026, 11, 5, 16, 59, 59, 999)), '2026-12-05');
  assert.equal(vnDay(Date.UTC(2026, 11, 5, 17, 0, 0, 0)), '2026-12-06');
});

// ============================================================
//  equip — hiệu ứng ẩn
// ============================================================

const fullKit = () => owning(stateWith(), 'char_vit', 'dice_bac_ha', 'back_to_ong', 'face_capy_quyt');

test('equip: đủ nhân vật + xúc xắc + lưng + mặt thẻ đều không mặc định → ach.fullset = true, giữ mãi (đổi lại mặc định không mất)', () => {
  let s = fullKit();
  for (const id of ['char_vit', 'dice_bac_ha', 'back_to_ong']) {
    s = applied(run(s, 'equip', { itemId: id }, ctxAt(NOON)));
    assert.equal(s.ach.fullset, false, `thiếu mặt thẻ — ${id}`);
  }
  s = applied(run(s, 'equip', { itemId: 'face_capy_quyt' }, ctxAt(NOON)));
  assert.equal(s.ach.fullset, true);
  s = applied(run(s, 'equip', { itemId: 'face_nguyen_ban' }, ctxAt(NOON)));
  assert.equal(s.equipped.CardFace, 'face_nguyen_ban');
  assert.equal(s.ach.fullset, true);
  assert.equal(validateState(s, config), null);
});

test('equip: mới 3/4 ô khác mặc định → chưa có fullset', () => {
  let s = fullKit();
  for (const id of ['char_vit', 'dice_bac_ha', 'face_capy_quyt']) s = applied(run(s, 'equip', { itemId: id }, ctxAt(NOON)));
  assert.equal(s.ach.fullset, false);
});

test('equip: dùng nhân vật khác Capy Cá → EquippedOtherCharacter = 1 (giữ khi đổi lại Capy Cá); xúc xắc thì không tính', () => {
  let s = owning(stateWith(), 'char_vit', 'dice_bac_ha');
  s = applied(run(s, 'equip', { itemId: 'dice_bac_ha' }, ctxAt(NOON)));
  assert.equal(s.quest.total.EquippedOtherCharacter, undefined);
  s = applied(run(s, 'equip', { itemId: 'char_vit' }, ctxAt(NOON)));
  assert.equal(s.quest.total.EquippedOtherCharacter, 1);
  assert.equal(s.quest.daily.EquippedOtherCharacter, undefined, 'chỉ bộ đếm tích luỹ');
  s = applied(run(s, 'equip', { itemId: 'char_capy_ca' }, ctxAt(NOON)));
  assert.equal(s.quest.total.EquippedOtherCharacter, 1);
});

test('equip: dùng lại món đang dùng → không ghi gì; món chưa có → locked', () => {
  const s = stateWith();
  const e = run(s, 'equip', { itemId: 'char_capy_ca' }, ctxAt(NOON));
  assert.equal(e.next, null);
  assert.equal(errCode(run(s, 'equip', { itemId: 'char_vit' }, ctxAt(NOON)).reply), 'locked');
});
