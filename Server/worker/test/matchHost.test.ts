import { test } from 'node:test';
import assert from 'node:assert/strict';
import { BotBrain, Rng } from '../src/rules';
import { LOAD_WAIT_MS, MatchHost, MatchRecord, drawNumbers, parseCommand, turnOrder } from '../src/game/matchHost';
import { DECISION_MS, DRAW_LEAD_MS, DRAW_PICK_MS, DRAW_REVEAL_MS, JAIL_IN_MS, JAIL_OUT_MS, jailMs } from '../src/game/pacing';
import { DrawView } from '../src/game/protocol';
import { soloRecord } from '../src/game/solo';
import { SeatInfo } from '../src/game/types';
import { T0, seededRand } from './helpers';

function rec(humans: (string | null)[], seed = 4242): MatchRecord {
  const seats: SeatInfo[] = humans.map((uid, i) => ({
    seat: i, uid, player: { id: uid ?? `bot_${i}`, name: uid ?? `Bot ${i}`, characterId: 'char_capy_ca', isBot: uid == null, ready: false },
  }));
  return { matchId: 'm_test', seed, seats, createdAt: T0 };
}

/** Chạy hẹn giờ tới khi hết ván (hoặc quá số bước). Trả thời điểm cuối. */
function runToEnd(h: MatchHost, onTurn?: (now: number) => void): number {
  let now = T0;
  for (let i = 0; i < 20_000 && !h.ended; i++) {
    const next = h.nextWake();
    assert.ok(next != null, 'ván chưa xong mà không hẹn giờ nào — treo');
    now = Math.max(now, next!);
    onTurn?.(now);
    if (!h.ended) h.tick(now);
  }
  assert.ok(h.ended, 'ván không kết thúc');
  return now;
}

test('ván toàn bot tự chơi tới hết; kết quả xếp hạng đủ ghế, người thắng hạng 1', () => {
  for (let seed = 1; seed <= 30; seed++) {
    const n = 2 + (seed % 3);
    const h = MatchHost.create(rec(Array(n).fill(null), seed), T0, seededRand(seed));
    runToEnd(h);
    const r = h.getResult()!;
    assert.equal(r.ranks.length, n);
    assert.deepEqual([...r.ranks.map(x => x.rank)], Array.from({ length: n }, (_, i) => i + 1));
    if (r.winner >= 0) assert.equal(r.ranks[0].seat, r.winner);
    assert.ok(h.out.some(o => o.msg.t === 'over'));
    assert.ok(h.justEnded);
  }
});

test('người thật không làm gì: hết giờ thì máy chủ làm hộ (đặt giá → Bỏ cuộc hết giờ), ván vẫn xong', () => {
  const h = MatchHost.create(rec(['u1', null, null]), T0, seededRand(7));
  h.connect('u1', T0);
  let sawDeadline = false;
  runToEnd(h, () => {
    const turn = h.turn();
    if (turn && turn.pending.player === 0) {
      assert.equal(turn.by, 'human');
      assert.ok(turn.deadline != null);
      sawDeadline = true;
    }
  });
  assert.ok(sawDeadline, 'chưa lần nào tới lượt người thật');
  const timeoutPass = h.events.find(e => e.type === 'Passed' && e.player === 0 && e.timeout);
  assert.ok(timeoutPass, 'không thấy Bỏ cuộc vì hết giờ');
});

test('hạn chót = hoạt ảnh xong + 18 s cho lượt đặt giá của người thật', () => {
  const h = MatchHost.create(rec(['u1', null]), T0, seededRand(3));
  h.connect('u1', T0);
  let checked = false;
  runToEnd(h, now => {
    const t = h.turn();
    if (!checked && t?.by === 'human' && t.pending.kind === 'Bid') {
      // Lượt vừa tới: deadline nằm trong [now + 18 s, now + 18 s + hoạt ảnh tối đa vài giây].
      assert.ok(t.deadline! - now >= 0);
      assert.ok(t.deadline! - now <= DECISION_MS.Bid + 15_000);
      checked = true;
    }
  });
  assert.ok(checked);
});

