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
export type CommonS2C =
  | { t: 'pong'; c: number; s: number }
  /**
   * code: 'notFound' (ván không còn — kể cả ván một người đã bỏ / quá 1 giờ), 'notInMatch',
   * 'outdated' (ván tạo bằng phiên bản luật cũ, máy chủ vừa cập nhật — ván đã bị xoá, về màn hình chính).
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
  /** Đã bấm Rời ván: bot đánh thay tới hết, bị tính về chót. */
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
  /** Hạn chót chọn (5 s từ lúc mở pop-up). Hết giờ máy chủ chọn hộ người chưa chọn rồi lật. */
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
  left: boolean;
}

export interface MatchResult {
  /** Ghế thắng; -1 = ván dừng không có người thắng. */
  winner: number;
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
  /** Rời ván hẳn: không vào lại được, bị tính về chót. */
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

export interface RoomView {
  code: string;
  hostId: string;
  seatCount: number;
  players: OnlinePlayer[];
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
  /** Trả lời ngay khi kết nối vào phòng. Khác Ok thì máy chủ đóng kết nối. */
  | { t: 'joined'; result: JoinResult }
  | { t: 'room'; room: RoomView }
  | { t: 'chat'; line: ChatLine }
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
  /** Ghép nhanh một mình. */
  | { t: 'queue'; size: number }
  /** Nhóm từ Phòng chờ: vé do phòng tạo (tin goMatchmaking). */
  | { t: 'join'; ticketId: string }
  | { t: 'ready' }
  /** Huỷ chủ động — không tính vi phạm. Đi từ phòng thì cả phòng về lại phòng. */
  | { t: 'cancel' }
  /** Bị đẩy khỏi màn ghép ngoài ý muốn — rời hàng chờ VÀ tính một lần vi phạm. */
  | { t: 'abandon' };

export type MmS2C =
  | CommonS2C
  | { t: 'queued'; ticketId: string; tableSize: number; group: OnlinePlayer[] }
  | { t: 'seats'; seats: SeatsView }
  | { t: 'requeued' }
  | { t: 'expelled'; reason: ExpelReason; ban: Ban | null }
  | { t: 'cancelled' }
  | { t: 'banned'; ban: Ban }
  | { t: 'match'; matchId: string; players: OnlinePlayer[]; you: number };
