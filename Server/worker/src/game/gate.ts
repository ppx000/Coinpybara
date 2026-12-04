// Chốt chặn ở worker, trước khi tới Durable Object (rà lỗi 02/12/2026, user chốt):
//
//   • Bảo trì (#34): cấu hình maintenanceUntil có chữ (trang quản trị /admin, gốc config/gate.json) → từ chối MỌI yêu cầu trừ GET /v1/health: 503 { error: 'maintenance', until }.
//   • Bắt cập nhật (#34): minAppVersion có số → app gửi phiên bản thấp hơn (header X-Coinpybara-Version = Application.version)
//     hoặc không gửi (app trước 02/12) → 426 { error: 'update', minAppVersion }.
//     App nhận hai lời từ chối này ở đâu cũng về màn Loading, GIỮ đăng nhập, hiện hộp BẢO TRÌ / CÓ BẢN MỚI (không đăng xuất —
//     khách bị đăng xuất là mất hẳn tài khoản).
//   • Tài khoản bị khoá trên Firebase (K22): kiểm khi nhận phiên (/v1/session claim=1) và cứ BAN_CHECK_EVERY_MS ở các lệnh cần
//     phiên → 403 { error: 'banned' } — app hiện hộp TÀI KHOẢN BỊ KHOÁ ngay, không đợi vé hết hạn (~1 giờ).
//
// WebSocket không đọc được thân trả lời khi bắt tay hỏng (máy chỉ thấy 1006), nên với WebSocket worker nhận kết nối rồi gửi
// một tin { t: <lỗi>, … } và đóng ngay bằng mã riêng (CLOSE_*) — máy biết đúng lý do.
import type { GateConfig } from './economy/config';
import { healthBody } from './status';

export const VERSION_HEADER = 'X-Coinpybara-Version';

export const CLOSE_MAINTENANCE = 4503;
export const CLOSE_UPDATE = 4426;
export const CLOSE_BANNED = 4423;   // 4403 đã dùng cho "không vào được phòng / ván" (roomDO, matchDO)
export const CLOSE_TUTORIAL = 4424;

/** Kiểm lại tài khoản bị khoá trên Firebase không dày hơn bấy lâu mỗi tài khoản (trừ lúc nhận phiên). */
export const BAN_CHECK_EVERY_MS = 10 * 60_000;

export interface Refusal {
  status: number;
  body: { error: 'maintenance'; until: string } | { error: 'update'; minAppVersion: string } | { error: 'banned' } | { error: 'kicked' }
    | { error: 'tutorialRequired' };
  /** Mã đóng WebSocket tương ứng. */
  close: number;
}

/** So hai phiên bản dạng số chấm ("0.2.0" < "0.10"). Thiếu phần = 0. */
export function compareVersions(a: string, b: string): number {
  const pa = a.split('.').map(x => Number.parseInt(x, 10) || 0), pb = b.split('.').map(x => Number.parseInt(x, 10) || 0);
  for (let i = 0; i < Math.max(pa.length, pb.length); i++) {
    const d = (pa[i] ?? 0) - (pb[i] ?? 0);
    if (d !== 0) return d < 0 ? -1 : 1;
  }
  return 0;
}

/** Bảo trì / bắt cập nhật cho yêu cầu mang phiên bản app `appVersion` (null = không gửi). Không chặn → null. */
export function serverGate(gate: GateConfig, appVersion: string | null, log?: (msg: string) => void): Refusal | null {
  const h = healthBody({}, gate, 0, log);
  if (h.maintenanceUntil) return { status: 503, body: { error: 'maintenance', until: h.maintenanceUntil }, close: CLOSE_MAINTENANCE };
  if (h.minAppVersion) {
    const mine = (appVersion ?? '').trim();
    if (!/^\d+(\.\d+){0,3}$/.test(mine) || compareVersions(mine, h.minAppVersion) < 0) {
      return { status: 426, body: { error: 'update', minAppVersion: h.minAppVersion }, close: CLOSE_UPDATE };
    }
  }
  return null;
}

export const BANNED: Refusal = { status: 403, body: { error: 'banned' }, close: CLOSE_BANNED };

/**
 * Chưa xong Hướng dẫn màn 1–3 thì không được chơi online (Docs/KeHoach_MayChuGiuDuLieu.md quyết định 13): ghép bàn, tạo / vào phòng.
 * Chỉ áp cho tài khoản ĐÃ có `state` — tài khoản chưa chuyển sang máy chủ giữ dữ liệu thì được qua (giai đoạn chuyển tiếp).
 */
export const TUTORIAL_REQUIRED: Refusal = { status: 403, body: { error: 'tutorialRequired' }, close: CLOSE_TUTORIAL };
