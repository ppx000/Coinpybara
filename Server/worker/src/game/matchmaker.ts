// Ghép bàn (Durable Object Matchmaker, một cái chung). TypeScript thuần — test được bằng đồng hồ giả.
// Logic chép từ bản ghép trên máy trước đây (LocalMatchmakingService.cs, đã xoá 29/11/2026), thay "người lạ giả" bằng người thật + bot giấu kín:
//   • vé vào bàn cùng cỡ còn đủ ghế cho cả nhóm (nhóm từ Phòng chờ luôn ngồi cùng bàn), không có thì mở bàn mới;
//   • bàn tìm người thật botAfterMs (gốc 30 s — user chốt 28/11; trang quản trị chỉnh được); chưa đủ thì bot giấu kín vào lần lượt từng ghế;
//   • đủ người thì đếm CONFIRM_MS (15 s). Ai cũng sẵn sàng → mở ván. Hết giờ: người thật chưa bấm bị khoá ghép trận
//     (SelfNotReady), người cùng nhóm với họ về (MateNotReady, không bị khoá), các nhóm còn lại ghép tiếp (requeued).
//   • vé xong (mở ván / bị loại) thì nhớ đúng tin kết quả đã gửi cho từng người trong RESULT_KEEP_MS: máy rớt mạng ở màn
//     xác nhận nối lại bằng vé cũ (join ticketId) thì nhận lại đúng tin đó (user chốt 30/11/2026).
//   • rớt mạng (lúc tìm hay lúc xác nhận, đi một mình hay theo nhóm) KHÔNG làm mất vé (user chốt 30/11/2026): vé vẫn tìm,
//     vẫn được xếp bàn, bàn quay lại tìm cũng không rút ra; máy tự nối lại bằng join(ticketId). Tới lượt xác nhận mà chưa
//     về bấm SẴN SÀNG thì xử như hết giờ. Vé đang tìm có người mất kết nối quá OFFLINE_DROP_MS thì xoá (không khoá).
//   • HUỶ GHÉP chủ động thì huỷ cả nhóm ('cancelled' kèm by = người bấm, phòng mở lại).
import { Ban } from './bans';
import { CancelReason, MmS2C, SeatsView } from './protocol';
import { stranger } from './people';
import { ExpelReason, Identity, MAX_SEATS, MIN_SEATS, OnlinePlayer, Rand, SeatInfo, newId, randInt } from './types';

/** Gốc: chờ người thật bấy lâu rồi mới thêm máy. Số chạy thật là `Matchmaker.botAfterMs` (cấu hình — trang quản trị chỉnh được). */
export const BOT_AFTER_MS = 30_000;
export const BOT_GAP_MS = 1_500;
export const CONFIRM_MS = 15_000;
/** Giữ kết quả của vé vừa xong bấy lâu (user chốt 30/11/2026: khoảng 10 phút). Quá hạn thì nối lại bằng vé đó bị báo 'ticket'. */
export const RESULT_KEEP_MS = 10 * 60_000;
/**
 * Dọn kết quả hết hạn theo đợt: thức dậy muộn hơn hạn sớm nhất bấy lâu, một lần dọn hết các vé đã quá hạn — đỡ một lần
 * hẹn giờ + ghi bộ nhớ cho mỗi vé (gói Free tính theo dòng ghi). Hạn 10 phút vẫn tính đúng từng vé lúc nối lại.
 */
export const RESULT_PRUNE_SLACK_MS = 60_000;
/**
 * Người trong vé mất kết nối quá bấy lâu mà vé vẫn đang TÌM thì xoá vé, không khoá (user chốt 30/11/2026) — chỉ để bộ
 * nhớ lưu không phình. Thường không tới: bàn đang tìm có bot vào sau 30 s rồi sang xác nhận, người vắng bị loại ở đó.
 */
export const OFFLINE_DROP_MS = 10 * 60_000;

/** Tin kết quả của một người lúc vé của họ xong. */
export interface MmSent {
  /** Tin 'match' (mở ván) hoặc 'expelled' (hết giờ / bị loại, kèm mức khoá). */
  msg: MmS2C;
  /**
   * false = một lần flush của Durable Object đang chạy dở mang tin này (còn đang tạo ván / ghi vi phạm) — tin trên đường
   * sẽ tới mọi kết nối của người đó. Lần flush xong (kể cả ném lỗi) thì luôn thành true (settle): từ đó nối lại bằng vé
   * cũ là nhận lại đúng tin này.
   */
  sent: boolean;
}

