import { test } from 'node:test';
import assert from 'node:assert/strict';
import { activeBan, recordViolation } from '../src/game/bans';
import { T0 } from './helpers';

const MIN = 60_000;

test('khoá ghép: 5 → 10 → 20 → 30 → 30 phút', () => {
  let s = recordViolation(null, T0);
  assert.equal(s.until - T0, 5 * MIN);
  const expect = [10, 20, 30, 30];
  let now = T0;
  for (const m of expect) {
    now += 6 * MIN;
    s = recordViolation(s, now);
    assert.equal(s.until - now, m * MIN);
  }
});

test('khoá ghép: 6 tiếng không vi phạm thì về mốc 5 phút', () => {
  let s = recordViolation(null, T0);
  s = recordViolation(s, T0 + 10 * MIN);
  assert.equal(s.level, 2);
  const later = T0 + 10 * MIN + 6 * 3600_000;
  s = recordViolation(s, later);
  assert.equal(s.level, 1);
  assert.equal(s.until - later, 5 * MIN);
});

test('khoá ghép: hết hạn thì không còn khoá', () => {
  const s = recordViolation(null, T0);
  assert.deepEqual(activeBan(s, T0 + MIN), { level: 1, until: T0 + 5 * MIN });
  assert.equal(activeBan(s, T0 + 5 * MIN), null);
  assert.equal(activeBan(null, T0), null);
});