test('người thật tự đánh: lệnh đúng lượt được nhận, sai lượt / sai giá bị từ chối với câu của lõi luật', () => {
  const h = MatchHost.create(rec(['u1', 'u2']), T0, seededRand(11));
  h.connect('u1', T0);
  h.connect('u2', T0);
  const brain = seededRand(99);
  let accepted = 0, rejectedChecked = false;
  let now = T0;
  for (let i = 0; i < 5000 && !h.ended; i++) {
    const t = h.turn();
    if (t?.by === 'human') {
      const seat = t.pending.player;
      const uid = seat === 0 ? 'u1' : 'u2';
      const other = seat === 0 ? 'u2' : 'u1';
      if (!rejectedChecked && t.pending.kind === 'Bid') {
        h.out = [];
        h.submit(other, { kind: 'Pass' }, now);
        assert.deepEqual(h.out[0]?.msg, { t: 'reject', error: `Chưa tới lượt ghế ${1 - seat} (đang chờ ghế ${seat}).` });
        h.out = [];
        h.submit(uid, { kind: 'Bid', amount: t.pending.minBid - 1 }, now);
        assert.deepEqual(h.out[0]?.msg, { t: 'reject', error: `Giá ${t.pending.minBid - 1} thấp hơn mức tối thiểu ${t.pending.minBid}.` });
        rejectedChecked = true;
      }
      const cmd = BotBrain.decide(h.engine.State, t.pending, new Rng(Math.floor(brain() * 1e9)));
      const before = h.cmds.length;
      h.submit(uid, cmd, now);
      assert.equal(h.cmds.length, before + 1, 'lệnh hợp lệ bị từ chối');
      accepted++;
    } else {
      now = Math.max(now, h.nextWake()!);
      h.tick(now);
    }
  }
  assert.ok(h.ended);
  assert.ok(accepted > 10);
  assert.ok(rejectedChecked);
});

test('rớt mạng: tới lượt thì bot làm hộ; vào lại nhận đủ sự kiện từ đầu ván', () => {
  const h = MatchHost.create(rec(['u1', null]), T0, seededRand(5));
  h.connect('u1', T0);
  let now = T0;
  // Chờ tới lượt người thật rồi rớt mạng.
  while (h.turn()?.by !== 'human') { now = h.nextWake()!; h.tick(now); }
  h.disconnect('u1', now);
  assert.equal(h.turn()!.by, 'bot', 'rớt mạng giữa lượt mà máy chủ không làm hộ');
  for (let i = 0; i < 30; i++) { now = h.nextWake()!; h.tick(now); }
  h.out = [];
  assert.equal(h.connect('u1', now), 0);
  const st = h.out.find(o => o.msg.t === 'state')!.msg as { t: 'state'; events: unknown[]; you: number };
  assert.equal(st.you, 0);
  assert.equal(st.events.length, h.events.length);
  assert.ok(h.out.some(o => o.msg.t === 'presence'));
});

/**
 * Kết quả xếp đúng như bục thắng (VictoryPodiumView.Rank): mỗi ghế một dòng, hạng 1..n, người thắng đầu; còn lại nhiều
 * bảo vật, rồi nhiều xu, rồi ghế nhỏ. Cờ left đúng với danh sách đã Rời ván.
 */
function assertPodiumRanks(h: MatchHost): void {
  const r = h.getResult()!;
  const players = h.engine.State.players;
  assert.equal(r.ranks.length, players.length, 'số dòng hạng khác số ghế');
  assert.equal(new Set(r.ranks.map(x => x.seat)).size, players.length, 'một ghế xuất hiện hai lần');
  assert.deepEqual(r.ranks.map(x => x.rank), players.map((_, i) => i + 1));
  const rest = players.filter(p => p.id !== r.winner)
    .sort((a, b) => b.relicCount - a.relicCount || b.coins - a.coins || a.id - b.id).map(p => p.id);
  assert.deepEqual(r.ranks.map(x => x.seat), [...(r.winner >= 0 ? [r.winner] : []), ...rest], 'thứ tự khác bục thắng');
  for (const x of r.ranks) assert.equal(x.left, h.left.includes(x.seat), `cờ left của ghế ${x.seat} sai`);
}

test('rời ván: bot đánh thay tới hết; hạng vẫn xếp như bục thắng, người rời chỉ mang cờ left', () => {
  // Luật cũ "rời ván xếp chót" đã bỏ (user chốt 30/11/2026). Seed 8: ghế 0 đã rời mà bot đánh thay vẫn thắng.
  const h = MatchHost.create(rec(['u1', 'u2', null]), T0, seededRand(8));
  h.connect('u1', T0);
  h.connect('u2', T0);
  h.leave('u1', T0);
  h.out = [];
  h.submit('u1', { kind: 'Pass' }, T0);
  assert.equal(h.out[0]?.msg.t, 'reject');
  runToEnd(h);
  assertPodiumRanks(h);
  const r = h.getResult()!;
  assert.equal(r.ranks.find(x => x.seat === 0)!.left, true);
});

