// Trạng thái máy chủ cho app — GET /v1/health (không cần vé; màn Loading hỏi mỗi lần mở game, cùng lượt lấy giờ máy chủ).
// User chốt 02/12/2026 khi gỡ bản giả FakeAuthConfig: bảo trì, bắt buộc cập nhật và email hỗ trợ do máy chủ báo.
//
//   { ok: true, time, maintenanceUntil?, minAppVersion?, supportEmail? }
//
// Đặt bằng biến trong wrangler.jsonc ("vars"), sửa xong `npm run deploy`. Để trống = tắt / không có:
//   MAINTENANCE_UNTIL  giờ dự kiến xong, hiện nguyên văn trong hộp "Dự kiến xong lúc …" (vd "15:00 hôm nay"). Có chữ =
//                      đang bảo trì: app dừng ở màn Loading / Đăng nhập, THỬ LẠI hỏi lại máy chủ. Máy chủ KHÔNG tự chặn
//                      yêu cầu nào — chỉ app tự dừng (người đang chơi vẫn chơi tiếp tới khi mở lại game).
//   MIN_APP_VERSION    phiên bản app thấp nhất còn chơi được, dạng số chấm (vd "0.2.0"), so với Application.version của
//                      app: thấp hơn → hộp CÓ BẢN MỚI, không vào game. Sai dạng → bỏ qua + ghi lỗi.
//   SUPPORT_EMAIL      email hiện trong hộp TÀI KHOẢN BỊ KHOÁ ("Cần hỗ trợ, gửi email tới …"). Trống → hộp bỏ câu đó.

export interface StatusVars {
  MAINTENANCE_UNTIL?: string;
  MIN_APP_VERSION?: string;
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

/** Thân trả lời của GET /v1/health. `log`: báo biến đặt sai dạng. */
export function healthBody(v: StatusVars, now: number, log: (msg: string) => void = () => {}): HealthBody {
  const body: HealthBody = { ok: true, time: now };
  const maintenance = text(v.MAINTENANCE_UNTIL);
  if (maintenance) body.maintenanceUntil = maintenance;
  const min = text(v.MIN_APP_VERSION);
  if (min) {
    if (/^\d+(\.\d+){0,3}$/.test(min)) body.minAppVersion = min;
    else log(`[Trạng thái] MIN_APP_VERSION "${min}" sai dạng (cần số chấm, vd 0.2.0) — bỏ qua, không bắt cập nhật.`);
  }
  const email = text(v.SUPPORT_EMAIL);
  if (email) body.supportEmail = email;
  return body;
}
