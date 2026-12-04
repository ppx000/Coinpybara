// Thống kê máy chủ (Docs/KeHoach_ThongKe.md Đợt 6, 04/12/2026): ghi sự kiện vào Workers Analytics Engine — binding STATS, dataset
// `coinpybara_stats` (wrangler.jsonc). Đây là chỗ ghi DUY NHẤT. Mọi điểm theo MỘT khuôn cố định; trang quản trị (Đợt 7) hỏi lại bằng SQL
// theo đúng các cột này — đổi khuôn thì sửa cả câu hỏi ở trang quản trị:
//
//   index1   = tên sự kiện (StatEvent)
//   blob1    = tên sự kiện
//   blob2    = 'test' | 'real'                 nhãn THỬ (statClient: máy Editor / Windows, hoặc ID nằm trong danh sách Người thử)
//   blob3    = bản cấu hình đang áp            (Resolved.version của liveConfig — ms lúc lưu, '0' = gốc trong code, '' = không biết)
//   blob4    = bản app                         (header X-Coinpybara-Version, '' = không biết)
//   blob5    = nền tảng                        (header X-Coinpybara-Platform: Android / iOS / Editor / Windows…, '' = không biết)
//   blob6–8  = d1–d3                           chiều riêng từng sự kiện (STAT_EVENTS bên dưới)
//   blob9    = ngày tạo tài khoản              (yyyy-MM-dd giờ VN; '' = sự kiện không gắn với một tài khoản)
//   blob10   = ngày của sự kiện                (yyyy-MM-dd giờ VN — trang thống kê gom theo cột này, khỏi đổi múi giờ trong SQL)
//   double1–5 = n1–n5                          số riêng từng sự kiện (vắng = 0)
//
// Ghi không chờ: writeDataPoint không trả Promise. Lỗi ghi chỉ log, KHÔNG BAO GIỜ làm hỏng lệnh của người chơi. Chưa gắn binding
// (test, chạy thử không có STATS) thì bỏ qua im lặng.
import { vnDay } from './economy/clock';

/** Header app gửi kèm mọi yêu cầu (HTTP + WebSocket): nền tảng máy — ServerConfig.PlatformHeader bên Unity. */
export const PLATFORM_HEADER = 'X-Coinpybara-Platform';
/** Header worker gắn khi chuyển kết nối WebSocket xuống Durable Object (forward): '1' = người chơi này là số THỬ. */
export const H_TEST = 'X-Coinpybara-Test';
/** Nền tảng luôn tính là THỬ (quyết định 3): chạy trong Unity Editor hoặc bản Windows. */
export const TEST_PLATFORMS: readonly string[] = ['Editor', 'Windows'];
/** Khoá KV (binding CONFIG) giữ danh sách Người thử — trang quản trị ghi. Dạng: { ids: string[], savedAt: number }. */
export const TESTERS_KEY = 'testers';
/** Nhớ đệm danh sách Người thử mỗi isolate bấy lâu (như liveConfig). */
export const TESTERS_TTL_MS = 60_000;
/** Người thử tối đa. */
export const TESTERS_MAX = 200;