/** Kết quả một vé đã xong. */
export interface MmResult {
  /** Lúc vé xong. */
  at: number;
  /** uid người thật trong vé → tin kết quả của họ. */
  to: Record<string, MmSent>;
}

export interface MmMember {
  /** null = bot (bot của phòng). */
  uid: string | null;
  player: OnlinePlayer;
  /**
   * Lúc người thật này mất kết nối màn ghép (không còn kết nối nào); không có = đang kết nối (bản lưu cũ cũng vậy).
   * Nối lại (join / ready / queue về bàn cũ) thì xoá. Không gửi ra máy khách.
   */
  offlineAt?: number;
}

export interface MmTicket {
  id: string;
  size: number;
  /** Mã phòng nếu nhóm đi từ Phòng chờ. */
  room: string | null;
  members: MmMember[];
  /** Lúc vé được tạo (ms) — thống kê thời gian chờ ghép bàn (sự kiện mm_wait). Bản lưu cũ không có → không ghi thời gian chờ. */
  queuedAt?: number;
}

/** Một người thật trong bàn vừa mở ván — để ghi thời gian chờ (src/game/stats.ts mm_wait). waitMs null = vé không có queuedAt (bản lưu cũ). */
export interface MmWait { uid: string; kind: 'quick' | 'room'; waitMs: number | null }

interface MmTable {
  id: string;
  size: number;
  tickets: string[];
  /** Bot giấu kín đã vào bàn. */
  strangers: MmMember[];
  phase: 'search' | 'confirm';
  phaseStart: number;
  round: number;
  nextBotAt: number | null;
  confirmDeadline: number | null;
  /** id người chơi (bot) → lúc tự bấm Sẵn sàng. */
  botReadyAt: Record<string, number>;
}

export interface MmState {
  tickets: Record<string, MmTicket>;
  tables: MmTable[];
}

export type MmEffect =
  | { kind: 'send'; uid: string; msg: MmS2C }
  /** Đuổi khỏi màn ghép: violation = true thì ghi một lần vi phạm (khoá ghép) trước rồi gửi tin expelled kèm mức khoá. */
  | { kind: 'expel'; uid: string; reason: ExpelReason; violation: boolean }
  /** Mở ván: Durable Object tạo Match, ghi "ván đang chơi" cho từng người — làm TRƯỚC các tin 'match' đi sau. */
  | { kind: 'createMatch'; matchId: string; seats: SeatInfo[]; restore?: MatchRestore;
      /** Kiểu ván cho thống kê: 'room' nếu có vé từ Phòng chờ trong bàn, không thì 'quick'. */
      matchKind: 'quick' | 'room'; waits: MmWait[] }
  /** Nhóm từ phòng ghép không thành / huỷ: phòng mở lại. */
  | { kind: 'roomBack'; code: string }
  /** Nhóm từ phòng đã vào ván: phòng giải tán. */
  | { kind: 'roomMatched'; code: string; matchId?: string };

/** Bàn + vé lúc vừa xong xác nhận — tạo ván hỏng thì đưa về tìm tiếp (Matchmaker.matchFailed, rà lỗi 02/12 K35). */
export interface MatchRestore {
  table: MmTable;
  tickets: MmTicket[];
}

export class Matchmaker {
  /**
   * Bàn tìm người thật bấy nhiêu ms rồi mới thêm máy — áp cho bàn MỚI và vòng tìm MỚI (bàn đang tìm giữ mốc đã tính). Durable Object đặt lại
   * từ cấu hình đang chạy mỗi lần nạp.
   */
  botAfterMs = BOT_AFTER_MS;
  effects: MmEffect[] = [];
  /** ticketId → kết quả vé đã xong (giữ RESULT_KEEP_MS). Không nằm trong state: Durable Object lưu mỗi vé một khoá riêng. */
  results: Record<string, MmResult> = {};
  /** ticketId có kết quả vừa thêm / đổi / dọn — Durable Object lấy ra để ghi hoặc xoá khoá tương ứng. */
  readonly changedResults = new Set<string>();
  /** Kết quả vừa nhớ mà chưa lần flush nào nhận đi gửi: [ticketId, uid]. Không lưu. */
  private unflushed: [string, string][] = [];

