// Bản TypeScript của Assets/Scripts/Rules/Rng.cs — mulberry32, số nguyên 32-bit không dấu.
// Cùng hạt giống → cùng một dãy số với bản C#. Kiểm bằng Server/golden/rng.json.

export class Rng {
  private state: number;

  constructor(seed: number) {
    this.state = seed >>> 0;
  }

  /** Trạng thái hiện tại — đủ để lưu và dựng lại máy ở đúng chỗ. */
  get State(): number {
    return this.state;
  }

  nextUInt(): number {
    this.state = (this.state + 0x6d2b79f5) >>> 0;
    let t = this.state;
    t = Math.imul(t ^ (t >>> 15), t | 1);
    t = (t + Math.imul(t ^ (t >>> 7), t | 61)) ^ t;
    return (t ^ (t >>> 14)) >>> 0;
  }

  /** Số nguyên trong [0, n). n ≤ 0 trả 0. Lấy phần dư y như C#: (int)(NextUInt() % (uint)n). */
  next(n: number): number {
    return n <= 0 ? 0 : this.nextUInt() % n;
  }

  /** Trộn hai số thành một hạt giống khác (luồng ngẫu nhiên riêng cho bot). */
  static derive(seed: number, salt: number): number {
    const r = new Rng((seed ^ Math.imul(salt, 0x9e3779b9)) >>> 0);
    return r.nextUInt();
  }
}
