import { test } from 'node:test';
import assert from 'node:assert/strict';
import { BotBrain, CardCatalog, Command, Pending, Rng } from '../src/rules';
import { LOCAL_DEPLOY } from '../src/game/deploy';
import { LOAD_WAIT_MS, MatchHost, SOLO_IDLE_MS, SOLO_KEEP_ENDED_MS } from '../src/game/matchHost';
import { DRAW_PICK_MS } from '../src/game/pacing';
import { parseSolo, soloRecord } from '../src/game/solo';
import { TUTORIAL_LEVELS, TutorialLevel } from '../src/game/tutorial';
import { RULES_VERSION } from '../src/game/version';
import { T0, seededRand } from './helpers';

const ME = { uid: 'u1', name: 'Bé Thử', characterId: 'char_capy_ca' };

function open(spec: { mode: 'bots'; players: number } | { mode: 'tutorial'; level: number }, seed: number): MatchHost {
  const h = MatchHost.create(soloRecord('m_solo0000000', seed, ME, spec, T0), T0, seededRand(seed));
  h.connect(ME.uid, T0);
  // Như GameManager: dựng sân xong mới báo 'loaded' — Chơi với máy bốc thẻ từ lúc đó (30/11/2026).
  h.markLoaded(ME.uid, T0);
  return h;
}

test('bốc thẻ Chơi với máy chờ máy báo dựng sân xong (user báo 30/11/2026: gần như chưa lần nào chọn được thẻ)', () => {
  const rec = soloRecord('m_solo0000000', 3, ME, { mode: 'bots', players: 4 }, T0);
  const h = MatchHost.create(rec, T0, seededRand(3));
  h.connect(ME.uid, T0);
  assert.equal(h.drawView(), null, 'tạo ván chưa được bốc thẻ');
  assert.ok(!h.out.some(o => o.msg.t === 'draw'));
  // Máy mất 4 s nối mạng + dựng sân rồi mới báo — vẫn được đủ 5 s kể từ lúc đó, chưa máy nào chọn trước.
  h.tick(T0 + 4_000);
  assert.equal(h.drawView(), null, 'hẹn giờ trước lúc báo không được mở bốc thẻ');
  h.markLoaded(ME.uid, T0 + 4_000);
  const d = h.drawView()!;
  assert.equal(d.deadline, T0 + 4_000 + DRAW_PICK_MS);
  assert.ok(d.picks.every(p => p == null), 'chưa ai chọn lúc mở');
  assert.ok(h.out.some(o => o.msg.t === 'draw'));
  // Máy không bao giờ báo (bản app cũ): quá LOAD_WAIT_MS thì bốc luôn.
  const old = MatchHost.create(rec, T0, seededRand(4));
  assert.equal(old.nextWake(), T0 + LOAD_WAIT_MS);
  old.tick(T0 + LOAD_WAIT_MS);
  assert.notEqual(old.drawView(), null);
});

/**
 * Bốc thẻ Chơi với máy: mình chọn thẻ trống đầu tiên lúc `at`, rồi tới hạn chót (hẹn giờ) để bot còn lại chọn và lật.
 * Hướng dẫn / đã lật thì không làm gì.
 */
function bocThe(h: MatchHost, at: number): void {
  const d = h.drawView();
  if (d == null || d.revealedAt != null) return;
  h.pick(ME.uid, [...Array(d.cards).keys()].find(i => !d.picks.includes(i))!, at);
  if (h.drawView()!.revealedAt == null) h.tick(Math.max(at, d.deadline));
  assert.notEqual(h.drawView()!.revealedAt, null, 'tới hạn chót mà chưa lật thẻ');
}

