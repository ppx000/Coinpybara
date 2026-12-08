// Cân bằng thẻ bài (src/game/cardBalance.ts, Docs/KeHoach_ThongKe.md Đợt 6): số liệu từng thẻ từ chuỗi sự kiện — ván mẫu Server/golden với số đếm tay, ca dựng tay,
// bất biến trên mọi ván mẫu, và hai ván online chạy thật qua MatchHost.
import { test } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { join } from 'node:path';
import { gunzipSync } from 'node:zlib';
import { MatchEvent } from '../src/rules';
import { CardRow, cardBalance, cardPoints, matchPoints } from '../src/game/cardBalance';
import { MatchHost } from '../src/game/matchHost';
import { onlineRecord, runOnline } from './playHelpers';
import { T0, seededRand } from './helpers';

const GOLDEN = join(__dirname, '..', '..', '..', 'golden');

/* eslint-disable @typescript-eslint/no-explicit-any */
function goldenMatches(set: string): { name: string; events: MatchEvent[] }[] {
  const data = JSON.parse(gunzipSync(readFileSync(join(GOLDEN, `${set}.json.gz`))).toString('utf8'));
  return data.matches.map((m: any) => ({ name: m.name, events: [...m.start, ...m.steps.flatMap((s: any) => s.ev)] }));
}

const row = (rows: CardRow[], id: string): CardRow => rows.find(r => r.cardId === id)!;

test('ván mẫu random_000 (đếm tay từ chuỗi sự kiện): 13 thẻ ra đấu giá, 18 lần ra, 17 lần có người mua, 1 lần huỷ; ghế 2 thắng ván', () => {
  const m = goldenMatches('random').find(x => x.name === 'random_000')!;
  // Đếm tay (bộ ván mẫu RULES_VERSION 3, 06/12/2026 — AuctionStarted → AuctionWon / AuctionCancelled theo từng cardId, ghế · giá):
  //   ART_03: ra, huỷ, ra, ghế 2 mua 3          OPP_09: ra, ghế 2 mua 4, ra, ghế 0 mua 5     ART_02: ra ×3, ghế 0 mua 2, ghế 2 mua 5 + 5
  //   OPP_06: ra, ghế 2 mua 4, ra, ghế 0 mua 3  MYS_08 / MYS_11 / MYS_10: ghế 2 mua 2   MYS_07: ghế 2 mua 4   MYS_05 / MYS_06: ghế 2 mua 3
  //   OPP_02 / MYS_02: ghế 0 mua 2   MYS_01: ghế 0 mua 1.   GameWon: ghế 2.
  const rows = cardBalance(m.events, 2);
  assert.equal(rows.length, 13);
  assert.deepEqual(row(rows, 'ART_03'), { cardId: 'ART_03', offered: 2, cancelled: 1, wins: 1, priceSum: 3, winnerBought: true });
  assert.deepEqual(row(rows, 'OPP_09'), { cardId: 'OPP_09', offered: 2, cancelled: 0, wins: 2, priceSum: 9, winnerBought: true });
  assert.deepEqual(row(rows, 'ART_02'), { cardId: 'ART_02', offered: 3, cancelled: 0, wins: 3, priceSum: 12, winnerBought: true });
  assert.deepEqual(row(rows, 'OPP_06'), { cardId: 'OPP_06', offered: 2, cancelled: 0, wins: 2, priceSum: 7, winnerBought: true });
  assert.deepEqual(row(rows, 'MYS_08'), { cardId: 'MYS_08', offered: 1, cancelled: 0, wins: 1, priceSum: 2, winnerBought: true });
  assert.deepEqual(row(rows, 'OPP_02'), { cardId: 'OPP_02', offered: 1, cancelled: 0, wins: 1, priceSum: 2, winnerBought: false });
  assert.equal(rows.reduce((a, r) => a + r.offered, 0), 18);
  assert.equal(rows.reduce((a, r) => a + r.wins, 0), 17);
  assert.equal(rows.reduce((a, r) => a + r.cancelled, 0), 1);
  // Thứ tự theo lần ra đầu tiên.
  assert.deepEqual(rows.slice(0, 3).map(r => r.cardId), ['MYS_08', 'OPP_02', 'MYS_11']);
  // Người về nhất khác (ghế 0) → cờ đảo lại; không biết người về nhất → không ai "có mua".
  assert.equal(row(cardBalance(m.events, 0), 'OPP_02').winnerBought, true);
  assert.equal(row(cardBalance(m.events, 0), 'MYS_08').winnerBought, false);
  assert.ok(cardBalance(m.events, null).every(r => !r.winnerBought));
});

test('cardPoints: d1 cardId · n1 ra · n2 huỷ · n3 tổng giá · n4 số lần mua · n5 người về nhất có mua (0 / 1)', () => {
  const pts = cardPoints([{ cardId: 'ART_03', offered: 2, cancelled: 1, wins: 1, priceSum: 5, winnerBought: true }, { cardId: 'X', offered: 1, cancelled: 0, wins: 1, priceSum: 9, winnerBought: false }]);
  assert.deepEqual(pts, [
    { event: 'card', d: ['ART_03'], n: [2, 1, 5, 1, 1] },
    { event: 'card', d: ['X'], n: [1, 0, 9, 1, 0] },
  ]);
});

