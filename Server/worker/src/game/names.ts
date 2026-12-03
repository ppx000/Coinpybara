// Tên người chơi DUY NHẤT (rà lỗi 02/12 K19, user chốt 03/12/2026): máy chủ giữ danh bạ tên trong một Durable Object
// (src/do/nameRegistryDO.ts); đặt / đổi tên thì kiểm và giữ chỗ trong một bước, đổi tên thì trả tên cũ, xoá tài khoản thì trả tên.
//
// So trùng CHÍNH XÁC: phân biệt hoa / thường VÀ dấu — "Capy Lười", "capy lười", "Capy Luoi" là ba tên khác nhau. Chỉ chuẩn hoá
// cắt khoảng trắng đầu / cuối + Unicode NFC (cùng một chữ nhìn thấy gõ bằng bàn phím khác nhau thì coi là một).
// Không dùng bảng 'names' theo kiểu so không phân biệt (COLLATE NOCASE...) — mặc định BINARY của SQLite là đúng ý.
//
// Tài khoản cũ (có tên từ trước khi có danh bạ) được ghi tên lười: mỗi lần nhận phiên máy (claim=1, kèm ?name=) máy chủ gọi
// syncName — tên còn trống thì ghi; đã có người khác giữ thì tài khoản đó giữ nguyên tên, không ai bị đổi gì (xem syncName).
// Tên của bot (Chơi với máy, Phòng chờ) không bao giờ vào danh bạ: chỉ người chơi thật đi qua các lệnh này.
// TypeScript thuần — test bằng kho Map giả.
import { NAME_MAX } from './types';
import { replaceControls, stripInvisible } from './chatFilter';

/**
 * Tên đã chuẩn hoá (cắt khoảng trắng + NFC), hoặc null nếu không dùng được: không phải chữ, rỗng, dài quá NAME_MAX ký tự
 * thật, hoặc có ký tự điều khiển / vô hình (nếu cho vào thì "Capy" và "Capy" + ký tự vô hình là hai tên khác nhau mà nhìn
 * như một — phá luật duy nhất).
 */
export function normalizeName(raw: unknown): string | null {
  if (typeof raw !== 'string') return null;
  const s = raw.normalize('NFC').trim();
  if (s.length === 0 || Array.from(s).length > NAME_MAX) return null;
  if (replaceControls(stripInvisible(s), '') !== s) return null;
  return s;
}

/** Kho tên — bản thật trong SQLite của NameRegistryDO (bảng names: name khoá chính, uid duy nhất), bản test là Map. */
export interface NameStore {
  /** uid đang giữ tên (so chính xác từng ký tự), null = còn trống. */
  ownerOf(name: string): string | null;
  /** Tên uid đang giữ, null = chưa có. */
  nameOf(uid: string): string | null;
  /** Gán tên cho uid (thay tên cũ của uid nếu có). Gọi khi đã chắc tên trống hoặc của chính uid. */
  set(uid: string, name: string): void;
  /** Trả tên uid đang giữ (nếu có). */
  remove(uid: string): void;
}

/** Tên này đã bị NGƯỜI KHÁC giữ chưa (tên của chính mình thì không tính). Chỉ đọc, không giữ chỗ. */
export function isNameTaken(store: NameStore, uid: string, name: string): boolean {
  const owner = store.ownerOf(name);
  return owner != null && owner !== uid;
}

/**
 * Giữ chỗ tên cho uid: tên của người khác → false (không đổi gì); trống hoặc của chính uid → ghi, trả tên cũ của uid (nếu khác),
 * trả true. Gọi lại với cùng tên vẫn true (đặt lại sau khi lỡ rớt mạng giữa chừng). Phải chạy trọn trong một giao dịch của kho.
 */
export function claimName(store: NameStore, uid: string, name: string): boolean {
  if (isNameTaken(store, uid, name)) return false;
  if (store.nameOf(uid) !== name) store.set(uid, name);
  return true;
}

/**
 * Nhận phiên máy: đưa danh bạ khớp với tên thật của tài khoản (tên lưu ở Firebase, máy gửi kèm).
 *  • Danh bạ đã ghi đúng tên này cho uid → không làm gì.
 *  • Tên còn trống → ghi cho uid (tài khoản cũ chưa có trong danh bạ; hoặc đổi tên dở dang — đã giữ chỗ tên mới mà Firebase
 *    chưa kịp lưu — thì kéo về đúng tên Firebase đang có; tên cũ trong danh bạ được trả).
 *  • Tên đã có người khác giữ (hai tài khoản cũ trùng tên) → tài khoản này vẫn dùng tên đó, không đổi, không báo lỗi. Danh bạ
 *    KHÔNG giữ tên nào cho nó (bỏ tên cũ nếu có — tên đó không còn là tên của nó).
 * Trả: 'same' | 'registered' | 'grandfathered'.
 */
export function syncName(store: NameStore, uid: string, name: string): 'same' | 'registered' | 'grandfathered' {
  const owner = store.ownerOf(name);
  if (owner === uid) return 'same';
  if (owner == null) {
    store.set(uid, name);
    return 'registered';
  }
  store.remove(uid);
  return 'grandfathered';
}

/** Xoá tài khoản: trả tên. */
export function releaseName(store: NameStore, uid: string): void {
  store.remove(uid);
}