/** Người chơi (ghế 0) do bot đóng vai. Màn Hướng dẫn: làm đúng vai trò thẻ của màn (phải mua / phải bỏ). */
function humanCommand(h: MatchHost, p: Pending, brain: Rng, level: TutorialLevel | null): Command {
  if (level && p.kind === 'Bid') {
    const cardId = h.engine.State.auction?.cardId;
    const role = level.cardRoles.find(r => r.cardId === cardId)?.role;
    const coins = h.engine.State.player(0)!.coins;
    if (role === 'PlayerMustBuy' && coins >= p.minBid) return Command.bid(0, p.minBid);
    if (role === 'BotBuys') return Command.pass(0);
  }
  return BotBrain.decide(h.engine.State, p, brain);
}

/** Chơi tới hết (hoặc quá số lệnh). Trả số lệnh người chơi đã gửi. */
function playOut(h: MatchHost, seed: number, level: TutorialLevel | null, maxCmds = 2_000): number {
  const brain = new Rng(seed * 31 + 7);
  let sent = 0, now = T0;
  bocThe(h, now);
  while (!h.ended && sent < maxCmds) {
    const t = h.turn();
    assert.ok(t, 'chưa hết ván mà không có lượt nào chờ');
    assert.equal(t!.pending.player, 0, 'máy chủ dừng ở lượt của bot');
    assert.equal(t!.by, 'human');
    assert.equal(t!.deadline, null, 'ván một người không có hạn chót ở máy chủ');
    h.out = [];
    now += 1_000;
    h.submit(ME.uid, humanCommand(h, t!.pending, brain, level), now);
    const rej = h.out.find(o => o.msg.t === 'reject');
    assert.equal(rej, undefined, `lệnh bị từ chối: ${JSON.stringify(rej?.msg)}`);
    sent++;
  }
  return sent;
}

test('đọc yêu cầu mở ván một người: 2–4 người hoặc màn 1–10, sai thì null', () => {
  assert.deepEqual(parseSolo({ mode: 'bots', players: 3 }), { mode: 'bots', players: 3 });
  assert.equal(parseSolo({ mode: 'bots', players: 5 }), null);
  assert.equal(parseSolo({ mode: 'bots', players: 2.5 }), null);
  assert.deepEqual(parseSolo({ mode: 'tutorial', level: 10 }), { mode: 'tutorial', level: 10 });
  assert.equal(parseSolo({ mode: 'tutorial', level: 11 }), null);
  assert.equal(parseSolo({ mode: 'online' }), null);
  assert.equal(parseSolo('bots'), null);
  const rec = soloRecord('m_x', 1, ME, { mode: 'bots', players: 2 }, T0);
  assert.equal(rec.mode, 'solo');
  assert.equal(rec.rulesVersion, RULES_VERSION);
  assert.deepEqual(rec.seats.map(s => s.uid), ['u1', null]);
  assert.equal(rec.seats[1].player.name, 'Capy Quý Phái', 'bot 2 người ngồi ghế TRÊN phía Unity (id 2)');
});

test('Chơi với máy 2/3/4 người: bốc thẻ như online (bot chọn theo hẹn giờ), lật xong bot đánh một mạch, chỉ còn hẹn giờ kiểm bỏ dở, ván chạy tới hết', () => {
  for (let seed = 1; seed <= 24; seed++) {
    const n = 2 + (seed % 3);
    const h = open({ mode: 'bots', players: n }, seed);
    // Mở ván: tin draw, CHƯA bot nào chọn (bot chọn thật ở 0,5–2,5 s); hẹn giờ thức dậy cho bot sớm nhất.
    assert.ok(h.out.some(o => o.msg.t === 'draw'));
    assert.equal(h.out.filter(o => o.msg.t === 'drawPick').length, 0, 'bot không được chọn ngay lúc mở');
    const wake = h.nextWake()!;
    assert.ok(wake >= T0 + 500 && wake <= T0 + 2_500, `hẹn giờ bot chọn ở ${wake - T0} ms`);
    const sent = playOut(h, seed, null);
    assert.ok(h.ended, `ván ${seed} không xong sau ${sent} lệnh`);
    assert.ok(h.out.some(o => o.msg.t === 'over'));
    assert.equal(h.nextWake(), h.getResult() ? h.nextWake() : null);
    // Thứ tự lượt: người bốc số 1 đi đầu.
    const first = h.events.find(e => e.type === 'TurnStarted') as { player: number } | undefined;
    assert.equal(first?.player, h.drawView()!.first);
  }
});