  constructor(public state: MmState, private readonly rand: Rand) {}

  static empty(rand: Rand): Matchmaker {
    return new Matchmaker({ tickets: {}, tables: [] }, rand);
  }

  // ============================================================
  //  VÀO / RA
  // ============================================================

  /**
   * Ghép nhanh một mình. Vé cũ còn ở bàn đang XÁC NHẬN (kể cả vé nhóm từ phòng): giữ nguyên, đưa người này về đúng màn
   * xác nhận đó như join vé cũ — 'queued' mang ticketId CŨ rồi 'seats' (hạn chót còn lại, SẴN SÀNG đã bấm); bấm kịp thì
   * vào ván, không bấm thì hết giờ bị khoá như thường (user chốt 30/11/2026). Không thì bỏ vé cũ (leaveOld) rồi xếp vé
   * mới. Trả mã vé người này đang giữ.
   */
  queue(me: Identity, size: number, now: number): string {
    const old = this.ticketOf(me.uid);
    if (old && this.tableOf(old.id)?.phase === 'confirm') {
      this.join(me.uid, old.id, now);
      return old.id;
    }
    this.leaveOld(me.uid, null, now);
    const t: MmTicket = {
      id: newId(this.rand, 't_'), size: clampSize(size), room: null, queuedAt: now,
      members: [{ uid: me.uid, player: { id: me.uid, name: me.name, characterId: me.characterId, isBot: false, ready: false } }],
    };
    this.state.tickets[t.id] = t;
    this.send(me.uid, { t: 'queued', ticketId: t.id, tableSize: t.size, group: t.members.map(m => m.player) });
    this.place(t, now);
    return t.id;
  }

  /** Nhóm từ Phòng chờ (phòng gọi). Người trong nhóm kết nối sau rồi gửi join(ticketId). */
  enqueueGroup(code: string, size: number, members: MmMember[], now: number): string {
    for (const m of members) if (m.uid) this.leaveOld(m.uid, code, now);
    const t: MmTicket = {
      id: newId(this.rand, 't_'), size: clampSize(size), room: code, queuedAt: now,
      members: members.map(m => ({ uid: m.uid, player: { ...m.player, ready: false } })),
    };
    this.state.tickets[t.id] = t;
    this.place(t, now);
    return t.id;
  }

  /**
   * Kết nối vào màn ghép bằng vé có sẵn: người trong nhóm phòng, hoặc máy nối lại sau khi rớt mạng (cả vé Ghép nhanh,
   * lúc tìm lẫn lúc xác nhận). Vé còn: thôi đánh dấu mất kết nối, gửi 'queued' + 'seats'. Vé đã xong trong
   * RESULT_KEEP_MS: gửi lại đúng tin kết quả đã gửi lúc trước.
   * false = vé không còn và không có kết quả cho người này (Durable Object báo lỗi 'ticket').
   */
  join(uid: string, ticketId: string, now: number): boolean {
    const t = this.state.tickets[ticketId];
    const m = t?.members.find(x => x.uid === uid);
    if (t == null || m == null) return this.replay(uid, ticketId, now);
    delete m.offlineAt;
    this.send(uid, { t: 'queued', ticketId: t.id, tableSize: t.size, group: t.members.map(x => x.player) });
    const table = this.tableOf(t.id);
    if (table) this.send(uid, { t: 'seats', seats: this.view(table, now) });
    return true;
  }

  /**
   * Vé đã xong: gửi lại tin kết quả của người này. false = không có (hoặc đã quá RESULT_KEEP_MS) → Durable Object báo
   * lỗi 'ticket'. Tin chưa gửi xong (sent = false) = đúng là đang có một lần flush chạy dở mang tin đó (tạo ván / ghi vi
   * phạm): tin sẽ tới mọi kết nối của người này, kể cả kết nối mới, nên không gửi trùng. Lần flush đó mà hỏng thì settle
   * đã lật sent = true — không có chuyện im lặng mãi để màn ghép phía máy treo.
   */
  private replay(uid: string, ticketId: string, now: number): boolean {
    this.pruneResults(now);
    const slot = this.results[ticketId]?.to[uid];
    if (slot == null) return false;
    if (slot.sent) this.send(uid, slot.msg);
    return true;
  }

