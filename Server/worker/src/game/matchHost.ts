// Bộ điều phối MỘT ván online (chạy trong Durable Object Match). TypeScript thuần — test được bằng đồng hồ giả.
//
// Giống GameManager phía Unity nhưng không có hoạt ảnh: phát sự kiện của lõi luật cho mọi máy, hẹn giờ (người thật nghĩ
// trong DECISION_MS sau khi hoạt ảnh xong; bot nghĩ botThinkMs), hết giờ thì tự làm hộ, ghế bot / rớt mạng / đã rời
// thì BotBrain quyết định.
//
// Đầu ván có hai giai đoạn trước lõi luật:
//   1. Chờ load: mọi người thật báo 'loaded' (thanh Loading dừng ở 80% chờ), tối đa LOAD_WAIT_MS — quá thì bắt đầu luôn.
//   2. Bốc thẻ chọn lượt (HANDOFF_Coinpybara_BocTheChonLuot): n thẻ úp số 1..n (chia theo hạt giống), mọi người chọn cùng
//      lúc trong DRAW_PICK_MS (tính sau đệm DRAW_LEAD_MS kể từ tin 'draw', để máy kịp mở pop-up), ai tới trước được thẻ;
//      cả bàn chọn xong hoặc hết giờ thì lật. Người bốc số 1 đi đầu, rồi theo vòng bàn: lõi luật tạo SAU khi lật, với
//      seats xoay cho người đó đứng đầu.
//
// Lưu trữ: cấu hình + lượt bốc thẻ + chuỗi lệnh (+ trạng thái máy ngẫu nhiên của bot). Thức dậy thì phát lại chuỗi lệnh
// để dựng ván — lõi luật tất định nên ra đúng y ván cũ. Ván mang phiên bản luật khác (src/game/version.ts), hoặc phát lại
// hỏng giữa chừng (MatchHost.restore), thì không dùng tiếp được: Durable Object báo "đã kết thúc do cập nhật" và xoá.
//
// Ván MỘT NGƯỜI (mode 'solo' — Chơi với máy, Hướng dẫn; HANDOFF_Coinpybara_LuatChayMayChu mục 4.1) chạy theo nhịp máy khách:
//   • bot quyết NGAY: chạy lõi một mạch tới chỗ đầu tiên cần người thật, gửi cả loạt sự kiện trong một tin 'ev';
//   • không hạn chót ở máy chủ: đồng hồ đặt giá / tung / Chợ đen chạy ở Unity, hết giờ Unity tự gửi lệnh (được đặt cờ timeout);
//   • có chờ load như ván online (từ Phụ lục 64: bốc thẻ khi app báo loaded, quá 60 s thì vào luôn); Chơi với máy vẫn bốc thẻ y như online (bot chọn THẬT ở 0,5–2,5 s, hết 5 s máy chủ chọn hộ — hẹn giờ
//     chỉ trong lúc bốc, user chốt 29/11/2026), Hướng dẫn không bốc — người chơi đi trước;
//   • rớt mạng thì ván đứng chờ; không ghi "ván đang chơi", không khoá ghép; 1 giờ không có lệnh nào thì xoá (user chốt
//     29/11/2026), ván xong giữ SOLO_KEEP_ENDED_MS.
import { BotBrain, Command, CommandKind, MatchConfig, MatchEngine, MatchEvent, PairRules, Pending, Rng, matchConfig } from '../rules';
import { staleDeploy } from './deploy';
import { DECISION_MS, DRAW_LEAD_MS, DRAW_PICK_MS, DRAW_REVEAL_MS, botThinkMs, drawBotMs, jailMs, presentationMs } from './pacing';
import { BotAsk, DrawView, MatchRank, MatchResult, MatchS2C, SeatView, TurnInfo } from './protocol';
import { SnapshotPlayer, snapshotPlayers, takeSnapshot } from './snapshot';
import { tutorialBotBid, tutorialConfig, tutorialLevel } from './tutorial';
import { OnlinePlayer, Rand, SeatInfo, randInt } from './types';
import { RULES_VERSION } from './version';

export interface MatchRecord {
  matchId: string;
  seed: number;
  /** seats[i].seat = i = id ghế trong lõi luật, theo vòng bàn. */
  seats: SeatInfo[];
  createdAt: number;
  /** 'online' (mặc định — bản ghi cũ không có trường này) hoặc 'solo' (một người thật, ghế 0). */
  mode?: 'online' | 'solo';
  /** Ván Hướng dẫn: số màn (chỉ khi solo). */
  tutorial?: number | null;
  /** Phiên bản luật lúc tạo ván (src/game/version.ts). Bản ghi cũ không có = 1. */
  rulesVersion?: number;
  /**
   * Thống kê (src/game/stats.ts statMode): ván online đi từ Ghép nhanh ('quick') hay từ Phòng chờ ('room' — vé có mã phòng, hoặc phòng đủ người
   * mở ván thẳng). Chỉ để ghi sự kiện; bản ghi cũ không có = 'quick'.
   */
  kind?: 'quick' | 'room';
  /**
   * Số xu Cặp bảo vật của ván (MatchDO.init chép từ cấu hình đang chạy lúc tạo — đổi trên trang quản trị không ảnh hưởng ván đang chơi,
   * phát lại lệnh vẫn ra đúng). null / vắng = tắt cơ chế (Hướng dẫn, bản ghi cũ).
   */
  pairs?: PairRules | null;
}

