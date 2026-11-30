// Tin nhắn qua WebSocket giữa Unity và máy chủ (JSON, trường `t` = loại tin). Đợt 4 Unity làm theo đúng file này.
// Thời gian (deadline, serverTime…) là ms theo đồng hồ máy chủ; Unity tính độ lệch đồng hồ bằng ping/pong.
import { Command, MatchEvent, Pending } from '../rules';
import { Ban } from './bans';
import { MatchSnapshot, SnapshotPlayer } from './snapshot';
import { ExpelReason, JoinResult, OnlinePlayer, RoomClosedReason } from './types';

// ============================================================
//  CHUNG
// ============================================================

/**
 * Ping đo mạng: NÊN gửi chuỗi trần "ping" (không phải JSON) — Cloudflare tự trả "pong" mà không đánh thức Durable Object,
 * không tính lượt gọi. Máy khách tự đo thời gian khứ hồi. Tin { t: 'ping' } kiểu cũ vẫn được trả lời (kèm giờ máy chủ `s`,
 * dùng khi cần tính độ lệch đồng hồ — gửi thưa thôi, mỗi tin là một lượt gọi).
 */
export type CommonC2S = { t: 'ping'; c: number };

/**
 * Tin máy khách gửi lên lớn hơn bấy nhiêu byte (UTF-8) thì máy chủ bỏ luôn, không đọc — trước cả JSON.parse, ở mọi
 * Durable Object (lỗi 6.5: tin vài MB tốn hàng chục ms CPU chỉ để đọc). Bỏ im lặng như tin JSON hỏng.
 * Tin hợp lệ lớn nhất hiện nay chỉ vài trăm byte: chat (Unity cắt 120 ký tự, máy chủ giữ 100 / 200), lệnh 'cmd'
 * (~150 byte), join / queue / seats / pick / kick… dưới 100 byte. Thêm loại tin lớn hơn thì nâng số này.
 */
export const MAX_C2S_BYTES = 8 * 1024;

/** Tin quá MAX_C2S_BYTES. Chuỗi: số đơn vị UTF-16 ≤ số byte UTF-8 ≤ 3 × số đơn vị — chỉ đếm byte thật khi lưng chừng. */
export function c2sTooBig(data: string | ArrayBuffer): boolean {
  if (typeof data !== 'string') return data.byteLength > MAX_C2S_BYTES;
  if (data.length > MAX_C2S_BYTES) return true;
  if (data.length * 3 <= MAX_C2S_BYTES) return false;
  return new TextEncoder().encode(data).length > MAX_C2S_BYTES;
}

/**
 * Mã đóng kết nối khi một người gửi tin quá nhanh (lỗi 6.1, user chốt 30/11/2026): quá ~5 tin/giây kéo dài (cho dồn
 * ngắn tối đa 20 tin — rateLimit.MSG_BURST / MSG_PER_SEC), máy chủ đóng MỌI kết nối của người đó ở Durable Object đó
 * bằng mã này. Nối lại được ngay như rớt mạng (ván: bot làm hộ rồi trả lượt; phòng: giữ ghế; ghép bàn: giữ vé).
 * Chuỗi "ping" trần (Cloudflare tự trả lời) không tính.
 */
export const CLOSE_TOO_FAST = 4429;
export const CLOSE_TOO_FAST_REASON = 'too many messages (rate limit)';
export type CommonS2C =
  | { t: 'pong'; c: number; s: number }
  /**
   * code: 'notFound' (ván không còn — kể cả ván một người đã bỏ / quá 1 giờ), 'notInMatch',
   * 'outdated' (máy chủ vừa cập nhật: ván tạo ở bản deploy trước hoặc bằng phiên bản luật cũ, hoặc bản lưu không
   * phát lại được nữa (lỗi 6.4) — ván đã bị xoá, không tính kết quả, về màn hình chính; src/game/deploy.ts),
   * 'ticket' (ghép bàn: vé không còn).
   */
  | { t: 'error'; code: string; message: string };

// ============================================================
//  VÁN ĐẤU  /v1/matches/{id}
// ============================================================

export interface SeatView {
  seat: number;
  player: OnlinePlayer;
  /** Ghế của người thật (bot giấu kín / bot phòng = false). */
  human: boolean;
  /** Người thật đang kết nối. */
  online: boolean;
  /** Đã bấm Rời ván: bot đánh thay tới hết. Hạng vẫn tính như mọi người (MatchRank.left chỉ là cờ đánh dấu). */
  left: boolean;
}

/** Lõi đang chờ gì + ai quyết định + hạn chót. */
export interface TurnInfo {
  pending: Pending;
  /** 'human' = người ở ghế đó quyết định trước deadline; 'bot' = máy chủ quyết định hộ (bot / rớt mạng / đã rời). */
  by: 'human' | 'bot';
  /** Hạn chót (chỉ khi by = 'human'). Hết giờ máy chủ tự làm: Bỏ cuộc / tung / bỏ qua Chợ đen / chọn như bot. */
  deadline: number | null;
}

