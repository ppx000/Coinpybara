// Công cụ cho lõi luật TypeScript (thay Tools/RulesGolden bản C# — từ 29/11/2026 chỉ còn bản luật TS). Chạy trong Server/worker:
//
//   npm run golden      — sinh lại bộ ván mẫu Server/golden/*.json.gz + rng.json từ CHÍNH bản TS. Chỉ chạy khi CỐ Ý đổi
//                         luật (vd Xung khắc / Cộng hưởng); npm test so lõi với bộ này để bắt đổi luật ngoài ý muốn.
//                         Ván nào cũng qua đủ các kiểm như "sim" trước khi được ghi.
//   npm run catalog     — xuất bảng thẻ (CardCatalog) ra Assets/Resources/Rules/CardCatalog.json cho Unity hiển thị.
//                         Sửa thẻ ở src/rules/cardCatalog.ts rồi chạy lệnh này; quên thì npm test báo.
//   npm run sim [N]     — tự đánh N ván (mặc định 3000) + 200 ván kịch bản, kiểm lõi tự nhất quán: không treo, bản
//                         hiển thị dựng từ sự kiện khớp trạng thái, xu không âm, phát lại cùng hạt giống + lệnh ra y hệt,
//                         lệnh sai bị từ chối mà không đổi gì.
//   npm run dump <bộ> <số>  — in một ván mẫu (vd: npm run dump random 12).
//
// Định dạng ván mẫu: Server/golden/README.md. Cách sinh (cấu hình, bot, lệnh ngẫu nhiên, lệnh sai) giữ y như bản C# cũ, nên
// lần sinh đầu tiên bằng bản TS ra đúng bộ ván mẫu bản C# đã sinh.
import { mkdirSync, readFileSync, writeFileSync, statSync } from 'node:fs';
import { join } from 'node:path';
import { gzipSync } from 'node:zlib';
import {
  BotBrain, CardCatalog, CoinSide, Command, MatchConfig, MatchEngine, MatchEvent, Pending, PlayerStatus, Rng, matchConfig,
} from '../src/rules';

const WORKER = join(__dirname, '..', '..');
const GOLDEN = join(WORKER, '..', 'golden');
/** File bảng thẻ Unity đọc (Resources.Load "Rules/CardCatalog"). */
export const UNITY_CATALOG = join(WORKER, '..', '..', 'Assets', 'Resources', 'Rules', 'CardCatalog.json');

/* eslint-disable @typescript-eslint/no-explicit-any */
type Json = any;

const u32 = (x: number): number => x >>> 0;
const norm = (x: unknown): Json => JSON.parse(JSON.stringify(x));

// ============================================================
//  CẤU HÌNH CÁC VÁN
// ============================================================

const seatsFor = (n: number): number[] => (n === 2 ? [0, 2] : n === 3 ? [0, 1, 3] : [0, 1, 2, 3]);

/** Ván thường: bộ 88 lá có xáo, 2–4 người, xu khởi đầu 0, Cặp bảo vật bật như ván thật (số xu gốc 3/3 — RULES_VERSION 3). */
function randomConfig(g: number): MatchConfig {
  return matchConfig({ seed: (g * 2654435761 + 12345) % 4294967296, seats: seatsFor(2 + (g % 3)), pairs: { resonanceCoins: 3, conflictCoins: 3 } });
}

/** Ván kịch bản kiểu màn Hướng dẫn: bộ bài, xúc xắc, đồng xu định sẵn, bỏ lượt, mức thắng, bảo vật có sẵn. */
function scriptedConfig(g: number): MatchConfig {
  const r = new Rng(u32(0x5c21 + g * 7919));
  const ids = CardCatalog.All.map(d => d.id);
  const n = 2 + r.next(3);
  const seats = seatsFor(n);
  const cfg = matchConfig({
    seed: u32(g * 104729 + 7),
    seats,
    startCoins: r.next(11),
    roundIncome: r.next(4) === 0 ? 1 + r.next(4) : 2,
    winRelics: 1 + r.next(6),
    scriptedDeck: [],
  });
  const deck = g === 0 ? 0 : 1 + r.next(14);   // ván 0: bộ bài rỗng → DrawFailed
  for (let i = 0; i < deck; i++) cfg.scriptedDeck!.push(ids[r.next(ids.length)]);
  if (r.next(2) === 0) {
    cfg.scriptedDice = [];
    const k = r.next(8);
    for (let i = 0; i < k; i++) cfg.scriptedDice.push(r.next(9) - 1);   // có cả số ngoài 1..6 (lõi kẹp lại)
  }
  if (r.next(2) === 0) {
    cfg.scriptedCoins = [];
    const k = r.next(5);
    for (let i = 0; i < k; i++) cfg.scriptedCoins.push((r.next(2) === 0 ? 'Heads' : 'Tails') as CoinSide);
  }
  if (r.next(3) === 0) {
    cfg.startRelics = [];
    const k = r.next(6);
    for (let i = 0; i < k; i++) cfg.startRelics.push(r.next(8));   // có cả số ngoài 1..6 (lõi bỏ qua)
  }
  if (r.next(3) === 0) cfg.skipTurnSeats = seats.filter(s => s !== 0);

  // Ván 1: ai cũng đủ 6 bảo vật, lá đầu là Máy gắp → ClawFull (rất hiếm ở ván ngẫu nhiên).
  if (g === 1) {
    cfg.startRelics = [1, 2, 3, 4, 5, 6];
    cfg.startCoins = 5;
    cfg.winRelics = 6;
    cfg.skipTurnSeats = null;
    cfg.scriptedDeck = ['MYS_06', 'MYS_06', 'ART_01'];
  }
  return cfg;
}