test('người đã Rời ván mà thắng: hạng 1, đúng một dòng; số dòng hạng = số ghế', () => {
  let leaverWon = 0;
  for (let seed = 1; seed <= 20; seed++) {
    const n = 2 + (seed % 3);
    const uids = Array.from({ length: n }, (_, i) => `u${i}`);
    const h = MatchHost.create(rec(uids, seed), T0, seededRand(seed));
    for (const u of uids) h.connect(u, T0);
    for (const u of uids) h.leave(u, T0);   // cả bàn rời: bot đánh thay mọi ghế, ai thắng cũng là người đã rời
    runToEnd(h);
    assertPodiumRanks(h);
    const r = h.getResult()!;
    if (r.winner >= 0) {
      leaverWon++;
      assert.deepEqual([r.ranks[0].seat, r.ranks[0].rank, r.ranks[0].left], [r.winner, 1, true]);
      assert.equal(r.ranks.filter(x => x.seat === r.winner).length, 1);
    }
    // Màn Vào lại lấy hạng theo từng ghế: không ai có hạng lớn hơn số ghế.
    const info = h.resumeInfo('u0')!;
    assert.deepEqual(info.seats.map(s => s.rank).sort(), Array.from({ length: n }, (_, i) => i + 1));
  }
  assert.ok(leaverWon > 0, '20 ván không ván nào có người thắng — không kiểm được');
});

test('lưu rồi dựng lại giữa ván: cùng sự kiện, cùng chỗ chờ, đánh tiếp ra y hệt', () => {
  const a = MatchHost.create(rec(['u1', null, null], 77), T0, seededRand(1));
  let now = T0;
  for (let i = 0; i < 60; i++) { now = a.nextWake()!; a.tick(now); }
  const saved = JSON.parse(JSON.stringify(a.save()));
  const b = MatchHost.load(saved, seededRand(1));
  assert.deepEqual(JSON.parse(JSON.stringify(b.events)), JSON.parse(JSON.stringify(a.events)));
  assert.deepEqual(JSON.parse(JSON.stringify(b.turn())), JSON.parse(JSON.stringify(a.turn())));
  // Đánh tiếp tới hết: hai bản phải ra cùng chuỗi lệnh (máy ngẫu nhiên của bot được lưu lại; giờ "nghĩ" thì khác
  // nhau nhưng không đổi quyết định). Người ở ghế 0 chưa kết nối nên bot đánh thay cả hai bản.
  runToEnd(a);
  runToEnd(b);
  assert.deepEqual(b.cmds, a.cmds);
  assert.deepEqual(JSON.parse(JSON.stringify(b.getResult())), JSON.parse(JSON.stringify(a.getResult())));
});

// ============================================================
//  CHỜ LOAD + BỐC THẺ CHỌN LƯỢT
// ============================================================

/** Tin cuối cùng loại t trong h.out. */
// eslint-disable-next-line @typescript-eslint/no-explicit-any
function lastMsg(h: MatchHost, t: string): any {
  return [...h.out].reverse().find(o => o.msg.t === t)?.msg;
}

test('chờ load: đủ người thật báo loaded thì bốc thẻ ngay; chưa đủ thì chờ tới 60 s rồi bắt đầu luôn', () => {
  const a = MatchHost.create(rec(['u1', 'u2', null]), T0, seededRand(21));
  assert.equal(a.nextWake(), T0 + LOAD_WAIT_MS);
  a.out = [];
  a.submit('u1', { kind: 'Pass' }, T0);
  assert.deepEqual(a.out[0]?.msg, { t: 'reject', error: 'Ván chưa bắt đầu — đang chờ mọi người vào bàn.' });
  a.connect('u1', T0 + 1_000);
  a.connect('u2', T0 + 1_000);
  assert.equal(a.nextWake(), T0 + LOAD_WAIT_MS, 'mới kết nối (chưa load xong) mà đã bắt đầu');
  a.markLoaded('u1', T0 + 2_000);
  assert.equal(a.nextWake(), T0 + LOAD_WAIT_MS, 'mới một người load xong mà đã bắt đầu');
  a.out = [];
  a.markLoaded('u2', T0 + 4_000);
  const d = lastMsg(a, 'draw');
  assert.ok(d, 'đủ người load xong mà chưa mở bốc thẻ');
  assert.equal(d.draw.deadline, T0 + 4_000 + DRAW_LEAD_MS + DRAW_PICK_MS);

  const b = MatchHost.create(rec(['u1', 'u2']), T0, seededRand(22));
  b.connect('u1', T0);
  b.markLoaded('u1', T0 + 1_000);
  b.out = [];
  b.tick(T0 + LOAD_WAIT_MS - 1);
  assert.equal(lastMsg(b, 'draw'), undefined);
  b.tick(T0 + LOAD_WAIT_MS);
  assert.ok(lastMsg(b, 'draw'), 'quá 60 s mà chưa bắt đầu');

  // Người chưa load bấm Rời ván thì không chờ người đó nữa.
  const c = MatchHost.create(rec(['u1', 'u2']), T0, seededRand(23));
  c.markLoaded('u1', T0);
  c.out = [];
  c.leave('u2', T0 + 500);
  assert.ok(lastMsg(c, 'draw'));
});

