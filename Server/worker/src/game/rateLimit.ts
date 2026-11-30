// Chốt chặn tốc độ (lỗi 6.1, user chốt 30/11/2026). Đếm TRONG BỘ NHỚ của Durable Object — không ghi gì (gói Free tính
// theo dòng ghi). Durable Object ngủ đông / bị gỡ khỏi bộ nhớ thì quên, coi như xô đầy lại: chỉ xảy ra khi đã im lặng
// đủ lâu, nên kẻ gửi dồn dập không lợi gì. TypeScript thuần — test bằng đồng hồ giả.

// ============================================================
//  TIN WEBSOCKET: xô token theo uid
// ============================================================

/**
 * Dồn ngắn tối đa bấy nhiêu tin liền (xô đầy). Người chơi thật bấm nhanh nhất vài tin / giây, tin tự gửi (loaded, join,
 * leave lúc nối lại) chỉ 1–2 tin — còn xa mới hết xô.
 */
export const MSG_BURST = 20;
/**
 * Nạp lại bấy nhiêu tin mỗi giây = tốc độ gửi kéo dài tối đa. Người chơi thật: ping JSON kiểu cũ 1 tin / 4 s (ping
 * trần "ping" do Cloudflare tự trả lời, không tới đây), chat Thế giới 1 tin / 3 s, lệnh trong ván theo nhịp hoạt ảnh
 * (dưới 1 tin / giây).
 */
export const MSG_PER_SEC = 5;
/** Dọn các xô đã đầy lại (người đó im ≥ 4 s) khi Map có hơn bấy nhiêu khoá — Durable Object chung (Ghép bàn, chat Thế giới) không phình. */
const PRUNE_ABOVE = 64;
/** ...và không dọn dày hơn mỗi bấy lâu (dọn là duyệt cả Map). */
const PRUNE_EVERY_MS = 10_000;

interface Bucket {
  tokens: number;
  at: number;
}

/** Xô token: mỗi khoá (uid) tối đa `burst` tin dồn, nạp lại `perSec` tin mỗi giây. Mỗi tin lấy một token. */
export class RateLimiter {
  private readonly buckets = new Map<string, Bucket>();
  private prunedAt = 0;

  constructor(readonly burst = MSG_BURST, readonly perSec = MSG_PER_SEC) {}

  /** Lấy một token cho `key` lúc `now`. false = hết token: gửi quá nhanh (không trừ thêm, không âm). */
  take(key: string, now: number): boolean {
    this.maybePrune(now);
    const b = this.buckets.get(key);
    if (b == null) {
      this.buckets.set(key, { tokens: this.burst - 1, at: now });
      return true;
    }
    b.tokens = this.level(b, now);
    b.at = Math.max(b.at, now);
    if (b.tokens < 1) return false;
    b.tokens -= 1;
    return true;
  }

  /** Số khoá đang nhớ (cho test). */
  get size(): number {
    return this.buckets.size;
  }

  /** Bỏ các xô đã đầy lại: người đó im đủ lâu thì nhớ cũng như không. */
  prune(now: number): void {
    for (const [k, b] of this.buckets) if (this.level(b, now) >= this.burst) this.buckets.delete(k);
    this.prunedAt = now;
  }

  private maybePrune(now: number): void {
    if (this.buckets.size > PRUNE_ABOVE && now - this.prunedAt >= PRUNE_EVERY_MS) this.prune(now);
  }

  private level(b: Bucket, now: number): number {
    return Math.min(this.burst, b.tokens + (Math.max(0, now - b.at) * this.perSec) / 1000);
  }
}

// ============================================================
//  MỞ VÁN MỘT NGƯỜI / PHÒNG: cửa sổ trượt theo uid (đếm ở PlayerDO)
// ============================================================

/** Mỗi tài khoản mở tối đa bấy nhiêu ván một người (POST /v1/solo) — và riêng bấy nhiêu phòng — trong OPEN_WINDOW_MS. */
export const OPEN_LIMIT = 10;
/**
 * Cửa sổ đếm. Người chơi thật: một ván Chơi với máy / màn Hướng dẫn mất vài phút (kể cả màn Loading), Lập đội vài lần
 * một buổi — phải mở trên 10 ván trong 10 phút (trung bình dưới 1 phút / ván, kể cả Thử lại) mới chạm.
 */
export const OPEN_WINDOW_MS = 10 * 60_000;

export type OpenKind = 'solo' | 'room';

export interface OpenCheck {
  ok: boolean;
  /** Bị từ chối: còn bao lâu nữa mới mở được (ms). Được thì 0. */
  retryAfterMs: number;
}

/** Đếm số lần mở trong cửa sổ trượt: nhớ lúc mở của tối đa `limit` lần gần nhất. */
export class OpenLimiter {
  private readonly times: number[] = [];

  constructor(readonly limit = OPEN_LIMIT, readonly windowMs = OPEN_WINDOW_MS) {}

  /** Xin mở một lần lúc `now`: còn suất thì ghi nhận và cho; hết thì từ chối (không ghi nhận). */
  allow(now: number): OpenCheck {
    while (this.times.length > 0 && now - this.times[0] >= this.windowMs) this.times.shift();
    if (this.times.length >= this.limit) return { ok: false, retryAfterMs: Math.max(1, this.times[0] + this.windowMs - now) };
    this.times.push(now);
    return { ok: true, retryAfterMs: 0 };
  }
}
