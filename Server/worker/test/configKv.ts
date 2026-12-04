// KV giả (Map) cho test cấu hình chỉnh được: như Cloudflare KV nhưng đếm lượt đọc / ghi / xoá, giả lỗi mạng, và phân trang list.
import { CONFIG_KEY, GOOD_KEY, KvLike } from '../src/game/economy/liveConfig';

export class FakeConfigKv implements KvLike {
  data = new Map<string, string>();
  gets: string[] = [];
  puts: string[] = [];
  deletes: string[] = [];
  /** Đọc lỗi mạng (ném lỗi). */
  failGet = false;
  /** Mỗi trang list trả tối đa bấy nhiêu khoá (thử vòng lặp cursor). */
  pageSize = 1000;

  async get(key: string): Promise<string | null> {
    this.gets.push(key);
    if (this.failGet) throw new Error('mất mạng');
    return this.data.get(key) ?? null;
  }
  async put(key: string, value: string): Promise<void> {
    this.puts.push(key);
    this.data.set(key, value);
  }
  async delete(key: string): Promise<void> {
    this.deletes.push(key);
    this.data.delete(key);
  }
  async list(opts: { prefix: string; cursor?: string }): Promise<{ keys: { name: string }[]; list_complete: boolean; cursor?: string }> {
    const all = [...this.data.keys()].filter(k => k.startsWith(opts.prefix)).sort();
    const from = opts.cursor ? Number(opts.cursor) : 0;
    const page = all.slice(from, from + this.pageSize);
    const done = from + this.pageSize >= all.length;
    return { keys: page.map(name => ({ name })), list_complete: done, ...(done ? {} : { cursor: String(from + this.pageSize) }) };
  }

  /** Đặt khoá `config` (và `good` nếu `alsoGood`) từ các mục. */
  setConfig(sections: Record<string, unknown>, version = 1_000, alsoGood = false): void {
    const text = JSON.stringify({ version, sections });
    this.data.set(CONFIG_KEY, text);
    if (alsoGood) this.data.set(GOOD_KEY, text);
  }
  get reads(): number { return this.gets.length; }
  get writes(): number { return this.puts.length + this.deletes.length; }
}