test('số trên thẻ: hoán vị 1..n, cùng hạt giống ra cùng kết quả; thứ tự lượt theo vòng bàn từ người số 1', () => {
  for (let n = 2; n <= 4; n++) {
    for (let seed = 1; seed <= 50; seed++) {
      const nums = drawNumbers(seed, n);
      assert.deepEqual([...nums].sort(), Array.from({ length: n }, (_, i) => i + 1));
      assert.deepEqual(drawNumbers(seed, n), nums);
    }
  }
  assert.deepEqual(turnOrder(2, 4), [2, 3, 0, 1]);
  assert.deepEqual(turnOrder(0, 3), [0, 1, 2]);
  assert.deepEqual(turnOrder(1, 2), [1, 0]);
});

test('bàn toàn bot: bot chọn trong 0,5–2,5 s (sau đệm DRAW_LEAD_MS), lật sớm; người số 1 đi đầu, cả ván theo vòng bàn từ người đó', () => {
  const firsts = new Set<number>();
  for (let seed = 1; seed <= 40; seed++) {
    const n = 2 + (seed % 3);
    const h = MatchHost.create(rec(Array(n).fill(null), seed), T0, seededRand(seed));
    const d0 = lastMsg(h, 'draw').draw as DrawView;
    assert.equal(d0.numbers, null, 'lộ số trước lúc lật');
    let now = T0;
    while (h.drawView()!.revealedAt == null) { now = h.nextWake()!; h.tick(now); }
    assert.ok(now >= T0 + DRAW_LEAD_MS + 500 && now <= T0 + DRAW_LEAD_MS + 2_500, `lật lúc ${now - T0} ms`);
    const picks = h.out.filter(o => o.msg.t === 'drawPick').map(o => o.msg as { t: 'drawPick'; seat: number; slot: number });
    assert.equal(picks.length, n);
    assert.equal(new Set(picks.map(p => p.slot)).size, n, 'hai ghế cùng một thẻ');
    const d = h.drawView()!;
    assert.equal(d.numbers![d.picks[d.first!]!], 1, 'người đi đầu không bốc số 1');
    assert.deepEqual(d.order, turnOrder(d.first!, n));
    firsts.add(d.first!);
    // Sự kiện mở ván phát ngay sau tin lật; lượt đầu của vòng 1 là người số 1, rồi theo vòng bàn.
    const iReveal = h.out.findIndex(o => o.msg.t === 'drawReveal');
    assert.equal(h.out[iReveal + 1]?.msg.t, 'ev');
    runToEnd(h);
    const round1 = h.events.filter(e => e.type === 'TurnStarted' && e.round === 1).map(e => (e as { player: number }).player);
    assert.deepEqual(round1, d.order!.filter(s => round1.includes(s)), 'vòng 1 không theo thứ tự lượt mới');
    assert.equal(round1[0], d.first);
  }
  assert.ok(firsts.size > 1, 'người đi đầu lúc nào cũng là một ghế');
});