interface Due {
  at: number;
  /**
   * 'load' = ván mới, đang chờ mọi người thật load xong (tối đa LOAD_WAIT_MS);
   * 'draw' = đang bốc thẻ (lúc bot kế tiếp chọn hoặc hết giờ chọn);
   * 'deadline' = hạn chót của người thật; 'bot' = lúc bot gửi lệnh.
   */
  kind: 'load' | 'draw' | 'deadline' | 'bot';
  /**
   * Chỉ có khi kind = 'bot' và bot đang làm hộ một người thật RỚT MẠNG (không phải đã Rời ván): hạn chót lẽ ra của người
   * đó. Nối lại trước giờ này thì người đó giành lại lượt, đồng hồ chạy tiếp tới đúng hạn này (connect). Bản lưu cũ
   * không có trường này: bot làm nốt như trước.
   */
  humanAt?: number;
}

/** Ván mới chờ người thật load xong (thanh Loading dừng ở 80%) tối đa bấy lâu; ai chưa xong thì kệ, ván vẫn bắt đầu. */
export const LOAD_WAIT_MS = 60_000;

/** Giai đoạn bốc thẻ chọn lượt. */
export interface DrawSaved {
  /** picks[ghế] = vị trí thẻ (0 = trái nhất) ghế đó đã chọn; null = chưa chọn. */
  picks: (number | null)[];
  /** Lúc bot ở ghế đó chọn (null = không phải bot / đã chọn). */
  botAt: (number | null)[];
  deadline: number;
  /** Lúc lật (null = chưa lật). Đã lật thì lõi luật đã tạo. */
  revealedAt: number | null;
}

export interface MatchSaved {
  rec: MatchRecord;
  /** Ghế người thật đã báo load xong. */
  loaded: number[];
  draw: DrawSaved | null;
  cmds: Command[];
  botRng: number;
  left: number[];
  /** `leftAt[i]` = số sự kiện đã phát lúc ghế `left[i]` bấm Rời ván (nhiệm vụ / thành tựu chỉ tính tới đó — economy/matchStats.ts). Bản lưu cũ không có = 0. */
  leftAt?: number[];
  due: Due | null;
  endedAt: number | null;
  /** Ván một người: lệnh gần nhất, lần kiểm bỏ dở kế tiếp, đã bỏ (Rời ván / quá 1 giờ) chờ xoá. */
  lastActivity?: number;
  idleCheckAt?: number;
  abandoned?: boolean;
  /** Mã bản deploy lúc ghi (src/game/deploy.ts) — Durable Object điền khi lưu. Bản lưu cũ không có = bản deploy khác. */
  deploy?: string;
}

/** Tin cần gửi: 'all' = mọi người đang kết nối, số = người ở ghế đó. */
export interface MatchOut {
  to: 'all' | number;
  msg: MatchS2C;
}

/**
 * Giữ ván online đã xong thêm bấy lâu để người vắng lúc ván xong (rớt mạng / tắt game) mở lại game còn biết ván đã kết
 * thúc (/v1/me vẫn trả matchId, /resume trả ended = true). Hết hạn thì gỡ "ván đang chơi" của mọi ghế rồi xoá (matchDO.alarm).
 */
export const KEEP_ENDED_MS = 24 * 3600_000;

/** Ván một người: không có lệnh nào trong bấy lâu thì coi như bỏ dở và xoá (user chốt 29/11/2026: 1 giờ). */
export const SOLO_IDLE_MS = 3600_000;
/** Ván một người đã xong: giữ thêm bấy lâu (đủ cho người vừa rớt mạng nối lại xem màn thắng) rồi xoá. */
export const SOLO_KEEP_ENDED_MS = 10 * 60_000;
/** Chặn vòng lặp bot chạy một mạch (ván bình thường cần vài trăm bước cả ván). */
const SOLO_MAX_BOT_STEPS = 5_000;

const COMMAND_KINDS: readonly CommandKind[] = ['Bid', 'Pass', 'Roll', 'Flip', 'ChooseOpponent', 'ChooseRelic', 'OfferBuy'];

/** Số trên n thẻ theo vị trí: numbers[vị trí] ∈ 1..n, không trùng — xáo Fisher–Yates bằng luồng ngẫu nhiên riêng của ván. */
export function drawNumbers(seed: number, n: number): number[] {
  const nums = Array.from({ length: n }, (_, i) => i + 1);
  const r = new Rng(Rng.derive(seed, 0xd7a));
  for (let i = n - 1; i > 0; i--) {
    const j = r.next(i + 1);
    [nums[i], nums[j]] = [nums[j], nums[i]];
  }
  return nums;
}

/** Thứ tự lượt cả ván: bắt đầu từ ghế `first`, rồi theo vòng bàn (không theo các số 2, 3, 4). */
export function turnOrder(first: number, n: number): number[] {
  return Array.from({ length: n }, (_, i) => (first + i) % n);
}

export class MatchHost {
  readonly rec: MatchRecord;
  /** Mọi sự kiện từ đầu ván — số thứ tự = vị trí trong mảng. Rỗng cho tới lúc lật thẻ. */
  readonly events: MatchEvent[] = [];
  readonly cmds: Command[] = [];
  /** Ghế đã bấm Rời ván, theo thứ tự rời. */
  readonly left: number[] = [];
  /** Song song với `left`: số sự kiện đã phát lúc từng ghế rời. */
  readonly leftAt: number[] = [];
  readonly online = new Set<number>();
  /** Tin cần gửi đi sau mỗi thao tác — Durable Object lấy ra rồi gửi (test thì đọc trực tiếp). */
  out: MatchOut[] = [];
  /**
   * Vừa hết ván ở thao tác này. Durable Object gỡ "ván đang chơi" CHỈ của người đang kết nối (onlineUids); người vắng giữ
   * lại tới khi mở lại game (/resume hoặc nối vào ván) hoặc tới lúc ván bị xoá sau KEEP_ENDED_MS.
   */
  justEnded = false;

