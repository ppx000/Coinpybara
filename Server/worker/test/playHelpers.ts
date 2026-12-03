// Chơi trọn một ván trên MatchHost cho các test Đợt 3 (nhiệm vụ / Hướng dẫn): ván một người (Chơi với máy, Hướng dẫn) và ván online.
import { BotBrain, Command, Pending, Rng } from '../src/rules';
import { MatchHost, MatchRecord } from '../src/game/matchHost';
import { soloRecord } from '../src/game/solo';
import { TutorialLevel } from '../src/game/tutorial';
import { SeatInfo } from '../src/game/types';
import { T0, seededRand } from './helpers';

export const ME = { uid: 'u1', name: 'Bé Thử', characterId: 'char_capy_ca' };

/** Mở ván một người, người chơi đã nối + báo load; Chơi với máy bốc thẻ xong, Hướng dẫn vào thẳng. */
export function openSolo(spec: { mode: 'bots'; players: number } | { mode: 'tutorial'; level: number }, seed: number, matchId = 'm_solo0000000'): MatchHost {
  const h = MatchHost.create(soloRecord(matchId, seed, ME, spec, T0), T0, seededRand(seed));
  h.connect(ME.uid, T0);
  h.markLoaded(ME.uid, T0);
  const d = h.drawView();
  if (d != null && d.revealedAt == null) {
    h.pick(ME.uid, [...Array(d.cards).keys()].find(i => !d.picks.includes(i))!, T0);
    if (h.drawView()!.revealedAt == null) h.tick(Math.max(T0, d.deadline));
  }
  return h;
}

/** Ghế 0 do bot đóng vai; `mode` quyết định cách chơi màn Hướng dẫn: 'good' = mua lá PlayerMustBuy, nhường lá BotBuys; 'passive' = luôn Bỏ cuộc. */
function humanCommand(h: MatchHost, p: Pending, brain: Rng, level: TutorialLevel | null, mode: 'good' | 'passive'): Command {
  if (level && p.kind === 'Bid') {
    if (mode === 'passive') return Command.pass(0);
    const cardId = h.engine.State.auction?.cardId;
    const role = level.cardRoles.find(r => r.cardId === cardId)?.role;
    const coins = h.engine.State.player(0)!.coins;
    if (role === 'PlayerMustBuy' && coins >= p.minBid) return Command.bid(0, p.minBid);
    if (role === 'BotBuys') return Command.pass(0);
  }
  return BotBrain.decide(h.engine.State, p, brain);
}

/** Chơi ván một người tới hết. */
export function playSolo(h: MatchHost, seed: number, level: TutorialLevel | null = null, mode: 'good' | 'passive' = 'good'): void {
  const brain = new Rng(seed * 31 + 7);
  let now = T0;
  for (let i = 0; i < 3_000 && !h.ended; i++) {
    const t = h.turn();
    if (t == null) throw new Error('chưa hết ván mà không có lượt nào chờ');
    now += 1_000;
    h.submit(ME.uid, humanCommand(h, t.pending, brain, level, mode), now);
  }
  if (!h.ended) throw new Error('ván một người không kết thúc');
}

/** Bản ghi ván online cho các uid đã cho (null = bot). */
export function onlineRecord(uids: (string | null)[], seed: number, matchId = 'm_online000000'): MatchRecord {
  const seats: SeatInfo[] = uids.map((uid, i) => ({
    seat: i, uid, player: { id: uid ?? `bot_${i}`, name: uid ?? `Bot ${i}`, characterId: 'char_capy_ca', isBot: uid == null, ready: false },
  }));
  return { matchId, seed, seats, createdAt: T0 };
}

/** Chạy hẹn giờ ván online tới hết (người thật không làm gì — máy chủ làm hộ). `onTick` chạy trước mỗi lần hẹn giờ. */
export function runOnline(h: MatchHost, onTick?: (now: number) => void): void {
  let now = T0;
  for (let i = 0; i < 20_000 && !h.ended; i++) {
    const next = h.nextWake();
    if (next == null) throw new Error('ván chưa xong mà không hẹn giờ nào');
    now = Math.max(now, next);
    onTick?.(now);
    if (!h.ended) h.tick(now);
  }
  if (!h.ended) throw new Error('ván không kết thúc');
}