/**
 * Bốc thẻ chọn lượt đầu ván (HANDOFF_Coinpybara_BocTheChonLuot). Vị trí thẻ đếm từ 0 = trái nhất.
 * Số trên thẻ (numbers) chỉ có sau khi lật — trước đó máy khách chỉ biết ghế nào đã chọn thẻ nào.
 */
export interface DrawView {
  /** Số thẻ = số ghế; thẻ đánh số 1..cards. */
  cards: number;
  /** picks[ghế] = vị trí thẻ ghế đó đã chọn; null = chưa chọn. */
  picks: (number | null)[];
  /**
   * Hạn chót chọn (5 s từ lúc mở pop-up). Ván online: lúc gửi tin 'draw' + 1,5 s đệm cho máy vào sân mở pop-up
   * (pacing.DRAW_LEAD_MS) + 5 s. Hết giờ máy chủ chọn hộ người chưa chọn rồi lật.
   */
  deadline: number;
  /** Sau khi lật: numbers[vị trí] = số trên thẻ. */
  numbers: number[] | null;
  /** Sau khi lật: ghế bốc số 1 (đi đầu). */
  first: number | null;
  /** Sau khi lật: thứ tự lượt cả ván = từ ghế `first` theo vòng bàn. */
  order: number[] | null;
  /** Lúc lật; pop-up giữ 1 s rồi đóng ~0,55 s (pacing.DRAW_REVEAL_MS), xong mới phát sự kiện mở ván. */
  revealedAt: number | null;
}

/**
 * Ván một người: một lần bot quyết định. Bot quyết ngay nên sự kiện của bot tới dồn một cục — Unity dừng trước sự kiện
 * số `at` để diễn cảnh bot nghĩ / bảng mời tung / Chợ đen như ván trên máy, rồi mới phát tiếp.
 */
export interface BotAsk {
  /** Số thứ tự sự kiện đầu tiên do quyết định này sinh ra. */
  at: number;
  /** Chỗ lõi chờ lúc bot quyết. */
  pending: Pending;
  /** Lệnh bot đã gửi (vd Chợ đen: mua hay không). */
  cmd: Command;
}

export interface MatchRank {
  seat: number;
  rank: number;
  relics: number;
  coins: number;
  /** Ghế này đã bấm Rời ván — chỉ để đánh dấu, không đổi hạng. */
  left: boolean;
}

export interface MatchResult {
  /** Ghế thắng; -1 = ván dừng không có người thắng. */
  winner: number;
  /** Mỗi ghế một dòng, theo hạng 1..n — xếp y hệt bục thắng (VictoryPodiumView.Rank). */
  ranks: MatchRank[];
}

export type MatchC2S =
  | CommonC2S
  /** Đã load xong scene ván đấu (thanh Loading dừng ở 80% chờ tin 'draw'). Gửi lại khi vào lại cũng không sao. */
  | { t: 'loaded' }
  /** Chọn thẻ ở vị trí `slot` lúc bốc thẻ. Máy khách chờ 'drawPick' của chính mình mới nhô thẻ; trùng thì 'reject'. */
  | { t: 'pick'; slot: number }
  /**
   * Lệnh của lõi luật. `player` bị bỏ qua — máy chủ điền ghế của người gửi.
   * Ván một người (POST /v1/solo): không có hạn chót ở máy chủ — đồng hồ chạy ở Unity, hết giờ thì gửi lệnh có
   * `timeout: true` (Bỏ cuộc hết giờ). Bot quyết ngay nên mỗi tin 'ev' trả về đủ loạt sự kiện tới lượt kế của mình;
   * Unity tự chèn nhịp "bot đang nghĩ" khi phát. Ván online thì cờ timeout bị bỏ qua.
   */
  | { t: 'cmd'; cmd: Command }
  /** Rời ván hẳn: không vào lại được; bot đánh thay tới hết, hạng tính theo bảo vật / xu như mọi người. */
  | { t: 'leave' };