  private eng: MatchEngine | null = null;
  private readonly loaded = new Set<number>();
  private draw: DrawSaved | null = null;
  private readonly numbers: number[];
  /** Ghế đang ở tù theo các sự kiện đã phát — để ước thời gian hoạt ảnh lồng giam (pacing.jailMs). */
  private readonly jailed = new Set<number>();
  private botRng: Rng;
  private due: Due | null = null;
  private endedAt: number | null = null;
  private result: MatchResult | null = null;
  private lastActivity = 0;
  private idleCheckAt = 0;
  private abandoned = false;
  /** Xu / bảo vật / trạng thái lúc mở lõi luật (trước sự kiện số 0). Không lưu: dựng lại cùng lõi. */
  private startPlayers: SnapshotPlayer[] | null = null;
  /** Ván một người: mọi lần bot quyết định (Unity diễn cảnh bot nghĩ). Không lưu: phát lại lệnh là ra. */
  private readonly asks: BotAsk[] = [];

  private constructor(rec: MatchRecord, private readonly rand: Rand) {
    this.rec = rec;
    this.numbers = drawNumbers(rec.seed, rec.seats.length);
    this.botRng = new Rng(Rng.derive(rec.seed, 0xb07));
  }

  /** Lõi luật — chỉ có sau khi lật thẻ. */
  get engine(): MatchEngine {
    if (this.eng == null) throw new Error(`Ván ${this.rec.matchId} chưa bốc thẻ xong — chưa có lõi luật.`);
    return this.eng;
  }

  /** Ván một người (Chơi với máy / Hướng dẫn). */
  get solo(): boolean {
    return this.rec.mode === 'solo';
  }

  /**
   * Bản lưu không dùng tiếp được: mang phiên bản luật khác bản đang chạy (không phát lại được), hoặc ghi ở bản deploy
   * khác `deploy` (user chốt 30/11/2026: mỗi lần deploy xoá mọi ván đang chơi, không ghi nhận — src/game/deploy.ts).
   */
  static outdated(saved: MatchSaved, deploy: string): boolean {
    return (saved.rec.rulesVersion ?? 1) !== RULES_VERSION || staleDeploy(saved.deploy, deploy);
  }

  /**
   * Dựng lại ván từ bản lưu cho Durable Object — KHÔNG BAO GIỜ ném lỗi (lỗi 6.4). Không dùng được thì trả lý do:
   * 'version' (phiên bản luật khác), 'deploy' (bản deploy khác), 'replay' (phát lại chuỗi lệnh hỏng — vd đổi luật / kịch
   * bản Hướng dẫn mà quên tăng RULES_VERSION; kèm lỗi để ghi log). Cả ba đều xử như ván lỗi thời: báo 'outdated', gỡ
   * "ván đang chơi", xoá — thay vì hẹn giờ / /resume ném lỗi mãi.
   */
  static restore(saved: MatchSaved, deploy: string, rand: Rand): { host: MatchHost } | { host: null; reason: 'version' | 'deploy' | 'replay'; error?: unknown } {
    if ((saved.rec.rulesVersion ?? 1) !== RULES_VERSION) return { host: null, reason: 'version' };
    if (staleDeploy(saved.deploy, deploy)) return { host: null, reason: 'deploy' };
    try {
      return { host: MatchHost.load(saved, rand) };
    } catch (error) {
      return { host: null, reason: 'replay', error };
    }
  }

  /**
   * Mở ván mới. Online: chờ người thật load xong (tối đa LOAD_WAIT_MS) rồi mới bốc thẻ.
   * Solo: Hướng dẫn vào thẳng lõi luật, người chơi đi trước. Chơi với máy cũng chờ 'loaded' rồi mới bốc thẻ (user báo
   * 30/11/2026 "gần như chưa lần nào chọn được thẻ": trước đây bốc ngay lúc tạo ván — 5 s chọn thẻ trôi hết trong lúc máy
   * còn nối mạng, dựng sân, dựng người chơi; bảng bốc thẻ hiện ra thì máy đã chọn xong, hết giờ máy chủ chọn hộ). Máy gửi
   * 'loaded' đúng lúc sân dựng xong, ngay trước khi mở bảng bốc thẻ (GameManager.ServerMatchFlow).
   */
  static create(rec: MatchRecord, now: number, rand: Rand): MatchHost {
    if (rec.rulesVersion == null) rec.rulesVersion = RULES_VERSION;
    const h = new MatchHost(rec, rand);
    if (h.solo) {
      h.lastActivity = now;
      h.idleCheckAt = now + SOLO_IDLE_MS;
      if (rec.tutorial != null) {
        h.createEngine(h.rec.seats.map(s => s.seat));
        h.runBots();
        h.out.push({ to: 'all', msg: { t: 'ev', from: 0, events: h.events, asks: h.asksFrom(0), turn: h.turn(), serverTime: now } });
        h.checkOver(now);
      } else h.due = { at: now + LOAD_WAIT_MS, kind: 'load' };
      return h;
    }
    h.due = { at: now + LOAD_WAIT_MS, kind: 'load' };
    if (h.allHumansLoaded()) h.startDraw(now);
    return h;
  }

  /** Dựng lại ván từ bản lưu (phát lại chuỗi lệnh). Không sinh tin nhắn. */
  static load(saved: MatchSaved, rand: Rand): MatchHost {
    const h = new MatchHost(saved.rec, rand);
    for (const s of saved.loaded) h.loaded.add(s);
    h.draw = saved.draw;
    const tutorial = h.solo && h.rec.tutorial != null;
    if (tutorial || h.draw?.revealedAt != null) {
      h.createEngine(tutorial ? h.rec.seats.map(s => s.seat) : turnOrder(h.firstSeat(), h.rec.seats.length));
      for (const c of saved.cmds) {
        h.noteBotAsk(c);
        const r = h.engine.submit(c);
        if (!r.ok) throw new Error(`Phát lại ván ${saved.rec.matchId} hỏng ở lệnh ${Command.toString(c)}: ${r.error}`);
        h.cmds.push(c);
        h.events.push(...h.engine.takeEvents());
      }
      jailMs(h.events, h.jailed);
    }
    h.botRng = new Rng(saved.botRng);
    h.left.push(...saved.left);
    h.leftAt.push(...saved.left.map((_, i) => saved.leftAt?.[i] ?? 0));
    h.due = saved.due;
    h.endedAt = saved.endedAt;
    h.lastActivity = saved.lastActivity ?? saved.rec.createdAt;
    h.idleCheckAt = saved.idleCheckAt ?? h.lastActivity + SOLO_IDLE_MS;
    h.abandoned = saved.abandoned ?? false;
    if (h.eng?.Pending?.isOver) h.result = h.computeResult();
    return h;
  }