  ready(uid: string, now: number): void {
    const t = this.ticketOf(uid);
    const table = t ? this.tableOf(t.id) : null;
    if (t == null || table == null || table.phase !== 'confirm') return;
    const m = t.members.find(x => x.uid === uid)!;
    delete m.offlineAt;
    if (m.player.ready) return;
    m.player.ready = true;
    this.afterConfirmChange(table, now);
  }

  /**
   * Huỷ chủ động — không tính vi phạm. Vé nhóm từ phòng: cả nhóm bị huỷ, mọi người nhận 'cancelled' kèm by = người bấm
   * (máy hiện tên), phòng mở lại. Có `ticketId` thì chỉ huỷ khi vé đang giữ đúng là vé đó (lỗi soát Unity #4: lệnh huỷ
   * gửi lại muộn không huỷ nhầm vé mới vừa xếp); không có (máy chưa nhận 'queued') thì huỷ vé đang giữ.
   */
  cancel(uid: string, now: number, ticketId?: string): void {
    const t = this.ticketOf(uid);
    if (t == null || (ticketId && t.id !== ticketId)) return;
    this.cancelTicket(t, { by: uid }, true, null, now);
  }

  /**
   * Phòng `code` báo: `uid` vừa rời phòng lúc cả phòng đã XUẤT PHÁT (user chốt 30/11/2026). Chỉ xử lý khi vé của uid là
   * vé nhóm của đúng phòng đó: huỷ cả nhóm như HUỶ GHÉP ('cancelled', by = uid, reason 'left'), không khoá ai.
   * KHÔNG đẩy roomBack: phòng gọi hàm này tự mở lại khi nhận true (gọi ngược vào phòng đang chờ câu trả lời thì kẹt).
   */
  cancelFor(code: string, uid: string, now: number): boolean {
    const t = this.ticketOf(uid);
    if (t == null || t.room !== code) return false;
    this.cancelTicket(t, { by: uid, reason: 'left' }, false, null, now);
    return true;
  }

  /** Bị đẩy khỏi màn ghép ngoài ý muốn: rời hàng chờ VÀ tính một lần vi phạm (user chốt 27/11). */
  abandon(uid: string, now: number): void {
    const t = this.ticketOf(uid);
    if (t) this.quit(t, uid, true, now);
  }

  /**
   * Mất kết nối màn ghép (Durable Object gọi khi người đó không còn kết nối nào). KHÔNG huỷ vé (user chốt 30/11/2026):
   * vé vẫn tìm, vẫn được xếp bàn; tới lượt xác nhận mà chưa về bấm SẴN SÀNG thì xử như hết giờ. Chỉ ghi lúc mất kết nối
   * (vé đang tìm quá OFFLINE_DROP_MS thì xoá). true = trạng thái có đổi (cần lưu).
   */
  disconnect(uid: string, now: number): boolean {
    const m = this.ticketOf(uid)?.members.find(x => x.uid === uid);
    if (m == null || m.offlineAt != null) return false;
    m.offlineAt = now;
    return true;
  }

  /**
   * Người này sắp vào vé mới (Ghép nhanh, hoặc nhóm của phòng `room` vừa XUẤT PHÁT): bỏ vé cũ nếu còn, có báo đủ người.
   *  • vé cũ của chính phòng `room` (sót lại), hoặc vé một mình đang tìm: bỏ, không báo ai;
   *  • vé nhóm đang tìm: cả nhóm bị huỷ — những người khác nhận 'cancelled' (by = người này), phòng của vé đó mở lại;
   *  • vé ở bàn đang xác nhận (chỉ còn đường enqueueGroup — queue thì đưa về màn xác nhận cũ): như tự bỏ màn xác nhận —
   *    chưa bấm SẴN SÀNG thì bị tính vi phạm, bạn cùng vé MateNotReady, phòng của vé đó mở lại, các vé khác ghép tiếp.
   *    Khoá có hiệu lực từ lần ghép SAU: nhóm mới vẫn đi.
   */
  private leaveOld(uid: string, room: string | null, now: number): void {
    const t = this.ticketOf(uid);
    if (t == null) return;
    if (t.room != null && t.room === room) { this.removeTicket(t, now); return; }
    if (this.tableOf(t.id)?.phase === 'confirm') {
      this.quit(t, uid, !t.members.find(m => m.uid === uid)!.player.ready, now);
      return;
    }
    if (t.members.some(m => m.uid != null && m.uid !== uid)) this.cancelTicket(t, { by: uid }, true, uid, now);
    else this.removeTicket(t, now);
  }

