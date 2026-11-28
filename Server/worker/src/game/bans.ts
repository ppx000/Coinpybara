// Khoá ghép trận khi từ chối ghép (hết 15 giây xác nhận mà chưa bấm Sẵn sàng) — chép Assets/Scripts/Online/MatchBanRules.cs:
// lần 1: 5 phút · lần 2: 10 · lần 3: 20 · từ lần 4: 30. Sau 6 tiếng không vi phạm thì về lại mốc 5 phút.

export const BAN_MINUTES = [5, 10, 20, 30];
export const BAN_RESET_HOURS = 6;

/** Lưu ở Durable Object Player của từng tài khoản. Thời gian là ms (Date.now). */
export interface BanState {
  level: number;
  until: number;
  /** Lần vi phạm gần nhất. */
  last: number;
}

export interface Ban {
  level: number;
  until: number;
}

/** Đang bị khoá tới lúc nào; null = không bị khoá. */
export function activeBan(s: BanState | null | undefined, now: number): Ban | null {
  return s != null && s.until > now ? { level: s.level, until: s.until } : null;
}

/** Ghi một lần vi phạm, trả trạng thái mới. */
export function recordViolation(s: BanState | null | undefined, now: number): BanState {
  let level = s?.level ?? 0;
  if (s == null || now - s.last >= BAN_RESET_HOURS * 3600_000) level = 0;
  level = Math.min(level + 1, BAN_MINUTES.length);
  return { level, until: now + BAN_MINUTES[level - 1] * 60_000, last: now };
}
