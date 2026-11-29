// So lõi luật với bộ ván mẫu Server/golden (do chính bản TS sinh: npm run golden). Bắt đổi luật NGOÀI Ý MUỐN.
// Mỗi ván: cùng cấu hình + cùng chuỗi lệnh → phải ra đúng chuỗi chỗ chờ, quyết định bot, câu từ chối lệnh sai,
// chuỗi sự kiện và trạng thái cuối. Lệch thì báo đúng ván, đúng bước, sự kiện đầu tiên khác nhau.
// CỐ Ý đổi luật (vd Xung khắc / Cộng hưởng) thì sinh lại bộ ván mẫu: npm run golden, rồi commit cùng phần đổi luật.
import { test } from 'node:test';
import assert from 'node:assert/strict';
import { existsSync, readFileSync } from 'node:fs';
import { join } from 'node:path';
import { gunzipSync } from 'node:zlib';
import { BotBrain, CardCatalog, Command, MatchConfig, MatchEngine, MatchEvent, Rng, matchConfig } from '../src/rules';
import { UNITY_CATALOG, catalogText } from '../tools/golden';

const GOLDEN = join(__dirname, '..', '..', '..', 'golden');

/* eslint-disable @typescript-eslint/no-explicit-any */
type Json = any;

const norm = (x: unknown): Json => JSON.parse(JSON.stringify(x));
const show = (x: unknown): string => JSON.stringify(x);

function same(a: unknown, b: unknown): boolean {
  try {
    assert.deepStrictEqual(norm(a), norm(b));
    return true;
  } catch {
    return false;
  }
}

function diffEvents(where: string, expected: Json[], actual: MatchEvent[]): string | null {
  const act = norm(actual) as Json[];
  const n = Math.max(expected.length, act.length);
  for (let i = 0; i < n; i++) {
    if (!same(expected[i], act[i]))
      return `${where}: sự kiện #${i} khác (mẫu ${expected.length} sự kiện, TS ${act.length})\n` +
        `    mẫu: ${show(expected[i])}\n    TS: ${show(act[i])}`;
  }
  return null;
}

function snapshot(e: MatchEngine): Json {
  const s = e.State;
  return {
    pending: e.Pending,
    round: s.round,
    turnIndex: s.turnIndex,
    winner: s.winner,
    drawPile: s.drawPile,
    discardPile: s.discardPile,
    players: s.players.map(p => ({ id: p.id, coins: p.coins, relics: p.relics, status: p.status() })),
  };
}

/** Chạy lại một ván mẫu. Trả câu mô tả chỗ lệch đầu tiên, hoặc null nếu khớp hết. */
function replay(m: Json): string | null {
  const name = m.name as string;
  const cfg: MatchConfig = matchConfig(m.config);
  const e = new MatchEngine(cfg);
  const bot = new Rng(m.botSeed);

  e.start();
  let err = diffEvents(`${name} lúc mở ván`, m.start, e.takeEvents());
  if (err) return err;

  for (let i = 0; i < m.steps.length; i++) {
    const st = m.steps[i];
    const at = `${name} bước ${i}`;
    const pending = e.Pending!;

    if (!same(st.p, pending)) return `${at}: chỗ chờ khác\n    mẫu: ${show(st.p)}\n    TS: ${show(pending)}`;

    const b = BotBrain.decide(e.State, pending, bot);
    if (!same(st.bot, b)) return `${at}: bot quyết định khác\n    mẫu: ${show(st.bot)}\n    TS: ${show(b)}`;

    for (const bad of st.bad ?? []) {
      const r = e.submit(bad.cmd);
      if (r.ok) return `${at}: TS NHẬN lệnh sai ${Command.toString(bad.cmd)} (mẫu từ chối: ${bad.err})`;
      if (r.error !== bad.err) return `${at}: câu từ chối ${Command.toString(bad.cmd)} khác\n    mẫu: ${bad.err}\n    TS: ${r.error}`;
      if (e.takeEvents().length !== 0 || e.Pending !== pending) return `${at}: lệnh sai ${Command.toString(bad.cmd)} làm đổi trạng thái`;
    }

    const r = e.submit(st.cmd);
    if (!r.ok) return `${at}: TS từ chối lệnh ${Command.toString(st.cmd)}: ${r.error}`;
    err = diffEvents(`${at} sau ${Command.toString(st.cmd)}`, st.ev, e.takeEvents());
    if (err) return err;
  }

  for (const bad of m.afterOver) {
    const r = e.submit(bad.cmd);
    if (r.ok) return `${name}: TS nhận lệnh sau khi hết ván`;
    if (r.error !== bad.err) return `${name} hết ván: câu từ chối khác\n    mẫu: ${bad.err}\n    TS: ${r.error}`;
  }

  const snap = snapshot(e);
  if (!same(m.final, snap)) {
    for (const k of Object.keys(m.final))
      if (!same(m.final[k], snap[k])) return `${name}: trạng thái cuối khác ở "${k}"\n    mẫu: ${show(m.final[k])}\n    TS: ${show(snap[k])}`;
  }
  return null;
}

function runSet(set: string): void {
  const data = JSON.parse(gunzipSync(readFileSync(join(GOLDEN, `${set}.json.gz`))).toString('utf8'));
  assert.equal(data.format, 1, 'Định dạng ván mẫu không khớp — sinh lại bằng npm run golden');
  const fails: string[] = [];
  for (const m of data.matches) {
    const err = replay(m);
    if (err) fails.push(err);
  }
  if (fails.length > 0)
    assert.fail(`${fails.length}/${data.matches.length} ván lệch. Vài ván đầu:\n\n` + fails.slice(0, 5).join('\n\n'));
}

test('máy ngẫu nhiên không đổi', () => {
  const v = JSON.parse(readFileSync(join(GOLDEN, 'rng.json'), 'utf8'));
  for (const c of v.nextUInt) {
    const r = new Rng(c.seed);
    assert.deepEqual(c.values.map(() => r.nextUInt()), c.values, `nextUInt, hạt giống ${c.seed}`);
  }
  for (const c of v.next) {
    const r = new Rng(c.seed);
    assert.deepEqual(c.values.map(() => r.next(c.n)), c.values, `next(${c.n})`);
  }
  for (const c of v.derive) assert.equal(Rng.derive(c.seed, c.salt), c.value, `derive(${c.seed}, ${c.salt})`);
});

test('bảng thẻ Unity đọc (Assets/Resources/Rules/CardCatalog.json) khớp bảng thẻ luật', () => {
  assert.ok(existsSync(UNITY_CATALOG), 'Chưa có file bảng thẻ cho Unity — chạy npm run catalog');
  assert.equal(readFileSync(UNITY_CATALOG, 'utf8').replace(/\r\n/g, '\n'), catalogText(),
    'Bảng thẻ đã đổi mà Unity chưa có bản mới — chạy npm run catalog rồi commit file đó');
  assert.equal(CardCatalog.standardDeckIds().length, 88);
});

test('ván mẫu: ván thường (random)', () => runSet('random'));
test('ván mẫu: ván kịch bản (scripted)', () => runSet('scripted'));
