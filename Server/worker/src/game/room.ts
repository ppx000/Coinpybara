// Phòng chờ của Lập đội (Durable Object Room, mỗi mã phòng một cái). TypeScript thuần — test được bằng đồng hồ giả.
// Logic chép từ bản phòng trên máy trước đây (LocalRoomService.cs, đã xoá 29/11/2026):
//   • mở phòng 2 ghế, người mở là chủ; chủ phòng đổi số ghế (2–4, không bớt ghế đang có người), thêm / bỏ bot, mời ra;
//   • người vào bằng mã 6 số; bị mời ra thì không vào lại được phòng đó (Kicked); phòng đã xuất phát → Started; hết ghế → Full;
//   • chủ phòng rời → vương miện sang người thật ngồi kế tiếp, có dòng chat hệ thống; không còn người thật → phòng giải tán;
//   • rớt mạng KHÔNG rời phòng (user chốt 30/11/2026): giữ ghế tới khi phòng tự đóng, `online` = false trong tin 'room';
//     khách rớt mạng bị bỏ Sẵn sàng (chủ phòng chưa XUẤT PHÁT được, vẫn mời ra được); chủ phòng rớt quá HOST_AWAY_MS mà
//     còn người thật khác đang kết nối thì vương miện sang người đó; nối lại bằng mã → đúng ghế cũ;
//   • XUẤT PHÁT khi mọi người (trừ chủ) đã sẵn sàng: còn ghế trống → cả phòng sang ghép bàn; đủ ghế → vào ván luôn;
//     rời phòng lúc đã xuất phát → huỷ ghép cả nhóm, mọi người về phòng, người rời không bị khoá;
//   • quá ROOM_TIMEOUT_MS chưa xuất phát thì tự đóng (đang ghép bàn không tính; ghép không thành về lại phòng thì đếm lại).
import { cleanChat } from './chatFilter';
import { ChatLine, RoomS2C, RoomView } from './protocol';
import { roomBot } from './people';
import { Identity, JoinResult, MAX_SEATS, MIN_SEATS, OnlinePlayer, Rand, SeatInfo, newId } from './types';
import { MmMember } from './matchmaker';

export const ROOM_TIMEOUT_MS = 10 * 60_000;
/** Chủ phòng rớt mạng quá bấy lâu (mà còn người thật khác đang kết nối) thì vương miện chuyển (user chốt 30/11/2026). */
export const HOST_AWAY_MS = 60_000;
const MAX_CHAT = 200;

export interface RoomState {
  code: string;
  hostId: string;
  seatCount: number;
  /** Thứ tự = thứ tự ghế: chủ phòng, rồi theo thứ tự vào. Người thật có id = uid. */
  players: OnlinePlayer[];
  /** uid bị mời ra khỏi phòng này. */
  kicked: string[];
  openedAt: number;
  /**
   * Đã bấm XUẤT PHÁT: còn ghế trống thì cả phòng đang ở màn ghép bàn; đủ ghế thì đang tạo ván, phòng sắp giải tán.
   * Đặt ngay lúc bấm ở cả hai nhánh — lần bấm thứ hai bị bỏ qua.
   */
  departed: boolean;
  botSerial: number;
  /** uid người thật đang rớt mạng (không còn kết nối phòng nào) → lúc rớt. Bản lưu cũ không có = mọi người đang kết nối. */
  offline?: Record<string, number>;
  /**
   * Vé ghép bàn của cả phòng sau XUẤT PHÁT (còn ghế trống). Người có ghế nối lại lúc đang ghép thì được gửi lại tin
   * goMatchmaking (rà lỗi 02/12 #15: kết nối chết ngầm đúng lúc chủ XUẤT PHÁT → lỡ tin, kẹt ở Phòng chờ rồi bị khoá oan).
   */
  ticket?: { id: string; size: number };
  /**
   * XUẤT PHÁT đủ ghế: ván đã tạo, phòng còn giữ tới `until` để người lỡ tin goMatch nối lại vẫn được gửi lại (#15).
   * `seats`: uid → ghế.
   */
  goneMatch?: { matchId: string; players: OnlinePlayer[]; seats: Record<string, number>; until: number };
}

/** Phòng đã vào ván (đủ ghế) giữ thêm bấy lâu cho người lỡ tin goMatch nối lại (#15). */
export const GONE_MATCH_KEEP_MS = 60_000;