  /** uid tự bỏ màn ghép: uid SelfNotReady (violation tuỳ trường hợp), người khác trong vé MateNotReady, phòng mở lại. */
  private quit(t: MmTicket, uid: string, violation: boolean, now: number): void {
    this.expel(t.id, uid, 'SelfNotReady', violation, now);
    for (const m of t.members) if (m.uid && m.uid !== uid) this.expel(t.id, m.uid, 'MateNotReady', false, now);
    if (t.room) this.effects.push({ kind: 'roomBack', code: t.room });
    this.removeTicket(t, now);
  }

  /** Huỷ một vé, không khoá ai: mọi người thật trong vé (trừ `except`) nhận 'cancelled' kèm lý do; phòng mở lại nếu roomBack. */
  private cancelTicket(t: MmTicket, why: { by?: string; reason?: CancelReason }, roomBack: boolean, except: string | null, now: number): void {
    for (const m of t.members) if (m.uid && m.uid !== except) this.send(m.uid, { t: 'cancelled', ...why });
    if (roomBack && t.room) this.effects.push({ kind: 'roomBack', code: t.room });
    this.removeTicket(t, now);
  }

  /**
   * Máy chủ vừa cập nhật (mã deploy khác — src/game/deploy.ts): xoá mọi vé, bàn và kết quả vé đã nhớ; ai còn trong vé
   * nhận 'cancelled' reason 'update' (tới kết nối đang có). Không roomBack, không khoá: phòng cũng bị xoá cùng lần deploy.
   * Tin đó được nhớ như kết quả của từng vé bị xoá (lỗi soát Unity #2, 30/11/2026): lúc dọn thường chỉ một người đang
   * kết nối (người nối tới đầu tiên), những người nối lại sau bằng vé cũ nhận lại đúng 'cancelled' update thay vì lỗi
   * 'ticket' (máy đóng màn ghép im lặng).
   */
  dropForUpdate(now: number): void {
    const tickets = Object.values(this.state.tickets);
    this.state = { tickets: {}, tables: [] };
    this.results = {};
    this.changedResults.clear();
    this.unflushed = [];
    for (const t of tickets)
      for (const m of t.members) {
        if (!m.uid) continue;
        const msg: MmS2C = { t: 'cancelled', reason: 'update' };
        this.send(m.uid, msg);
        this.remember(t.id, m.uid, msg, now);
      }
  }

  // ============================================================
  //  BÀN
  // ============================================================

  private place(t: MmTicket, now: number): void {
    let table = this.state.tables
      .filter(x => x.size === t.size && x.phase === 'search' && this.free(x) >= t.members.length)
      .sort((a, b) => a.phaseStart - b.phaseStart)[0];
    if (table == null) {
      table = {
        id: newId(this.rand, 'b_'), size: t.size, tickets: [], strangers: [], phase: 'search', phaseStart: now,
        round: 1, nextBotAt: now + this.botAfterMs, confirmDeadline: null, botReadyAt: {},
      };
      this.state.tables.push(table);
    }
    table.tickets.push(t.id);
    if (this.free(table) === 0) this.startConfirm(table, now);
    this.broadcastSeats(table, now);
  }

  private removeTicket(t: MmTicket, now: number): void {
    const table = this.tableOf(t.id);
    delete this.state.tickets[t.id];
    if (table == null) return;
    table.tickets = table.tickets.filter(id => id !== t.id);
    if (!this.hasHumans(table)) { this.dropTable(table); return; }
    if (table.phase === 'confirm') this.backToSearch(table, now);
    this.broadcastSeats(table, now);
  }

  private startConfirm(table: MmTable, now: number): void {
    table.phase = 'confirm';
    table.phaseStart = now;
    table.nextBotAt = null;
    table.confirmDeadline = now + CONFIRM_MS;
    table.botReadyAt = {};
    for (const m of this.members(table)) {
      m.player.ready = false;
      if (m.uid == null) table.botReadyAt[m.player.id] = now + (m.player.isBot ? 500 : randInt(this.rand, 2_000, 6_001));
    }
  }

