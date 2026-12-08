// Cặp bảo vật — Xung khắc & Cộng hưởng (Docs/HANDOFF_Coinpybara_XungKhacCongHuong.md, RULES_VERSION 3, 06/12/2026).
import { test } from 'node:test';
import assert from 'node:assert/strict';
import {
  BotBrain, Command, MatchConfig, MatchEngine, MatchEvent, MatchState, PAIR_KINDS, Pending, PlayerState, RelicPair, Rng, dealPairs, matchConfig,
} from '../src/rules';
import { eventMs, PAIR_BOT_MS, PAIR_HUMAN_MS, PAIRS_INTRO_MS } from '../src/game/pacing';
import { MatchHost } from '../src/game/matchHost';
import { applySections, extractSection, validateSection } from '../src/game/economy/overrides';
import { economyConfig } from '../src/game/economy/config';
import { onlineRecord } from './playHelpers';
import { T0, seededRand } from './helpers';

const PAIRS = { resonanceCoins: 3, conflictCoins: 3 };
const byKind = (pairs: RelicPair[], k: RelicPair['kind']) => pairs.find(p => p.kind === k)!;

/** Chạy ván tới hết: ghế 0 luôn đặt đúng mức tối thiểu, ghế khác bỏ cuộc; chọn bảo vật = lựa chọn đầu; Chợ đen không mua. */
function play(cfg: MatchConfig): { eng: MatchEngine; ev: MatchEvent[] } {
  const eng = new MatchEngine(cfg);
  eng.start();
  const ev: MatchEvent[] = [...eng.takeEvents()];
  for (let i = 0; i < 500; i++) {
    const p = eng.Pending!;
    if (p.isOver || p.kind === 'Halted') break;
    let c: Command;
    switch (p.kind) {
      case 'Bid': c = p.player === 0 && eng.State.player(0)!.coins >= p.minBid ? Command.bid(0, p.minBid) : Command.pass(p.player); break;
      case 'Roll': c = Command.roll(p.player); break;
      case 'Flip': c = Command.flip(p.player); break;
      case 'ChooseOpponent': c = Command.opponent(p.player, p.options![0]); break;
      case 'ChooseRelic': c = Command.relic(p.player, p.options![0]); break;
      default: c = Command.offer(p.player, false); break;
    }
    const r = eng.submit(c);
    assert.ok(r.ok, `lệnh bị từ chối: ${Command.toString(c)} — ${r.ok ? '' : r.error}`);
    ev.push(...eng.takeEvents());
  }
  return { eng, ev };
}

const triggers = (ev: MatchEvent[]) => ev.filter((e): e is Extract<MatchEvent, { type: 'PairTriggered' }> => e.type === 'PairTriggered');

test('chia cặp: 3 cặp phủ đủ 1–6, đúng thứ tự loại, a < b; cùng hạt giống + ghế → y hệt; đủ cả 90 cách chia', () => {
  const seen = new Set<string>();
  for (let seed = 1; seed <= 3000; seed++) {
    for (const seat of [0, 1, 2, 3]) {
      const p = dealPairs(seed, seat);
      assert.deepEqual(p.map(x => x.kind), [...PAIR_KINDS]);
      assert.deepEqual(p.flatMap(x => [x.a, x.b]).sort(), [1, 2, 3, 4, 5, 6]);
      assert.ok(p.every(x => x.a < x.b));
      if (seat === 0) seen.add(JSON.stringify(p));
    }
    assert.deepEqual(dealPairs(seed, 2), dealPairs(seed, 2));
  }
  assert.equal(seen.size, 90, '15 cách chia × 6 cách gán loại');
  assert.notDeepEqual(dealPairs(7, 0), dealPairs(7, 1), 'mỗi ghế một luồng riêng');
});

test('chia cặp không đụng máy ngẫu nhiên của lõi: bật / tắt cặp → bộ bài xáo y hệt', () => {
  const evOff = new MatchEngine(matchConfig({ seed: 99, seats: [0, 1] }));
  const evOn = new MatchEngine(matchConfig({ seed: 99, seats: [0, 1], pairs: PAIRS }));
  evOff.start(); evOn.start();
  const shuffled = (e: MatchEngine) => e.takeEvents().find(x => x.type === 'DeckShuffled');
  assert.deepEqual(shuffled(evOn), shuffled(evOff));
});

test('đầu ván: PairsDealt trước mọi sự kiện, có cặp của mọi ghế; tắt cơ chế (Hướng dẫn) thì không có', () => {
  const eng = new MatchEngine(matchConfig({ seed: 5, seats: [0, 1, 3], pairs: PAIRS }));
  eng.start();
  const ev = eng.takeEvents();
  assert.equal(ev[0].type, 'PairsDealt');
  if (ev[0].type !== 'PairsDealt') return;
  assert.equal(ev[0].pairs.length, 9);
  for (const seat of [0, 1, 3]) assert.deepEqual(ev[0].pairs.filter(p => p.player === seat).map(({ kind, a, b }) => ({ kind, a, b })), dealPairs(5, seat));
  const off = new MatchEngine(matchConfig({ seed: 5, seats: [0, 1] }));
  off.start();
  assert.ok(!off.takeEvents().some(e => e.type === 'PairsDealt'));
  assert.equal(off.State.players[0].pairs.length, 0);
});

