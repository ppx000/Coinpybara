// Chặn đoán mật khẩu trang quản trị (Docs/KeHoach_CauHinhMayChu.md Phụ lục D). Đếm CHUNG mọi máy chủ nên nằm trong một Durable Object
// (src/do/adminGuardDO.ts, tên "global"); phần tính toán ở đây là hàm THUẦN: nhận trạng thái + giờ, trả trạng thái mới.
//   • 5 lần sai trong 15 phút từ MỘT địa chỉ → khoá địa chỉ đó 15 phút.
//   • 30 lần sai trong 1 giờ (mọi địa chỉ cộng lại) → khoá TẤT CẢ 1 giờ.
// Bị khoá thì /admin/api/login trả 429 { error: "locked", retryAfterMs } — kiểm TRƯỚC khi so mật khẩu nên đoán tiếp cũng không biết đúng sai.

export const IP_FAIL_LIMIT = 5;
export const IP_WINDOW_MS = 15 * 60_000;
export const IP_LOCK_MS = 15 * 60_000;
export const ALL_FAIL_LIMIT = 30;
export const ALL_WINDOW_MS = 60 * 60_000;
export const ALL_LOCK_MS = 60 * 60_000;

export interface GuardState {
  /** Địa chỉ → các lần sai gần đây (ms). */
  ips: Record<string, number[]>;
  /** Mọi lần sai gần đây (ms). */
  all: number[];
  /** Địa chỉ → khoá tới lúc (ms). */
  lockedIps: Record<string, number>;
  /** Khoá tất cả tới lúc (ms); 0 = không khoá. */
  lockAll: number;
}

export type GuardCheck = { ok: true } | { ok: false; retryAfterMs: number };

export const emptyGuard = (): GuardState => ({ ips: {}, all: [], lockedIps: {}, lockAll: 0 });

/** Địa chỉ `ip` đang bị khoá không (tính cả khoá tất cả). */
export function guardCheck(st: GuardState, ip: string, now: number): GuardCheck {
  const until = Math.max(st.lockAll, st.lockedIps[ip] ?? 0);
  return until > now ? { ok: false, retryAfterMs: until - now } : { ok: true };
}

/** Ghi một lần đăng nhập sai của `ip` lúc `now`; trả trạng thái mới (đã dọn mục hết hạn, đã khoá nếu vượt giới hạn). */
export function guardFail(st: GuardState, ip: string, now: number): GuardState {
  const ips: Record<string, number[]> = {};
  for (const [k, times] of Object.entries(st.ips)) {
    const keep = times.filter(t => now - t < IP_WINDOW_MS);
    if (keep.length > 0) ips[k] = keep;
  }
  const lockedIps: Record<string, number> = {};
  for (const [k, until] of Object.entries(st.lockedIps)) if (until > now) lockedIps[k] = until;
  let all = [...st.all.filter(t => now - t < ALL_WINDOW_MS), now];
  let lockAll = st.lockAll > now ? st.lockAll : 0;

  ips[ip] = [...(ips[ip] ?? []), now];
  if (ips[ip].length >= IP_FAIL_LIMIT) {
    lockedIps[ip] = now + IP_LOCK_MS;
    delete ips[ip];
  }
  if (all.length >= ALL_FAIL_LIMIT) {
    lockAll = now + ALL_LOCK_MS;
    all = [];
  }
  return { ips, all, lockedIps, lockAll };
}