export type RoomEffect =
  | { kind: 'send'; uid: string; msg: RoomS2C }
  /** Ngắt kết nối của người này (bị mời ra). */
  | { kind: 'drop'; uid: string }
  /** Cả phòng sang ghép bàn: Durable Object gọi Matchmaker.enqueueGroup rồi gửi goMatchmaking cho mọi người. */
  | { kind: 'enqueueGroup'; size: number; members: MmMember[] }
  /** Đủ ghế: tạo ván — làm TRƯỚC các tin goMatch đi sau. */
  | { kind: 'createMatch'; matchId: string; seats: SeatInfo[] }
  /**
   * `uid` vừa rời phòng lúc cả phòng đã XUẤT PHÁT: Durable Object gọi Matchmaker.cancelFor(mã phòng, uid) — huỷ ghép cả
   * nhóm; trả true thì gọi back() để cả phòng về lại phòng.
   */
  | { kind: 'cancelGroup'; uid: string }
  /** Phòng giải tán: xoá trạng thái, đóng mọi kết nối. */
  | { kind: 'close' };

export class RoomLogic {
  effects: RoomEffect[] = [];

  constructor(public state: RoomState, private readonly rand: Rand) {}

  static create(code: string, host: Identity, now: number, rand: Rand): RoomLogic {
    return new RoomLogic({
      code, hostId: host.uid, seatCount: MIN_SEATS, players: [person(host)], kicked: [], openedAt: now, departed: false, botSerial: 0,
    }, rand);
  }

  private get s(): RoomState {
    return this.state;
  }

  private isHost(uid: string): boolean {
    return this.s.hostId === uid;
  }

  private find(id: string): OnlinePlayer | undefined {
    return this.s.players.find(p => p.id === id);
  }

  private humans(): OnlinePlayer[] {
    return this.s.players.filter(p => !p.isBot);
  }

  private isOnline(p: OnlinePlayer): boolean {
    return p.isBot || this.s.offline?.[p.id] == null;
  }

  /** Người thật đang kết nối, theo thứ tự ghế. */
  private onlineHumans(): OnlinePlayer[] {
    return this.humans().filter(p => this.isOnline(p));
  }

  private emptySeats(): number {
    return Math.max(0, this.s.seatCount - this.s.players.length);
  }

  // ============================================================
  //  VÀO / RA
  // ============================================================

  /** Kết nối vào phòng (cả lần nối lại: người đã có ghế — kể cả đang rớt mạng — nhận lại đúng ghế, cả phòng được báo). */
  join(who: Identity, rejoin = false): JoinResult {
    const g = this.s.goneMatch;
    if (g) {
      // Phòng đã vào ván (#15): người có ghế lỡ tin goMatch → gửi lại; người khác → phòng đã xuất phát.
      const seat = g.seats[who.uid];
      if (seat == null) {
        this.send(who.uid, { t: 'joined', result: 'Started' });
        return 'Started';
      }
      this.send(who.uid, { t: 'joined', result: 'Ok' });
      this.send(who.uid, { t: 'goMatch', matchId: g.matchId, players: g.players, you: seat });
      return 'Ok';
    }
    if (this.find(who.uid)) {
      if (this.s.offline) delete this.s.offline[who.uid];
      this.send(who.uid, { t: 'joined', result: 'Ok' });
      this.broadcastRoom();
      // Nối lại lúc cả phòng đang ghép bàn (#15): gửi lại vé để máy vào màn ghép, xác nhận kịp giờ.
      if (this.s.departed && this.s.ticket) {
        this.send(who.uid, { t: 'goMatchmaking', ticketId: this.s.ticket.id, tableSize: this.s.ticket.size });
      }
      return 'Ok';
    }
    // Kết nối NỐI LẠI (máy đánh dấu rejoin) của người không còn ghế: không cho vào như người mới (rà lỗi 02/12 #49 — kết nối
    // đang nối lại tới sau lệnh rời phòng bằng HTTP, để lại "ghế ma").
    if (rejoin) {
      this.send(who.uid, { t: 'joined', result: 'NotFound' });
      return 'NotFound';
    }
    let r: JoinResult = 'Ok';
    if (this.s.kicked.includes(who.uid)) r = 'Kicked';
    else if (this.s.departed) r = 'Started';
    else if (this.emptySeats() <= 0) r = 'Full';
    this.send(who.uid, { t: 'joined', result: r });
    if (r !== 'Ok') return r;
    this.s.players.push(person(who));
    this.broadcastRoom();
    return 'Ok';
  }

  /**
   * Mất kết nối phòng (Durable Object gọi khi người đó không còn kết nối nào): KHÔNG rời phòng (user chốt 30/11/2026) —
   * giữ ghế, `online` = false. Khách bị bỏ Sẵn sàng (trừ lúc đang ghép bàn: về phòng thì đằng nào cũng bỏ). true = có đổi.
   */
  disconnect(uid: string, now: number): boolean {
    const p = this.find(uid);
    if (p == null || p.isBot || !this.isOnline(p)) return false;
    (this.s.offline ??= {})[uid] = now;
    if (!this.s.departed && !this.isHost(uid)) p.ready = false;
    this.broadcastRoom();
    return true;
  }

