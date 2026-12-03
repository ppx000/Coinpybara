// Tên + nhân vật cho bot — chép từ bản trên máy trước đây (FakePeople.cs, LocalRoomService.cs — đã xoá 29/11/2026).
import { OnlinePlayer, Rand, newId, randInt } from './types';

/** Tên bot giấu kín của Ghép nhanh (tên người, không có nhãn bot). */
export const STRANGER_NAMES = [
  'Khôi', 'Tuấn', 'Hải Đăng', 'Linh Chi', 'Duy', 'Thảo', 'Minh Anh', 'Bảo Ngọc', 'Gia Huy', 'Quỳnh', 'Phương', 'Nam',
];

/** ShopIds.CapyCa, CapyGa, CapyCaSau, Vit, CapyVit, Bumblebara. */
export const CHARACTERS = ['char_capy_ca', 'capy_new_1', 'char_capy_ca_sau', 'char_vit', 'char_capy_vit', 'char_bumblebara'];

/** Bot chủ phòng thêm ở Phòng chờ, lần lượt. Giao diện gọi bot là "máy" (user chốt 30/11/2026). */
export const ROOM_BOTS: ReadonlyArray<[string, string]> = [
  ['Bé Ong (máy)', 'char_bumblebara'],
  ['Bé Vịt (máy)', 'char_vit'],
];

/** Bot giấu kín, tên không trùng ai đang ngồi. */
export function stranger(taken: OnlinePlayer[], rand: Rand): OnlinePlayer {
  const used = new Set(taken.map(p => p.name));
  const free = STRANGER_NAMES.filter(n => !used.has(n));
  const name = free.length > 0 ? free[randInt(rand, 0, free.length)] : `Capy ${randInt(rand, 10, 100)}`;
  return { id: newId(rand, 'bot_'), name, characterId: CHARACTERS[randInt(rand, 0, CHARACTERS.length)], isBot: false, ready: false };
}

export function roomBot(serial: number, rand: Rand): OnlinePlayer {
  const [name, characterId] = ROOM_BOTS[serial % ROOM_BOTS.length];
  return { id: newId(rand, 'bot_'), name, characterId, isBot: true, ready: true };
}
