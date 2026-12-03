// Hộp thư trên máy chủ (Docs/KeHoach_MayChuGiuDuLieu.md Đợt 4, quyết định 6: CHỮ THƯ NẰM Ở MÁY CHỦ — máy chủ gửi nguyên tiêu đề + nội
// dung, app chỉ vẽ). Bản máy chủ của Assets/Scripts/Mail/LocalMailService.cs. Hàm THUẦN: nhận state + hộp thư đã đọc, trả bản mới.
//
// Hộp thư cất ở khoá Durable Object riêng `mail` (KHÔNG nằm trong `state`): { items: MailEntry[] }, mới nhất ở đầu, tối đa MAIL_MAX.
// Lệnh thư đổi CẢ state (cộng Ngọc, rev, idem) lẫn hộp thư nên StateService ghi hai khoá trong MỘT lần put (nguyên tử): hoặc cả hai
// cùng đổi, hoặc không gì cả. Lệnh khác không đọc khoá này.
//
//   mailRead {id}         đánh dấu đã đọc.
//   mailClaim {id}        nhận quà đính kèm: cộng `ngoc` vào state, claimed + read. Trả result { ngoc }.
//   mailDelete {id}       xoá thư (K32) — chỉ thư không có quà hoặc quà đã nhận.
//   mailPopupShown {id}   đã hiện pop-up báo quà (để lần sau không hiện lại).
//
// Quà: mỗi tài khoản đúng MỘT thư quà trong đời (cờ `state.giftGiven`) — quà chào mừng (đăng ký thẳng bằng Google / Facebook / Apple /
// Email, cùng lúc POST /v1/account/init) hoặc quà liên kết (khách liên kết sau — POST /v1/account/linked, hoặc gắn email xong).
// Khách thuần thì không có quà nào.
import { Rand } from '../types';
import { CommandContext, CommandReply, ErrorCode, MailOp, isMailOp, validReqId } from './commands';
import { vnDay } from './clock';
import { IDEM_MAX, MONEY_MAX, State, publicState, validateState } from './state';

/** Số thư tối đa trong hộp. */
export const MAIL_MAX = 100;
/** Quà mỗi thư quà (Ngọc). */
export const GIFT_NGOC = 300;
export const MAIL_SENDER = 'Nhóm Coinpybara';

export const MAIL_KINDS = ['welcome_gift', 'link_gift'] as const;
export type MailKind = (typeof MAIL_KINDS)[number];

/** Cách đăng nhập nhắc trong thư — trùng TÊN enum AuthProvider bên Unity (Guest không có thư nên không có ở đây). */
export const GIFT_PROVIDERS = ['Google', 'Facebook', 'Apple', 'Email'] as const;
export type GiftProvider = (typeof GIFT_PROVIDERS)[number];

export interface MailEntry {
  /** 32 ký tự hex (như Guid.ToString("N") bên Unity). */
  id: string;
  kind: MailKind;
  subject: string;
  sender: string;
  /** Ngày gửi, yyyy-MM-dd giờ Việt Nam. */
  date: string;
  paragraphs: string[];
  /** Quà đính kèm (Ngọc); 0 = không có quà. */
  ngoc: number;
  provider: GiftProvider;
  read: boolean;
  claimed: boolean;
  /** Đã hiện pop-up báo quà. */
  popupShown: boolean;
  /** Lúc gửi (ms từ 1970). */
  at: number;
}

export interface MailBox { items: MailEntry[] }

export const emptyMail = (): MailBox => ({ items: [] });

// ============================================================
//  Chữ thư — chép từ LocalMailService.AddGift (Unity). Đổi chữ thì sửa Ở ĐÂY (câu 6), không sửa bên Unity.
// ============================================================