// ============================================================
//  CHẠY MỘT VÁN
// ============================================================

interface Bad { cmd: Command; err: string }
interface Step { p: Json; bot: Command; bad: Bad[]; cmd: Command; ev: MatchEvent[] }
interface Match {
  name: string;
  config: MatchConfig;
  botSeed: number;
  start: MatchEvent[];
  steps: Step[];
  afterOver: Bad[];
  engine: MatchEngine;
}
interface Shadow { coins: number; relics: boolean[]; st: PlayerStatus }
type Counts = Map<string, number>;

class PlayError extends Error {}

/**
 * Đánh một ván tới hết. Ở mỗi chỗ chờ: tính quyết định của bot (máy ngẫu nhiên riêng botSeed, gọi ĐÚNG MỘT LẦN mỗi bước —
 * test phát lại được), rồi gửi lệnh: 75% làm theo bot, 25% một lệnh hợp lệ ngẫu nhiên (máy driver riêng).
 * tryBad: thỉnh thoảng thử lệnh sai trước, phải bị từ chối. Sai gì thì ném PlayError.
 */
function play(name: string, config: MatchConfig, botSeed: number, tryBad: boolean, counts: Counts): Match {
  const fail = (why: string): never => { throw new PlayError(`${name}: ${why}`); };
  const eng = new MatchEngine(config);
  const m: Match = { name, config, botSeed, start: [], steps: [], afterOver: [], engine: eng };
  const bot = new Rng(botSeed);
  const drv = new Rng(u32(botSeed ^ 0xd21e));

  const shadow = new Map<number, Shadow>();
  for (const p of eng.State.players) shadow.set(p.id, { coins: p.coins, relics: [...p.relics], st: p.status() });

  eng.start();
  m.start = eng.takeEvents();
  check(m.start, eng, shadow, counts, fail);

  let guard = 0;
  while (!eng.Pending!.isOver) {
    if (++guard > 50000) fail('quá 50000 lệnh — nghi treo');
    if (eng.State.round > 400) fail('quá 400 vòng');

    const pend = eng.Pending!;
    const step: Step = { p: norm(pend), bot: BotBrain.decide(eng.State, pend, bot), bad: [], cmd: Command.none(), ev: [] };

    if (tryBad && drv.next(4) === 0) {
      for (const b of badCommands(eng, pend, drv)) {
        const before = eng.Log.length;
        const r = eng.submit(b);
        if (r.ok) fail(`nhận lệnh sai ${Command.toString(b)}`);
        else {
          if (!r.error) fail(`từ chối ${Command.toString(b)} mà không có lý do`);
          if (eng.Log.length !== before || eng.takeEvents().length !== 0 || eng.Pending !== pend) fail(`lệnh sai ${Command.toString(b)} làm đổi trạng thái`);
          step.bad.push({ cmd: b, err: r.error });
        }
      }
    }

    step.cmd = drv.next(4) === 0 ? randomValid(eng, pend, drv) : step.bot;
    if (pend.kind === 'Bid' && step.cmd.kind === 'Pass' && drv.next(20) === 0) step.cmd = Command.pass(pend.player, true);
    const ok = eng.submit(step.cmd);
    if (!ok.ok) fail(`lệnh hợp lệ bị từ chối (${Command.toString(step.cmd)}): ${ok.error}`);

    step.ev = eng.takeEvents();
    check(step.ev, eng, shadow, counts, fail);
    m.steps.push(step);
  }

  if (eng.Pending!.kind === 'Halted' && config.scriptedDeck == null) fail('ván thường dừng giữa chừng');
  const any = Command.roll(eng.State.players[0].id);
  const over = eng.submit(any);
  if (over.ok) fail('nhận lệnh sau khi hết ván');
  else m.afterOver.push({ cmd: any, err: over.error });

  // Phát lại: cùng hạt giống + cùng chuỗi lệnh → đúng y chuỗi sự kiện.
  const re = new MatchEngine(config);
  re.start();
  const a: string[] = [JSON.stringify(re.takeEvents())];
  const b: string[] = [JSON.stringify(m.start)];
  for (const s of m.steps) {
    const r = re.submit(s.cmd);
    if (!r.ok) fail(`phát lại bị từ chối: ${r.error}`);
    a.push(JSON.stringify(re.takeEvents()));
    b.push(JSON.stringify(s.ev));
  }
  if (a.join('\n') !== b.join('\n')) fail('phát lại ra chuỗi sự kiện khác');
  return m;
}

