// Ghép bàn (Durable Object Matchmaker, một cái chung). TypeScript thuần — test được bằng đồng hồ giả.
// Làm theo bản giả Assets/Scripts/Online/LocalMatchmakingService.cs, thay "người lạ giả" bằng người thật + bot giấu kín:
//   • vé vào bàn cùng cỡ còn đủ ghế cho cả nhóm (nhóm từ Phòng chờ luôn ngồi cùng bàn), không có thì mở bàn mới;
//   • bàn tìm người thật BOT_AFTER_MS (30 s, user chốt 28/11); chưa đủ thì bot giấu kín vào lần lượt từng ghế;
//   • đủ người thì đếm CONFIRM_MS (15 s). Ai cũng sẵn sàng → mở ván. Hết giờ: người thật chưa bấm bị khoá ghép trận
//     (SelfNotReady), người cùng nhóm với họ về (MateNotReady, không bị khoá), các nhóm còn lại ghép tiếp (requeued).
import { Ban } from './bans';
import { MmS2C, SeatsView } from './protocol';
import { stranger } from './people';
import { ExpelReason, Identity, MAX_SEATS, MIN_SEATS, OnlinePlayer, Rand, SeatInfo, newId, randInt } from './types';

export const BOT_AFTER_MS = 30_000;
export const BOT_GAP_MS = 1_500;
export const CONFIRM_MS = 15_000;

export interface MmMember {
  /** null = bot (bot của phòng). */
  uid: string | null;
  player: OnlinePlayer;
}

export interface MmTicket {
  id: string;
  size: number;
  /** Mã phòng nếu nhóm đi từ Phòng chờ. */
  room: string | null;
  members: MmMember[];
}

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
  | { kind: 'createMatch'; matchId: string; seats: SeatInfo[] }
  /** Nhóm từ phòng ghép không thành / huỷ: phòng mở lại. */
  | { kind: 'roomBack'; code: string }
  /** Nhóm từ phòng đã vào ván: phòng giải tán. */
  | { kind: 'roomMatched'; code: string };

export class Matchmaker {
  effects: MmEffect[] = [];

  constructor(public state: MmState, private readonly rand: Rand) {}

  static empty(rand: Rand): Matchmaker {
    return new Matchmaker({ tickets: {}, tables: [] }, rand);
  }

  // ============================================================
  //  VÀO / RA
  // ============================================================

  /** Ghép nhanh một mình. Đang có vé thì huỷ vé cũ trước. */
  queue(me: Identity, size: number, now: number): string {
    this.leaveSilently(me.uid, now);
    const t: MmTicket = {
      id: newId(this.rand, 't_'), size: clampSize(size), room: null,
      members: [{ uid: me.uid, player: { id: me.uid, name: me.name, characterId: me.characterId, isBot: false, ready: false } }],
    };
    this.state.tickets[t.id] = t;
    this.send(me.uid, { t: 'queued', ticketId: t.id, tableSize: t.size, group: t.members.map(m => m.player) });
    this.place(t, now);
    return t.id;
  }

  /** Nhóm từ Phòng chờ (phòng gọi). Người trong nhóm kết nối sau rồi gửi join(ticketId). */
  enqueueGroup(code: string, size: number, members: MmMember[], now: number): string {
    for (const m of members) if (m.uid) this.leaveSilently(m.uid, now);
    const t: MmTicket = {
      id: newId(this.rand, 't_'), size: clampSize(size), room: code,
      members: members.map(m => ({ uid: m.uid, player: { ...m.player, ready: false } })),
    };
    this.state.tickets[t.id] = t;
    this.place(t, now);
    return t.id;
  }

  /** Người trong nhóm phòng kết nối vào màn ghép. false = không có trong vé đó. */
  join(uid: string, ticketId: string, now: number): boolean {
    const t = this.state.tickets[ticketId];
    if (t == null || !t.members.some(m => m.uid === uid)) return false;
    this.send(uid, { t: 'queued', ticketId: t.id, tableSize: t.size, group: t.members.map(m => m.player) });
    const table = this.tableOf(t.id);
    if (table) this.send(uid, { t: 'seats', seats: this.view(table, now) });
    return true;
  }

