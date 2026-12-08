// Trạng thái máy chủ cho app — GET /v1/health (không cần vé; màn Loading hỏi mỗi lần mở game, cùng lượt lấy giờ máy chủ).
// User chốt 02/12/2026 khi gỡ bản giả FakeAuthConfig: bảo trì, bắt buộc cập nhật và email hỗ trợ do máy chủ báo.
//
//   { ok: true, time, maintenanceUntil?, minAppVersion?, supportEmail? }
//
// Bảo trì + phiên bản app thấp nhất nay là CẤU HÌNH (Docs/KeHoach_CauHinhMayChu.md): gốc ở src/game/config/gate.json, chỉnh trên trang quản trị
// /admin (mục Bảo trì), máy chủ áp sau 1–2 phút — không còn là biến wrangler.jsonc, không cần deploy. Truyền vào đây qua `gate` (cfg.gate
// của liveConfig). Để trống = tắt / không có:
//   maintenanceUntil   giờ dự kiến xong, hiện nguyên văn trong hộp "Dự kiến xong lúc …" (vd "15:00 hôm nay"). Có chữ = đang bảo trì:
//                      máy chủ từ chối mọi yêu cầu trừ /v1/health (gate.ts), app dừng ở màn Loading / Đăng nhập, THỬ LẠI hỏi lại máy chủ.
//   minAppVersion      phiên bản app thấp nhất còn chơi được, dạng số chấm (vd "0.2.0"), so với Application.version của
//                      app: thấp hơn → hộp CÓ BẢN MỚI, không vào game. Sai dạng → bỏ qua + ghi lỗi.
// Còn là biến trong wrangler.jsonc ("vars", sửa xong `npm run deploy`):
//   SUPPORT_EMAIL      email gửi kèm hộp TÀI KHOẢN BỊ KHOÁ. Từ 06/12/2026 app KHÔNG còn hiện câu "Cần hỗ trợ, gửi email tới …" (user bỏ, gợi ý chữ C13) — biến vẫn gửi, để dùng lại nếu cần.
import type { GateConfig } from './economy/config';

export interface StatusVars {
  SUPPORT_EMAIL?: string;
}

export interface HealthBody {
  ok: true;
  time: number;
  maintenanceUntil?: string;
  minAppVersion?: string;
  supportEmail?: string;
}

const text = (v: unknown) => (typeof v === 'string' ? v.trim() : '');

/** Thân trả lời của GET /v1/health. `gate` = bảo trì + phiên bản thấp nhất đang chạy. `log`: báo phiên bản thấp nhất sai dạng. */
export function healthBody(v: StatusVars, gate: GateConfig, now: number, log: (msg: string) => void = () => {}): HealthBody {
  const body: HealthBody = { ok: true, time: now };
  const maintenance = text(gate.maintenanceUntil);
  if (maintenance) body.maintenanceUntil = maintenance;
  const min = text(gate.minAppVersion);
  if (min) {
    if (/^\d+(\.\d+){0,3}$/.test(min)) body.minAppVersion = min;
    else log(`[Trạng thái] Bản app thấp nhất "${min}" sai dạng (cần số chấm, vd 0.2.0) — bỏ qua, không bắt cập nhật.`);
  }
  const email = text(v.SUPPORT_EMAIL);
  if (email) body.supportEmail = email;
  return body;
}