function check(evs: MatchEvent[], eng: MatchEngine, sh: Map<number, Shadow>, counts: Counts, fail: (why: string) => never): void {
  for (const e of evs) {
    counts.set(e.type, (counts.get(e.type) ?? 0) + 1);
    if (e.type === 'Notice') counts.set(`Notice.${e.code}`, (counts.get(`Notice.${e.code}`) ?? 0) + 1);
    switch (e.type) {
      case 'CoinsChanged': {
        const x = sh.get(e.player)!;
        if (e.total < 0) fail(`xu âm: ghế ${e.player} = ${e.total}`);
        if (x.coins + e.delta !== e.total) fail(`CoinsChanged ghế ${e.player}: ${x.coins}+${e.delta} ≠ ${e.total}`);
        x.coins = e.total;
        break;
      }
      case 'RelicChanged': {
        const x = sh.get(e.player)!;
        if (x.relics[e.relic - 1] === e.gained) fail(`RelicChanged thừa: ghế ${e.player} #${e.relic}`);
        x.relics[e.relic - 1] = e.gained;
        break;
      }
      case 'PairTriggered': {
        // Đúng cặp đã chia cho ghế này, đủ cả 2 món lúc kích hoạt, xu đúng chiều (đi tù = 0).
        const x = sh.get(e.player)!;
        if (!x.relics[e.a - 1] || !x.relics[e.b - 1]) fail(`PairTriggered ghế ${e.player} #${e.a}+#${e.b} khi chưa đủ cặp`);
        const own = eng.State.player(e.player)!.pairs.some(q => q.kind === e.kind && q.a === e.a && q.b === e.b);
        if (!own) fail(`PairTriggered ghế ${e.player}: cặp ${e.kind} #${e.a}+#${e.b} không phải của ghế này`);
        if (e.kind === 'Resonance' ? e.coins < 0 : e.kind === 'ConflictCoins' ? e.coins > 0 : e.coins !== 0) fail(`PairTriggered ${e.kind} xu sai chiều: ${e.coins}`);
        break;
      }
      case 'StatusChanged':
      case 'JailReleased':
      case 'IncomeFrozenApplied':
      case 'IncomeBuffExpired':
        sh.get(e.player)!.st = e.status;
        break;
      default:
        break;
    }
  }
  for (const p of eng.State.players) {
    const x = sh.get(p.id)!;
    if (x.coins !== p.coins) fail(`xu ghế ${p.id}: hiện ${x.coins} / thật ${p.coins}`);
    for (let i = 0; i < 6; i++) if (x.relics[i] !== p.relics[i]) fail(`bảo vật ghế ${p.id} #${i + 1}`);
    const st = p.status();
    if (x.st.inJail !== st.inJail || x.st.jailLeft !== st.jailLeft || x.st.pendingJail !== st.pendingJail
      || x.st.frozenNext !== st.frozenNext || (x.st.buffs?.length ?? 0) !== st.buffs.length) fail(`trạng thái ghế ${p.id}`);
  }
}

