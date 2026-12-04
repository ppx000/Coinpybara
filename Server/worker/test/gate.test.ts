// Chốt chặn ở worker (rà lỗi 02/12): bảo trì, bắt cập nhật theo phiên bản app. Từ 04/12 hai thứ này là cấu hình (cfg.gate — liveConfig),
// không còn là biến wrangler.jsonc.
import { test } from 'node:test';
import assert from 'node:assert/strict';
import { CLOSE_MAINTENANCE, CLOSE_UPDATE, compareVersions, serverGate } from '../src/game/gate';

const gate = (maintenanceUntil = '', minAppVersion = '') => ({ maintenanceUntil, minAppVersion });

test('rà 02/12 #34: bảo trì → 503 maintenance cho mọi app; tắt → không chặn', () => {
  assert.equal(serverGate(gate(), '0.1.0'), null);
  assert.equal(serverGate(gate('  '), null), null);
  assert.deepEqual(serverGate(gate(' 15:00 hôm nay '), '9.9.9'),
    { status: 503, body: { error: 'maintenance', until: '15:00 hôm nay' }, close: CLOSE_MAINTENANCE });
});

test('rà 02/12 #34: bắt cập nhật → app thấp hơn / không gửi phiên bản / gửi sai dạng bị 426; bằng hoặc cao hơn thì qua', () => {
  const v = gate('', '0.2.0');
  const update = { status: 426, body: { error: 'update', minAppVersion: '0.2.0' }, close: CLOSE_UPDATE };
  assert.deepEqual(serverGate(v, '0.1.9'), update);
  assert.deepEqual(serverGate(v, null), update, 'app cũ không gửi header');
  assert.deepEqual(serverGate(v, 'abc'), update);
  assert.equal(serverGate(v, '0.2'), null);
  assert.equal(serverGate(v, '0.10.0'), null);
  assert.equal(serverGate(gate('', 'x.y'), null), null, 'bản thấp nhất sai dạng → bỏ qua');
  assert.equal(serverGate(gate('mai', '0.2.0'), '0.1.0')?.body.error, 'maintenance', 'bảo trì trước');
});

test('so phiên bản dạng số chấm', () => {
  assert.equal(compareVersions('0.2.0', '0.10'), -1);
  assert.equal(compareVersions('1.0', '1.0.0'), 0);
  assert.equal(compareVersions('2', '1.9.9'), 1);
});