/**
 * Danh mục sự kiện. d = chiều (blob6–8), n = số (double1–5). Mỗi dòng là cam kết với câu hỏi SQL của trang quản trị.
 *
 * Người chơi mới
 *   acct_new    d1 provider ('guest' | 'Google' | 'Facebook' | 'Email' | 'Apple')                         cohort = hôm nay
 *   visit       n1 quyt · n2 ngoc · n3 số ngày từ lúc tạo tài khoản        (lần vào game ĐẦU TIÊN trong ngày VN)   cohort
 *                 Ghi ở GET /v1/state lần đầu mỗi ngày VN; riêng ngày tạo tài khoản ghi luôn ở init (n3 = 0) vì app không gọi GET /v1/state ngay sau init
 *                 — lần GET /v1/state đầu cùng ngày đó không ghi lại. Người vào game ngày D = số điểm visit ngày D (mỗi người tối đa một).
 * Tiền
 *   money       d1 'quyt' | 'ngoc' · d2 'in' | 'out' · d3 nguồn / chỗ tiêu · n1 số tiền (> 0)                    cohort
 *                 nguồn vào: match, tutorial, quest, chest, ach, daily, mail, gachaQuyt, gachaDup, topup
 *                 (mỗi lệnh một điểm cho MỖI loại tiền + chiều, theo chênh lệch ròng; 'match' chỉ khi ván làm đổi tiền — hiện chưa có ván nào cộng tiền)
 *                 chỗ tiêu: shop, gacha             (lệnh khác làm đổi tiền → d3 = tên lệnh)
 *   buy         d1 itemId · d2 tiền ('quyt') · n1 giá                                                           cohort
 *   topup       d1 packId · n1 Ngọc nhận · n2 1 = lần đầu ×2                                                    cohort
 * Rung Cây
 *   spin        d1 '1' | '10' (số lượt bấm) · n1 số lượt · n2 số lần bảo hiểm nổ · n3 trúng món giới hạn · n4 Ngọc tiêu   cohort
 * Nhiệm vụ / Thành tựu / Quà
 *   quest_done  d1 id nhiệm vụ Hằng ngày vừa xong (tính vào dailyCounted)                                       cohort
 *   ach_claim   d1 id thành tựu · d2 bậc (1, 2, 3…) · n1 Ngọc                                                   cohort
 *   daily_claim d1 ngày thứ mấy trong chuỗi Quà 7 ngày ('1'…'7') · n1 Quýt                                     cohort
 * Phễu người mới (MỘT lần mỗi tài khoản — State.statMarks)
 *   milestone   d1 'tut3' | 'tut10' | 'online1' | 'buy1' | 'link' · d2 provider (chỉ 'link')                   cohort
 * Hướng dẫn
 *   tut_start   d1 màn ('1'…'10')                                    (POST /v1/solo mode tutorial)
 *   tut_end     d1 màn · d2 'won' | 'lost' | 'quit'                                                             cohort
 *                 'quit' KHÔNG có điểm nào: Rời ván một người huỷ ván, không có kết quả báo PlayerDO — số bỏ cuộc = tut_start − tut_end. Xong mà không thắng
 *                 (kể cả không đủ điều kiện, không phải "thua màn 10") ghi 'lost'.
 *   tut_clear   d1 màn — lần ĐẦU qua màn này                                                                    cohort
 * Ván đấu (MatchDO lúc chốt ván)
 *   match       d1 kiểu ('quick' | 'room' | 'bots' | 'tutorial') · d2 số ghế · n1 người thật · n2 máy · n3 độ dài (giây) · n4 người rời giữa chừng
 *   card        (mỗi thẻ từng ra đấu giá MỘT điểm mỗi ván — số ván thẻ xuất hiện = số điểm card của thẻ; % người về nhất có mua = Σn5 / số điểm)
 *               d1 cardId · n1 số lần ra đấu giá · n2 số lần không ai mua (huỷ) · n3 tổng giá thắng · n4 số lần có người thắng
 *               · n5 1 = người về nhất có mua thẻ này                (ván quick / room / bots; KHÔNG tính ván Hướng dẫn)
 *   mm_wait     d1 'quick' | 'room' · d2 số ghế · n1 thời gian chờ (ms) · n2 số máy trong bàn          (MatchmakerDO, mỗi người thật)
 * Sức khoẻ kỹ thuật
 *   reconnect   d1 kiểu ván — nối lại vào ván đang chơi (không phải lần nối đầu)
 *   disconnect  d1 kiểu ván — mất kết nối giữa ván (chưa Rời ván, ván chưa xong)
 *   error       d1 đường gọi đã chuẩn hoá (/v1/cmd/:op, /v1/matches/:id…) · d2 mã ('500', 'throw')
 */