  ready(uid: string, now: number): void {
    const t = this.ticketOf(uid);
    const table = t ? this.tableOf(t.id) : null;
    if (t == null || table == null || table.phase !== 'confirm') return;
    const m = t.members.find(x => x.uid === uid)!;
    if (m.player.ready) return;
    m.player.ready = true;
    this.afterConfirmChange(table, now);
  }

  /** Huỷ chủ động — không tính vi phạm. Đi từ phòng thì cả nhóm về lại phòng. */
  cancel(uid: string, now: number): void {
    const t = this.ticketOf(uid);
    if (t == null) return;
    for (const m of t.members) if (m.uid) this.send(m.uid, { t: 'cancelled' });
    if (t.room) this.effects.push({ kind: 'roomBack', code: t.room });
    this.removeTicket(t, now);
  }

  /** Bị đẩy khỏi màn ghép ngoài ý muốn: rời hàng chờ VÀ tính một lần vi phạm (user chốt 27/11). */
  abandon(uid: string, now: number): void {
    const t = this.ticketOf(uid);
    if (t == null) return;
    this.effects.push({ kind: 'expel', uid, reason: 'SelfNotReady', violation: true });
    for (const m of t.members) if (m.uid && m.uid !== uid) this.effects.push({ kind: 'expel', uid: m.uid, reason: 'MateNotReady', violation: false });
    if (t.room) this.effects.push({ kind: 'roomBack', code: t.room });
    this.removeTicket(t, now);
  }

  /** Mất kết nối: đang tìm thì coi như huỷ; đang đếm xác nhận thì để nguyên — hết giờ mà chưa bấm thì bị tính như mọi người. */
  disconnect(uid: string, now: number): void {
    const t = this.ticketOf(uid);
    const table = t ? this.tableOf(t.id) : null;
    if (t == null || table?.phase === 'confirm') return;
    this.cancel(uid, now);
  }

  private leaveSilently(uid: string, now: number): void {
    const t = this.ticketOf(uid);
    if (t) this.removeTicket(t, now);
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
        round: 1, nextBotAt: now + BOT_AFTER_MS, confirmDeadline: null, botReadyAt: {},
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
    table.nextBotAt = now + BOT_AFTER_MS;
    for (const m of this.members(table)) m.player.ready = false;
    for (const m of this.humans(table)) this.send(m.uid!, { t: 'requeued' });
    if (this.free(table) === 0) this.startConfirm(table, now);
  }

  tick(now: number): void {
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
        this.effects.push({ kind: 'expel', uid: m.uid, reason: self ? 'SelfNotReady' : 'MateNotReady', violation: self });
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
    this.effects.push({ kind: 'createMatch', matchId, seats });
    const players = seats.map(s => s.player);
    seats.forEach(s => { if (s.uid) this.send(s.uid, { t: 'match', matchId, players, you: s.seat }); });
    for (const id of table.tickets) {
      const t = this.state.tickets[id];
      if (t.room) this.effects.push({ kind: 'roomMatched', code: t.room });
      delete this.state.tickets[id];
    }
    this.dropTable(table);
  }

  // ============================================================
  //  TIỆN ÍCH
  // ============================================================

  nextWake(): number | null {
    let next: number | null = null;
    const take = (v: number | null | undefined) => { if (v != null && (next == null || v < next)) next = v; };
    for (const t of this.state.tables) {
      if (t.phase === 'search') take(this.free(t) > 0 ? t.nextBotAt : null);
      else {
        take(t.confirmDeadline);
        for (const m of this.members(t)) if (m.uid == null && !m.player.ready) take(t.botReadyAt[m.player.id]);
      }
    }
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