test('kích hoạt: Cộng hưởng +3, Xung khắc mất 3 xu, Xung khắc đi tù vòng sau — PairTriggered ngay sau RelicRollResult, trước CoinsChanged / StatusChanged', () => {
  const seed = 123;
  const pr = dealPairs(seed, 0);
  const R = byKind(pr, 'Resonance'), C = byKind(pr, 'ConflictCoins'), J = byKind(pr, 'ConflictJail');
  const { eng, ev } = play(matchConfig({
    seed, seats: [0, 1], startCoins: 10, pairs: PAIRS,
    scriptedDeck: ['ART_05', 'ART_01'], scriptedDice: [R.a, R.b, C.a, C.b, J.a, J.b],
  }));
  const t = triggers(ev);
  assert.deepEqual(t.map(x => [x.player, x.kind, x.a, x.b, x.coins]), [
    [0, 'Resonance', R.a, R.b, 3], [0, 'ConflictCoins', C.a, C.b, -3], [0, 'ConflictJail', J.a, J.b, 0],
  ]);
  for (const x of t) {
    const i = ev.indexOf(x);
    assert.deepEqual(ev[i - 1], { type: 'RelicRollResult', player: 0, value: x.b, isNew: true }, 'ngay sau lượt tung đủ cặp');
    if (x.kind === 'ConflictJail') assert.equal(ev[i + 1].type, 'StatusChanged');
    else assert.deepEqual(ev[i + 1], { type: 'CoinsChanged', player: 0, total: (ev[i + 1] as { total: number }).total, delta: x.coins });
  }
  assert.equal(eng.State.player(0)!.pendingJail, 1);
});

test('Xung khắc mất xu: không đủ thì trừ về 0, PairTriggered ghi số THỰC trừ (0 xu thì 0, không phải -0)', () => {
  const seed = 321;
  const C = byKind(dealPairs(seed, 0), 'ConflictCoins');
  // Lương vòng 1 = 2 xu; ART_01 giá sàn 1 → còn 1 xu; vòng của ghế 1 rút ART_01, ghế 0 trả 1 → còn 0 xu.
  const { ev } = play(matchConfig({ seed, seats: [0, 1], pairs: PAIRS, scriptedDeck: ['ART_01', 'ART_01'], scriptedDice: [C.a, C.b] }));
  const t = triggers(ev);
  assert.equal(t.length, 1);
  assert.ok(Object.is(t[0].coins, 0), `coins = ${t[0].coins}`);
  const partial = play(matchConfig({ seed, seats: [0, 1], startCoins: 2, pairs: PAIRS, scriptedDeck: ['ART_01', 'ART_01'], scriptedDice: [C.a, C.b] }));
  const t2 = triggers(partial.ev);
  assert.equal(t2.length, 1);
  const coinsBefore = partial.ev.filter(e => e.type === 'CoinsChanged' && e.player === 0 && partial.ev.indexOf(e) < partial.ev.indexOf(t2[0])).pop() as { total: number };
  assert.equal(t2[0].coins, -Math.min(3, coinsBefore.total));
});

test('mất một món rồi gom lại → kích hoạt LẦN NỮA (cả Cộng hưởng); bảo vật có sẵn đầu ván không kích hoạt', () => {
  const seed = 77;
  const R = byKind(dealPairs(seed, 0), 'Resonance');
  // ART_02 (tung R.a, R.b) → Cộng hưởng; MYS_04 Công tắc tự huỷ (đổ R.a) → mất R.a; ART_01 (tung R.a) → Cộng hưởng lần 2.
  const { ev } = play(matchConfig({
    seed, seats: [0, 1], startCoins: 10, pairs: PAIRS,
    scriptedDeck: ['ART_02', 'MYS_04', 'ART_01'], scriptedDice: [R.a, R.b, R.a, R.a],
  }));
  assert.ok(ev.some(e => e.type === 'RelicChanged' && e.player === 0 && e.relic === R.a && !e.gained), 'đã tự huỷ');
  assert.deepEqual(triggers(ev).map(x => [x.kind, x.coins]), [['Resonance', 3], ['Resonance', 3]]);

  const pre = play(matchConfig({ seed, seats: [0, 1], pairs: PAIRS, startRelics: [R.a, R.b], scriptedDeck: [] }));
  assert.equal(triggers(pre.ev).length, 0);
});

