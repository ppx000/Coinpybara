// Nạp Ngọc — bản máy chủ của TopUpService.Purchase (Docs/KeHoach_MayChuGiuDuLieu.md Đợt 2, quyết định 7 và 8, user chốt 03/12/2026).
//
// Lệnh `topup {packId}`: chỉ chạy khi biến máy chủ TOPUP_FREE = "1" (bản thử tặng Ngọc miễn phí, wrangler.jsonc); bản phát hành đặt "0"
// thì mọi lệnh trả 403 `disabled`. Luật lần đầu ×2: gói có `firstTimeDouble` mà tài khoản chưa nạp gói đó thì nhận gấp đôi; gói nào
// mua rồi cũng được đánh dấu (state.topUps) — kể cả gói không có ưu đãi, như PlayerProfile.MarkToppedUp.
//
// CHUẨN BỊ CHO K40 (Nạp Ngọc thật qua Google Play, làm sau dự án này — CHƯA xây ở đây):
//   • `state.purchases` là sổ đơn: mỗi đơn có `orderId` DUY NHẤT (mã đơn của Google Play). `creditPurchase` là chỗ K40 sẽ gọi sau khi
//     máy chủ kiểm xong hoá đơn với Google: đơn đã ghi rồi thì trả `alreadyClaimed` (không cộng Ngọc hai lần).
//   • Khách (đăng nhập ẩn danh — claim `firebase.sign_in_provider` = 'anonymous') KHÔNG được nạp tiền thật (quyết định 8): K40 kiểm
//     provider này ở route xác minh đơn, TRƯỚC khi gọi `creditPurchase`. Lệnh miễn phí hôm nay không kiểm vì không có tiền thật.
//   • Lệnh miễn phí không ghi vào sổ đơn (không có đơn nào).
import type { Handler, HandlerResult } from './commands';
import { EconomyConfig } from './config';
import { fail } from './handlerKit';
import { Purchase, State } from './state';

export interface TopUpApplied { state: State; ngoc: number; doubled: boolean }

/** Cộng Ngọc của gói + đánh dấu đã nạp (TopUpService.Amount + MarkToppedUp). Gói không có → null. Lõi chung của lệnh miễn phí và K40. */
export function applyTopUp(state: State, cfg: EconomyConfig, packId: string): TopUpApplied | null {
  const pack = cfg.shop.topUps.find(p => p.id === packId);
  if (pack == null) return null;
  const doubled = pack.firstTimeDouble && !state.topUps.includes(pack.id);
  const ngoc = doubled ? pack.ngoc * 2 : pack.ngoc;
  return {
    state: { ...state, ngoc: state.ngoc + ngoc, topUps: state.topUps.includes(pack.id) ? state.topUps : [...state.topUps, pack.id] },
    ngoc, doubled,
  };
}

/** Ghi một đơn thật vào sổ + cộng Ngọc (K40 sẽ gọi). `orderId` đã có → alreadyClaimed; gói lạ → invalid. */
export function creditPurchase(state: State, cfg: EconomyConfig, p: Purchase): TopUpApplied | { error: 'alreadyClaimed' | 'invalid' } {
  if ((state.purchases ?? []).some(x => x.orderId === p.orderId)) return { error: 'alreadyClaimed' };
  const applied = applyTopUp(state, cfg, p.packId);
  if (applied == null) return { error: 'invalid' };
  return { ...applied, state: { ...applied.state, purchases: [...(state.purchases ?? []), { ...p, ngoc: applied.ngoc }] } };
}

export const topupHandler: Handler = (state, args, ctx): HandlerResult => {
  if (!ctx.topUpFree) return fail('disabled');
  const packId = args.packId;
  if (typeof packId !== 'string' || packId === '') return fail('invalid', 'packId');
  const applied = applyTopUp(state, ctx.config, packId);
  if (applied == null) return fail('invalid', 'unknownPack');
  return { state: applied.state, result: { packId, ngoc: applied.ngoc, doubled: applied.doubled } };
};