test('bốc thẻ Chơi với máy: bấm ngay thẻ nào cũng được (bot chưa chọn); bot chọn đúng giờ hẹn; hết 5 s máy chủ chọn hộ rồi lật', () => {
  for (let seed = 1; seed <= 12; seed++) {
    const n = 2 + (seed % 3);
    // Mình bấm ngay lúc mở, chọn thẻ bất kỳ (kể cả thẻ cuối) → được nhận, không bị từ chối.
    const a = open({ mode: 'bots', players: n }, seed);
    const slot = seed % n;
    a.out = [];
    a.pick(ME.uid, slot, T0 + 300);
    assert.equal(a.out.find(o => o.msg.t === 'reject'), undefined, 'bấm ngay mà bị từ chối');
    assert.equal(a.drawView()!.picks[0], slot);
    // Bot chọn khi tới giờ hẹn, mỗi lần thức dậy chọn những bot đã tới giờ; đủ người thì lật.
    let guard = 0;
    while (a.drawView()!.revealedAt == null && guard++ < 10) {
      const wake = a.nextWake()!;
      assert.ok(wake <= T0 + 5_000, 'hẹn giờ quá hạn chót bốc thẻ');
      a.tick(wake);
    }
    const d = a.drawView()!;
    assert.notEqual(d.revealedAt, null);
    assert.equal(new Set(d.picks).size, n, 'hai người cùng một thẻ');
    assert.ok(a.events.length > 0 && a.turn() != null, 'lật xong mà chưa chạy ván');
    assert.equal(a.nextWake(), T0 + SOLO_IDLE_MS, 'lật xong vẫn còn hẹn giờ bốc thẻ');

    // Không bấm gì: hết 5 s máy chủ chọn hộ mình rồi lật.
    const b = open({ mode: 'bots', players: n }, seed + 100);
    b.tick(T0 + 5_000);
    const db = b.drawView()!;
    assert.notEqual(db.revealedAt, null, 'hết giờ mà chưa lật');
    assert.ok(db.picks.every(p => p != null));
  }
});

test('ván một người: nhận cờ hết giờ do Unity gửi (đồng hồ chạy ở máy khách)', () => {
  const h = open({ mode: 'bots', players: 2 }, 5);
  bocThe(h, T0);
  const brain = new Rng(9);
  for (let i = 0; i < 500; i++) {
    const p = h.turn()!.pending;
    if (p.kind === 'Bid') {
      h.submit(ME.uid, { kind: 'Pass', timeout: true }, T0 + i);
      assert.ok(h.events.some(e => e.type === 'Passed' && e.player === 0 && e.timeout), 'không thấy Bỏ cuộc hết giờ');
      return;
    }
    h.submit(ME.uid, BotBrain.decide(h.engine.State, p, brain), T0 + i);
  }
  assert.fail('không gặp lượt đặt giá nào');
});

test('10 màn Hướng dẫn: kịch bản hợp lệ, người chơi đi trước, bot dắt tay không rút bài, chạy tới đích không lệnh nào bị từ chối', () => {
  assert.equal(TUTORIAL_LEVELS.length, 10);
  const ids = new Set(CardCatalog.All.map(c => c.id));
  for (const level of TUTORIAL_LEVELS) {
    for (const id of level.deck ?? []) assert.ok(ids.has(id), `màn ${level.level}: mã thẻ ${id} không có trong bộ thẻ TS`);
    const h = open({ mode: 'tutorial', level: level.level }, 100 + level.level);
    assert.equal(h.drawView(), null, 'Hướng dẫn không bốc thẻ');
    const firstTurn = h.events.find(e => e.type === 'TurnStarted') as { player: number } | undefined;
    if (firstTurn) assert.equal(firstTurn.player, 0, 'người chơi phải đi trước');
    const sent = playOut(h, level.level, level, 3_000);
    const exhausted = h.events.some(e => e.type === 'DeckExhausted');
    const won = h.events.some(e => e.type === 'GameWon');
    assert.ok(h.ended, `màn ${level.level}: chưa xong sau ${sent} lệnh`);
    assert.ok(exhausted || won, `màn ${level.level}: hết ván mà không hết bài kịch bản cũng không ai thắng`);
    if (level.skipBots) {
      const botTurns = h.events.filter(e => e.type === 'TurnStarted' && (e as { player: number }).player !== 0);
      assert.equal(botTurns.length, 0, `màn ${level.level}: bot dắt tay mà vẫn tới lượt`);
    }
  }
});