const GIFT_TEXT: Record<MailKind, { subject: string; paragraphs: (x: string) => string[] }> = {
  welcome_gift: {
    subject: 'Quà chào mừng',
    paragraphs: x => [
      `Chào mừng bạn tới Coinpybara! Tài khoản của bạn đã gắn với ${x}, nên đổi máy hay cài lại game, chỉ cần đăng nhập bằng ${x} là vào lại đúng tài khoản này.`,
      'Nhóm gửi bạn 300 Ngọc làm quà khởi đầu. Chúc bạn đấu giá thật vui!',
    ],
  },
  link_gift: {
    subject: 'Quà liên kết tài khoản',
    paragraphs: x => [
      `Cảm ơn bạn đã liên kết tài khoản với ${x}. Từ giờ Quýt, Ngọc và vật phẩm của bạn được giữ an toàn: đổi máy hay cài lại game, chỉ cần đăng nhập bằng ${x} là vào lại đúng tài khoản này.`,
      'Nhóm gửi bạn 300 Ngọc làm quà. Chúc bạn đấu giá thật vui!',
    ],
  },
};

// ============================================================
//  Cách đăng nhập → loại quà
// ============================================================

/**
 * Cách đăng nhập được tính cho quà, từ các cách đang gắn vào tài khoản (TokenClaims.identities). Ưu tiên Google > Facebook > Apple >
 * Email (email/password); không có cách nào = khách → null (không có quà). Tên trả về trùng enum AuthProvider bên Unity.
 */
export function giftProvider(identities: readonly string[]): GiftProvider | null {
  if (identities.includes('google.com')) return 'Google';
  if (identities.includes('facebook.com')) return 'Facebook';
  if (identities.includes('apple.com')) return 'Apple';
  if (identities.includes('email') || identities.includes('password')) return 'Email';
  return null;
}

// ============================================================
//  Thêm thư / tặng quà
// ============================================================

/** Có xoá được thư này không (K32): không có quà, hoặc quà đã nhận. */
const removable = (m: MailEntry): boolean => m.ngoc === 0 || m.claimed;

/** Id thư 32 ký tự hex từ `rng` (không trùng thư đang có). */
export function newMailId(rng: Rand, box: MailBox): string {
  for (;;) {
    let id = '';
    for (let i = 0; i < 32; i++) id += Math.floor(rng() * 16).toString(16);
    if (!box.items.some(m => m.id === id)) return id;
  }
}

/** Dựng thư quà (chưa bỏ vào hộp). */
export function giftEntry(kind: MailKind, provider: GiftProvider, now: number, id: string): MailEntry {
  const t = GIFT_TEXT[kind];
  return {
    id, kind, subject: t.subject, sender: MAIL_SENDER, date: vnDay(now), paragraphs: t.paragraphs(provider),
    ngoc: GIFT_NGOC, provider, read: false, claimed: false, popupShown: false, at: now,
  };
}

/**
 * Bỏ thư vào đầu hộp. Hộp đầy MAIL_MAX thì bỏ thư CŨ NHẤT xoá được (không có quà, hoặc quà đã nhận); không thư nào bỏ được (toàn quà
 * chưa nhận) thì không thêm — trả null (người gọi ghi log).
 */
export function addMail(box: MailBox, entry: MailEntry): MailBox | null {
  let items = box.items;
  if (items.length >= MAIL_MAX) {
    let drop = -1;
    for (let i = items.length - 1; i >= 0; i--) if (removable(items[i])) { drop = i; break; }
    if (drop < 0) return null;
    items = items.filter((_, i) => i !== drop);
  }
  return { items: [entry, ...items] };
}

export interface GiftResult {
  state: State;
  mail: MailBox;
  /** true = vừa thêm thư quà (state.giftGiven đã bật). */
  given: boolean;
}

/**
 * Tặng thư quà (chào mừng / liên kết) nếu tài khoản chưa nhận quà nào (`giftGiven`). Không đổi `rev` (người gọi lo). Đã tặng rồi → không
 * đổi gì. Hộp thư đầy toàn quà chưa nhận (không thể xảy ra khi chỉ có thư quà, vì mỗi tài khoản một thư) → không thêm, ghi log, KHÔNG
 * bật giftGiven (lần sau còn cơ hội).
 */
