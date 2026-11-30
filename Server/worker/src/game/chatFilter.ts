// Chat: làm sạch tin + lọc từ cấm (user chốt 29/11/2026: từ trùng danh sách đổi thành ***; áp cho chat Thế giới lẫn
// Phòng chờ; mỗi chữ một dấu *, dấu cách giữ nguyên). Từ 30/11/2026 (lỗi 6.2) lọc cả TÊN người chơi (types.cleanName).
// Danh sách cơ bản tiếng Việt + Anh — SỬA THOẢI MÁI, rồi `npm test` + deploy.
// GIỮ KHỚP với Assets/Scripts/Account/NameRules.cs (app chặn tên có từ cấm lúc đặt / đổi tên, 30/11/2026).
//
// Ký tự vô hình (Unicode Cf: U+200B, U+200C, U+200D, U+2060, U+FEFF, U+00AD…) bị bỏ TRƯỚC khi so (lỗi 6.3, user chốt
// 30/11/2026): "fu<U+200B>ck" thành "fuck" rồi bị che. Kiểu viết tách "đ.m", "v l" CHƯA bắt — để sau.
//
// Cách ghi một mục:
//   • viết thường, có dấu hay không dấu đều được (so khớp theo đúng chữ đã ghi);
//   • nhiều từ cách nhau dấu cách = cụm từ (vd "dit me") — chỉ khớp khi đúng các từ đó đứng liền nhau;
//   • kết thúc bằng * = khớp mọi từ BẮT ĐẦU bằng phần trước * (vd "fuck*" khớp fuck, fucking, fucker).
// Chỉ so trọn từ (không cắt giữa từ): "ass" không làm hỏng "class". Tiếng Việt không dấu dễ trùng từ thường (lon, cac,
// buoi, deo…) nên phần không dấu chỉ ghi các cụm / viết tắt rõ nghĩa.
const BANNED: readonly string[] = [
  // Tiếng Việt có dấu
  'địt', 'đụ', 'đéo', 'lồn', 'buồi', 'cặc', 'đĩ', 'đù má', 'đù mé', 'đụ má', 'địt mẹ', 'địt con mẹ', 'con cặc',
  'óc chó', 'mất dạy',
  // Tiếng Việt không dấu / viết tắt
  'dit', 'dit me', 'dit con me', 'du ma', 'du me', 'dm', 'dmm', 'đm', 'đmm', 'dcm', 'đcm', 'dcmm', 'đcmm',
  'vcl', 'vkl', 'vl', 'vcc', 'clgt', 'cmm', 'cmnr', 'oc cho', 'mat day', 'loz',
  // Tiếng Anh
  'fuck*', 'motherfuck*', 'shit*', 'bitch*', 'cunt*', 'asshole*', 'bastard*', 'dick', 'dickhead*', 'pussy',
  'slut*', 'whore*', 'nigger*', 'nigga*', 'faggot*', 'wtf',
];

interface Pattern { words: string[]; prefix: boolean }

const PATTERNS: Pattern[] = BANNED
  .map(e => e.normalize('NFC').toLowerCase().trim())
  .filter(e => e.length > 0)
  .map(e => {
    const prefix = e.endsWith('*');
    return { words: (prefix ? e.slice(0, -1) : e).split(/\s+/), prefix };
  })
  // Cụm dài thử trước (đỡ khớp "dit" rồi bỏ sót "dit me").
  .sort((a, b) => b.words.length - a.words.length);

const WORD = /[\p{L}\p{N}]+/gu;
const INVISIBLE = /\p{Cf}/gu;
/** Ký tự điều khiển (C0, DEL, C1) và ngắt dòng / ngắt đoạn Unicode (TextMeshPro vẽ U+2028 / U+2029 thành xuống dòng). */
const CONTROL = /[\p{Cc}\p{Zl}\p{Zp}]/gu;