  /** Các nhóm còn lại giữ chỗ, tìm người mới cho ghế trống (lại chờ 30 s rồi mới thêm bot). */
  private backToSearch(table: MmTable, now: number): void {
    table.phase = 'search';
    table.phaseStart = now;
    table.round++;
    table.confirmDeadline = null;
    table.botReadyAt = {};
    table.nextBotAt = now + this.botAfterMs;
    for (const m of this.members(table)) m.player.ready = false;
    for (const m of this.humans(table)) this.send(m.uid!, { t: 'requeued' });
    if (this.free(table) === 0) this.startConfirm(table, now);
  }

  tick(now: number): void {
    this.pruneResults(now);
    this.dropLongOffline(now);
    for (const table of [...this.state.tables]) {
      if (table.phase === 'search') {
        if (table.nextBotAt != null && now >= table.nextBotAt && this.free(table) > 0) {
          table.strangers.push({ uid: null, player: stranger(this.members(table).map(m => m.player), this.rand) });
          table.nextBotAt = now + BOT_GAP_MS;
          if (this.free(table) === 0) this.startConfirm(table, now);
          this.broadcastSeats(table, now);
        }
      } else {
        let changed = false;
        for (const m of this.members(table)) {
          const at = table.botReadyAt[m.player.id];
          if (m.uid == null && !m.player.ready && at != null && now >= at) { m.player.ready = true; changed = true; }
        }
        if (changed) this.afterConfirmChange(table, now);
        else if (table.confirmDeadline != null && now >= table.confirmDeadline) this.timeout(table, now);
      }
    }
  }

  /** Vé đang tìm có người mất kết nối quá OFFLINE_DROP_MS: xoá vé, không khoá; vé nhóm báo cả nhóm, phòng mở lại. */
  private dropLongOffline(now: number): void {
    for (const table of [...this.state.tables]) {
      if (table.phase !== 'search') continue;
      for (const id of [...table.tickets]) {
        const t = this.state.tickets[id];
        const gone = t?.members.find(m => m.uid != null && m.offlineAt != null && now >= m.offlineAt + OFFLINE_DROP_MS);
        if (gone) this.cancelTicket(t, { by: gone.uid!, reason: 'offline' }, true, null, now);
      }
    }
  }

  private afterConfirmChange(table: MmTable, now: number): void {
    if (this.members(table).every(m => m.player.ready)) this.finish(table, now);
    else if (table.confirmDeadline != null && now >= table.confirmDeadline) this.timeout(table, now);
    else this.broadcastSeats(table, now);
  }

  private timeout(table: MmTable, now: number): void {
    for (const id of [...table.tickets]) {
      const t = this.state.tickets[id];
      const notReady = t.members.filter(m => m.uid != null && !m.player.ready);
      if (notReady.length === 0) continue;
      for (const m of t.members) {
        if (m.uid == null) continue;
        const self = notReady.includes(m);
        this.expel(id, m.uid, self ? 'SelfNotReady' : 'MateNotReady', self, now);
      }
      if (t.room) this.effects.push({ kind: 'roomBack', code: t.room });
      delete this.state.tickets[id];
      table.tickets = table.tickets.filter(x => x !== id);
    }
    if (!this.hasHumans(table)) { this.dropTable(table); return; }
    table.strangers = table.strangers.filter(m => m.player.ready);
    this.backToSearch(table, now);
    this.broadcastSeats(table, now);
  }

  private finish(table: MmTable, now: number): void {
    const matchId = newId(this.rand, 'm_');
    const all = this.members(table);
    const seats: SeatInfo[] = all.map((m, i) => ({ seat: i, uid: m.uid, player: { ...m.player, ready: false } }));
    // Bản sao bàn + vé TRƯỚC khi xoá: tạo ván hỏng thì đưa cả bàn về tìm tiếp (K35).
    const restore: MatchRestore = structuredClone({ table, tickets: table.tickets.map(id => this.state.tickets[id]) });
    const waits: MmWait[] = [];
    for (const id of table.tickets) {
      const t = this.state.tickets[id];
      for (const m of t.members) if (m.uid) waits.push({ uid: m.uid, kind: t.room ? 'room' : 'quick', waitMs: t.queuedAt == null ? null : Math.max(0, now - t.queuedAt) });
    }
    const matchKind = table.tickets.some(id => this.state.tickets[id].room != null) ? 'room' : 'quick';
    this.effects.push({ kind: 'createMatch', matchId, seats, restore, matchKind, waits });
    const players = seats.map(s => s.player);
    const msgs: Record<string, MmS2C> = {};
    for (const s of seats) if (s.uid) this.send(s.uid, (msgs[s.uid] = { t: 'match', matchId, players, you: s.seat }));
    for (const id of table.tickets) {
      const t = this.state.tickets[id];
      for (const m of t.members) if (m.uid) this.remember(id, m.uid, msgs[m.uid], now);
      if (t.room) this.effects.push({ kind: 'roomMatched', code: t.room, matchId });
      delete this.state.tickets[id];
    }
    this.dropTable(table);
  }

