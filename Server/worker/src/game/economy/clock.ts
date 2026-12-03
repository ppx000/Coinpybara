// Ngày giờ Việt Nam (UTC+7, không có giờ mùa hè) cho mọi luật tính ngày của máy chủ giữ dữ liệu: Quà 7 ngày, Nhiệm vụ Hằng ngày,
// hạn Rung Cây. Bản TypeScript của Assets/Scripts/Shop/ShopClock.cs — ngày dạng yyyy-MM-dd, sang ngày lúc 0 giờ giờ Việt Nam.
// Hàm thuần: nhận ms từ 1970 (UTC) do máy chủ đưa vào, không đọc đồng hồ.

/** UTC+7 tính bằng ms. */
export const VN_OFFSET_MS = 7 * 3_600_000;
export const DAY_MS = 86_400_000;

/** Ngày (yyyy-MM-dd) theo giờ Việt Nam của thời điểm `ms`. */
export function vnDay(ms: number): string {
  return new Date(ms + VN_OFFSET_MS).toISOString().slice(0, 10);
}

/** Số thứ tự ngày (số ngày từ 1970-01-01) của một ngày yyyy-MM-dd — trừ hai số này ra số ngày chênh. Sai dạng → NaN. */
export function dayNumber(day: string): number {
  if (!/^\d{4}-\d{2}-\d{2}$/.test(day)) return NaN;
  const ms = Date.parse(`${day}T00:00:00Z`);
  return Number.isNaN(ms) ? NaN : ms / DAY_MS;
}

/** Thời điểm (ms, UTC) 0 giờ giờ Việt Nam của ngày yyyy-MM-dd. Sai dạng → NaN. */
export function dayStartMs(day: string): number {
  return dayNumber(day) * DAY_MS - VN_OFFSET_MS;
}