export function grantGift(state: State, box: MailBox, kind: MailKind, provider: GiftProvider, now: number, rng: Rand): GiftResult {
  if (state.giftGiven) return { state, mail: box, given: false };
  const added = addMail(box, giftEntry(kind, provider, now, newMailId(rng, box)));
  if (added == null) {
    console.warn(`[mail] hộp thư đầy ${MAIL_MAX} thư toàn quà chưa nhận — không thêm được thư ${kind}`);
    return { state, mail: box, given: false };
  }
  return { state: { ...state, giftGiven: true }, mail: added, given: true };
}

// ============================================================
//  Kiểm dạng hộp thư (chạy trước mỗi lần ghi — như validateState)
// ============================================================

const DAY = /^\d{4}-\d{2}-\d{2}$/;
const isObj = (v: unknown): v is Record<string, unknown> => typeof v === 'object' && v !== null && !Array.isArray(v);
const isInt = (v: unknown, min: number, max: number): v is number => typeof v === 'number' && Number.isInteger(v) && v >= min && v <= max;

/** Hợp lệ → null; không → lý do ngắn. */
export function validateMail(mail: unknown): string | null {
  if (!isObj(mail) || !Array.isArray(mail.items)) return 'mail:notObject';
  if (mail.items.length > MAIL_MAX) return 'mail:tooMany';
  const ids = new Set<string>();
  for (const m of mail.items as unknown[]) {
    if (!isObj(m)) return 'mail:entry';
    if (typeof m.id !== 'string' || !/^[0-9a-f]{32}$/.test(m.id) || ids.has(m.id)) return 'mail:id';
    ids.add(m.id);
    if (!(MAIL_KINDS as readonly string[]).includes(m.kind as string)) return 'mail:kind';
    if (typeof m.subject !== 'string' || m.subject === '' || m.subject.length > 200) return 'mail:subject';
    if (typeof m.sender !== 'string' || m.sender === '' || m.sender.length > 100) return 'mail:sender';
    if (typeof m.date !== 'string' || !DAY.test(m.date)) return 'mail:date';
    if (!Array.isArray(m.paragraphs) || m.paragraphs.length < 1 || m.paragraphs.length > 20
      || !m.paragraphs.every(p => typeof p === 'string' && p.length <= 2000)) return 'mail:paragraphs';
    if (!isInt(m.ngoc, 0, MONEY_MAX)) return 'mail:ngoc';
    if (!(GIFT_PROVIDERS as readonly string[]).includes(m.provider as string)) return 'mail:provider';
    if (typeof m.read !== 'boolean' || typeof m.claimed !== 'boolean' || typeof m.popupShown !== 'boolean') return 'mail:flags';
    // Đã nhận thì phải có quà để nhận và đã đọc.
    if (m.claimed && (m.ngoc === 0 || !m.read)) return 'mail:claimed';
    if (!isInt(m.at, 0, Number.MAX_SAFE_INTEGER)) return 'mail:at';
  }
  return null;
}

// ============================================================
//  Lệnh thư
// ============================================================

type MailHandlerResult = { state: State; mail: MailBox; result?: unknown } | { error: ErrorCode; reason?: string };
type MailHandler = (state: State, box: MailBox, args: Record<string, unknown>) => MailHandlerResult;

const fail = (error: ErrorCode, reason?: string): MailHandlerResult => ({ error, reason });

/** Tìm thư theo `args.id`; không có (hoặc id không phải chữ) → null. */
function find(box: MailBox, args: Record<string, unknown>): { index: number; entry: MailEntry } | null {
  const id = args.id;
  if (typeof id !== 'string') return null;
  const index = box.items.findIndex(m => m.id === id);
  return index < 0 ? null : { index, entry: box.items[index] };
}

/** Thay thư ở vị trí `index` bằng bản đã sửa. */
const replaceAt = (box: MailBox, index: number, entry: MailEntry): MailBox =>
  ({ items: box.items.map((m, i) => (i === index ? entry : m)) });

const mailRead: MailHandler = (state, box, args) => {
  const f = find(box, args);
  if (f == null) return fail('invalid', 'mailId');
  // Đã đọc rồi: không đổi gì, không ghi.
  if (f.entry.read) return { state, mail: box };
  return { state, mail: replaceAt(box, f.index, { ...f.entry, read: true }) };
};