export const STAT_EVENTS = [
  'acct_new', 'visit', 'money', 'buy', 'topup', 'spin', 'quest_done', 'ach_claim', 'daily_claim', 'milestone',
  'tut_start', 'tut_end', 'tut_clear', 'match', 'card', 'mm_wait', 'reconnect', 'disconnect', 'error',
] as const;
export type StatEvent = (typeof STAT_EVENTS)[number];

/** Mốc phễu người mới (milestone d1). */
export const MILESTONES = ['tut3', 'tut10', 'online1', 'buy1', 'link'] as const;
export type Milestone = (typeof MILESTONES)[number];

/** Máy gửi yêu cầu: nhãn THỬ + nền tảng + bản app. */
export interface StatClient { test: boolean; platform: string; app: string }
export const UNKNOWN_CLIENT: StatClient = { test: false, platform: '', app: '' };

/** Một điểm trước khi trải ra khuôn. */
export interface StatPoint {
  event: StatEvent;
  /** d1–d3 (thiếu = ''). */
  d?: readonly string[];
  /** n1–n5 (thiếu = 0). */
  n?: readonly number[];
  /** Lúc tạo tài khoản (ms) — ghi ra ngày VN ở blob9. Vắng = sự kiện không gắn tài khoản. */
  createdAt?: number;
}

/** Bối cảnh chung của một lần ghi: máy + bản cấu hình. */
export interface StatContext {
  client: StatClient;
  /** Resolved.version của cấu hình đang áp (liveState); null = không biết. */
  configVersion: number | null;
}

/** Điểm Analytics Engine đã trải ra khuôn. */
export interface StatDataPoint { indexes: string[]; blobs: string[]; doubles: number[] }

/** Phần tối thiểu của AnalyticsEngineDataset (khớp sẵn); test dùng mảng giả. */
export interface StatSink { writeDataPoint(p: StatDataPoint): void }

const D_COUNT = 3;
const N_COUNT = 5;
/** Giới hạn độ dài một chiều (blob) — id thẻ / món / đường gọi đều ngắn; cắt cho chắc. */
const BLOB_MAX = 64;

const clip = (s: string): string => (s.length > BLOB_MAX ? s.slice(0, BLOB_MAX) : s);
const finite = (v: number): number => (Number.isFinite(v) ? v : 0);

/** Trải một điểm ra đúng khuôn ở đầu file. Hàm thuần. */
export function toDataPoint(ctx: StatContext, p: StatPoint, now: number): StatDataPoint {
  const d = Array.from({ length: D_COUNT }, (_, i) => clip(String(p.d?.[i] ?? '')));
  const n = Array.from({ length: N_COUNT }, (_, i) => finite(Number(p.n?.[i] ?? 0)));
  return {
    indexes: [p.event],
    blobs: [
      p.event,
      ctx.client.test ? 'test' : 'real',
      ctx.configVersion == null ? '' : String(ctx.configVersion),
      clip(ctx.client.app),
      clip(ctx.client.platform),
      ...d,
      p.createdAt == null ? '' : vnDay(p.createdAt),
      vnDay(now),
    ],
    doubles: n,
  };
}

/** Ghi một hoặc nhiều điểm, không chờ. Không có sink (chưa gắn binding) → bỏ qua. Lỗi → log, không ném. */
export function writeStats(sink: StatSink | undefined | null, ctx: StatContext, points: readonly StatPoint[], now: number): void {
  if (sink == null || points.length === 0) return;
  for (const p of points) {
    try {
      sink.writeDataPoint(toDataPoint(ctx, p, now));
    } catch (e) {
      console.error(`[Thống kê] Không ghi được ${p.event} — ${(e as Error)?.message ?? e}`);
    }
  }
}

// ------------------------------------------------------------------ nhãn THỬ

/**
 * ID hiển thị ở Cài đặt (1234-5678) suy từ UID Firebase — CÙNG công thức với FirebaseAccountService.PlayerId bên Unity (FNV-1a 32 bit trên
 * từng mã UTF-16, lấy 8 chữ số cuối). Đổi một bên thì đổi cả hai.
 */
