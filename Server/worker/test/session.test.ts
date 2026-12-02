import { test } from 'node:test';
import assert from 'node:assert/strict';
import { onSessionConnect, sessionAllowed, validSessionId } from '../src/game/session';

const A = 'a'.repeat(32);
const B = 'b'.repeat(32);

test('phiên: mã 32 ký tự hex', () => {
  assert.equal(validSessionId(A), true);
  assert.equal(validSessionId('A'.repeat(32)), false);
  assert.equal(validSessionId('a'.repeat(31)), false);
  assert.equal(validSessionId(null), false);
});

test('phiên: máy vào sau nhận phiên, đẩy máy trước ra', () => {
  assert.deepEqual(onSessionConnect(null, A, true), { store: A, kickOthers: true, kickSelf: false });
  assert.deepEqual(onSessionConnect(A, B, true), { store: B, kickOthers: true, kickSelf: false });
});

test('phiên: nối lại đúng phiên thì giữ, phiên cũ thì bị đẩy ra', () => {
  assert.deepEqual(onSessionConnect(A, A, false), { store: null, kickOthers: false, kickSelf: false });
  assert.deepEqual(onSessionConnect(B, A, false), { store: null, kickOthers: false, kickSelf: true });
  assert.deepEqual(onSessionConnect(null, A, false), { store: A, kickOthers: false, kickSelf: false });
});

test('phiên: chặn yêu cầu từ phiên cũ; không gửi mã (app cũ) / chưa có phiên thì cho qua', () => {
  assert.equal(sessionAllowed(B, A), false);
  assert.equal(sessionAllowed(A, A), true);
  assert.equal(sessionAllowed(A, null), true);
  assert.equal(sessionAllowed(null, A), true);
});