/**
 * Cắt tin thô còn tối đa bấy nhiêu đơn vị UTF-16 TRƯỚC mọi bước xử lý (lỗi 6.5): tin quá dài không tốn CPU làm sạch.
 * Gấp 10 lần mức dài nhất máy chủ giữ lại (Phòng chờ 200 ký tự), nên tin dài vừa phải vẫn cắt đúng như cũ.
 * Hệ quả (cố ý): tin có hơn 2000 ký tự trắng ở đầu thành rỗng.
 */
export const CHAT_RAW_LIMIT = 2000;

/** Bỏ ký tự định dạng vô hình (Unicode Cf) — chèn vào giữa từ cấm để lách bộ lọc (lỗi 6.3). */
export function stripInvisible(s: string): string {
  return s.replace(INVISIBLE, '');
}

/** Bỏ ký tự điều khiển + ngắt dòng Unicode, thay bằng `by`. */
export function replaceControls(s: string, by: string): string {
  return s.replace(CONTROL, by);
}

/** Cắt còn tối đa `n` đơn vị UTF-16, không tách đôi cặp surrogate (không để lại nửa emoji). */
export function cutUtf16(s: string, n: number): string {
  if (s.length <= n) return s;
  const c = s.charCodeAt(n - 1);
  return s.slice(0, c >= 0xd800 && c <= 0xdbff ? n - 1 : n);
}

/** Mỗi chữ của đoạn bị chặn thành một dấu *, dấu cách giữ nguyên (user chốt 29/11/2026: "dit me" → "*** **"). */
function mask(s: string): string {
  return Array.from(s).map(ch => (/\s/u.test(ch) ? ch : '*')).join('');
}

/**
 * Đổi từ / cụm từ cấm thành dấu * (mỗi chữ một dấu). Bỏ ký tự vô hình trước khi so (chúng không hiện nên bỏ hẳn khỏi kết
 * quả). Giữ nguyên phần còn lại (dấu câu, khoảng trắng, chữ hoa).
 */
export function filterChat(text: string): string {
  const src = stripInvisible(text).normalize('NFC');
  const words: { start: number; end: number; low: string }[] = [];
  for (const m of src.matchAll(WORD)) words.push({ start: m.index!, end: m.index! + m[0].length, low: m[0].toLowerCase() });

  const cuts: { start: number; end: number }[] = [];
  for (let i = 0; i < words.length; i++) {
    for (const p of PATTERNS) {
      const n = p.words.length;
      if (i + n > words.length) continue;
      let ok = true;
      for (let k = 0; k < n && ok; k++) {
        const w = words[i + k].low;
        const last = k === n - 1;
        ok = last && p.prefix ? w.startsWith(p.words[k]) : w === p.words[k];
      }
      if (!ok) continue;
      cuts.push({ start: words[i].start, end: words[i + n - 1].end });
      i += n - 1;
      break;
    }
  }
  if (cuts.length === 0) return src;
  let out = '', at = 0;
  for (const c of cuts) { out += src.slice(at, c.start) + mask(src.slice(c.start, c.end)); at = c.end; }
  return out + src.slice(at);
}

/**
 * Làm sạch một tin chat: cắt thô còn CHAT_RAW_LIMIT, bỏ ký tự vô hình, đổi ký tự điều khiển / xuống dòng thành dấu cách,
 * cắt còn `max` ký tự (theo ký tự thật, không cắt đôi emoji), lọc từ cấm. Rỗng / không phải chuỗi → null (tin chỉ có
 * ký tự vô hình cũng thành rỗng).
 */
export function cleanChat(text: unknown, max: number): string | null {
  if (typeof text !== 'string') return null;
  const raw = stripInvisible(cutUtf16(text, CHAT_RAW_LIMIT));
  const t = Array.from(replaceControls(raw, ' ').trim()).slice(0, max).join('').trim();
  return t.length === 0 ? null : filterChat(t);
}