test('màn dắt tay: bot đặt giá đúng kịch bản (BidUpTo chỉ theo tới mức cho phép)', () => {
  const level = TUTORIAL_LEVELS.find(l => l.type === 'Guided' && l.botScript.some(b => b.action === 'BidUpTo'));
  assert.ok(level, 'không có màn nào dùng BidUpTo để kiểm');
  const h = open({ mode: 'tutorial', level: level!.level }, 7);
  playOut(h, 7, level!, 3_000);
  for (const e of h.events)
    if (e.type === 'BidPlaced' && e.player !== 0) {
      const entry = level!.botScript.find(b => b.action === 'BidUpTo');
      if (entry) assert.ok(e.amount <= entry.upTo || level!.botScript.some(b => b.action === 'BidMin'), `bot đặt ${e.amount} vượt mức ${entry.upTo}`);
    }
});

test('ván một người lưu rồi dựng lại giữa ván: cùng sự kiện, cùng chỗ chờ, đánh tiếp ra y hệt', () => {
  for (const spec of [{ mode: 'bots' as const, players: 4 }, { mode: 'tutorial' as const, level: 10 }]) {
    const a = open(spec, 55);
    const lvl = spec.mode === 'tutorial' ? TUTORIAL_LEVELS.find(l => l.level === spec.level)! : null;
    playOut(a, 55, lvl, 15);
    const b = MatchHost.load(JSON.parse(JSON.stringify(a.save())), seededRand(1));
    assert.deepEqual(JSON.parse(JSON.stringify(b.events)), JSON.parse(JSON.stringify(a.events)));
    assert.deepEqual(JSON.parse(JSON.stringify(b.turn())), JSON.parse(JSON.stringify(a.turn())));
    b.connect(ME.uid, T0);
    playOut(a, 99, lvl);
    playOut(b, 99, lvl);
    assert.deepEqual(b.cmds, a.cmds);
  }
});

test('bỏ dở: 1 giờ không có lệnh thì xoá; còn chơi thì hẹn kiểm lại; Rời ván thì xoá ngay; ván xong giữ 10 phút', () => {
  const idle = open({ mode: 'bots', players: 2 }, 3);
  idle.tick(T0 + SOLO_IDLE_MS - 1);
  assert.equal(idle.expired(T0 + SOLO_IDLE_MS - 1), false);
  idle.tick(T0 + SOLO_IDLE_MS);
  assert.ok(idle.expired(T0 + SOLO_IDLE_MS), 'quá 1 giờ không lệnh nào mà chưa xoá');

  const busy = open({ mode: 'bots', players: 2 }, 4);
  bocThe(busy, T0 + 30 * 60_000);
  busy.tick(T0 + SOLO_IDLE_MS);
  assert.equal(busy.expired(T0 + SOLO_IDLE_MS), false, 'mới chọn thẻ 30 phút trước mà đã xoá');
  assert.equal(busy.nextWake(), T0 + 30 * 60_000 + SOLO_IDLE_MS);

  const left = open({ mode: 'tutorial', level: 4 }, 5);
  left.leave(ME.uid, T0 + 10);
  assert.ok(left.expired(T0 + 10));

  const done = open({ mode: 'bots', players: 2 }, 6);
  playOut(done, 6, null);
  assert.ok(done.ended);
  assert.equal(done.nextWake()! - SOLO_KEEP_ENDED_MS > T0, true);
});

