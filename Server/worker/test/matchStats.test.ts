// Số liệu một ghế từ chuỗi sự kiện (Đợt 3, economy/matchStats.ts): ván mẫu Server/golden (số kiểm tay), ca dựng tay (tù, thẻ Bí ẩn,
// xúc xắc Hiệu ứng), người Rời ván (tính tới lúc rời, không tính thắng), MatchHost.leftAt lưu / dựng lại.
import { test } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { join } from 'node:path';
import { gunzipSync } from 'node:zlib';
import { CardCatalog, MatchEvent } from '../src/rules';
import { computeSeatStats } from '../src/game/economy/matchStats';
import { MatchHost } from '../src/game/matchHost';
import { onlineRecord, runOnline } from './playHelpers';
import { T0, seededRand } from './helpers';

const GOLDEN = join(__dirname, '..', '..', '..', 'golden');

/* eslint-disable @typescript-eslint/no-explicit-any */
function goldenMatches(set: string): { name: string; seats: number[]; events: MatchEvent[] }[] {
  const data = JSON.parse(gunzipSync(readFileSync(join(GOLDEN, `${set}.json.gz`))).toString('utf8'));
  return data.matches.map((m: any) => ({ name: m.name, seats: m.config.seats, events: [...m.start, ...m.steps.flatMap((s: any) => s.ev)] }));
}

const jailStatus = (inJail: boolean) => ({ inJail, jailLeft: inJail ? 2 : 0, pendingJail: 0, frozenNext: false, buffs: [] });

test('ván mẫu random_001 (số đếm tay từ chính chuỗi sự kiện): ghế 0 thắng, ghế 1 từng vào tù', () => {
  const m = goldenMatches('random').find(x => x.name === 'random_001')!;
  // Đếm tay (bộ ván mẫu RULES_VERSION 3, 06/12/2026): ghế 0 thắng 5 phiên, 3 lá MYS, 14 lần tung tìm bảo vật, 7 bảo vật nhận được, 19 xu
  // cao nhất, không vào tù; ghế 1 thắng 5 phiên, 3 lá MYS, 6 lần tung, 3 bảo vật, 11 xu cao nhất, vào tù lần đầu ở sự kiện #478 (sau cả
  // 7 minigame).
  assert.deepEqual(computeSeatStats(m.events, 0, CardCatalog, null, 1), {
    played: true, won: true, rank: 1, auctionsWon: 5, mysteryBought: 3, relicDiceRolled: 14, relicsGained: 7, minigamesPlayed: 7,
    coinsHeldMax: 19, everJailed: false, jailWinner: false,
  });
  assert.deepEqual(computeSeatStats(m.events, 1, CardCatalog, null, 2), {
    played: true, won: false, rank: 2, auctionsWon: 5, mysteryBought: 3, relicDiceRolled: 6, relicsGained: 3, minigamesPlayed: 7,
    coinsHeldMax: 11, everJailed: true, jailWinner: false,
  });
});

test('ván mẫu random_000: người thắng (ghế 2) từng vào tù → jailWinner; minigame bỏ những lần người đó ở tù (6 minigame, ghế 2 vắng 2)', () => {
  const m = goldenMatches('random').find(x => x.name === 'random_000')!;
  const s = Object.fromEntries(m.seats.map(seat => [seat, computeSeatStats(m.events, seat, CardCatalog, null, 1)]));
  assert.equal(s[2].won, true);
  assert.equal(s[2].everJailed, true);
  assert.equal(s[2].jailWinner, true);
  assert.deepEqual(m.seats.map(seat => s[seat].minigamesPlayed), [6, 4]);
  assert.equal(m.events.filter(e => e.type === 'MinigameStarted').length, 6);
});

test('mọi ván mẫu: đúng một người thắng, jailWinner ⇒ thắng + từng vào tù, played ai cũng có, người chưa chơi/ngoài ván không có số liệu', () => {
  for (const set of ['random', 'scripted']) {
    for (const m of goldenMatches(set)) {
      const all = m.seats.map(seat => computeSeatStats(m.events, seat, CardCatalog, null, 1));
      const hasWin = m.events.some(e => e.type === 'GameWon');
      assert.equal(all.filter(s => s.won).length, hasWin ? 1 : 0, `${m.name}: số người thắng`);
      for (const s of all) {
        assert.equal(s.played, hasWin, `${m.name}: played`);
        if (s.jailWinner) assert.ok(s.won && s.everJailed, `${m.name}: jailWinner`);
        assert.ok(s.minigamesPlayed <= m.events.filter(e => e.type === 'MinigameStarted').length);
      }
      assert.equal(computeSeatStats(m.events, 9, CardCatalog, null, 1).auctionsWon, 0, 'ghế không có trong ván');
    }
  }
});

