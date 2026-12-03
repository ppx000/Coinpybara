// Quà 7 ngày — bản máy chủ của ShopService.Daily / ClaimDaily (Docs/KeHoach_MayChuGiuDuLieu.md Đợt 2). Chuỗi 7 ngày: nhận hôm nay
// khi hôm qua đã nhận (tiếp ngày kế) hoặc chưa nhận bao giờ / lỡ ngày (về ngày 1); xong ngày 7 thì quay về ngày 1. Ngày theo giờ
// máy chủ, sang ngày lúc 0 giờ giờ Việt Nam (clock.ts).
//
// Tự sửa ngày lưu nằm SAU hôm nay (bản cũ lưu theo giờ điện thoại chạy sai): giữ chuỗi, ghi lại ngày nhận là hôm nay — coi như hôm nay
// đã nhận, mai nhận tiếp ngày kế. Lần sửa đó là một thay đổi state THẬT nên lệnh trả ok (không phải lỗi, vì lỗi thì không ghi) với
// result.claimed = false, result.corrected = true.
import type { Handler } from './commands';
import { dayNumber, vnDay } from './clock';
import { fail } from './handlerKit';

export const dailyHandler: Handler = (state, _args, ctx) => {
  const today = vnDay(ctx.now);
  const todayN = dayNumber(today);
  const { count, last } = state.daily;
  const lastN = last === '' ? Number.NEGATIVE_INFINITY : dayNumber(last);

  if (lastN > todayN) {
    return { state: { ...state, daily: { count, last: today } }, result: { claimed: false, corrected: true } };
  }
  if (lastN === todayN) return fail('alreadyClaimed');

  const dayIndex = lastN === todayN - 1 ? count % 7 : 0;
  const quyt = ctx.config.shop.dailyQuyt;
  const amount = dayIndex < quyt.length ? quyt[dayIndex] : 0;
  return {
    state: { ...state, quyt: state.quyt + Math.max(0, amount), daily: { count: dayIndex + 1, last: today } },
    result: { claimed: true, dayIndex, amount },
  };
};
