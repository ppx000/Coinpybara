// GET /v1/health: giờ máy chủ + bảo trì / phiên bản app thấp nhất / email hỗ trợ (gỡ bản giả FakeAuthConfig, 02/12/2026).
import { test } from 'node:test';
import assert from 'node:assert/strict';
import { healthBody } from '../src/game/status';

test('health: biến trống / chưa đặt → chỉ { ok, time }', () => {
  assert.deepEqual(healthBody({}, 123), { ok: true, time: 123 });
  assert.deepEqual(healthBody({ MAINTENANCE_UNTIL: '', MIN_APP_VERSION: '  ', SUPPORT_EMAIL: '' }, 5), { ok: true, time: 5 });
});

test('health: có chữ → trả nguyên văn (đã cắt khoảng trắng)', () => {
  assert.deepEqual(healthBody({ MAINTENANCE_UNTIL: ' 15:00 hôm nay ', MIN_APP_VERSION: '0.2.0', SUPPORT_EMAIL: 'hotro@coinpybara.vn' }, 9), {
    ok: true, time: 9, maintenanceUntil: '15:00 hôm nay', minAppVersion: '0.2.0', supportEmail: 'hotro@coinpybara.vn',
  });
  assert.equal(healthBody({ MIN_APP_VERSION: '1' }, 0).minAppVersion, '1');
});

test('health: MIN_APP_VERSION sai dạng → bỏ qua (không bắt cập nhật) + ghi lỗi', () => {
  const logs: string[] = [];
  for (const bad of ['v0.2', '0.2.0-beta', '0..1', '1.2.3.4.5']) {
    assert.equal(healthBody({ MIN_APP_VERSION: bad }, 0, m => logs.push(m)).minAppVersion, undefined, bad);
  }
  assert.equal(logs.length, 4);
});
