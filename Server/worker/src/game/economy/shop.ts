// Mua đồ + hiệu ứng ẩn của trang bị — bản máy chủ của Assets/Scripts/Shop/ShopService.cs (Buy, Equip) và
// AchievementService.CheckFullSet (Docs/KeHoach_MayChuGiuDuLieu.md Đợt 2). Hàm THUẦN: (state, args, ctx) → state mới | lỗi.
//
// Mua (ShopService.Buy): món có thật, chưa có, không bị khoá (món có lockLabel bên Unity = `locked`: Hướng dẫn / Xếp hạng / Rung Cây
// — không mua bằng Quýt được), đủ Quýt → trừ Quýt, thêm vào kho + nhãn MỚI, +1 bộ đếm nhiệm vụ ShopPurchase (Hành trình "Mua món đầu
// tiên"). `expect` = giá app đang hiện: lệch thì 409 priceChanged, không trừ gì.
//
// Ưu đãi (4 ô tab Nổi bật): bản Unity KHÔNG giới hạn việc mua theo cửa sổ ưu đãi — ô ưu đãi chỉ là lối tắt tới món vẫn mua được ở tab
// thường với đúng giá đó, cửa sổ (offerStart + periodDays) chỉ để đếm ngược "Đổi mới sau N ngày". Nên máy chủ không chặn gì theo cửa sổ.
import type { CommandContext, Handler, HandlerResult } from './commands';
import { EconomyConfig } from './config';
import { fail, readExpect, unlockItem } from './handlerKit';
import { bumpQuestStat, syncEquippedOtherCharacter } from './questStat';
import { State } from './state';

/** Tiền dùng cho giá món trong Cửa hàng (loại tiền app gửi trong `expect.currency`). */
export const BUY_CURRENCY = 'quyt';

export const buyHandler: Handler = (state, args, ctx): HandlerResult => {
  const id = args.itemId;
  if (typeof id !== 'string' || id === '') return fail('invalid', 'itemId');
  const expect = readExpect(args.expect);
  if (expect == null || expect.currency === '') return fail('invalid', 'expect');
  const item = ctx.config.itemById.get(id);
  if (item == null) return fail('invalid', 'unknownItem');
  // Món ẩn (cấu hình — trang quản trị): chưa tới lúc bán. App tải lại cấu hình rồi vẽ lại Cửa hàng. Rung Cây vẫn quay ra món ẩn.
  if (item.hidden) return fail('notActive', 'hidden');

  // Thứ tự như ShopService.State: đã có → khoá → đủ Quýt.
  if (state.items.includes(id)) return fail('owned');
  if (item.locked) return fail('locked');
  if (expect.currency !== BUY_CURRENCY || expect.price !== item.price) return fail('priceChanged', `price:${item.price}`);
  if (state.quyt < item.price) return fail('insufficient');

  const bought = unlockItem({ ...state, quyt: state.quyt - item.price }, id);
  return { state: bumpQuestStat(bought, ctx.config, 'ShopPurchase', 1, ctx.now), result: { itemId: id, price: item.price } };
};

/**
 * AchievementService.CheckFullSet: đang dùng nhân vật, xúc xắc, lưng và mặt thẻ đều KHÔNG phải món mặc định → `ach.fullset` = true,
 * đạt một lần là giữ. Trả nguyên state nếu chưa đủ / đã ghi nhận. Ô trống thì tính món mặc định của ô (ShopService.EquippedId).
 */
export function checkFullSet(state: State, cfg: EconomyConfig): State {
  if (state.ach.fullset) return state;
  for (const slot of ['Character', 'Dice', 'CardBack', 'CardFace'] as const) {
    const id = state.equipped[slot];
    const item = id == null ? undefined : cfg.itemById.get(id);
    if (item == null || item.ownedByDefault) return state;
  }
  return { ...state, ach: { ...state.ach, fullset: true } };
}

/**
 * Hiệu ứng ẩn của `equip` (chạy sau khi đã đặt món): thành tựu "Diện Từ Đầu Tới Chân" (CheckFullSet) + bộ đếm nhiệm vụ
 * EquippedOtherCharacter (QuestService.Sync). Không đổi gì → trả nguyên state.
 */
export function applyEquipEffects(state: State, ctx: CommandContext): State {
  return checkFullSet(syncEquippedOtherCharacter(state), ctx.config);
}
