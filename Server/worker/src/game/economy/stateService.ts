// Phần "đọc → chạy lệnh → ghi" của PlayerDO cho khối `state`, tách khỏi Durable Object để test bằng kho giả (test/commands.test.ts).
// PlayerDO chỉ bọc lại: đưa ctx.storage + hàm ngẫu nhiên an toàn vào. Mọi lệnh đọc MỘT lần (state + dấu xoá), gọi hàm thuần
// `executeCommand`, ghi nhiều nhất MỘT lần, không `await` gì khác ở giữa — Durable Object chạy từng lệnh một nên hai lệnh song song
// không thể cùng đọc một số dư.
// Hộp thư (Đợt 4) ở khoá riêng `mail`: chỉ lệnh thư, GET /v1/mail và quà (init / linked / dev reset) đọc nó — lệnh khác giữ nguyên số khoá
// đọc. Thao tác đổi cả state lẫn mail (lệnh thư, tặng quà) ghi hai khoá trong MỘT lần put nên không bao giờ lệch nhau.
import { Rand } from '../types';
import { CMD_LIMIT, CMD_WINDOW_MS, slidingAllow } from '../rateLimit';
import { recordVisit } from './achievements';
import { CommandReply, Handler, CommandOp, executeCommand, isMailOp } from './commands';
import { EconomyConfig, economyConfig } from './config';
import { alreadyCredited, creditMatch } from './credit';
import { GiftProvider, MailBox, MailEntry, emptyMail, executeMailCommand, grantGift, validateMail } from './mail';
import { SeatStats } from './matchStats';
import { PlayerCardStats, buildCardStats } from './card';
import { prepareQuest } from './questStat';
import { PublicState, State, deletedStill, newState, publicState, validateState } from './state';
import { catchUpFeatures, onboardingDone, recordTutorialResult } from './tutorialProgress';

export const STATE_KEY = 'state';
/** Hộp thư — khoá riêng, KHÔNG nằm trong `state` (economy/mail.ts). */
export const MAIL_KEY = 'mail';
/** Lúc xoá tài khoản (ms). Còn hạn DELETED_KEEP_MS thì state / lệnh / init bị từ chối `deleted`. */
export const DELETED_KEY = 'deleted';
/** Khoá hồ sơ "Lưu hộ" cũ (đã bỏ hẳn) — chỉ còn để xoá. */
export const LEGACY_PROFILE_KEY = 'profile';

/** Phần tối thiểu của ctx.storage mà dịch vụ này dùng (DurableObjectStorage khớp sẵn). `put` nhiều khoá = MỘT lần ghi nguyên tử. */
export interface KvStore {
  get<T = unknown>(keys: string[]): Promise<Map<string, T>>;
  put<T>(key: string, value: T): Promise<void>;
  put<T>(entries: Record<string, T>): Promise<void>;
  delete(key: string): Promise<boolean>;
}

/** Trả lời của getState / initState (command trả CommandReply). */
export type StateReply =
  | { ok: true; rev: number; state: PublicState; created?: boolean }
  | { ok: false; code: 'noState' | 'deleted' | 'internal'; reason?: string };

/** Trả lời của GET /v1/mail. */
export type MailReply =
  | { ok: true; items: MailEntry[] }
  | { ok: false; code: 'noState' | 'deleted' };

/** Trả lời của POST /v1/account/linked: `given` = vừa tặng thư quà liên kết. */
export type LinkedReply =
  | { ok: true; given: boolean; rev: number; state: PublicState; mail: MailEntry[] }
  | { ok: false; code: 'noState' | 'deleted' | 'internal'; reason?: string };

/** Cái worker cần biết trước khi mở ván / phòng / ghép bàn (một lần hỏi PlayerDO). */
export interface PlayInfo {
  /** Được chơi online chưa (quyết định 13). Chưa có state (app cũ) → được. */
  onlineAllowed: boolean;
  /** Nhân vật đang dùng (câu 10: ván lấy từ máy chủ, không tin ?char=); null = chưa có state → giữ ?char= app khai. */
  characterId: string | null;
}

/** Nguồn cấu hình: một cấu hình cố định (test) hoặc hàm lấy cấu hình ĐANG CHẠY (PlayerDO: liveConfig — gốc + phần chỉnh trên KV). */
export type ConfigSource = EconomyConfig | (() => Promise<EconomyConfig>);

export class StateService {
  /** Lúc nhận các lệnh gần đây (CMD_WINDOW_MS) — chỉ trong bộ nhớ như bộ đếm mở ván, không tốn dòng ghi. */
  private cmdTimes: number[] = [];
  private readonly configOf: () => Promise<EconomyConfig>;