test('người thật chọn thẻ: thẻ đã có người lấy bị từ chối, không chọn hai lần, cả bàn chọn xong thì lật ngay', () => {
  const h = MatchHost.create(rec(['u1', 'u2']), T0, seededRand(31));
  h.connect('u1', T0); h.connect('u2', T0);
  h.out = [];
  h.pick('u1', 0, T0);
  assert.equal(lastMsg(h, 'reject')?.error, 'Không phải lúc bốc thẻ.');
  h.markLoaded('u1', T0); h.markLoaded('u2', T0);
  h.out = [];
  h.submit('u1', { kind: 'Pass' }, T0 + 100);
  assert.equal(lastMsg(h, 'reject')?.error, 'Ván chưa bắt đầu — đang bốc thẻ chọn lượt.');
  h.out = [];
  h.pick('u1', 5, T0 + 200);
  assert.equal(lastMsg(h, 'reject')?.error, 'Không có thẻ này.');
  h.out = [];
  h.pick('u1', 1, T0 + 300);
  assert.deepEqual(h.out.map(o => o.msg), [{ t: 'drawPick', seat: 0, slot: 1 }]);
  assert.equal(h.out[0].to, 'all');
  h.out = [];
  h.pick('u2', 1, T0 + 301);
  assert.deepEqual(h.out, [{ to: 1, msg: { t: 'reject', error: 'Thẻ này đã có người chọn.' } }]);
  h.out = [];
  h.pick('u1', 0, T0 + 400);
  assert.equal(lastMsg(h, 'reject')?.error, 'Bạn đã chọn thẻ rồi.');
  // Người vào lại giữa lúc bốc: thấy ai đã chọn thẻ nào, chưa thấy số.
  h.out = [];
  h.connect('u2', T0 + 500);
  const st = lastMsg(h, 'state');
  assert.deepEqual(st.draw.picks, [1, null]);
  assert.equal(st.draw.numbers, null);
  assert.deepEqual(st.events, []);
  h.out = [];
  h.pick('u2', 0, T0 + 600);
  const rv = lastMsg(h, 'drawReveal');
  assert.ok(rv, 'cả bàn chọn xong mà chưa lật');
  assert.equal(rv.draw.revealedAt, T0 + 600);
  assert.deepEqual(rv.draw.picks, [1, 0]);
  const ev = lastMsg(h, 'ev');
  assert.equal(ev.from, 0);
  assert.ok(ev.events.length > 3);
  // Lượt đầu tới sau khi pop-up đóng + hoạt ảnh mở ván.
  const t = h.turn()!;
  assert.equal(t.pending.player, rv.draw.first);
  assert.ok(t.deadline! >= T0 + 600 + DRAW_REVEAL_MS + DECISION_MS.Bid);
});

test('hết 5 giây: ai chưa chọn thì máy chủ chọn hộ, rồi lật cùng lúc', () => {
  const h = MatchHost.create(rec(['u1', 'u2', 'u3']), T0, seededRand(41));
  for (const u of ['u1', 'u2', 'u3']) { h.connect(u, T0); h.markLoaded(u, T0); }
  h.pick('u2', 2, T0 + 1_000);
  assert.equal(h.nextWake(), T0 + DRAW_LEAD_MS + DRAW_PICK_MS);
  h.out = [];
  h.tick(T0 + DRAW_LEAD_MS + DRAW_PICK_MS);
  const rv = lastMsg(h, 'drawReveal');
  assert.ok(rv);
  assert.equal(rv.draw.picks[1], 2);
  assert.deepEqual([...rv.draw.picks].sort(), [0, 1, 2]);
  assert.equal(h.out.filter(o => o.msg.t === 'drawPick').length, 0, 'chọn hộ lúc hết giờ không gửi từng lượt chọn');
});

test('lưu rồi dựng lại giữa lúc bốc thẻ và sau khi lật: ra y hệt', () => {
  const a = MatchHost.create(rec(['u1', null, null], 77), T0, seededRand(1));
  a.markLoaded('u1', T0);
  a.pick('u1', 2, T0 + 100);
  const mid = MatchHost.load(JSON.parse(JSON.stringify(a.save())), seededRand(1));
  assert.deepEqual(mid.drawView(), a.drawView());
  assert.equal(mid.nextWake(), a.nextWake());

  let now = T0;
  for (let i = 0; i < 60; i++) { now = a.nextWake()!; a.tick(now); }
  const b = MatchHost.load(JSON.parse(JSON.stringify(a.save())), seededRand(1));
  assert.deepEqual(b.drawView(), a.drawView());
  assert.deepEqual(JSON.parse(JSON.stringify(b.events)), JSON.parse(JSON.stringify(a.events)));
  assert.deepEqual(JSON.parse(JSON.stringify(b.turn())), JSON.parse(JSON.stringify(a.turn())));
  runToEnd(a);
  runToEnd(b);
  assert.deepEqual(b.cmds, a.cmds);
});

test('đọc lệnh: điền ghế người gửi, không cho tự đặt cờ timeout, sai kiểu thì bỏ', () => {
  assert.deepEqual(parseCommand({ kind: 'Pass', player: 3, timeout: true }, 1),
    { kind: 'Pass', player: 1, amount: 0, timeout: false, target: 0, relic: 0, buy: false });
  assert.equal(parseCommand({ kind: 'Hack' }, 0), null);
  assert.equal(parseCommand('Bid', 0), null);
  assert.equal(parseCommand({ kind: 'Bid', amount: 2.5 }, 0)!.amount, 0);
});

