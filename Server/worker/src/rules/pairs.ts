// Cặp bảo vật — Xung khắc & Cộng hưởng (Docs/HANDOFF_Coinpybara_XungKhacCongHuong.md, user duyệt 05/12/2026, làm 06/12/2026).
// Mỗi ghế 3 cặp: chia 6 bảo vật thành 3 cặp rồi random cặp nào là loại nào (15 cách chia × 6 cách gán loại). Dùng luồng ngẫu nhiên RIÊNG
// tách từ hạt giống ván theo id ghế — không đụng máy ngẫu nhiên của lõi (xáo bài, xúc xắc giữ nguyên thứ tự), và cặp gắn với GHẾ chứ
// không theo thứ tự lượt.
import type { PairKind } from './matchEvents';
import type { RelicPair } from './matchState';
import { Rng } from './rng';

/** Thứ tự hiện trên giao diện (dải cặp, bảng công bố, bảng chi tiết). */
export const PAIR_KINDS: readonly PairKind[] = ['Resonance', 'ConflictCoins', 'ConflictJail'];

/** Muối tách luồng ngẫu nhiên chia cặp ('PAIR'); cộng id ghế để mỗi ghế một luồng. */
const PAIR_SALT = 0x50414952;

function shuffle<T>(rng: Rng, a: T[]): void {
  for (let i = a.length - 1; i > 0; i--) {
    const j = rng.next(i + 1);
    const t = a[i]; a[i] = a[j]; a[j] = t;
  }
}

/** 3 cặp của ghế `seat` trong ván có hạt giống `seed`, theo thứ tự PAIR_KINDS; mỗi cặp a < b. */
export function dealPairs(seed: number, seat: number): RelicPair[] {
  const rng = new Rng(Rng.derive(seed, (PAIR_SALT + seat) >>> 0));
  const nums = [1, 2, 3, 4, 5, 6];
  shuffle(rng, nums);
  const kinds = PAIR_KINDS.slice();
  shuffle(rng, kinds);
  const pairs: RelicPair[] = [];
  for (let i = 0; i < 3; i++) {
    const x = nums[i * 2], y = nums[i * 2 + 1];
    pairs.push({ kind: kinds[i], a: Math.min(x, y), b: Math.max(x, y) });
  }
  pairs.sort((p, q) => PAIR_KINDS.indexOf(p.kind) - PAIR_KINDS.indexOf(q.kind));
  return pairs;
}

/** Cặp chứa bảo vật số n (1..6); null nếu không có cặp (cơ chế tắt). */
export function pairOf(pairs: readonly RelicPair[], n: number): RelicPair | null {
  return pairs.find(p => p.a === n || p.b === n) ?? null;
}

/** Món còn lại của cặp. */
export function partnerOf(pair: RelicPair, n: number): number {
  return pair.a === n ? pair.b : pair.a;
}