  /** Bấm RỜI PHÒNG. Rời lúc cả phòng đã XUẤT PHÁT: huỷ ghép cả nhóm, mọi người về phòng, người rời không bị khoá. */
  leave(uid: string): void {
    if (this.s.goneMatch) return;   // phòng đã vào ván, chỉ còn chờ giải tán (#15)
    const p = this.find(uid);
    if (p == null) return;
    this.s.players = this.s.players.filter(x => x !== p);
    if (this.s.offline) delete this.s.offline[uid];
    if (this.s.departed) this.effects.push({ kind: 'cancelGroup', uid });
    if (this.humans().length === 0) { this.effects.push({ kind: 'close' }); return; }
    if (this.isHost(uid)) {
      const next = this.onlineHumans()[0] ?? this.humans()[0];
      this.s.hostId = next.id;
      next.ready = false;
      this.chatAll({ whoId: null, who: null, text: `${p.name} đã rời phòng. ${next.name} giờ là chủ phòng.`, system: true });
    }
    this.broadcastRoom();
  }

  // ============================================================
  //  CHỦ PHÒNG
  // ============================================================

  setSeatCount(uid: string, count: number): void {
    if (!this.isHost(uid) || this.s.departed) return;
    const n = Math.min(MAX_SEATS, Math.max(MIN_SEATS, Math.trunc(Number(count) || 0)));
    if (n < this.s.players.length || n === this.s.seatCount) return;   // không đóng được ghế đang có người
    this.s.seatCount = n;
    this.broadcastRoom();
  }

  addBot(uid: string): void {
    if (!this.isHost(uid) || this.s.departed || this.emptySeats() <= 0) return;
    this.s.players.push(roomBot(this.s.botSerial++, this.rand));
    this.broadcastRoom();
  }

  removeBot(uid: string, botId: string): void {
    if (!this.isHost(uid) || this.s.departed) return;
    const p = this.find(botId);
    if (p == null || !p.isBot) return;
    this.s.players = this.s.players.filter(x => x !== p);
    this.broadcastRoom();
  }

  kick(uid: string, target: string): void {
    if (!this.isHost(uid) || this.s.departed) return;
    const p = this.find(target);
    if (p == null || p.isBot || p.id === this.s.hostId) return;
    this.s.players = this.s.players.filter(x => x !== p);
    if (this.s.offline) delete this.s.offline[p.id];
    this.s.kicked.push(p.id);
    this.send(p.id, { t: 'closed', reason: 'Kicked' });
    this.effects.push({ kind: 'drop', uid: p.id });
    this.broadcastRoom();
  }

  /** Bấm XUẤT PHÁT lúc này có tác dụng không: là chủ phòng, chưa xuất phát, mọi khách đã sẵn sàng. */
  canStart(uid: string): boolean {
    return this.isHost(uid) && !this.s.departed && !this.s.players.some(p => p.id !== this.s.hostId && !p.ready);
  }

  start(uid: string, now: number): void {
    if (!this.canStart(uid)) return;
    // Đặt cờ NGAY, ở cả hai nhánh (lỗi 3.5): lần bấm thứ hai dừng ở canStart, không ra hai ván / hai vé.
    this.s.departed = true;
    if (this.emptySeats() > 0) {
      this.effects.push({
        kind: 'enqueueGroup', size: this.s.seatCount,
        members: this.s.players.map(p => ({ uid: p.isBot ? null : p.id, player: { ...p } })),
      });
      return;
    }
    const matchId = newId(this.rand, 'm_');
    const seats: SeatInfo[] = this.s.players.map((p, i) => ({ seat: i, uid: p.isBot ? null : p.id, player: { ...p, ready: false } }));
    this.effects.push({ kind: 'createMatch', matchId, seats });
    const players = seats.map(x => x.player);
    for (const x of seats) if (x.uid) this.send(x.uid, { t: 'goMatch', matchId, players, you: x.seat });
    // Giữ phòng thêm GONE_MATCH_KEEP_MS cho người lỡ tin goMatch (#15), rồi giải tán (tick).
    const bySeat: Record<string, number> = {};
    for (const x of seats) if (x.uid) bySeat[x.uid] = x.seat;
    this.s.goneMatch = { matchId, players, seats: bySeat, until: now + GONE_MATCH_KEEP_MS };
  }

  /** Vé ghép bàn của cả phòng vừa xếp xong (Durable Object gọi sau Matchmaker.enqueueGroup) — để gửi lại khi nối lại (#15). */
  setTicket(id: string, size: number): void {
    if (this.s.departed && this.s.goneMatch == null) this.s.ticket = { id, size };
  }

