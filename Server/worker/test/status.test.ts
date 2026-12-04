// GET /v1/health: giờ máy chủ + bảo trì / phiên bản app thấp nhất (cấu hình — cfg.gate) / email hỗ trợ (biến SUPPORT_EMAIL).
import { test } from 'node:test';
import assert from 'node:assert/strict';
import { healthBody } from '../src/game/status';

const gate = (maintenanceUntil = '', minAppVersion = '') => ({ maintenanceUntil, minAppVersion });

test('health: cấu hình trống / biến chưa đặt → chỉ { ok, time }', () => {
  assert.deepEqual(healthBody({}, gate(), 123), { ok: true, time: 123 });
  assert.deepEqual(healthBody({ SUPPORT_EMAIL: '' }, gate('', '  '), 5), { ok: true, time: 5 });
});

test('health: có chữ → trả nguyên văn (đã cắt khoảng trắng)', () => {
  assert.deepEqual(healthBody({ SUPPORT_EMAIL: 'hotro@coinpybara.vn' }, gate(' 15:00 hôm nay ', '0.2.0'), 9), {
    ok: true, time: 9, maintenanceUntil: '15:00 hôm nay', minAppVersion: '0.2.0', supportEmail: 'hotro@coinpybara.vn',
  });
  assert.equal(healthBody({}, gate('', '1'), 0).minAppVersion, '1');
});

test('health: bản app thấp nhất sai dạng → bỏ qua (không bắt cập nhật) + ghi lỗi', () => {
  const logs: string[] = [];
  for (const bad of ['v0.2', '0.2.0-beta', '0..1', '1.2.3.4.5']) {
    assert.equal(healthBody({}, gate('', bad), 0, m => logs.push(m)).minAppVersion, undefined, bad);
  }
  assert.equal(logs.length, 4);
});
