// Hỏi Workers Analytics Engine (SQL API) cho mục Thống kê của trang quản trị — Docs/KeHoach_ThongKe.md Đợt 7.
// Khuôn cột lấy từ src/game/stats.ts (đầu file): blob1 sự kiện · blob2 'test'|'real' · blob3 bản cấu hình · blob4 bản app · blob5 nền tảng ·
// blob6–8 d1–d3 · blob9 ngày tạo tài khoản (nhóm) · blob10 ngày của sự kiện · double1–5 n1–n5. Đổi khuôn bên đó thì sửa cả ở đây.
//
// Chỉ có HAI thứ đi vào câu SQL: số ngày đã kiểm (7 | 30) và công tắc THỬ — mọi chữ còn lại là hằng. Mẫu của Analytics Engine: có thể thưa bớt
// điểm khi dữ liệu nhiều, nên đếm = SUM(_sample_interval), tổng = SUM(_sample_interval * doubleN).
//
// Gói Free: 10.000 lần hỏi / ngày. Một báo cáo = 7 câu; kết quả nhớ STATS_CACHE_MS mỗi (số ngày, THỬ) trong isolate này.
import { StatsRows, buildReport, daysList, StatsReport } from './statsReport';

export const STATS_DATASET = 'coinpybara_stats';
/** Báo cáo xong nhớ bấy lâu (ms) — mở trang nhiều lần không tốn lượt hỏi. */
export const STATS_CACHE_MS = 10 * 60_000;
/** Số ngày giữ dữ liệu của Analytics Engine (≈ 3 tháng) — "số người đã qua màn n" hỏi cả khoảng này. */
export const STATS_RETENTION_DAYS = 90;

const SQL_ENDPOINT = 'https://api.cloudflare.com/client/v4/accounts';

/** Hai tham số của GET /admin/api/stats: days = 7 | 30, test = 0 | 1. Sai / thiếu → null (400). */
export function parseStatsParams(q: URLSearchParams): { days: 7 | 30; test: boolean } | null {
  const d = q.get('days');
  const t = q.get('test');
  if (d !== '7' && d !== '30') return null;
  if (t !== '0' && t !== '1') return null;
  return { days: d === '7' ? 7 : 30, test: t === '1' };
}

export interface StatsQueries { daily: string; totals: string; cards: string; funnel: string; wait: string; visits: string; tutClear: string }

/** Cột đếm / tổng có trọng số mẫu: c = số điểm, n1…n5 = tổng double1…double5. */
const SUMS = 'SUM(_sample_interval) AS c, SUM(_sample_interval * double1) AS n1, SUM(_sample_interval * double2) AS n2, SUM(_sample_interval * double3) AS n3, SUM(_sample_interval * double4) AS n4, SUM(_sample_interval * double5) AS n5';

const list = (events: readonly string[]): string => events.map(e => `'${e}'`).join(', ');

/** Mọi câu hỏi của một báo cáo. `days` phải là 7 hoặc 30 (không thì ném). `includeTest` = có tính điểm THỬ không. */
export function buildQueries(days: number, includeTest: boolean): StatsQueries {
  if (days !== 7 && days !== 30) throw new Error('days phải là 7 hoặc 30');
  // Cửa sổ thời gian dư một ngày: ngày VN bắt đầu sớm hơn ngày UTC 7 giờ; statsReport lọc lại theo blob10.
  const win = `timestamp > NOW() - INTERVAL '${days + 1}' DAY`;
  const real = includeTest ? '' : " AND blob2 = 'real'";
  const where = (extra: string, window = win): string => `WHERE ${window}${real} AND ${extra}`;
  const from = `FROM ${STATS_DATASET}`;
  return {
    // 1) Theo ngày: sự kiện có biểu đồ theo ngày. Nhóm theo (sự kiện, ngày, d1, d2, d3).
    daily: `SELECT blob1 AS ev, blob10 AS dy, blob6 AS d1, blob7 AS d2, blob8 AS d3, ${SUMS} ${from} ` +
      where(`blob1 IN (${list(['acct_new', 'visit', 'money', 'match', 'spin', 'reconnect', 'disconnect', 'error'])})`) +
      ' GROUP BY ev, dy, d1, d2, d3',
    // 2) Tổng cả khoảng (không chia ngày): mua món, gói Nạp, nhiệm vụ, thành tựu, quà 7 ngày, Hướng dẫn vào / kết quả.
    totals: `SELECT blob1 AS ev, blob6 AS d1, blob7 AS d2, ${SUMS} ${from} ` +
      where(`blob1 IN (${list(['buy', 'topup', 'quest_done', 'ach_claim', 'daily_claim', 'tut_start', 'tut_end'])})`) +
      ' GROUP BY ev, d1, d2',
    // 3) Thẻ bài: mỗi điểm card = một thẻ trong một ván → đếm điểm = số ván thẻ xuất hiện.
    cards: `SELECT blob6 AS d1, ${SUMS} ${from} ` + where("blob1 = 'card'") + ' GROUP BY d1',
    // 4) Phễu người mới: nhóm theo ngày tạo tài khoản (blob9).
    funnel: `SELECT blob1 AS ev, blob9 AS cohort, blob6 AS d1, ${SUMS} ${from} ` +
      where("blob1 IN ('acct_new', 'milestone') AND blob9 != ''") + ' GROUP BY ev, cohort, d1',
    // 5) Chờ ghép bàn theo ngày: trung bình (từ tổng) + mức 90%; số người bị ghép thêm máy.
    wait: `SELECT blob10 AS dy, ${SUMS}, quantileExactWeighted(0.9)(double1, _sample_interval) AS p90, sumIf(_sample_interval, double2 > 0) AS withBots ${from} ` +
      where("blob1 = 'mm_wait'") + ' GROUP BY dy',
    // 6) Người vào game mỗi ngày theo bản app.
    visits: `SELECT blob10 AS dy, blob4 AS app, SUM(_sample_interval) AS c ${from} ` + where("blob1 = 'visit'") + ' GROUP BY dy, app',
    // 7) Người đã qua từng màn Hướng dẫn: tut_clear ghi MỘT lần mỗi người mỗi màn → hỏi cả khoảng giữ dữ liệu.
    tutClear: `SELECT blob6 AS d1, SUM(_sample_interval) AS c ${from} ` +
      where("blob1 = 'tut_clear'", `timestamp > NOW() - INTERVAL '${STATS_RETENTION_DAYS}' DAY`) + ' GROUP BY d1',
  };
}

