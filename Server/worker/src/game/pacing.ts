// Nhịp ván online. Máy chủ không chờ từng máy phát hoạt ảnh: nó ƯỚC thời gian hoạt ảnh của các sự kiện vừa sinh ra
// (theo đúng các nhịp chờ của Assets/Scripts/Core/GameManager.cs), rồi mới tính giờ cho người kế tiếp.
// Số liệu lấy từ giá trị mặc định trong Unity (28/11/2026) — Unity đổi nhịp thì sửa ở đây cho khớp.
import { MatchEvent, Pending, PendingKind } from '../rules';
import { Rand } from './types';

/** Giờ người thật được nghĩ, tính từ lúc hoạt ảnh xong (ms). */
export const DECISION_MS: Record<Exclude<PendingKind, 'GameOver' | 'Halted'>, number> = {
  Bid: 18_000,             // GameManager.bidTimeoutSeconds
  Roll: 5_000,             // DiceRollPrompt.humanSeconds
  Flip: 5_000,
  OfferBuy: 12_000,        // CardOfferPrompt.humanSeconds
  ChooseOpponent: 15_000,  // online: user chốt 28/11 (offline không giới hạn)
  ChooseRelic: 15_000,
};

// Bốc thẻ chọn lượt đầu ván (HANDOFF_Coinpybara_BocTheChonLuot mục 3) — như TurnDrawPopup phía Unity.
/** Giờ chọn thẻ, chung cho cả bàn. */
export const DRAW_PICK_MS = 5_000;
/**
 * CHỈ ván online: máy chủ chờ thêm bấy lâu sau khi gửi tin 'draw' rồi mới tính DRAW_PICK_MS và giờ bot chọn thẻ (user
 * chốt 30/11/2026: 1,5 s). Lý do: nhận 'draw' xong máy còn chạy nốt thanh Loading 80% → 100%, giữ chữ "Sẵn sàng!" 0,3 s,
 * kích hoạt scene ván, dựng người chơi rồi mới mở pop-up. Ván một người (Chơi với máy, Hướng dẫn) không cộng.
 */
export const DRAW_LEAD_MS = 1_500;
/** Giữ pop-up sau lúc lật (tính từ lúc bắt đầu lật, gồm 0,6 s lật). */
export const DRAW_HOLD_MS = 1_000;
/** Hiệu ứng đóng pop-up. */
export const DRAW_CLOSE_MS = 550;
/** Từ lúc lật tới lúc pop-up tắt hẳn — xong mới phát các sự kiện mở ván. */
export const DRAW_REVEAL_MS = DRAW_HOLD_MS + DRAW_CLOSE_MS;

/**
 * Bot chọn thẻ lúc nào, tính từ lúc mở pop-up (user chốt 29/11: ngẫu nhiên 0,5–2,5 s). Ván online "lúc mở pop-up" =
 * lúc gửi 'draw' + DRAW_LEAD_MS.
 */
export function drawBotMs(rand: Rand): number {
  return Math.round(500 + rand() * 2_000);
}

/** Thời gian hoạt ảnh của một sự kiện (ms) — như GameManager.Play. */
export function eventMs(e: MatchEvent): number {
  switch (e.type) {
    case 'TurnStarted': return 800;            // drawDelay
    case 'CardDrawn': return 2_200;            // revealDelay
    case 'AuctionWon': return 2_500;           // chờ lật thẻ + phóng to + thẻ bay về tay người mua
    case 'DiceRolled': return 2_450;           // chờ xúc xắc nằm phẳng (diceShowSeconds 2.3) + revealBeatSeconds 0.15
    case 'CoinFlipped': return 2_700;          // coinRevealSeconds 2.2 + coinRevealBeat 0.15 + coinReadSeconds 0.35
    case 'TurnEnded': return 300;              // chờ hoạt ảnh còn dở
    case 'Beat': return Math.round(e.seconds * 1000);
    default: return 0;
  }
}

/** Lồng giam (JailCageView): capy bị lôi về góc 0,6 s + lồng rơi 0,4 s + nảy 0,22 s. */
export const JAIL_IN_MS = 1_220;
/** Nhấc lồng lúc ra tù. */
export const JAIL_OUT_MS = 500;

/**
 * Thời gian hoạt ảnh lồng giam của một đợt sự kiện. <paramref name="jailed"/> = ghế đang ở tù trước đợt này — hàm cập
 * nhật luôn. Lồng của nhiều người chạy song song nên mỗi loại chỉ tính một lần.
 */
export function jailMs(events: readonly MatchEvent[], jailed: Set<number>): number {
  let jailIn = false, jailOut = false;
  for (const e of events) {
    if (e.type !== 'StatusChanged' && e.type !== 'JailReleased' && e.type !== 'IncomeFrozenApplied' && e.type !== 'IncomeBuffExpired') continue;
    const was = jailed.has(e.player);
    if (e.status.inJail && !was) { jailed.add(e.player); jailIn = true; }
    else if (!e.status.inJail && was) { jailed.delete(e.player); jailOut = true; }
  }
  return Math.max(jailIn ? JAIL_IN_MS : 0, jailOut ? JAIL_OUT_MS : 0);
}

export function presentationMs(events: readonly MatchEvent[]): number {
  let ms = 0;
  for (const e of events) ms += eventMs(e);
  return ms;
}

/** Bot "nghĩ" bao lâu trước khi gửi lệnh (ms) — như GameManager / DiceRollPrompt / CardOfferPrompt. */
export function botThinkMs(p: Pending, rand: Rand): number {
  const between = (a: number, b: number) => Math.round(a + rand() * (b - a));
  switch (p.kind) {
    case 'Bid': return between(3_000, 5_000);          // botThinkMin..botThinkMax
    case 'Roll':
    case 'Flip': return between(800, 1_600);           // DiceRollPrompt.botPauseMin..Max
    case 'OfferBuy': return between(1_500, 2_500);     // CardOfferPrompt: dừng + botShowSeconds
    default: return between(1_000, 1_800);             // chọn đối thủ / bảo vật
  }
}