export type MatchS2C =
  | CommonS2C
  /**
   * Gửi ngay khi kết nối (cả lần vào lại): toàn bộ sự kiện từ đầu ván để Unity tua tới chỗ hiện tại.
   * draw = null: đang chờ mọi người load xong. draw chưa lật: đang bốc thẻ (vào lại còn giờ thì mở lại pop-up).
   * events rỗng cho tới lúc lật thẻ.
   * snapshot: "ảnh chụp hiện trạng" (xu, bảo vật, tù, vòng, lượt, chồng bài, đấu giá) tính tới hết events — máy vừa mở lại
   * game (bàn trống) bày bàn theo ảnh chụp rồi chơi tiếp, KHÔNG phát lại events; máy đang có bàn (rớt mạng ngắn) thì phát
   * nốt events từ chỗ đã phát. null khi chưa có lõi luật (chưa lật thẻ).
   * start: xu / bảo vật / trạng thái lúc mở ván (trước sự kiện số 0) — ván một người không vào lại sau khi tắt game nên
   * luôn bày bàn theo start rồi phát events từ đầu. asks: mọi lần bot quyết định (chỉ ván một người, xem BotAsk).
   */
  | { t: 'state'; matchId: string; you: number; seats: SeatView[]; draw: DrawView | null; events: MatchEvent[]; snapshot: MatchSnapshot | null; start: SnapshotPlayer[] | null; asks: BotAsk[]; turn: TurnInfo | null; result: MatchResult | null; serverTime: number }
  /** Mở pop-up bốc thẻ: mọi người thật đã load xong, hoặc chờ quá 60 s. Thanh Loading chạy nốt 80% → 100%. */
  | { t: 'draw'; draw: DrawView; serverTime: number }
  /** Ghế `seat` vừa chọn thẻ ở vị trí `slot` (chưa lộ số). */
  | { t: 'drawPick'; seat: number; slot: number }
  /** Lật tất cả thẻ. Ngay sau là tin 'ev' from 0 với các sự kiện mở ván. */
  | { t: 'drawReveal'; draw: DrawView; serverTime: number }
  /** Sự kiện mới, `from` = số thứ tự của sự kiện đầu tiên trong mảng (đếm từ 0 lúc mở ván). */
  | { t: 'ev'; from: number; events: MatchEvent[]; asks?: BotAsk[]; turn: TurnInfo | null; serverTime: number }
  | { t: 'presence'; seat: number; online: boolean; left: boolean }
  | { t: 'over'; result: MatchResult }
  /** Lệnh bị từ chối (sai lượt, sai mức giá…) — câu báo y như lõi luật. */
  | { t: 'reject'; error: string };

// ============================================================
//  PHÒNG CHỜ  /v1/rooms/{mã}
// ============================================================

/** Một người trong Phòng chờ. */
export interface RoomPlayer extends OnlinePlayer {
  /**
   * Người thật đang kết nối phòng (bot luôn true). Rớt mạng thì vẫn giữ ghế tới khi phòng tự đóng (user chốt 30/11/2026);
   * khách rớt mạng bị bỏ Sẵn sàng nên chủ phòng chưa XUẤT PHÁT được. Máy cũ bỏ qua trường này; tin thiếu trường thì coi là true.
   */
  online: boolean;
}

export interface RoomView {
  code: string;
  /**
   * Chủ phòng. Chủ phòng rớt mạng quá 60 s (room.HOST_AWAY_MS) mà còn người thật khác đang kết nối thì vương miện sang
   * người đó: không có tin riêng — tin 'room' mang hostId mới, kèm một dòng chat hệ thống. Chủ cũ quay lại vẫn đúng ghế,
   * thành người thường.
   */
  hostId: string;
  seatCount: number;
  players: RoomPlayer[];
}

export interface ChatLine {
  whoId: string | null;
  who: string | null;
  text: string;
  system: boolean;
}

export type RoomC2S =
  | CommonC2S
  | { t: 'seats'; count: number }
  | { t: 'addBot' }
  | { t: 'removeBot'; id: string }
  | { t: 'kick'; id: string }
  | { t: 'ready'; ready: boolean }
  | { t: 'chat'; text: string }
  /** Chủ phòng bấm XUẤT PHÁT. */
  | { t: 'start' }
  | { t: 'leave' };

export type RoomS2C =
  | CommonS2C
  /**
   * Trả lời ngay khi kết nối vào phòng. Khác Ok thì máy chủ đóng kết nối. Người đã có ghế (kể cả đang rớt mạng) nối lại
   * bằng mã thì luôn Ok, nhận lại đúng ghế; cả phòng nhận tin 'room' mới (online = true).
   */
  | { t: 'joined'; result: JoinResult }
  | { t: 'room'; room: RoomView }
  | { t: 'chat'; line: ChatLine }
  /**
   * Phòng đóng. 'Timeout' = quá 10 phút chưa xuất phát; 'Kicked' = bị chủ phòng mời ra; 'Update' = máy chủ vừa cập nhật
   * (mỗi lần deploy xoá mọi phòng — src/game/deploy.ts). Máy cũ đọc 'Update' không ra thì hiểu như Timeout.
   */
  | { t: 'closed'; reason: RoomClosedReason }
  /** Còn ghế trống: cả phòng sang màn ghép bàn — mở /v1/mm và gửi { t: 'join', ticketId }. */
  | { t: 'goMatchmaking'; ticketId: string; tableSize: number }
  /** Đủ ghế: vào ván luôn — mở /v1/matches/{matchId}. */
  | { t: 'goMatch'; matchId: string; players: OnlinePlayer[]; you: number }
  /** Về lại phòng sau khi huỷ ghép / ghép không thành. */
  | { t: 'back' };