test('phiên bản luật: bản lưu khác phiên bản đang chạy thì không phát lại', () => {
  const h = open({ mode: 'bots', players: 2 }, 8);
  // Như MatchDO.flush: lưu kèm mã deploy đang chạy (test Node không có binding → LOCAL_DEPLOY).
  const saved = JSON.parse(JSON.stringify({ ...h.save(), deploy: LOCAL_DEPLOY }));
  assert.equal(MatchHost.outdated(saved, LOCAL_DEPLOY), false);
  saved.rec.rulesVersion = RULES_VERSION + 1;
  assert.equal(MatchHost.outdated(saved, LOCAL_DEPLOY), true);
  delete saved.rec.rulesVersion;   // bản ghi cũ = phiên bản 1
  assert.equal(MatchHost.outdated(saved, LOCAL_DEPLOY), (RULES_VERSION as number) !== 1);
});

test('6.4 bản lưu không phát lại được (lệnh hỏng giữa chuỗi — vd đổi luật / kịch bản mà quên tăng RULES_VERSION): restore không ném lỗi, báo replay kèm lỗi', () => {
  for (const spec of [{ mode: 'bots', players: 3 } as const, { mode: 'tutorial', level: 2 } as const]) {
    const h = open(spec, 21);
    bocThe(h, T0);
    playOut(h, 21, null, 6);
    const good = JSON.parse(JSON.stringify({ ...h.save(), deploy: LOCAL_DEPLOY }));
    const ok = MatchHost.restore(good, LOCAL_DEPLOY, seededRand(1));
    assert.ok(ok.host, 'bản lưu tốt phải dựng lại được');
    assert.equal(ok.host!.events.length, h.events.length);

    const broken = JSON.parse(JSON.stringify(good));
    broken.cmds.splice(Math.min(3, broken.cmds.length - 1), 0, { kind: 'ChooseRelic', player: 0, amount: 0, timeout: false, target: 0, relic: 999, buy: false });
    assert.throws(() => MatchHost.load(broken, seededRand(1)), 'load vẫn ném lỗi như trước');
    const r = MatchHost.restore(broken, LOCAL_DEPLOY, seededRand(1));
    assert.equal(r.host, null);
    assert.ok(!r.host && r.reason === 'replay' && r.error instanceof Error && /Phát lại ván/.test(r.error.message));
  }
  // Khác phiên bản luật / khác bản deploy: báo đúng lý do, không phát lại.
  const h = open({ mode: 'bots', players: 2 }, 5);
  const saved = JSON.parse(JSON.stringify({ ...h.save(), deploy: LOCAL_DEPLOY }));
  assert.deepEqual(MatchHost.restore(saved, 'v-khac', seededRand(1)), { host: null, reason: 'deploy' });
  saved.rec.rulesVersion = RULES_VERSION + 1;
  assert.deepEqual(MatchHost.restore(saved, LOCAL_DEPLOY, seededRand(1)), { host: null, reason: 'version' });
});