  save(): MatchSaved {
    return {
      rec: this.rec, loaded: [...this.loaded], draw: this.draw, cmds: this.cmds, botRng: this.botRng.State,
      left: this.left, leftAt: this.leftAt, due: this.due, endedAt: this.endedAt,
      ...(this.solo ? { lastActivity: this.lastActivity, idleCheckAt: this.idleCheckAt, abandoned: this.abandoned } : {}),
    };
  }

  get ended(): boolean {
    return this.result != null;
  }

  /** Ván một người đã bị bỏ (Rời ván) — chờ xoá. Thống kê dùng để không tính "mất kết nối" sau khi người chơi chủ động rời. */
  get isAbandoned(): boolean {
    return this.abandoned;
  }

  /** Lúc cần thức dậy kế tiếp (hẹn giờ / dọn ván đã xong). */
  nextWake(): number | null {
    if (this.solo) {
      if (this.abandoned) return this.lastActivity;   // xoá ngay ở lần thức kế tiếp
      if (this.due?.kind === 'draw' || this.due?.kind === 'load') return Math.min(this.due.at, this.idleCheckAt);
      return this.endedAt != null ? this.endedAt + SOLO_KEEP_ENDED_MS : this.idleCheckAt;
    }
    if (this.endedAt != null) return this.endedAt + KEEP_ENDED_MS;
    return this.due?.at ?? null;
  }

  /** Ván đã xong và quá hạn giữ (hoặc ván một người đã bỏ) → Durable Object xoá hết. */
  expired(now: number): boolean {
    if (this.solo) return this.abandoned || (this.endedAt != null && now >= this.endedAt + SOLO_KEEP_ENDED_MS);
    return this.endedAt != null && now >= this.endedAt + KEEP_ENDED_MS;
  }

  seatOf(uid: string): number {
    const s = this.rec.seats.find(x => x.uid === uid);
    return s ? s.seat : -1;
  }

  uidOf(seat: number): string | null {
    return this.rec.seats[seat]?.uid ?? null;
  }

  /**
   * Ghế người thật đang kết nối — để ước nhịp bảng kích hoạt cặp (pacing.eventMs): chỉ máy của chính người kích hoạt hiện bảng giữa sân;
   * người vắng / đã Rời ván thì máy chơi hộ, không ai xem bảng đó → nhịp như bot.
   */
  private humanSeats(): Set<number> {
    return new Set(this.rec.seats.filter(s => s.uid != null && this.online.has(s.seat)).map(s => s.seat));
  }

  /** Uid những người thật đang kết nối (người đã Rời ván không tính). */
  onlineUids(): string[] {
    return this.rec.seats.filter(s => s.uid != null && this.online.has(s.seat)).map(s => s.uid!);
  }

  // ============================================================
  //  NGƯỜI CHƠI
  // ============================================================

  /** Người ở ghế này đang tự quyết định (người thật, đang kết nối, chưa rời). */
  private humanControls(seat: number): boolean {
    return this.uidOf(seat) != null && this.online.has(seat) && !this.left.includes(seat);
  }

  /** Kết nối (cả lần vào lại). Trả ghế, -1 nếu không phải người của ván này. */
  connect(uid: string, now: number): number {
    const seat = this.seatOf(uid);
    if (seat < 0) return -1;
    const wasOnline = this.online.has(seat);
    if (!this.left.includes(seat)) this.online.add(seat);
    // Lượt đang chờ chính người này mà bot đang định làm hộ (vì rớt mạng) và chưa quá hạn chót cũ: trả lượt cho người đó
    // ngay, đồng hồ chạy tiếp tới đúng hạn cũ (không cộng thêm giờ). Đổi trước khi gửi 'state' để tin đó đã mang
    // by = 'human' + hạn chót. Người đã Rời ván không giành lại được (không có trong online). Đọc eng chứ không đọc
    // engine: connect còn được gọi lúc chờ load / bốc thẻ, khi chưa có lõi luật.
    const p = this.eng?.Pending;
    const humanAt = this.due?.kind === 'bot' ? this.due.humanAt : undefined;
    const reclaim = humanAt != null && humanAt > now && p != null && !p.isOver && p.player === seat && this.humanControls(seat);
    if (reclaim) this.due = { at: humanAt, kind: 'deadline' };
    this.out.push({ to: seat, msg: this.stateFor(seat, now) });
    if (!wasOnline && this.online.has(seat)) this.presence(seat);
    // Gửi SAU 'state': máy vừa nối lại đã có đủ sự kiện nên tin rỗng này không bị coi là hụt; các máy khác vẽ lại đồng hồ.
    if (reclaim) this.out.push({ to: 'all', msg: { t: 'ev', from: this.events.length, events: [], turn: this.turn(), serverTime: now } });
    return seat;
  }

  /** Durable Object vừa thức dậy, các kết nối cũ vẫn còn: đánh dấu đang kết nối, không gửi gì. */
  restoreOnline(uid: string): void {
    const seat = this.seatOf(uid);
    if (seat >= 0 && !this.left.includes(seat)) this.online.add(seat);
  }