test('nhịp lồng giam: vào tù cộng 1,22 s, ra tù 0,5 s, nhiều người cùng lúc chỉ tính một lần, đang ở tù thì không tính lại', () => {
  const st = (inJail: boolean) => ({ inJail, jailLeft: inJail ? 1 : 0, pendingJail: 0, frozenNext: false, buffs: [] });
  const jailed = new Set<number>();
  const ev = (type: 'StatusChanged' | 'JailReleased', player: number, inJail: boolean) => ({ type, player, status: st(inJail) }) as never;
  assert.equal(jailMs([ev('StatusChanged', 0, true), ev('StatusChanged', 2, true)], jailed), JAIL_IN_MS);
  assert.deepEqual([...jailed].sort(), [0, 2]);
  assert.equal(jailMs([ev('StatusChanged', 0, true)], jailed), 0, 'đang ở tù, đổi trạng thái khác thì không hạ lồng lại');
  assert.equal(jailMs([ev('JailReleased', 0, false)], jailed), JAIL_OUT_MS);
  assert.equal(jailMs([ev('StatusChanged', 1, false)], jailed), 0);

  // Cả ván: mỗi lần có người vào tù thì giờ chờ lượt kế cộng thêm, và ván vẫn chạy tới hết.
  let seen = 0;
  for (let seed = 1; seed <= 20 && seen === 0; seed++) {
    const h = MatchHost.create(rec([null, null, null], seed), T0, seededRand(seed));
    runToEnd(h);
    seen += h.events.filter(e => e.type === 'StatusChanged' && e.status.inJail).length;
  }
  assert.ok(seen > 0, '20 ván không ai vào tù — không kiểm được');
});

// ============================================================
//  RỚT MẠNG ĐÚNG LƯỢT MÌNH → NỐI LẠI KỊP THÌ GIÀNH LẠI LƯỢT
// ============================================================

/** Chạy hẹn giờ tới lượt Đặt giá đầu tiên do người thật tự quyết. Trả thời điểm lượt tới. */
function toHumanBid(h: MatchHost): number {
  let now = T0;
  for (let i = 0; i < 5_000; i++) {
    const t = h.turn();
    if (t?.by === 'human' && t.pending.kind === 'Bid') return now;
    now = Math.max(now, h.nextWake()!);
    h.tick(now);
  }
  return assert.fail('không tới lượt Đặt giá của người thật');
}

test('rớt mạng giữa lượt Đặt giá: bot làm hộ; nối lại trước giờ bot quyết thì giành lại lượt, chạy tiếp tới hạn cũ', () => {
  const h = MatchHost.create(rec(['u1', null]), T0, seededRand(5));
  h.connect('u1', T0);
  toHumanBid(h);
  const deadline = h.turn()!.deadline!;
  // Rớt mạng 2 s sau khi hoạt ảnh xong (còn ~16 s).
  const dc = deadline - DECISION_MS.Bid + 2_000;
  h.disconnect('u1', dc);
  assert.deepEqual([h.turn()!.by, h.turn()!.deadline], ['bot', null], 'rớt mạng giữa lượt mà máy chủ không làm hộ');
  const botAt = h.nextWake()!;
  assert.ok(botAt >= dc + 3_000 && botAt <= dc + 5_000, `bot quyết sau ${botAt - dc} ms`);

  // Nối lại 1 s sau — bot chưa quyết.
  h.out = [];
  assert.equal(h.connect('u1', dc + 1_000), 0);
  assert.deepEqual(h.out.map(o => [o.to, o.msg.t]), [[0, 'state'], ['all', 'presence'], ['all', 'ev']],
    "'state' cho người vừa nối phải đi trước 'ev' rỗng cho cả bàn");
  const st = lastMsg(h, 'state');
  assert.deepEqual([st.turn.by, st.turn.deadline], ['human', deadline], "'state' chưa mang lượt đã trả cho người thật");
  const ev = lastMsg(h, 'ev');
  assert.equal(ev.from, h.events.length);
  assert.deepEqual(ev.events, []);
  assert.deepEqual([ev.turn.by, ev.turn.deadline], ['human', deadline]);
  assert.deepEqual([h.turn()!.by, h.turn()!.deadline], ['human', deadline], 'không cộng thêm giờ');
  assert.equal(h.nextWake(), deadline, 'hẹn giờ chưa dời về hạn cũ');

  // Giờ bot định quyết trôi qua: không còn gì xảy ra.
  const before = h.cmds.length;
  h.tick(botAt);
  assert.equal(h.cmds.length, before, 'đã trả lượt mà bot vẫn làm hộ');

  // Lệnh của chính người đó được nhận.
  h.out = [];
  h.submit('u1', { kind: 'Pass' }, botAt + 100);
  assert.equal(lastMsg(h, 'reject'), undefined);
  assert.equal(h.cmds.length, before + 1);
  assert.deepEqual([h.cmds[before].player, h.cmds[before].kind, h.cmds[before].timeout], [0, 'Pass', false]);
});