  /** Ghép bàn không thành / huỷ ghép: về lại phòng, đếm lại 10 phút. */
  back(now: number): void {
    if (!this.s.departed || this.s.goneMatch) return;
    this.s.departed = false;
    delete this.s.ticket;
    this.s.openedAt = now;
    for (const p of this.s.players) if (p.id !== this.s.hostId && !p.isBot) p.ready = false;
    for (const p of this.humans()) this.send(p.id, { t: 'back' });
    this.broadcastRoom();
  }

  /** Nhóm của phòng đã vào ván (Matchmaker báo): phòng giải tán. */
  matched(): void {
    this.effects.push({ kind: 'close' });
  }

  // ============================================================
  //  MỌI NGƯỜI
  // ============================================================

  setReady(uid: string, ready: boolean): void {
    const p = this.find(uid);
    if (p == null || this.isHost(uid) || this.s.departed || p.ready === ready) return;
    p.ready = ready;
    this.broadcastRoom();
  }

  chat(uid: string, text: unknown): void {
    const p = this.find(uid);
    if (p == null) return;
    // Làm sạch + lọc từ cấm như chat Thế giới (user chốt 29/11/2026).
    const t = cleanChat(text, MAX_CHAT);
    if (t == null) return;
    this.chatAll({ whoId: p.id, who: p.name, text: t, system: false });
  }

  tick(now: number): void {
    if (this.s.goneMatch) {
      if (now >= this.s.goneMatch.until) this.effects.push({ kind: 'close' });
      return;
    }
    if (!this.s.departed && now >= this.s.openedAt + ROOM_TIMEOUT_MS) {
      for (const p of this.humans()) this.send(p.id, { t: 'closed', reason: 'Timeout' });
      this.effects.push({ kind: 'close' });
      return;
    }
    const crown = this.crownDueAt();
    if (crown != null && now >= crown) this.moveCrown();
  }

  /**
   * Lúc vương miện phải chuyển: chủ phòng đang rớt mạng + HOST_AWAY_MS, khi còn người thật khác đang kết nối và chưa xuất
   * phát; null = không. Có thể đã qua (người khác vừa nối lại khi chủ đã vắng quá lâu) — hẹn giờ chạy ngay.
   */
  private crownDueAt(): number | null {
    const since = this.s.offline?.[this.s.hostId];
    if (since == null || this.s.departed || !this.onlineHumans().some(p => p.id !== this.s.hostId)) return null;
    return since + HOST_AWAY_MS;
  }

  /** Vương miện sang người thật đang kết nối ngồi kế tiếp. Chủ cũ giữ ghế, thành người thường (chưa sẵn sàng). */
  private moveCrown(): void {
    const old = this.find(this.s.hostId)!;
    const next = this.onlineHumans().find(p => p.id !== old.id)!;
    this.s.hostId = next.id;
    next.ready = false;
    old.ready = false;
    this.chatAll({ whoId: null, who: null, text: `${old.name} mất kết nối. ${next.name} giờ là chủ phòng.`, system: true });
    this.broadcastRoom();
  }

  /** Hẹn giờ kế tiếp: phòng tự đóng (10 phút), hoặc chuyển vương miện — cái nào sớm hơn. Đang ghép bàn thì không có. */
  nextWake(): number | null {
    if (this.s.goneMatch) return this.s.goneMatch.until;
    if (this.s.departed) return null;
    const close = this.s.openedAt + ROOM_TIMEOUT_MS;
    const crown = this.crownDueAt();
    return crown == null ? close : Math.min(close, crown);
  }

  /**
   * Máy chủ vừa cập nhật (mã deploy khác — src/game/deploy.ts; user chốt 30/11/2026): báo mọi người 'closed' lý do
   * 'Update' rồi giải tán phòng.
   */
  closeForUpdate(): void {
    for (const p of this.humans()) this.send(p.id, { t: 'closed', reason: 'Update' });
    this.effects.push({ kind: 'close' });
  }

  view(): RoomView {
    return {
      code: this.s.code, hostId: this.s.hostId, seatCount: this.s.seatCount,
      players: this.s.players.map(p => ({ ...p, online: this.isOnline(p) })),
    };
  }

  private broadcastRoom(): void {
    const room = this.view();
    for (const p of this.humans()) this.send(p.id, { t: 'room', room });
  }

  private chatAll(line: ChatLine): void {
    for (const p of this.humans()) this.send(p.id, { t: 'chat', line });
  }

  private send(uid: string, msg: RoomS2C): void {
    this.effects.push({ kind: 'send', uid, msg });
  }
}

function person(who: Identity): OnlinePlayer {
  return { id: who.uid, name: who.name, characterId: who.characterId, isBot: false, ready: false };
}