  /** Mất kết nối (Durable Object chỉ gọi khi người đó không còn kết nối nào khác). */
  disconnect(uid: string, now: number): void {
    const seat = this.seatOf(uid);
    if (seat < 0 || !this.online.delete(seat)) return;
    this.presence(seat);
    this.handOverIfTheirTurn(seat, now);
  }

  /** Bấm Rời ván: bot đánh thay tới hết, không vào lại được. Hạng vẫn tính theo bảo vật / xu như mọi người. */
  leave(uid: string, now: number): void {
    const seat = this.seatOf(uid);
    if (this.solo) {
      // Ván một người: Rời ván = bỏ ván, xoá luôn (không có bot đánh thay, không xếp hạng).
      if (seat < 0) return;
      this.abandoned = true;
      this.lastActivity = now;
      return;
    }
    if (seat < 0 || this.left.includes(seat) || this.ended) return;
    this.left.push(seat);
    this.leftAt.push(this.events.length);
    this.online.delete(seat);
    this.presence(seat);
    this.handOverIfTheirTurn(seat, now);
    if (this.due?.kind === 'load' && this.allHumansLoaded()) this.startDraw(now);
  }

  /**
   * Người ở ghế này vừa rớt mạng / Rời ván đúng lượt mình: bot làm hộ sau botThinkMs, nhưng không muộn hơn hạn chót cũ.
   * Rớt mạng thì giữ hạn cũ ở humanAt để nối lại kịp còn giành lại lượt (connect); Rời ván thì không.
   */
  private handOverIfTheirTurn(seat: number, now: number): void {
    const p = this.eng?.Pending;
    if (p == null || p.isOver || p.player !== seat || this.due?.kind !== 'deadline') return;
    const humanAt = this.due.at;
    this.due = {
      at: Math.min(now + botThinkMs(p, this.rand), humanAt), kind: 'bot',
      ...(this.left.includes(seat) ? {} : { humanAt }),
    };
    this.out.push({ to: 'all', msg: { t: 'ev', from: this.events.length, events: [], turn: this.turn(), serverTime: now } });
  }

  private presence(seat: number): void {
    this.out.push({ to: 'all', msg: { t: 'presence', seat, online: this.online.has(seat), left: this.left.includes(seat) } });
  }

  /** Lệnh từ máy người chơi. */
  submit(uid: string, raw: unknown, now: number): void {
    const seat = this.seatOf(uid);
    const reject = (error: string): void => { this.out.push({ to: seat, msg: { t: 'reject', error } }); };
    if (seat < 0) return;
    if (this.due?.kind === 'load') return reject('Ván chưa bắt đầu — đang chờ mọi người vào bàn.');
    if (this.eng == null) return reject('Ván chưa bắt đầu — đang bốc thẻ chọn lượt.');
    const p = this.eng.Pending;
    if (p == null || p.isOver) return reject('Ván đã kết thúc.');
    if (p.player !== seat) return reject(`Chưa tới lượt ghế ${seat} (đang chờ ghế ${p.player}).`);
    if (!this.solo && (!this.humanControls(seat) || this.due?.kind !== 'deadline')) return reject('Lượt này máy chủ đang làm hộ.');
    // Solo: đồng hồ chạy ở Unity, hết giờ Unity gửi lệnh có cờ timeout. Online: chỉ máy chủ được đặt cờ này.
    const cmd = parseCommand(raw, seat, this.solo);
    if (cmd == null) return reject('Lệnh không đọc được.');
    const r = this.eng.submit(cmd);
    if (!r.ok) return reject(r.error);
    this.cmds.push(cmd);
    if (this.solo) {
      this.lastActivity = now;
      const from = this.events.length;
      this.events.push(...this.engine.takeEvents());
      this.runBots();
      this.out.push({ to: 'all', msg: { t: 'ev', from, events: this.events.slice(from), asks: this.asksFrom(from), turn: this.turn(), serverTime: now } });
      this.checkOver(now);
      return;
    }
    this.advanced(now);
  }

  // ============================================================
  //  VÁN MỘT NGƯỜI
  // ============================================================

  /** Bot quyết ngay, chạy lõi một mạch tới chỗ cần người thật (hoặc hết ván). Sự kiện dồn vào this.events. */
  private runBots(): void {
    for (let i = 0; i < SOLO_MAX_BOT_STEPS; i++) {
      const p = this.engine.Pending;
      if (p == null || p.isOver || this.uidOf(p.player) != null) return;
      const cmd = this.botCommand(p);
      this.noteBotAsk(cmd);
      const r = this.engine.submit(cmd);
      if (!r.ok) throw new Error(`Bot gửi lệnh ${Command.toString(cmd)} bị từ chối: ${r.error}`);
      this.cmds.push(cmd);
      this.events.push(...this.engine.takeEvents());
    }
    throw new Error(`Ván ${this.rec.matchId}: bot chạy quá ${SOLO_MAX_BOT_STEPS} bước liền mà chưa tới lượt người chơi.`);
  }

  /** Ván một người, ngay trước khi gửi lệnh vào lõi: lệnh của bot thì ghi lại chỗ chờ + vị trí sự kiện. */
  private noteBotAsk(cmd: Command): void {
    if (!this.solo || this.uidOf(cmd.player) != null) return;
    this.asks.push({ at: this.events.length, pending: this.engine.Pending!, cmd });
  }

  /** Các lần bot quyết định sinh ra sự kiện từ số `from` trở đi. */
  private asksFrom(from: number): BotAsk[] {
    return this.asks.filter(a => a.at >= from);
  }