test('minigame: đang ở tù thì không tính, ra tù (JailReleased) thì tính lại; mọi sự kiện mang status đều cập nhật tù', () => {
  const ev: MatchEvent[] = [
    { type: 'MinigameStarted', cardId: 'MINI_03', minigameType: 'TaiPhuVoBien' },                    // 1 — chưa ở tù
    { type: 'StatusChanged', player: 0, status: jailStatus(true) },
    { type: 'MinigameStarted', cardId: 'MINI_03', minigameType: 'TaiPhuVoBien' },                    // ở tù → không tính
    { type: 'StatusChanged', player: 1, status: jailStatus(true) },                                   // người khác vào tù: không ảnh hưởng ghế 0
    { type: 'JailReleased', player: 0, status: jailStatus(false) },
    { type: 'MinigameStarted', cardId: 'MINI_03', minigameType: 'TaiPhuVoBien' },                    // 2
    { type: 'IncomeFrozenApplied', player: 0, status: jailStatus(true) },                             // sự kiện khác cũng mang status
    { type: 'MinigameStarted', cardId: 'MINI_03', minigameType: 'TaiPhuVoBien' },                    // ở tù → không tính
    { type: 'GameWon', player: 0 },
  ];
  const s0 = computeSeatStats(ev, 0, CardCatalog, null, 1);
  assert.equal(s0.minigamesPlayed, 2);
  assert.equal(s0.everJailed, true);
  assert.equal(s0.jailWinner, true);
  assert.equal(computeSeatStats(ev, 1, CardCatalog, null, 2).minigamesPlayed, 2, 'ghế 1 vào tù sau minigame thứ hai, tới hết ván vẫn ở tù → hai minigame sau không tính');
});

test('chỉ đếm việc của ghế mình: AuctionWon của người khác, thẻ Bí ẩn, xúc xắc Hiệu ứng, bảo vật mất đi, xu ghế khác', () => {
  const ev: MatchEvent[] = [
    { type: 'AuctionWon', player: 0, cardId: 'MYS_01', price: 3 },
    { type: 'AuctionWon', player: 0, cardId: 'ART_01', price: 1 },
    { type: 'AuctionWon', player: 1, cardId: 'MYS_01', price: 3 },
    { type: 'DiceRolled', player: 0, value: 3, purpose: 'Relic', context: '' },
    { type: 'DiceRolled', player: 0, value: 4, purpose: 'Effect', context: '' },
    { type: 'DiceRolled', player: 1, value: 4, purpose: 'Relic', context: '' },
    { type: 'RelicChanged', player: 0, relic: 1, gained: true },
    { type: 'RelicChanged', player: 0, relic: 1, gained: false },
    { type: 'RelicChanged', player: 1, relic: 2, gained: true },
    { type: 'CoinsChanged', player: 0, total: 9, delta: 9 },
    { type: 'CoinsChanged', player: 0, total: 4, delta: -5 },
    { type: 'CoinsChanged', player: 1, total: 50, delta: 50 },
  ];
  const s = computeSeatStats(ev, 0, CardCatalog, null, 0);
  assert.deepEqual([s.auctionsWon, s.mysteryBought, s.relicDiceRolled, s.relicsGained, s.coinsHeldMax], [2, 1, 1, 1, 9]);
  assert.equal(s.played, false, 'chưa có GameWon → chưa tính đã chơi');
  assert.equal(s.rank, 0, 'không có hạng khi không tính đã chơi');
});

