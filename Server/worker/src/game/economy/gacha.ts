// Rung Cây Quýt (gacha) — bản máy chủ của Assets/Scripts/Shop/GachaService.cs (Docs/KeHoach_MayChuGiuDuLieu.md Đợt 2). Luật giữ
// nguyên bản Unity: sự kiện chỉ mở trong [gachaStart, gachaStart + gachaDays) tính 0 giờ giờ Việt Nam; giá 1 lượt / 10 lượt trả bằng
// Ngọc; mỗi lượt cộng bộ đếm bảo hiểm, lượt thứ `pity` chắc chắn ra nhân vật giới hạn, ra nhân vật giới hạn (kể cả khi bị đổi Quýt)
// thì về 0; nhân vật đã có thì đổi ra Quýt (thường 300, giới hạn 1000); lịch sử mới nhất ở đầu, giữ historyMax dòng.
//
// Khác bản Unity ở đúng một chỗ: ngẫu nhiên do MÁY CHỦ quay (ctx.rng — crypto.getRandomValues thật, test đưa bản có hạt giống), app
// không quyết được kết quả. Toàn bộ danh sách kết quả nằm trong `result` → gửi lại cùng reqId thì trả đúng kết quả cũ, không quay lại.
import type { Handler, HandlerResult } from './commands';
import { DAY_MS, dayStartMs } from './clock';
import { EconomyConfig } from './config';
import { fail, readExpect, unlockItem } from './handlerKit';
import { GachaHistoryEntry, GachaKindName, State } from './state';
import type { Rand } from '../types';

/** Số lượt một lệnh `spin` được quay (nút "Quay 1" và "Quay 10"). */
export const SPIN_COUNTS: readonly number[] = [1, 10];

/** Một lượt quay trả cho app — cùng dạng một dòng lịch sử. */
export type GachaResultEntry = GachaHistoryEntry;

/** Khung giờ sự kiện [bắt đầu, kết thúc) tính ms. Ngày bắt đầu sai dạng → null. */
export function gachaWindow(cfg: EconomyConfig): { start: number; end: number } | null {
  const start = dayStartMs(cfg.shop.gacha.start);
  if (Number.isNaN(start)) return null;
  return { start, end: start + Math.max(0, cfg.shop.gacha.days) * DAY_MS };
}

/** GachaService.Cost: 10 lượt trở lên giá gói 10, còn lại giá lẻ × số lượt. */
export function gachaCost(cfg: EconomyConfig, count: number): number {
  return count >= 10 ? cfg.shop.gacha.costTen : cfg.shop.gacha.costOne * count;
}

/** Phần thưởng thô của một lượt (chưa xét đã có hay chưa) — GachaService.Roll. */
export interface RawRoll { kind: 'LimitedNew' | 'CharacterNew' | 'Quyt'; itemId: string; quyt: number; tier: number }

export function rollGacha(cfg: EconomyConfig, rng: Rand, forceLimited: boolean): RawRoll {
  const g = cfg.shop.gacha;
  if (forceLimited) return { kind: 'LimitedNew', itemId: g.limited.id, quyt: 0, tier: -1 };
  let total = g.limited.weight + g.common.weight;
  for (const t of g.quyt) total += t.weight;
  let r = rng() * total;
  if ((r -= g.limited.weight) < 0) return { kind: 'LimitedNew', itemId: g.limited.id, quyt: 0, tier: -1 };
  if ((r -= g.common.weight) < 0) {
    return { kind: 'CharacterNew', itemId: g.common.ids[Math.floor(rng() * g.common.ids.length)], quyt: 0, tier: -1 };
  }
  for (let i = 0; i < g.quyt.length; i++) {
    if ((r -= g.quyt[i].weight) < 0 || i === g.quyt.length - 1) return { kind: 'Quyt', itemId: '', quyt: g.quyt[i].amount, tier: i };
  }
  return { kind: 'Quyt', itemId: '', quyt: 0, tier: -1 };
}

/** Cấu hình gacha có dùng được không (GachaService.Validate). Hợp lệ → null. */
function configProblem(cfg: EconomyConfig): string | null {
  const g = cfg.shop.gacha;
  if (!cfg.itemById.has(g.limited.id)) return `limitedId:${g.limited.id}`;
  if (g.common.ids.length === 0) return 'commonIds';
  for (const id of g.common.ids) if (!cfg.itemById.has(id)) return `commonId:${id}`;
  if (g.limited.weight + g.common.weight + g.quyt.reduce((s, t) => s + t.weight, 0) <= 0) return 'totalWeight';
  return null;
}

export const spinHandler: Handler = (state, args, ctx): HandlerResult => {
  const cfg = ctx.config;
  const g = cfg.shop.gacha;
  const count = args.count;
  if (typeof count !== 'number' || !SPIN_COUNTS.includes(count)) return fail('invalid', 'count');
  const expect = readExpect(args.expect);
  if (expect == null) return fail('invalid', 'expect');

  const win = gachaWindow(cfg);
  if (win == null) return fail('internal', 'gachaStart');
  if (ctx.now < win.start || ctx.now >= win.end) return fail('notActive');
  const bad = configProblem(cfg);
  if (bad != null) return fail('internal', bad);

  const cost = gachaCost(cfg, count);
  if (expect.price !== cost) return fail('priceChanged', `price:${cost}`);
  if (state.ngoc < cost) return fail('insufficient');

  let next: State = { ...state, ngoc: state.ngoc - cost };
  let pity = state.gacha.pity;
  let spins = state.gacha.spins;
  const results: GachaResultEntry[] = [];
  for (let i = 0; i < count; i++) {
    pity++;
    spins++;
    const raw = rollGacha(cfg, ctx.rng, pity >= g.pity);
    let kind: GachaKindName = raw.kind;
    let quyt = raw.quyt;
    const limited = raw.kind === 'LimitedNew';
    if (limited) pity = 0;   // ra nhân vật giới hạn (cả khi bị đổi Quýt) là về 0

    // GachaService.Grant: Quýt cộng thẳng; nhân vật đã có (kho đã tính món mặc định) thì đổi ra Quýt, chưa có thì vào kho + MỚI.
    if (raw.kind === 'Quyt') next = { ...next, quyt: next.quyt + quyt };
    else if (next.items.includes(raw.itemId)) {
      kind = limited ? 'LimitedConverted' : 'CharacterConverted';
      quyt = limited ? g.limitedOwnedQuyt : g.duplicateQuyt;
      next = { ...next, quyt: next.quyt + quyt };
    } else next = unlockItem(next, raw.itemId);

    results.push({ n: spins, kind, itemId: raw.itemId, quyt, tier: raw.tier, at: ctx.now });
  }

  // Mới nhất ở đầu: các lượt vừa quay (lượt cuối trước) rồi tới lịch sử cũ, cho tới historyMax (như bản Unity, lượt mới không bị cắt).
  const history: GachaHistoryEntry[] = [...results].reverse();
  for (const old of state.gacha.history) {
    if (history.length >= Math.max(1, g.historyMax)) break;
    history.push(old);
  }
  return { state: { ...next, gacha: { pity, spins, history } }, result: { count, cost, results } };
};