  /** Bot quyết định: màn Hướng dẫn dắt tay thì đặt giá theo kịch bản, còn lại BotBrain. */
  private botCommand(p: Pending): Command {
    const level = this.rec.tutorial != null ? tutorialLevel(this.rec.tutorial) : null;
    return (level ? tutorialBotBid(level, this.engine.State, p) : null) ?? BotBrain.decide(this.engine.State, p, this.botRng);
  }

  private checkOver(now: number): void {
    const p = this.engine.Pending;
    if (p == null || !p.isOver || this.result != null) return;
    this.result = this.computeResult();
    this.endedAt = now;
    this.justEnded = true;
    this.out.push({ to: 'all', msg: { t: 'over', result: this.result } });
  }

  /**
   * Chốt sớm ván Hướng dẫn màn AllStepsDone (1–3) khi app báo xong các bước dù bàn chưa hết bài. Chỉ chốt khi: ván một người đang chạy
   * (chưa bỏ), là ván Hướng dẫn đúng màn `level`, người gọi ngồi ghế 0, màn có điều kiện thắng `winCondition` = AllStepsDone, lõi luật đã mở.
   * Chốt = như hết ván tự nhiên (result + endedAt + justEnded + tin 'over'), bỏ hẹn giờ; MatchDO.flush rồi chạy recordHistory như mọi ván
   * xong. Trả mã cho log: 'finished' | 'already' (đã xong từ trước, gọi lại) | 'notApplicable'. Gọi lại không làm gì.
   */
  finishTutorial(uid: string, level: number, winCondition: string, now: number): 'finished' | 'already' | 'notApplicable' {
    if (!this.solo || this.rec.tutorial == null || this.rec.tutorial !== level || this.seatOf(uid) !== 0) return 'notApplicable';
    if (winCondition !== 'AllStepsDone' || this.abandoned) return 'notApplicable';
    if (this.result != null) return 'already';
    if (this.eng == null) return 'notApplicable';
    this.lastActivity = now;
    this.due = null;
    this.result = this.computeResult();
    this.endedAt = now;
    this.justEnded = true;
    this.out.push({ to: 'all', msg: { t: 'over', result: this.result } });
    return 'finished';
  }

  // ============================================================
  //  CHỜ LOAD
  // ============================================================

  /** Máy người chơi đã load xong scene ván đấu (thanh Loading đang dừng ở 80% chờ). */
  markLoaded(uid: string, now: number): void {
    const seat = this.seatOf(uid);
    if (seat < 0 || this.loaded.has(seat)) return;
    this.loaded.add(seat);
    if (this.solo) this.lastActivity = now;
    if (this.due?.kind === 'load' && this.allHumansLoaded()) this.startDraw(now);
  }

  private allHumansLoaded(): boolean {
    return this.rec.seats.every(s => s.uid == null || this.left.includes(s.seat) || this.loaded.has(s.seat));
  }

  // ============================================================
  //  BỐC THẺ CHỌN LƯỢT
  // ============================================================

  /**
   * Mở pop-up bốc thẻ: bot chọn ở thời điểm ngẫu nhiên, người thật tự chọn trước hạn chót. Ván online cộng thêm
   * DRAW_LEAD_MS (máy còn đi từ màn Loading vào sân rồi mới mở pop-up) vào cả hạn chót lẫn giờ bot chọn; ván một người
   * thì không.
   */
  private startDraw(now: number): void {
    const n = this.rec.seats.length;
    const opensAt = now + (this.solo ? 0 : DRAW_LEAD_MS);
    this.draw = {
      picks: Array<number | null>(n).fill(null),
      botAt: this.rec.seats.map(s => (s.uid == null ? opensAt + drawBotMs(this.rand) : null)),
      deadline: opensAt + DRAW_PICK_MS,
      revealedAt: null,
    };
    this.scheduleDraw();
    this.out.push({ to: 'all', msg: { t: 'draw', draw: this.drawView()!, serverTime: now } });
  }

  /** Người thật chọn thẻ ở vị trí `slot`. Thẻ đã có người lấy trước → từ chối (máy khách chờ xác nhận mới nhô thẻ). */
  pick(uid: string, slot: unknown, now: number): void {
    const seat = this.seatOf(uid);
    const reject = (error: string): void => { this.out.push({ to: seat, msg: { t: 'reject', error } }); };
    if (seat < 0) return;
    const d = this.draw;
    if (d == null || d.revealedAt != null) return reject('Không phải lúc bốc thẻ.');
    if (this.left.includes(seat)) return reject('Bạn đã rời ván.');
    if (typeof slot !== 'number' || !Number.isInteger(slot) || slot < 0 || slot >= d.picks.length) return reject('Không có thẻ này.');
    if (d.picks[seat] != null) return reject('Bạn đã chọn thẻ rồi.');
    if (d.picks.includes(slot)) return reject('Thẻ này đã có người chọn.');
    if (this.solo) this.lastActivity = now;
    this.applyPick(seat, slot, now);
  }

  private applyPick(seat: number, slot: number, now: number): void {
    const d = this.draw!;
    d.picks[seat] = slot;
    d.botAt[seat] = null;
    this.out.push({ to: 'all', msg: { t: 'drawPick', seat, slot } });
    if (d.picks.every(p => p != null)) this.reveal(now);
    else this.scheduleDraw();
  }

  private freeSlot(): number {
    const d = this.draw!;
    const free = d.picks.map((_, i) => i).filter(i => !d.picks.includes(i));
    return free[randInt(this.rand, 0, free.length)];
  }

  /** Hẹn giờ trong lúc bốc: bot kế tiếp chọn, hoặc hết giờ. */
  private scheduleDraw(): void {
    const d = this.draw!;
    let at = d.deadline;
    for (const b of d.botAt) if (b != null && b < at) at = b;
    this.due = { at, kind: 'draw' };
  }

