// Ván một người (Chơi với máy, Hướng dẫn) — mở bằng POST /v1/solo. TypeScript thuần, test được không cần Cloudflare.
import type { MatchRecord } from './matchHost';
import { tutorialLevel } from './tutorial';
import { Identity, SeatInfo } from './types';
import { RULES_VERSION } from './version';

export type SoloSpec = { mode: 'bots'; players: number } | { mode: 'tutorial'; level: number };

/** Đọc nội dung POST /v1/solo. Sai thì null. */
export function parseSolo(body: unknown): SoloSpec | null {
  if (body == null || typeof body !== 'object') return null;
  const o = body as Record<string, unknown>;
  const int = (v: unknown) => (typeof v === 'number' && Number.isInteger(v) ? v : NaN);
  if (o.mode === 'bots') {
    const n = int(o.players);
    return n >= 2 && n <= 4 ? { mode: 'bots', players: n } : null;
  }
  if (o.mode === 'tutorial') {
    const l = int(o.level);
    return tutorialLevel(l) != null ? { mode: 'tutorial', level: l } : null;
  }
  return null;
}

/**
 * Tên bot như ván offline phía Unity (GameManager.GetCapyName theo id ghế Unity). Ghế máy chủ i ↔ ghế Unity
 * MatchLayout.Seats(n)[i]: 2 người [0,2], 3 người [0,1,3], 4 người [0,1,2,3].
 */
const UNITY_SEATS: Record<number, number[]> = { 2: [0, 2], 3: [0, 1, 3], 4: [0, 1, 2, 3] };
const BOT_NAMES = ['', 'Capy Xù', 'Capy Quý Phái', 'Capy Đại Gia'];

/** Bản ghi ván một người: người chơi ghế 0, bot các ghế còn lại. */
export function soloRecord(matchId: string, seed: number, who: Identity, spec: SoloSpec, now: number): MatchRecord {
  const n = spec.mode === 'bots' ? spec.players : tutorialLevel(spec.level)!.bots + 1;
  const unity = UNITY_SEATS[n];
  const seats: SeatInfo[] = [{
    seat: 0, uid: who.uid,
    player: { id: who.uid, name: who.name, characterId: who.characterId, isBot: false, ready: true },
  }];
  for (let i = 1; i < n; i++)
    seats.push({ seat: i, uid: null, player: { id: `bot_${i}`, name: BOT_NAMES[unity[i]], characterId: '', isBot: true, ready: true } });
  return {
    matchId, seed, seats, createdAt: now, mode: 'solo',
    tutorial: spec.mode === 'tutorial' ? spec.level : null,
    rulesVersion: RULES_VERSION,
  };
}
