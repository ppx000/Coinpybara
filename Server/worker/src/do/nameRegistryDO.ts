// Danh bạ tên người chơi — MỘT Durable Object duy nhất (tên "global"), bọc các hàm thuần ở src/game/names.ts.
// Một nơi, một luồng chạy → kiểm và giữ chỗ tên là một bước không thể chen ngang (đặt tên cùng lúc thì một người thắng).
// Bảng names(name, uid): SQLite so chuỗi theo từng byte (BINARY) nên "Capy" ≠ "capy" ≠ "Cápy"; name là khoá chính, uid duy nhất
// (mỗi tài khoản giữ tối đa một tên). Mỗi lệnh ghi là một giao dịch (transactionSync).
import { DurableObject } from 'cloudflare:workers';
import { NameStore, claimName, isNameTaken, releaseName, syncName } from '../game/names';
import { Env } from './common';

export class NameRegistryDO extends DurableObject<Env> {
  constructor(ctx: DurableObjectState, env: Env) {
    super(ctx, env);
    ctx.blockConcurrencyWhile(async () => {
      ctx.storage.sql.exec('CREATE TABLE IF NOT EXISTS names (name TEXT PRIMARY KEY, uid TEXT NOT NULL UNIQUE)');
    });
  }

  private store(): NameStore {
    const sql = this.ctx.storage.sql;
    return {
      ownerOf: name => (sql.exec<{ uid: string }>('SELECT uid FROM names WHERE name = ?', name).toArray()[0]?.uid) ?? null,
      nameOf: uid => (sql.exec<{ name: string }>('SELECT name FROM names WHERE uid = ?', uid).toArray()[0]?.name) ?? null,
      set: (uid, name) => {
        sql.exec('DELETE FROM names WHERE uid = ?', uid);
        sql.exec('INSERT INTO names (name, uid) VALUES (?, ?)', name, uid);
      },
      remove: uid => { sql.exec('DELETE FROM names WHERE uid = ?', uid); },
    };
  }

  /** Tên đã có NGƯỜI KHÁC dùng chưa (chỉ hỏi, không giữ chỗ). `name` đã chuẩn hoá (normalizeName). */
  async check(uid: string, name: string): Promise<boolean> {
    return isNameTaken(this.store(), uid, name);
  }

  /** Giữ chỗ tên cho uid, trả tên cũ của uid về kho. false = tên của người khác. */
  async claim(uid: string, name: string): Promise<boolean> {
    return this.ctx.storage.transactionSync(() => claimName(this.store(), uid, name));
  }

  /** Nhận phiên máy: đưa danh bạ khớp tên thật của tài khoản (ghi lười tài khoản cũ — xem syncName). */
  async sync(uid: string, name: string): Promise<'same' | 'registered' | 'grandfathered'> {
    return this.ctx.storage.transactionSync(() => syncName(this.store(), uid, name));
  }

  /** Tên uid đang giữ ('' nếu chưa có) — hồ sơ người khác xem (GET /v1/players/{id}/card). Chỉ đọc. */
  async nameOf(uid: string): Promise<string> {
    return this.store().nameOf(uid) ?? '';
  }

  /** Xoá tài khoản: trả tên. */
  async release(uid: string): Promise<void> {
    this.ctx.storage.transactionSync(() => releaseName(this.store(), uid));
  }
}