test('bot chọn bảo vật theo cặp: Máy gắp lấy số đủ Cộng hưởng, tránh số đủ Xung khắc; Huỷ giao dịch phá Xung khắc đã đủ, tránh Cộng hưởng đã đủ', () => {
  const s = new MatchState();
  const me = new PlayerState(); me.id = 0;
  me.pairs.push({ kind: 'Resonance', a: 1, b: 2 }, { kind: 'ConflictCoins', a: 3, b: 4 }, { kind: 'ConflictJail', a: 5, b: 6 });
  me.relics[0] = true; me.relics[2] = true;   // có 1 và 3 → thiếu 2 (đủ Cộng hưởng), 4 (đủ Xung khắc), 5, 6
  const opp = new PlayerState(); opp.id = 1;
  opp.pairs.push({ kind: 'Resonance', a: 1, b: 6 }, { kind: 'ConflictCoins', a: 2, b: 5 }, { kind: 'ConflictJail', a: 3, b: 4 });
  for (const n of [1, 6, 2, 5, 3]) opp.relics[n - 1] = true;   // đủ Cộng hưởng (1,6), đủ Xung khắc mất xu (2,5), Xung khắc đi tù thiếu 4
  s.players.push(me, opp);
  for (let k = 0; k < 40; k++) {
    const rng = new Rng(k + 1);
    assert.equal(BotBrain.relic(s, new Pending('ChooseRelic', { player: 0, options: [2, 4, 5, 6], trayOwner: 0, destroy: false }), rng), 2);
    const d = BotBrain.relic(s, new Pending('ChooseRelic', { player: 0, options: [1, 2, 3, 5, 6], trayOwner: 1, destroy: true }), new Rng(k + 7));
    assert.ok([2, 5].includes(d), `phá ${d}`);
    // Chỉ còn số tránh → vẫn phải chọn một số.
    assert.equal(BotBrain.relic(s, new Pending('ChooseRelic', { player: 0, options: [4], trayOwner: 0, destroy: false }), rng), 4);
  }
  // Tắt cơ chế (không có cặp): như cũ — một lần rng.next trên cả danh sách.
  const plain = new PlayerState(); plain.id = 2; s.players.push(plain);
  assert.equal(BotBrain.relic(s, new Pending('ChooseRelic', { player: 2, options: [3, 4, 5], trayOwner: 2 }), new Rng(9)), [3, 4, 5][new Rng(9).next(3)]);
});

test('nhịp: bảng công bố 5 s; người thật kích hoạt 2,4 s, bot 1,2 s', () => {
  assert.equal(eventMs({ type: 'PairsDealt', resonanceCoins: 3, conflictCoins: 3, pairs: [] }), PAIRS_INTRO_MS);
  assert.equal(PAIRS_INTRO_MS, 5_000);
  const e: MatchEvent = { type: 'PairTriggered', player: 1, kind: 'Resonance', a: 1, b: 2, coins: 3 };
  assert.equal(eventMs(e, new Set([1])), PAIR_HUMAN_MS);
  assert.equal(eventMs(e, new Set([0])), PAIR_BOT_MS);
  assert.equal(eventMs(e), PAIR_BOT_MS);
  assert.deepEqual([PAIR_HUMAN_MS, PAIR_BOT_MS], [2_400, 1_200]);
});

test('bản ghi ván: có pairs → lõi bật cơ chế với đúng số xu; vắng (bản ghi cũ / Hướng dẫn) → tắt', () => {
  const on = MatchHost.create({ ...onlineRecord(['u1', null], 42), pairs: { resonanceCoins: 5, conflictCoins: 1 } }, T0, seededRand(1));
  const off = MatchHost.create(onlineRecord(['u1', null], 42), T0, seededRand(1));
  assert.deepEqual((on as unknown as { configFor(o: number[]): MatchConfig }).configFor([0, 1]).pairs, { resonanceCoins: 5, conflictCoins: 1 });
  assert.equal((off as unknown as { configFor(o: number[]): MatchConfig }).configFor([0, 1]).pairs, null);
});

test('trang quản trị, mục pairs: kiểm 0–20 xu, ghép vào cấu hình, rút lại đúng số; gốc 3 / 3', () => {
  const base = economyConfig();
  assert.deepEqual(base.pairs, { resonanceCoins: 3, conflictCoins: 3 });
  assert.deepEqual(extractSection(base, 'pairs'), { resonanceCoins: 3, conflictCoins: 3 });
  assert.deepEqual(validateSection('pairs', { resonanceCoins: 5, conflictCoins: 0 }, base), []);
  assert.ok(validateSection('pairs', { resonanceCoins: 21, conflictCoins: 3 }, base).length > 0);
  assert.ok(validateSection('pairs', { resonanceCoins: 3 }, base).length > 0, 'thiếu trường');
  assert.ok(validateSection('pairs', { resonanceCoins: 3, conflictCoins: 3, x: 1 }, base).length > 0, 'thừa trường');
  const { cfg, errors } = applySections(base, { pairs: { resonanceCoins: 4, conflictCoins: 2 } }, 7);
  assert.deepEqual(errors, []);
  assert.deepEqual(cfg!.pairs, { resonanceCoins: 4, conflictCoins: 2 });
  assert.deepEqual(extractSection(cfg!, 'pairs'), { resonanceCoins: 4, conflictCoins: 2 });
});