  /** Ván tạo hỏng trong lần flush đang chạy: Durable Object bỏ các tin 'match' / 'roomMatched' của ván này (K35). */
  readonly failedMatches = new Set<string>();

  /**
   * Tạo ván hỏng sau khi cả bàn đã xác nhận (rà lỗi 02/12 K35, lỗi 3.7 — trước đây mọi người vẫn được báo "ghép xong" rồi
   * vào ván gặp 'notFound'): đưa bàn + vé về như trước lúc xong, cả bàn tìm tiếp ('requeued'), không khoá ai; bỏ kết quả
   * vé đã nhớ cho ván này.
   */
  matchFailed(matchId: string, restore: MatchRestore, now: number): void {
    this.failedMatches.add(matchId);
    for (const t of restore.tickets) {
      this.state.tickets[t.id] = t;
      if (this.results[t.id]) {
        delete this.results[t.id];
        this.changedResults.add(t.id);
      }
    }
    this.state.tables.push(restore.table);
    this.backToSearch(restore.table, now);
    this.broadcastSeats(restore.table, now);
  }

  // ============================================================
  //  KẾT QUẢ VÉ ĐÃ XONG (nối lại bằng vé cũ)
  // ============================================================

  /** Đuổi khỏi màn ghép (vé ticketId xong) và nhớ tin 'expelled' — mức khoá Durable Object điền lúc gửi (delivered). */
  private expel(ticketId: string, uid: string, reason: ExpelReason, violation: boolean, now: number): void {
    this.effects.push({ kind: 'expel', uid, reason, violation });
    this.remember(ticketId, uid, expelledMsg(reason, null), now);
  }

  private remember(ticketId: string, uid: string, msg: MmS2C, now: number): void {
    const r = (this.results[ticketId] ??= { at: now, to: {} });
    r.to[uid] = { msg, sent: false };
    this.changedResults.add(ticketId);
    this.unflushed.push([ticketId, uid]);
  }

  /**
   * Durable Object bắt đầu một lần flush: lấy hết hiệu ứng, cùng các kết quả vé đi kèm (tin 'match' / 'expelled' nằm
   * trong các hiệu ứng đó). Lần flush xong — kể cả khi ném lỗi giữa chừng — thì gọi settle(results).
   */
  takeEffects(): { effects: MmEffect[]; results: [string, string][] } {
    const out = { effects: this.effects, results: this.unflushed };
    this.effects = [];
    this.unflushed = [];
    return out;
  }

  /**
   * Lần flush đã xong. Tin kết quả nào trong đó vẫn chưa gửi được (lần flush ném lỗi trước khi tới lượt — vd tạo ván /
   * ghi vi phạm hỏng) thì từ nay coi như đã gửi: máy nối lại bằng vé cũ nhận lại ĐÚNG tin đã nhớ (replay) thay vì bị im
   * lặng mãi. Tin 'expelled' chưa kịp điền mức khoá thì gửi ban = null; tin 'match' của ván không tạo được thì máy sẽ
   * gặp lỗi 'notFound' khi vào ván (lỗi giữa chừng 3.7 để sau).
   */
  settle(results: [string, string][]): void {
    for (const [id, uid] of results) {
      const slot = this.results[id]?.to[uid];
      if (slot == null || slot.sent) continue;
      slot.sent = true;
      this.changedResults.add(id);
    }
  }

