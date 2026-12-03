// Góp ý gửi lên máy chủ (rà lỗi 02/12 K20): đọc thân, giới hạn gửi, mã quản trị, ?since.
import { test } from 'node:test';
import assert from 'node:assert/strict';
import {
  FEEDBACK_DAY_MS, FEEDBACK_DEVICE_MAX, FEEDBACK_GAP_MS, FEEDBACK_MAX, FEEDBACK_MIN, FEEDBACK_PER_DAY,
  adminAllowed, cleanAppVersion, feedbackAllow, parseFeedback, parseSince, sameSecret,
} from '../src/game/feedback';
import { T0 } from './helpers';

const OK = 'Game chạy mượt, nhưng nút Bid hơi nhỏ';

test('góp ý: thân đúng dạng được nhận, bỏ khoảng trắng đầu / cuối', () => {
  assert.deepEqual(parseFeedback({ type: 'idea', text: `  ${OK}  `, device: 'Pixel 7 · Android 14' }),
    { type: 'idea', text: OK, device: 'Pixel 7 · Android 14' });
  assert.deepEqual(parseFeedback({ type: 'bug', text: OK }), { type: 'bug', text: OK, device: '' });
});

test('góp ý: độ dài theo hộp góp ý (10..500), loại sai, thiếu trường, không phải đối tượng', () => {
  assert.equal(parseFeedback({ type: 'bug', text: 'x'.repeat(FEEDBACK_MIN - 1) }), null);
  assert.notEqual(parseFeedback({ type: 'bug', text: 'x'.repeat(FEEDBACK_MIN) }), null);
  assert.notEqual(parseFeedback({ type: 'bug', text: 'x'.repeat(FEEDBACK_MAX) }), null);
  assert.equal(parseFeedback({ type: 'bug', text: 'x'.repeat(FEEDBACK_MAX + 1) }), null);
  assert.equal(parseFeedback({ type: 'bug', text: ' '.repeat(20) + 'ngắn' }), null);   // độ dài tính SAU khi cắt khoảng trắng
  assert.equal(parseFeedback({ type: 'khac', text: OK }), null);
  assert.equal(parseFeedback({ text: OK }), null);
  assert.equal(parseFeedback({ type: 'bug' }), null);
  assert.equal(parseFeedback({ type: 'bug', text: 12345678901 }), null);
  assert.equal(parseFeedback(null), null);
  assert.equal(parseFeedback('chuỗi'), null);
  assert.equal(parseFeedback({ type: 'bug', text: OK, device: 5 }), null);
  assert.equal(parseFeedback({ type: 'bug', text: OK, device: 'd'.repeat(FEEDBACK_DEVICE_MAX + 1) }), null);
});

test('góp ý: giữ xuống dòng, bỏ ký tự điều khiển khác', () => {
  const f = parseFeedback({ type: 'other', text: 'dòng một\r\ndòng hai\u0007 rồi nữa', device: 'a\nb' });
  assert.equal(f?.text, 'dòng một\ndòng hai rồi nữa');
  assert.equal(f?.device, 'a b');
});

test('phiên bản app: chỉ nhận dạng số chấm', () => {
  assert.equal(cleanAppVersion('0.2.1'), '0.2.1');
  assert.equal(cleanAppVersion(' 1.0 '), '1.0');
  assert.equal(cleanAppVersion(null), '');
  assert.equal(cleanAppVersion('<script>'), '');
});

test('giới hạn gửi: chưa gửi gì thì được; cách nhau dưới 60 s thì chờ nốt', () => {
  assert.deepEqual(feedbackAllow([], T0), { ok: true });
  assert.deepEqual(feedbackAllow([T0], T0 + 20_000), { ok: false, retryAfterMs: 40_000 });
  assert.deepEqual(feedbackAllow([T0], T0 + FEEDBACK_GAP_MS), { ok: true });
});

test('giới hạn gửi: 5 góp ý / ngày, từ chối ghi rõ chờ tới khi góp ý cũ nhất quá 24 giờ', () => {
  const sent = Array.from({ length: FEEDBACK_PER_DAY }, (_, i) => T0 + i * 2 * FEEDBACK_GAP_MS);
  const now = T0 + 10 * FEEDBACK_GAP_MS;
  assert.deepEqual(feedbackAllow(sent.slice(0, FEEDBACK_PER_DAY - 1), now), { ok: true });
  assert.deepEqual(feedbackAllow(sent, now), { ok: false, retryAfterMs: T0 + FEEDBACK_DAY_MS - now });
  // Sau 24 giờ kể từ góp ý đầu tiên thì gửi lại được (mốc cũ ra khỏi cửa sổ).
  assert.deepEqual(feedbackAllow(sent, T0 + FEEDBACK_DAY_MS), { ok: true });
});

test('giới hạn gửi: mốc cũ hơn 24 giờ không tính, thứ tự mốc không quan trọng', () => {
  const old = Array.from({ length: 9 }, (_, i) => T0 - FEEDBACK_DAY_MS - i * 1000);
  assert.deepEqual(feedbackAllow(old, T0), { ok: true });
  const shuffled = [T0 + 8 * FEEDBACK_GAP_MS, T0, T0 + 4 * FEEDBACK_GAP_MS, T0 + 2 * FEEDBACK_GAP_MS, T0 + 6 * FEEDBACK_GAP_MS];
  assert.equal(feedbackAllow(shuffled, T0 + 10 * FEEDBACK_GAP_MS).ok, false);
});

test('mã quản trị: đúng mới qua; chưa đặt secret / thiếu header / sai / sai kiểu thì không', async () => {
  assert.equal(await adminAllowed('mat-khau-dai', 'Bearer mat-khau-dai'), true);
  assert.equal(await adminAllowed('mat-khau-dai', 'Bearer mat-khau-sai'), false);
  assert.equal(await adminAllowed('mat-khau-dai', 'mat-khau-dai'), false);
  assert.equal(await adminAllowed('mat-khau-dai', 'Basic mat-khau-dai'), false);
  assert.equal(await adminAllowed('mat-khau-dai', null), false);
  assert.equal(await adminAllowed(undefined, 'Bearer '), false);
  assert.equal(await adminAllowed('', 'Bearer x'), false);
  assert.equal(await adminAllowed(undefined, 'Bearer undefined'), false);
  assert.equal(await sameSecret('a', 'a'), true);
  assert.equal(await sameSecret('a', 'ab'), false);
});

test('?since: thiếu → 0, số nguyên không âm; sai dạng → null', () => {
  assert.equal(parseSince(null), 0);
  assert.equal(parseSince(''), 0);
  assert.equal(parseSince('1800000000000'), 1_800_000_000_000);
  assert.equal(parseSince('-1'), null);
  assert.equal(parseSince('1.5'), null);
  assert.equal(parseSince('abc'), null);
});