export function playerDisplayId(uid: string): string {
  let h = 2166136261;
  for (let i = 0; i < uid.length; i++) h = Math.imul(h ^ uid.charCodeAt(i), 16777619) >>> 0;
  const n = h % 100000000;
  return `${String(Math.floor(n / 10000)).padStart(4, '0')}-${String(n % 10000).padStart(4, '0')}`;
}

/** Chuẩn hoá một dòng trong danh sách Người thử: '1234-5678' / '12345678' / ' 1234 5678 ' → '1234-5678'; còn lại (UID dán thẳng) giữ nguyên, bỏ khoảng trắng. */
export function normalizeTesterId(raw: string): string {
  const t = raw.trim();
  const digits = t.replace(/[\s-]/g, '');
  if (/^\d{8}$/.test(digits)) return `${digits.slice(0, 4)}-${digits.slice(4)}`;
  return t.replace(/\s/g, '');
}

/** Tài khoản `uid` có trong danh sách Người thử không (theo ID hiển thị hoặc UID). */
export function isTester(uid: string, testers: ReadonlySet<string>): boolean {
  return testers.size > 0 && (testers.has(uid) || testers.has(playerDisplayId(uid)));
}

/** Làm sạch giá trị header (nền tảng / bản app): chỉ giữ chữ, số và . _ -; tối đa 24 ký tự. */
export function cleanHeader(v: string | null | undefined): string {
  return (v ?? '').replace(/[^A-Za-z0-9._-]/g, '').slice(0, 24);
}

/** Nhãn máy của một yêu cầu đã kiểm vé. */
export function statClient(uid: string, platform: string | null | undefined, app: string | null | undefined, testers: ReadonlySet<string>): StatClient {
  const p = cleanHeader(platform);
  return { test: TEST_PLATFORMS.includes(p) || isTester(uid, testers), platform: p, app: cleanHeader(app) };
}

/** Đọc danh sách đã lưu trong KV (khoá TESTERS_KEY). Sai dạng / trống → rỗng. */
export function parseTesters(text: string | null): string[] {
  if (text == null || text === '') return [];
  try {
    const o = JSON.parse(text) as { ids?: unknown };
    if (!Array.isArray(o?.ids)) return [];
    return o.ids.filter((x): x is string => typeof x === 'string').map(normalizeTesterId).filter(x => x !== '').slice(0, TESTERS_MAX);
  } catch {
    return [];
  }
}

/** Phần KV cần để đọc danh sách Người thử (KVNamespace khớp sẵn). */
export interface TestersKv { get(key: string): Promise<string | null> }

let testersCache: { kv: TestersKv; at: number; ids: ReadonlySet<string> } | null = null;

/** Danh sách Người thử, đọc KV tối đa 1 lần / TESTERS_TTL_MS mỗi isolate. Không có KV / lỗi → rỗng (ghi log), không ném. */
export async function testerSet(kv: TestersKv | undefined, now: number): Promise<ReadonlySet<string>> {
  if (kv == null) return new Set();
  if (testersCache != null && testersCache.kv === kv && now - testersCache.at < TESTERS_TTL_MS) return testersCache.ids;
  try {
    const ids = new Set(parseTesters(await kv.get(TESTERS_KEY)));
    testersCache = { kv, at: now, ids };
    return ids;
  } catch (e) {
    console.error(`[Thống kê] Không đọc được danh sách Người thử — ${(e as Error)?.message ?? e}`);
    return testersCache?.ids ?? new Set();
  }
}

/** Trang quản trị vừa lưu danh sách: đưa vào nhớ đệm của isolate này ngay. Test cũng dùng để xoá nhớ đệm (null). */
export function primeTesters(kv: TestersKv | null, ids: readonly string[], now: number): void {
  testersCache = kv == null ? null : { kv, at: now, ids: new Set(ids) };
}

// ------------------------------------------------------------------ đường gọi (sự kiện error) + kiểu ván

