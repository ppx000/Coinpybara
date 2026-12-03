// Góp ý gửi lên máy chủ (rà lỗi 02/12 K20, user chốt 03/12/2026). POST /v1/feedback (vé như mọi lệnh người chơi) cất vào
// Durable Object FeedbackBoxDO (src/do/feedbackDO.ts, SQLite). Giới hạn mỗi tài khoản: 1 góp ý / 60 giây và 5 / ngày
// → 429 { ok:false, code:'too_many' }. Chủ game đọc bằng GET /v1/admin/feedback?since=<ms> kèm header
// `Authorization: Bearer <ADMIN_TOKEN>` (secret của Worker; chưa đặt thì đường này trả 404) — `npm run feedback`.
// TypeScript thuần — test trực tiếp.
import { replaceControls } from './chatFilter';

/** Độ dài nội dung — khớp FeedbackDialog.cs (MinLength = 10, MaxLength = 500; Unity đếm đơn vị UTF-16 như .length ở đây). */
export const FEEDBACK_MIN = 10;
export const FEEDBACK_MAX = 500;
/** Chuỗi "thông tin máy" (kiểu máy · hệ điều hành) tối đa bấy nhiêu đơn vị UTF-16. */
export const FEEDBACK_DEVICE_MAX = 120;
export const FEEDBACK_TYPES = ['bug', 'idea', 'other'] as const;
export type FeedbackKind = (typeof FEEDBACK_TYPES)[number];

/** Giới hạn gửi: tối đa 1 góp ý / FEEDBACK_GAP_MS và FEEDBACK_PER_DAY góp ý / FEEDBACK_DAY_MS mỗi tài khoản. */
export const FEEDBACK_GAP_MS = 60_000;
export const FEEDBACK_PER_DAY = 5;
export const FEEDBACK_DAY_MS = 24 * 60 * 60_000;

/** Một góp ý đã cất. */
export interface FeedbackEntry {
  id: number;
  uid: string;
  name: string;
  type: FeedbackKind;
  text: string;
  /** Rỗng = người gửi bỏ tích "gửi kèm thông tin máy". */
  device: string;
  /** Phiên bản app (header X-Coinpybara-Version); rỗng = app không gửi. */
  appVersion: string;
  createdAt: number;
}

export interface FeedbackInput {
  type: FeedbackKind;
  text: string;
  device: string;
}

/** Đọc thân POST /v1/feedback: { type: 'bug'|'idea'|'other', text, device? }. Sai dạng / độ dài → null. */
export function parseFeedback(body: unknown): FeedbackInput | null {
  if (body == null || typeof body !== 'object') return null;
  const b = body as Record<string, unknown>;
  if (typeof b.text !== 'string') return null;
  const type = FEEDBACK_TYPES.find(t => t === b.type);
  if (type == null) return null;
  // Giữ xuống dòng (góp ý nhiều dòng), bỏ ký tự điều khiển còn lại.
  const text = b.text.replace(/\r\n?/g, '\n').replace(/[\u0000-\u0009\u000b-\u001f\u007f]/g, '').trim();
  if (text.length < FEEDBACK_MIN || text.length > FEEDBACK_MAX) return null;
  let device = '';
  if (b.device != null) {
    if (typeof b.device !== 'string') return null;
    device = replaceControls(b.device, ' ').trim();
    if (device.length > FEEDBACK_DEVICE_MAX) return null;
  }
  return { type, text, device };
}

/** Phiên bản app từ header: chỉ nhận dạng số chấm (như gate.ts), không thì rỗng. */
export function cleanAppVersion(v: string | null): string {
  const s = (v ?? '').trim();
  return /^\d+(\.\d+){0,3}$/.test(s) ? s : '';
}

/**
 * Được gửi thêm một góp ý lúc `now` không? `times` = các mốc gửi trước của tài khoản đó (lọc trong FEEDBACK_DAY_MS là đủ,
 * thừa cũng được). Từ chối thì trả còn bao lâu nữa mới gửi được (ms).
 */
export function feedbackAllow(times: readonly number[], now: number): { ok: true } | { ok: false; retryAfterMs: number } {
  const day = times.filter(t => now - t < FEEDBACK_DAY_MS).sort((a, b) => a - b);
  let wait = 0;
  const last = day[day.length - 1];
  if (last != null && now - last < FEEDBACK_GAP_MS) wait = last + FEEDBACK_GAP_MS - now;
  if (day.length >= FEEDBACK_PER_DAY) wait = Math.max(wait, day[day.length - FEEDBACK_PER_DAY] + FEEDBACK_DAY_MS - now);
  return wait > 0 ? { ok: false, retryAfterMs: wait } : { ok: true };
}

/** So hai chuỗi không lộ độ dài / vị trí khác nhau qua thời gian chạy (so băm SHA-256 của cả hai). */
export async function sameSecret(a: string, b: string): Promise<boolean> {
  const enc = new TextEncoder();
  const [ha, hb] = await Promise.all([crypto.subtle.digest('SHA-256', enc.encode(a)), crypto.subtle.digest('SHA-256', enc.encode(b))]);
  const x = new Uint8Array(ha), y = new Uint8Array(hb);
  let diff = 0;
  for (let i = 0; i < x.length; i++) diff |= x[i] ^ y[i];
  return diff === 0;
}

/** Header Authorization của yêu cầu quản trị có đúng ADMIN_TOKEN không. ADMIN_TOKEN chưa đặt / rỗng → luôn sai. */
export async function adminAllowed(adminToken: string | undefined, authorization: string | null): Promise<boolean> {
  if (!adminToken) return false;
  const m = /^Bearer (.+)$/.exec(authorization ?? '');
  return m != null && (await sameSecret(m[1], adminToken));
}

/** ?since=<ms> của đường quản trị: số nguyên không âm; thiếu → 0; sai dạng → null. */
export function parseSince(raw: string | null): number | null {
  if (raw == null || raw === '') return 0;
  if (!/^\d{1,16}$/.test(raw)) return null;
  return Number(raw);
}