// ============================================================
//  GHÉP BÀN  /v1/mm
// ============================================================

export interface SeatsView {
  tableSize: number;
  /** Ghế còn trống = null. Thứ tự: nhóm vào trước ngồi trước. */
  seats: (OnlinePlayer | null)[];
  phase: 'search' | 'confirm';
  /** Lần ghép thứ mấy (≥ 2 = đang ghép lại vì có người chưa sẵn sàng). */
  round: number;
  searchStartedAt: number;
  confirmDeadline: number | null;
  serverTime: number;
}

export type MmC2S =
  | CommonC2S
  /**
   * Ghép nhanh một mình. Vé cũ của mình còn ở bàn đang XÁC NHẬN (kể cả vé nhóm từ phòng): KHÔNG tạo vé mới mà đưa về
   * đúng màn xác nhận đó — 'queued' mang ticketId CŨ (cỡ bàn, nhóm của vé cũ) rồi 'seats' (phase 'confirm', hạn chót còn
   * lại, SẴN SÀNG đã bấm); bấm kịp thì vào ván, không bấm thì hết giờ bị khoá như thường (user chốt 30/11/2026).
   * Vé cũ đang tìm: vé một mình thì bỏ vé cũ; vé nhóm thì cả nhóm bị huỷ ('cancelled' kèm by = mình, phòng mở lại).
   */
  | { t: 'queue'; size: number }
  /**
   * Vào màn ghép bằng vé có sẵn: nhóm từ Phòng chờ (vé trong tin goMatchmaking), hoặc nối lại sau khi rớt mạng bằng vé
   * cũ (cả vé Ghép nhanh, cả lúc đang TÌM lẫn lúc XÁC NHẬN). Rớt mạng KHÔNG làm mất vé (user chốt 30/11/2026): vé vẫn
   * tìm và vẫn được xếp bàn; tới lượt xác nhận mà chưa về bấm SẴN SÀNG thì xử như hết giờ (bị khoá, bạn cùng nhóm
   * MateNotReady). Vé còn: 'queued' + 'seats'. Vé đã xong trong 10 phút (matchmaker.RESULT_KEEP_MS): gửi lại
   * ĐÚNG tin kết quả đã gửi lúc trước — 'match' (bàn đủ người, mở ván) hoặc 'expelled' (hết giờ / bị loại, kèm ban).
   * Không có gì: { t: 'error', code: 'ticket' }.
   */
  | { t: 'join'; ticketId: string }
  | { t: 'ready' }
  /**
   * Huỷ chủ động — không tính vi phạm. Đi từ phòng thì cả nhóm bị huỷ: mọi người nhận 'cancelled' (by = người bấm),
   * phòng mở lại (tin 'back' bên Phòng chờ).
   */
  | { t: 'cancel' }
  /** Bị đẩy khỏi màn ghép ngoài ý muốn — rời hàng chờ VÀ tính một lần vi phạm. */
  | { t: 'abandon' };

/**
 * Vì sao vé bị huỷ (tin 'cancelled'). Không có = có người bấm HUỶ GHÉP (hoặc Ghép nhanh riêng khi vé nhóm đang tìm).
 * 'left' = người `by` rời Phòng chờ lúc cả phòng đã XUẤT PHÁT; 'offline' = người `by` mất kết nối quá 10 phút mà vé vẫn
 * đang tìm (matchmaker.OFFLINE_DROP_MS); 'update' = máy chủ vừa cập nhật (deploy), mọi vé bị xoá.
 */
export type CancelReason = 'left' | 'offline' | 'update';

export type MmS2C =
  | CommonS2C
  | { t: 'queued'; ticketId: string; tableSize: number; group: OnlinePlayer[] }
  | { t: 'seats'; seats: SeatsView }
  | { t: 'requeued' }
  | { t: 'expelled'; reason: ExpelReason; ban: Ban | null }
  /**
   * Vé bị huỷ, không ai bị khoá. Vé nhóm từ phòng: cả nhóm nhận, phòng mở lại (trừ reason 'update': phòng cũng đã bị
   * xoá). by = uid người huỷ / rời / mất kết nối (để hiện tên; trùng uid của mình = chính mình bấm). Hai trường đều tuỳ
   * chọn — máy cũ bỏ qua.
   */
  | { t: 'cancelled'; by?: string; reason?: CancelReason }
  | { t: 'banned'; ban: Ban }
  | { t: 'match'; matchId: string; players: OnlinePlayer[]; you: number };