/** Đường cố định của app / quản trị — giữ nguyên trong sự kiện `error` (d1). Đường khác → '/other'. */
const FIXED_ROUTES: ReadonlySet<string> = new Set([
  '/v1/health', '/v1/config', '/v1/me', '/v1/rooms/new', '/v1/solo', '/v1/mm', '/v1/mm/cancel', '/v1/chat', '/v1/session',
  '/v1/history', '/v1/state', '/v1/account/init', '/v1/account/linked', '/v1/account/delete', '/v1/account/email/start',
  '/v1/account/email/finish', '/v1/mail', '/v1/dev/reset', '/v1/name/check', '/v1/name/claim', '/v1/feedback', '/v1/admin/feedback',
]);

/**
 * Chuẩn hoá đường gọi cho sự kiện `error` (d1): bỏ mã phòng / mã ván / id người chơi / tên lệnh lạ để số đường gọi KHÔNG phình theo dữ liệu.
 * `isOp` = lệnh có trong COMMAND_OPS không (index.ts đưa isCommandOp vào — stats.ts không import commands.ts để khỏi vòng import qua state.ts).
 * Dấu / cuối bỏ trước khi gọi (index.ts đã bỏ); gọi với chuỗi còn dấu / cuối cũng được.
 */
export function statRoute(rawPath: string, isOp: (op: string) => boolean = () => false): string {
  const path = rawPath.replace(/\/+$/, '');
  if (path === '/admin' || path.startsWith('/admin/')) return '/admin';
  if (FIXED_ROUTES.has(path)) return path;
  if (/^\/v1\/rooms\/\d{6}$/.test(path)) return '/v1/rooms/:code';
  if (/^\/v1\/rooms\/\d{6}\/leave$/.test(path)) return '/v1/rooms/:code/leave';
  const m = /^\/v1\/matches\/m_[a-z0-9]{12}(\/resume|\/leave)?$/.exec(path);
  if (m) return `/v1/matches/:id${m[1] ?? ''}`;
  if (/^\/v1\/players\/[^/]+\/card$/.test(path)) return '/v1/players/:id/card';
  const c = /^\/v1\/cmd\/([^/]+)$/.exec(path);
  if (c) return isOp(c[1]) ? `/v1/cmd/${c[1]}` : '/v1/cmd/:op';
  return '/other';
}

/** Mỗi isolate ghi tối đa bấy nhiêu điểm `error` mỗi phút — máy chủ hỏng hàng loạt cũng không đốt hạn mức ghi (100.000 điểm / ngày). */
export const ERROR_POINTS_PER_MIN = 30;
let errorWindow = { start: 0, count: 0 };

/** Còn được ghi thêm một điểm `error` lúc `now` không (đếm theo phút, mỗi isolate). Test đặt lại bằng resetErrorBudget. */
export function allowErrorPoint(now: number): boolean {
  if (now - errorWindow.start >= 60_000) errorWindow = { start: now, count: 0 };
  if (errorWindow.count >= ERROR_POINTS_PER_MIN) return false;
  errorWindow.count++;
  return true;
}
export function resetErrorBudget(): void {
  errorWindow = { start: 0, count: 0 };
}

/** Kiểu ván cho sự kiện match / card / reconnect / disconnect (d1): Hướng dẫn, Chơi với máy, hoặc kiểu online ghi trên bản ghi ván (mặc định 'quick'). */
export type StatMode = 'quick' | 'room' | 'bots' | 'tutorial';
export function statMode(rec: { mode?: 'online' | 'solo'; tutorial?: number | null; kind?: 'quick' | 'room' }): StatMode {
  if (rec.mode === 'solo') return rec.tutorial != null ? 'tutorial' : 'bots';
  return rec.kind ?? 'quick';
}

/** Hai nhãn máy giống nhau không (để biết có cần ghi lại vào kho không). */
export function sameClient(a: StatClient | null | undefined, b: StatClient | null | undefined): boolean {
  return a != null && b != null && a.test === b.test && a.platform === b.platform && a.app === b.app;
}