  /**
   * Mỗi thao tác lấy cấu hình MỘT lần Ở ĐẦU (trước khi đọc kho) rồi dùng suốt — không `await` thứ gì khác giữa đọc và ghi, nên hai lệnh song
   * song vẫn không cùng đọc một số dư.
   */
  constructor(
    private readonly kv: KvStore,
    private readonly rng: Rand,
    config: ConfigSource = economyConfig(),
    private readonly handlers?: Partial<Record<CommandOp, Handler>>,
  ) {
    this.configOf = typeof config === 'function' ? config : async () => config;
  }

  /**
   * Đọc state + dấu xoá trong MỘT lần đọc — thêm hộp thư (cùng lần đọc) khi `withMail`. Dấu quá hạn thì dọn (hiếm).
   * `mail` null = chưa có khoá (hoặc không xin); chỗ cần thì dùng `emptyMail()`.
   */
  private async load(now: number, withMail = false): Promise<{ state: State | null; deleted: boolean; mail: MailBox | null }> {
    const got = await this.kv.get<unknown>(withMail ? [STATE_KEY, DELETED_KEY, MAIL_KEY] : [STATE_KEY, DELETED_KEY]);
    const at = got.get(DELETED_KEY) as number | undefined;
    const deleted = deletedStill(at, now);
    if (at != null && !deleted) await this.kv.delete(DELETED_KEY);
    return { state: (got.get(STATE_KEY) as State | undefined) ?? null, deleted, mail: (got.get(MAIL_KEY) as MailBox | undefined) ?? null };
  }

  /**
   * GET /v1/state: state hiện tại (không có phần chỉ máy chủ dùng). Chưa có → noState (app gọi initState); tài khoản vừa xoá → deleted.
   * LẦN ĐẦU MỖI NGÀY giờ Việt Nam là một lần GHI (quyết định 12): ghi ngày ghé + chuỗi ngày (AchievementService.RecordVisit) và làm mới
   * nhiệm vụ Hằng ngày sang ngày mới (QuestService.Prepare) — trong cùng lần đọc-ghi, rev + 1. Các lần sau trong ngày không ghi gì.
   */
  async getState(now: number): Promise<StateReply> {
    const cfg = await this.configOf();
    const { state, deleted } = await this.load(now);
    if (deleted) return { ok: false, code: 'deleted' };
    if (state == null) return { ok: false, code: 'noState' };

    const quest = prepareQuest(state.quest, now);
    const visited = catchUpFeatures(recordVisit(quest === state.quest ? state : { ...state, quest }, now), cfg);
    if (visited === state) return { ok: true, rev: state.rev, state: publicState(state) };
    const next: State = { ...visited, rev: state.rev + 1 };
    const bad = validateState(next, cfg);
    if (bad != null) {
      console.error(`[state] ghi ngày ghé làm state hỏng, chưa ghi: ${bad}`);
      return { ok: false, code: 'internal', reason: bad };
    }
    await this.kv.put(STATE_KEY, next);
    return { ok: true, rev: next.rev, state: publicState(next) };
  }

  /**
   * GET /v1/mail: hộp thư hiện tại (chỉ đọc, không ghi). Chưa có state → noState; tài khoản vừa xoá → deleted. Có state mà chưa có thư
   * nào (khách) → danh sách rỗng.
   */
  async getMail(now: number): Promise<MailReply> {
    const { state, deleted, mail } = await this.load(now, true);
    if (deleted) return { ok: false, code: 'deleted' };
    if (state == null) return { ok: false, code: 'noState' };
    return { ok: true, items: (mail ?? emptyMail()).items };
  }

  /**
   * Quyết định 13: được vào hàng ghép bàn / phòng chờ online chưa. Tài khoản CHƯA có state (bản app cũ, chưa chuyển sang máy chủ giữ dữ
   * liệu) thì được; có state mà chưa xong Hướng dẫn màn 1–3 thì không.
   */
  async onlineAllowed(now: number): Promise<boolean> {
    return (await this.playInfo(now)).onlineAllowed;
  }

  /**
   * Một lần hỏi cho worker trước khi mở ván / phòng / ghép bàn: được chơi online chưa + nhân vật đang dùng (câu 10 — nhân vật trong ván lấy
   * từ `state.equipped.Character`, bỏ ?char= app khai). Chưa có state → { onlineAllowed: true, characterId: null }.
   */
  async playInfo(now: number): Promise<PlayInfo> {
    const { state } = await this.load(now);
    if (state == null) return { onlineAllowed: true, characterId: null };
    return { onlineAllowed: onboardingDone(state), characterId: state.equipped.Character ?? null };
  }

  /**
   * GET /v1/players/{id}/card (K27): số liệu CÔNG KHAI của tài khoản này (không tên — tên ở danh bạ; không uid, email). Chưa có state hoặc vừa
   * xoá → null (cùng dạng với bot, không để lộ khác biệt).
   */
  async cardStats(now: number): Promise<PlayerCardStats | null> {
    const cfg = await this.configOf();
    const { state, deleted } = await this.load(now);
    if (deleted || state == null) return null;
    return buildCardStats(state, cfg);
  }

