// Trang quản trị (src/admin/page.ts, Docs/KeHoach_CauHinhMayChu.md Đợt 2): một file tự chứa — có form đăng nhập, không tải gì từ ngoài, không innerHTML,
// JS đúng cú pháp, và gọi đúng các đường / trường của API (src/game/adminApi.ts). Chưa có trình duyệt trong test nên kiểm bằng chữ + cú pháp.
import { test } from 'node:test';
import assert from 'node:assert/strict';
import { ADMIN_HTML } from '../src/admin/page';
import { handleAdmin } from '../src/game/adminApi';
import { SECTION_NAMES } from '../src/game/economy/overrides';

const script = (): string => {
  const m = /<script>([\s\S]*)<\/script>/.exec(ADMIN_HTML);
  assert.ok(m, 'có thẻ <script> nhúng');
  return m[1];
};

test('GET /admin → 200 text/html có form đăng nhập (ô mật khẩu + nút)', async () => {
  const res = await handleAdmin(new Request('https://x.test/admin'), '/admin', {
    password: 'p', kv: undefined, guard: { check: async () => ({ ok: true }), fail: async () => {} }, ip: '1.1.1.1', now: 0,
  });
  assert.equal(res.status, 200);
  assert.match(res.headers.get('content-type')!, /text\/html/);
  const html = await res.text();
  assert.equal(html, ADMIN_HTML);
  assert.match(html, /<form[^>]*id="loginForm"/);
  assert.match(html, /<input[^>]*type="password"/);
  assert.match(html, /Đăng nhập/);
  assert.match(html, /Đăng xuất/);
  assert.match(html, /name="viewport"/);
});

test('trang không tải gì từ ngoài (không http://, https://, //cdn, src=, link, import)', () => {
  assert.doesNotMatch(ADMIN_HTML, /https?:\/\//i);
  assert.doesNotMatch(ADMIN_HTML, /(src|href)\s*=\s*["']?\/\//i);
  assert.doesNotMatch(ADMIN_HTML, /<script[^>]*\ssrc=/i);
  assert.doesNotMatch(ADMIN_HTML, /<link\b/i);
  assert.doesNotMatch(ADMIN_HTML, /<img\b/i);
  assert.doesNotMatch(ADMIN_HTML, /@import|url\(/i);
  assert.doesNotMatch(ADMIN_HTML, /\bimport\s*\(/);
});

test('dữ liệu vào trang bằng textContent / createElement: không innerHTML, eval, document.write', () => {
  const js = script();
  assert.doesNotMatch(js, /innerHTML|outerHTML|insertAdjacentHTML|document\.write|\beval\s*\(|new Function/);
});

test('JS nhúng đúng cú pháp', () => {
  assert.doesNotThrow(() => new Function(script()));
});

test('trang gọi đúng đường + trường của API: login, config, history, X-Admin, baseVersion, value', () => {
  const js = script();
  for (const s of ['/admin/api/login', '/admin/api/logout', '/admin/api/config', '/admin/api/history/', "'X-Admin'", 'baseVersion', 'retryAfterMs', 'kvError', 'errors']) {
    assert.ok(js.includes(s), s);
  }
  // Mỗi mục của máy chủ có một thẻ trên trang (và thêm thẻ Lịch sử).
  for (const name of SECTION_NAMES) assert.ok(js.includes(`'${name}'`), name);
  for (const label of ['Cửa hàng', 'Rung Cây', 'Nhiệm vụ', 'Thành tựu', 'Phần thưởng', 'Ghép bàn', 'Bảo trì', 'Lịch sử']) assert.ok(js.includes(`'${label}'`), label);
  // Đường dẫn ô nhập khớp hình dạng của overrides.ts (data-path = path lỗi).
  for (const p of ['shop.items.', '.price', '.hidden', 'shop.offers.ids', 'shop.offers.start', 'shop.offers.periodDays', 'shop.dailyQuyt[', 'shop.topUps.', '.firstTimeDouble',
    'gacha.start', 'gacha.days', 'gacha.costOne', 'gacha.costTen', 'gacha.limited.id', 'gacha.limited.weight', 'gacha.common.ids', 'gacha.common.weight', 'gacha.quyt[', 'gacha.pity',
    'gacha.duplicateQuyt', 'gacha.limitedOwnedQuyt', 'quests.dailyPointsMax', 'quests.chests[', 'achievements.', '.targets[', '.rewards[', 'rewards.tutorialQuyt.', 'rewards.gift.ngoc',
    'rewards.gift.welcome', 'rewards.gift.link', '.paragraphs[', 'matchmaking.botAfterSeconds', 'maintenance.until', 'maintenance.minAppVersion']) {
    assert.ok(js.includes(p), p);
  }
});

test('cỡ trang hợp lý (một file, dưới 100 KB)', () => {
  const kb = Buffer.byteLength(ADMIN_HTML, 'utf8') / 1024;
  assert.ok(kb > 5 && kb < 100, `${kb.toFixed(1)} KB`);
});

test('thẻ Thống kê + Người thử: có trên trang, gọi đúng đường API, không đụng thẻ cấu hình', () => {
  const js = script();
  for (const s of ["['stats','Thống kê']", "['testers','Người thử']", '/admin/api/stats?days=', '/admin/api/testers', 'notConfigured', 'statsQuery', 'Gồm số thử', 'Làm mới', 'Dữ liệu lúc', 'đổi cấu hình', 'Xem bảng', 'CF_API_TOKEN']) {
    assert.ok(js.includes(s), s);
  }
  assert.match(js, /\{ids:ids\}/);   // PUT /admin/api/testers { ids }
  // Thẻ lịch sử chỉ chọn trong các mục cấu hình (không có Thống kê / Người thử).
  assert.ok(js.includes('SECS.indexOf(x[0])>=0'));
  // Biểu đồ SVG tự vẽ, không thư viện; có tooltip và bảng số.
  for (const s of ['createElementNS', 'pointermove', 'ctip', 'viewBox']) assert.ok(js.includes(s), s);
});

test('trang không có dấu huyền hay "${" trong JS (nằm trong String.raw)', () => {
  const js = script();
  assert.ok(!js.includes('`'), 'dấu huyền');
  assert.ok(!js.includes('${'), '${');
  assert.ok(!ADMIN_HTML.includes('`'), 'dấu huyền trong HTML');
});