function badCommands(eng: MatchEngine, p: Pending, r: Rng): Command[] {
  const me = p.player;
  const other = eng.State.players.find(q => q.id !== me)!.id;
  const out: Command[] = [Command.roll(other)];   // sai người
  switch (p.kind) {
    case 'Bid':
      out.push(Command.roll(me));                 // sai loại
      out.push(Command.bid(me, p.minBid - 1));
      out.push(Command.bid(me, eng.State.player(me)!.coins + 1 + r.next(3)));
      break;
    case 'Roll': out.push(Command.flip(me)); break;
    case 'Flip': out.push(Command.roll(me)); break;
    case 'ChooseOpponent':
      out.push(Command.opponent(me, me));         // chọn chính mình
      out.push(Command.relic(me, 1));
      break;
    case 'ChooseRelic':
      out.push(Command.relic(me, 99));
      out.push(Command.relic(me, 0));
      out.push(Command.opponent(me, other));
      break;
    case 'OfferBuy': out.push(Command.pass(me)); break;
    default: break;
  }
  return out;
}

function randomValid(eng: MatchEngine, p: Pending, r: Rng): Command {
  const me = p.player;
  switch (p.kind) {
    case 'Bid': {
      const coins = eng.State.player(me)!.coins;
      if (coins < p.minBid || r.next(3) === 0) return Command.pass(me);
      return Command.bid(me, p.minBid + r.next(Math.min(coins - p.minBid, 4) + 1));
    }
    case 'Roll': return Command.roll(me);
    case 'Flip': return Command.flip(me);
    case 'ChooseOpponent': return Command.opponent(me, p.options![r.next(p.options!.length)]);
    case 'ChooseRelic': return Command.relic(me, p.options![r.next(p.options!.length)]);
    case 'OfferBuy': return Command.offer(me, r.next(2) === 0);
    default: throw new Error(`Chỗ chờ không rõ: ${p.kind}`);
  }
}

function matchJson(m: Match): Json {
  const s = m.engine.State;
  return {
    name: m.name,
    botSeed: m.botSeed,
    config: m.config,
    start: m.start,
    steps: m.steps.map(st => ({ p: st.p, bot: st.bot, ...(st.bad.length > 0 ? { bad: st.bad } : {}), cmd: st.cmd, ev: st.ev })),
    afterOver: m.afterOver,
    final: {
      pending: m.engine.Pending,
      round: s.round,
      turnIndex: s.turnIndex,
      winner: s.winner,
      drawPile: s.drawPile,
      discardPile: s.discardPile,
      players: s.players.map(p => ({ id: p.id, coins: p.coins, relics: p.relics, status: p.status() })),
    },
  };
}

// ============================================================
//  CHẾ ĐỘ
// ============================================================

const SETS: ReadonlyArray<[string, number]> = [['random', 240], ['scripted', 120]];

function build(set: string, i: number, counts: Counts): Match {
  const cfg = set === 'random' ? randomConfig(i) : scriptedConfig(i);
  return play(`${set}_${String(i).padStart(3, '0')}`, cfg, u32(cfg.seed ^ 0xb07), true, counts);
}

