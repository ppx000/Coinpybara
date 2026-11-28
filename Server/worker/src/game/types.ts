// Kiểu dữ liệu online dùng chung — khớp Assets/Scripts/Online/OnlineTypes.cs (bản giả phía Unity).

/** Một người trong phòng / bàn ghép / ván online. Bot giấu kín của Ghép nhanh: tên người, isBot = false. */
export interface OnlinePlayer {
  id: string;
  name: string;
  characterId: string;
  /** true chỉ cho bot chủ phòng thêm ở Phòng chờ (tên kiểu "Bé Ong (bot)"). */
  isBot: boolean;
  ready: boolean;
}

/** Người chơi thật đã đăng nhập (Worker kiểm vé Firebase xong mới tới đây). */
export interface Identity {
  uid: string;
  name: string;
  characterId: string;
}

/** Ghế trong một ván online. uid = null là bot (bot giấu kín hoặc bot của phòng). */
export interface SeatInfo {
  seat: number;
  uid: string | null;
  player: OnlinePlayer;
}

export type JoinResult = 'Ok' | 'NotFound' | 'Full' | 'Started' | 'Kicked';
export type RoomClosedReason = 'Timeout' | 'Kicked';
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

/** Tên người chơi gửi lên: cắt khoảng trắng, tối đa 24 ký tự, trống thì "Capybara". */
export function cleanName(name: unknown): string {
  const s = typeof name === 'string' ? name.replace(/[\u0000-\u001f]/g, '').trim() : '';
  return s.length === 0 ? 'Capybara' : Array.from(s).slice(0, 24).join('');
}

/** Mã nhân vật gửi lên: chỉ chữ, số, gạch dưới; sai thì nhân vật mặc định. */
export function cleanCharacter(id: unknown): string {
  return typeof id === 'string' && /^[A-Za-z0-9_]{1,40}$/.test(id) ? id : 'char_capy_ca';
}