const mailClaim: MailHandler = (state, box, args) => {
  const f = find(box, args);
  if (f == null) return fail('invalid', 'mailId');
  if (f.entry.ngoc <= 0) return fail('invalid', 'noGift');
  if (f.entry.claimed) return fail('alreadyClaimed');
  const ngoc = f.entry.ngoc;
  return {
    state: { ...state, ngoc: state.ngoc + ngoc },
    mail: replaceAt(box, f.index, { ...f.entry, claimed: true, read: true }),
    result: { ngoc },
  };
};

const mailDelete: MailHandler = (state, box, args) => {
  const f = find(box, args);
  if (f == null) return fail('invalid', 'mailId');
  if (!removable(f.entry)) return fail('locked', 'unclaimedGift');
  return { state, mail: { items: box.items.filter((_, i) => i !== f.index) } };
};

const mailPopupShown: MailHandler = (state, box, args) => {
  const f = find(box, args);
  if (f == null) return fail('invalid', 'mailId');
  if (f.entry.popupShown) return { state, mail: box };
  return { state, mail: replaceAt(box, f.index, { ...f.entry, popupShown: true }) };
};

export const MAIL_HANDLERS: Record<MailOp, MailHandler> = { mailRead, mailClaim, mailDelete, mailPopupShown };

export interface MailExecuted {
  reply: CommandReply;
  /** Cặp cần ghi (MỘT lần put hai khoá); null = không có gì để ghi. */
  next: { state: State; mail: MailBox } | null;
}

/**
 * Một lệnh thư trọn vẹn — cùng luật với executeCommand (commands.ts), thêm hộp thư:
 *   • Chưa có state → noState. reqId đã có: cùng lệnh thì trả kết quả cũ (state + hộp thư HIỆN TẠI, không làm lại, không ghi); khác lệnh → invalid.
 *   • Lỗi / không đổi gì: không ghi. Quà làm Ngọc vượt MONEY_MAX → limit.
 *   • Đổi (state hoặc hộp thư): rev + 1, thêm reqId vào idem (giữ IDEM_MAX gần nhất), kiểm validateState + validateMail rồi mới trả `next`.
 * Trả lời thành công luôn kèm `mail` = danh sách thư HIỆN TẠI. Danh sách thư không cất vào idem.
 */
export function executeMailCommand(stored: State | null, box: MailBox, op: string, args: Record<string, unknown>, reqId: string,
  ctx: CommandContext): MailExecuted {
  const refuse = (code: ErrorCode, reason?: string): MailExecuted => ({ reply: { ok: false, code, reason }, next: null });
  if (!isMailOp(op)) return refuse('unknownOp');
  if (!validReqId(reqId)) return refuse('invalid', 'reqId');
  if (stored == null) return refuse('noState');

  const prior = stored.idem.find(e => e.reqId === reqId);
  if (prior != null) {
    if (prior.op !== op) return refuse('invalid', 'reqIdReused');
    return { reply: { ok: true, rev: prior.rev, state: publicState(stored), result: prior.result, mail: box.items }, next: null };
  }

  const r = MAIL_HANDLERS[op](stored, box, args);
  if ('error' in r) return refuse(r.error, r.reason);
  if (r.state === stored && r.mail === box) {
    return { reply: { ok: true, rev: stored.rev, state: publicState(stored), result: r.result, mail: box.items }, next: null };
  }
  if (r.state.quyt > MONEY_MAX || r.state.ngoc > MONEY_MAX) return refuse('limit');

  const rev = stored.rev + 1;
  const idem = [...stored.idem, { reqId, op, rev, ...(r.result === undefined ? {} : { result: r.result }) }].slice(-IDEM_MAX);
  const state: State = { ...r.state, rev, idem };
  const bad = validateState(state, ctx.config) ?? validateMail(r.mail);
  if (bad != null) return refuse('internal', bad);
  return { reply: { ok: true, rev, state: publicState(state), result: r.result, mail: r.mail.items }, next: { state, mail: r.mail } };
}
