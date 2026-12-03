// Tên người chơi duy nhất (rà lỗi 02/12 K19): chuẩn hoá, so trùng chính xác, giữ chỗ / đổi tên / xoá tài khoản, ghi lười tài khoản cũ.
import { test } from 'node:test';
import assert from 'node:assert/strict';
import { NameStore, claimName, isNameTaken, normalizeName, releaseName, syncName } from '../src/game/names';
import { NAME_MAX } from '../src/game/types';

/** Kho Map giả, cùng luật với bảng names của NameRegistryDO (tên khoá chính, uid duy nhất). */
class MemStore implements NameStore {
  byName = new Map<string, string>();
  ownerOf(name: string) { return this.byName.get(name) ?? null; }
  nameOf(uid: string) { for (const [n, u] of this.byName) if (u === uid) return n; return null; }
  set(uid: string, name: string) { this.remove(uid); this.byName.set(name, uid); }
  remove(uid: string) { for (const [n, u] of [...this.byName]) if (u === uid) this.byName.delete(n); }
}

test('chuẩn hoá tên: cắt khoảng trắng + NFC, không đổi hoa / thường, không bỏ dấu', () => {
  assert.equal(normalizeName('  Capy Lười  '), 'Capy Lười');
  assert.equal(normalizeName('Capy Lười'), 'Capy Lười');
  assert.equal(normalizeName('capy lười'), 'capy lười');
  assert.equal(normalizeName('Capy Luoi'), 'Capy Luoi');
  // Cùng chữ nhìn thấy, bàn phím khác nhau: "ư" + dấu hỏi gõ rời (NFD) và dựng sẵn (NFC) là MỘT tên.
  const nfd = 'Lười'.normalize('NFD');
  assert.equal(normalizeName(nfd), nfd.normalize('NFC'));
  assert.equal(normalizeName('Lười'.normalize('NFD')), normalizeName('Lười'.normalize('NFC')));
});

test('chuẩn hoá tên: rỗng, quá dài, ký tự điều khiển / vô hình, không phải chuỗi → null', () => {
  assert.equal(normalizeName(''), null);
  assert.equal(normalizeName('   '), null);
  assert.equal(normalizeName(null), null);
  assert.equal(normalizeName(42), null);
  assert.equal(normalizeName('a'.repeat(NAME_MAX)), 'a'.repeat(NAME_MAX));
  assert.equal(normalizeName('a'.repeat(NAME_MAX + 1)), null);
  assert.equal(normalizeName('😀'.repeat(NAME_MAX)), '😀'.repeat(NAME_MAX));   // đếm ký tự thật, không phải đơn vị UTF-16
  assert.equal(normalizeName('Capy​'), null);       // vô hình: không để "Capy" nhân đôi
  assert.equal(normalizeName('Ca\npy'), null);
  assert.equal(normalizeName('Ca py'), null);
});

test('so trùng chính xác: hoa / thường và dấu là tên khác nhau', () => {
  const s = new MemStore();
  assert.equal(claimName(s, 'u1', 'Capy Lười'), true);
  assert.equal(claimName(s, 'u2', 'capy lười'), true);
  assert.equal(claimName(s, 'u3', 'Capy Luoi'), true);
  assert.equal(claimName(s, 'u4', 'Capy Lười'), false);       // trùng đúng từng ký tự
  assert.equal(s.ownerOf('Capy Lười'), 'u1');
  assert.equal(s.nameOf('u4'), null);
  assert.equal(s.byName.size, 3);
});

test('kiểm tên: chỉ báo "đã có" khi người KHÁC giữ; tên của chính mình thì không', () => {
  const s = new MemStore();
  claimName(s, 'u1', 'An');
  assert.equal(isNameTaken(s, 'u2', 'An'), true);
  assert.equal(isNameTaken(s, 'u1', 'An'), false);
  assert.equal(isNameTaken(s, 'u2', 'an'), false);
  // Kiểm không giữ chỗ.
  assert.equal(isNameTaken(s, 'u2', 'Bình'), false);
  assert.equal(s.ownerOf('Bình'), null);
});