test('Rời ván (quyết định 3): chỉ tính sự kiện trước lúc rời, không tính thắng dù bot đánh thay thắng; vẫn tính đã chơi + hạng', () => {
  const ev: MatchEvent[] = [
    { type: 'DeckShuffled', initial: true, top: 'Normal', drawCount: 88 },
    { type: 'AuctionWon', player: 0, cardId: 'MYS_01', price: 3 },
    { type: 'RelicChanged', player: 0, relic: 1, gained: true },
    { type: 'StatusChanged', player: 0, status: jailStatus(true) },
    // ← ghế 0 bấm Rời ván ở đây (đã có 4 sự kiện); bot đánh thay từ đây
    { type: 'AuctionWon', player: 0, cardId: 'ART_01', price: 1 },
    { type: 'RelicChanged', player: 0, relic: 2, gained: true },
    { type: 'CoinsChanged', player: 0, total: 40, delta: 40 },
    { type: 'GameWon', player: 0 },
  ];
  const left = computeSeatStats(ev, 0, CardCatalog, 4, 1);
  assert.deepEqual(left, {
    played: true, won: false, rank: 1, auctionsWon: 1, mysteryBought: 1, relicDiceRolled: 0, relicsGained: 1, minigamesPlayed: 0,
    coinsHeldMax: 0, everJailed: true, jailWinner: false,
  });
  const stay = computeSeatStats(ev, 0, CardCatalog, null, 1);
  assert.deepEqual([stay.won, stay.auctionsWon, stay.relicsGained, stay.coinsHeldMax, stay.jailWinner], [true, 2, 2, 40, true]);
  // Rời trước khi ván mở (chưa có sự kiện nào): không tính gì, kể cả "đã chơi".
  const early = computeSeatStats(ev, 0, CardCatalog, 0, 1);
  assert.equal(early.played, false);
  assert.equal(early.rank, 0);
  assert.equal(early.auctionsWon + early.relicsGained, 0);
});

test('MatchHost.leftAt: ghi số sự kiện lúc rời, lưu + dựng lại giữ nguyên; rời lúc chưa mở ván = 0; bản lưu cũ không có leftAt = 0', () => {
  const h = MatchHost.create(onlineRecord(['u0', 'u1', null], 5), T0, seededRand(5));
  h.connect('u0', T0);
  h.connect('u1', T0);
  assert.equal(h.leftAtOf(0), null, 'chưa ai rời');
  h.leave('u0', T0 + 1);   // còn đang chờ load: chưa có sự kiện nào
  assert.equal(h.leftAtOf(0), 0);
  assert.equal(h.leftAtOf(1), null);
  h.markLoaded('u1', T0 + 2);   // đủ người thật (u0 đã rời) → bốc thẻ
  let now = T0 + 2;
  for (let i = 0; i < 40; i++) { const w = h.nextWake()!; now = Math.max(now, w); h.tick(now); if (h.events.length > 30) break; }
  const n = h.events.length;
  assert.ok(n > 30);
  h.leave('u1', now + 1);
  assert.equal(h.leftAtOf(1), n);

  const saved = JSON.parse(JSON.stringify(h.save()));
  assert.deepEqual(saved.leftAt, [0, n]);
  const back = MatchHost.load(saved, seededRand(1));
  assert.deepEqual([back.leftAtOf(0), back.leftAtOf(1), back.leftAtOf(2)], [0, n, null]);

  delete saved.leftAt;
  const old = MatchHost.load(saved, seededRand(1));
  assert.deepEqual([old.leftAtOf(0), old.leftAtOf(1)], [0, 0], 'bản lưu cũ: coi như rời từ đầu (tính ít, không tính thừa)');
});

test('ván online chạy hết, một người Rời ván giữa chừng: số liệu của họ ≤ lúc không rời, không thắng; người ở lại tính cả ván', () => {
  for (let seed = 1; seed <= 6; seed++) {
    const h = MatchHost.create(onlineRecord(['u0', 'u1', null], seed), T0, seededRand(seed));
    h.connect('u0', T0);
    h.connect('u1', T0);
    let left = false;
    runOnline(h, () => {
      if (!left && h.events.length > 60) { left = true; h.leave('u0', T0 + 5_000); }
    });
    assert.ok(left, `ván ${seed} quá ngắn để thử`);
    const at = h.leftAtOf(0)!;
    const rank = h.getResult()!.ranks.find(r => r.seat === 0)!.rank;
    const gone = computeSeatStats(h.events, 0, CardCatalog, at, rank);
    const whole = computeSeatStats(h.events, 0, CardCatalog, null, rank);
    assert.equal(gone.won, false);
    assert.equal(gone.played, true);
    assert.ok(gone.auctionsWon <= whole.auctionsWon && gone.relicsGained <= whole.relicsGained && gone.coinsHeldMax <= whole.coinsHeldMax);
    // Người ở lại: số liệu đủ ván, thắng khớp kết quả.
    const stay = computeSeatStats(h.events, 1, CardCatalog, h.leftAtOf(1), h.getResult()!.ranks.find(r => r.seat === 1)!.rank);
    assert.equal(stay.won, h.getResult()!.winner === 1);
  }
});