  private drawTick(now: number): void {
    const d = this.draw!;
    if (now >= d.deadline) {
      // Hết giờ: ai chưa chọn thì chọn hộ một thẻ còn lại, rồi lật cùng lúc (không báo "chọn hộ").
      for (let seat = 0; seat < d.picks.length; seat++) if (d.picks[seat] == null) d.picks[seat] = this.freeSlot();
      d.botAt.fill(null);
      this.reveal(now);
      return;
    }
    for (let seat = 0; seat < d.botAt.length && d.revealedAt == null; seat++) {
      const at = d.botAt[seat];
      if (at != null && at <= now) this.applyPick(seat, this.freeSlot(), now);
    }
  }

  /** Ghế bốc được số 1. */
  private firstSeat(): number {
    const d = this.draw!;
    return d.picks.findIndex(slot => slot != null && this.numbers[slot] === 1);
  }

  /** Cấu hình lõi luật: Hướng dẫn theo kịch bản màn, còn lại ván thường. */
  private configFor(order: number[]): MatchConfig {
    const level = this.rec.tutorial != null ? tutorialLevel(this.rec.tutorial) : null;
    if (this.rec.tutorial != null && level == null) throw new Error(`Không có màn Hướng dẫn ${this.rec.tutorial} trên máy chủ.`);
    return level ? tutorialConfig(level, this.rec.seed, order) : matchConfig({ seed: this.rec.seed, seats: order, pairs: this.rec.pairs ?? null });
  }

  private createEngine(order: number[]): void {
    this.eng = new MatchEngine(this.configFor(order));
    this.startPlayers = snapshotPlayers(this.eng);
    this.eng.start();
    this.events.push(...this.eng.takeEvents());
  }

  /** Lật tất cả thẻ: tạo lõi luật với thứ tự lượt mới; pop-up đóng xong (DRAW_REVEAL_MS) mới phát hoạt ảnh mở ván. */
  private reveal(now: number): void {
    this.draw!.revealedAt = now;
    this.createEngine(turnOrder(this.firstSeat(), this.rec.seats.length));
    this.out.push({ to: 'all', msg: { t: 'drawReveal', draw: this.drawView()!, serverTime: now } });
    if (this.solo) {
      this.due = null;   // hết bốc thẻ: ván một người không còn hẹn giờ nào ngoài kiểm bỏ dở
      this.runBots();
      this.out.push({ to: 'all', msg: { t: 'ev', from: 0, events: this.events, asks: this.asksFrom(0), turn: this.turn(), serverTime: now } });
      this.checkOver(now);
      return;
    }
    this.schedule(now + DRAW_REVEAL_MS + presentationMs(this.events, this.humanSeats()));
    this.out.push({ to: 'all', msg: { t: 'ev', from: 0, events: this.events, turn: this.turn(), serverTime: now } });
  }

  /** Số trên thẻ chỉ gửi sau khi lật — gửi sớm là lộ. */
  drawView(): DrawView | null {
    const d = this.draw;
    if (d == null) return null;
    const revealed = d.revealedAt != null;
    const first = revealed ? this.firstSeat() : null;
    return {
      cards: d.picks.length, picks: [...d.picks], deadline: d.deadline,
      numbers: revealed ? [...this.numbers] : null,
      first, order: first != null ? turnOrder(first, d.picks.length) : null,
      revealedAt: d.revealedAt,
    };
  }

  // ============================================================
  //  HẸN GIỜ
  // ============================================================

  /** Gọi khi tới giờ hẹn (alarm). */
  tick(now: number): void {
    if (this.solo) {
      // Chờ máy báo 'loaded' quá LOAD_WAIT_MS (Chơi với máy): bốc thẻ luôn như ván online.
      if (this.due?.kind === 'load' && now >= this.due.at && !this.ended) { this.startDraw(now); return; }
      // Đang bốc thẻ: bot chọn / hết giờ như ván online.
      if (this.due?.kind === 'draw' && now >= this.due.at && !this.ended) { this.drawTick(now); return; }
      // Ngoài ra chỉ có một hẹn giờ: kiểm bỏ dở. Có lệnh trong 1 giờ qua thì hẹn kiểm lại, không thì bỏ ván.
      if (this.ended || this.abandoned || now < this.idleCheckAt) return;
      if (now - this.lastActivity >= SOLO_IDLE_MS) this.abandoned = true;
      else this.idleCheckAt = this.lastActivity + SOLO_IDLE_MS;
      return;
    }
    if (this.due == null || now < this.due.at || this.ended) return;
    if (this.due.kind === 'load') { this.startDraw(now); return; }
    if (this.due.kind === 'draw') { this.drawTick(now); return; }
    const p = this.engine.Pending!;
    const cmd = this.due.kind === 'bot' ? this.botCommand(p) : this.timeoutCommand(p);
    const r = this.engine.submit(cmd);
    if (!r.ok) throw new Error(`Máy chủ gửi lệnh ${Command.toString(cmd)} bị từ chối: ${r.error}`);
    this.cmds.push(cmd);
    this.advanced(now);
  }

  /** Người thật hết giờ: đặt giá → Bỏ cuộc; tung → tự tung; Chợ đen → bỏ qua; chọn → chọn như bot. */
  private timeoutCommand(p: Pending): Command {
    switch (p.kind) {
      case 'Bid': return Command.pass(p.player, true);
      case 'Roll': return Command.roll(p.player);
      case 'Flip': return Command.flip(p.player);
      case 'OfferBuy': return Command.offer(p.player, false);
      default: return BotBrain.decide(this.engine.State, p, this.botRng);
    }
  }

