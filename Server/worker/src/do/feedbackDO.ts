// Hộp góp ý — MỘT Durable Object duy nhất (tên "global"), SQLite. Bảng feedback: mỗi góp ý một dòng. Giới hạn gửi
// (1 / 60 s, 5 / ngày mỗi tài khoản — src/game/feedback.ts) tính ngay từ các dòng đã cất của tài khoản đó, nên không cần
// bảng đếm riêng.
import { DurableObject } from 'cloudflare:workers';
import { FEEDBACK_DAY_MS, FeedbackEntry, FeedbackInput, FeedbackKind, feedbackAllow } from '../game/feedback';
import { Env } from './common';

/** Đường quản trị trả tối đa bấy nhiêu góp ý MỚI NHẤT mỗi lần (cũ hơn thì tăng `since`). */
export const ADMIN_LIST_MAX = 200;

export class FeedbackBoxDO extends DurableObject<Env> {
  constructor(ctx: DurableObjectState, env: Env) {
    super(ctx, env);
    ctx.blockConcurrencyWhile(async () => {
      const sql = ctx.storage.sql;
      sql.exec(`CREATE TABLE IF NOT EXISTS feedback (
        id INTEGER PRIMARY KEY AUTOINCREMENT, uid TEXT NOT NULL, name TEXT NOT NULL, type TEXT NOT NULL, text TEXT NOT NULL,
        device TEXT NOT NULL, appVersion TEXT NOT NULL, createdAt INTEGER NOT NULL)`);
      sql.exec('CREATE INDEX IF NOT EXISTS feedback_uid ON feedback (uid, createdAt)');
      sql.exec('CREATE INDEX IF NOT EXISTS feedback_time ON feedback (createdAt)');
    });
  }

  /** Cất một góp ý nếu tài khoản còn suất; hết suất thì cho biết phải chờ bao lâu. */
  async add(uid: string, name: string, appVersion: string, f: FeedbackInput, now: number):
    Promise<{ ok: true } | { ok: false; retryAfterMs: number }> {
    return this.ctx.storage.transactionSync(() => {
      const sql = this.ctx.storage.sql;
      const times = sql.exec<{ createdAt: number }>('SELECT createdAt FROM feedback WHERE uid = ? AND createdAt > ?', uid, now - FEEDBACK_DAY_MS)
        .toArray().map(r => r.createdAt);
      const allow = feedbackAllow(times, now);
      if (!allow.ok) return allow;
      sql.exec('INSERT INTO feedback (uid, name, type, text, device, appVersion, createdAt) VALUES (?, ?, ?, ?, ?, ?, ?)',
        uid, name, f.type, f.text, f.device, appVersion, now);
      return { ok: true } as const;
    });
  }

  /** Góp ý có createdAt > since, cũ → mới (tối đa ADMIN_LIST_MAX cái mới nhất). */
  async list(since: number): Promise<FeedbackEntry[]> {
    const rows = this.ctx.storage.sql.exec<Omit<FeedbackEntry, 'type'> & { type: string }>(
      'SELECT id, uid, name, type, text, device, appVersion, createdAt FROM feedback WHERE createdAt > ? ORDER BY createdAt DESC, id DESC LIMIT ?',
      since, ADMIN_LIST_MAX).toArray();
    return rows.reverse().map(r => ({ ...r, type: r.type as FeedbackKind }));
  }
}