test('rớt mạng giữa lượt Đặt giá, nối lại sau khi bot đã quyết: không đổi gì, lệnh bot giữ nguyên', () => {
  const h = MatchHost.create(rec(['u1', null]), T0, seededRand(5));
  h.connect('u1', T0);
  toHumanBid(h);
  const deadline = h.turn()!.deadline!;
  h.disconnect('u1', deadline - DECISION_MS.Bid + 2_000);
  const botAt = h.nextWake()!;
  const before = h.cmds.length;
  h.tick(botAt);
  assert.equal(h.cmds.length, before + 1, 'tới giờ mà bot chưa làm hộ');
  const botCmd = h.cmds[before];
  assert.deepEqual([botCmd.player, botCmd.timeout], [0, false]);
  assert.notEqual(h.turn()!.pending.player, 0, 'test giả định lượt kế không phải ghế 0');

  const turn = JSON.stringify(h.turn());
  const wake = h.nextWake();
  h.out = [];
  assert.ok(botAt + 500 < deadline);
  h.connect('u1', botAt + 500);   // còn trước hạn cũ, nhưng bot đã đi
  assert.deepEqual(h.out.map(o => o.msg.t), ['state', 'presence']);
  assert.equal(JSON.stringify(h.turn()), turn);
  assert.equal(h.nextWake(), wake);
  assert.deepEqual(h.cmds.length, before + 1);
  assert.deepEqual(h.cmds[before], botCmd);
});

test('rời ván / rớt mạng lúc còn ít giờ: bot quyết đúng hạn cũ; người Rời ván nối lại không giành lại lượt', () => {
  // Rời ván lúc còn 1 s.
  const a = MatchHost.create(rec(['u1', null]), T0, seededRand(5));
  a.connect('u1', T0);
  toHumanBid(a);
  const deadline = a.turn()!.deadline!;
  a.leave('u1', deadline - 1_000);
  assert.equal(a.turn()!.by, 'bot');
  assert.equal(a.nextWake(), deadline, 'bot quyết muộn hơn hạn cũ');
  a.out = [];
  assert.equal(a.connect('u1', deadline - 500), 0);
  assert.deepEqual(a.out.map(o => o.msg.t), ['state'], 'người đã rời mà vẫn giành lại lượt');
  assert.equal(lastMsg(a, 'state').turn.by, 'bot');
  assert.equal(a.nextWake(), deadline);
  a.out = [];
  a.submit('u1', { kind: 'Pass' }, deadline - 400);
  assert.equal(lastMsg(a, 'reject')?.error, 'Lượt này máy chủ đang làm hộ.');
  const before = a.cmds.length;
  a.tick(deadline);
  assert.equal(a.cmds.length, before + 1);
  assert.deepEqual([a.cmds[before].player, a.cmds[before].timeout], [0, false], 'phải là bot làm hộ, không phải hết giờ');

  // Rớt mạng lúc còn 1 s: bot cũng quyết đúng hạn cũ, nhưng nối lại kịp thì vẫn giành lại.
  const b = MatchHost.create(rec(['u1', null]), T0, seededRand(5));
  b.connect('u1', T0);
  toHumanBid(b);
  const d2 = b.turn()!.deadline!;
  b.disconnect('u1', d2 - 1_000);
  assert.equal(b.nextWake(), d2);
  b.connect('u1', d2 - 500);
  assert.deepEqual([b.turn()!.by, b.turn()!.deadline], ['human', d2]);
});

test('người thật rớt mạng từ trước khi tới lượt: nối lại giữa lượt vẫn giành lại; bản lưu cũ thiếu humanAt thì bot làm nốt', () => {
  // u1 không kết nối: chờ load hết 60 s rồi bot làm hộ mọi lượt của ghế 0.
  const h = MatchHost.create(rec(['u1', null]), T0, seededRand(5));
  let now = T0;
  for (let i = 0; i < 5_000; i++) {
    const t = h.turn();
    if (t?.pending.player === 0 && t.pending.kind === 'Bid') break;
    now = Math.max(now, h.nextWake()!);
    h.tick(now);
  }
  assert.equal(h.turn()?.by, 'bot');
  // Lưu rồi dựng lại (Durable Object thức dậy) trước giờ bot quyết; thêm một bản lưu kiểu cũ không có humanAt.
  const saved = JSON.parse(JSON.stringify(h.save()));
  const humanAt: number = saved.due.humanAt;
  assert.equal(saved.due.kind, 'bot');
  assert.ok(humanAt - now >= DECISION_MS.Bid, 'hạn chót lẽ ra phải là hoạt ảnh xong + 18 s');
  assert.ok(saved.due.at <= humanAt);
  const old = JSON.parse(JSON.stringify(saved));
  delete old.due.humanAt;

  const a = MatchHost.load(saved, seededRand(1));
  a.connect('u1', now);
  assert.deepEqual([a.turn()!.by, a.turn()!.deadline], ['human', humanAt]);
  assert.equal(a.nextWake(), humanAt);

  const b = MatchHost.load(old, seededRand(1));
  b.connect('u1', now);
  assert.equal(b.turn()!.by, 'bot');
  assert.equal(b.nextWake(), saved.due.at);
});