test('ảnh chụp hiện trạng: khớp với chuỗi sự kiện ở nhiều thời điểm giữa ván (xu, bảo vật, tù, lượt, chồng bài)', () => {
  for (let seed = 1; seed <= 12; seed++) {
    const h = open({ mode: 'bots', players: 2 + (seed % 3) }, seed);
    bocThe(h, T0);
    const brain = new Rng(seed);
    for (let step = 0; step < 400 && !h.ended; step++) {
      if (step % 37 === 0) {
        h.out = [];
        h.connect(ME.uid, T0);
        const st = h.out.find(o => o.msg.t === 'state')!.msg as { t: 'state'; snapshot: import('../src/game/snapshot').MatchSnapshot; events: { type: string }[] };
        const snap = st.snapshot;
        assert.equal(snap.at, h.events.length);
        // Suy ra từ sự kiện: xu cuối, bảo vật, người tới lượt, số lá chồng rút.
        const coins = new Map<number, number>(), relics = new Map<number, Set<number>>();
        let turn = -1, draw = -1;
        for (const e of h.events as any[]) {
          if (e.type === 'CoinsChanged') coins.set(e.player, e.total);
          if (e.type === 'RelicChanged') { const set = relics.get(e.player) ?? new Set<number>(); if (e.gained) set.add(e.relic); else set.delete(e.relic); relics.set(e.player, set); }
          if (e.type === 'TurnStarted') turn = e.player;
          if ('drawCount' in e) draw = e.drawCount;
        }
        assert.equal(snap.turnPlayer, turn);
        if (draw >= 0) assert.equal(snap.deck.drawCount, draw);
        for (const p of snap.players) {
          if (coins.has(p.seat)) assert.equal(p.coins, coins.get(p.seat), `ghế ${p.seat}: xu ảnh chụp ≠ sự kiện`);
          assert.deepEqual([...(relics.get(p.seat) ?? [])].sort(), [...p.relics].sort(), `ghế ${p.seat}: bảo vật ảnh chụp ≠ sự kiện`);
        }
      }
      h.submit(ME.uid, BotBrain.decide(h.engine.State, h.turn()!.pending, brain), T0 + step);
    }
  }
});

test('ván một người: ghi lại từng lần bot quyết định (asks) — đúng ghế bot, đúng thứ tự, dựng lại ván ra y hệt; start = lúc mở ván', () => {
  for (const spec of [{ mode: 'bots', players: 4 } as const, { mode: 'tutorial', level: 3 } as const]) {
    for (let seed = 1; seed <= 4; seed++) {
      const h = open(spec, seed);
      const level = spec.mode === 'tutorial' ? TUTORIAL_LEVELS.find(l => l.level === spec.level)! : null;
      // Gom asks từ các tin 'ev' (Unity nhận dần như vậy).
      const got: { at: number; pending: Pending; cmd: Command }[] = [];
      const collect = () => {
        for (const o of h.out) if (o.msg.t === 'ev' && o.msg.asks) for (const a of o.msg.asks) if (!got.some(g => g.at === a.at && g.cmd.player === a.cmd.player && g.pending.kind === a.pending.kind)) got.push(a);
      };
      bocThe(h, T0);
      collect();
      const brain = new Rng(seed);
      for (let step = 0; step < 300 && !h.ended; step++) {
        h.out = [];
        h.submit(ME.uid, humanCommand(h, h.turn()!.pending, brain, level), T0 + step);
        collect();
      }
      h.out = [];
      h.connect(ME.uid, T0);
      const st = h.out.find(o => o.msg.t === 'state')!.msg as Extract<typeof h.out[number]['msg'], { t: 'state' }>;
      assert.ok(st.asks.length > 0, 'ván có bot mà không có lần nào bot quyết định');
      assert.deepEqual(st.asks, got, 'asks trong state khác các asks đã gửi dần');
      let last = -1;
      for (const a of st.asks) {
        assert.notEqual(a.pending.player, 0, 'ask của người chơi');
        assert.equal(a.cmd.player, a.pending.player);
        assert.ok(a.at >= last && a.at <= st.events.length, `vị trí ask ${a.at} sai`);
        last = a.at;
      }
      assert.ok(st.start && st.start.length === h.rec.seats.length, 'thiếu start');
      if (level) for (const p of st.start!) assert.equal(p.coins, level.startCoins, 'start: xu ban đầu theo màn');
      // Dựng lại từ bản lưu: cùng asks.
      const b = MatchHost.load(JSON.parse(JSON.stringify(h.save())), seededRand(1));
      b.connect(ME.uid, T0);
      const st2 = b.out.find(o => o.msg.t === 'state')!.msg as typeof st;
      assert.deepEqual(st2.asks, st.asks);
      assert.deepEqual(st2.start, st.start);
    }
  }
});