  /**
   * Ván xong: tính vào nhiệm vụ / thành tựu / hạng của tài khoản này (MatchDO.recordHistory → PlayerDO.creditMatch). Một lần đọc, một lần
   * ghi. Tài khoản chưa có state (chưa chuyển sang bản mới) hoặc vừa xoá: bỏ qua, không lỗi. Cùng matchId báo lại: không tính hai lần.
   */
  async creditMatch(matchId: string, stats: SeatStats, now: number): Promise<'credited' | 'duplicate' | 'noState' | 'deleted' | 'internal'> {
    const cfg = await this.configOf();
    const { state, deleted } = await this.load(now);
    if (deleted) return 'deleted';
    if (state == null) return 'noState';
    if (alreadyCredited(state, matchId)) return 'duplicate';
    const next: State = { ...creditMatch(state, cfg, matchId, stats, now), rev: state.rev + 1 };
    const bad = validateState(next, cfg);
    if (bad != null) {
      console.error(`[state] tính ván ${matchId} làm state hỏng, chưa ghi: ${bad}`);
      return 'internal';
    }
    await this.kv.put(STATE_KEY, next);
    return 'credited';
  }

  /** Ván Hướng dẫn xong (MatchDO → PlayerDO.tutorialResult): cất kết quả, màn tốt nghiệp thua thì ghi lần thua. Quy tắc như creditMatch. */
  async tutorialResult(r: { matchId: string; level: number; won: boolean; lost: boolean; at: number }, now: number):
    Promise<'recorded' | 'duplicate' | 'noState' | 'deleted' | 'internal'> {
    const cfg = await this.configOf();
    const { state, deleted } = await this.load(now);
    if (deleted) return 'deleted';
    if (state == null) return 'noState';
    const after = recordTutorialResult(state, cfg, r);
    if (after === state) return 'duplicate';
    const next: State = { ...after, rev: state.rev + 1 };
    const bad = validateState(next, cfg);
    if (bad != null) {
      console.error(`[state] kết quả Hướng dẫn ${r.matchId} làm state hỏng, chưa ghi: ${bad}`);
      return 'internal';
    }
    await this.kv.put(STATE_KEY, next);
    return 'recorded';
  }

  /**
   * POST /v1/account/init: tạo state cho tài khoản mới (sau màn Đặt tên). Làm lại thì trả state đang có (created: false) —
   * không bao giờ ghi đè. Tài khoản vừa xoá (trong DELETED_KEEP_MS) thì từ chối `deleted`. Tài khoản chỉ có state qua đường
   * này (không chuyển hồ sơ cũ — user chốt 03/12/2026).
   * `provider` = cách đăng nhập của vé (giftProvider — null = khách): CHỈ khi state vừa được tạo và provider ≠ null thì tặng luôn thư
   * Quà chào mừng (giftGiven = true), ghi state + mail trong MỘT put. Khách không có thư.
   */
  async initState(now: number, provider: GiftProvider | null = null): Promise<StateReply> {
    const cfg = await this.configOf();
    const { state, deleted } = await this.load(now);
    if (deleted) return { ok: false, code: 'deleted' };
    if (state != null) return { ok: true, rev: state.rev, state: publicState(state), created: false };
    const fresh = newState(cfg, now);
    const gift = provider == null ? null : grantGift(fresh, emptyMail(), 'welcome_gift', provider, now, this.rng, cfg);
    const made = gift?.state ?? fresh;
    const bad = validateState(made, cfg) ?? (gift?.given ? validateMail(gift.mail) : null);
    if (bad != null) {
      console.error(`[state] tài khoản mới không qua kiểm bất biến: ${bad}`);
      return { ok: false, code: 'internal', reason: bad };
    }
    if (gift?.given) await this.kv.put({ [STATE_KEY]: made, [MAIL_KEY]: gift.mail });
    else await this.kv.put(STATE_KEY, made);
    // Quyết định 2: dữ liệu "Lưu hộ" cũ (khoá `profile`, bỏ ở Đợt 7) KHÔNG chuyển sang state — tạo state mới thì xoá luôn cho sạch.
    await this.kv.delete(LEGACY_PROFILE_KEY);
    return { ok: true, rev: made.rev, state: publicState(made), created: true };
  }