  /** Lõi vừa chạy tiếp: phát sự kiện mới, hẹn giờ cho chỗ chờ kế tiếp. */
  private advanced(now: number): void {
    const evs = this.engine.takeEvents();
    const from = this.events.length;
    this.events.push(...evs);
    this.schedule(now + presentationMs(evs, this.humanSeats()) + jailMs(evs, this.jailed));
    const p = this.engine.Pending!;

    this.out.push({ to: 'all', msg: { t: 'ev', from, events: evs, turn: this.turn(), serverTime: now } });

    if (p.isOver && this.result == null) {
      this.result = this.computeResult();
      this.endedAt = now;
      this.justEnded = true;
      this.out.push({ to: 'all', msg: { t: 'over', result: this.result } });
    }
  }

  /**
   * Hẹn giờ cho chỗ chờ hiện tại: hoạt ảnh xong lúc readyAt, rồi người thật nghĩ DECISION_MS hoặc bot nghĩ botThinkMs.
   * Ghế người thật đang rớt mạng (chưa Rời ván): bot làm hộ, nhưng vẫn ghi hạn chót lẽ ra của người đó (humanAt) để nối
   * lại kịp thì giành lại lượt.
   */
  private schedule(readyAt: number): void {
    const p = this.engine.Pending!;
    if (p.isOver) { this.due = null; return; }
    const humanAt = readyAt + DECISION_MS[p.kind as keyof typeof DECISION_MS];
    if (this.humanControls(p.player)) { this.due = { at: humanAt, kind: 'deadline' }; return; }
    const botAt = readyAt + botThinkMs(p, this.rand);
    const offlineHuman = this.uidOf(p.player) != null && !this.left.includes(p.player);
    this.due = offlineHuman ? { at: Math.min(botAt, humanAt), kind: 'bot', humanAt } : { at: botAt, kind: 'bot' };
  }

  turn(): TurnInfo | null {
    const p = this.eng?.Pending;
    if (p == null || p.isOver) return null;
    if (this.solo) return { pending: p, by: 'human', deadline: null };
    if (this.due == null) return null;
    return { pending: p, by: this.due.kind === 'deadline' ? 'human' : 'bot', deadline: this.due.kind === 'deadline' ? this.due.at : null };
  }

  // ============================================================
  //  KẾT QUẢ / XEM LẠI
  // ============================================================

  /**
   * Xếp hạng y hệt bục thắng (VictoryPodiumView.Rank): người thắng hạng 1; còn lại nhiều bảo vật hơn, rồi nhiều xu hơn,
   * rồi ghế nhỏ hơn. Người đã Rời ván xếp như mọi người (user chốt 30/11/2026: bỏ luật "rời ván xếp chót"), `left` chỉ
   * còn là cờ đánh dấu trên dòng của họ. Mỗi ghế đúng một dòng.
   */
  private computeResult(): MatchResult {
    const s = this.engine.State;
    const winner = s.winner;
    const order = [...s.players].sort((a, b) =>
      +(b.id === winner) - +(a.id === winner) || b.relicCount - a.relicCount || b.coins - a.coins || a.id - b.id);
    const ranks: MatchRank[] = order.map((p, i) => ({
      seat: p.id, rank: i + 1, relics: p.relicCount, coins: p.coins, left: this.left.includes(p.id),
    }));
    return { winner, ranks };
  }

  /** Số sự kiện đã phát lúc ghế này bấm Rời ván; null = chưa Rời ván. */
  leftAtOf(seat: number): number | null {
    const i = this.left.indexOf(seat);
    return i < 0 ? null : this.leftAt[i] ?? 0;
  }

  getResult(): MatchResult | null {
    return this.result;
  }

  seats(): SeatView[] {
    return this.rec.seats.map(s => ({
      seat: s.seat, player: s.player, human: s.uid != null, online: this.online.has(s.seat), left: this.left.includes(s.seat),
    }));
  }

  stateFor(seat: number, now: number): MatchS2C {
    return {
      t: 'state', matchId: this.rec.matchId, you: seat, seats: this.seats(), draw: this.drawView(), events: this.events,
      snapshot: this.eng ? takeSnapshot(this.eng, this.events) : null,
      start: this.startPlayers, asks: this.asks,
      turn: this.turn(), result: this.result, serverTime: now,
    };
  }

  /** Cho màn Vào lại (ResumeInfo phía Unity): ván còn chạy hay đã xong, bảo vật / xu / hạng từng người. */
  resumeInfo(uid: string): { matchId: string; you: number; ended: boolean; seats: { player: OnlinePlayer; relics: number; coins: number; rank: number }[] } | null {
    const you = this.seatOf(uid);
    if (you < 0) return null;
    const startCoins = matchConfig({ seed: this.rec.seed, seats: [] }).startCoins;
    return {
      matchId: this.rec.matchId, you, ended: this.ended,
      seats: this.rec.seats.map(x => {
        const p = this.eng?.State.player(x.seat);
        return {
          player: x.player, relics: p?.relicCount ?? 0, coins: p?.coins ?? startCoins,
          rank: this.result?.ranks.find(r => r.seat === x.seat)?.rank ?? 0,
        };
      }),
    };
  }
}

/**
 * Đọc lệnh từ JSON của máy người chơi; điền ghế của người gửi. Sai kiểu thì null.
 * Cờ timeout chỉ nhận khi <paramref name="allowTimeout"/> (ván một người: đồng hồ chạy ở Unity).
 */
export function parseCommand(raw: unknown, seat: number, allowTimeout = false): Command | null {
  if (raw == null || typeof raw !== 'object') return null;
  const o = raw as Record<string, unknown>;
  if (typeof o.kind !== 'string' || !COMMAND_KINDS.includes(o.kind as CommandKind)) return null;
  const int = (v: unknown) => (typeof v === 'number' && Number.isInteger(v) ? v : 0);
  return {
    kind: o.kind as CommandKind, player: seat,
    amount: int(o.amount), timeout: allowTimeout && o.timeout === true, target: int(o.target), relic: int(o.relic), buy: o.buy === true,
  };
}