test('ca dựng tay: huỷ không có giá; mua nhiều lần cộng dồn; sự kiện không liên quan bị bỏ qua; ván trống → không thẻ', () => {
  const ev: MatchEvent[] = [
    { type: 'AuctionStarted', cardId: 'A', startBid: 1, firstBidder: 0 },
    { type: 'AuctionCancelled', cardId: 'A' },
    { type: 'AuctionStarted', cardId: 'A', startBid: 1, firstBidder: 1 },
    { type: 'AuctionWon', player: 1, cardId: 'A', price: 6 },
    { type: 'AuctionStarted', cardId: 'B', startBid: 1, firstBidder: 0 },   // phiên dở dang lúc hết ván: chỉ tính "ra"
    { type: 'CoinsChanged', player: 0, total: 3, delta: 1 },
    { type: 'GameWon', player: 0 },
  ];
  const rows = cardBalance(ev, 0);
  assert.deepEqual(rows, [
    { cardId: 'A', offered: 2, cancelled: 1, wins: 1, priceSum: 6, winnerBought: false },
    { cardId: 'B', offered: 1, cancelled: 0, wins: 0, priceSum: 0, winnerBought: false },
  ]);
  assert.deepEqual(cardBalance([], 0), []);
});

test('mọi ván mẫu (random + scripted): mỗi thẻ ra = mua + huỷ (cho phép đúng một phiên dở dang cả ván), giá thắng ≥ 0, người thắng ván khớp cờ', () => {
  for (const set of ['random', 'scripted']) {
    for (const m of goldenMatches(set)) {
      const winner = m.events.find(e => e.type === 'GameWon');
      const rows = cardBalance(m.events, winner?.type === 'GameWon' ? winner.player : null);
      let open = 0;
      for (const r of rows) {
        assert.ok(r.offered >= r.wins + r.cancelled, `${m.name} ${r.cardId}`);
        open += r.offered - r.wins - r.cancelled;
        assert.ok(r.priceSum >= 0);
        if (r.winnerBought) assert.ok(r.wins > 0);
      }
      assert.ok(open <= 1, `${m.name}: ${open} phiên dở dang`);
      // Tổng khớp đếm thẳng từ chuỗi sự kiện.
      assert.equal(rows.reduce((a, r) => a + r.offered, 0), m.events.filter(e => e.type === 'AuctionStarted').length, m.name);
      assert.equal(rows.reduce((a, r) => a + r.wins, 0), m.events.filter(e => e.type === 'AuctionWon').length, m.name);
      assert.equal(rows.reduce((a, r) => a + r.cancelled, 0), m.events.filter(e => e.type === 'AuctionCancelled').length, m.name);
    }
  }
});

test('ván online chạy thật qua MatchHost: số liệu khớp chuỗi sự kiện, người về nhất theo kết quả ván', () => {
  for (let seed = 1; seed <= 4; seed++) {
    const h = MatchHost.create(onlineRecord(['u0', 'u1', null], seed), T0, seededRand(seed));
    h.connect('u0', T0);
    h.connect('u1', T0);
    runOnline(h);
    const result = h.getResult()!;
    const first = result.ranks.find(r => r.rank === 1)!.seat;
    const rows = cardBalance(h.events, first);
    assert.ok(rows.length > 5, `ván ${seed}`);
    assert.equal(rows.reduce((a, r) => a + r.wins, 0), h.events.filter(e => e.type === 'AuctionWon').length);
    const bought = new Set(h.events.flatMap(e => (e.type === 'AuctionWon' && e.player === first ? [e.cardId] : [])));
    assert.deepEqual(rows.filter(r => r.winnerBought).map(r => r.cardId).sort(), [...bought].sort());
    assert.equal(result.winner, first);
  }
});

test('matchPoints: match (kiểu, ghế, người thật, máy, giây, người rời) + card; ván Hướng dẫn không có card', () => {
  const m = goldenMatches('random').find(x => x.name === 'random_000')!;
  const pts = matchPoints({ mode: 'quick', seats: 3, humans: 2, durationMs: 185_400, left: 1, events: m.events, winnerSeat: 0 });
  assert.deepEqual(pts[0], { event: 'match', d: ['quick', '3'], n: [2, 1, 185, 1] });
  assert.equal(pts.length, 1 + 13);
  assert.ok(pts.slice(1).every(p => p.event === 'card'));
  const tut = matchPoints({ mode: 'tutorial', seats: 2, humans: 1, durationMs: 90_000, left: 0, events: m.events, winnerSeat: 0 });
  assert.deepEqual(tut, [{ event: 'match', d: ['tutorial', '2'], n: [1, 1, 90, 0] }]);
  assert.equal(matchPoints({ mode: 'bots', seats: 2, humans: 1, durationMs: -5, left: 0, events: [], winnerSeat: null })[0].n?.[2], 0, 'độ dài không âm');
});