  /**
   * POST /v1/account/linked (và quà liên kết email): tặng thư Quà liên kết tài khoản nếu `provider` ≠ null (vé đã có cách đăng nhập thật),
   * tài khoản có state và chưa nhận quà nào (`giftGiven` false). Một lần put hai khoá, rev + 1. Gọi lại / còn là khách → given: false,
   * không đổi gì (không phải lỗi). Chưa có state → noState; vừa xoá → deleted.
   */
  async linked(now: number, provider: GiftProvider | null): Promise<LinkedReply> {
    const cfg = await this.configOf();
    const { state, deleted, mail } = await this.load(now, true);
    if (deleted) return { ok: false, code: 'deleted' };
    if (state == null) return { ok: false, code: 'noState' };
    const box = mail ?? emptyMail();
    const same: LinkedReply = { ok: true, given: false, rev: state.rev, state: publicState(state), mail: box.items };
    if (provider == null || state.giftGiven) return same;
    const gift = grantGift(state, box, 'link_gift', provider, now, this.rng, cfg);
    if (!gift.given) return same;
    const next: State = { ...gift.state, rev: state.rev + 1 };
    const bad = validateState(next, cfg) ?? validateMail(gift.mail);
    if (bad != null) {
      console.error(`[state] quà liên kết làm state / thư hỏng, chưa ghi: ${bad}`);
      return { ok: false, code: 'internal', reason: bad };
    }
    await this.kv.put({ [STATE_KEY]: next, [MAIL_KEY]: gift.mail });
    return { ok: true, given: true, rev: next.rev, state: publicState(next), mail: gift.mail.items };
  }

  /**
   * POST /v1/dev/reset (#20 — chỉ chạy thử / quản trị): xoá `state` + `mail` của tài khoản (giữ lịch sử, phiên, tên, khoá, lượt gắn
   * email) rồi chạy lại ĐÚNG luồng initState (kể cả quà chào mừng theo `provider`). Tài khoản vừa xoá → deleted.
   */
  async devReset(now: number, provider: GiftProvider | null): Promise<StateReply> {
    const { deleted } = await this.load(now);
    if (deleted) return { ok: false, code: 'deleted' };
    await this.kv.delete(STATE_KEY);
    await this.kv.delete(MAIL_KEY);
    return this.initState(now, provider);
  }

  /**
   * POST /v1/cmd/<op>: MỘT lệnh của tài khoản `uid` (index.ts truyền từ vé đã kiểm). `topUpFree` = biến TOPUP_FREE = "1".
   * Chốt tốc độ (CMD_LIMIT / CMD_WINDOW_MS) → đọc → `executeCommand` (kiểm reqId, chạy lệnh, kiểm
   * bất biến) → ghi một lần. Lệnh bị từ chối / không đổi gì thì không ghi.
   * Lệnh thư (mailRead / mailClaim / mailDelete / mailPopupShown) đọc thêm khoá `mail` trong CÙNG lần đọc, chạy `executeMailCommand`
   * và ghi state + mail trong MỘT put; trả lời kèm danh sách thư hiện tại.
   */
  async command(op: string, args: Record<string, unknown>, reqId: string, now: number, uid: string, topUpFree = false): Promise<CommandReply> {
    const rate = slidingAllow(this.cmdTimes, now, CMD_LIMIT, CMD_WINDOW_MS);
    this.cmdTimes = rate.times;
    if (!rate.check.ok) return { ok: false, code: 'tooMany', retryAfterMs: rate.check.retryAfterMs };

    const ctx = { now, rng: this.rng, config: await this.configOf(), uid, topUpFree };
    if (isMailOp(op)) {
      const { state, deleted, mail } = await this.load(now, true);
      if (deleted) return { ok: false, code: 'deleted' };
      const { reply, next } = executeMailCommand(state, mail ?? emptyMail(), op, args, reqId, ctx);
      if (!reply.ok && reply.code === 'internal') console.error(`[state] lệnh ${op} làm state / thư hỏng, chưa ghi: ${reply.reason}`);
      if (next != null) await this.kv.put({ [STATE_KEY]: next.state, [MAIL_KEY]: next.mail });
      return reply;
    }

    const { state, deleted } = await this.load(now);
    if (deleted) return { ok: false, code: 'deleted' };
    const { reply, next } = executeCommand(state, op, args, reqId, ctx, this.handlers);
    if (!reply.ok && reply.code === 'internal') console.error(`[state] lệnh ${op} làm state hỏng, chưa ghi: ${reply.reason}`);
    if (next != null) await this.kv.put(STATE_KEY, next);
    return reply;
  }

  /**
   * Tài khoản vừa bị xoá (PlayerDO.wipe gọi SAU khi xoá sạch): ghi dấu 'deleted' để vé đăng nhập cũ (còn hạn ~1 giờ) không tạo
   * lại state / gửi lệnh (lỗi #23). Dấu tự hết hạn sau DELETED_KEEP_MS (dọn lúc đọc, không cần hẹn giờ).
   */
  async markDeleted(now: number): Promise<void> {
    await this.kv.put(DELETED_KEY, now);
  }
}