  /**
   * Durable Object vừa gửi tin kết quả cho uid ('match' sau khi tạo ván; 'expelled' sau khi ghi vi phạm, đã kèm mức khoá):
   * nhớ đúng tin đó để gửi lại khi người này nối lại bằng vé cũ. Tin không khớp chỗ nào đang chờ (vd tin gửi lại) thì bỏ qua.
   */
  delivered(uid: string, msg: MmS2C): void {
    for (const [id, r] of Object.entries(this.results)) {
      const slot = r.to[uid];
      if (slot == null || slot.sent || slot.msg.t !== msg.t) continue;
      if (msg.t === 'match' && slot.msg.t === 'match' && slot.msg.matchId !== msg.matchId) continue;
      r.to[uid] = { msg, sent: true };
      this.changedResults.add(id);
      return;
    }
  }

  /**
   * Durable Object vừa thức dậy: nạp lại một kết quả đã lưu. Tin chưa gửi xong lúc lưu thì bỏ — lần gửi đó mất theo lần
   * chạy trước, nối lại thì báo vé không còn như trước giờ.
   */
  restoreResult(ticketId: string, r: MmResult): void {
    for (const uid of Object.keys(r.to)) if (!r.to[uid].sent) delete r.to[uid];
    this.results[ticketId] = r;
  }

  /** Dọn kết quả đã quá RESULT_KEEP_MS. */
  private pruneResults(now: number): void {
    for (const [id, r] of Object.entries(this.results)) {
      if (now < r.at + RESULT_KEEP_MS) continue;
      delete this.results[id];
      this.changedResults.add(id);
    }
  }

  // ============================================================
  //  TIỆN ÍCH
  // ============================================================

  nextWake(): number | null {
    let next: number | null = null;
    const take = (v: number | null | undefined) => { if (v != null && (next == null || v < next)) next = v; };
    for (const t of this.state.tables) {
      if (t.phase === 'search') {
        take(this.free(t) > 0 ? t.nextBotAt : null);
        for (const m of this.members(t)) if (m.offlineAt != null) take(m.offlineAt + OFFLINE_DROP_MS);
      } else {
        take(t.confirmDeadline);
        for (const m of this.members(t)) if (m.uid == null && !m.player.ready) take(t.botReadyAt[m.player.id]);
      }
    }
    // Dọn kết quả vé đã quá hạn (cả trong bộ nhớ lưu) dù không còn ai ghép.
    let oldest: number | null = null;
    for (const r of Object.values(this.results)) if (oldest == null || r.at < oldest) oldest = r.at;
    if (oldest != null) take(oldest + RESULT_KEEP_MS + RESULT_PRUNE_SLACK_MS);
    return next;
  }

  ticketOf(uid: string): MmTicket | null {
    for (const t of Object.values(this.state.tickets)) if (t.members.some(m => m.uid === uid)) return t;
    return null;
  }

  private tableOf(ticketId: string): MmTable | null {
    return this.state.tables.find(t => t.tickets.includes(ticketId)) ?? null;
  }

  private members(table: MmTable): MmMember[] {
    return [...table.tickets.flatMap(id => this.state.tickets[id].members), ...table.strangers];
  }

  private humans(table: MmTable): MmMember[] {
    return this.members(table).filter(m => m.uid != null);
  }

  private hasHumans(table: MmTable): boolean {
    return this.humans(table).length > 0;
  }

  private free(table: MmTable): number {
    return table.size - this.members(table).length;
  }

  private dropTable(table: MmTable): void {
    this.state.tables = this.state.tables.filter(t => t !== table);
  }

  view(table: MmTable, now: number): SeatsView {
    const seats: (OnlinePlayer | null)[] = this.members(table).map(m => m.player);
    while (seats.length < table.size) seats.push(null);
    return {
      tableSize: table.size, seats, phase: table.phase, round: table.round,
      searchStartedAt: table.phase === 'search' ? table.phaseStart : 0, confirmDeadline: table.confirmDeadline, serverTime: now,
    };
  }

  private broadcastSeats(table: MmTable, now: number): void {
    const v = this.view(table, now);
    for (const m of this.humans(table)) this.send(m.uid!, { t: 'seats', seats: v });
  }

  private send(uid: string, msg: MmS2C): void {
    this.effects.push({ kind: 'send', uid, msg });
  }
}

function clampSize(n: number): number {
  return Math.min(MAX_SEATS, Math.max(MIN_SEATS, Math.trunc(Number(n) || MIN_SEATS)));
}

/** Tin 'expelled' kèm mức khoá (Durable Object điền sau khi ghi vi phạm). */
export function expelledMsg(reason: ExpelReason, ban: Ban | null): MmS2C {
  return { t: 'expelled', reason, ban };
}