// ------------------------------------------------------------------ gọi SQL API

export class StatsQueryError extends Error {}

type Row = Record<string, unknown>;
export type FetchFn = (input: string, init: RequestInit) => Promise<Response>;

/** Gửi một câu SQL, trả các dòng. Lỗi mạng / mã khác 200 / thân không đọc được → StatsQueryError. */
export async function runSql(accountId: string, token: string, sql: string, fetchFn: FetchFn): Promise<Row[]> {
  let res: Response;
  try {
    res = await fetchFn(`${SQL_ENDPOINT}/${accountId}/analytics_engine/sql`, {
      method: 'POST',
      headers: { Authorization: `Bearer ${token}` },
      body: sql,
    });
  } catch (e) {
    throw new StatsQueryError(`không nối được Cloudflare: ${(e as Error)?.message ?? e}`);
  }
  const text = await res.text();
  if (!res.ok) throw new StatsQueryError(`Cloudflare trả ${res.status}: ${text.slice(0, 300)}`);
  try {
    const body = JSON.parse(text) as { data?: unknown };
    if (!Array.isArray(body.data)) throw new Error('thiếu data');
    return body.data as Row[];
  } catch (e) {
    throw new StatsQueryError(`trả lời không đọc được: ${(e as Error)?.message ?? e}`);
  }
}

// ------------------------------------------------------------------ báo cáo + nhớ 10 phút

export interface StatsDeps {
  token: string | undefined;
  accountId: string | undefined;
  /** Các ngày VN (trong danh sách ngày của báo cáo) có lưu cấu hình — adminApi đọc từ lịch sử cấu hình ở KV. */
  changes: (days: readonly string[]) => Promise<string[]>;
  now: number;
  fetch?: FetchFn;
}

const cache = new Map<string, { at: number; report: Promise<StatsReport> }>();
/** Test xoá nhớ đệm. */
export function resetStatsCache(): void {
  cache.clear();
}

/** Đã đặt đủ khoá API + mã tài khoản chưa (chưa → trang báo "chưa cài"). */
export function statsConfigured(d: Pick<StatsDeps, 'token' | 'accountId'>): boolean {
  return !!d.token && !!d.accountId;
}

/**
 * Báo cáo thống kê cho (days, test). Nhớ STATS_CACHE_MS mỗi (days, test) trong isolate; lỗi thì không nhớ.
 * Gọi khi đã statsConfigured.
 */
export function loadStats(days: 7 | 30, test: boolean, d: StatsDeps): Promise<StatsReport> {
  const key = `${days}:${test ? 1 : 0}`;
  const hit = cache.get(key);
  if (hit != null && d.now - hit.at < STATS_CACHE_MS) return hit.report;
  const report = compute(days, test, d);
  cache.set(key, { at: d.now, report });
  report.catch(() => { if (cache.get(key)?.report === report) cache.delete(key); });
  return report;
}

async function compute(days: 7 | 30, test: boolean, d: StatsDeps): Promise<StatsReport> {
  const fetchFn: FetchFn = d.fetch ?? ((input, init) => fetch(input, init));
  const q = buildQueries(days, test);
  const run = (sql: string): Promise<Row[]> => runSql(d.accountId!, d.token!, sql, fetchFn);
  const [daily, totals, cards, funnel, wait, visits, tutClear] = await Promise.all([
    run(q.daily), run(q.totals), run(q.cards), run(q.funnel), run(q.wait), run(q.visits), run(q.tutClear),
  ]);
  const dayList = daysList(d.now, days);
  const changes = await d.changes(dayList);
  const rows: StatsRows = { daily, totals, cards, funnel, wait, visits, tutClear };
  return buildReport({ rows, days: dayList, changes, now: d.now, test });
}
