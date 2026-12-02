// Mỗi tài khoản chỉ chơi trên MỘT máy (HANDOFF Đăng nhập: "Đăng nhập ở máy thứ hai → đẩy máy cũ ra"; user chốt 01/12/2026
// báo máy cũ NGAY). Mỗi lần vào game (màn Loading), máy tạo một mã phiên ngẫu nhiên và mở WebSocket /v1/session với
// claim=1: máy chủ (PlayerDO) ghi mã đó là phiên hiện hành và đẩy mọi kết nối phiên khác của tài khoản ra
// ({ t: 'kicked' }, đóng 4409). Nối lại sau rớt mạng thì claim=0: còn đúng phiên thì nhận, không thì bị đẩy ra luôn.
// Máy gửi mã phiên ở header X-Coinpybara-Session với mọi yêu cầu; lưu hồ sơ, mở ván, phòng, ghép bàn từ phiên cũ → 403
// { error: 'kicked' } (chặn thật, kể cả khi máy cũ lỡ không nhận được tin đẩy ra). Không gửi header: bản thật cũng chặn (app
// trước 02/12 — rà lỗi 02/12 K24, index.ts sessionRefusal); chạy máy chủ trên máy (DEV_AUTH=1, test e2e) thì cho qua.

export const SESSION_HEADER = 'X-Coinpybara-Session';
export const CLOSE_KICKED = 4409;
export const CLOSE_KICKED_REASON = 'kicked';

/** Mã phiên do máy tạo: 32 ký tự hex (Guid "N"). */
export function validSessionId(sid: string | null | undefined): sid is string {
  return typeof sid === 'string' && /^[0-9a-f]{32}$/.test(sid);
}

/** Yêu cầu mang mã phiên <sid> có được làm không. Chưa có phiên nào / không gửi mã (app cũ) → được. */
export function sessionAllowed(current: string | null | undefined, sid: string | null | undefined): boolean {
  if (!sid || !current) return true;
  return current === sid;
}

/**
 * Một kết nối phiên mới: nhận phiên (claim) thì ghi phiên mới và đẩy các kết nối khác; nối lại thì chỉ giữ nếu còn đúng
 * phiên, không thì đẩy chính nó ra.
 */
export function onSessionConnect(current: string | null | undefined, sid: string, claim: boolean):
  { store: string | null; kickOthers: boolean; kickSelf: boolean } {
  if (claim) return { store: sid, kickOthers: true, kickSelf: false };
  if (!sessionAllowed(current, sid)) return { store: null, kickOthers: false, kickSelf: true };
  // Nối lại mà máy chủ chưa có phiên nào (vd vừa xoá tài khoản rồi tạo lại) → nhận luôn phiên này.
  return { store: current ? null : sid, kickOthers: false, kickSelf: false };
}