test('giữ chỗ: gọi lại cùng tên vẫn được; thua thì không đổi gì', () => {
  const s = new MemStore();
  assert.equal(claimName(s, 'u1', 'An'), true);
  assert.equal(claimName(s, 'u1', 'An'), true);
  assert.equal(claimName(s, 'u2', 'An'), false);
  assert.equal(s.nameOf('u2'), null);
  assert.equal(s.ownerOf('An'), 'u1');
});

test('đổi tên: giữ tên mới và trả tên cũ cho người khác dùng', () => {
  const s = new MemStore();
  claimName(s, 'u1', 'An');
  assert.equal(claimName(s, 'u1', 'Bình'), true);
  assert.equal(s.nameOf('u1'), 'Bình');
  assert.equal(s.ownerOf('An'), null);
  assert.equal(claimName(s, 'u2', 'An'), true);
  // Đổi sang tên đang bị người khác giữ thì thất bại và KHÔNG mất tên đang có.
  assert.equal(claimName(s, 'u1', 'An'), false);
  assert.equal(s.nameOf('u1'), 'Bình');
});

test('xoá tài khoản: trả tên; xoá tài khoản chưa có tên thì thôi', () => {
  const s = new MemStore();
  claimName(s, 'u1', 'An');
  releaseName(s, 'u1');
  releaseName(s, 'u9');
  assert.equal(s.ownerOf('An'), null);
  assert.equal(claimName(s, 'u2', 'An'), true);
});

test('ghi lười: tài khoản cũ chưa có trong danh bạ → ghi tên hiện có nếu còn trống', () => {
  const s = new MemStore();
  assert.equal(syncName(s, 'u1', 'An'), 'registered');
  assert.equal(s.ownerOf('An'), 'u1');
  assert.equal(syncName(s, 'u1', 'An'), 'same');
});

test('ghi lười: tên đã có người khác giữ → tài khoản này giữ nguyên tên, không ai bị đổi, danh bạ không đổi', () => {
  const s = new MemStore();
  claimName(s, 'u1', 'An');
  assert.equal(syncName(s, 'u2', 'An'), 'grandfathered');
  assert.equal(s.ownerOf('An'), 'u1');
  assert.equal(s.nameOf('u2'), null);
  // Người đến sau vẫn không đặt được tên đó (u1 vẫn giữ).
  assert.equal(claimName(s, 'u3', 'An'), false);
});

test('ghi lười: danh bạ giữ tên khác với tên Firebase (đổi tên dở dang) → kéo về tên Firebase nếu trống, trả tên kia', () => {
  const s = new MemStore();
  claimName(s, 'u1', 'Mới');           // đã giữ chỗ, nhưng Firebase vẫn là "Cũ"
  assert.equal(syncName(s, 'u1', 'Cũ'), 'registered');
  assert.equal(s.nameOf('u1'), 'Cũ');
  assert.equal(s.ownerOf('Mới'), null);
  // "Cũ" đã bị người khác lấy trong lúc đó → không giữ chỗ nào cho u1 nữa (tên Firebase của u1 là của người khác).
  const t = new MemStore();
  claimName(t, 'u1', 'Mới');
  claimName(t, 'u2', 'Cũ');
  assert.equal(syncName(t, 'u1', 'Cũ'), 'grandfathered');
  assert.equal(t.nameOf('u1'), null);
  assert.equal(t.ownerOf('Cũ'), 'u2');
});

test('hai người cùng giữ một tên: người đến trước thắng, người sau thua rõ ràng', () => {
  const s = new MemStore();
  const results = [claimName(s, 'u1', 'Capy'), claimName(s, 'u2', 'Capy')];
  assert.deepEqual(results, [true, false]);
});