// ============================================================
//  ĐỆM TRƯỚC KHI ĐẾM GIỜ BỐC THẺ (ván online)
// ============================================================

test('bốc thẻ: ván online cộng đệm 1,5 s vào hạn chót và giờ máy chọn; ván một người (Chơi với máy) thì không', () => {
  for (let seed = 1; seed <= 20; seed++) {
    const h = MatchHost.create(rec(['u1', null, null], seed), T0, seededRand(seed));
    h.connect('u1', T0);
    h.out = [];
    const t = T0 + 3_000;
    h.markLoaded('u1', t);   // cả bàn load xong → gửi 'draw' lúc t
    const d = lastMsg(h, 'draw');
    assert.equal(d.serverTime, t);
    assert.equal(d.draw.deadline, t + DRAW_LEAD_MS + DRAW_PICK_MS);
    const firstBot = h.nextWake()!;
    assert.ok(firstBot >= t + DRAW_LEAD_MS + 500 && firstBot <= t + DRAW_LEAD_MS + 2_500, `máy chọn lúc ${firstBot - t} ms`);
    h.out = [];
    h.tick(t + DRAW_LEAD_MS + 499);
    assert.equal(h.out.filter(o => o.msg.t === 'drawPick').length, 0, 'máy chọn thẻ trước khi hết đệm');
  }
  const me = { uid: 'u1', name: 'Bé Thử', characterId: 'char_capy_ca' };
  for (let seed = 1; seed <= 20; seed++) {
    const h = MatchHost.create(soloRecord('m_solo0000000', seed, me, { mode: 'bots', players: 3 }, T0), T0, seededRand(seed));
    const t = T0 + 2_000;
    h.markLoaded('u1', t);   // máy dựng sân xong mới báo (30/11/2026) — bốc thẻ tính từ lúc này
    assert.equal(h.drawView()!.deadline, t + DRAW_PICK_MS, 'Chơi với máy không được cộng đệm');
    const firstBot = h.nextWake()!;
    assert.ok(firstBot >= t + 500 && firstBot <= t + 2_500, `Chơi với máy: máy chọn lúc ${firstBot - t} ms`);
  }
});

// ============================================================
//  HẾT VÁN KHI NGƯỜI CHƠI VẮNG → CÒN GIỮ "VÁN ĐANG CHƠI"
// ============================================================

test('hết ván: chỉ người đang kết nối bị gỡ "ván đang chơi"; người vắng giữ, nối lại thì nhận kết quả (và được gỡ)', () => {
  const h = MatchHost.create(rec(['u1', 'u2', 'u3', null]), T0, seededRand(5));
  for (const u of ['u1', 'u2', 'u3']) { h.connect(u, T0); h.markLoaded(u, T0); }
  h.disconnect('u2', T0 + 100);   // u2 rớt mạng / tắt game, không quay lại tới hết ván
  h.leave('u3', T0 + 200);        // u3 Rời ván — matchDO gỡ con trỏ ngay lúc rời
  // Như matchDO: mở ván thì mọi người thật có "ván đang chơi"; rời ván gỡ ngay; hết ván gỡ người trong onlineUids().
  const pointers = new Set(['u1', 'u2']);
  const end = runToEnd(h);
  assert.ok(h.justEnded);
  assert.deepEqual(h.onlineUids(), ['u1'], 'chỉ người đang kết nối lúc ván xong');
  for (const uid of h.onlineUids()) pointers.delete(uid);
  assert.deepEqual([...pointers], ['u2'], 'người vắng phải còn giữ "ván đang chơi" để /v1/me trả matchId');

  // u2 mở lại game, đường /resume: ván đã xong (ended = true) kèm hạng → index.ts gỡ con trỏ.
  const info = h.resumeInfo('u2')!;
  assert.equal(info.ended, true);
  assert.ok(info.seats.every(s => s.rank >= 1 && s.rank <= 4));

  // Hoặc nối thẳng vào ván: 'state' mang kết quả; ván online đã xong nên matchDO.fetch gỡ con trỏ.
  h.out = [];
  assert.equal(h.connect('u2', end + 1_000), 1);
  assert.deepEqual(lastMsg(h, 'state').result, h.getResult());
  assert.ok(h.ended && !h.solo);
});
