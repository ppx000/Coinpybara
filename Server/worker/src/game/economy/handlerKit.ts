// Đồ nghề chung của các hàm xử lý lệnh (shop / daily / gacha / topup): trả lỗi, đọc `expect`, mở khoá đồ. Chỉ dùng KIỂU từ
// commands.ts (import type — không vòng lặp lúc chạy).
import type { ErrorCode, HandlerResult } from './commands';
import type { State } from './state';

export const fail = (error: ErrorCode, reason?: string): HandlerResult => ({ error, reason });

type Obj = Record<string, unknown>;
export const isObj = (v: unknown): v is Obj => typeof v === 'object' && v !== null && !Array.isArray(v);

/**
 * `expect` app gửi kèm lệnh tiêu tiền: giá + loại tiền app ĐANG HIỆN (chống lệch giá — quên deploy sau khi đổi giá).
 * Thiếu / sai dạng → null (lệnh `invalid`). `currency` rỗng nếu lệnh không cần (Rung Cây luôn Ngọc).
 */
export function readExpect(v: unknown): { currency: string; price: number } | null {
  if (!isObj(v) || typeof v.price !== 'number' || !Number.isInteger(v.price)) return null;
  if (v.currency !== undefined && typeof v.currency !== 'string') return null;
  return { currency: (v.currency as string | undefined) ?? '', price: v.price };
}

/** Thêm một món vào kho + nhãn MỚI (PlayerProfile.UnlockItem). Đã có thì trả nguyên state (cùng tham chiếu). */
export function unlockItem(state: State, itemId: string): State {
  if (state.items.includes(itemId)) return state;
  return { ...state, items: [...state.items, itemId], unseen: [...state.unseen, itemId] };
}