/** Mọi loại sự kiện + mã bảng tin (đọc từ src/rules/matchEvents.ts), trừ MiniAllJailed: theo luật không xảy ra được. */
function allEventKeys(): string[] {
  const src = readFileSync(join(WORKER, 'src', 'rules', 'matchEvents.ts'), 'utf8');
  const types = [...src.matchAll(/\{ type: '(\w+)'/g)].map(x => x[1]);
  const block = /export type NoticeCode =([\s\S]*?);/.exec(src)![1];
  const codes = [...block.matchAll(/'(\w+)'/g)].map(x => x[1]).filter(c => c !== 'MiniAllJailed');
  return [...new Set(types), ...codes.map(c => `Notice.${c}`)];
}

function golden(dir: string): number {
  mkdirSync(dir, { recursive: true });
  const counts: Counts = new Map();
  for (const [set, count] of SETS) {
    const parts: string[] = [];
    let steps = 0;
    for (let i = 0; i < count; i++) {
      const m = build(set, i, counts);
      steps += m.steps.length;
      parts.push(JSON.stringify(matchJson(m)));
    }
    const text = `{"format":1,"set":"${set}","matches":[\n${parts.join(',\n')}\n]}\n`;
    const path = join(dir, `${set}.json.gz`);
    writeFileSync(path, gzipSync(Buffer.from(text, 'utf8'), { level: 9 }));
    console.log(`${path}: ${count} ván, ${steps} bước, ${Math.round(statSync(path).size / 1024)} KB (chưa nén ${Math.round(text.length / 1024)} KB)`);
  }
  writeFileSync(join(dir, 'rng.json'), rngVectors());
  const missing = allEventKeys().filter(k => !counts.has(k));
  const sorted = [...counts.entries()].sort((a, b) => (a[0] < b[0] ? -1 : 1));
  console.log('Số lần mỗi sự kiện: ' + sorted.filter(([k]) => !k.startsWith('Notice.')).map(([k, v]) => `${k}=${v}`).join(', '));
  console.log('Mã bảng tin ít gặp nhất: ' + sorted.filter(([k]) => k.startsWith('Notice.')).sort((a, b) => a[1] - b[1]).slice(0, 8).map(([k, v]) => `${k.slice(7)}=${v}`).join(', '));
  if (missing.length > 0) { console.log('[LỖI] Bộ ván mẫu chưa có: ' + missing.join(', ')); return 1; }
  return 0;
}

/** Giá trị mẫu của máy ngẫu nhiên: lệch ở đây thì mọi ván đều lệch — kiểm riêng để chỉ đúng chỗ. */
function rngVectors(): string {
  const nextUInt = [0, 1, 12345, 0xffffffff, 2654435761, 0x80000000].map(seed => {
    const r = new Rng(seed);
    return { seed, values: Array.from({ length: 12 }, () => r.nextUInt()) };
  });
  const next = [0, 1, 2, 6, 7, 88, 100, 2147483647].map(n => {
    const r = new Rng(424242);
    return { seed: 424242, n, values: Array.from({ length: 12 }, () => r.next(n)) };
  });
  const derive = ([[0, 0], [1, 0xb07], [12345, 0xb07], [0xffffffff, 0xffffffff], [2654435761, 7]] as const)
    .map(([seed, salt]) => ({ seed, salt, value: Rng.derive(seed, salt) }));
  return JSON.stringify({ nextUInt, next, derive }) + '\n';
}

/** Bảng thẻ cho Unity — chữ dễ đọc để git diff thấy rõ thẻ nào đổi. */
export function catalogText(): string {
  return JSON.stringify(CardCatalog.All, null, 2) + '\n';
}

function catalog(): number {
  mkdirSync(join(UNITY_CATALOG, '..'), { recursive: true });
  writeFileSync(UNITY_CATALOG, catalogText());
  console.log(`${UNITY_CATALOG}: ${CardCatalog.All.length} mẫu thẻ, ${CardCatalog.standardDeckIds().length} lá`);
  return 0;
}

function sim(games: number): number {
  let fails = 0;
  const counts: Counts = new Map();
  const rounds: number[] = [];
  let commands = 0;
  for (let g = 0; g < games && fails <= 10; g++) {
    const cfg = randomConfig(g);
    try {
      const m = play(`sim${g}`, cfg, u32(cfg.seed ^ 0xabcdef), g < 300, counts);
      rounds.push(m.engine.State.round);
      commands += m.steps.length;
    } catch (e) {
      if (!(e instanceof PlayError)) throw e;
      fails++;
      console.log(`[LỖI] ván ${g} hạt giống ${cfg.seed}: ${e.message}`);
    }
  }
  for (let g = 0; g < 200; g++) {
    try { play(`kb${g}`, scriptedConfig(g), g, true, counts); }
    catch (e) {
      if (!(e instanceof PlayError)) throw e;
      fails++;
      console.log(`[LỖI] kịch bản ${g}: ${e.message}`);
    }
  }
  console.log(`Số ván: ${games} (+200 kịch bản). Lỗi: ${fails}`);
  if (rounds.length > 0) {
    const avg = rounds.reduce((a, b) => a + b, 0) / rounds.length;
    console.log(`Vòng: trung bình ${avg.toFixed(1)}, ít nhất ${Math.min(...rounds)}, nhiều nhất ${Math.max(...rounds)}. Lệnh trung bình/ván: ${(commands / rounds.length).toFixed(0)}`);
  }
  return fails === 0 ? 0 : 1;
}

function dump(set: string, i: number): number {
  const text = JSON.stringify(matchJson(build(set, i, new Map())));
  console.log(text.split('{"p":').join('\n  {"p":'));
  return 0;
}

function main(args: string[]): number {
  const [mode = 'sim', a1, a2] = args;
  switch (mode) {
    case 'golden': return golden(a1 ?? GOLDEN);
    case 'catalog': return catalog();
    case 'sim': return sim(a1 ? parseInt(a1, 10) : 3000);
    case 'dump': return dump(a1, parseInt(a2, 10));
    default:
      console.error('Cách dùng: golden [thư mục] | catalog | sim [N] | dump <bộ> <số>');
      return 2;
  }
}

if (require.main === module) {
  try { process.exitCode = main(process.argv.slice(2)); }
  catch (e) { console.error(e); process.exitCode = 3; }
}
