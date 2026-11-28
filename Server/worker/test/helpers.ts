import { Rng } from '../src/rules';
import { Rand } from '../src/game/types';

/** Hàm ngẫu nhiên có hạt giống — test chạy lại ra y hệt. */
export function seededRand(seed: number): Rand {
  const r = new Rng(seed);
  return () => r.nextUInt() / 4294967296;
}

export const T0 = 1_800_000_000_000;
