// Kiểu dữ liệu online dùng chung — khớp Assets/Scripts/Online/OnlineTypes.cs (phía Unity).
import { filterChat, replaceControls, stripInvisible } from './chatFilter';
import type { StatClient } from './stats';

/** Một người trong phòng / bàn ghép / ván online. Bot giấu kín của Ghép nhanh: tên người, isBot = false. */
export interface OnlinePlayer {
  id: string;
  name: string;
  characterId: string;
  /** true chỉ cho bot chủ phòng thêm ở Phòng chờ (tên kiểu "Bé Ong (máy)"). */
  isBot: boolean;
  ready: boolean;
}

/** Người chơi thật đã đăng nhập (Worker kiểm vé Firebase xong mới tới đây). */
export interface Identity {
  uid: string;
  name: string;
  characterId: string;
  /**
   * Thống kê (src/game/stats.ts): nhãn THỬ + nền tảng + bản app của máy này. Worker gắn khi chuyển WebSocket xuống Durable Object (header
   * H_TEST + header của app); identityFrom đọc lại, accept cất vào socket. Vắng (socket nhận trước 04/12, test dựng tay) = không biết.
   */
  stat?: StatClient;
}

/** Ghế trong một ván online. uid = null là bot (bot giấu kín hoặc bot của phòng). */
export interface SeatInfo {
  seat: number;
  uid: string | null;
  player: OnlinePlayer;
}

export type JoinResult = 'Ok' | 'NotFound' | 'Full' | 'Started' | 'Kicked';
/** 'Update' = máy chủ vừa cập nhật (deploy), phòng bị xoá (src/game/deploy.ts). Máy cũ không biết giá trị này. */
export type RoomClosedReason = 'Timeout' | 'Kicked' | 'Update';
export type ExpelReason = 'SelfNotReady' | 'MateNotReady';

export const MIN_SEATS = 2;
export const MAX_SEATS = 4;

/** Hàm ngẫu nhiên [0, 1) — Math.random ở máy chủ thật, máy có hạt giống trong test. */
export type Rand = () => number;

export function randInt(rand: Rand, min: number, maxExclusive: number): number {
  return min + Math.floor(rand() * (maxExclusive - min));
}

export function newId(rand: Rand, prefix: string): string {
  let s = prefix;
  for (let i = 0; i < 12; i++) s += 'abcdefghijklmnopqrstuvwxyz0123456789'[randInt(rand, 0, 36)];
  return s;
}

/** Tên dài nhất (ký tự thật — emoji tính 1). */
export const NAME_MAX = 24;

/**
 * Tên người chơi gửi lên (?name=… — mọi chỗ tên đi tới người khác đều qua đây: chat Thế giới, Phòng chờ, bàn ghép, ván):
 * bỏ ký tự điều khiển, ký tự vô hình và dấu < > (chặn thẻ định dạng của TextMeshPro như <size=900>), cắt khoảng trắng,
 * trống thì "Capybara", tối đa NAME_MAX ký tự, rồi lọc từ cấm như chat (lỗi 6.2, user chốt 30/11/2026: từ cấm thành ***).
 * Unity chặn từ lúc đặt tên; máy chủ vẫn lọc để chặn app cũ / app bị sửa. Chạy hai lần vẫn ra đúng kết quả lần đầu
 * (Worker lọc, Durable Object lọc lại).
 */
export function cleanName(name: unknown): string {
  const s = typeof name === 'string' ? replaceControls(stripInvisible(name), '').replace(/[<>]/g, '').normalize('NFC').trim() : '';
  const cut = Array.from(s).slice(0, NAME_MAX).join('').trim();
  return cut.length === 0 ? 'Capybara' : filterChat(cut);
}

/** Mã nhân vật gửi lên: chỉ chữ, số, gạch dưới; sai thì nhân vật mặc định. */
export function cleanCharacter(id: unknown): string {
  return typeof id === 'string' && /^[A-Za-z0-9_]{1,40}$/.test(id) ? id : 'char_capy_ca';
}
